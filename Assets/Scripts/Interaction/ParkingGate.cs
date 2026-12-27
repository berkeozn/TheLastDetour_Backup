using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class ParkingGate : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private Transform gatePanel;
    [SerializeField] private NavMeshObstacle obstacle;

    [Header("Gate Settings")]
    [SerializeField] private float openDistance = 3.1f;
    [SerializeField] private float openDuration = 3f;
    [SerializeField] private float noiseRadius = 25f;

    [Header("Current State")]
    [SerializeField] private bool isOpen;
    [SerializeField] private bool isOpening;
    public bool IsOpen => isOpen || isOpening;

    private Vector3 closedPosition;
    private Vector3 openPosition;

    private void Awake()
    {
        if (inventory == null ||
            gatePanel == null ||
            obstacle == null)
        {
            Debug.LogError(
                "ParkingGate referansları eksik!",
                this
            );

            enabled = false;
            return;
        }

        closedPosition = gatePanel.localPosition;

        openPosition = closedPosition +
            Vector3.left * openDistance;
    }

    public string GetInteractionText()
    {
        if (isOpen)
            return "Kapı açık";

        if (isOpening)
            return "Kapı açılıyor...";

        if (inventory == null)
            return "";

        if (!inventory.HasTeddyBear ||
            !inventory.HasWeddingRing)
        {
            return "Eksik hatıraların var...";
        }

        return "[F] Otopark kapısını aç";
    }

    public void Interact()
    {
        if (!isActiveAndEnabled || isOpen || isOpening)
            return;

        if (!inventory.HasTeddyBear &&
            !inventory.HasWeddingRing)
        {
            Debug.Log(
                "Kapı kilitli! İki hatıra eksik."
            );

            return;
        }

        if (!inventory.HasTeddyBear)
        {
            Debug.Log("Oyuncak ayı eksik!");
            return;
        }

        if (!inventory.HasWeddingRing)
        {
            Debug.Log("Alyans eksik!");
            return;
        }

        StartCoroutine(OpenGate());
    }

    private IEnumerator OpenGate()
    {
        isOpening = true;
        DetourSoundBus.Play("door",.53f,.72f);

        Debug.Log("Otopark kapısının kilidi açıldı!");

        NoiseSystem.MakeNoise(
            transform.position,
            noiseRadius
        );

        float elapsedTime = 0f;

        while (elapsedTime < openDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.SmoothStep(
                0f,
                1f,
                elapsedTime / openDuration
            );

            gatePanel.localPosition = Vector3.Lerp(
                closedPosition,
                openPosition,
                progress
            );

            yield return null;
        }

        gatePanel.localPosition = openPosition;

        obstacle.enabled = false;

        isOpen = true;
        isOpening = false;

        Debug.Log("Otopark kapısı tamamen açıldı!");
    }
    public void LoadGate(bool open)
{
    StopAllCoroutines();

    isOpen = open;
    isOpening = false;

    gatePanel.localPosition =
        open ? openPosition : closedPosition;

    obstacle.enabled = !open;
}
}