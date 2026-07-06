using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public static class DigitalmanAvatarSetup
{
    private const string ModelPath = "Assets/Avatar/Models/Ch08_nonPBR.fbx";
    private const string PrefabPath = "Assets/Avatar/Prefabs/AvatarPrefab.prefab";
    private const string TargetImageName = "BUPTLogo";

    [MenuItem("Digitalman/Avatar/Create Ch08 Avatar Prefab")]
    public static void CreateAvatarPrefab()
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            Debug.LogError($"DigitalmanAvatarSetup: Could not find model at {ModelPath}.");
            return;
        }

        EnsureFolder("Assets/Avatar");
        EnsureFolder("Assets/Avatar/Prefabs");

        GameObject root = new GameObject("AvatarPrefab");
        GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        if (modelInstance == null)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("DigitalmanAvatarSetup: Failed to instantiate Ch08_nonPBR model.");
            return;
        }

        modelInstance.name = "Ch08_nonPBR";
        modelInstance.transform.SetParent(root.transform, false);
        modelInstance.transform.localPosition = Vector3.zero;
        modelInstance.transform.localRotation = Quaternion.identity;
        modelInstance.transform.localScale = Vector3.one;

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"DigitalmanAvatarSetup: Created {PrefabPath}.");
    }

    [MenuItem("Digitalman/Avatar/Setup Ch08 Avatar In Current Scene")]
    public static void SetupAvatarInCurrentScene()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            CreateAvatarPrefab();
        }

        GameObject avatarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (avatarPrefab == null)
        {
            Debug.LogError($"DigitalmanAvatarSetup: Could not load avatar prefab at {PrefabPath}.");
            return;
        }

        GameObject xrOrigin = GameObject.Find("XR Origin (Mobile AR)");
        if (xrOrigin == null)
        {
            Debug.LogError("DigitalmanAvatarSetup: Could not find XR Origin (Mobile AR) in the current scene.");
            return;
        }

        ARTrackedImageManager trackedImageManager = xrOrigin.GetComponent<ARTrackedImageManager>();
        if (trackedImageManager == null)
        {
            Debug.LogError("DigitalmanAvatarSetup: XR Origin (Mobile AR) does not have an ARTrackedImageManager.");
            return;
        }

        ARLogoAvatarSpawner avatarSpawner = xrOrigin.GetComponent<ARLogoAvatarSpawner>();
        if (avatarSpawner == null)
        {
            avatarSpawner = Undo.AddComponent<ARLogoAvatarSpawner>(xrOrigin);
        }

        SerializedObject serializedSpawner = new SerializedObject(avatarSpawner);
        serializedSpawner.FindProperty("trackedImageManager").objectReferenceValue = trackedImageManager;
        serializedSpawner.FindProperty("avatarPrefab").objectReferenceValue = avatarPrefab;
        serializedSpawner.FindProperty("targetImageName").stringValue = TargetImageName;
        serializedSpawner.FindProperty("positionOffset").vector3Value = Vector3.zero;
        serializedSpawner.FindProperty("rotationOffsetEuler").vector3Value = new Vector3(0f, 180f, 0f);
        serializedSpawner.FindProperty("scaleMultiplier").floatValue = 0.2f;
        serializedSpawner.FindProperty("showDebugOverlay").boolValue = true;
        serializedSpawner.ApplyModifiedProperties();
        avatarSpawner.enabled = true;

        ARLogoTestSpawner cubeSpawner = xrOrigin.GetComponent<ARLogoTestSpawner>();
        if (cubeSpawner != null)
        {
            cubeSpawner.enabled = false;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("DigitalmanAvatarSetup: Avatar spawner configured. ARLogoTestSpawner component was disabled, but the script and Cube prefab were kept.");
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
        string folder = Path.GetFileName(folderPath);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, folder);
    }
}
