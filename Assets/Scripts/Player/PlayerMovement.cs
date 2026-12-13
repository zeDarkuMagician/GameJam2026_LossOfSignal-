using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerMovement : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;
    [Tooltip("Path to the Vector2 move action, formatted as ActionMap/Action.")]
    [SerializeField] private string moveActionPath = "Player/Move";

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 720f; // degrees per second
    [SerializeField] private float gravity = -20f;

    [Header("Optional")]
    [Tooltip("If set, movement is relative to this camera's yaw. Leave empty for a fixed top-down camera aligned to world axes.")]
    [SerializeField] private Transform cameraTransform;

    [SerializeField] private Animator animator;
    [Tooltip("Name of the bool parameter in the Animator Controller.")]
    [SerializeField] private string openParameter = "IsWalking";
    public bool isWalking = false;

    private CharacterController controller;
    private InputActionAsset actions;   // this player's private copy
    private InputAction moveAction;
    private float verticalVelocity;

    public InputDevice Device { get; private set; }
    public bool HasDevice => Device != null;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        actions = Instantiate(inputActions);
        moveAction = actions.FindAction(moveActionPath, throwIfNotFound: true);

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void OnDestroy()
    {
        if (actions != null)
            Destroy(actions);
    }

    /// <summary>Makes this player respond only to the given device.</summary>
    public void AssignDevice(InputDevice device)
    {
        Device = device;
        actions.devices = new[] { device };
        actions.Enable();
    }

    /// <summary>Frees this player so another device can claim it.</summary>
    public void UnassignDevice()
    {
        Device = null;
        actions.Disable();
        actions.devices = null;
    }

    private void Update()
    {
        Vector2 input = HasDevice
            ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f)
            : Vector2.zero;

        Vector3 direction = GetMoveDirection(input);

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

        if (velocity.x > 0.01f || velocity.y < 0.01f)
        {
            isWalking = true;
        }
        else
        {
            isWalking = false;
        }
    }

    private Vector3 GetMoveDirection(Vector2 input)
    {
        if (cameraTransform == null)
            return new Vector3(input.x, 0f, input.y);

        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        return right * input.x + forward * input.y;
    }

    public void Walking()
    {
        if (isWalking)
        {
            animator.SetBool(openParameter, true);
        }

    }

    public void Idle()
    {
        if (!isWalking)
        {
            animator.SetBool(openParameter, false);
        }

    }
}
