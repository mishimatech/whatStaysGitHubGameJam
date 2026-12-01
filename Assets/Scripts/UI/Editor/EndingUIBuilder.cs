using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > UI > Build Ending UI
/// Creates the "Are you done?" prompt, the fade overlay, the ending screen and the
/// EndingController, and wires everything. Also creates the EpilogueTexts asset.
/// Run once per scene, after Tools > UI > Build In-Game UI.
/// </summary>
public static class EndingUIBuilder
{
    private const string ConfigFolder = "Assets/ScriptableObjects/Config";

    [MenuItem("Tools/UI/Build Ending UI")]
    public static void Build()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[UI] No Canvas in the scene. Run Tools > UI > Build In-Game UI first.");
            return;
        }
        if (canvas.transform.Find("UI_Ending") != null)
        {
            Debug.LogWarning("[UI] 'UI_Ending' already exists. Delete it first to rebuild.");
            return;
        }

        RectTransform root = InGameUIBuilder.NewRect("UI_Ending", canvas.transform);
        InGameUIBuilder.Stretch(root);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Ending UI");

        // ---- Full-screen black fade (below the ending screen)
        RectTransform fadeRt = InGameUIBuilder.NewRect("FadeOverlay", root);
        InGameUIBuilder.Stretch(fadeRt);
        InGameUIBuilder.AddBackground(fadeRt.gameObject, Color.black);
        CanvasGroup fade = InGameUIBuilder.AddGroup(fadeRt.gameObject, 0f);

        // ---- "Are you done?" prompt (holder stays active, panel starts hidden)
        RectTransform holder = InGameUIBuilder.NewRect("VanConfirm", root);
        InGameUIBuilder.Stretch(holder);
        VanConfirmUI confirm = holder.gameObject.AddComponent<VanConfirmUI>();

        RectTransform panel = InGameUIBuilder.NewRect("VanConfirmPanel", holder);
        InGameUIBuilder.Stretch(panel);
        InGameUIBuilder.AddBackground(panel.gameObject, new Color(0f, 0f, 0f, 0.75f)).raycastTarget = true;

        TMP_Text message = InGameUIBuilder.NewText(panel, "Message", "Are you done?", 56, TextAlignmentOptions.Center);
        message.richText = true;
        InGameUIBuilder.Place(message.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            InGameUIBuilder.Center, new Vector2(0, 100), new Vector2(1100, 320));

        Button yes = InGameUIBuilder.NewButton(panel, "YesButton", "Yes, I'm done", new Vector2(-230, -170));
        Button notYet = InGameUIBuilder.NewButton(panel, "NotYetButton", "Not yet", new Vector2(230, -170));
        panel.gameObject.SetActive(false);

        // ---- Ending screen (drawn on top of the fade)
        RectTransform screenRt = InGameUIBuilder.NewRect("EndingScreen", root);
        InGameUIBuilder.Stretch(screenRt);
        CanvasGroup screen = InGameUIBuilder.AddGroup(screenRt.gameObject, 0f);

        TMP_Text title = InGameUIBuilder.NewText(screenRt, "Title", "What Stays", 72, TextAlignmentOptions.Center);
        InGameUIBuilder.Place(title.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            InGameUIBuilder.Center, new Vector2(0, 440), new Vector2(900, 100));

        TMP_Text took = Column(screenRt, "Took", -600f);
        TMP_Text sold = Column(screenRt, "Sold", 0f);
        TMP_Text left = Column(screenRt, "Left", 600f);

        TMP_Text epilogue = InGameUIBuilder.NewText(screenRt, "Epilogue", "", 36, TextAlignmentOptions.Center);
        epilogue.fontStyle = FontStyles.Italic;
        InGameUIBuilder.Place(epilogue.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            InGameUIBuilder.Center, new Vector2(0, -330), new Vector2(1300, 170));

        Button mainMenu = InGameUIBuilder.NewButton(screenRt, "MainMenuButton", "Main menu", new Vector2(-220, -480));
        Button quit = InGameUIBuilder.NewButton(screenRt, "QuitButton", "Quit", new Vector2(220, -480));

        // ---- Controller
        RectTransform controllerRt = InGameUIBuilder.NewRect("EndingController", root);
        EndingController ending = controllerRt.gameObject.AddComponent<EndingController>();

        EpilogueTexts texts = GetOrCreateEpilogueTexts();

        InGameUIBuilder.SetRef(ending, "fade", fade);
        InGameUIBuilder.SetRef(ending, "screen", screen);
        InGameUIBuilder.SetRef(ending, "tookText", took);
        InGameUIBuilder.SetRef(ending, "soldText", sold);
        InGameUIBuilder.SetRef(ending, "leftText", left);
        InGameUIBuilder.SetRef(ending, "epilogueText", epilogue);
        InGameUIBuilder.SetRef(ending, "mainMenuButton", mainMenu);
        InGameUIBuilder.SetRef(ending, "quitButton", quit);
        InGameUIBuilder.SetRef(ending, "epilogueTexts", texts);

        InGameUIBuilder.SetRef(confirm, "panel", panel.gameObject);
        InGameUIBuilder.SetRef(confirm, "messageText", message);
        InGameUIBuilder.SetRef(confirm, "yesButton", yes);
        InGameUIBuilder.SetRef(confirm, "notYetButton", notYet);
        InGameUIBuilder.SetRef(confirm, "ending", ending);

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[UI] Ending UI built under Canvas/UI_Ending. Add a VanInteractable to the van and set the Look Back Point on EndingController.");
    }

    private static TMP_Text Column(Transform parent, string name, float x)
    {
        TMP_Text t = InGameUIBuilder.NewText(parent, name, "", 28, TextAlignmentOptions.TopLeft);
        t.enableAutoSizing = true;
        t.fontSizeMin = 18;
        t.fontSizeMax = 28;
        InGameUIBuilder.Place(t.rectTransform, InGameUIBuilder.Center, InGameUIBuilder.Center,
            new Vector2(0.5f, 1f), new Vector2(x, 300), new Vector2(520, 520));
        return t;
    }

    private static EpilogueTexts GetOrCreateEpilogueTexts()
    {
        string path = ConfigFolder + "/EpilogueTexts.asset";
        var existing = AssetDatabase.LoadAssetAtPath<EpilogueTexts>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects"))
            AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
        if (!AssetDatabase.IsValidFolder(ConfigFolder))
            AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Config");

        var asset = ScriptableObject.CreateInstance<EpilogueTexts>();
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        return asset;
    }
}
