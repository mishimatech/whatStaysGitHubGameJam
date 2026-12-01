using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Optimization > Remove All CullableObject Components
/// Removes every CullableObject in the open scene (including inactive objects) and re-enables
/// any renderer it had disabled, so nothing is left invisible. Undo-able (Ctrl/Cmd+Z).
/// </summary>
public static class RemoveCullableObjects
{
    [MenuItem("Tools/Optimization/Remove All CullableObject Components")]
    public static void RemoveAll()
    {
        CullableObject[] found = Object.FindObjectsByType<CullableObject>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (found.Length == 0)
        {
            Debug.Log("[Culling] No CullableObject components found in the scene.");
            return;
        }

        if (!EditorUtility.DisplayDialog("Remove CullableObject components?",
                $"This removes CullableObject from {found.Length} object(s) in the open scene " +
                "and re-enables any renderer it had turned off. Continue?", "Remove", "Cancel"))
        {
            return;
        }

        int removed = 0;
        foreach (CullableObject c in found)
        {
            if (c == null) continue;

            // Turn its renderers back on before removing it, in case it had hidden them.
            foreach (Renderer r in c.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Undo.RecordObject(r, "Remove CullableObject");
                r.enabled = true;
            }

            Undo.DestroyObjectImmediate(c);
            removed++;
        }

        Debug.Log($"[Culling] Removed CullableObject from {removed} object(s) and restored their renderers.");
    }
}
