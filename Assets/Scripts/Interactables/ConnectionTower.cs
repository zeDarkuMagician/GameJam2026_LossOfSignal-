using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// The final input node. Works like a regular InputNode (a powered player tethers to it through
/// CircuitManager), but it must stay connected without interruption for Hold Time seconds.
/// Losing the connection resets the timer. When it completes, the end scene is loaded.
/// Use this in place of InputNode on the tower.
/// </summary>
public class ConnectionTower : InputNode
{
    [Header("Tower")]
    [Tooltip("Seconds the tower must stay connected without interruption.")]
    [SerializeField] private float holdTime = 3f;

    [Tooltip("Scene to load when the tower is fully connected. The scene must be in the Build Settings.")]
    [SerializeField] private string endSceneName;

    [Tooltip("Invoked right before the end scene is loaded.")]
    public UnityEvent onCompleted;

    private float heldTime;
    private bool completed;

    /// <summary>0 = not connected, 1 = complete. Handy for a charging visual or sound.</summary>
    public float Progress => holdTime > 0f ? Mathf.Clamp01(heldTime / holdTime) : 1f;

    private void Update()
    {
        if (completed)
            return;

        if (!IsConnected)
        {
            heldTime = 0f;
            return;
        }

        heldTime += Time.deltaTime;

        if (heldTime >= holdTime)
            Complete();
    }

    private void Complete()
    {
        completed = true;
        onCompleted?.Invoke();

        if (!string.IsNullOrEmpty(endSceneName))
            SceneManager.LoadScene(endSceneName);
    }
}
