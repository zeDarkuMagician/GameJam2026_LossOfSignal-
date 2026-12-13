using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] private Animator animator;

    [Tooltip("Name of the bool parameter in the Animator Controller.")]
    [SerializeField] private string openParameter = "IsOpen";

    [Header("Start state")]
    [Tooltip("If enabled, the door starts fully open instead of closed.")]
    [SerializeField] private bool startOpen = false;

    [Tooltip("Name of the Animator state that shows the door open. Only used when Start Open is enabled.")]
    [SerializeField] private string openStateName = "Open";

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (startOpen)
        {
            animator.SetBool(openParameter, true);

            // Jump to the end of the open state so the door doesn't visibly open at the start
            animator.Play(openStateName, 0, 1f);
        }
    }

    public void Open()
    {
        animator.SetBool(openParameter, true);
    }

    public void Close()
    {
        animator.SetBool(openParameter, false);
    }

}
