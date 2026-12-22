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

    private CharacterController controller;
    private PlayerCrouch crouch;
    private float stepTimer;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        crouch = GetComponent<PlayerCrouch>();
    }

    private void LateUpdate()
    {
        if (crouch.IsCrouching)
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
            NoiseSystem.MakeNoise(
                transform.position,
                noiseRadius
            );

            stepTimer = 0f;
        }
    }
}