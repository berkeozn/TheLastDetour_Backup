using UnityEngine;
using System.Collections;

public class SwitchInteraction : MonoBehaviour, IInteractable
{
    [Header("Puzzle Settings")]
    [SerializeField] private SwitchPuzzleManager puzzleManager;
    [SerializeField] private SwitchPuzzleManager.SwitchType switchType;

    [Header("Switch Settings")]
    [SerializeField] private Transform switchPivot;
    [SerializeField] private float animationDuration = 0.35f;
    [SerializeField] private float noiseRadius = 25f;
    [SerializeField] private float resetDelay = 0.5f;

    [Header("Rotation Settings")]
    [SerializeField] private float upAngle = -45f;
    [SerializeField] private float downAngle = 45f;

    [Header("Current State")]
    [SerializeField] private bool isActivated;

    private bool isAnimating;

    public bool IsActivated => isActivated;

    private void Awake()
    {
        if (switchPivot == null || puzzleManager == null)
        {
            Debug.LogError(
                gameObject.name + " referansları eksik!",
                this
            );

            enabled = false;
            return;
        }

        isActivated = false;

        switchPivot.localRotation =
            Quaternion.Euler(upAngle, 0f, 0f);
    }

    private void OnEnable()
    {
        if (puzzleManager != null)
            puzzleManager.OnPuzzleReset += ResetSwitch;
    }

    private void OnDisable()
    {
        if (puzzleManager != null)
            puzzleManager.OnPuzzleReset -= ResetSwitch;
    }

    public string GetInteractionText()
    {
        if (puzzleManager != null && puzzleManager.IsCompleted)
            return "Sistem aktif";

        return isActivated
            ? "Şalter aktif"
            : "[F] Şalteri indir";
    }

    public void Interact()
    {
        if (!isActiveAndEnabled)
            return;

        if (isAnimating || isActivated)
            return;

        if (puzzleManager == null || puzzleManager.IsCompleted)
            return;

        StartCoroutine(ActivateSwitch());
    }

    private IEnumerator ActivateSwitch()
    {
        isAnimating = true;

        DetourSoundBus.Play("switch",.44f);
        yield return RotateSwitch(downAngle);

        isActivated = true;
        isAnimating = false;

        NoiseSystem.MakeNoise(
            transform.position,
            noiseRadius
        );

        Debug.Log(switchType + " şalteri indirildi!");

        puzzleManager.ActivateSwitch(switchType);
    }

    private void ResetSwitch()
    {
        if (!isActivated && !isAnimating)
            return;

        StopAllCoroutines();

        StartCoroutine(ResetAnimation());
    }

    private IEnumerator ResetAnimation()
    {
        isAnimating = true;

        yield return new WaitForSeconds(resetDelay);

        yield return RotateSwitch(upAngle);

        isActivated = false;
        isAnimating = false;

        Debug.Log(switchType + " şalteri sıfırlandı!");
    }

    private IEnumerator RotateSwitch(float targetAngle)
    {
        Quaternion startRotation =
            switchPivot.localRotation;

        Quaternion targetRotation =
            Quaternion.Euler(targetAngle, 0f, 0f);

        float elapsedTime = 0f;

        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.SmoothStep(
                0f,
                1f,
                elapsedTime / animationDuration
            );

            switchPivot.localRotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    progress
                );

            yield return null;
        }

        switchPivot.localRotation = targetRotation;
    }
    public void LoadSwitch(bool completed)
{
    StopAllCoroutines();

    isAnimating = false;

    isActivated = completed &&
        (switchType == SwitchPuzzleManager.SwitchType.Sun ||
         switchType == SwitchPuzzleManager.SwitchType.Moon ||
         switchType == SwitchPuzzleManager.SwitchType.Star);

    if (switchPivot != null)
    {
        switchPivot.localRotation = Quaternion.Euler(
            isActivated ? downAngle : upAngle,
            0f,
            0f
        );
    }
}
}