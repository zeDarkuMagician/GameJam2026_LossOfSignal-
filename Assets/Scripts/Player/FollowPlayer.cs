using UnityEngine;

/// <summary>
/// Top-down camera that keeps all targets in view. It moves to the center of the players,
/// zooms in and out to fit them, and never shows anything outside the bounds collider.
/// Put this on the Camera. The camera's rotation is never changed, only its position and zoom.
/// </summary>
[RequireComponent(typeof(Camera))]
public class FollowCamera : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private Transform[] targets;

    [Header("Framing")]
    [Tooltip("Extra space (in world units) kept around the outermost players.")]
    [SerializeField] private float padding = 3f;

    [Tooltip("Closest zoom. For a perspective camera this is the distance from the focus point, for an orthographic camera it is the orthographic size.")]
    [SerializeField] private float minZoom = 8f;

    [Tooltip("Farthest zoom (same unit as Min Zoom). Must be large enough to fit both players at the PlayerLink's max distance.")]
    [SerializeField] private float maxZoom = 20f;

    [Tooltip("Orthographic cameras only: how far back the camera sits from the focus point. Doesn't change what is visible.")]
    [SerializeField] private float orthographicDistance = 30f;

    [Header("Smoothing")]
    [SerializeField] private float moveSmoothTime = 0.25f;
    [SerializeField] private float zoomSmoothTime = 0.4f;

    [Header("Bounds")]
    [Tooltip("Optional. The camera's view is kept inside this collider (use a BoxCollider with Is Trigger ticked). Leave empty for no limits.")]
    [SerializeField] private Collider cameraBounds;

    private Camera cam;
    private Vector3 smoothFocus;
    private Vector3 focusVelocity;
    private float currentZoom;
    private float zoomVelocity;

    // Direction the camera's screen axes point to on the ground
    private Vector3 GroundRight => Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
    private Vector3 GroundUp => Vector3.ProjectOnPlane(transform.up, Vector3.up).normalized;

    // How steeply the camera looks down (1 = straight down). Clamped to avoid dividing by zero.
    private float PitchSin => Mathf.Max(0.1f, -transform.forward.y);

    // Converts "zoom" into half the height of the view at the focus point
    private float ZoomScale => cam.orthographic ? 1f : Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Start()
    {
        Snap();
    }

    /// <summary>Jumps straight to the correct position without smoothing, e.g. after a respawn.</summary>
    public void Snap()
    {
        if (!TryGetFraming(out Vector3 center, out float requiredZoom))
            return;

        currentZoom = Mathf.Clamp(requiredZoom, minZoom, maxZoom);
        smoothFocus = ClampToBounds(center, currentZoom);
        focusVelocity = Vector3.zero;
        zoomVelocity = 0f;

        Apply(smoothFocus, currentZoom);
    }

    private void LateUpdate()
    {
        if (!TryGetFraming(out Vector3 center, out float requiredZoom))
            return;

        float desiredZoom = Mathf.Clamp(requiredZoom, minZoom, maxZoom);
        currentZoom = Mathf.SmoothDamp(currentZoom, desiredZoom, ref zoomVelocity, zoomSmoothTime);

        Vector3 desiredFocus = ClampToBounds(center, currentZoom);
        smoothFocus = Vector3.SmoothDamp(smoothFocus, desiredFocus, ref focusVelocity, moveSmoothTime);

        // Clamp again so smoothing can never push the view outside the bounds
        Apply(ClampToBounds(smoothFocus, currentZoom), currentZoom);
    }

    /// <summary>Finds the center of all targets and the zoom needed to fit them.</summary>
    private bool TryGetFraming(out Vector3 center, out float requiredZoom)
    {
        center = Vector3.zero;
        requiredZoom = minZoom;

        Vector3 right = GroundRight;
        Vector3 up = GroundUp;

        float minR = float.MaxValue, maxR = float.MinValue;
        float minU = float.MaxValue, maxU = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        int count = 0;

        if (targets == null)
            return false;

        foreach (Transform target in targets)
        {
            if (target == null)
                continue;

            Vector3 p = target.position;
            float r = Vector3.Dot(p, right);
            float u = Vector3.Dot(p, up);

            minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r);
            minU = Mathf.Min(minU, u); maxU = Mathf.Max(maxU, u);
            minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            count++;
        }

        if (count == 0)
            return false;

        center = right * ((minR + maxR) * 0.5f)
               + up * ((minU + maxU) * 0.5f)
               + Vector3.up * ((minY + maxY) * 0.5f);

        // Size of the area that must be visible, including padding
        float sizeRight = (maxR - minR) + padding * 2f;
        float sizeUp = (maxU - minU) + padding * 2f;

        // The ground is seen at an angle, so its vertical extent is foreshortened by the pitch
        float zoomForWidth = sizeRight / (2f * cam.aspect);
        float zoomForHeight = sizeUp * PitchSin * 0.5f;

        requiredZoom = Mathf.Max(zoomForWidth, zoomForHeight) / ZoomScale;
        return true;
    }

    /// <summary>Moves the focus point so the visible ground area stays inside the bounds.</summary>
    private Vector3 ClampToBounds(Vector3 focus, float zoom)
    {
        if (cameraBounds == null)
            return focus;

        Bounds bounds = cameraBounds.bounds;

        // Half-size of the visible ground area, as a box aligned to the world axes
        float planeHalfHeight = zoom * ZoomScale;
        float halfUp = planeHalfHeight / PitchSin;
        float halfRight = planeHalfHeight * cam.aspect;

        Vector3 right = GroundRight;
        Vector3 up = GroundUp;
        float halfX = Mathf.Abs(right.x) * halfRight + Mathf.Abs(up.x) * halfUp;
        float halfZ = Mathf.Abs(right.z) * halfRight + Mathf.Abs(up.z) * halfUp;

        float minX = bounds.min.x + halfX;
        float maxX = bounds.max.x - halfX;
        float minZ = bounds.min.z + halfZ;
        float maxZ = bounds.max.z - halfZ;

        // If the view is bigger than the bounds, center on the bounds instead
        focus.x = minX > maxX ? bounds.center.x : Mathf.Clamp(focus.x, minX, maxX);
        focus.z = minZ > maxZ ? bounds.center.z : Mathf.Clamp(focus.z, minZ, maxZ);

        return focus;
    }

    private void Apply(Vector3 focus, float zoom)
    {
        float distance = zoom;

        if (cam.orthographic)
        {
            cam.orthographicSize = zoom;
            distance = orthographicDistance;
        }

        transform.position = focus - transform.forward * distance;
    }
}
