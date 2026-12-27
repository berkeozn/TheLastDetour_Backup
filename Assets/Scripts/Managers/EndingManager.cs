using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;

public class EndingManager : MonoBehaviour
{
    public enum EndingState
    {
        Playing,
        Preparing,
        Choosing,
        Acceptance,
        Loop,
        Finished
    }

    [Header("References")]
    [SerializeField] private ParkingEscapeController parkingEscape;
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject hunter;
    [SerializeField] private GameObject witnessRestaurant;
    [SerializeField] private GameObject witnessParking;

    [Header("Ending Settings")]
    [SerializeField] private float fadeDuration = 2f;
    [SerializeField] private float dialogueDuration = 4f;

    [Header("Current State")]
    [SerializeField] private EndingState currentState =
        EndingState.Playing;

    private float fadeAlpha;
    private Color fadeColor = Color.black;

    private string displayText = "";
    private bool showChoices;
    private bool isAcceptance;

    private void OnEnable()
    {
        if (parkingEscape != null)
            parkingEscape.OnEscapeCompleted += StartEnding;
    }

    private void OnDisable()
    {
        if (parkingEscape != null)
            parkingEscape.OnEscapeCompleted -= StartEnding;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        Keyboard keyboard = Keyboard.current;

        if (currentState == EndingState.Choosing)
        {
            if (keyboard.eKey.wasPressedThisFrame)
            {
                StartCoroutine(AcceptanceEnding());
            }
            else if (keyboard.fKey.wasPressedThisFrame)
            {
                StartCoroutine(LoopEnding());
            }
        }

        if (currentState == EndingState.Finished)
        {
            if (keyboard.rKey.wasPressedThisFrame)
            {
                RestartGame();
            }
        }
    }

    private void StartEnding()
    {
        if (currentState != EndingState.Playing)
            return;

        if (player == null)
        {
            Debug.LogError("Player atanmamış!", this);
            return;
        }

        StartCoroutine(EndingSequence());
    }

    private IEnumerator EndingSequence()
    {
        currentState = EndingState.Preparing;
        DetourSoundBus.Play("end",.41f);

        Debug.Log("Final sekansı başladı.");

        DisablePlayerControls();

        if (hunter != null)
            hunter.SetActive(false);

        if (witnessRestaurant != null)
            witnessRestaurant.SetActive(false);

                if (witnessParking != null)
            witnessParking.SetActive(false);

        InnerVoiceUI innerVoice =
            FindFirstObjectByType<InnerVoiceUI>();

        if (innerVoice != null)
        {
            innerVoice.ClearSubtitle();
        }

        yield return FadeScreen(0f, 0.9f);

        yield return new WaitForSecondsRealtime(1.5f);
        displayText = "O gece direksiyonda bendim...";

        yield return new WaitForSecondsRealtime(3f);

        displayText = "";

        yield return new WaitForSecondsRealtime(1f);

        displayText = "Baba...";

        yield return new WaitForSecondsRealtime(2f);

        displayText =
            "Bu sefer arabayı sen kullanmasan olur mu?";

        yield return new WaitForSecondsRealtime(
            dialogueDuration
        );

        currentState = EndingState.Choosing;
        showChoices = true;
    }

    private IEnumerator AcceptanceEnding()
    {
        currentState = EndingState.Acceptance;
        showChoices = false;
        isAcceptance = true;

        displayText = "";

        Debug.Log("Kabulleniş sonu seçildi.");

        yield return FadeScreen(fadeAlpha, 1f);
        yield return DetourFinalMovie.Play(this, true);

        yield return new WaitForSecondsRealtime(1f);

        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;

            fadeColor = Color.Lerp(
                Color.black,
                Color.white,
                timer / fadeDuration
            );

            yield return null;
        }

        fadeColor = Color.white;

        yield return new WaitForSecondsRealtime(1.5f);

        displayText = "Geçmişi değiştiremezsin.";

        yield return new WaitForSecondsRealtime(3f);

        displayText =
            "Ama onunla yaşamayı öğrenebilirsin.";

        yield return new WaitForSecondsRealtime(4f);

        displayText = "KABULLENİŞ";

        currentState = EndingState.Finished;
    }

    private IEnumerator LoopEnding()
    {
        currentState = EndingState.Loop;
        showChoices = false;
        isAcceptance = false;

        displayText = "";

        Debug.Log("Sonsuz döngü sonu seçildi.");

        yield return FadeScreen(fadeAlpha, 1f);
        yield return DetourFinalMovie.Play(this, false);

        yield return new WaitForSecondsRealtime(2f);

        displayText = "Baba...";

        yield return new WaitForSecondsRealtime(2f);

        displayText = "Neden beni dinlemedin?";

        yield return new WaitForSecondsRealtime(4f);

        displayText = "SONSUZ DÖNGÜ";

        currentState = EndingState.Finished;
    }

    private IEnumerator FadeScreen(float start, float end)
    {
        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;

            fadeAlpha = Mathf.SmoothStep(
                start,
                end,
                timer / fadeDuration
            );

            yield return null;
        }

        fadeAlpha = end;
    }

    private void DisablePlayerControls()
    {
        PlayerMovement movement =
            player.GetComponent<PlayerMovement>();

        PlayerLook look =
            player.GetComponent<PlayerLook>();

        PlayerInteraction interaction =
            player.GetComponent<PlayerInteraction>();

        PlayerCrouch crouch =
            player.GetComponent<PlayerCrouch>();

        PlayerFlashlight flashlight =
            player.GetComponent<PlayerFlashlight>();

        if (movement != null)
            movement.enabled = false;

        if (look != null)
            look.enabled = false;

        if (interaction != null)
            interaction.enabled = false;

        if (crouch != null)
            crouch.enabled = false;

        if (flashlight != null)
            flashlight.enabled = false;
    }

    private void RestartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    private void OnGUI()
    {
        if (GetComponent<DetourFinalMovie>() is DetourFinalMovie movie && movie.Visible) return;
        if (currentState == EndingState.Playing)
            return;

        Color previousColor = GUI.color;
        int previousDepth = GUI.depth;

        GUI.depth = -200;

        GUI.color = new Color(
            fadeColor.r,
            fadeColor.g,
            fadeColor.b,
            fadeAlpha
        );

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        GUIStyle textStyle = new GUIStyle(GUI.skin.label);

        textStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.038f);

        textStyle.alignment = TextAnchor.MiddleCenter;
        textStyle.wordWrap = true;

        textStyle.normal.textColor =
            isAcceptance && fadeColor.r > 0.5f
                ? Color.black
                : Color.white;

        GUI.Label(
            new Rect(
                Screen.width * 0.1f,
                Screen.height * 0.36f,
                Screen.width * 0.8f,
                Screen.height * 0.2f
            ),
            displayText,
            textStyle
        );

        if (showChoices)
        {
            GUIStyle choiceStyle = new GUIStyle(textStyle);

            choiceStyle.fontSize =
                Mathf.RoundToInt(Screen.height * 0.025f);

            GUI.Label(
                new Rect(
                    0,
                    Screen.height * 0.62f,
                    Screen.width,
                    60
                ),
                "[E] Anahtarı bırak",
                choiceStyle
            );

            GUI.Label(
                new Rect(
                    0,
                    Screen.height * 0.72f,
                    Screen.width,
                    60
                ),
                "[F] Arabayı çalıştır",
                choiceStyle
            );
        }

        if (currentState == EndingState.Finished)
        {
            GUIStyle restartStyle = new GUIStyle(textStyle);

            restartStyle.fontSize =
                Mathf.RoundToInt(Screen.height * 0.022f);

            GUI.Label(
                new Rect(
                    0,
                    Screen.height * 0.8f,
                    Screen.width,
                    50
                ),
                "[R] Yeniden Başla",
                restartStyle
            );
        }

        GUI.color = previousColor;
        GUI.depth = previousDepth;
    }

    [ContextMenu("TEST - Finali Başlat")]
    private void TestEnding()
    {
        if (Application.isPlaying)
            StartEnding();
    }
}