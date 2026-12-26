using UnityEngine;
using System;

public class ParkingEscapeController : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private HunterAI hunter;
    [SerializeField] private Transform carKey;
    [SerializeField] private Transform alarmLightsParent;

    [Header("Alarm Settings")]
    [SerializeField] private float alarmNoiseRadius = 100f;
    [SerializeField] private float pulseSpeed = 5f;
    [SerializeField] private float maxIntensity = 4f;

    [Header("Current State")]
    [SerializeField] private bool escapeStarted;
    [SerializeField] private bool escapeCompleted;

    private Light[] alarmLights;

    public bool EscapeCompleted => escapeCompleted;
    public bool EscapeStarted => escapeStarted;

    public event Action OnEscapeCompleted;

    private void Awake()
    {
        if (inventory == null ||
            hunter == null ||
            carKey == null ||
            alarmLightsParent == null)
        {
            Debug.LogError(
                "ParkingEscapeController referansları eksik!",
                this
            );

            enabled = false;
            return;
        }

        alarmLights =
            alarmLightsParent.GetComponentsInChildren<Light>(true);

        SetAlarmLights(false);
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnItemCollected += HandleItemCollected;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnItemCollected -= HandleItemCollected;

        if (escapeStarted && !escapeCompleted)
        {
            SetAlarmLights(false);

            if (hunter != null)
                hunter.SetDangerMode(false);
        }
    }

    private void HandleItemCollected(
        PlayerInventory.ItemType item)
    {
        if (item == PlayerInventory.ItemType.CarKey)
        {
            StartEscape();
        }
    }

    private void StartEscape()
    {
        if (escapeStarted || escapeCompleted)
            return;

        escapeStarted = true;

        SetAlarmLights(true);

        hunter.SetDangerMode(true);

        NoiseSystem.MakeNoise(
            carKey.position,
            alarmNoiseRadius
        );

        Debug.Log("ARABA ALARMI DEVREYE GİRDİ!");
        Debug.Log("Sağlam aile arabasına geri dön!");
    }

    private void Update()
    {
        if (!escapeStarted || escapeCompleted)
            return;

        float pulse =
            (Mathf.Sin(Time.time * pulseSpeed) + 1f) / 2f;

        float intensity =
            Mathf.Lerp(0.3f, maxIntensity, pulse);

        foreach (Light alarmLight in alarmLights)
        {
            if (alarmLight != null)
                alarmLight.intensity = intensity;
        }
    }

    private void SetAlarmLights(bool state)
    {
        if (alarmLights == null)
            return;

        foreach (Light alarmLight in alarmLights)
        {
            if (alarmLight != null)
                alarmLight.enabled = state;
        }
    }

    public string GetInteractionText()
    {
        if (escapeCompleted)
            return "Araç hazır";

        if (inventory == null || !inventory.HasCarKey)
            return "Araba anahtarı gerekli";

        return "[F] Arabaya bin";
    }

    public void Interact()
    {
        if (!isActiveAndEnabled || escapeCompleted)
            return;

        if (!inventory.HasCarKey)
        {
            Debug.Log("Araba anahtarı gerekli!");
            return;
        }

        if (!inventory.HasAllItems)
        {
            Debug.Log("Henüz bütün eşyaları toplamadın!");
            return;
        }

        CompleteEscape();
    }

    private void CompleteEscape()
    {
        escapeCompleted = true;
        escapeStarted = false;

        SetAlarmLights(false);

        hunter.SetDangerMode(false);

        Debug.Log("Kaçış tamamlandı!");
        Debug.Log("Final için bütün koşullar sağlandı.");

        OnEscapeCompleted?.Invoke();
    }
    public void ResetEscape()
{
    if (escapeCompleted)
        return;

    escapeStarted = false;

    SetAlarmLights(false);

    hunter.SetDangerMode(false);

    if (inventory.HasCarKey)
    {
        inventory.RemoveCarKey();

        CollectibleItem keyItem =
            carKey.GetComponent<CollectibleItem>();

        if (keyItem != null)
            keyItem.ResetCollectible();
    }

    Debug.Log("Otopark kaçış sekansı sıfırlandı.");
}
public void LoadEscape(bool started)
{
    escapeStarted = started;
    escapeCompleted = false;

    SetAlarmLights(started);

    if (hunter != null)
        hunter.SetDangerMode(started);
}
}