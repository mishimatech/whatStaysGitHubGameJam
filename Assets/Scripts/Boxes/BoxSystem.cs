using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static registry of every Box in the scene. No scene object needed.
/// The game state and ending systems read box contents through here.
/// </summary>
public static class BoxSystem
{
    private static readonly List<Box> boxes = new List<Box>();

    /// <summary>Fires whenever any box gains or loses an item.</summary>
    public static event System.Action OnBoxesChanged;

    public static IReadOnlyList<Box> Boxes => boxes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        boxes.Clear();
        OnBoxesChanged = null;
    }

    public static void Register(Box box)
    {
        if (box != null && !boxes.Contains(box)) boxes.Add(box);
    }

    public static void Unregister(Box box)
    {
        boxes.Remove(box);
    }

    internal static void NotifyChanged() => OnBoxesChanged?.Invoke();

    public static Box GetBox(BoxType type)
    {
        foreach (Box b in boxes)
            if (b != null && b.Type == type) return b;
        return null;
    }

    /// <summary>All items across every box of this type.</summary>
    public static List<ItemInstance> GetItems(BoxType type)
    {
        var result = new List<ItemInstance>();
        foreach (Box b in boxes)
            if (b != null && b.Type == type) result.AddRange(b.GetItems());
        return result;
    }

    public static int TakeSlotsUsed
    {
        get
        {
            int n = 0;
            foreach (Box b in boxes) if (b != null && b.Type == BoxType.Take) n += b.SlotsUsed;
            return n;
        }
    }

    public static int TakeCapacity
    {
        get
        {
            int n = 0;
            foreach (Box b in boxes) if (b != null && b.Type == BoxType.Take) n += b.CapacitySlots;
            return n;
        }
    }

    public static int SellTotal
    {
        get
        {
            int n = 0;
            foreach (Box b in boxes) if (b != null && b.Type == BoxType.Sell) n += b.SellTotal;
            return n;
        }
    }
}
