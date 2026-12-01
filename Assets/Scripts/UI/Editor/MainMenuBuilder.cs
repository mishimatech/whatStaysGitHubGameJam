using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > UI > Build Main Menu
/// Run this in a NEW empty scene saved as "MainMenu". Creates a Canvas, EventSystem, the title
/// screen, the credits panel and a settings panel, and wires everything.
/// </summary>
public static class MainMenuBuilder
{
    private const string DefaultCredits =
        "A game for the GitHub Game Jam\nTheme: Shift\n\n" +
        "Design and code\n(your names)\n\n" +
        "Art\n(your names)\n\n" +
        "Music\n(composer)\n\n" +
        "Third-party assets are listed in CREDITS.md in the project folder.";

    [MenuItem("Tools/UI/Build Main Menu")]
    public static void Build()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) canvas = InGameUIBuilder.CreateCanvas();
        else if (canvas.transform.Find("UI_MainMenu") != null)
        {
            Debug.LogWarning("[UI] 'UI_MainMenu' already exists. Delete it first to rebuild.");
            return;
        }

        InGameUIBuilder.EnsureEventSystem();

        RectTransform root = InGameUIBuilder.NewRect("UI_MainMenu", canvas.transform);
        InGameUIBuilder.Stretch(root);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Main Menu");

        // ---- Background
        RectTransform bg = InGameUIBuilder.NewRect("Background", root);
        InGameUIBuilder.Stretch(bg);
        InGameUIBuilder.AddBackground(bg.gameObject, new Color(0.08f, 0.07f, 0.07f, 1f));

        // ---- Controller holder (always active)
        RectTransform holder = InGameUIBuilder.NewRect("MainMenuController", root);
        InGameUIBuilder.Stretch(holder);
        MainMenu menu = holder.gameObject.AddComponent<MainMenu>();
        SettingsMenu settings = holder.gameObject.AddComponent<SettingsMenu>();

        // ---- Menu panel
        RectTransform menuPanel = InGameUIBuilder.NewRect("MenuPanel", holder);
        InGameUIBuilder.Stretch(menuPanel);

        TMP_Text title = InGameUIBuilder.NewText(menuPanel, "Title", "What Stays", 110, TextAlignmentOptions.Center);
        InGameUIBuilder.Place(title.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            InGameUIBuilder.Center, new Vector2(0, 250), new Vector2(1200, 160));

        TMP_Text subtitle = InGameUIBuilder.NewText(menuPanel, "Subtitle", "play with headphones", 30, TextAlignmentOptions.Center);
        subtitle.fontStyle = FontStyles.Italic;
        subtitle.color = new Color(1f, 1f, 1f, 0.55f);
        InGameUIBuilder.Place(subtitle.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            InGameUIBuilder.Center, new Vector2(0, 150), new Vector2(900, 50));

        Button start = InGameUIBuilder.NewButton(menuPanel, "StartButton", "Start", new Vector2(0, 20));
        Button settingsBtn = InGameUIBuilder.NewButton(menuPanel, "SettingsButton", "Settings", new Vector2(0, -70));
        Button credits = InGameUIBuilder.NewButton(menuPanel, "CreditsButton", "Credits", new Vector2(0, -160));
        Button quit = InGameUIBuilder.NewButton(menuPanel, "QuitButton", "Quit", new Vector2(0, -250));

        // ---- Credits panel
        RectTransform creditsPanel = InGameUIBuilder.NewRect("CreditsPanel", holder);
        InGameUIBuilder.Stretch(creditsPanel);
        InGameUIBuilder.AddBackground(creditsPanel.gameObject, new Color(0f, 0f, 0f, 0.9f)).raycastTarget = true;

        TMP_Text creditsTitle = InGameUIBuilder.NewText(creditsPanel, "Title", "Credits", 64, TextAlignmentOptions.Center);
        InGameUIBuilder.Place(creditsTitle.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            InGameUIBuilder.Center, new Vector2(0, 400), new Vector2(900, 90));

        TMP_Text creditsBody = InGameUIBuilder.NewText(creditsPanel, "Body", DefaultCredits, 32, TextAlignmentOptions.Top);
        InGameUIBuilder.Place(creditsBody.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            InGameUIBuilder.Center, new Vector2(0, 20), new Vector2(1000, 700));

        Button creditsBack = InGameUIBuilder.NewButton(creditsPanel, "BackButton", "Back", new Vector2(0, -420));
        creditsPanel.gameObject.SetActive(false);

        // ---- Settings panel
        RectTransform settingsPanel = InGameUIBuilder.NewRect("SettingsPanel", holder);
        InGameUIBuilder.Stretch(settingsPanel);
        InGameUIBuilder.AddBackground(settingsPanel.gameObject, new Color(0f, 0f, 0f, 0.92f)).raycastTarget = true;

        TMP_Text settingsTitle = InGameUIBuilder.NewText(settingsPanel, "Title", "Settings", 54, TextAlignmentOptions.Center);
        InGameUIBuilder.Place(settingsTitle.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            InGameUIBuilder.Center, new Vector2(0, 450), new Vector2(600, 80));

        float y = 360f;
        const float step = 56f;
        Slider master = InGameUIBuilder.NewSliderRow(settingsPanel, "Master volume", y, 0f, 1f); y -= step;
        Slider music = InGameUIBuilder.NewSliderRow(settingsPanel, "Music", y, 0f, 1f); y -= step;
        Slider ambience = InGameUIBuilder.NewSliderRow(settingsPanel, "Ambience", y, 0f, 1f); y -= step;
        Slider sfx = InGameUIBuilder.NewSliderRow(settingsPanel, "Effects", y, 0f, 1f); y -= step;
        Slider voice = InGameUIBuilder.NewSliderRow(settingsPanel, "Narration volume", y, 0f, 1f); y -= step;
        Slider sens = InGameUIBuilder.NewSliderRow(settingsPanel, "Mouse sensitivity", y, 0.02f, 0.4f); y -= step;
        Toggle invert = InGameUIBuilder.NewToggleRow(settingsPanel, "Invert Y", y); y -= step;
        Toggle bob = InGameUIBuilder.NewToggleRow(settingsPanel, "Head bob", y); y -= step;
        Toggle subs = InGameUIBuilder.NewToggleRow(settingsPanel, "Subtitles", y); y -= step;
        Toggle skip = InGameUIBuilder.NewToggleRow(settingsPanel, "Skip narration audio", y); y -= step;
        Button close = InGameUIBuilder.NewButton(settingsPanel, "CloseButton", "Back", new Vector2(0, y - 30f));
        settingsPanel.gameObject.SetActive(false);

        // ---- Wire references
        InGameUIBuilder.SetRef(settings, "panel", settingsPanel.gameObject);
        InGameUIBuilder.SetRef(settings, "closeButton", close);
        InGameUIBuilder.SetRef(settings, "master", master);
        InGameUIBuilder.SetRef(settings, "music", music);
        InGameUIBuilder.SetRef(settings, "ambience", ambience);
        InGameUIBuilder.SetRef(settings, "sfx", sfx);
        InGameUIBuilder.SetRef(settings, "voice", voice);
        InGameUIBuilder.SetRef(settings, "sensitivity", sens);
        InGameUIBuilder.SetRef(settings, "invertY", invert);
        InGameUIBuilder.SetRef(settings, "headBob", bob);
        InGameUIBuilder.SetRef(settings, "subtitles", subs);
        InGameUIBuilder.SetRef(settings, "skipNarration", skip);

        InGameUIBuilder.SetRef(menu, "menuPanel", menuPanel.gameObject);
        InGameUIBuilder.SetRef(menu, "creditsPanel", creditsPanel.gameObject);
        InGameUIBuilder.SetRef(menu, "settings", settings);
        InGameUIBuilder.SetRef(menu, "startButton", start);
        InGameUIBuilder.SetRef(menu, "settingsButton", settingsBtn);
        InGameUIBuilder.SetRef(menu, "creditsButton", credits);
        InGameUIBuilder.SetRef(menu, "quitButton", quit);
        InGameUIBuilder.SetRef(menu, "creditsBackButton", creditsBack);

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[UI] Main menu built. Save this scene as 'MainMenu' and add it to the build settings.");
    }
}
