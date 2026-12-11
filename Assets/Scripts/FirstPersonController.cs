
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4f;
    public float runSpeed = 7f;
    public float jumpHeight = 1.5f;
    public float gravity = -20f;

    [Header("Mouse Look")]
    public Transform playerCamera;
    public float mouseSensitivity = 0.1f;
    public float maxLookAngle = 80f;
    [Header("Player Audio")]
    public AudioSource footstepSource;
    public AudioClip jumpSound;
    public float footstepInterval = 0.5f;

    private float footstepTimer;

    private CharacterController controller;
    private float verticalVelocity;
    private float cameraRotationX;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (Mouse.current == null || Keyboard.current == null)
            return;

        // Lock cursor when clicking
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Unlock cursor with Escape
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Mouse look
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            transform.Rotate(
                Vector3.up * mouseDelta.x * mouseSensitivity
            );

            cameraRotationX -= mouseDelta.y * mouseSensitivity;

            cameraRotationX = Mathf.Clamp(
                cameraRotationX,
                -maxLookAngle,
                maxLookAngle
            );

            playerCamera.localRotation =
                Quaternion.Euler(cameraRotationX, 0f, 0f);
        }

        // Keyboard movement
        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
            horizontal = -1f;

        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
            horizontal = 1f;

        if (Keyboard.current.wKey.isPressed ||
            Keyboard.current.upArrowKey.isPressed)
            vertical = 1f;

        if (Keyboard.current.sKey.isPressed ||
            Keyboard.current.downArrowKey.isPressed)
            vertical = -1f;

        Vector3 move =
            transform.right * horizontal +
            transform.forward * vertical;

        move = Vector3.ClampMagnitude(move, 1f);

        // Run
        bool isRunning = Keyboard.current.leftShiftKey.isPressed;

        float currentSpeed = isRunning ? runSpeed : moveSpeed;

        // Jump
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (controller.isGrounded &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );
            footstepSource.PlayOneShot(jumpSound);
        }

        // Gravity
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity =
            move * currentSpeed +
            Vector3.up * verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        // Footstep sounds
        bool isMoving = move.magnitude > 0.1f && controller.isGrounded;

        if (isMoving)
        {
            if (!footstepSource.isPlaying)
                footstepSource.Play();

            footstepSource.pitch =
                Keyboard.current.leftShiftKey.isPressed ? 1.5f : 1f;
        }
        else
        {
            if (footstepSource.isPlaying)
                footstepSource.Stop();
        }
    }
}
