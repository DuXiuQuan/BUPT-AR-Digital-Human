using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class MockARAvatarPreview : MonoBehaviour
{
    [Header("Preview Target")]
    [SerializeField] private Transform fakeLogoPlane;
    [SerializeField] private GameObject avatarPrefab;

    [Header("Avatar Transform")]
    [SerializeField] private Vector3 positionOffset = new Vector3(0f, 0.02f, 0f);
    [SerializeField] private Vector3 rotationOffsetEuler = new Vector3(0f, 180f, 0f);
    [SerializeField] private float scaleMultiplier = 0.2f;

    [Header("Preview Controls")]
    [SerializeField] private bool showAvatar = true;
    [SerializeField] private bool autoSpawnInEditor = true;

    private GameObject avatarInstance;
    private GameObject lastAvatarPrefab;
#if UNITY_EDITOR
    private bool editorUpdateQueued;
#endif

    private void OnEnable()
    {
#if UNITY_EDITOR
        SceneView.duringSceneGui += HandleSceneViewInput;
#endif
        TrySpawnOrUpdate();
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        SceneView.duringSceneGui -= HandleSceneViewInput;
#endif
        DestroyPreviewInstance();
    }

    private void OnDestroy()
    {
        DestroyPreviewInstance();
    }

    private void Update()
    {
        if (Application.isPlaying)
        {
            HandleHotkeys();
        }

        TrySpawnOrUpdate();
    }

    private void OnValidate()
    {
        scaleMultiplier = Mathf.Max(0f, scaleMultiplier);

        if (!isActiveAndEnabled)
        {
            return;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            QueueEditorUpdate();
            return;
        }
#endif

        TrySpawnOrUpdate();
    }

    [ContextMenu("Reset Preview Avatar")]
    public void ResetPreviewAvatar()
    {
        DestroyPreviewInstance();
        TrySpawnOrUpdate();
    }

    [ContextMenu("Toggle Preview Avatar")]
    public void TogglePreviewAvatar()
    {
        showAvatar = !showAvatar;
        TrySpawnOrUpdate();
    }

    private void HandleHotkeys()
    {
        if (WasResetPressed())
        {
            ResetPreviewAvatar();
        }

        if (WasTogglePressed())
        {
            TogglePreviewAvatar();
        }
    }

    private void TrySpawnOrUpdate()
    {
        if (fakeLogoPlane == null || avatarPrefab == null)
        {
            return;
        }

        if (avatarInstance == null && autoSpawnInEditor)
        {
            SpawnPreviewInstance();
        }

        if (avatarInstance == null)
        {
            return;
        }

        if (lastAvatarPrefab != avatarPrefab)
        {
            DestroyPreviewInstance();
            SpawnPreviewInstance();
        }

        ApplyPreviewTransform();
        avatarInstance.SetActive(showAvatar);
    }

    private void SpawnPreviewInstance()
    {
        avatarInstance = Instantiate(avatarPrefab);
        avatarInstance.name = $"{avatarPrefab.name}_MockPreview";
        avatarInstance.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        lastAvatarPrefab = avatarPrefab;
        ApplyPreviewTransform();
        avatarInstance.SetActive(showAvatar);
    }

    private void ApplyPreviewTransform()
    {
        if (avatarInstance == null || fakeLogoPlane == null)
        {
            return;
        }

        avatarInstance.transform.SetPositionAndRotation(
            fakeLogoPlane.TransformPoint(positionOffset),
            fakeLogoPlane.rotation * Quaternion.Euler(rotationOffsetEuler));

        avatarInstance.transform.localScale = avatarPrefab.transform.localScale * scaleMultiplier;
    }

    private void DestroyPreviewInstance()
    {
        if (avatarInstance == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(avatarInstance);
        }
        else
        {
            DestroyImmediate(avatarInstance);
        }

        avatarInstance = null;
        lastAvatarPrefab = null;
    }

    private bool WasResetPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.R))
        {
            return true;
        }
#endif

        return false;
    }

    private bool WasTogglePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.H))
        {
            return true;
        }
#endif

        return false;
    }

#if UNITY_EDITOR
    private void QueueEditorUpdate()
    {
        if (editorUpdateQueued)
        {
            return;
        }

        editorUpdateQueued = true;
        EditorApplication.delayCall += RunQueuedEditorUpdate;
    }

    private void RunQueuedEditorUpdate()
    {
        editorUpdateQueued = false;

        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        TrySpawnOrUpdate();
    }

    private void HandleSceneViewInput(SceneView sceneView)
    {
        if (Application.isPlaying || this == null || !isActiveAndEnabled)
        {
            return;
        }

        Event current = Event.current;
        if (current == null || current.type != EventType.KeyDown)
        {
            return;
        }

        if (current.keyCode == KeyCode.R)
        {
            ResetPreviewAvatar();
            current.Use();
        }
        else if (current.keyCode == KeyCode.H)
        {
            TogglePreviewAvatar();
            current.Use();
        }
    }
#endif
}
