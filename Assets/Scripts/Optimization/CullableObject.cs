using UnityEngine;

/// <summary>
/// Put this on any prop, piece of furniture or clutter mesh. FrustumCuller disables its
/// renderers when they are outside the camera's view (and, optionally, past Max Distance),
/// and re-enables them when they come back into view.
///
/// Do NOT use this on anything that must always update visually off-screen (e.g. a mirror's
/// render target), or on anything with baked static/occlusion data that already handles this.
/// </summary>
public class CullableObject : MonoBehaviour
{
    [Tooltip("Leave empty to use every Renderer in this object and its children.")]
    [SerializeField] private Renderer[] renderers;
    [Tooltip("0 = no distance limit, only frustum culling. Otherwise hidden past this distance from the camera even if in view.")]
    [SerializeField] private float maxDistance = 0f;
    [Tooltip("Grows the tested bounds a little so an object does not pop out right at the screen edge.")]
    [SerializeField] private float boundsMargin = 0.25f;

    public Bounds WorldBounds { get; private set; }
    public float MaxDistance => maxDistance;
    public bool IsVisible { get; private set; } = true;

    private bool hasBounds;

    private void Awake()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);

        RecalculateBounds();
    }

    private void OnEnable()
    {
        IsVisible = true; // avoid a one-frame pop while waiting for the first check
        FrustumCuller.Register(this);
    }

    private void OnDisable()
    {
        FrustumCuller.Unregister(this);
    }

    /// <summary>Called if the object moves after Awake (most props are static, so this is rarely needed).</summary>
    public void RecalculateBounds()
    {
        hasBounds = false;
        Bounds b = default;

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            if (!hasBounds) { b = r.bounds; hasBounds = true; }
            else b.Encapsulate(r.bounds);
        }

        if (hasBounds) b.Expand(boundsMargin);
        WorldBounds = b;
    }

    /// <summary>Called only by FrustumCuller.</summary>
    internal void SetVisible(bool visible)
    {
        if (visible == IsVisible) return;
        IsVisible = visible;

        foreach (Renderer r in renderers)
            if (r != null) r.enabled = visible;
    }

    internal bool HasBounds => hasBounds;
}
