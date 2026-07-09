using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

[Serializable]
public class VoiceChatResponse
{
    public string recognizedText;
    public string reply;
    public string action;
    public string audioUrl;
}

public class VoiceChatClient : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Backend")]
    [SerializeField] private string serverUrl = "https://digitalman.dxqdxq.asia/voice-chat";
    [SerializeField] private string sessionId = "demo";
    [SerializeField] private int timeoutSeconds = 60;

    [Header("Recording")]
    [SerializeField, Range(8000, 48000)] private int sampleRate = 16000;
    [SerializeField, Range(1f, 10f)] private float maxRecordingSeconds = 10f;
    [SerializeField, Range(0.2f, 2f)] private float minRecordingSeconds = 0.5f;

    [Header("References")]
    [SerializeField] private ChatUI chatUI;
    [SerializeField] private Button voiceButton;
    [SerializeField] private TextMeshProUGUI voiceButtonLabel;
    [SerializeField] private TextMeshProUGUI statusText;

    private AudioClip recordingClip;
    private string microphoneDevice;
    private float recordingStartedAt;
    private bool isRecording;
    private bool isSending;
    private Coroutine autoStopRoutine;
    private Coroutine thinkingStatusRoutine;

    private void Awake()
    {
        ResolveReferences();
        SetIdleStatus();
    }

    private void OnValidate()
    {
        ResolveReferences();
    }

    private void OnDisable()
    {
        if (isRecording)
        {
            StopMicrophone();
        }

        StopAutoStopRoutine();
        StopThinkingStatusRoutine();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        StartRecording();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        StopRecordingAndSend();
    }

    public void StartRecording()
    {
        if (isSending || isRecording)
        {
            return;
        }

        ResolveReferences();

        if (!HasMicrophonePermission())
        {
            RequestMicrophonePermission();
            ShowError("\u6ca1\u6709\u9ea6\u514b\u98ce\u6743\u9650");
            return;
        }

        if (!TryResolveMicrophoneDevice())
        {
            ShowError("\u672a\u68c0\u6d4b\u5230\u5f55\u97f3\u8bbe\u5907");
            return;
        }

        recordingClip = Microphone.Start(microphoneDevice, false, Mathf.CeilToInt(maxRecordingSeconds), sampleRate);
        recordingStartedAt = Time.realtimeSinceStartup;
        isRecording = true;

        SetStatus("\u5f55\u97f3\u4e2d...");
        SetVoiceButtonInteractable(true);
        Debug.Log($"VoiceChatClient: Recording started. Device={microphoneDevice}, SampleRate={sampleRate}");

        StopAutoStopRoutine();
        autoStopRoutine = StartCoroutine(AutoStopRecordingAfterMaxDuration());
    }

    public void StopRecordingAndSend()
    {
        if (!isRecording)
        {
            return;
        }

        int position = Microphone.GetPosition(microphoneDevice);
        float duration = Time.realtimeSinceStartup - recordingStartedAt;
        StopMicrophone();

        if (duration < minRecordingSeconds || position <= 0)
        {
            ShowError("\u8bf4\u8bdd\u65f6\u95f4\u592a\u77ed");
            SetIdleStatus();
            return;
        }

        byte[] wavBytes;
        try
        {
            wavBytes = WavUtility.FromAudioClip(recordingClip, position);
        }
        catch (Exception exception)
        {
            ShowError("\u5f55\u97f3\u8f6c\u6362\u5931\u8d25\uff1a" + exception.Message);
            SetIdleStatus();
            return;
        }

        Debug.Log($"VoiceChatClient: Recording stopped. Duration={duration:0.00}s, Samples={position}, Bytes={wavBytes.Length}");
        StartCoroutine(SendVoiceCoroutine(wavBytes));
    }

    private IEnumerator AutoStopRecordingAfterMaxDuration()
    {
        yield return new WaitForSeconds(maxRecordingSeconds);

        if (isRecording)
        {
            StopRecordingAndSend();
        }

        autoStopRoutine = null;
    }

    private IEnumerator SendVoiceCoroutine(byte[] wavBytes)
    {
        if (string.IsNullOrWhiteSpace(serverUrl))
        {
            ShowError("VoiceChatClient serverUrl is empty.");
            yield break;
        }

        isSending = true;
        SetVoiceButtonInteractable(false);
        SetStatus("\u8bc6\u522b\u4e2d...");
        thinkingStatusRoutine = StartCoroutine(SwitchToThinkingStatusAfterDelay());

        List<IMultipartFormSection> formData = new List<IMultipartFormSection>
        {
            new MultipartFormDataSection("sessionId", string.IsNullOrWhiteSpace(sessionId) ? "demo" : sessionId.Trim()),
            new MultipartFormFileSection("audio", wavBytes, "recording.wav", "audio/wav")
        };

        Debug.Log($"VoiceChatClient: POST {serverUrl}");

        using (UnityWebRequest request = UnityWebRequest.Post(serverUrl, formData))
        {
            request.timeout = timeoutSeconds;
            yield return request.SendWebRequest();

            string responseText = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            Debug.Log($"VoiceChatClient: Response code {request.responseCode}");

            if (request.result == UnityWebRequest.Result.ConnectionError
                || request.result == UnityWebRequest.Result.ProtocolError
                || request.result == UnityWebRequest.Result.DataProcessingError)
            {
                ShowError($"\u8bed\u97f3\u8bf7\u6c42\u5931\u8d25\uff1a{request.error} {responseText}");
                FinishSending();
                yield break;
            }

            VoiceChatResponse response;
            try
            {
                response = JsonUtility.FromJson<VoiceChatResponse>(responseText);
            }
            catch (Exception exception)
            {
                ShowError("\u8bed\u97f3\u54cd\u5e94\u89e3\u6790\u5931\u8d25\uff1a" + exception.Message);
                FinishSending();
                yield break;
            }

            if (response == null || string.IsNullOrWhiteSpace(response.reply))
            {
                ShowError("\u8bed\u97f3\u54cd\u5e94\u4e3a\u7a7a\uff1a" + responseText);
                FinishSending();
                yield break;
            }

            SetStatus("\u64ad\u653e\u4e2d...");
            ChatResponse chatResponse = new ChatResponse
            {
                reply = response.reply,
                action = response.action,
                audioUrl = response.audioUrl
            };

            if (chatUI != null)
            {
                chatUI.HandleBotResponse(chatResponse, response.recognizedText);
            }
            else
            {
                Debug.LogWarning("VoiceChatClient: ChatUI is missing. Response cannot be displayed or played.");
            }

            FinishSending();
        }
    }

    private IEnumerator SwitchToThinkingStatusAfterDelay()
    {
        yield return new WaitForSeconds(1.5f);

        if (isSending)
        {
            SetStatus("\u601d\u8003\u4e2d...");
        }

        thinkingStatusRoutine = null;
    }

    private void StopMicrophone()
    {
        StopAutoStopRoutine();

        if (!string.IsNullOrEmpty(microphoneDevice) && Microphone.IsRecording(microphoneDevice))
        {
            Microphone.End(microphoneDevice);
        }

        isRecording = false;
    }

    private bool TryResolveMicrophoneDevice()
    {
        if (!string.IsNullOrEmpty(microphoneDevice))
        {
            return true;
        }

        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            return false;
        }

        microphoneDevice = Microphone.devices[0];
        return true;
    }

    private bool HasMicrophonePermission()
    {
#if UNITY_ANDROID
        return Permission.HasUserAuthorizedPermission(Permission.Microphone);
#else
        return Application.HasUserAuthorization(UserAuthorization.Microphone) || Application.platform != RuntimePlatform.OSXEditor;
#endif
    }

    private void RequestMicrophonePermission()
    {
#if UNITY_ANDROID
        Permission.RequestUserPermission(Permission.Microphone);
#else
        StartCoroutine(RequestMicrophoneAuthorizationCoroutine());
#endif
    }

#if !UNITY_ANDROID
    private IEnumerator RequestMicrophoneAuthorizationCoroutine()
    {
        yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
    }
#endif

    private void ResolveReferences()
    {
        if (chatUI == null)
        {
            chatUI = FindObjectOfType<ChatUI>();
        }

        if (voiceButton == null)
        {
            voiceButton = GetComponent<Button>();
        }

        if (voiceButtonLabel == null)
        {
            voiceButtonLabel = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (statusText == null)
        {
            statusText = voiceButtonLabel;
        }
    }

    private void FinishSending()
    {
        StopThinkingStatusRoutine();
        isSending = false;
        SetVoiceButtonInteractable(true);
        SetIdleStatus();
    }

    private void StopAutoStopRoutine()
    {
        if (autoStopRoutine != null)
        {
            StopCoroutine(autoStopRoutine);
            autoStopRoutine = null;
        }
    }

    private void StopThinkingStatusRoutine()
    {
        if (thinkingStatusRoutine != null)
        {
            StopCoroutine(thinkingStatusRoutine);
            thinkingStatusRoutine = null;
        }
    }

    private void SetIdleStatus()
    {
        SetStatus("\u6309\u4f4f\u8bf4\u8bdd");
    }

    private void SetStatus(string status)
    {
        if (voiceButtonLabel != null)
        {
            voiceButtonLabel.text = status;
        }

        if (statusText != null && statusText != voiceButtonLabel)
        {
            statusText.text = status;
        }

        if (chatUI != null && status != "\u6309\u4f4f\u8bf4\u8bdd")
        {
            chatUI.ShowStatus(status);
        }
    }

    private void ShowError(string error)
    {
        Debug.LogError("VoiceChatClient: " + error);

        if (chatUI != null)
        {
            chatUI.ShowExternalError(error);
        }
        else
        {
            SetStatus(error);
        }
    }

    private void SetVoiceButtonInteractable(bool interactable)
    {
        if (voiceButton != null)
        {
            voiceButton.interactable = interactable;
        }
    }
}
