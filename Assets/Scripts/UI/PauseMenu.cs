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
        if(!isPaused)return;
        DetourMenuView.Begin(true,"OYUN DURAKLATILDI");
        try{
            if(DetourMenuView.Button("Devam Et",0))ResumeGame();
            if(DetourMenuView.Button("Son Checkpoint'e Dön",1))RestartCheckpoint();
            if(DetourMenuView.Button("Ana Menüye Dön",2,Application.CanStreamedLevelBeLoaded(mainMenuScene)))ReturnToMainMenu();
        }finally{DetourMenuView.End();}
    }
}
