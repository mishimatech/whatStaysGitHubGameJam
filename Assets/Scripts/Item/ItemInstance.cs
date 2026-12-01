using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Put this on every pickup-able item in the world and assign its ItemData.
/// Works without ItemData too (uses Fallback Name) so quick test objects still work.
/// </summary>
public class ItemInstance : InteractableBase
{
    [Header("Item")]
    [SerializeField] private ItemData data;
    [Tooltip("Used only when no ItemData is assigned.")]
    [FormerlySerializedAs("displayName")]
    [SerializeField] private string fallbackName = "Item";

    [Header("Inspect")]
    [Tooltip("Longest side in metres while inspected. 0 = use the InspectSystem default.")]
    [SerializeField] private float inspectSizeOverride = 0f;
    [Tooltip("Extra rotation so the item's 'front' faces the camera when picked up.")]
    [SerializeField] private Vector3 inspectEuler = Vector3.zero;

    public ItemData Data => data;
    public string DisplayName =>
        data != null && !string.IsNullOrEmpty(data.displayName) ? data.displayName : fallbackName;
    public Owner Owner => data != null ? data.owner : Owner.Household;
    public int TakeCost => data != null ? data.takeCost : 1;
    public int SellValue => data != null ? data.sellValue : 0;

    public float InspectSizeOverride => inspectSizeOverride;
    public Vector3 InspectEuler => inspectEuler;

    /// <summary>The box this item currently sits in, or null. Set by Box only.</summary>
    public Box CurrentBox { get; set; }

    // Captured once at start. Boxes use these to fit the item into a cell.
    public Vector3 NaturalWorldScale { get; private set; }
    public float NaturalExtent { get; private set; }
    /// <summary>Vector from the pivot to the centre of the item's underside, in local space.</summary>
    public Vector3 LocalBottom { get; private set; }

    public override string Prompt => "E: pick up";

    /// <summary>Items can only be picked up when nothing is being held or carried.</summary>
    public override bool CanInteract =>
        InspectSystem.Instance == null || InspectSystem.Instance.State == InspectState.Idle;

    protected override void Awake()
    {
        base.Awake();

        NaturalWorldScale = transform.lossyScale;

        Renderer[] rs = GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);

            NaturalExtent = Mathf.Max(b.size.x, b.size.y, b.size.z);
            LocalBottom = transform.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        }
        else
        {
            NaturalExtent = 0.2f;
            LocalBottom = Vector3.zero;
        }
    }

    public override void Interact(FirstPersonController player)
    {
        if (InspectSystem.Instance != null)
            InspectSystem.Instance.BeginInspect(this);
        else
            Debug.LogWarning("No InspectSystem in the scene.", this);
    }
}