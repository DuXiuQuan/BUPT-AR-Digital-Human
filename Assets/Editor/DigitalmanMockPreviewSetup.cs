using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DigitalmanMockPreviewSetup
{
    private const string ScenePath = "Assets/Scenes/MockAvatarPreview.unity";
    private const string AvatarPrefabPath = "Assets/Avatar/Prefabs/AvatarPrefab.prefab";
    private const string LogoTexturePath = "Assets/AR/Markers/BUPT_LOGO.png";
    private const string MaterialPath = "Assets/AR/Materials/FakeBUPTLogoPlane_Mock.mat";

    [MenuItem("Digitalman/Mock Preview/Create Or Update Mock Avatar Preview Scene")]
    public static void CreateOrUpdateMockPreviewScene()
    {
        EditorSceneManager.SaveOpenScenes();

        EnsureFolder("Assets/AR/Materials");
        EnsureFolder("Assets/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "MockAvatarPreview";

        CreateCamera();
        CreateLight();

        GameObject fakeLogoPlane = CreateFakeLogoPlane();
        GameObject controller = new GameObject("MockARPreviewController");
        var preview = controller.AddComponent<MockARAvatarPreview>();
        ConfigurePreview(preview, fakeLogoPlane.transform);

        EditorSceneManager.SaveScene(scene, ScenePath);
        RemoveMockSceneFromBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"DigitalmanMockPreviewSetup: Created mock preview scene at {ScenePath}.");
    }

    private static void CreateCamera()
    {
        var cameraObject = new GameObject("Mock Preview Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 1.2f, -2.2f);
        cameraObject.transform.rotation = Quaternion.Euler(60f, 0f, 0f);

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 50f;
    }

    private static void CreateLight()
    {
        var lightObject = new GameObject("Directional Light");
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1f;
    }

    private static GameObject CreateFakeLogoPlane()
    {
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "FakeBUPTLogoPlane";
        plane.transform.position = Vector3.zero;
        plane.transform.rotation = Quaternion.identity;
        plane.transform.localScale = new Vector3(0.02f, 1f, 0.02f);

        var renderer = plane.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = CreateOrUpdateLogoMaterial();
        }

        return plane;
    }

    private static Material CreateOrUpdateLogoMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        Texture2D logoTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoTexturePath);
        if (logoTexture != null)
        {
            material.mainTexture = logoTexture;
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ConfigurePreview(MockARAvatarPreview preview, Transform fakeLogoPlane)
    {
        GameObject avatarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPrefabPath);
        var serializedPreview = new SerializedObject(preview);

        serializedPreview.FindProperty("fakeLogoPlane").objectReferenceValue = fakeLogoPlane;
        serializedPreview.FindProperty("avatarPrefab").objectReferenceValue = avatarPrefab;
        serializedPreview.FindProperty("positionOffset").vector3Value = new Vector3(0f, 0.02f, 0f);
        serializedPreview.FindProperty("rotationOffsetEuler").vector3Value = new Vector3(0f, 180f, 0f);
        serializedPreview.FindProperty("scaleMultiplier").floatValue = 0.2f;
        serializedPreview.FindProperty("showAvatar").boolValue = true;
        serializedPreview.FindProperty("autoSpawnInEditor").boolValue = true;
        serializedPreview.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void RemoveMockSceneFromBuildSettings()
    {
        EditorBuildSettings.scenes = EditorBuildSettings.scenes
            .Where(scene => scene.path != ScenePath)
            .ToArray();
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
        string folderName = Path.GetFileName(folderPath);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, folderName);
    }
}
