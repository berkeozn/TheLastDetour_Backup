using UnityEngine;
using UnityEngine.InputSystem;

public class SafeInteraction : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerLook playerLook;
    [SerializeField] private PlayerInteraction playerInteraction;
    [SerializeField] private PlayerCrouch playerCrouch;

    [Header("Safe References")]
    [SerializeField] private GameObject safeBody;
    [SerializeField] private GameObject weddingRing;

    [Header("Password Settings")]
    [SerializeField] private string correctPassword = "0717";
    [SerializeField] private float wrongPasswordNoise = 25f;

    [Header("Current State")]
    [SerializeField] private bool isInspecting;
    [SerializeField] private bool isUnlocked;
    public bool IsUnlocked => isUnlocked;

    private string enteredPassword = "";
    private float errorEndTime;
    private int openedFrame;

    private bool movementWasEnabled;
    private bool lookWasEnabled;
    private bool interactionWasEnabled;
    private bool crouchWasEnabled;

    private readonly Key[] numberKeys =
    {
        Key.Digit0, Key.Digit1, Key.Digit2,
        Key.Digit3, Key.Digit4, Key.Digit5,
        Key.Digit6, Key.Digit7, Key.Digit8,
        Key.Digit9
    };

    private readonly Key[] numpadKeys =
    {
        Key.Numpad0, Key.Numpad1, Key.Numpad2,
        Key.Numpad3, Key.Numpad4, Key.Numpad5,
        Key.Numpad6, Key.Numpad7, Key.Numpad8,
        Key.Numpad9
    };

    private void Awake()
    {
        if (weddingRing != null)
            weddingRing.SetActive(isUnlocked);

        if (safeBody != null)
            safeBody.SetActive(!isUnlocked);
    }

    public string GetInteractionText()
    {
        return isUnlocked
            ? "Kasa açık"
            : "[F] Kasayı incele";
    }

    public void Interact()
    {
        if (isUnlocked || isInspecting)
            return;

        if (playerMovement == null ||
            playerLook == null ||
            playerInteraction == null ||
            safeBody == null ||
            weddingRing == null)
        {
            Debug.LogError("Kasa referansları eksik!", this);
            return;
        }

        isInspecting = true;
        enteredPassword = "";
        errorEndTime = 0f;
        openedFrame = Time.frameCount;

        movementWasEnabled = playerMovement.enabled;
        lookWasEnabled = playerLook.enabled;
        interactionWasEnabled = playerInteraction.enabled;

        playerMovement.enabled = false;
        playerLook.enabled = false;
        playerInteraction.enabled = false;

        if (playerCrouch != null)
        {
            crouchWasEnabled = playerCrouch.enabled;
            playerCrouch.enabled = false;
        }

        Debug.Log("Kasa şifre ekranı açıldı.");
    }

    private void Update()
    {
        if (!isInspecting)
            return;

        if (Time.frameCount == openedFrame)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseSafeUI();
            return;
        }

        if (keyboard.backspaceKey.wasPressedThisFrame &&
            enteredPassword.Length > 0)
        {
            enteredPassword = enteredPassword.Substring(
                0,
                enteredPassword.Length - 1
            );
        }

        for (int i = 0; i < 10; i++)
        {
            if (enteredPassword.Length >= 4)
                break;

            if (keyboard[numberKeys[i]].wasPressedThisFrame ||
                keyboard[numpadKeys[i]].wasPressedThisFrame)
            {
                enteredPassword += i.ToString();
                errorEndTime = 0f;
            }
        }

        if (keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            CheckPassword();
        }
    }

    private void CheckPassword()
    {
        if (enteredPassword.Length != 4)
            return;

        if (enteredPassword == correctPassword)
        {
            UnlockSafe();
        }
        else
        {
            Debug.Log("Yanlış kasa şifresi!");

            NoiseSystem.MakeNoise(
                transform.position,
                wrongPasswordNoise
            );

            enteredPassword = "";
            errorEndTime = Time.time + 2f;
        }
    }

    private void UnlockSafe()
    {
        isUnlocked = true;

        CloseSafeUI();

        safeBody.SetActive(false);
        weddingRing.SetActive(true);

        Debug.Log("Kasa açıldı! Alyans alınabilir.");
    }

    private void CloseSafeUI()
    {
        isInspecting = false;
        enteredPassword = "";

        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;

        if (playerLook != null)
            playerLook.enabled = lookWasEnabled;

        if (playerInteraction != null)
            playerInteraction.enabled = interactionWasEnabled;

        if (playerCrouch != null)
            playerCrouch.enabled = crouchWasEnabled;
    }

    private void OnDisable()
    {
        if (isInspecting)
            CloseSafeUI();
    }

    private void OnGUI()
    {
        if (!isInspecting)
            return;

        Color previousColor = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.85f);

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 32;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.white;

        GUIStyle passwordStyle = new GUIStyle(titleStyle);
        passwordStyle.fontSize = 60;
        passwordStyle.normal.textColor = Color.green;

        GUIStyle infoStyle = new GUIStyle(titleStyle);
        infoStyle.fontSize = 20;

        float centerY = Screen.height / 2f;

        GUI.Label(
            new Rect(0, centerY - 150, Screen.width, 60),
            "ŞİFRELİ KASA",
            titleStyle
        );

        string display = "";

        for (int i = 0; i < 4; i++)
        {
            if (i < enteredPassword.Length)
                display += enteredPassword[i] + "  ";
            else
                display += "_  ";
        }

        GUI.Label(
            new Rect(0, centerY - 60, Screen.width, 90),
            display,
            passwordStyle
        );

        if (Time.time < errorEndTime)
        {
            GUIStyle errorStyle = new GUIStyle(infoStyle);
            errorStyle.normal.textColor = Color.red;

            GUI.Label(
                new Rect(0, centerY + 40, Screen.width, 40),
                "YANLIŞ ŞİFRE",
                errorStyle
            );
        }

        GUI.Label(
            new Rect(0, centerY + 110, Screen.width, 50),
            "[ENTER] Onayla    [BACKSPACE] Sil    [ESC] Çık",
            infoStyle
        );

        GUI.color = previousColor;
    }
    public void LoadSafe(bool unlocked, bool ringCollected)
{
    isUnlocked = unlocked;
    isInspecting = false;
    enteredPassword = "";

    if (safeBody != null)
        safeBody.SetActive(!unlocked);

    if (weddingRing != null)
        weddingRing.SetActive(unlocked && !ringCollected);
}
}