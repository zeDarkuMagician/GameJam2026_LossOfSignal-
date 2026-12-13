using UnityEngine;
using UnityEngine.Events;

public class PlayerLink : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private PlayerMovement playerA;
    [SerializeField] private PlayerMovement playerB;

    [Header("Link")]
    [Tooltip("Distance (on the ground plane) at which the link breaks.")]
    [SerializeField] private float maxDistance = 8f;

    [Tooltip("Fraction of the max distance at which the link starts warning (0.75 = at 75%).")]
    [Range(0f, 1f)]
    [SerializeField] private float warningThreshold = 0.7f;

    [Tooltip("Where on each player the link attaches, relative to the player's position.")]
    [SerializeField] private Vector3 anchorOffset = new Vector3(0f, 1f, 0f);

    [Tooltip("If enabled, the link can't break until both players have joined with a device.")]
    [SerializeField] private bool requireBothPlayersJoined = true;

    [Header("Visuals")]
    [SerializeField] private Color safeColor = new Color(0.3f, 1f, 0.4f);
    [SerializeField] private Color dangerColor = new Color(1f, 0.15f, 0.1f);
    [SerializeField] private float lineWidth = 0.1f;
    [SerializeField] private Material lineMaterial;

    [Header("Events")]
    public UnityEvent onLinkBroken;
    public SceneReloader sceneReloader;

    private LineRenderer line;

    /// <summary>0 = players on top of each other, 1 = link about to break.</summary>
    public float Tension { get; private set; }
    public bool IsBroken { get; private set; }

    public PlayerMovement PlayerA => playerA;
    public PlayerMovement PlayerB => playerB;
    public float MaxDistance => maxDistance;
    public Vector3 AnchorOffset => anchorOffset;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        // Fallback so the line isn't rendered magenta if no material was assigned
        if (lineMaterial != null)
            line.material = lineMaterial;
        else if (line.sharedMaterial == null)
            line.material = new Material(Shader.Find("Sprites/Default"));
    }

    private void Update()
    {
        if (IsBroken)
            return;

        // Draw the link
        line.SetPosition(0, playerA.transform.position + anchorOffset);
        line.SetPosition(1, playerB.transform.position + anchorOffset);

        // Don't start checking until both players are in the game
        if (requireBothPlayersJoined && !(playerA.HasDevice && playerB.HasDevice))
        {
            SetColor(safeColor);
            Tension = 0f;
            return;
        }

        // Top-down game: ignore height differences
        Vector3 offset = playerA.transform.position - playerB.transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        Tension = Mathf.Clamp01(distance / maxDistance);

        // Fade from safe to danger between the warning threshold and the max distance
        float warning = Mathf.InverseLerp(warningThreshold, 1f, Tension);
        SetColor(Color.Lerp(safeColor, dangerColor, warning));

        if (distance >= maxDistance)
            BreakLink();
    }

    private void BreakLink()
    {
        IsBroken = true;
        line.enabled = false;
        Debug.Log("Link broken!");
        onLinkBroken?.Invoke();
    }

    /// <summary>Restores the link, e.g. when a level restarts.</summary>
    public void ResetLink()
    {
        IsBroken = false;
        Tension = 0f;
        line.enabled = true;
    }

    private void SetColor(Color color)
    {
        line.startColor = color;
        line.endColor = color;
    }

    // Shows the max range around both players when the object is selected in the editor
    private void OnDrawGizmosSelected()
    {
        if (playerA == null || playerB == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(playerA.transform.position, maxDistance);
        Gizmos.DrawWireSphere(playerB.transform.position, maxDistance);
    }
}
