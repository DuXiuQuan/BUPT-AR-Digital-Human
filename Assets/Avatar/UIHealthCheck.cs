using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIHealthCheck : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button sendButton;
    [SerializeField] private TextMeshProUGUI replyText;

    [Header("Debug")]
    [SerializeField] private bool showOverlay = false;

    private GUIStyle boxStyle;
    private string lastReport = "";

    private void Start()
    {
        RefreshReport();
        Debug.Log(lastReport);
    }

    private void Update()
    {
        if (Time.frameCount % 120 == 0)
        {
            RefreshReport();
        }
    }

    private void OnGUI()
    {
        if (!showOverlay)
        {
            return;
        }

        if (boxStyle == null)
        {
            boxStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = Mathf.Max(18, Screen.height / 50),
                wordWrap = true
            };
            boxStyle.normal.textColor = Color.white;
        }

        float margin = Mathf.Max(12f, Screen.width * 0.015f);
        float width = Mathf.Min(Screen.width - margin * 2f, 760f);
        float height = Mathf.Max(150f, Screen.height * 0.18f);
        GUI.Box(new Rect(margin, margin, width, height), lastReport, boxStyle);
    }

    private void RefreshReport()
    {
        if (inputField == null)
        {
            inputField = FindObjectOfType<TMP_InputField>(true);
        }

        if (sendButton == null)
        {
            sendButton = FindObjectOfType<Button>(true);
        }

        if (replyText == null)
        {
            replyText = FindObjectOfType<TextMeshProUGUI>(true);
        }

        EventSystem[] eventSystems = FindObjectsOfType<EventSystem>(true);
        Canvas canvas = inputField != null ? inputField.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>(true);
        GraphicRaycaster raycaster = canvas != null ? canvas.GetComponent<GraphicRaycaster>() : null;
        BaseInputModule inputModule = EventSystem.current != null ? EventSystem.current.currentInputModule : null;

        var builder = new StringBuilder();
        builder.AppendLine("UI Health");
        builder.AppendLine("EventSystems: " + eventSystems.Length);
        builder.AppendLine("InputModule: " + (inputModule != null ? inputModule.GetType().Name : "missing"));
        builder.AppendLine("Canvas: " + (canvas != null ? canvas.renderMode.ToString() : "missing"));
        builder.AppendLine("GraphicRaycaster: " + (raycaster != null ? "ok" : "missing"));
        builder.AppendLine("InputField: " + GetInputFieldStatus());
        builder.AppendLine("SendButton: " + (sendButton != null ? "interactable=" + sendButton.interactable : "missing"));
        builder.AppendLine("ReplyFont: " + GetFontStatus(replyText));
        builder.AppendLine("Tip: Chinese boxes mean missing CJK TMP font asset.");

        lastReport = builder.ToString();
    }

    private string GetInputFieldStatus()
    {
        if (inputField == null)
        {
            return "missing";
        }

        bool hasTargetGraphic = inputField.targetGraphic != null;
        bool targetRaycast = hasTargetGraphic && inputField.targetGraphic.raycastTarget;
        bool hasText = inputField.textComponent != null;
        bool hasPlaceholder = inputField.placeholder != null;

        return "interactable=" + inputField.interactable
            + ", readOnly=" + inputField.readOnly
            + ", targetGraphic=" + hasTargetGraphic
            + ", targetRaycast=" + targetRaycast
            + ", text=" + hasText
            + ", placeholder=" + hasPlaceholder;
    }

    private string GetFontStatus(TextMeshProUGUI text)
    {
        if (text == null)
        {
            return "missing text";
        }

        if (text.font == null)
        {
            return "missing font";
        }

        return text.font.name;
    }
}
