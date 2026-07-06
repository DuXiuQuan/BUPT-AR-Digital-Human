using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARLogoAvatarSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ARTrackedImageManager trackedImageManager;
    [SerializeField] private GameObject avatarPrefab;

    [Header("Target")]
    [SerializeField] private string targetImageName = "BUPTLogo";

    [Header("Transform Offsets")]
    [SerializeField] private Vector3 positionOffset = Vector3.zero;
    [SerializeField] private Vector3 rotationOffsetEuler = new Vector3(0f, 180f, 0f);
    [SerializeField] private float scaleMultiplier = 0.2f;

    [Header("Debug")]
    [SerializeField] private bool showDebugOverlay = true;

    private readonly Dictionary<TrackableId, GameObject> spawnedAvatars = new Dictionary<TrackableId, GameObject>();
    private readonly Dictionary<TrackableId, TrackingState> lastTrackingStates = new Dictionary<TrackableId, TrackingState>();

    private string debugMessage = "ARLogoAvatarSpawner: Waiting for BUPTLogo.";
    private GUIStyle debugStyle;

    private void Awake()
    {
        if (trackedImageManager == null)
        {
            trackedImageManager = GetComponent<ARTrackedImageManager>();
        }
    }

    private void OnEnable()
    {
        if (trackedImageManager != null)
        {
            trackedImageManager.trackedImagesChanged += OnTrackedImagesChanged;
            SetDebugMessage($"ARLogoAvatarSpawner enabled. Waiting for image: {targetImageName}");
        }
        else
        {
            SetDebugMessage("ARLogoAvatarSpawner error: ARTrackedImageManager is not assigned.");
        }
    }

    private void OnDisable()
    {
        if (trackedImageManager != null)
        {
            trackedImageManager.trackedImagesChanged -= OnTrackedImagesChanged;
        }
    }

    private void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs eventArgs)
    {
        foreach (ARTrackedImage trackedImage in eventArgs.added)
        {
            SetDebugMessage($"Image added: {trackedImage.referenceImage.name}, state: {trackedImage.trackingState}");
            HandleTrackedImage(trackedImage);
        }

        foreach (ARTrackedImage trackedImage in eventArgs.updated)
        {
            HandleTrackedImage(trackedImage);
        }

        foreach (ARTrackedImage trackedImage in eventArgs.removed)
        {
            RemoveTrackedImage(trackedImage);
        }
    }

    private void HandleTrackedImage(ARTrackedImage trackedImage)
    {
        string imageName = trackedImage.referenceImage.name;
        TrackingState trackingState = trackedImage.trackingState;

        if (!lastTrackingStates.TryGetValue(trackedImage.trackableId, out TrackingState lastState) || lastState != trackingState)
        {
            lastTrackingStates[trackedImage.trackableId] = trackingState;
            SetDebugMessage($"Detected image: {imageName}, state: {trackingState}");
        }

        if (imageName != targetImageName)
        {
            SetDebugMessage($"Detected {imageName}, but waiting for {targetImageName}.");
            return;
        }

        GameObject avatar = GetOrCreateAvatar(trackedImage);
        if (avatar == null)
        {
            return;
        }

        bool isTracking = trackingState == TrackingState.Tracking;
        avatar.SetActive(isTracking);

        if (isTracking)
        {
            debugMessage = $"Tracking {targetImageName}. Avatar visible.";
            UpdateAvatarTransform(avatar, trackedImage.transform);
        }
        else
        {
            debugMessage = $"Found {targetImageName}, but state is {trackingState}. Avatar hidden.";
        }
    }

    private GameObject GetOrCreateAvatar(ARTrackedImage trackedImage)
    {
        if (spawnedAvatars.TryGetValue(trackedImage.trackableId, out GameObject existingAvatar))
        {
            return existingAvatar;
        }

        if (avatarPrefab == null)
        {
            Debug.LogError("ARLogoAvatarSpawner: AvatarPrefab is not assigned.");
            return null;
        }

        GameObject avatar = Instantiate(avatarPrefab, trackedImage.transform.position, trackedImage.transform.rotation);
        avatar.name = $"{avatarPrefab.name}_{targetImageName}";
        spawnedAvatars.Add(trackedImage.trackableId, avatar);
        SetDebugMessage($"Created avatar for {targetImageName}.");
        PlayInitialWave(avatar);

        return avatar;
    }

    private void PlayInitialWave(GameObject avatar)
    {
        AvatarController avatarController = avatar.GetComponent<AvatarController>();
        if (avatarController == null)
        {
            avatarController = avatar.GetComponentInChildren<AvatarController>(true);
        }

        if (avatarController == null)
        {
            Debug.LogWarning("ARLogoAvatarSpawner: AvatarController not found on spawned avatar. Initial wave skipped.");
            return;
        }

        avatarController.PlayWave();
        Debug.Log("ARLogoAvatarSpawner: Initial wave requested.");
    }

    private void UpdateAvatarTransform(GameObject avatar, Transform trackedImageTransform)
    {
        if (avatar == null)
        {
            return;
        }

        Quaternion rotationOffset = Quaternion.Euler(rotationOffsetEuler);

        avatar.transform.SetPositionAndRotation(
            trackedImageTransform.TransformPoint(positionOffset),
            trackedImageTransform.rotation * rotationOffset
        );

        avatar.transform.localScale = avatarPrefab.transform.localScale * scaleMultiplier;
    }

    private void RemoveTrackedImage(ARTrackedImage trackedImage)
    {
        if (!spawnedAvatars.TryGetValue(trackedImage.trackableId, out GameObject avatar))
        {
            return;
        }

        spawnedAvatars.Remove(trackedImage.trackableId);
        lastTrackingStates.Remove(trackedImage.trackableId);
        SetDebugMessage($"Image removed: {trackedImage.referenceImage.name}. Avatar destroyed.");

        if (avatar != null)
        {
            Destroy(avatar);
        }
    }

    private void SetDebugMessage(string message)
    {
        debugMessage = message;
        Debug.Log(message);
    }

    private void OnGUI()
    {
        if (!showDebugOverlay)
        {
            return;
        }

        if (debugStyle == null)
        {
            debugStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = Mathf.Max(24, Screen.height / 36),
                wordWrap = true
            };
            debugStyle.normal.textColor = Color.white;
        }

        float margin = Mathf.Max(16f, Screen.width * 0.02f);
        float width = Mathf.Min(Screen.width - margin * 2f, 900f);
        float height = Mathf.Max(120f, Screen.height * 0.16f);
        GUI.Box(new Rect(margin, margin, width, height), debugMessage, debugStyle);
    }
}
