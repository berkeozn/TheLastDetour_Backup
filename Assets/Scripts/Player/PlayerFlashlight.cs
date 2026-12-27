using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFlashlight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light flashlight;

    [Header("Settings")]
    [SerializeField] private bool startEnabled = false;

    private void Awake()
    {
        if (flashlight == null)
        {
            Debug.LogError("El feneri atanmamış!", this);
            enabled = false;
            return;
        }

        flashlight.enabled = startEnabled;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            ToggleFlashlight();
        }
    }

    private void ToggleFlashlight()
    {
        flashlight.enabled = !flashlight.enabled;
        DetourSoundBus.Play("flash",.32f,flashlight.enabled?1f:.83f);

        Debug.Log(  
            flashlight.enabled
                ? "El feneri açıldı."
                : "El feneri kapatıldı."
        );
    }
}