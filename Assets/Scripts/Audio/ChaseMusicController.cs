using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ChaseMusicController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HunterAI hunter;

    [Header("Music Settings")]
    [SerializeField, Range(0f, 1f)]
    private float maxVolume = 0.45f;

    [SerializeField] private float fadeInDuration = 1.5f;
    [SerializeField] private float fadeOutDuration = 4f;

    private AudioSource musicSource;

    private void Awake()
    {
        musicSource = GetComponent<AudioSource>();

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0f;

        if (hunter == null)
        {
            Debug.LogError("Hunter referansı eksik!", this);
            enabled = false;
            return;
        }

        if (musicSource.clip == null)
        {
            Debug.LogError("Kovalamaca müziği eksik!", this);
            enabled = false;
        }
    }

    private void Update()
    {
        // Duraklatma sırasında işlem yapma.
        if (Time.timeScale == 0f)
            return;

        bool shouldPlay =
            hunter != null && hunter.IsChasingPlayer;

        if (shouldPlay)
        {
            FadeIn();
        }
        else
        {
            FadeOut();
        }
    }

    private void FadeIn()
    {
        if (!musicSource.isPlaying)
        {
            musicSource.Play();
        }

        float speed =
            maxVolume / Mathf.Max(fadeInDuration, 0.01f);

        musicSource.volume = Mathf.MoveTowards(
            musicSource.volume,
            maxVolume,
            speed * Time.deltaTime
        );
    }

    private void FadeOut()
    {
        if (!musicSource.isPlaying)
            return;

        float speed =
            Mathf.Max(maxVolume, 0.01f) /
            Mathf.Max(fadeOutDuration, 0.01f);

        musicSource.volume = Mathf.MoveTowards(
            musicSource.volume,
            0f,
            speed * Time.deltaTime
        );

        if (musicSource.volume <= 0.001f)
        {
            musicSource.volume = 0f;
            musicSource.Stop();
        }
    }

    private void OnDisable()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
            musicSource.volume = 0f;
        }
    }
}