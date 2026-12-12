using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 720f; // degrees per second
    [SerializeField] private float gravity = -20f;

    [Header("Optional")]
    [Tooltip("If set, movement is relative to this camera's yaw. Leave empty for a fixed top-down camera aligned to world axes.")]
    [SerializeField] private Transform cameraTransform;

    private CharacterController controller;
    private PlayerInput playerInput;
    private InputAction moveAction;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerInput = GetComponent<PlayerInput>();

        // The action name must match the one in your Input Actions asset ("Move").
        moveAction = playerInput.actions["Move"];
    }

    private void Update()
    {
        Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        Vector3 direction = GetMoveDirection(input);

        // Horizontal movement
        Vector3 velocity = direction * moveSpeed;

        // Simple gravity so the player stays on the ground
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        // Face the movement direction
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    private Vector3 GetMoveDirection(Vector2 input)
    {
        Vector3 direction = new Vector3(input.x, 0f, input.y);

        if (cameraTransform != null)
        {
            // Project camera axes onto the ground plane
            Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            direction = right * input.x + forward * input.y;
        }

        return direction;
    }
}
