using UnityEngine;

public class AvatarDebugController : MonoBehaviour
{
    private enum DebugAvatarState
    {
        Idle,
        Waving,
        Talking
    }

    [Header("References")]
    [SerializeField] private AvatarController avatarController;

    [Header("Debug Status")]
    [SerializeField] private float waveStatusSeconds = 2f;
    [SerializeField] private bool showDebugOverlay = true;

    private DebugAvatarState currentState = DebugAvatarState.Idle;
    private float waveStatusEndTime;
    private bool missingControllerWarningShown;
    private GUIStyle panelStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;

    private void Awake()
    {
        ResolveAvatarController();
    }

    private void Update()
    {
        ResolveAvatarController();
        HandleKeyboardInput();
        UpdateWaveStatus();
    }

    private void OnGUI()
    {
        if (!showDebugOverlay)
        {
            return;
        }

        EnsureStyles();

        float margin = Mathf.Max(16f, Screen.width * 0.02f);
        float width = Mathf.Min(520f, Screen.width - margin * 2f);
        float lineHeight = Mathf.Max(34f, Screen.height * 0.035f);
        float buttonHeight = Mathf.Max(42f, Screen.height * 0.045f);
        float height = lineHeight * 5f + buttonHeight * 2f + margin * 1.5f;
        Rect panelRect = new Rect(margin, margin, width, height);

        GUI.Box(panelRect, GUIContent.none, panelStyle);

        float x = panelRect.x + margin;
        float y = panelRect.y + margin * 0.6f;
        float contentWidth = panelRect.width - margin * 2f;

        GUI.Label(new Rect(x, y, contentWidth, lineHeight), "Avatar Debug Controller", labelStyle);
        y += lineHeight;
        GUI.Label(new Rect(x, y, contentWidth, lineHeight), "W: Wave   T: Start Talking   Y: Stop Talking   R: Reset", labelStyle);
        y += lineHeight;
        GUI.Label(new Rect(x, y, contentWidth, lineHeight), "State: " + currentState, labelStyle);
        y += lineHeight;
        GUI.Label(new Rect(x, y, contentWidth, lineHeight), "Controller: " + GetControllerLabel(), labelStyle);
        y += lineHeight + margin * 0.3f;

        float gap = 8f;
        float buttonWidth = (contentWidth - gap) * 0.5f;

        if (GUI.Button(new Rect(x, y, buttonWidth, buttonHeight), "Wave", buttonStyle))
        {
            PlayWave();
        }

        if (GUI.Button(new Rect(x + buttonWidth + gap, y, buttonWidth, buttonHeight), "Start Talking", buttonStyle))
        {
            StartTalking();
        }

        y += buttonHeight + gap;

        if (GUI.Button(new Rect(x, y, buttonWidth, buttonHeight), "Stop Talking", buttonStyle))
        {
            StopTalking();
        }

        if (GUI.Button(new Rect(x + buttonWidth + gap, y, buttonWidth, buttonHeight), "Reset", buttonStyle))
        {
            ResetToIdle();
        }
    }

    private void HandleKeyboardInput()
    {
        if (Input.GetKeyDown(KeyCode.W))
        {
            PlayWave();
        }

        if (Input.GetKeyDown(KeyCode.T))
        {
            StartTalking();
        }

        if (Input.GetKeyDown(KeyCode.Y))
        {
            StopTalking();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetToIdle();
        }
    }

    private void PlayWave()
    {
        AvatarController controller = GetReadyController();
        if (controller == null)
        {
            return;
        }

        controller.PlayWave();
        currentState = DebugAvatarState.Waving;
        waveStatusEndTime = Time.time + waveStatusSeconds;
        Debug.Log("AvatarDebugController: W pressed, PlayWave called.");
    }

    private void StartTalking()
    {
        AvatarController controller = GetReadyController();
        if (controller == null)
        {
            return;
        }

        controller.StartTalking();
        currentState = DebugAvatarState.Talking;
        Debug.Log("AvatarDebugController: T pressed, StartTalking called.");
    }

    private void StopTalking()
    {
        AvatarController controller = GetReadyController();
        if (controller == null)
        {
            return;
        }

        controller.StopTalking();
        currentState = DebugAvatarState.Idle;
        Debug.Log("AvatarDebugController: Y pressed, StopTalking called.");
    }

    private void ResetToIdle()
    {
        AvatarController controller = GetReadyController();
        if (controller == null)
        {
            return;
        }

        controller.ResetToIdle();
        currentState = DebugAvatarState.Idle;
        Debug.Log("AvatarDebugController: R pressed, ResetToIdle called.");
    }

    private AvatarController GetReadyController()
    {
        ResolveAvatarController();

        if (avatarController == null)
        {
            WarnMissingController();
            return null;
        }

        return avatarController;
    }

    private void ResolveAvatarController()
    {
        if (avatarController != null)
        {
            return;
        }

        AvatarController[] controllers = FindObjectsOfType<AvatarController>(true);
        foreach (AvatarController controller in controllers)
        {
            if (controller.gameObject.scene.IsValid())
            {
                avatarController = controller;
                missingControllerWarningShown = false;
                Debug.Log("AvatarDebugController: AvatarController auto-found on " + controller.gameObject.name + ".");
                return;
            }
        }
    }

    private void UpdateWaveStatus()
    {
        if (currentState == DebugAvatarState.Waving && Time.time >= waveStatusEndTime)
        {
            currentState = DebugAvatarState.Idle;
        }
    }

    private void WarnMissingController()
    {
        if (missingControllerWarningShown)
        {
            return;
        }

        missingControllerWarningShown = true;
        Debug.LogWarning("AvatarDebugController: AvatarController not found. Bind one in Inspector or spawn AvatarPrefab first.");
    }

    private string GetControllerLabel()
    {
        if (avatarController == null)
        {
            return "Not Found";
        }

        return avatarController.gameObject.name;
    }

    private void EnsureStyles()
    {
        if (panelStyle != null)
        {
            return;
        }

        int labelSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.022f), 20, 34);

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = MakeTexture(new Color(0f, 0f, 0f, 0.68f));

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = labelSize;
        labelStyle.normal.textColor = Color.white;
        labelStyle.wordWrap = true;

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = labelSize;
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
