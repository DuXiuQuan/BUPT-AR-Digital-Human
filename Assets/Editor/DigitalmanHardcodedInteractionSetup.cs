using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DigitalmanHardcodedInteractionSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.scene";
    private const string ObjectName = "HardcodedTextInteractionDemo";
    private const string DoneMarkerPath = "Assets/Avatar/HardcodedTextInteractionDemo.scene-setup.done";

    static DigitalmanHardcodedInteractionSetup()
    {
        EditorApplication.delayCall += AutoSetupOnce;
    }

    [MenuItem("Digitalman/Text Interaction/Setup Hardcoded Demo")]
    public static void SetupHardcodedDemo()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != ScenePath)
        {
            activeScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        GameObject demoObject = GameObject.Find(ObjectName);
        if (demoObject == null)
        {
            demoObject = new GameObject(ObjectName);
        }

        if (demoObject.GetComponent<HardcodedTextInteractionDemo>() == null)
        {
            demoObject.AddComponent<HardcodedTextInteractionDemo>();
        }

        EditorUtility.SetDirty(demoObject);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        WriteDoneMarker();
        Debug.Log($"DigitalmanHardcodedInteractionSetup: Added {ObjectName} to {ScenePath}");
    }

    private static void AutoSetupOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ToFullPath(DoneMarkerPath)))
        {
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != ScenePath)
        {
            return;
        }

        SetupHardcodedDemo();
    }

    private static void WriteDoneMarker()
    {
        string fullPath = ToFullPath(DoneMarkerPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
        File.WriteAllText(fullPath, "done");
        AssetDatabase.ImportAsset(DoneMarkerPath);
    }

    private static string ToFullPath(string assetPath)
    {
        return Path.GetFullPath(assetPath);
    }
}
