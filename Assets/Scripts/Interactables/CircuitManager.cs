using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Solves all circuits every frame. Put one in the scene and assign the PlayerLink.
///
/// 1. Each OutputNode tethers to the closest player in range with a clear line of sight.
/// 2. While the PlayerLink is intact, power passes across it to the other player.
/// 3. Each InputNode tethers to the closest powered player (same channel) in range
///    with a clear line of sight, and activates while connected.
/// </summary>
public class CircuitManager : MonoBehaviour
{
    [SerializeField] private PlayerLink link;

    [Tooltip("Tether range as a fraction of the PlayerLink's max distance. Keep it below 1 so tethers are shorter than the link.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float tetherRangeFraction = 0.8f;

    [Tooltip("Colliders on these layers block tethers. Players, trigger colliders and the nodes themselves are always ignored.")]
    [SerializeField] private LayerMask blockingLayers = ~0;

    private readonly RaycastHit[] hitBuffer = new RaycastHit[16];
    private readonly HashSet<int> poweredA = new HashSet<int>();
    private readonly HashSet<int> poweredB = new HashSet<int>();

    public float TetherRange => link != null ? link.MaxDistance * tetherRangeFraction : 0f;

    private void LateUpdate()
    {
        if (link == null || link.PlayerA == null || link.PlayerB == null)
            return;

        PlayerMovement playerA = link.PlayerA;
        PlayerMovement playerB = link.PlayerB;

        // 1. Outputs tether to the closest reachable player
        poweredA.Clear();
        poweredB.Clear();

        foreach (OutputNode output in OutputNode.All)
        {
            PlayerMovement target = FindClosestReachable(output, playerA, null, playerB, null);
            output.SetConnection(target, target != null ? AnchorOf(target) : Vector3.zero);

            if (target == playerA)
                poweredA.Add(output.Channel);
            else if (target == playerB)
                poweredB.Add(output.Channel);
        }

        // 2. Power crosses the PlayerLink while it is intact
        if (!link.IsBroken && HasLineOfSight(AnchorOf(playerA), AnchorOf(playerB), null))
        {
            poweredA.UnionWith(poweredB);
            poweredB.UnionWith(poweredA);
        }

        // 3. Inputs tether to the closest powered player they can reach
        foreach (InputNode input in InputNode.All)
        {
            PlayerMovement source = FindClosestReachable(input, playerA, poweredA, playerB, poweredB);
            input.SetConnection(source, source != null ? AnchorOf(source) : Vector3.zero);
        }
    }

    private PlayerMovement FindClosestReachable(
        CircuitNode node,
        PlayerMovement playerA, HashSet<int> allowedA,
        PlayerMovement playerB, HashSet<int> allowedB)
    {
        PlayerMovement best = null;
        float bestDistance = float.MaxValue;

        Consider(node, playerA, allowedA, ref best, ref bestDistance);
        Consider(node, playerB, allowedB, ref best, ref bestDistance);

        return best;
    }

    // allowedChannels == null means any player can be picked (used for outputs)
    private void Consider(
        CircuitNode node, PlayerMovement player, HashSet<int> allowedChannels,
        ref PlayerMovement best, ref float bestDistance)
    {
        if (allowedChannels != null && !allowedChannels.Contains(node.Channel))
            return;

        if (!CanReach(node, player, out float distance) || distance >= bestDistance)
            return;

        best = player;
        bestDistance = distance;
    }

    private bool CanReach(CircuitNode node, PlayerMovement player, out float distance)
    {
        Vector3 from = node.TetherPosition;
        Vector3 to = AnchorOf(player);

        // Top-down game: range ignores height, like the PlayerLink
        Vector3 flat = to - from;
        flat.y = 0f;
        distance = flat.magnitude;

        if (distance > TetherRange)
            return false;

        return HasLineOfSight(from, to, node.transform);
    }

    private bool HasLineOfSight(Vector3 from, Vector3 to, Transform ignoreRoot)
    {
        Vector3 direction = to - from;
        float length = direction.magnitude;
        if (length < 0.001f)
            return true;

        int count = Physics.RaycastNonAlloc(
            from, direction / length, hitBuffer, length,
            blockingLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider hit = hitBuffer[i].collider;

            if (hit.GetComponentInParent<PlayerMovement>() != null)
                continue; // players never block tethers

            if (ignoreRoot != null && hit.transform.IsChildOf(ignoreRoot))
                continue; // the node's own collider

            return false;
        }

        return true;
    }

    private Vector3 AnchorOf(PlayerMovement player)
    {
        return player.transform.position + link.AnchorOffset;
    }
}
