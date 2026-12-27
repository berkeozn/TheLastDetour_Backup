using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class PauseMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private DeathManager deathManager;

    [Header("Menu Settings")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Current State")]
    [SerializeField] private bool isPaused;

    private PlayerMovement movement;
    private PlayerLook playerLook;
    private PlayerCrouch crouch;
    private PlayerInteraction interaction;
    private PlayerFlashlight flashlight;

    private bool flashlightWasEnabled;
    private bool crouchWasEnabled;

    private float previousTimeScale;
    private bool previousAudioPause;

    private void Awake()
    {
        if (playerHealth == null || deathManager == null)
        {
            Debug.LogError("PauseMenu referansları eksik!");
            enabled = false;
            return;
        }

        movement = playerHealth.GetComponent<PlayerMovement>();
        playerLook = playerHealth.GetComponent<PlayerLook>();
        crouch = playerHealth.GetComponent<PlayerCrouch>();
        interaction = playerHealth.GetComponent<PlayerInteraction>();
        flashlight = playerHealth.GetComponent<PlayerFlashlight>();

        isPaused = false;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (isPaused)
        {
            ResumeGame();
            return;
        }

        // Ölüm, final, not ve kasa ekranlarında açılmasın.
        if (playerHealth.IsDead ||
            !movement.enabled ||
            !playerLook.enabled ||
            !interaction.enabled)
        {
            return;
        }

        PauseGame();
    }

    private void PauseGame()
    {
        isPaused = true;

        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;

        Time.timeScale = 0f;
        AudioListener.pause = true;

        movement.enabled = false;
        playerLook.enabled = false;
        interaction.enabled = false;

        if (crouch != null)
        {
            crouchWasEnabled = crouch.enabled;
            crouch.enabled = false;
        }

        if (flashlight != null)
        {
            flashlightWasEnabled = flashlight.enabled;
            flashlight.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ResumeGame()
    {
        isPaused = false;

        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;

        movement.enabled = true;
        playerLook.enabled = true;
        interaction.enabled = true;

        if (crouch != null)
            crouch.enabled = crouchWasEnabled;

        if (flashlight != null)
            flashlight.enabled = flashlightWasEnabled;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void RestartCheckpoint()
    {
        ResumeGame();
        deathManager.RestartFromCheckpoint();
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        isPaused = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuScene);
    }

    private void OnDisable()
    {
        if (isPaused)
        {
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;

            if (playerHealth != null && !playerHealth.IsDead)
                ResumeGame();

            isPaused = false;
        }
    }

    private void OnGUI()
    {
        if (!isPaused)
            return;

        int oldDepth = GUI.depth;
        Color oldColor = GUI.color;
        bool oldEnabled = GUI.enabled;

        GUI.depth = -200;

        // Karanlık arka plan
        GUI.color = new Color(0f, 0f, 0f, 0.85f);

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        float centerX = Screen.width / 2f;
        float centerY = Screen.height / 2f;

        float buttonWidth = Screen.width * 0.25f;
        float buttonHeight = Screen.height * 0.065f;
        float spacing = Screen.height * 0.02f;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.055f);

        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.white;

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.024f);

        buttonStyle.alignment = TextAnchor.MiddleCenter;

        GUI.Label(
            new Rect(
                0,
                centerY - Screen.height * 0.24f,
                Screen.width,
                Screen.height * 0.12f
            ),
            "OYUN DURAKLATILDI",
            titleStyle
        );

        float x = centerX - buttonWidth / 2f;
        float y = centerY - buttonHeight;

        if (GUI.Button(
            new Rect(x, y, buttonWidth, buttonHeight),
            "Devam Et",
            buttonStyle))
        {
            ResumeGame();
        }

        y += buttonHeight + spacing;

        if (GUI.Button(
            new Rect(x, y, buttonWidth, buttonHeight),
            "Son Checkpoint'e Dön",
            buttonStyle))
        {
            RestartCheckpoint();
        }

        y += buttonHeight + spacing;

        GUI.enabled =
            Application.CanStreamedLevelBeLoaded(mainMenuScene);

        if (GUI.Button(
            new Rect(x, y, buttonWidth, buttonHeight),
            "Ana Menüye Dön",
            buttonStyle))
        {
            ReturnToMainMenu();
        }

        GUI.enabled = oldEnabled;
        GUI.color = oldColor;
        GUI.depth = oldDepth;
    }
}