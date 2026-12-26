using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(CharacterController))]
public class PlayerLook : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Transform cameraTarget;
    [SerializeField] private Transform bodyTarget;
    [SerializeField] private float sensitivity = 0.1f;

    [Header("Lean Settings")]
    [SerializeField] private float leanDistance = 0.35f;
    [SerializeField] private float leanAngle = 12f;
    [SerializeField] private float leanSpeed = 5f;

    [Header("Obstacle Detection")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float collisionRadius = 0.15f;

    private CharacterController controller;

    private float verticalRotation;
    private float currentLean;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        sensitivity = PlayerPrefs.GetFloat("Sensitivity", sensitivity);
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleMouseLook();
    }

    private void LateUpdate()
    {
        HandleLean();
        UpdateBodyTarget();
    }

    private void HandleMouseLook()
    {
        if (Mouse.current == null)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        float mouseX = mouseDelta.x * sensitivity;
        float mouseY = mouseDelta.y * sensitivity;

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(
            verticalRotation, -85f, 85f
        );

        transform.Rotate(Vector3.up * mouseX);
    }

    private void HandleLean()
    {
        float targetLean = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.isPressed)
                targetLean -= 1f;

            if (Keyboard.current.eKey.isPressed)
                targetLean += 1f;
        }

        currentLean = Mathf.MoveTowards(
            currentLean,
            targetLean,
            leanSpeed * Time.deltaTime
        );

        Vector3 cameraPosition = cameraTarget.localPosition;

        Vector3 origin = transform.TransformPoint(
            new Vector3(0f, cameraPosition.y, cameraPosition.z)
        );

        float offset = currentLean * leanDistance;

        if (Mathf.Abs(offset) > 0.001f)
        {
            Vector3 direction =
                transform.right * Mathf.Sign(offset);

            if (Physics.SphereCast(
                origin,
                collisionRadius,
                direction,
                out RaycastHit hit,
                Mathf.Abs(offset),
                obstacleMask,
                QueryTriggerInteraction.Ignore))
            {
                offset = Mathf.Sign(offset) *
                    Mathf.Max(0f, hit.distance - 0.02f);
            }
        }

        cameraPosition.x = offset;
        cameraTarget.localPosition = cameraPosition;

        float actualLean = leanDistance > 0f
            ? offset / leanDistance
            : 0f;

        cameraTarget.localRotation = Quaternion.Euler(
            verticalRotation,
            0f,
            -actualLean * leanAngle
        );
    }

    private void UpdateBodyTarget()
    {
        if (bodyTarget == null)
            return;

        Vector3 position = bodyTarget.localPosition;

        position.x = 0f;
        position.y = controller.height * 0.67f;
        position.z = 0f;

        bodyTarget.localPosition = position;
    }
}