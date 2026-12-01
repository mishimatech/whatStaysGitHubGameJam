using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One place that decides whether the mouse cursor is free (menus) or locked (gameplay).
/// A menu calls RequestUnlocked(this) when it opens and Release(this) when it closes.
/// The cursor stays free while at least one menu is asking for it.
/// </summary>
public static class CursorManager
{
    private static readonly HashSet<object> requests = new HashSet<object>();

    public static bool IsUnlocked => requests.Count > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        requests.Clear();
    }

    public static void RequestUnlocked(object owner)
    {
        if (requests.Add(owner)) Apply();
    }

    public static void Release(object owner)
    {
        if (requests.Remove(owner)) Apply();
    }

    private static void Apply()
    {
        bool free = requests.Count > 0;
        Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = free;
    }
}
