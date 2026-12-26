using UnityEngine;
using System.Collections;

public class MazeLightController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SwitchPuzzleManager puzzleManager;

    [Header("Blackout Settings")]
    [SerializeField] private float blackoutDuration = 15f;

    [Header("Current State")]
    [SerializeField] private bool isBlackout;

    private Light[] mazeLights;
    private bool[] originalStates;

    private void Awake()
    {
        mazeLights = GetComponentsInChildren<Light>(true);
        originalStates = new bool[mazeLights.Length];

        Debug.Log("Labirent ışık sayısı: " + mazeLights.Length);
    }

    private void OnEnable()
    {
        if (puzzleManager != null)
        {
            puzzleManager.OnBlackout += StartBlackout;
        }
        else
        {
            Debug.LogError("Puzzle Manager atanmamış!", this);
        }
    }

    private void OnDisable()
    {
        if (puzzleManager != null)
            puzzleManager.OnBlackout -= StartBlackout;

        StopAllCoroutines();

        if (isBlackout)
            RestoreLights();
    }

    private void StartBlackout()
    {
        if (isBlackout)
            return;

        StartCoroutine(BlackoutRoutine());
    }

    private IEnumerator BlackoutRoutine()
    {
        isBlackout = true;

        Debug.Log("Labirent elektrikleri kesildi!");

        for (int i = 0; i < mazeLights.Length; i++)
        {
            if (mazeLights[i] == null)
                continue;

            originalStates[i] = mazeLights[i].enabled;
            mazeLights[i].enabled = false;
        }

        yield return new WaitForSeconds(blackoutDuration);

        RestoreLights();

        Debug.Log("Labirent elektrikleri geri geldi!");
    }

    private void RestoreLights()
    {
        for (int i = 0; i < mazeLights.Length; i++)
        {
            if (mazeLights[i] != null)
                mazeLights[i].enabled = originalStates[i];
        }

        isBlackout = false;
    }

    [ContextMenu("TEST - Elektrik Kesintisi")]
    private void TestBlackout()
    {
        if (Application.isPlaying)
            StartBlackout();
    }
    public void ResetBlackout()
{
    StopAllCoroutines();

    if (isBlackout)
        RestoreLights();
}
}