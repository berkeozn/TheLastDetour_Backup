using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerCrouch))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float runSpeed = 7f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField] private float acceleration = 15f;

    [Header("Jump Settings")]
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private PlayerCrouch crouch;

    private Vector3 moveVelocity;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        crouch = GetComponent<PlayerCrouch>();
    }

    private void Update()
    {
        HandleMovement();
    }

    private void HandleMovement()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        Vector2 input = Vector2.zero;

        if (keyboard.wKey.isPressed) input.y += 1;
        if (keyboard.sKey.isPressed) input.y -= 1;
        if (keyboard.dKey.isPressed) input.x += 1;
        if (keyboard.aKey.isPressed) input.x -= 1;

        input = input.normalized;

        bool isCrouching = crouch.IsCrouching ||
                           keyboard.leftCtrlKey.isPressed;

        float speed;

        if (isCrouching)
        {
            speed = crouchSpeed;
        }
        else if (keyboard.leftShiftKey.isPressed)
        {
            speed = runSpeed;
        }
        else
        {
            speed = walkSpeed;
        }

        Vector3 direction =
            transform.right * input.x +
            transform.forward * input.y;

        moveVelocity = Vector3.MoveTowards(
            moveVelocity,
            direction * speed,
            acceleration * Time.deltaTime
        );

        if (controller.isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }

        if (controller.isGrounded &&
            !isCrouching &&
            keyboard.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity =
                Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 finalMovement =
            moveVelocity + Vector3.up * verticalVelocity;

        controller.Move(finalMovement * Time.deltaTime);
    }
    public void ResetMovement()
{
    moveVelocity = Vector3.zero;
    verticalVelocity = -2f;
}
}