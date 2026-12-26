using UnityEngine;
using UnityEngine.InputSystem;

public class ReadableNote : MonoBehaviour, IInteractable
{
    [Header("Note Settings")]
    [SerializeField] private string noteTitle;

    [TextArea(5, 20)]
    [SerializeField] private string noteContent;

    [Header("References")]
    [SerializeField] private PlayerInteraction playerInteraction;

    [Header("Current State")]
    [SerializeField] private bool hasBeenRead;

    private PlayerMovement movement;
    private PlayerLook look;
    private PlayerCrouch crouch;

    private bool isReading;
    private bool restoreInteraction;
    private int openedFrame;

    private bool movementEnabled;
    private bool lookEnabled;
    private bool crouchEnabled;
    private bool interactionEnabled;

    public bool HasBeenRead => hasBeenRead;

    private void Awake()
    {
        if (playerInteraction == null)
        {
            Debug.LogError("Player Interaction atanmamış!", this);
            return;
        }

        movement = playerInteraction.GetComponent<PlayerMovement>();
        look = playerInteraction.GetComponent<PlayerLook>();
        crouch = playerInteraction.GetComponent<PlayerCrouch>();
    }

    public string GetInteractionText()
    {
        return "[F] " + noteTitle + " oku";
    }

    public void Interact()
    {
        if (isReading || restoreInteraction)
            return;

        if (playerInteraction == null ||
            movement == null ||
            look == null)
        {
            Debug.LogError("Belge referansları eksik!", this);
            return;
        }

        isReading = true;
        hasBeenRead = true;
        openedFrame = Time.frameCount;

        movementEnabled = movement.enabled;
        lookEnabled = look.enabled;
        interactionEnabled = playerInteraction.enabled;

        movement.enabled = false;
        look.enabled = false;
        playerInteraction.enabled = false;

        if (crouch != null)
        {
            crouchEnabled = crouch.enabled;
            crouch.enabled = false;
        }

        Debug.Log(noteTitle + " okundu.");
    }

    private void Update()
    {
        if (!isReading || Time.frameCount == openedFrame)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.fKey.wasPressedThisFrame ||
            keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseNote();
        }
    }

    private void CloseNote()
    {
        isReading = false;

        if (movement != null)
            movement.enabled = movementEnabled;

        if (look != null)
            look.enabled = lookEnabled;

        if (crouch != null)
            crouch.enabled = crouchEnabled;

        restoreInteraction = true;
    }

    private void LateUpdate()
    {
        if (!restoreInteraction)
            return;

        if (playerInteraction != null)
            playerInteraction.enabled = interactionEnabled;

        restoreInteraction = false;
    }

    private void OnDisable()
    {
        if (isReading)
            CloseNote();

        if (restoreInteraction && playerInteraction != null)
            playerInteraction.enabled = interactionEnabled;

        restoreInteraction = false;
    }

    private void OnGUI()
    {
        if (!isReading)
            return;

        Color previousColor = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.85f);

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );

        float width = Screen.width * 0.55f;
        float height = Screen.height * 0.7f;

        float x = (Screen.width - width) / 2f;
        float y = (Screen.height - height) / 2f;

        GUI.color = new Color(0.88f, 0.82f, 0.68f);

        GUI.DrawTexture(
            new Rect(x, y, width, height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.035f);
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.black;

        GUIStyle textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.025f);
        textStyle.wordWrap = true;
        textStyle.normal.textColor = Color.black;

        GUIStyle infoStyle = new GUIStyle(GUI.skin.label);
        infoStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.022f);
        infoStyle.alignment = TextAnchor.MiddleCenter;
        infoStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(x, y + height * 0.05f, width, height * 0.12f),
            noteTitle,
            titleStyle
        );

        GUI.Label(
            new Rect(
                x + width * 0.1f,
                y + height * 0.22f,
                width * 0.8f,
                height * 0.73f
            ),
            noteContent,
            textStyle
        );

        GUI.Label(
            new Rect(0, Screen.height * 0.88f,
                Screen.width, Screen.height * 0.06f),
            "[F] / [ESC] Kapat",
            infoStyle
        );

        GUI.color = previousColor;
    }
    public void LoadNote(bool read)
{
    hasBeenRead = read;
}
}