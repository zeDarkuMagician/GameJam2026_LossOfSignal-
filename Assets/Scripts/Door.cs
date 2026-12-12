using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Name of the bool parameter in the Animator Controller.")]
    [SerializeField] private string openParameter = "IsOpen";

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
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
