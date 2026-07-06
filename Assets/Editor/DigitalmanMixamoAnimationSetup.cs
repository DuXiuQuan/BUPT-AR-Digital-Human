using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class DigitalmanMixamoAnimationSetup
{
    private const string MainModelPath = "Assets/Avatar/Models/Ch08_nonPBR.fbx";
    private const string AvatarPrefabPath = "Assets/Avatar/Prefabs/AvatarPrefab.prefab";
    private const string IdlePath = "Assets/Avatar/Animations/Mixamo/Idle.fbx";
    private const string WavingPath = "Assets/Avatar/Animations/Mixamo/Waving.fbx";
    private const string TalkingPath = "Assets/Avatar/Animations/Mixamo/Talking.fbx";
    private const string ControllerFolder = "Assets/Avatar/Animations/Controllers";
    private const string ControllerPath = ControllerFolder + "/AvatarAnimatorController.controller";
    private const string ReportPath = "Assets/Avatar/Animations/Mixamo/AvatarAnimatorControllerSetupReport.txt";
    private const string DoneMarkerPath = "Assets/Avatar/Animations/Mixamo/AvatarAnimatorControllerSetup.v2.done";

    static DigitalmanMixamoAnimationSetup()
    {
        EditorApplication.delayCall += AutoSetupOnce;
    }

    [MenuItem("Digitalman/Avatar Animations/Setup Avatar Animator Controller")]
    public static void SetupAvatarAnimatorController()
    {
        var report = new StringBuilder();
        report.AppendLine("Mixamo animation setup report");
        report.AppendLine();

        EnsureFolder(ControllerFolder);

        Avatar sourceAvatar = LoadSourceAvatar();
        ConfigureAnimationImporter(IdlePath, "Idle", true, sourceAvatar, report);
        ConfigureAnimationImporter(WavingPath, "Waving", false, sourceAvatar, report);
        ConfigureAnimationImporter(TalkingPath, "Talking", true, sourceAvatar, report);

        AnimationClip idleClip = LoadAnimationClip(IdlePath, "Idle");
        AnimationClip wavingClip = LoadAnimationClip(WavingPath, "Waving");
        AnimationClip talkingClip = LoadAnimationClip(TalkingPath, "Talking");
        AnimatorController controller = CreateOrUpdateController(idleClip, wavingClip, talkingClip, report);
        ConfigureAvatarPrefabAnimator(sourceAvatar, controller, report);

        WriteTextAsset(ReportPath, report.ToString());
        WriteTextAsset(DoneMarkerPath, "done");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"DigitalmanMixamoAnimationSetup: Animator controller setup complete. Report: {ReportPath}");
    }

    private static void AutoSetupOnce()
    {
        if (File.Exists(ToFullPath(DoneMarkerPath)))
        {
            return;
        }

        if (!File.Exists(ToFullPath(IdlePath)) || !File.Exists(ToFullPath(WavingPath)) || !File.Exists(ToFullPath(TalkingPath)))
        {
            return;
        }

        SetupAvatarAnimatorController();
    }

    private static Avatar LoadSourceAvatar()
    {
        Avatar sourceAvatar = AssetDatabase.LoadAllAssetsAtPath(MainModelPath)
            .OfType<Avatar>()
            .FirstOrDefault();

        if (sourceAvatar == null)
        {
            throw new FileNotFoundException($"Could not find humanoid Avatar in {MainModelPath}");
        }

        return sourceAvatar;
    }

    private static void ConfigureAnimationImporter(
        string path,
        string clipName,
        bool loopTime,
        Avatar sourceAvatar,
        StringBuilder report)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            throw new FileNotFoundException($"Could not load ModelImporter for {path}");
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = sourceAvatar;
        importer.importAnimation = true;

        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.clipAnimations;
        }

        if (clips == null || clips.Length == 0)
        {
            report.AppendLine($"WARNING: No animation clips found in {path}");
        }
        else
        {
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].name = clipName;
                clips[i].loopTime = loopTime;
                clips[i].loopPose = loopTime;

                clips[i].lockRootRotation = true;
                clips[i].keepOriginalOrientation = false;

                clips[i].lockRootHeightY = true;
                clips[i].keepOriginalPositionY = false;

                clips[i].lockRootPositionXZ = true;
                clips[i].keepOriginalPositionXZ = false;
            }

            importer.clipAnimations = clips;
        }

        importer.SaveAndReimport();

        report.AppendLine($"{clipName}:");
        report.AppendLine($"  Path: {path}");
        report.AppendLine("  Rig: Humanoid");
        report.AppendLine($"  Avatar Definition: Copy From Other Avatar ({sourceAvatar.name})");
        report.AppendLine($"  Loop Time: {loopTime}");
        report.AppendLine("  Root Rotation / Position Y / Position XZ: Bake Into Pose");
        report.AppendLine();
    }

    private static AnimationClip LoadAnimationClip(string path, string clipName)
    {
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(candidate => candidate.name == clipName);

        if (clip == null)
        {
            clip = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(candidate => !candidate.name.StartsWith("__preview__", System.StringComparison.Ordinal));
        }

        if (clip == null)
        {
            throw new FileNotFoundException($"Could not find animation clip in {path}");
        }

        return clip;
    }

    private static AnimatorController CreateOrUpdateController(
        AnimationClip idleClip,
        AnimationClip wavingClip,
        AnimationClip talkingClip,
        StringBuilder report)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        ResetParameters(controller);
        controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        ClearStateMachine(stateMachine);

        AnimatorState idleState = stateMachine.AddState("Idle", new Vector3(280f, 80f, 0f));
        AnimatorState waveState = stateMachine.AddState("Wave", new Vector3(560f, 80f, 0f));
        AnimatorState talkingState = stateMachine.AddState("Talking", new Vector3(280f, 240f, 0f));

        idleState.motion = idleClip;
        waveState.motion = wavingClip;
        talkingState.motion = talkingClip;
        idleState.speed = 1f;
        waveState.speed = 0.6f;
        talkingState.speed = 0.85f;
        stateMachine.defaultState = idleState;

        AnimatorStateTransition anyToWave = stateMachine.AddAnyStateTransition(waveState);
        anyToWave.hasExitTime = false;
        anyToWave.exitTime = 0f;
        anyToWave.duration = 0.1f;
        anyToWave.canTransitionToSelf = false;
        anyToWave.AddCondition(AnimatorConditionMode.If, 0f, "Wave");

        AnimatorStateTransition idleToTalking = idleState.AddTransition(talkingState);
        idleToTalking.hasExitTime = false;
        idleToTalking.exitTime = 0f;
        idleToTalking.duration = 0.15f;
        idleToTalking.AddCondition(AnimatorConditionMode.If, 0f, "IsTalking");

        AnimatorStateTransition talkingToIdle = talkingState.AddTransition(idleState);
        talkingToIdle.hasExitTime = false;
        talkingToIdle.exitTime = 0f;
        talkingToIdle.duration = 0.15f;
        talkingToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsTalking");

        AnimatorStateTransition waveToIdle = waveState.AddTransition(idleState);
        waveToIdle.hasExitTime = true;
        waveToIdle.exitTime = 0.95f;
        waveToIdle.duration = 0.15f;

        EditorUtility.SetDirty(controller);

        report.AppendLine("Animator Controller:");
        report.AppendLine($"  Path: {ControllerPath}");
        report.AppendLine("  States: Idle, Wave, Talking");
        report.AppendLine("  Default State: Idle");
        report.AppendLine("  State Speed: Idle 1.0, Wave 0.6, Talking 0.85");
        report.AppendLine("  Parameters: Trigger Wave, Bool IsTalking");
        report.AppendLine("  Any State -> Wave: Has Exit Time false, Duration 0.10, Condition Wave");
        report.AppendLine("  Idle -> Talking: Has Exit Time false, Duration 0.15, Condition IsTalking true");
        report.AppendLine("  Talking -> Idle: Has Exit Time false, Duration 0.15, Condition IsTalking false");
        report.AppendLine("  Wave -> Idle: Has Exit Time true, Exit Time 0.95, Duration 0.15, Conditions none");
        report.AppendLine();

        return controller;
    }

    private static void ConfigureAvatarPrefabAnimator(
        Avatar sourceAvatar,
        RuntimeAnimatorController controller,
        StringBuilder report)
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(AvatarPrefabPath);
        try
        {
            Animator animator = prefabRoot.GetComponent<Animator>();
            if (animator == null)
            {
                animator = prefabRoot.AddComponent<Animator>();
            }

            animator.avatar = sourceAvatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            AvatarController avatarController = prefabRoot.GetComponent<AvatarController>();
            if (avatarController == null)
            {
                avatarController = prefabRoot.AddComponent<AvatarController>();
            }

            SerializedObject serializedAvatarController = new SerializedObject(avatarController);
            serializedAvatarController.FindProperty("animator").objectReferenceValue = animator;
            serializedAvatarController.FindProperty("waveTriggerName").stringValue = "Wave";
            serializedAvatarController.FindProperty("talkingBoolName").stringValue = "IsTalking";
            serializedAvatarController.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(animator);
            EditorUtility.SetDirty(avatarController);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, AvatarPrefabPath);

            report.AppendLine("Avatar Prefab:");
            report.AppendLine($"  Path: {AvatarPrefabPath}");
            report.AppendLine("  Animator: configured on prefab root");
            report.AppendLine("  AvatarController: configured on prefab root");
            report.AppendLine("  Apply Root Motion: false");
            report.AppendLine();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static void ResetParameters(AnimatorController controller)
    {
        foreach (AnimatorControllerParameter parameter in controller.parameters.ToArray())
        {
            controller.RemoveParameter(parameter);
        }
    }

    private static void ClearStateMachine(AnimatorStateMachine stateMachine)
    {
        foreach (ChildAnimatorState state in stateMachine.states.ToArray())
        {
            stateMachine.RemoveState(state.state);
        }

        foreach (AnimatorStateTransition transition in stateMachine.anyStateTransitions.ToArray())
        {
            stateMachine.RemoveAnyStateTransition(transition);
        }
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

    private static void WriteTextAsset(string path, string content)
    {
        string fullPath = ToFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
        File.WriteAllText(fullPath, content, Encoding.UTF8);
        AssetDatabase.ImportAsset(path);
    }

    private static string ToFullPath(string assetPath)
    {
        return Path.GetFullPath(assetPath);
    }
}
