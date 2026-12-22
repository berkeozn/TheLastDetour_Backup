using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerCrouch : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTarget;

    [Header("Crouch Settings")]
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float crouchCameraHeight = 0.85f;
    [SerializeField] private float transitionSpeed = 5f;

    [Header("Obstacle Detection")]
    [SerializeField] private LayerMask obstacleMask;

    private CharacterController controller;

    private float standingHeight;
    private float standingCameraHeight;

    public bool IsCrouching { get; private set; }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        standingHeight = controller.height;
        standingCameraHeight = cameraTarget.localPosition.y;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        bool crouchInput =
            Keyboard.current.leftCtrlKey.isPressed;

        if (crouchInput)
        {
            IsCrouching = true;
        }
        else if (IsCrouching && CanStandUp())
        {
            IsCrouching = false;
        }

        HandleCrouch();
    }

    private void HandleCrouch()
    {
        float targetHeight = IsCrouching
            ? crouchHeight
            : standingHeight;

        float targetCameraHeight = IsCrouching
            ? crouchCameraHeight
            : standingCameraHeight;

        float newHeight = Mathf.MoveTowards(
            controller.height,
            targetHeight,
            transitionSpeed * Time.deltaTime
        );

        if (newHeight > controller.height && !CanStandUp())
        {
            IsCrouching = true;
            return;
        }

        controller.height = newHeight;

        controller.center = new Vector3(
            0f,
            newHeight / 2f,
            0f
        );

        Vector3 cameraPosition = cameraTarget.localPosition;

        cameraPosition.y = Mathf.MoveTowards(
            cameraPosition.y,
            targetCameraHeight,
            transitionSpeed * Time.deltaTime
        );

        cameraTarget.localPosition = cameraPosition;
    }

    private bool CanStandUp()
    {
        float radius = controller.radius;

        Vector3 bottom = transform.position +
            Vector3.up * (controller.height - radius);

        Vector3 top = transform.position +
            Vector3.up * (standingHeight - radius);

        return !Physics.CheckCapsule(
            bottom,
            top,
            radius,
            obstacleMask,
            QueryTriggerInteraction.Ignore
        );
    }
}