using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class ChatRequest
{
    public string sessionId;
    public string message;
}

[Serializable]
public class ChatResponse
{
    public string reply;
    public string action;
    public string audioUrl;
}

public class ChatClient : MonoBehaviour
{
    [Header("Backend")]
    [SerializeField] private string serverUrl = "https://digitalman.dxqdxq.asia/chat-tts";
    [SerializeField] private string sessionId = "demo";
    [SerializeField] private int timeoutSeconds = 30;

    public void SendMessageToBot(string message, Action<ChatResponse> onSuccess, Action<string> onError)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            onError?.Invoke("Message is empty.");
            return;
        }

        if (string.IsNullOrWhiteSpace(serverUrl))
        {
            onError?.Invoke("ChatClient serverUrl is empty.");
            return;
        }

        StartCoroutine(SendMessageCoroutine(message.Trim(), onSuccess, onError));
    }

    private IEnumerator SendMessageCoroutine(string message, Action<ChatResponse> onSuccess, Action<string> onError)
    {
        ChatRequest request = new ChatRequest
        {
            sessionId = string.IsNullOrWhiteSpace(sessionId) ? "demo" : sessionId.Trim(),
            message = message
        };

        string json = JsonUtility.ToJson(request);
        byte[] body = Encoding.UTF8.GetBytes(json);

        Debug.Log($"ChatClient: POST {serverUrl}");

        using (UnityWebRequest webRequest = new UnityWebRequest(serverUrl, UnityWebRequest.kHttpVerbPOST))
        {
            webRequest.uploadHandler = new UploadHandlerRaw(body);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.timeout = timeoutSeconds;
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("Accept", "application/json");

            yield return webRequest.SendWebRequest();

            string responseText = webRequest.downloadHandler != null ? webRequest.downloadHandler.text : string.Empty;
            Debug.Log($"ChatClient: Response code {webRequest.responseCode}");

            if (webRequest.result == UnityWebRequest.Result.ConnectionError
                || webRequest.result == UnityWebRequest.Result.DataProcessingError)
            {
                string error = $"Network error: {webRequest.error}";
                Debug.LogError($"ChatClient: {error}");
                onError?.Invoke(error);
                yield break;
            }

            if (webRequest.result == UnityWebRequest.Result.ProtocolError)
            {
                string error = $"HTTP error {webRequest.responseCode}: {responseText}";
                Debug.LogError($"ChatClient: {error}");
                onError?.Invoke(error);
                yield break;
            }

            ChatResponse response;
            try
            {
                response = JsonUtility.FromJson<ChatResponse>(responseText);
            }
            catch (Exception exception)
            {
                string error = $"JSON parse error: {exception.Message}";
                Debug.LogError($"ChatClient: {error}. Raw response: {responseText}");
                onError?.Invoke(error);
                yield break;
            }

            if (response == null || string.IsNullOrWhiteSpace(response.reply))
            {
                string error = $"Invalid chat response JSON: {responseText}";
                Debug.LogError($"ChatClient: {error}");
                onError?.Invoke(error);
                yield break;
            }

            Debug.Log($"ChatClient: Reply received. Action={response.action}, HasAudio={!string.IsNullOrWhiteSpace(response.audioUrl)}");
            onSuccess?.Invoke(response);
        }
    }
}
