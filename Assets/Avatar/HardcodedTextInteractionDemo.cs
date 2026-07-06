using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HardcodedTextInteractionDemo : MonoBehaviour
{
    [Header("Hardcoded Conversation")]
    [SerializeField] private string expectedInput = "\u4f60\u597d";
    [SerializeField] private string responseText = "\u6b22\u8fce\u6765\u5230\u5317\u4eac\u90ae\u7535\u5927\u5b66";

    [Header("Animator")]
    [SerializeField] private string animatorControllerName = "AvatarAnimatorController";
    [SerializeField] private string waveTriggerName = "Wave";
    [SerializeField] private string talkingBoolName = "IsTalking";
    [SerializeField] private float talkingSeconds = 2.5f;

    private string currentInput = "";
    private string currentResponse = "\u70b9\u51fb\u201c\u4f60\u597d\u201d\u540e\u53d1\u9001";
    private Coroutine talkingRoutine;
    private readonly HashSet<Animator> greetedAnimators = new HashSet<Animator>();

    private GUIStyle panelStyle;
    private GUIStyle labelStyle;
    private GUIStyle responseStyle;
    private GUIStyle textFieldStyle;
    private GUIStyle buttonStyle;

    private void Awake()
    {
        Input.simulateMouseWithTouches = true;
    }

    private void Update()
    {
        TriggerWaveForNewActiveAvatars();
    }

    private void OnGUI()
    {
        EnsureStyles();

        float margin = Mathf.Max(18f, Screen.width * 0.035f);
        float panelHeight = Mathf.Clamp(Screen.height * 0.22f, 170f, 280f);
        Rect panelRect = new Rect(margin, Screen.height - panelHeight - margin, Screen.width - margin * 2f, panelHeight);

        GUI.Box(panelRect, GUIContent.none, panelStyle);

        float inner = Mathf.Max(14f, panelRect.width * 0.025f);
        float rowHeight = Mathf.Clamp(panelRect.height * 0.24f, 40f, 62f);
        float y = panelRect.y + inner;

        GUI.Label(new Rect(panelRect.x + inner, y, panelRect.width - inner * 2f, rowHeight), "\u5317\u90ae AR \u6570\u5b57\u4eba", labelStyle);
        y += rowHeight;

        GUI.Label(new Rect(panelRect.x + inner, y, panelRect.width - inner * 2f, rowHeight), currentResponse, responseStyle);
        y += rowHeight + inner * 0.45f;

        float buttonWidth = Mathf.Clamp(panelRect.width * 0.18f, 100f, 180f);
        float sendWidth = Mathf.Clamp(panelRect.width * 0.2f, 110f, 200f);
        float gap = Mathf.Max(10f, inner * 0.6f);
        float inputWidth = panelRect.width - inner * 2f - buttonWidth - sendWidth - gap * 2f;

        currentInput = GUI.TextField(
            new Rect(panelRect.x + inner, y, inputWidth, rowHeight),
            currentInput,
            24,
            textFieldStyle);

        if (GUI.Button(new Rect(panelRect.x + inner + inputWidth + gap, y, buttonWidth, rowHeight), expectedInput, buttonStyle))
        {
            currentInput = expectedInput;
        }

        if (GUI.Button(new Rect(panelRect.x + inner + inputWidth + gap * 2f + buttonWidth, y, sendWidth, rowHeight), "\u53d1\u9001", buttonStyle))
        {
            Submit(currentInput);
        }
    }

    private void Submit(string input)
    {
        string trimmedInput = string.IsNullOrEmpty(input) ? string.Empty : input.Trim();
        bool matched = trimmedInput == expectedInput;

        currentResponse = matched ? responseText : "\u8bf7\u8f93\u5165\uff1a" + expectedInput;

        if (matched)
        {
            PlayTalkingOnce();
        }
    }

    private void PlayTalkingOnce()
    {
        Animator animator = FindAvatarAnimator();
        if (animator == null)
        {
            currentResponse = responseText + "\n\u672a\u627e\u5230\u5df2\u751f\u6210\u7684 Avatar";
            return;
        }

        if (talkingRoutine != null)
        {
            StopCoroutine(talkingRoutine);
        }

        talkingRoutine = StartCoroutine(TalkingRoutine(animator));
    }

    private IEnumerator TalkingRoutine(Animator animator)
    {
        animator.SetBool(talkingBoolName, true);
        yield return new WaitForSeconds(talkingSeconds);

        if (animator != null)
        {
            animator.SetBool(talkingBoolName, false);
        }

        talkingRoutine = null;
    }

    private void TriggerWaveForNewActiveAvatars()
    {
        Animator[] animators = FindObjectsOfType<Animator>(true);
        foreach (Animator animator in animators)
        {
            if (!IsReadyAvatarAnimator(animator) || greetedAnimators.Contains(animator))
            {
                continue;
            }

            greetedAnimators.Add(animator);
            StartCoroutine(TriggerWaveNextFrame(animator));
        }
    }

    private IEnumerator TriggerWaveNextFrame(Animator animator)
    {
        yield return null;

        if (animator == null || !IsReadyAvatarAnimator(animator))
        {
            yield break;
        }

        animator.Rebind();
        animator.Update(0f);
        animator.ResetTrigger(waveTriggerName);
        animator.SetTrigger(waveTriggerName);
    }

    private Animator FindAvatarAnimator()
    {
        Animator[] animators = FindObjectsOfType<Animator>(true);
        foreach (Animator animator in animators)
        {
            if (IsReadyAvatarAnimator(animator))
            {
                return animator;
            }
        }

        return null;
    }

    private bool IsReadyAvatarAnimator(Animator animator)
    {
        return animator != null
            && animator.gameObject.activeInHierarchy
            && animator.enabled
            && animator.runtimeAnimatorController != null
            && animator.runtimeAnimatorController.name == animatorControllerName;
    }

    private void EnsureStyles()
    {
        if (panelStyle != null)
        {
            return;
        }

        int labelSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.025f), 24, 42);
        int bodySize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.022f), 22, 38);

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = MakeTexture(new Color(0f, 0f, 0f, 0.7f));

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = labelSize;
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = Color.white;
        labelStyle.alignment = TextAnchor.MiddleLeft;

        responseStyle = new GUIStyle(GUI.skin.label);
        responseStyle.fontSize = bodySize;
        responseStyle.normal.textColor = Color.white;
        responseStyle.alignment = TextAnchor.MiddleLeft;
        responseStyle.wordWrap = true;

        textFieldStyle = new GUIStyle(GUI.skin.textField);
        textFieldStyle.fontSize = bodySize;
        textFieldStyle.alignment = TextAnchor.MiddleLeft;

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = bodySize;
        buttonStyle.fontStyle = FontStyle.Bold;
    }

    private static Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}
