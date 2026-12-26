using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Light))]
public class FlickeringLight : MonoBehaviour
{
    public enum FlickerType
    {
        RandomFlicker,
        PowerCut,
        BrokenFluorescent
    }

    [Header("Flicker Settings")]
    [SerializeField] private FlickerType flickerType;

    [Header("Timing")]
    [SerializeField] private float minInterval = 3f;
    [SerializeField] private float maxInterval = 8f;

    private Light targetLight;
    private float originalIntensity;

    private void Awake()
    {
        targetLight = GetComponent<Light>();
        originalIntensity = targetLight.intensity;
    }

    private void OnEnable()
    {
        StartCoroutine(FlickerRoutine());
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        if (targetLight != null)
            targetLight.intensity = originalIntensity;
    }

    private IEnumerator FlickerRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(minInterval, maxInterval)
            );

            switch (flickerType)
            {
                case FlickerType.RandomFlicker:
                    yield return RandomFlicker();
                    break;

                case FlickerType.PowerCut:
                    yield return PowerCut();
                    break;

                case FlickerType.BrokenFluorescent:
                    yield return BrokenFluorescent();
                    break;
            }

            targetLight.intensity = originalIntensity;
        }
    }

    private IEnumerator RandomFlicker()
    {
        int count = Random.Range(2, 5);

        for (int i = 0; i < count; i++)
        {
            targetLight.intensity =
                originalIntensity * Random.Range(0.3f, 0.8f);

            yield return new WaitForSeconds(
                Random.Range(0.15f, 0.35f)
            );

            targetLight.intensity = originalIntensity;

            yield return new WaitForSeconds(
                Random.Range(0.2f, 0.5f)
            );
        }
    }

    private IEnumerator PowerCut()
    {
        targetLight.intensity = 0f;

        yield return new WaitForSeconds(
            Random.Range(2f, 5f)
        );

        targetLight.intensity = originalIntensity;
    }

    private IEnumerator BrokenFluorescent()
    {
        targetLight.intensity = originalIntensity * 0.15f;

        yield return new WaitForSeconds(0.3f);

        targetLight.intensity = originalIntensity * 0.7f;

        yield return new WaitForSeconds(0.4f);

        targetLight.intensity = 0f;

        yield return new WaitForSeconds(
            Random.Range(0.8f, 2f)
        );

        targetLight.intensity = originalIntensity * 0.5f;

        yield return new WaitForSeconds(0.3f);

        targetLight.intensity = originalIntensity;
    }
}