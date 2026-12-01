using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Items > Create Hero ItemData Set
/// Creates one ItemData asset per name below, in Assets/ScriptableObjects/Items/, as ID_<Name>.
/// Guesses owner, tags, and take cost from the name; everything is isHero = true.
/// Re-running does not overwrite assets that already exist, so it is safe to run again
/// after adding names or fixing a guess by hand.
/// </summary>
public static class HeroItemBatchCreator
{
    private const string Folder = "Assets/ScriptableObjects/Items";

    // The names from the "key items" list. key_brother / key_sister / key_parents are door
    // keys (see Doors/KeyPickup), not boxable items, so they are skipped here.
    private static readonly string[] Names =
    {
        "Book0", "fishingpole", "ac_dc", "skateboard", "recording", "familypic",
        "teddybear", "gameboy", "sunglasses", "aeroplane", "guitar", "amp", "mic",
        "momcamera", "vinyl", "weight", "momsbowl", "beerbottle", "football",
        "RUBIKSCUBE", "headphones", "dadwatch"
    };

    [MenuItem("Tools/Items/Create Hero ItemData Set")]
    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects"))
            AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Items");

        int created = 0, skipped = 0;
        foreach (string raw in Names)
        {
            string id = raw;
            string path = $"{Folder}/ID_{id}.asset";

            if (AssetDatabase.LoadAssetAtPath<ItemData>(path) != null)
            {
                skipped++;
                continue;
            }

            ItemData data = ScriptableObject.CreateInstance<ItemData>();
            data.id = id;
            data.displayName = Prettify(raw);
            data.isHero = true;
            data.takeCost = GuessTakeCost(raw);
            data.owner = GuessOwner(raw);
            data.tags = GuessTags(raw, data.owner);
            data.subtitle = ""; // left for writing

            AssetDatabase.CreateAsset(data, path);
            created++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Items] Created {created} ItemData asset(s) in {Folder}, skipped {skipped} that already existed.");

        if (created > 0)
            EditorUtility.DisplayDialog("Hero items created",
                $"Created {created} ItemData asset(s) in:\n{Folder}\n\n" +
                "Owner, tags and take cost are guesses from the name. Check each one, " +
                "then write its Subtitle (the inspect line) and Scribbled Note.",
                "OK");
    }

    // ------------------------------------------------------------------ GUESS
    private static string Prettify(string raw)
    {
        // "momcamera" -> "Mom Camera", "RUBIKSCUBE" -> "Rubiks Cube", "ac_dc" -> "Ac Dc"
        string s = raw.Replace('_', ' ');
        s = Regex.Replace(s, "(?<=[a-z])(?=[A-Z])", " ");          // camelCase split
        s = Regex.Replace(s, "([a-zA-Z])(\\d)", "$1 $2");          // letters, digits
        if (s == s.ToUpperInvariant()) s = s.ToLowerInvariant();   // RUBIKSCUBE -> rubikscube
        else s = InsertKnownWordBreaks(s);

        var words = new List<string>(s.Split(' ', System.StringSplitOptions.RemoveEmptyEntries));
        for (int i = 0; i < words.Count; i++)
            words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1).ToLowerInvariant();
        return string.Join(" ", words);
    }

    /// <summary>Splits a few known glued-together words the simple rules above miss.</summary>
    private static string InsertKnownWordBreaks(string s)
    {
        string[] knownSecond = { "camera", "bowl", "cube" };
        foreach (string word in knownSecond)
        {
            int idx = s.ToLowerInvariant().IndexOf(word);
            if (idx > 0) s = s.Substring(0, idx) + " " + s.Substring(idx);
        }
        return s;
    }

    private static int GuessTakeCost(string raw)
    {
        string n = raw.ToLowerInvariant();
        bool big = n.Contains("guitar") || n.Contains("amp") || n.Contains("skateboard")
                || n.Contains("aeroplane") || n.Contains("football");
        return big ? 2 : 1;
    }

    private static Owner GuessOwner(string raw)
    {
        string n = raw.ToLowerInvariant();
        if (n.Contains("mom")) return Owner.Mom;
        if (n.Contains("dad")) return Owner.Dad;

        // Items that read as a brother's or sister's by type, since the names
        // themselves carry no owner. Adjust these by hand where they do not fit.
        string[] brotherish = { "skateboard", "ac_dc", "gameboy", "guitar", "amp", "mic",
                                 "headphones", "rubikscube", "football", "aeroplane" };
        string[] sisterish  = { "teddybear", "sunglasses", "vinyl", "fishingpole" };

        foreach (string w in brotherish) if (n.Contains(w.ToLowerInvariant())) return Owner.Brother;
        foreach (string w in sisterish) if (n.Contains(w.ToLowerInvariant())) return Owner.Sister;

        return Owner.Household; // familypic, recording, weight, beerbottle, book0: shared / unclear
    }

    private static ItemTags GuessTags(string raw, Owner owner)
    {
        string n = raw.ToLowerInvariant();
        ItemTags tags = ItemTags.None;

        if (owner == Owner.Mom || owner == Owner.Dad) tags |= ItemTags.Parent;
        if (owner == Owner.Brother || owner == Owner.Sister) tags |= ItemTags.Sibling;
        if (owner == Owner.Me) tags |= ItemTags.Self;

        bool heirloomish = n.Contains("watch") || n.Contains("camera") || n.Contains("familypic")
                         || n.Contains("recording") || n.Contains("vinyl") || n.Contains("bowl");
        if (heirloomish) tags |= ItemTags.Heirloom;

        bool practical = n.Contains("weight") || n.Contains("beerbottle") || n.Contains("headphones");
        if (practical) tags |= ItemTags.Practical;

        return tags;
    }
}
