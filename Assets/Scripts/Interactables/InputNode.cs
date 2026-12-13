using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class InputNode : CircuitNode
{
    public static readonly List<InputNode> All = new List<InputNode>();

    [Tooltip("If enabled, the mechanism stays activated even after the tether is lost.")]
    [SerializeField] private bool stayActivated = false;

    [Header("Events")]
    public UnityEvent onActivated;
    public UnityEvent onDeactivated;

    public bool IsActive { get; private set; }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    protected override void OnConnectionChanged(bool connected)
    {
        if (connected && !IsActive)
        {
            IsActive = true;
            onActivated?.Invoke();
        }
        else if (!connected && IsActive && !stayActivated)
        {
            IsActive = false;
            onDeactivated?.Invoke();
        }
    }
}
