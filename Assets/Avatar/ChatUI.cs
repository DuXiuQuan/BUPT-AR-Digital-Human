using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

public class ChatUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ChatClient chatClient;
    [SerializeField] private AvatarController avatarController;
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button sendButton;
    [SerializeField] private TextMeshProUGUI replyText;
    [SerializeField] private AudioSource audioSource;

    [Header("Talking")]
    [SerializeField, Range(4f, 10f)] private float minimumTalkingSeconds = 5f;
    [SerializeField, Range(5f, 12f)] private float maximumTalkingSeconds = 8f;
    [SerializeField, Range(6f, 20f)] private float estimatedCharactersPerSecond = 10f;
    [SerializeField, Range(0f, 2f)] private float waveAudioDelaySeconds = 0.8f;

    private Coroutine talkingRoutine;
    private Coroutine audioRoutine;
    private float activeTalkingSeconds = 5f;

    private void Awake()
    {
        NormalizeTalkingSettings();
        ResolveReferences();
        ConfigureUiInteraction();
    }

    private void OnEnable()
    {
        ConfigureUiInteraction();

        if (sendButton != null)
        {
            sendButton.onClick.AddListener(OnSendClicked);
        }
    }

    private void OnDisable()
    {
        if (sendButton != null)
        {
            sendButton.onClick.RemoveListener(OnSendClicked);
        }

        StopAudioRoutine();
        StopTalkingRoutine();
    }

    private void Update()
    {
        ActivateInputFieldOnPointerDown();
    }

    private void OnValidate()
    {
        NormalizeTalkingSettings();

        if (chatClient == null)
        {
            chatClient = FindObjectOfType<ChatClient>();
        }

        if (inputField == null)
        {
            inputField = GetComponentInChildren<TMP_InputField>(true);
        }

        if (sendButton == null)
        {
            sendButton = GetComponentInChildren<Button>(true);
        }

        if (replyText == null)
        {
            replyText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (audioSource == null)
        {
            audioSource = GetComponentInChildren<AudioSource>(true);
        }
    }

    private void OnSendClicked()
    {
        ResolveReferences();

        if (chatClient == null)
        {
            ShowError("ChatClient is not assigned.");
            return;
        }

        if (inputField == null)
        {
            ShowError("TMP_InputField is not assigned.");
            return;
        }

        string message = inputField.text.Trim();
        if (string.IsNullOrEmpty(message))
        {
            Debug.Log("ChatUI: Empty message skipped.");
            return;
        }

        inputField.text = string.Empty;
        SetSendButtonInteractable(false);
        SetInputFieldInteractable(true);
        SetReplyText("\u601d\u8003\u4e2d...");

        Debug.Log($"ChatUI: Sending message. Length={message.Length}");

        chatClient.SendMessageToBot(
            message,
            OnChatSuccess,
            OnChatError);
    }

    private void OnChatSuccess(ChatResponse response)
    {
        Debug.Log($"ChatUI: Chat success. Action={response.action}");

        HandleBotResponse(response);
        SetSendButtonInteractable(true);
        SetInputFieldInteractable(true);
    }

    public void HandleBotResponse(ChatResponse response, string recognizedText = "")
    {
        if (response == null)
        {
            ShowError("Chat response is empty.");
            ResetAvatarToIdle();
            return;
        }

        string displayText = response.reply;
        if (!string.IsNullOrWhiteSpace(recognizedText))
        {
            displayText = "\u6211\u8bf4\uff1a" + recognizedText.Trim() + "\n\u6570\u5b57\u4eba\uff1a" + response.reply;
        }

        SetReplyText(displayText);
        ApplyAvatarAction(response.action, response.reply, response.audioUrl);
    }

    public void ShowStatus(string status)
    {
        SetReplyText(status);
    }

    public void ShowExternalError(string error)
    {
        ShowError(error);
        ResetAvatarToIdle();
    }

    private void OnChatError(string error)
    {
        Debug.LogError($"ChatUI: Chat failed. {error}");

        SetReplyText("\u8bf7\u6c42\u5931\u8d25\uff1a" + error);
        StopAudioRoutine();
        StopTalkingRoutine();

        ResetAvatarToIdle();

        SetSendButtonInteractable(true);
        SetInputFieldInteractable(true);
    }

    private void ApplyAvatarAction(string action, string reply, string audioUrl)
    {
        AvatarController controller = ResolveAvatarController();
        if (controller == null)
        {
            Debug.LogWarning("ChatUI: AvatarController not found. Action skipped.");
            return;
        }

        string normalizedAction = string.IsNullOrWhiteSpace(action) ? "talk" : action.Trim().ToLowerInvariant();

        switch (normalizedAction)
        {
            case "wave":
                StopAudioRoutine();
                StopTalkingRoutine();
                controller.PlayWave();
                PlayResponseAudioIfAvailable(controller, audioUrl, waveAudioDelaySeconds);
                break;

            case "idle":
                StopAudioRoutine();
                StopTalkingRoutine();
                if (!PlayResponseAudioIfAvailable(controller, audioUrl, 0f))
                {
                    controller.ResetToIdle();
                }
                break;

            case "talk":
            default:
                if (normalizedAction != "talk")
                {
                    Debug.LogWarning($"ChatUI: Unknown action '{action}', defaulting to talk.");
                }

                if (!PlayResponseAudioIfAvailable(controller, audioUrl, 0f))
                {
                    StartTalkingForReply(controller, reply);
                }
                break;
        }
    }

    private bool PlayResponseAudioIfAvailable(AvatarController controller, string audioUrl, float startDelaySeconds)
    {
        if (string.IsNullOrWhiteSpace(audioUrl))
        {
            Debug.Log("ChatUI: No audioUrl in response. Using action fallback.");
            return false;
        }

        StopAudioRoutine();
        StopTalkingRoutine();
        audioRoutine = StartCoroutine(PlayResponseAudioRoutine(controller, audioUrl.Trim(), startDelaySeconds));
        return true;
    }

    private IEnumerator PlayResponseAudioRoutine(AvatarController controller, string audioUrl, float startDelaySeconds)
    {
        ResolveAudioSource();

        if (audioSource == null)
        {
            Debug.LogWarning("ChatUI: AudioSource is missing. Falling back to estimated talking duration.");
            StartTalkingForReply(controller, replyText != null ? replyText.text : string.Empty);
            audioRoutine = null;
            yield break;
        }

        Debug.Log($"ChatUI: Downloading TTS audio from {audioUrl}");

        using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(audioUrl, AudioType.MPEG))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError
                || request.result == UnityWebRequest.Result.ProtocolError
                || request.result == UnityWebRequest.Result.DataProcessingError)
            {
                Debug.LogError($"ChatUI: Audio download failed. Code={request.responseCode}, Error={request.error}");
                StartTalkingForReply(controller, replyText != null ? replyText.text : string.Empty);
                audioRoutine = null;
                yield break;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
            if (clip == null)
            {
                Debug.LogError("ChatUI: Downloaded audio clip is null.");
                StartTalkingForReply(controller, replyText != null ? replyText.text : string.Empty);
                audioRoutine = null;
                yield break;
            }

            if (startDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(startDelaySeconds);
            }

            audioSource.Stop();
            audioSource.clip = clip;

            if (controller != null)
            {
                controller.StartTalking();
            }

            audioSource.Play();
            Debug.Log($"ChatUI: TTS audio playing. Length={clip.length:0.00}s");

            yield return new WaitWhile(() => audioSource != null && audioSource.isPlaying);

            if (controller != null)
            {
                controller.StopTalking();
            }

            audioRoutine = null;
            Debug.Log("ChatUI: TTS audio finished.");
        }
    }

    private void StartTalkingForReply(AvatarController controller, string reply)
    {
        StopTalkingRoutine();
        activeTalkingSeconds = CalculateTalkingSeconds(reply);
        controller.StartTalking();
        talkingRoutine = StartCoroutine(StopTalkingAfterDelay(controller));
        Debug.Log($"ChatUI: Talking will continue for {activeTalkingSeconds:0.0} seconds.");
    }

    private IEnumerator StopTalkingAfterDelay(AvatarController controller)
    {
        yield return new WaitForSeconds(activeTalkingSeconds);

        if (controller != null)
        {
            controller.StopTalking();
        }

        talkingRoutine = null;
    }

    private void StopTalkingRoutine()
    {
        if (talkingRoutine != null)
        {
            StopCoroutine(talkingRoutine);
            talkingRoutine = null;
        }
    }

    private void StopAudioRoutine()
    {
        if (audioRoutine != null)
        {
            StopCoroutine(audioRoutine);
            audioRoutine = null;
        }

        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }

    private float CalculateTalkingSeconds(string reply)
    {
        NormalizeTalkingSettings();

        if (string.IsNullOrEmpty(reply))
        {
            return minimumTalkingSeconds;
        }

        float estimatedSeconds = reply.Length / estimatedCharactersPerSecond;
        return Mathf.Clamp(estimatedSeconds, minimumTalkingSeconds, maximumTalkingSeconds);
    }

    private void NormalizeTalkingSettings()
    {
        maximumTalkingSeconds = Mathf.Max(maximumTalkingSeconds, minimumTalkingSeconds);
        estimatedCharactersPerSecond = Mathf.Max(estimatedCharactersPerSecond, 1f);
        activeTalkingSeconds = Mathf.Clamp(activeTalkingSeconds, minimumTalkingSeconds, maximumTalkingSeconds);
    }

    private void ResolveReferences()
    {
        if (chatClient == null)
        {
            chatClient = FindObjectOfType<ChatClient>();
        }

        if (avatarController == null)
        {
            ResolveAvatarController();
        }

        ResolveAudioSource();
    }

    private void ConfigureUiInteraction()
    {
        EnsureEventSystem();
        EnsureCanvasRaycaster();

        if (inputField != null)
        {
            inputField.interactable = true;
            inputField.readOnly = false;
            inputField.shouldHideMobileInput = false;
            inputField.shouldHideSoftKeyboard = false;

            if (inputField.targetGraphic != null)
            {
                inputField.targetGraphic.raycastTarget = true;
            }

            if (inputField.textComponent != null)
            {
                inputField.textComponent.raycastTarget = false;
            }

            if (inputField.placeholder is Graphic placeholderGraphic)
            {
                placeholderGraphic.raycastTarget = false;
            }
        }

        if (replyText != null)
        {
            replyText.raycastTarget = false;
        }

        if (sendButton != null)
        {
            sendButton.interactable = true;

            if (sendButton.targetGraphic != null)
            {
                sendButton.targetGraphic.raycastTarget = true;
            }

            TextMeshProUGUI[] buttonLabels = sendButton.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI label in buttonLabels)
            {
                label.raycastTarget = false;
            }
        }

        Image panelImage = GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.raycastTarget = false;
        }
    }

    private void ActivateInputFieldOnPointerDown()
    {
        if (inputField == null || !inputField.interactable || inputField.readOnly)
        {
            return;
        }

        bool pointerDown = false;
        Vector2 screenPosition = Vector2.zero;

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            pointerDown = true;
            screenPosition = Input.GetTouch(0).position;
        }
        else if (Input.GetMouseButtonDown(0))
        {
            pointerDown = true;
            screenPosition = Input.mousePosition;
        }

        if (!pointerDown)
        {
            return;
        }

        RectTransform rectTransform = inputField.GetComponent<RectTransform>();
        Canvas canvas = inputField.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        if (RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screenPosition, eventCamera))
        {
            inputField.Select();
            inputField.ActivateInputField();
            Debug.Log("ChatUI: Input field activated by pointer fallback.");
        }
    }

    private void EnsureCanvasRaycaster()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("ChatUI: Canvas not found in parents.");
            return;
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            Debug.Log("ChatUI: Added missing GraphicRaycaster.");
        }
    }

    private void EnsureEventSystem()
    {
        EventSystem[] eventSystems = FindObjectsOfType<EventSystem>(true);
        if (eventSystems.Length == 0)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();
            Debug.Log("ChatUI: Created missing EventSystem.");
            return;
        }

        if (eventSystems.Length > 1)
        {
            Debug.LogWarning($"ChatUI: Multiple EventSystems found: {eventSystems.Length}. UI input may be unreliable.");
        }

        EventSystem activeEventSystem = EventSystem.current != null ? EventSystem.current : eventSystems[0];
        if (activeEventSystem.GetComponent<StandaloneInputModule>() == null)
        {
            activeEventSystem.gameObject.AddComponent<StandaloneInputModule>();
            Debug.Log("ChatUI: Added missing StandaloneInputModule.");
        }
    }

    private AvatarController ResolveAvatarController()
    {
        if (avatarController != null)
        {
            return avatarController;
        }

        AvatarController[] controllers = FindObjectsOfType<AvatarController>(true);
        foreach (AvatarController controller in controllers)
        {
            if (controller.gameObject.activeInHierarchy)
            {
                avatarController = controller;
                Debug.Log("ChatUI: AvatarController auto-found on " + controller.gameObject.name + ".");
                return avatarController;
            }
        }

        return null;
    }

    private void ResolveAudioSource()
    {
        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            return;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            Debug.Log("ChatUI: Added missing AudioSource.");
        }

        audioSource.playOnAwake = false;
    }

    private void ShowError(string error)
    {
        Debug.LogError($"ChatUI: {error}");
        SetReplyText("\u9519\u8bef\uff1a" + error);
    }

    private void ResetAvatarToIdle()
    {
        StopAudioRoutine();
        StopTalkingRoutine();

        AvatarController controller = ResolveAvatarController();
        if (controller != null)
        {
            controller.ResetToIdle();
        }
    }

    private void SetReplyText(string text)
    {
        if (replyText != null)
        {
            replyText.text = text;
        }
    }

    private void SetSendButtonInteractable(bool interactable)
    {
        if (sendButton != null)
        {
            sendButton.interactable = interactable;
        }
    }

    private void SetInputFieldInteractable(bool interactable)
    {
        if (inputField != null)
        {
            inputField.interactable = interactable;
            inputField.readOnly = false;
        }
    }
}
