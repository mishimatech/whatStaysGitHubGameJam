using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Tools > UI > Build In-Game UI
/// Creates the Take counter, inspect overlay, checklist, pause menu and settings menu
/// under the scene's Canvas (creating a Canvas and EventSystem if needed) and wires
/// all references. Run once per scene. Delete "UI_InGame" to rebuild.
/// </summary>
public static class InGameUIBuilder
{
    internal static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.45f);
    internal static readonly Color MenuColor = new Color(0f, 0f, 0f, 0.75f);

    [MenuItem("Tools/UI/Build In-Game UI")]
    public static void Build()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) canvas = CreateCanvas();
        else if (canvas.transform.Find("UI_InGame") != null)
        {
            Debug.LogWarning("[UI] 'UI_InGame' already exists. Delete it first to rebuild.");
            return;
        }

        EnsureEventSystem();

        RectTransform root = NewRect("UI_InGame", canvas.transform);
        Stretch(root);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build In-Game UI");

        BuildTakeCounter(root);
        BuildInspectOverlay(root);
        // BuildChecklist(root);   // replaced by the in-world Phone (Tasks/Phone.cs)
        BuildMenus(root);

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[UI] In-game UI built under Canvas/UI_InGame.");
    }

    // ----------------------------------------------------------------- PIECES
    internal static void BuildTakeCounter(Transform parent)
    {
        RectTransform rt = NewRect("TakeCounter", parent);
        Place(rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -40), new Vector2(360, 50));

        CanvasGroup group = AddGroup(rt.gameObject, 0f);
        TMP_Text text = NewText(rt, "Text", "", 32, TextAlignmentOptions.Right);
        Stretch(text.rectTransform);

        HUD hud = rt.gameObject.AddComponent<HUD>();
        SetRef(hud, "takeText", text);
        SetRef(hud, "takeGroup", group);
    }

    internal static void BuildInspectOverlay(Transform parent)
    {
        RectTransform rt = NewRect("InspectOverlay", parent);
        Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -40), new Vector2(560, 220));
        AddBackground(rt.gameObject, PanelColor);
        CanvasGroup group = AddGroup(rt.gameObject, 0f);

        TMP_Text title = NewText(rt, "Title", "", 40, TextAlignmentOptions.TopLeft);
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(-32, 50));

        TMP_Text owner = NewText(rt, "Owner", "", 26, TextAlignmentOptions.TopLeft);
        owner.color = new Color(1f, 1f, 1f, 0.65f);
        Place(owner.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(-32, 34));

        TMP_Text note = NewText(rt, "Note", "", 28, TextAlignmentOptions.TopLeft);
        note.fontStyle = FontStyles.Italic;
        note.color = new Color(1f, 0.95f, 0.8f, 1f);
        note.rectTransform.anchorMin = Vector2.zero;
        note.rectTransform.anchorMax = Vector2.one;
        note.rectTransform.offsetMin = new Vector2(16, 12);
        note.rectTransform.offsetMax = new Vector2(-16, -104);

        InspectOverlay overlay = rt.gameObject.AddComponent<InspectOverlay>();
        SetRef(overlay, "group", group);
        SetRef(overlay, "titleText", title);
        SetRef(overlay, "ownerText", owner);
        SetRef(overlay, "noteText", note);
    }

    internal static void BuildChecklist(Transform parent)
    {
        RectTransform rt = NewRect("Checklist", parent);
        Place(rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(500, 560));
        AddBackground(rt.gameObject, PanelColor);
        CanvasGroup group = AddGroup(rt.gameObject, 0f);

        TMP_Text body = NewText(rt, "Body", "", 26, TextAlignmentOptions.TopLeft);
        body.rectTransform.anchorMin = Vector2.zero;
        body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(24, 24);
        body.rectTransform.offsetMax = new Vector2(-24, -24);

        ChecklistUI checklist = rt.gameObject.AddComponent<ChecklistUI>();
        SetRef(checklist, "group", group);
        SetRef(checklist, "bodyText", body);
    }

    internal static void BuildMenus(Transform parent)
    {
        // Always-active holder so settings are applied at startup.
        RectTransform menus = NewRect("UIMenus", parent);
        Stretch(menus);

        PauseMenu pause = menus.gameObject.AddComponent<PauseMenu>();
        SettingsMenu settings = menus.gameObject.AddComponent<SettingsMenu>();

        // ---- Pause panel
        RectTransform pausePanel = NewRect("PausePanel", menus);
        Stretch(pausePanel);
        AddBackground(pausePanel.gameObject, MenuColor).raycastTarget = true;

        TMP_Text pauseTitle = NewText(pausePanel, "Title", "Paused", 64, TextAlignmentOptions.Center);
        Place(pauseTitle.rectTransform, Center, Center, Center, new Vector2(0, 200), new Vector2(600, 90));

        Button resume = NewButton(pausePanel, "ResumeButton", "Resume", new Vector2(0, 60));
        Button settingsBtn = NewButton(pausePanel, "SettingsButton", "Settings", new Vector2(0, -30));
        Button mainMenu = NewButton(pausePanel, "MainMenuButton", "Main menu", new Vector2(0, -120));
        pausePanel.gameObject.SetActive(false);

        // ---- Settings panel
        RectTransform settingsPanel = NewRect("SettingsPanel", menus);
        Stretch(settingsPanel);
        AddBackground(settingsPanel.gameObject, new Color(0f, 0f, 0f, 0.92f)).raycastTarget = true;

        TMP_Text settingsTitle = NewText(settingsPanel, "Title", "Settings", 54, TextAlignmentOptions.Center);
        Place(settingsTitle.rectTransform, Center, Center, Center, new Vector2(0, 450), new Vector2(600, 80));

        float y = 360f;
        const float step = 56f;
        Slider master = NewSliderRow(settingsPanel, "Master volume", y, 0f, 1f); y -= step;
        Slider music = NewSliderRow(settingsPanel, "Music", y, 0f, 1f); y -= step;
        Slider ambience = NewSliderRow(settingsPanel, "Ambience", y, 0f, 1f); y -= step;
        Slider sfx = NewSliderRow(settingsPanel, "Effects", y, 0f, 1f); y -= step;
        Slider voice = NewSliderRow(settingsPanel, "Narration volume", y, 0f, 1f); y -= step;
        Slider sens = NewSliderRow(settingsPanel, "Mouse sensitivity", y, 0.02f, 0.4f); y -= step;
        Toggle invert = NewToggleRow(settingsPanel, "Invert Y", y); y -= step;
        Toggle bob = NewToggleRow(settingsPanel, "Head bob", y); y -= step;
        Toggle subs = NewToggleRow(settingsPanel, "Subtitles", y); y -= step;
        Toggle skip = NewToggleRow(settingsPanel, "Skip narration audio", y); y -= step;

        Button close = NewButton(settingsPanel, "CloseButton", "Back", new Vector2(0, y - 30f));
        settingsPanel.gameObject.SetActive(false);

        // ---- Wire references
        SetRef(settings, "panel", settingsPanel.gameObject);
        SetRef(settings, "closeButton", close);
        SetRef(settings, "master", master);
        SetRef(settings, "music", music);
        SetRef(settings, "ambience", ambience);
        SetRef(settings, "sfx", sfx);
        SetRef(settings, "voice", voice);
        SetRef(settings, "sensitivity", sens);
        SetRef(settings, "invertY", invert);
        SetRef(settings, "headBob", bob);
        SetRef(settings, "subtitles", subs);
        SetRef(settings, "skipNarration", skip);

        SetRef(pause, "panel", pausePanel.gameObject);
        SetRef(pause, "resumeButton", resume);
        SetRef(pause, "settingsButton", settingsBtn);
        SetRef(pause, "mainMenuButton", mainMenu);
        SetRef(pause, "settings", settings);
    }

    // ---------------------------------------------------------------- CONTROLS
    internal static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    internal static Button NewButton(Transform parent, string name, string label, Vector2 pos)
    {
        GameObject go = TMP_DefaultControls.CreateButton(TmpResources());
        go.name = name;
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, Center, Center, Center, pos, new Vector2(380, 64));

        TMP_Text text = go.GetComponentInChildren<TMP_Text>();
        text.text = label;
        text.fontSize = 30;
        return go.GetComponent<Button>();
    }

    internal static Slider NewSliderRow(Transform parent, string label, float y, float min, float max)
    {
        TMP_Text text = NewText(parent, label + " label", label, 30, TextAlignmentOptions.MidlineLeft);
        Place(text.rectTransform, Center, Center, new Vector2(0, 0.5f), new Vector2(-430, y), new Vector2(380, 40));

        GameObject go = DefaultControls.CreateSlider(UiResources());
        go.name = label + " slider";
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, Center, Center, new Vector2(1, 0.5f), new Vector2(430, y), new Vector2(440, 28));

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = max;
        return slider;
    }

    internal static Toggle NewToggleRow(Transform parent, string label, float y)
    {
        TMP_Text text = NewText(parent, label + " label", label, 30, TextAlignmentOptions.MidlineLeft);
        Place(text.rectTransform, Center, Center, new Vector2(0, 0.5f), new Vector2(-430, y), new Vector2(380, 40));

        GameObject go = DefaultControls.CreateToggle(UiResources());
        go.name = label + " toggle";
        go.transform.SetParent(parent, false);

        // The row label replaces the toggle's own label.
        Transform ownLabel = go.transform.Find("Label");
        if (ownLabel != null) Object.DestroyImmediate(ownLabel.gameObject);

        Place((RectTransform)go.transform, Center, Center, new Vector2(1, 0.5f), new Vector2(430, y), new Vector2(26, 26));
        return go.GetComponent<Toggle>();
    }

    // ----------------------------------------------------------------- HELPERS
    internal static Canvas CreateCanvas()
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Undo.RegisterCreatedObjectUndo(go, "Create Canvas");
        return canvas;
    }

    internal static void EnsureEventSystem()
    {
        EventSystem es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            es = go.GetComponent<EventSystem>();
        }

        // The project uses the new Input System, so the old module would throw errors.
        StandaloneInputModule old = es.GetComponent<StandaloneInputModule>();
        if (old != null) Object.DestroyImmediate(old);

        InputSystemUIInputModule module = es.GetComponent<InputSystemUIInputModule>();
        if (module == null)
        {
            module = es.gameObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }

    internal static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    internal static TMP_Text NewText(Transform parent, string name, string text, float size, TextAlignmentOptions align)
    {
        GameObject go = TMP_DefaultControls.CreateText(TmpResources());
        go.name = name;
        go.transform.SetParent(parent, false);

        TMP_Text t = go.GetComponent<TMP_Text>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    internal static Image AddBackground(GameObject go, Color color)
    {
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    internal static CanvasGroup AddGroup(GameObject go, float alpha)
    {
        CanvasGroup g = go.AddComponent<CanvasGroup>();
        g.alpha = alpha;
        g.interactable = false;
        g.blocksRaycasts = false;
        return g;
    }

    internal static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    internal static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                              Vector2 anchoredPos, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
    }

    internal static void SetRef(Component target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogError($"[UI] Field '{field}' not found on {target.GetType().Name}.");
            return;
        }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static Sprite Builtin(string path) => AssetDatabase.GetBuiltinExtraResource<Sprite>(path);

    internal static DefaultControls.Resources UiResources() => new DefaultControls.Resources
    {
        standard = Builtin("UI/Skin/UISprite.psd"),
        background = Builtin("UI/Skin/Background.psd"),
        inputField = Builtin("UI/Skin/InputFieldBackground.psd"),
        knob = Builtin("UI/Skin/Knob.psd"),
        checkmark = Builtin("UI/Skin/Checkmark.psd"),
        dropdown = Builtin("UI/Skin/DropdownArrow.psd"),
        mask = Builtin("UI/Skin/UIMask.psd")
    };

    internal static TMP_DefaultControls.Resources TmpResources() => new TMP_DefaultControls.Resources
    {
        standard = Builtin("UI/Skin/UISprite.psd"),
        background = Builtin("UI/Skin/Background.psd"),
        inputField = Builtin("UI/Skin/InputFieldBackground.psd"),
        knob = Builtin("UI/Skin/Knob.psd"),
        checkmark = Builtin("UI/Skin/Checkmark.psd"),
        dropdown = Builtin("UI/Skin/DropdownArrow.psd"),
        mask = Builtin("UI/Skin/UIMask.psd")
    };
}