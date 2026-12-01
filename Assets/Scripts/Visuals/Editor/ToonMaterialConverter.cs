using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Toon > Convert Selected Materials.
/// Select materials and/or folders in the Project window. Converts URP Lit,
/// Simple Lit and Standard materials to WhatStays/Toon, keeping colour and texture.
/// Materials embedded inside model files are read-only: use "Extract Materials" on the model first.
/// </summary>
public static class ToonMaterialConverter
{
    private static readonly string[] Convertible =
    {
        "Universal Render Pipeline/Lit",
        "Universal Render Pipeline/Simple Lit",
        "Universal Render Pipeline/Baked Lit",
        "Standard"
    };

    [MenuItem("Tools/Toon/Convert Selected Materials")]
    public static void Convert()
    {
        Shader toon = Shader.Find("WhatStays/Toon");
        if (toon == null)
        {
            Debug.LogError("[Toon] Shader 'WhatStays/Toon' not found. Import Toon.shader first.");
            return;
        }

        var paths = new List<string>();
        foreach (string guid in Selection.assetGUIDs)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(path))
            {
                foreach (string g in AssetDatabase.FindAssets("t:Material", new[] { path }))
                    paths.Add(AssetDatabase.GUIDToAssetPath(g));
            }
            else if (AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(Material))
            {
                paths.Add(path);
            }
        }

        if (paths.Count == 0)
        {
            Debug.LogWarning("[Toon] Select one or more materials or folders in the Project window first.");
            return;
        }

        int converted = 0, skipped = 0;
        foreach (string path in paths)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == toon) { skipped++; continue; }
            if (System.Array.IndexOf(Convertible, m.shader.name) < 0) { skipped++; continue; }

            Color color = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor")
                        : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;

            string texProp = m.HasProperty("_BaseMap") ? "_BaseMap" : (m.HasProperty("_MainTex") ? "_MainTex" : null);
            Texture tex = texProp != null ? m.GetTexture(texProp) : null;
            Vector2 scale = texProp != null ? m.GetTextureScale(texProp) : Vector2.one;
            Vector2 offset = texProp != null ? m.GetTextureOffset(texProp) : Vector2.zero;

            Undo.RecordObject(m, "Convert to Toon");
            m.shader = toon;
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", scale);
            m.SetTextureOffset("_BaseMap", offset);
            EditorUtility.SetDirty(m);
            converted++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Toon] Converted {converted} material(s), skipped {skipped}.");
    }
}
