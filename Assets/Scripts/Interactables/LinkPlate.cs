using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class LinkPlate : MonoBehaviour
{
    [Header("Optional events (e.g. for visuals or sound)")]
    public UnityEvent onPressed;
    public UnityEvent onReleased;

    private readonly HashSet<PlayerMovement> occupants = new HashSet<PlayerMovement>();

    /// <summary>Raised whenever a player steps onto or off the plate.</summary>
    public event Action Changed;

    public IReadOnlyCollection<PlayerMovement> Occupants => occupants;
    public bool IsOccupied => occupants.Count > 0;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player == null || !occupants.Add(player))
            return;

        Debug.Log($"{name} entered by {(player != null ? player.name : "nothing")}");

        if (occupants.Count == 1)
            onPressed?.Invoke();

        Changed?.Invoke();
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player == null || !occupants.Remove(player))
            return;

        if (occupants.Count == 0)
            onReleased?.Invoke();

        Changed?.Invoke();
    }
}
