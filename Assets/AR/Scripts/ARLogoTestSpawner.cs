using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARLogoTestSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ARTrackedImageManager trackedImageManager;
    [SerializeField] private GameObject testCubePrefab;

    [Header("Target")]
    [SerializeField] private string targetImageName = "BUPTLogo";

    [Header("Transform Offsets")]
    [SerializeField] private Vector3 positionOffset = Vector3.zero;
    [SerializeField] private Vector3 rotationOffsetEuler = Vector3.zero;
    [SerializeField] private float scaleMultiplier = 1f;

    [Header("Debug")]
    [SerializeField] private bool showDebugOverlay = true;

    private readonly Dictionary<TrackableId, GameObject> spawnedCubes = new Dictionary<TrackableId, GameObject>();
    private readonly Dictionary<TrackableId, TrackingState> lastTrackingStates = new Dictionary<TrackableId, TrackingState>();

    private string debugMessage = "ARLogoTestSpawner: Waiting for BUPTLogo.";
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
            SetDebugMessage($"ARLogoTestSpawner enabled. Waiting for image: {targetImageName}");
        }
        else
        {
            SetDebugMessage("ARLogoTestSpawner error: ARTrackedImageManager is not assigned.");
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

        if (trackedImage.referenceImage.name != targetImageName)
        {
            SetDebugMessage($"Detected {imageName}, but waiting for {targetImageName}.");
            return;
        }

        GameObject cube = GetOrCreateCube(trackedImage);
        if (cube == null)
        {
            return;
        }

        bool isTracking = trackedImage.trackingState == TrackingState.Tracking;

        cube.SetActive(isTracking);

        if (isTracking)
        {
            debugMessage = $"Tracking {targetImageName}. Cube visible.";
            UpdateCubeTransform(cube, trackedImage.transform);
        }
        else
        {
            debugMessage = $"Found {targetImageName}, but state is {trackingState}. Cube hidden.";
        }
    }

    private GameObject GetOrCreateCube(ARTrackedImage trackedImage)
    {
        if (spawnedCubes.TryGetValue(trackedImage.trackableId, out GameObject existingCube))
        {
            return existingCube;
        }

        if (testCubePrefab == null)
        {
            Debug.LogError("ARLogoTestSpawner: TestCubePrefab is not assigned.");
            return null;
        }

        GameObject cube = Instantiate(testCubePrefab, trackedImage.transform.position, trackedImage.transform.rotation);
        cube.name = $"{testCubePrefab.name}_{targetImageName}";
        spawnedCubes.Add(trackedImage.trackableId, cube);
        SetDebugMessage($"Created cube for {targetImageName}.");

        return cube;
    }

    private void UpdateCubeTransform(GameObject cube, Transform trackedImageTransform)
    {
        if (cube == null)
        {
            return;
        }

        Quaternion rotationOffset = Quaternion.Euler(rotationOffsetEuler);

        cube.transform.SetPositionAndRotation(
            trackedImageTransform.TransformPoint(positionOffset),
            trackedImageTransform.rotation * rotationOffset
        );

        cube.transform.localScale = testCubePrefab.transform.localScale * scaleMultiplier;
    }

    private void RemoveTrackedImage(ARTrackedImage trackedImage)
    {
        if (!spawnedCubes.TryGetValue(trackedImage.trackableId, out GameObject cube))
        {
            return;
        }

        spawnedCubes.Remove(trackedImage.trackableId);
        lastTrackingStates.Remove(trackedImage.trackableId);
        SetDebugMessage($"Image removed: {trackedImage.referenceImage.name}. Cube destroyed.");

        if (cube != null)
        {
            Destroy(cube);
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
