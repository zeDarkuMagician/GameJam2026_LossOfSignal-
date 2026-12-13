using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class OutputNode : CircuitNode
{
    public static readonly List<OutputNode> All = new List<OutputNode>();

    [Header("Optional events (e.g. visuals or sound)")]
    public UnityEvent onTethered;
    public UnityEvent onReleased;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    protected override void OnConnectionChanged(bool connected)
    {
        if (connected)
            onTethered?.Invoke();
        else
            onReleased?.Invoke();
    }
}
