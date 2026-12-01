using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The keys the player is carrying and the doors they have unlocked.
/// Static, so no scene object is needed. Cleared automatically whenever a scene loads,
/// so every new run of the game starts with no keys.
/// </summary>
public static class KeyInventory
{
    private static readonly Dictionary<string, string> keys = new Dictionary<string, string>(); // id -> display name
    private static readonly HashSet<string> unlockedDoors = new HashSet<string>();

    public static event System.Action OnChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        keys.Clear();
        unlockedDoors.Clear();
        OnChanged = null;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        keys.Clear();
        unlockedDoors.Clear();
        OnChanged?.Invoke();
    }

    // ------------------------------------------------------------------- KEYS
    public static void Add(string keyId, string displayName)
    {
        if (string.IsNullOrEmpty(keyId)) return;
        keys[keyId] = string.IsNullOrEmpty(displayName) ? keyId : displayName;
        OnChanged?.Invoke();
    }

    public static bool Has(string keyId) => !string.IsNullOrEmpty(keyId) && keys.ContainsKey(keyId);

    public static void Remove(string keyId)
    {
        if (keys.Remove(keyId)) OnChanged?.Invoke();
    }

    public static string GetName(string keyId) => keys.TryGetValue(keyId, out string n) ? n : keyId;

    public static IEnumerable<string> KeyNames => keys.Values;

    // ------------------------------------------------------------------ DOORS
    public static void MarkDoorUnlocked(string doorId)
    {
        if (!string.IsNullOrEmpty(doorId) && unlockedDoors.Add(doorId)) OnChanged?.Invoke();
    }

    public static bool IsDoorUnlocked(string doorId) => unlockedDoors.Contains(doorId);
}
