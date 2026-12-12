using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 720f; // degrees per second
    [SerializeField] private bool rotateTowardsMovement = true;

    [Header("Input")]
    [Tooltip("Name of the Vector2 action in your Input Actions asset.")]
    [SerializeField] private string moveActionName = "Move";

    private CharacterController controller;
    private PlayerInput playerInput;
    private InputAction moveAction;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerInput = GetComponent<PlayerInput>();

        // Each PlayerInput gets its own copy of the actions, bound only to its own device(s).
        moveAction = playerInput.actions[moveActionName];
    }

    private void Update()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 direction = new Vector3(input.x, 0f, input.y);

        // Prevent faster diagonal movement.
        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        controller.Move(direction * (moveSpeed * Time.deltaTime));

        if (rotateTowardsMovement && direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
}
