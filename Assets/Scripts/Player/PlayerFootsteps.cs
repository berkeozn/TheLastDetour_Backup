using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerCrouch))]
public class PlayerFootsteps : MonoBehaviour
{
    [Header("Noise Settings")]
    [SerializeField] private float walkNoiseRadius = 1.5f;
    [SerializeField] private float runNoiseRadius = 5f;

    [Header("Step Settings")]
    [SerializeField] private float walkInterval = 0.5f;
    [SerializeField] private float runInterval = 0.3f;
    [SerializeField] private float runThreshold = 4.5f;

    [Header("Footstep Audio")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip[] walkClips;
    [SerializeField] private AudioClip[] runClips;
    [SerializeField, Range(0f, 1f)] private float walkVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] private float runVolume = 0.88f;

    private int lastWalk = -1;
    private int lastRun = -1;
    private PlayerMovement movement;

    private CharacterController controller;
    private PlayerCrouch crouch;
    private float stepTimer;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        if (footstepSource == null)
            footstepSource = GetComponent<AudioSource>();

        controller = GetComponent<CharacterController>();
        crouch = GetComponent<PlayerCrouch>();
    }

    private void LateUpdate()
    {
        if (crouch.IsCrouching || Time.timeScale == 0f || !controller.enabled ||
            (movement != null && !movement.isActiveAndEnabled))
        {
            stepTimer = 0f;
            return;
        }

        Vector3 velocity = controller.velocity;
        velocity.y = 0f;

        float speed = velocity.magnitude;

        if (!controller.isGrounded || speed < 0.1f)
        {
            stepTimer = 0f;
            return;
        }

        bool isRunning = speed > runThreshold;

        float interval = isRunning
            ? runInterval
            : walkInterval;

        float noiseRadius = isRunning
            ? runNoiseRadius
            : walkNoiseRadius;

        stepTimer += Time.deltaTime;

        if (stepTimer >= interval)
        {
            if (isRunning)
                PlayStep(runClips, runVolume, ref lastRun);
            else
                PlayStep(walkClips, walkVolume, ref lastWalk);

            NoiseSystem.MakeNoise(
                transform.position,
                noiseRadius
            );

            stepTimer = 0f;
        }
    }

    private void PlayStep(AudioClip[] clips, float volume, ref int last)
    {
        if (footstepSource == null || !footstepSource.isActiveAndEnabled ||
            clips == null || clips.Length == 0)
            return;

        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1 && index == last)
            index = (index + Random.Range(1, clips.Length)) % clips.Length;

        if (clips[index] == null)
            return;

        last = index;
        footstepSource.PlayOneShot(clips[index], volume);
    }
}

