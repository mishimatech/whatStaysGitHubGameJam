using UnityEngine;

public enum Owner { Me, Mom, Dad, Brother, Sister, Household }

/// <summary>Used by the ending to pick the epilogue. An item can have several.</summary>
[System.Flags]
public enum ItemTags
{
    None      = 0,
    Parent    = 1 << 0,
    Sibling   = 1 << 1,
    Self      = 1 << 2,
    Practical = 1 << 3,
    Heirloom  = 1 << 4
}

/// <summary>
/// One asset per item. Right-click in Project: Create > Items > ItemData.
/// Writers and designers edit content here, not in code.
/// </summary>
[CreateAssetMenu(menuName = "Items/ItemData", fileName = "ID_NewItem")]
public class ItemData : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Unique. Auto-filled from the asset name if left empty.")]
    public string id;
    public string displayName;
    public Owner owner = Owner.Household;
    public ItemTags tags = ItemTags.None;
    public string roomId;
    public bool isHero;

    [Header("Boxes")]
    [Tooltip("Take slots used. Big items (armchair, guitar) cost 2.")]
    public int takeCost = 1;
    public int sellValue;

    [Header("Text and voice")]
    public AudioClip narration;
    [TextArea] public string subtitle;
    [TextArea] public string scribbledNote;
    [TextArea] public string leaveBehindLine;
    [TextArea] public string sellLine;
    [Tooltip("One short line shown on the ending screen if you take this item.")]
    [TextArea] public string endingCaption;

    [Header("World")]
    public GameObject prefab;

    private void OnValidate()
    {
        takeCost = Mathf.Max(1, takeCost);
        sellValue = Mathf.Max(0, sellValue);
        if (string.IsNullOrWhiteSpace(id)) id = name;
    }
}