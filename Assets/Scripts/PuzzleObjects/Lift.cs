using UnityEngine;

public class Lift : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("How far the lift moves when raised, relative to its parent (local space).")]
    [SerializeField] private Vector3 raiseOffset = new Vector3(0f, 3f, 0f);

    [Tooltip("Seconds for a full trip up or down.")]
    [SerializeField] private float travelTime = 2f;

    [Tooltip("Shape of the movement. Should go from 0 (start) to 1 (end).")]
    [SerializeField] private AnimationCurve easing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("If enabled, the lift starts raised instead of lowered.")]
    [SerializeField] private bool startRaised = false;

    [Header("Riders")]
    [Tooltip("Moves characters standing on the lift along with it.")]
    [SerializeField] private bool carryRiders = true;

    [Tooltip("The collider of the surface players stand on. Defaults to the first collider found on this object or its children.")]
    [SerializeField] private Collider platformCollider;

    [Tooltip("How far above the platform surface a character still counts as standing on it.")]
    [SerializeField] private float riderDetectionHeight = 0.6f;

    private Vector3 loweredLocalPosition;
    private float progress; // 0 = lowered, 1 = raised
    private float target;

    private readonly Collider[] overlapBuffer = new Collider[16];
    private readonly CharacterController[] riders = new CharacterController[8];

    public bool IsRaised => target > 0.5f;

    private void Awake()
    {
        // Moving a collider that has no Rigidbody is expensive, so the lift gets a kinematic one
        if (!TryGetComponent(out Rigidbody body))
            body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;

        if (platformCollider == null)
            platformCollider = GetComponentInChildren<Collider>();

        loweredLocalPosition = transform.localPosition;

        progress = startRaised ? 1f : 0f;
        target = progress;
        transform.localPosition = loweredLocalPosition + raiseOffset * easing.Evaluate(progress);
    }

    public void Raise()
    {
        target = 1f;
    }

    public void Lower()
    {
        target = 0f;
    }

    private void Update()
    {
        if (Mathf.Approximately(progress, target))
            return;

        float step = Time.deltaTime / Mathf.Max(0.01f, travelTime);
        progress = Mathf.MoveTowards(progress, target, step);

        // Look for riders before moving, while they are still on the platform
        int riderCount = carryRiders ? FindRiders() : 0;

        Vector3 before = transform.position;
        transform.localPosition = loweredLocalPosition + raiseOffset * easing.Evaluate(progress);
        Vector3 delta = transform.position - before;

        if (riderCount == 0 || delta == Vector3.zero)
            return;

        // Make the physics world see the lift's new position before moving the riders,
        // otherwise a descending lift would still block them at its old height
        Physics.SyncTransforms();

        for (int i = 0; i < riderCount; i++)
            riders[i].Move(delta);
    }

    private int FindRiders()
    {
        if (platformCollider == null)
            return 0;

        Physics.SyncTransforms();
        Bounds bounds = platformCollider.bounds;

        // A flat box covering the top surface of the platform
        float halfHeight = riderDetectionHeight * 0.5f;
        Vector3 center = new Vector3(bounds.center.x, bounds.max.y + halfHeight, bounds.center.z);
        Vector3 halfExtents = new Vector3(bounds.extents.x, halfHeight, bounds.extents.z);

        int hits = Physics.OverlapBoxNonAlloc(
            center, halfExtents, overlapBuffer, Quaternion.identity,
            ~0, QueryTriggerInteraction.Ignore);

        int count = 0;
        for (int i = 0; i < hits && count < riders.Length; i++)
        {
            if (overlapBuffer[i] is CharacterController controller)
                riders[count++] = controller;
        }

        return count;
    }

    // Shows the travel path and the raised position when the lift is selected in the editor
    private void OnDrawGizmosSelected()
    {
        Vector3 lowered = Application.isPlaying ? loweredLocalPosition : transform.localPosition;
        Transform parent = transform.parent;

        Vector3 from = parent != null ? parent.TransformPoint(lowered) : lowered;
        Vector3 to = parent != null ? parent.TransformPoint(lowered + raiseOffset) : lowered + raiseOffset;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(from, to);

        Collider c = platformCollider != null ? platformCollider : GetComponentInChildren<Collider>();
        if (c != null)
            Gizmos.DrawWireCube(c.bounds.center + (to - transform.position), c.bounds.size);
    }
}
