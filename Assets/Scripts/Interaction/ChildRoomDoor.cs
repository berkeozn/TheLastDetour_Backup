using UnityEngine;
using System.Collections;

public class ChildRoomDoor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SwitchPuzzleManager puzzleManager;
    [SerializeField] private Transform doorPanel;
    [SerializeField] private Renderer lockIndicator;

    [Header("Indicator Materials")]
    [SerializeField] private Material lockedMaterial;
    [SerializeField] private Material unlockedMaterial;

    [Header("Door Settings")]
    [SerializeField] private float openHeight = 2.5f;
    [SerializeField] private float openDuration = 3f;
    [SerializeField] private float openDelay = 1f;
    [SerializeField] private float noiseRadius = 25f;

    [Header("Current State")]
    [SerializeField] private bool isOpen;
    [SerializeField] private bool isOpening;
    public bool IsOpen => isOpen || isOpening;

    private Vector3 closedPosition;
    private Vector3 openPosition;

    private void Awake()
    {
        if (puzzleManager == null ||
            doorPanel == null ||
            lockIndicator == null ||
            lockedMaterial == null ||
            unlockedMaterial == null)
        {
            Debug.LogError(
                "ChildRoomDoor referansları eksik!",
                this
            );

            enabled = false;
            return;
        }

        closedPosition = doorPanel.localPosition;

        openPosition = closedPosition +
            Vector3.up * openHeight;

        lockIndicator.sharedMaterial = lockedMaterial;
    }

    private void OnEnable()
    {
        if (puzzleManager != null)
        {
            puzzleManager.OnPuzzleCompleted += OpenDoor;
        }
    }

    private void OnDisable()
    {
        if (puzzleManager != null)
        {
            puzzleManager.OnPuzzleCompleted -= OpenDoor;
        }
    }

    private void Start()
    {
        if (puzzleManager.IsCompleted)
        {
            OpenDoor();
        }
    }

    private void OpenDoor()
    {
        if (isOpen || isOpening)
            return;

        StartCoroutine(OpenAnimation());
    }

    private IEnumerator OpenAnimation()
    {
        isOpening = true;

        lockIndicator.sharedMaterial = unlockedMaterial;

        Debug.Log("Çocuk odasının kilidi açıldı!");

        yield return new WaitForSeconds(openDelay);
        DetourSoundBus.Play("door",.51f);

        NoiseSystem.MakeNoise(
            transform.position,
            noiseRadius
        );

        Debug.Log("Elektrikli kapı açılıyor!");

        float elapsedTime = 0f;

        while (elapsedTime < openDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.SmoothStep(
                0f,
                1f,
                elapsedTime / openDuration
            );

            doorPanel.localPosition = Vector3.Lerp(
                closedPosition,
                openPosition,
                progress
            );

            yield return null;
        }

        doorPanel.localPosition = openPosition;

        isOpen = true;
        isOpening = false;

        Debug.Log("Çocuk odasının kapısı açıldı!");
    }
    public void LoadDoor(bool open)
{
    StopAllCoroutines();

    isOpen = open;
    isOpening = false;

    doorPanel.localPosition =
        open ? openPosition : closedPosition;

    lockIndicator.sharedMaterial =
        open ? unlockedMaterial : lockedMaterial;
}
    
}