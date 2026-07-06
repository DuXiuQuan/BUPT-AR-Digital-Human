using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class DigitalmanChatSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.scene";
    private const string ServerUrl = "http://10.21.164.69:3000/chat";
    private const string DoneMarkerPath = "Assets/Avatar/BackendChatUI.v4.scene-setup.done";

    static DigitalmanChatSetup()
    {
        EditorApplication.delayCall += AutoSetupOnce;
    }

    [MenuItem("Digitalman/Chat/Setup Backend Chat UI")]
    public static void SetupBackendChatUi()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != ScenePath)
        {
            activeScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        DisableHardcodedDemo();

        ChatClient chatClient = EnsureChatClient();
        EnsureEventSystem();

        Canvas canvas = EnsureCanvas();
        TMP_FontAsset chineseFontAsset = FindChineseTmpFontAsset();
        RectTransform panel = EnsurePanel(canvas.transform);
        TextMeshProUGUI replyText = EnsureReplyText(panel, chineseFontAsset);
        TMP_InputField inputField = EnsureInputField(panel, chineseFontAsset);
        Button sendButton = EnsureSendButton(panel, chineseFontAsset);
        ChatUI chatUi = EnsureChatUi(panel, chatClient, inputField, sendButton, replyText);
        UIHealthCheck healthCheck = EnsureHealthCheck(canvas.gameObject, inputField, sendButton, replyText);

        EditorUtility.SetDirty(chatClient);
        EditorUtility.SetDirty(chatUi);
        EditorUtility.SetDirty(healthCheck);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        WriteDoneMarker();

        Debug.Log("DigitalmanChatSetup: Backend chat UI is ready. Server URL: " + ServerUrl);
    }

    private static void AutoSetupOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != ScenePath)
        {
            return;
        }

        if (File.Exists(ToFullPath(DoneMarkerPath)) && GameObject.Find("ChatCanvas") != null && GameObject.Find("ChatClient") != null)
        {
            return;
        }

        SetupBackendChatUi();
    }

    private static ChatClient EnsureChatClient()
    {
        GameObject chatClientObject = GameObject.Find("ChatClient");
        if (chatClientObject == null)
        {
            chatClientObject = new GameObject("ChatClient");
        }

        ChatClient chatClient = chatClientObject.GetComponent<ChatClient>();
        if (chatClient == null)
        {
            chatClient = chatClientObject.AddComponent<ChatClient>();
        }

        SerializedObject serializedClient = new SerializedObject(chatClient);
        serializedClient.FindProperty("serverUrl").stringValue = ServerUrl;
        serializedClient.FindProperty("sessionId").stringValue = "demo";
        serializedClient.FindProperty("timeoutSeconds").intValue = 30;
        serializedClient.ApplyModifiedPropertiesWithoutUndo();

        return chatClient;
    }

    private static Canvas EnsureCanvas()
    {
        GameObject canvasObject = GameObject.Find("ChatCanvas");
        if (canvasObject == null)
        {
            canvasObject = new GameObject("ChatCanvas");
        }

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = canvasObject.AddComponent<Canvas>();
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 950;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = canvasObject.AddComponent<CanvasScaler>();
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        if (canvasObject.GetComponent<GraphicRaycaster>() == null)
        {
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        return canvas;
    }

    private static RectTransform EnsurePanel(Transform parent)
    {
        RectTransform panel = EnsureRectTransform("ChatPanel", parent);
        panel.anchorMin = new Vector2(0.04f, 0.02f);
        panel.anchorMax = new Vector2(0.96f, 0.26f);
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;

        Image image = panel.GetComponent<Image>();
        if (image == null)
        {
            image = panel.gameObject.AddComponent<Image>();
        }

        image.color = new Color(0f, 0f, 0f, 0.68f);
        image.raycastTarget = false;
        return panel;
    }

    private static TextMeshProUGUI EnsureReplyText(Transform parent, TMP_FontAsset fontAsset)
    {
        RectTransform rect = EnsureRectTransform("ReplyText", parent);
        rect.anchorMin = new Vector2(0.04f, 0.52f);
        rect.anchorMax = new Vector2(0.96f, 0.92f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = rect.GetComponent<TextMeshProUGUI>();
        if (text == null)
        {
            text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        }

        text.text = "\u8bf7\u8f93\u5165\u95ee\u9898";
        text.fontSize = 34f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        ApplyFont(text, fontAsset);

        return text;
    }

    private static TMP_InputField EnsureInputField(Transform parent, TMP_FontAsset fontAsset)
    {
        RectTransform root = EnsureRectTransform("ChatInputField", parent);
        root.anchorMin = new Vector2(0.04f, 0.12f);
        root.anchorMax = new Vector2(0.68f, 0.42f);
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        Image background = root.GetComponent<Image>();
        if (background == null)
        {
            background = root.gameObject.AddComponent<Image>();
        }

        background.color = Color.white;

        TMP_InputField inputField = root.GetComponent<TMP_InputField>();
        if (inputField == null)
        {
            inputField = root.gameObject.AddComponent<TMP_InputField>();
        }

        RectTransform textViewport = EnsureRectTransform("Text Area", root);
        textViewport.anchorMin = Vector2.zero;
        textViewport.anchorMax = Vector2.one;
        textViewport.offsetMin = new Vector2(18f, 4f);
        textViewport.offsetMax = new Vector2(-18f, -4f);

        RectTransform textRect = EnsureRectTransform("Text", textViewport);
        Stretch(textRect);

        TextMeshProUGUI text = textRect.GetComponent<TextMeshProUGUI>();
        if (text == null)
        {
            text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        }

        text.text = "";
        text.fontSize = 32f;
        text.color = Color.black;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        ApplyFont(text, fontAsset);

        RectTransform placeholderRect = EnsureRectTransform("Placeholder", textViewport);
        Stretch(placeholderRect);

        TextMeshProUGUI placeholder = placeholderRect.GetComponent<TextMeshProUGUI>();
        if (placeholder == null)
        {
            placeholder = placeholderRect.gameObject.AddComponent<TextMeshProUGUI>();
        }

        placeholder.text = "\u8bf7\u8f93\u5165\u95ee\u9898";
        placeholder.fontSize = 32f;
        placeholder.color = new Color(0.35f, 0.35f, 0.35f, 0.72f);
        placeholder.alignment = TextAlignmentOptions.MidlineLeft;
        placeholder.raycastTarget = false;
        ApplyFont(placeholder, fontAsset);

        inputField.textViewport = textViewport;
        inputField.textComponent = text;
        inputField.placeholder = placeholder;
        inputField.targetGraphic = background;
        inputField.interactable = true;
        inputField.readOnly = false;
        inputField.shouldHideMobileInput = false;
        inputField.shouldHideSoftKeyboard = false;
        inputField.lineType = TMP_InputField.LineType.SingleLine;

        return inputField;
    }

    private static Button EnsureSendButton(Transform parent, TMP_FontAsset fontAsset)
    {
        RectTransform rect = EnsureRectTransform("SendButton", parent);
        rect.anchorMin = new Vector2(0.72f, 0.12f);
        rect.anchorMax = new Vector2(0.96f, 0.42f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = rect.GetComponent<Image>();
        if (image == null)
        {
            image = rect.gameObject.AddComponent<Image>();
        }

        image.color = new Color(0.1f, 0.35f, 0.9f, 0.95f);

        Button button = rect.GetComponent<Button>();
        if (button == null)
        {
            button = rect.gameObject.AddComponent<Button>();
        }

        button.targetGraphic = image;

        RectTransform labelRect = EnsureRectTransform("Label", rect);
        Stretch(labelRect);

        TextMeshProUGUI label = labelRect.GetComponent<TextMeshProUGUI>();
        if (label == null)
        {
            label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        }

        label.text = "\u53d1\u9001";
        label.fontSize = 34f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        ApplyFont(label, fontAsset);

        return button;
    }

    private static ChatUI EnsureChatUi(RectTransform panel, ChatClient chatClient, TMP_InputField inputField, Button sendButton, TextMeshProUGUI replyText)
    {
        ChatUI chatUi = panel.GetComponent<ChatUI>();
        if (chatUi == null)
        {
            chatUi = panel.gameObject.AddComponent<ChatUI>();
        }

        SerializedObject serializedUi = new SerializedObject(chatUi);
        serializedUi.FindProperty("chatClient").objectReferenceValue = chatClient;
        serializedUi.FindProperty("avatarController").objectReferenceValue = null;
        serializedUi.FindProperty("inputField").objectReferenceValue = inputField;
        serializedUi.FindProperty("sendButton").objectReferenceValue = sendButton;
        serializedUi.FindProperty("replyText").objectReferenceValue = replyText;
        serializedUi.FindProperty("minimumTalkingSeconds").floatValue = 5f;
        serializedUi.FindProperty("maximumTalkingSeconds").floatValue = 8f;
        serializedUi.FindProperty("estimatedCharactersPerSecond").floatValue = 10f;
        serializedUi.ApplyModifiedPropertiesWithoutUndo();

        return chatUi;
    }

    private static UIHealthCheck EnsureHealthCheck(GameObject canvasObject, TMP_InputField inputField, Button sendButton, TextMeshProUGUI replyText)
    {
        UIHealthCheck healthCheck = canvasObject.GetComponent<UIHealthCheck>();
        if (healthCheck == null)
        {
            healthCheck = canvasObject.AddComponent<UIHealthCheck>();
        }

        SerializedObject serializedHealthCheck = new SerializedObject(healthCheck);
        serializedHealthCheck.FindProperty("inputField").objectReferenceValue = inputField;
        serializedHealthCheck.FindProperty("sendButton").objectReferenceValue = sendButton;
        serializedHealthCheck.FindProperty("replyText").objectReferenceValue = replyText;
        serializedHealthCheck.FindProperty("showOverlay").boolValue = false;
        serializedHealthCheck.ApplyModifiedPropertiesWithoutUndo();

        return healthCheck;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindObjectOfType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

        if (eventSystem.GetComponent<StandaloneInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }
    }

    private static void DisableHardcodedDemo()
    {
        GameObject demoObject = GameObject.Find("HardcodedTextInteractionDemo");
        if (demoObject != null)
        {
            demoObject.SetActive(false);
            EditorUtility.SetDirty(demoObject);
        }
    }

    private static RectTransform EnsureRectTransform(string objectName, Transform parent)
    {
        Transform existing = parent.Find(objectName);
        GameObject gameObject = existing != null ? existing.gameObject : new GameObject(objectName);
        gameObject.transform.SetParent(parent, false);

        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        if (rectTransform == null)
        {
            rectTransform = gameObject.AddComponent<RectTransform>();
        }

        return rectTransform;
    }

    private static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private static TMP_FontAsset FindChineseTmpFontAsset()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Fonts/TMP"))
        {
            Debug.LogWarning("DigitalmanChatSetup: Assets/Fonts/TMP does not exist. Import Noto Sans SC or Source Han Sans, then create a TMP Font Asset there.");
            return null;
        }

        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets/Fonts/TMP" });
        if (guids.Length == 0)
        {
            Debug.LogWarning("DigitalmanChatSetup: No TMP Font Asset found under Assets/Fonts/TMP. Import Noto Sans SC or Source Han Sans and create a TMP Font Asset to fix Chinese boxes.");
            return null;
        }

        string path = guids
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(GetFontPreference)
            .ThenBy(assetPath => assetPath)
            .First();

        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        Debug.Log("DigitalmanChatSetup: Using TMP font asset: " + path);
        return fontAsset;
    }

    private static void ApplyFont(TextMeshProUGUI text, TMP_FontAsset fontAsset)
    {
        if (text != null && fontAsset != null)
        {
            text.font = fontAsset;
        }
    }

    private static int GetFontPreference(string assetPath)
    {
        string lowerPath = assetPath.ToLowerInvariant();
        if (lowerPath.Contains("noto") || lowerPath.Contains("sourcehan") || lowerPath.Contains("siyuan") || lowerPath.Contains("思源"))
        {
            return 0;
        }

        if (lowerPath.Contains("simhei") || lowerPath.Contains("msyh"))
        {
            return 1;
        }

        if (lowerPath.Contains("simsun"))
        {
            return 2;
        }

        return 3;
    }

    private static void WriteDoneMarker()
    {
        string fullPath = ToFullPath(DoneMarkerPath);
        string directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(fullPath, "done");
        AssetDatabase.ImportAsset(DoneMarkerPath);
    }

    private static string ToFullPath(string assetPath)
    {
        return Path.GetFullPath(assetPath);
    }
}
