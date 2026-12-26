using UnityEngine;
using System.Collections;

public class MazeAlarmController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SwitchPuzzleManager puzzleManager;
    [SerializeField] private HunterAI hunter;

    [Header("Alarm Settings")]
    [SerializeField] private float alarmDuration = 15f;
    [SerializeField] private float pulseSpeed = 4f;
    [SerializeField] private Color alarmColor = Color.red;

    [Header("Current State")]
    [SerializeField] private bool isAlarmActive;

    private Light[] mazeLights;
    private Color[] originalColors;

    private void Awake()
    {
        mazeLights = GetComponentsInChildren<Light>(true);
        originalColors = new Color[mazeLights.Length];
    }

    private void OnEnable()
    {
        if (puzzleManager != null)
        {
            puzzleManager.OnDanger += StartAlarm;
        }
        else
        {
            Debug.LogError("Puzzle Manager atanmamış!", this);
        }
    }

    private void OnDisable()
    {
        if (puzzleManager != null)
            puzzleManager.OnDanger -= StartAlarm;

        StopAllCoroutines();

        if (isAlarmActive)
            StopAlarm();
    }

    private void StartAlarm()
    {
        if (isAlarmActive)
            return;

        StartCoroutine(AlarmRoutine());
    }

    private IEnumerator AlarmRoutine()
    {
        isAlarmActive = true;

        Debug.Log("Kırmızı alarm başladı!");

        for (int i = 0; i < mazeLights.Length; i++)
        {
            if (mazeLights[i] != null)
                originalColors[i] = mazeLights[i].color;
        }

        if (hunter != null)
            hunter.SetDangerMode(true);

        float timer = 0f;

        while (timer < alarmDuration)
        {
            timer += Time.deltaTime;

            float pulse =
                (Mathf.Sin(timer * pulseSpeed) + 1f) / 2f;

            float brightness =
                Mathf.Lerp(0.25f, 1f, pulse);

            Color currentColor = new Color(
                alarmColor.r * brightness,
                alarmColor.g * brightness,
                alarmColor.b * brightness,
                1f
            );

            foreach (Light mazeLight in mazeLights)
            {
                if (mazeLight != null)
                    mazeLight.color = currentColor;
            }

            yield return null;
        }

        StopAlarm();
    }

    private void StopAlarm()
    {
        for (int i = 0; i < mazeLights.Length; i++)
        {
            if (mazeLights[i] != null)
                mazeLights[i].color = originalColors[i];
        }

        if (hunter != null)
            hunter.SetDangerMode(false);

        isAlarmActive = false;

        Debug.Log("Kırmızı alarm sona erdi.");
    }

    [ContextMenu("TEST - Kırmızı Alarm")]
    private void TestAlarm()
    {
        if (Application.isPlaying)
            StartAlarm();
    }
    public void ResetAlarm()
{
    StopAllCoroutines();

    if (isAlarmActive)
        StopAlarm();
}
}