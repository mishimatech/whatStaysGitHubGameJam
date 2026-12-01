using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Items > Fill Hero Item Writing (keep existing text)
/// Tools > Items > Fill Hero Item Writing (overwrite all)
/// Writes draft Subtitle, Scribbled Note, Leave Behind Line, Sell Line and Ending Caption onto
/// the ItemData assets created by HeroItemBatchCreator (Assets/ScriptableObjects/Items/ID_<id>.asset).
/// Also nudges a few owners toward a better fit for the writing (see Lines below).
/// The "keep existing text" version only fills fields that are still empty, so your own
/// edits are never overwritten; the "overwrite all" version replaces every field below.
/// </summary>
public static class HeroItemWritingFiller
{
    private const string Folder = "Assets/ScriptableObjects/Items";

    private class Line
    {
        public Owner? ownerOverride;
        public string subtitle = "";
        public string note = "";
        public string leaveBehind = "";
        public string sell = "";
        public string caption = "";
    }

    private static readonly Dictionary<string, Line> Lines = new Dictionary<string, Line>
    {
        ["Book0"] = new Line
        {
            subtitle = "Spine's broken in three places. Every one of them read this at some point.",
            leaveBehind = "Let the next family find it funny too.",
            caption = "the book everyone read"
        },
        ["fishingpole"] = new Line
        {
            ownerOverride = Owner.Dad,
            subtitle = "Dad swore this was good luck. It never once caught anything.",
            leaveBehind = "No one else fishes. Let it go with the house.",
            sell = "Someone will use it better than it was ever used here.",
            caption = "dad's lucky fishing pole"
        },
        ["ac_dc"] = new Line
        {
            subtitle = "His first tape. He played side B until it warped.",
            note = "DO NOT TOUCH -- underlined twice",
            sell = "Somebody's collection now. Not ours anymore.",
            caption = "his favourite tape"
        },
        ["skateboard"] = new Line
        {
            subtitle = "Griptape's gone smooth in the middle. He never once wore a helmet.",
            leaveBehind = "Too big to carry for something he outgrew years ago.",
            caption = "his old board"
        },
        ["recording"] = new Line
        {
            subtitle = "An old voicemail tape. He never labelled which message it was.",
            caption = "a voice no one's heard in years"
        },
        ["familypic"] = new Line
        {
            subtitle = "Four of them, squinting into the sun. Nobody remembers who took it.",
            note = "Back reads: \"summer, the good one\"",
            caption = "the four of them, squinting"
        },
        ["teddybear"] = new Line
        {
            subtitle = "One eye's missing. She still slept with it until she was eleven.",
            leaveBehind = "Let the house keep this one. Some things belong to being small.",
            caption = "her bear, one eye short"
        },
        ["gameboy"] = new Line
        {
            subtitle = "Battery cover's held on with tape. It probably still works.",
            sell = "Worth more to a stranger than it ever was to us.",
            caption = "his gameboy, taped shut"
        },
        ["sunglasses"] = new Line
        {
            subtitle = "Too big for her face. She wore them anyway, all summer.",
            caption = "sister's too-big sunglasses"
        },
        ["aeroplane"] = new Line
        {
            ownerOverride = Owner.Me,
            subtitle = "A toy plane missing a wheel. I flew it off every piece of furniture in this house.",
            leaveBehind = "Some things are supposed to stay in a childhood bedroom.",
            caption = "the plane missing a wheel"
        },
        ["guitar"] = new Line
        {
            subtitle = "Three strings left. He swore he'd restring it eventually.",
            sell = "Someone will actually play it again.",
            caption = "his guitar, three strings"
        },
        ["amp"] = new Line
        {
            subtitle = "Too loud for this house, every single time.",
            caption = "the amp that was too loud"
        },
        ["mic"] = new Line
        {
            subtitle = "He sang into this with a hairbrush more than he ever sang into a crowd.",
            caption = "the hairbrush mic, basically"
        },
        ["momcamera"] = new Line
        {
            subtitle = "Mom's camera. Half the photos in this house came from it.",
            sell = "It deserves someone who'll actually load film in it.",
            caption = "mom's camera"
        },
        ["vinyl"] = new Line
        {
            ownerOverride = Owner.Dad,
            subtitle = "Dad's records. He always said he'd get a new player someday.",
            sell = "A collector will treat these better than a box in a garage would.",
            caption = "dad's records, never replayed"
        },
        ["weight"] = new Line
        {
            subtitle = "One dumbbell. The other one disappeared years ago.",
            caption = "the one dumbbell left"
        },
        ["momsbowl"] = new Line
        {
            subtitle = "Mom's good bowl. Only came out for guests.",
            sell = "Somebody's good bowl now, I suppose.",
            caption = "mom's good bowl"
        },
        ["beerbottle"] = new Line
        {
            ownerOverride = Owner.Dad,
            subtitle = "Dad's last bottle from that brewery that doesn't exist anymore.",
            leaveBehind = "Empty bottles don't need to come with me.",
            caption = "dad's bottle, from a brewery that's gone"
        },
        ["football"] = new Line
        {
            subtitle = "Scuffed on one side from hitting the same wall, over and over.",
            caption = "the ball that hit the wall too many times"
        },
        ["RUBIKSCUBE"] = new Line
        {
            ownerOverride = Owner.Me,
            subtitle = "Never solved. Not once. I used to just turn it to feel like I was doing something.",
            caption = "the cube I never solved"
        },
        ["headphones"] = new Line
        {
            subtitle = "One ear cushion's gone. Still works, somehow.",
            caption = "the headphones with one cushion"
        },
        ["dadwatch"] = new Line
        {
            subtitle = "He never wore it to the office. Said it was for good days.",
            note = "Engraved on the back, too small to read anymore",
            sell = "It kept good time. Someone else can keep it keeping time.",
            caption = "dad's watch, for good days"
        },
    };

    [MenuItem("Tools/Items/Fill Hero Item Writing (keep existing text)")]
    public static void FillKeepExisting() => Run(overwrite: false);

    [MenuItem("Tools/Items/Fill Hero Item Writing (overwrite all)")]
    public static void FillOverwriteAll()
    {
        if (EditorUtility.DisplayDialog("Overwrite all writing?",
                "This replaces Subtitle, Scribbled Note, Leave Behind Line, Sell Line and Ending Caption " +
                "on every matching item, even ones you already wrote. Continue?", "Overwrite", "Cancel"))
        {
            Run(overwrite: true);
        }
    }

    private static void Run(bool overwrite)
    {
        int updated = 0, missing = 0, ownerChanged = 0;

        foreach (var pair in Lines)
        {
            string path = $"{Folder}/ID_{pair.Key}.asset";
            ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (data == null)
            {
                Debug.LogWarning($"[Items] No asset at {path}. Run Tools > Items > Create Hero ItemData Set first.");
                missing++;
                continue;
            }

            Line line = pair.Value;
            Undo.RecordObject(data, "Fill hero item writing");
            bool changed = false;

            changed |= SetIfAllowed(ref data.subtitle, line.subtitle, overwrite);
            changed |= SetIfAllowed(ref data.scribbledNote, line.note, overwrite);
            changed |= SetIfAllowed(ref data.leaveBehindLine, line.leaveBehind, overwrite);
            changed |= SetIfAllowed(ref data.sellLine, line.sell, overwrite);
            changed |= SetIfAllowed(ref data.endingCaption, line.caption, overwrite);

            if (line.ownerOverride.HasValue && data.owner != line.ownerOverride.Value)
            {
                data.owner = line.ownerOverride.Value;
                ownerChanged++;
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(data);
                updated++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Items] Updated {updated} item(s), {ownerChanged} owner change(s), {missing} asset(s) not found.");
    }

    /// <summary>Only writes when overwrite is true, or the field is currently empty.</summary>
    private static bool SetIfAllowed(ref string field, string value, bool overwrite)
    {
        if (string.IsNullOrEmpty(value)) return false;
        if (!overwrite && !string.IsNullOrWhiteSpace(field)) return false;
        if (field == value) return false;

        field = value;
        return true;
    }
}
