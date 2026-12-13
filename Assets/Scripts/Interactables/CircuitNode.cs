using UnityEngine;

/// <summary>
/// Shared base for OutputNode and InputNode. Holds the tether visual and the player this
/// node is currently tethered to. CircuitManager decides who connects to whom.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public abstract class CircuitNode : MonoBehaviour
{
    [Header("Circuit")]
    [Tooltip("An output only powers inputs with the same channel. Leave everything on 0 if you only have one circuit.")]
    [SerializeField] private int channel = 0;

    [Tooltip("Where the tether attaches. Defaults to this object's position. Place it slightly in front of the wall the node is mounted on.")]
    [SerializeField] private Transform tetherPoint;

    [Header("Visuals")]
    [SerializeField] private Color tetherColor = new Color(0.3f, 0.8f, 1f);
    [SerializeField] private float lineWidth = 0.08f;
    [SerializeField] private Material lineMaterial;

    private LineRenderer line;

    public int Channel => channel;
    public Vector3 TetherPosition => tetherPoint != null ? tetherPoint.position : transform.position;
    public PlayerMovement ConnectedPlayer { get; private set; }
    public bool IsConnected => ConnectedPlayer != null;

    protected virtual void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.startColor = tetherColor;
        line.endColor = tetherColor;

        // Fallback so the line isn't rendered magenta if no material was assigned
        if (lineMaterial != null)
            line.material = lineMaterial;
        else if (line.sharedMaterial == null)
            line.material = new Material(Shader.Find("Sprites/Default"));

        line.enabled = false;
    }

    /// <summary>Called by CircuitManager every frame. Pass null to disconnect.</summary>
    public void SetConnection(PlayerMovement player, Vector3 playerAnchor)
    {
        bool wasConnected = IsConnected;
        ConnectedPlayer = player;

        if (player != null)
        {
            line.enabled = true;
            line.SetPosition(0, TetherPosition);
            line.SetPosition(1, playerAnchor);
        }
        else
        {
            line.enabled = false;
        }

        if (wasConnected != IsConnected)
            OnConnectionChanged(IsConnected);
    }

    protected virtual void OnConnectionChanged(bool connected) { }

    // Shows the tether range around the node when it is selected in the editor
    protected virtual void OnDrawGizmosSelected()
    {
#if UNITY_2023_1_OR_NEWER
        CircuitManager manager = FindFirstObjectByType<CircuitManager>();
#else
        CircuitManager manager = FindObjectOfType<CircuitManager>();
#endif
        if (manager == null)
            return;

        Gizmos.color = tetherColor;
        Gizmos.DrawWireSphere(TetherPosition, manager.TetherRange);
    }
}
