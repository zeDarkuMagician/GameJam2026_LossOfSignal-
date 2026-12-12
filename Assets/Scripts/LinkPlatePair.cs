using UnityEngine;
using UnityEngine.Events;

public class LinkPlatePair : MonoBehaviour
{
    [SerializeField] private LinkPlate plateA;
    [SerializeField] private LinkPlate plateB;

    [Tooltip("If enabled, the mechanism stays activated even after a player steps off.")]
    [SerializeField] private bool stayActivated = false;

    [Header("Events")]
    public UnityEvent onActivated;
    public UnityEvent onDeactivated;

    public bool IsActive { get; private set; }

    private void OnEnable()
    {
        plateA.Changed += Evaluate;
        plateB.Changed += Evaluate;
    }

    private void OnDisable()
    {
        plateA.Changed -= Evaluate;
        plateB.Changed -= Evaluate;
    }

    private void Evaluate()
    {
        if (IsActive && stayActivated)
            return;

        bool shouldBeActive = BothPlatesCoveredByDifferentPlayers();
        if (shouldBeActive == IsActive)
            return;

        IsActive = shouldBeActive;

        if (IsActive)
            onActivated?.Invoke();
        else
            onDeactivated?.Invoke();
    }

    private bool BothPlatesCoveredByDifferentPlayers()
    {
        foreach (PlayerMovement a in plateA.Occupants)
        {
            foreach (PlayerMovement b in plateB.Occupants)
            {
                if (a != b)
                    return true;
            }
        }
        return false;
    }
}
