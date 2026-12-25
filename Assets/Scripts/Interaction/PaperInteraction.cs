using UnityEngine;
using UnityEngine.InputSystem;

public class PaperInteraction : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private Texture2D paperTexture;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerLook playerLook;
    [SerializeField] private PlayerInteraction playerInteraction;
    [SerializeField] private PlayerCrouch playerCrouch;

    [Header("Inspection Settings")]
    [SerializeField, Range(0f, 1f)]
    private float backgroundDarkness = 0.85f;

    [SerializeField, Range(0.3f, 1f)]
    private float paperSize = 0.75f;

    [Header("Current State")]
    [SerializeField] private bool isInspecting;

    private int openedFrame;
    private bool restoreInteraction;

    private bool movementWasEnabled;
    private bool lookWasEnabled;
    private bool interactionWasEnabled;
    private bool crouchWasEnabled;

    public string GetInteractionText()
    {
        return "[F] Resmi incele";
    }

    public void Interact()
    {
        if (isInspecting || restoreInteraction)
            return;

        if (paperTexture == null ||
            playerMovement == null ||
            playerLook == null ||
            playerInteraction == null)
        {
            Debug.LogError(
                "PaperInteraction referansları eksik!",
                this
            );

            return;
        }

        StartInspection();
    }

    private void StartInspection()
    {
        isInspecting = true;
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

        Debug.Log("Çocuk resmi inceleniyor.");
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

        if (keyboard.fKey.wasPressedThisFrame ||
            keyboard.escapeKey.wasPressedThisFrame)
        {
            StopInspection();
        }
    }

    private void StopInspection()
    {
        isInspecting = false;

        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;

        if (playerLook != null)
            playerLook.enabled = lookWasEnabled;

        if (playerCrouch != null)
            playerCrouch.enabled = crouchWasEnabled;

        restoreInteraction = true;

        Debug.Log("Resim inceleme sona erdi.");
    }

    private void LateUpdate()
    {
        if (!restoreInteraction)
            return;

        if (playerInteraction != null)
            playerInteraction.enabled = interactionWasEnabled;

        restoreInteraction = false;
    }

    private void OnDisable()
    {
        if (isInspecting)
            StopInspection();

        if (restoreInteraction && playerInteraction != null)
            playerInteraction.enabled = interactionWasEnabled;

        restoreInteraction = false;
    }

    private void OnGUI()
    {
        if (!isInspecting || paperTexture == null)
            return;

        Color previousColor = GUI.color;

        // Arka planı karart.
        GUI.color = new Color(
            0f,
            0f,
            0f,
            backgroundDarkness
        );

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        // Resmi oranını bozmadan ortala.
        float width = Screen.width * paperSize;
        float height = Screen.height * paperSize;

        Rect paperRect = new Rect(
            (Screen.width - width) / 2f,
            (Screen.height - height) / 2f,
            width,
            height
        );

        GUI.DrawTexture(
            paperRect,
            paperTexture,
            ScaleMode.ScaleToFit,
            true
        );

        // Kapatma bilgisi.
        GUIStyle style = new GUIStyle(GUI.skin.label);

        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = 22;
        style.normal.textColor = Color.white;

        GUI.Label(
            new Rect(
                0,
                Screen.height * 0.90f,
                Screen.width,
                50
            ),
            "[F] / [ESC] Kapat",
            style
        );

        GUI.color = previousColor;
    }
}