using UnityEngine;
using System.Collections;

public class DeathManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private CheckpointManager checkpointManager;
    [SerializeField] private HunterAI hunter;
    [Header("Reset Systems")]
    [SerializeField] private ParkingEscapeController parkingEscape;
    [SerializeField] private MazeAlarmController mazeAlarm;
    [SerializeField] private MazeLightController mazeLights;

    [Header("Death Settings")]
    [SerializeField] private float respawnDelay = 3f;
    [SerializeField] private float fadeDuration = 1f;

    [Header("Current State")]
    [SerializeField] private bool isRespawning;

    private PlayerMovement movement;
    private PlayerLook playerLook;
    private PlayerCrouch crouch;
    private PlayerInteraction interaction;
    private PlayerFlashlight flashlight;

    private Vector3 hunterStartPosition;
    private Quaternion hunterStartRotation;

    private float fadeAlpha;

    private void Awake()
    {
        if (playerHealth == null ||
            checkpointManager == null ||
            hunter == null)
        {
            Debug.LogError(
                "DeathManager referansları eksik!",
                this
            );

            enabled = false;
            return;
        }

        movement = playerHealth.GetComponent<PlayerMovement>();
        playerLook = playerHealth.GetComponent<PlayerLook>();
        crouch = playerHealth.GetComponent<PlayerCrouch>();
        interaction = playerHealth.GetComponent<PlayerInteraction>();
        flashlight = playerHealth.GetComponent<PlayerFlashlight>();

        hunterStartPosition = hunter.transform.position;
        hunterStartRotation = hunter.transform.rotation;
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnPlayerDied += HandleDeath;
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnPlayerDied -= HandleDeath;
    }
    public void RestartFromCheckpoint()
{
    if (isRespawning || playerHealth.IsDead)
        return;

    if (mazeAlarm != null)
        mazeAlarm.ResetAlarm();

    if (mazeLights != null)
        mazeLights.ResetBlackout();

    if (parkingEscape != null)
        parkingEscape.ResetEscape();

    hunter.ResetHunter(
        hunterStartPosition,
        hunterStartRotation
    );

    checkpointManager.RespawnPlayer();

    if (movement != null)
        movement.ResetMovement();

    playerHealth.Revive();

    Debug.Log("Son checkpoint'e dönüldü.");
}
    private void HandleDeath()
    {
        if (isRespawning)
            return;

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        isRespawning = true;

        SetPlayerControls(false);

        Debug.Log("Ölüm sekansı başladı.");

        // Ekran kararıyor.
        yield return FadeScreen(0f, 1f);

        // Ölüm ekranında bekle.
        yield return new WaitForSecondsRealtime(respawnDelay);
        // Aktif alarm ve elektrik kesintilerini sıfırla.
        if (mazeAlarm != null)
    mazeAlarm.ResetAlarm();

        if (mazeLights != null)
    mazeLights.ResetBlackout();

        // Otopark kaçışını sıfırla.
        if (parkingEscape != null)
    parkingEscape.ResetEscape();

        // Hunter başlangıç konumuna dönüyor.
        hunter.ResetHunter(
            hunterStartPosition,
            hunterStartRotation
        );

        // Oyuncu checkpoint'e dönüyor.
        checkpointManager.RespawnPlayer();

        if (movement != null)
            movement.ResetMovement();

        // Can yenileniyor.
        playerHealth.Revive();

        // Ekran tekrar açılıyor.
        yield return FadeScreen(1f, 0f);

        SetPlayerControls(true);

        isRespawning = false;

        Debug.Log("Yeniden doğma tamamlandı.");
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

    private void SetPlayerControls(bool state)
    {
        if (movement != null)
            movement.enabled = state;

        if (playerLook != null)
            playerLook.enabled = state;

        if (crouch != null)
            crouch.enabled = state;

        if (interaction != null)
            interaction.enabled = state;

        if (flashlight != null)
            flashlight.enabled = state;
    }

    private void OnGUI()
    {
        if (!isRespawning)
            return;

        Color previousColor = GUI.color;
        int previousDepth = GUI.depth;

        GUI.depth = -100;

        GUI.color = new Color(0f, 0f, 0f, fadeAlpha);

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        GUIStyle deathStyle = new GUIStyle(GUI.skin.label);

        deathStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.055f);

        deathStyle.alignment = TextAnchor.MiddleCenter;
        deathStyle.fontStyle = FontStyle.Bold;

        deathStyle.normal.textColor =
            new Color(0.65f, 0.05f, 0.05f, fadeAlpha);

        GUI.Label(
            new Rect(
                0,
                Screen.height / 2f - 60f,
                Screen.width,
                120f
            ),
            "ÖLDÜN",
            deathStyle
        );

        GUI.color = previousColor;
        GUI.depth = previousDepth;
    }
}