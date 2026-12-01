using UnityEditor;
using UnityEngine;

/// <summary>Tools > Optimization > Culling Setup.</summary>
public class CullingSetupWindow : EditorWindow
{
    private float maxDistance = 0f;
    private bool skipLargeObjects = true;
    private float largeObjectSize = 8f;

    [MenuItem("Tools/Optimization/Culling Setup")]
    private static void Open() => GetWindow<CullingSetupWindow>("Culling Setup");

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Step 1: add a FrustumCuller to the scene (Tools below does not create it).\n" +
            "Step 2: use the buttons here to add CullableObject to props, then set a Max Distance on far-away clutter.",
            MessageType.Info);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Add CullableObject to renderers", EditorStyles.boldLabel);

        skipLargeObjects = EditorGUILayout.ToggleLeft(
            "Skip large objects (walls, floors, the house shell)", skipLargeObjects);
        using (new EditorGUI.DisabledScope(!skipLargeObjects))
        {
            largeObjectSize = EditorGUILayout.FloatField("  Skip if bounds diagonal is above (m)", largeObjectSize);
        }

        if (GUILayout.Button("Add CullableObject to every MeshRenderer in the scene", GUILayout.Height(28)))
            AddToAll();

        if (GUILayout.Button("Add CullableObject to selected objects only", GUILayout.Height(24)))
            AddToSelection();

        EditorGUILayout.Space(14);
        EditorGUILayout.LabelField("Set Max Distance on selected CullableObjects", EditorStyles.boldLabel);
        maxDistance = EditorGUILayout.FloatField("Max Distance (0 = unlimited)", maxDistance);

        if (GUILayout.Button("Apply to selected", GUILayout.Height(24)))
            ApplyMaxDistance();
    }

    private void AddToAll()
    {
        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int added = ProcessRenderers(renderers);
        Debug.Log($"[Culling] Added CullableObject to {added} object(s).");
    }

    private void AddToSelection()
    {
        int added = 0;
        foreach (GameObject go in Selection.gameObjects)
            added += ProcessRenderers(go.GetComponentsInChildren<MeshRenderer>(true));
        Debug.Log($"[Culling] Added CullableObject to {added} object(s) in the selection.");
    }

    private int ProcessRenderers(MeshRenderer[] renderers)
    {
        int added = 0;
        var seen = new System.Collections.Generic.HashSet<GameObject>();

        foreach (MeshRenderer r in renderers)
        {
            if (r == null) continue;
            GameObject go = r.gameObject;
            if (!seen.Add(go)) continue;
            if (go.GetComponent<CullableObject>() != null) continue;

            if (skipLargeObjects && r.bounds.size.magnitude > largeObjectSize) continue;

            Undo.AddComponent<CullableObject>(go);
            added++;
        }
        return added;
    }

    private void ApplyMaxDistance()
    {
        int changed = 0;
        foreach (GameObject go in Selection.gameObjects)
        {
            foreach (CullableObject c in go.GetComponentsInChildren<CullableObject>(true))
            {
                var so = new SerializedObject(c);
                so.FindProperty("maxDistance").floatValue = maxDistance;
                so.ApplyModifiedProperties();
                changed++;
            }
        }
        Debug.Log($"[Culling] Set Max Distance = {maxDistance} on {changed} object(s).");
    }
}
