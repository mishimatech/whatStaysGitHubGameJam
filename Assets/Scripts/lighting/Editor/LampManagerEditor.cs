using UnityEditor;
using UnityEngine;

/// <summary>
/// Adds buttons to the LampManager Inspector. They work in edit mode and in play mode.
/// In edit mode they preview the lamps and store on/off as each lamp's Start On setting.
/// </summary>
[CustomEditor(typeof(LampManager))]
public class LampManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Lamps in this scene", EditorStyles.boldLabel);

        Lamp[] lamps = FindObjectsByType<Lamp>(FindObjectsInactive.Include);
        EditorGUILayout.HelpBox($"{lamps.Length} lamp(s) found.", MessageType.None);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("All lamps ON", GUILayout.Height(30))) SetAll(lamps, true);
            if (GUILayout.Button("All lamps OFF", GUILayout.Height(30))) SetAll(lamps, false);
        }

        if (!Application.isPlaying)
            EditorGUILayout.HelpBox("In edit mode this also sets every lamp's Start On value.", MessageType.Info);
    }

    private static void SetAll(Lamp[] lamps, bool on)
    {
        if (Application.isPlaying)
        {
            Lamp.SetAll(on);
            return;
        }

        foreach (Lamp lamp in lamps)
        {
            Undo.RecordObject(lamp, on ? "Lamps on" : "Lamps off");
            lamp.EditorPreview(on);
        }
        SceneView.RepaintAll();
    }
}
