using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Tools > Validate Items. Checks ItemData assets and ItemInstances in the open scene.</summary>
public static class ItemValidator
{
    [MenuItem("Tools/Validate Items")]
    public static void Validate()
    {
        int errors = 0;
        int warnings = 0;

        // ---- ItemData assets ----
        var ids = new Dictionary<string, ItemData>();
        string[] guids = AssetDatabase.FindAssets("t:ItemData");

        foreach (string guid in guids)
        {
            ItemData d = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            if (d == null) continue;

            if (string.IsNullOrWhiteSpace(d.id))
            {
                Debug.LogError($"[Items] {d.name}: empty id.", d);
                errors++;
            }
            else if (ids.TryGetValue(d.id, out ItemData other))
            {
                Debug.LogError($"[Items] Duplicate id '{d.id}' on {d.name} and {other.name}.", d);
                errors++;
            }
            else
            {
                ids.Add(d.id, d);
            }

            if (d.takeCost < 1)
            {
                Debug.LogError($"[Items] {d.name}: takeCost must be at least 1.", d);
                errors++;
            }
            if (string.IsNullOrWhiteSpace(d.displayName))
            {
                Debug.LogWarning($"[Items] {d.name}: no display name.", d);
                warnings++;
            }
            if (string.IsNullOrWhiteSpace(d.subtitle))
            {
                Debug.LogWarning($"[Items] {d.name}: no subtitle (inspect line).", d);
                warnings++;
            }
            if (d.prefab == null)
            {
                Debug.LogWarning($"[Items] {d.name}: no prefab assigned.", d);
                warnings++;
            }
        }

        // ---- ItemInstances in the open scene ----
        var used = new Dictionary<ItemData, ItemInstance>();
        ItemInstance[] instances = Object.FindObjectsByType<ItemInstance>();

        foreach (ItemInstance inst in instances)
        {
            if (inst.Data == null)
            {
                Debug.LogWarning($"[Items] {inst.name} in the scene has no ItemData.", inst);
                warnings++;
            }
            else if (used.TryGetValue(inst.Data, out ItemInstance first))
            {
                Debug.LogWarning($"[Items] {inst.name} and {first.name} use the same ItemData ({inst.Data.name}).", inst);
                warnings++;
            }
            else
            {
                used.Add(inst.Data, inst);
            }
        }

        Debug.Log($"[Items] Checked {guids.Length} ItemData assets and {instances.Length} scene items: " +
                  $"{errors} error(s), {warnings} warning(s).");
    }
}