using UnityEngine;

[RequireComponent(typeof(HunterAI))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public class HunterCueAudio : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float detectedVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float hitVolume = 0.75f;
    [SerializeField, Min(0f)] private float alertCooldown = 5f;

    private HunterAI hunter;
    private AudioSource source;
    private AudioClip detected, hit;
    private bool wasChasing;
    private float nextAlert;

    private void Awake()
    {
        hunter = GetComponent<HunterAI>();
        detected = Resources.Load<AudioClip>("HunterCues/Hunter_Detected");
        hit = Resources.Load<AudioClip>("HunterCues/Hunter_Hit");
        if (detected == null || hit == null)
        {
            Debug.LogError("HunterCueAudio: Resources/HunterCues klasöründeki WAV dosyalarını kontrol et.", this);
            enabled = false;
            return;
        }
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;
        bool chasing = hunter.IsChasingPlayer;
        if (chasing && !wasChasing && Time.time >= nextAlert)
        {
            source.PlayOneShot(detected, detectedVolume);
            nextAlert = Time.time + alertCooldown;
        }
        wasChasing = chasing;
    }

    public void PlayHit()
    {
        if (isActiveAndEnabled && source != null && hit != null)
            source.PlayOneShot(hit, hitVolume);
    }

    private void OnDisable()
    {
        wasChasing = false;
        if (source != null) source.Stop();
    }
}
