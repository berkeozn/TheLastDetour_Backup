using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public sealed class HunterFootsteps : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float patrolVolume = 0.72f;
    [SerializeField, Range(0f, 1f)] private float chaseVolume = 0.92f;
    [SerializeField, Min(0.2f)] private float patrolInterval = 0.58f;
    [SerializeField, Min(0.15f)] private float chaseInterval = 0.32f;
    [SerializeField, Min(2f)] private float audibleDistance = 14f;

    private NavMeshAgent agent;
    private AudioSource source;
    private AudioClip[] patrol, chase;
    private int lastPatrol = -1, lastChase = -1;
    private float phase;
    private bool moving;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        patrol = Resources.LoadAll<AudioClip>("HunterBoots/Patrol");
        chase = Resources.LoadAll<AudioClip>("HunterBoots/Chase");
        if (patrol.Length == 0 || chase.Length == 0)
        {
            Debug.LogError("HunterFootsteps: Resources/HunterBoots içindeki Patrol ve Chase klasörlerini kontrol et.", this);
            enabled = false;
            return;
        }

        GameObject boots = new GameObject("HunterBootAudio");
        boots.transform.SetParent(transform, false);
        boots.transform.localPosition = Vector3.up * 0.15f;
        source = boots.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1.5f;
        source.maxDistance = audibleDistance;
    }

    private void OnDisable()
    {
        moving = false;
        phase = 0f;
        if (source != null) source.Stop();
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f) return;
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh || agent.isStopped)
        {
            moving = false;
            return;
        }
        Vector3 velocity = agent.velocity;
        velocity.y = 0f;
        float speed = velocity.magnitude;
        if (speed < 0.22f)
        {
            moving = false;
            return;
        }
        if (!moving)
        {
            phase = 0.75f;
            moving = true;
        }

        float ratio = Mathf.InverseLerp(2f, 5.5f, speed);
        float interval = Mathf.Lerp(patrolInterval, chaseInterval, ratio);
        float rate = speed < 2f ? speed / 2f : Mathf.Clamp(speed / 5.5f, 1f, 1.15f);
        phase += Time.deltaTime * rate / interval;
        if (phase < 1f) return;
        phase %= 1f;
        if (speed >= 4.5f) Play(chase, ref lastChase, chaseVolume);
        else Play(patrol, ref lastPatrol, patrolVolume);
    }

    private void Play(AudioClip[] clips, ref int last, float volume)
    {
        int pick = Random.Range(0, clips.Length);
        if (pick == last && clips.Length > 1)
            pick = (pick + Random.Range(1, clips.Length)) % clips.Length;
        last = pick;
        source.PlayOneShot(clips[pick], volume);
    }
}
