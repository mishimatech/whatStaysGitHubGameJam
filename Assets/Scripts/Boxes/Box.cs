using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum BoxType { Take, Sell, LeaveBehind }

/// <summary>
/// A physical box in the world. While the player carries an item, pressing E on the
/// box places it inside, where it stays visible in a grid of cells. Items can be
/// picked back out by looking at them and pressing E.
///
/// Requirements: the Box root and ContentRoot must have scale 1 (scale the child
/// meshes instead). ContentRoot sits at the centre of the box interior floor.
/// </summary>
public class Box : InteractableBase
{
    [Header("Box")]
    [SerializeField] private BoxType type = BoxType.Take;
    [Tooltip("Take slots. Only used by the Take box.")]
    [SerializeField] private int capacitySlots = 8;
    [Tooltip("Optional world-space text showing the box name and count.")]
    [SerializeField] private TMP_Text label;

    [Header("Layout")]
    [Tooltip("Empty child at the centre of the interior floor. Defaults to this object.")]
    [SerializeField] private Transform contentRoot;
    [SerializeField] private float cellSize = 0.3f;
    [SerializeField] private int columns = 4;
    [SerializeField] private int rows = 2;
    [Tooltip("Height of each stacked layer once the grid is full.")]
    [SerializeField] private float layerHeight = 0.25f;

    // A null entry is a free cell (an item was taken out). Keeps the others in place.
    private readonly List<ItemInstance> cells = new List<ItemInstance>();

    public BoxType Type => type;
    public int CapacitySlots => capacitySlots;
    public event System.Action<Box> OnChanged;

    public int ItemCount
    {
        get
        {
            int n = 0;
            foreach (ItemInstance i in cells) if (i != null) n++;
            return n;
        }
    }

    /// <summary>Total take cost of the items inside. Meaningful for the Take box.</summary>
    public int SlotsUsed
    {
        get
        {
            int s = 0;
            foreach (ItemInstance i in cells) if (i != null) s += i.TakeCost;
            return s;
        }
    }

    public int SellTotal
    {
        get
        {
            int s = 0;
            foreach (ItemInstance i in cells) if (i != null) s += i.SellValue;
            return s;
        }
    }

    public List<ItemInstance> GetItems()
    {
        var list = new List<ItemInstance>();
        foreach (ItemInstance i in cells) if (i != null) list.Add(i);
        return list;
    }

    private static ItemInstance Carried =>
        InspectSystem.Instance != null ? InspectSystem.Instance.Carried : null;

    // -------------------------------------------------------- INTERACTABLE
    /// <summary>Always targetable so the box blocks the view like a solid object.</summary>
    public override bool CanInteract => true;

    public override string Prompt
    {
        get
        {
            if (Carried == null) return "";
            switch (type)
            {
                case BoxType.Take: return $"E: put in Take box ({SlotsUsed}/{capacitySlots})";
                case BoxType.Sell: return "E: put in Sell box";
                default:           return "E: put in Leave Behind box";
            }
        }
    }

    /// <summary>Only tint the box while it can actually receive something.</summary>
    public override void SetHighlighted(bool highlighted)
    {
        base.SetHighlighted(highlighted && Carried != null);
    }

    public override void Interact(FirstPersonController player)
    {
        InspectSystem inspect = InspectSystem.Instance;
        if (inspect == null || inspect.CarryStartedThisFrame) return;

        ItemInstance item = inspect.Carried;
        if (item == null) return;

        if (!CanAccept(item))
        {
            inspect.ShowMessage(type == BoxType.Take ? "No room. Not for everything." : "Can't put that here.");
            return;
        }

        inspect.ReleaseCarried();
        Place(item);
    }

    // ----------------------------------------------------------- LIFECYCLE
    protected override void Awake()
    {
        base.Awake();
        if (contentRoot == null) contentRoot = transform;
    }

    private void OnEnable()
    {
        BoxSystem.Register(this);
        RefreshLabel();
    }

    private void OnDisable()
    {
        BoxSystem.Unregister(this);
    }

    // ----------------------------------------------------------- BOX LOGIC
    public bool CanAccept(ItemInstance item)
    {
        if (item == null || cells.Contains(item)) return false;
        if (type == BoxType.Take && SlotsUsed + item.TakeCost > capacitySlots) return false;
        return true;
    }

    /// <summary>Places an item (already released by the inspect system) into the box.</summary>
    public bool TryPlace(ItemInstance item)
    {
        if (!CanAccept(item)) return false;
        Place(item);
        return true;
    }

    public bool Remove(ItemInstance item)
    {
        int index = cells.IndexOf(item);
        if (index < 0) return false;

        cells[index] = null;
        while (cells.Count > 0 && cells[cells.Count - 1] == null)
            cells.RemoveAt(cells.Count - 1);

        item.CurrentBox = null;
        Changed();
        return true;
    }

    private void Place(ItemInstance item)
    {
        int cell = cells.IndexOf(null);
        if (cell < 0)
        {
            cells.Add(null);
            cell = cells.Count - 1;
        }
        cells[cell] = item;
        item.CurrentBox = this;

        LayOut(item, cell);
        Changed();
    }

    /// <summary>Parents the item to the box, fits it to the cell and rests it on the floor.</summary>
    private void LayOut(ItemInstance item, int cell)
    {
        Transform t = item.transform;
        t.SetParent(contentRoot, false);

        // Shrink big items to fit a cell. Never enlarge small ones.
        float fit = Mathf.Min(1f, cellSize * 0.9f / Mathf.Max(item.NaturalExtent, 0.001f));
        Vector3 worldScale = item.NaturalWorldScale * fit;
        Vector3 parentScale = contentRoot.lossyScale;
        Vector3 localScale = new Vector3(
            worldScale.x / parentScale.x,
            worldScale.y / parentScale.y,
            worldScale.z / parentScale.z);

        t.localRotation = Quaternion.identity;
        t.localScale = localScale;

        int perLayer = Mathf.Max(1, columns * rows);
        int layer = cell / perLayer;
        int index = cell % perLayer;
        int col = index % Mathf.Max(1, columns);
        int row = index / Mathf.Max(1, columns);

        Vector3 cellBottom = new Vector3(
            (col - (columns - 1) * 0.5f) * cellSize,
            layer * layerHeight,
            (row - (rows - 1) * 0.5f) * cellSize);

        t.localPosition = cellBottom - Vector3.Scale(item.LocalBottom, localScale);

        // Boxed items must not fall or get shoved around.
        Rigidbody rb = item.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
    }

    private void Changed()
    {
        RefreshLabel();
        OnChanged?.Invoke(this);
        BoxSystem.NotifyChanged();
    }

    private void RefreshLabel()
    {
        if (label == null) return;
        switch (type)
        {
            case BoxType.Take:         label.text = $"TAKE  {SlotsUsed} / {capacitySlots}"; break;
            case BoxType.Sell:         label.text = $"SELL  ({ItemCount})"; break;
            case BoxType.LeaveBehind:  label.text = $"LEAVE BEHIND  ({ItemCount})"; break;
        }
    }
}
