using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum TutorialCondition { Move, Look, Interact, OpenPhone }

[System.Serializable]
public class TutorialStep
{
    [TextArea] public string text;
    public TutorialCondition condition;
}

/// <summary>
/// Shows one instruction at a time (move, look, interact, open phone) and only advances once
/// the player has actually done it. Builds its own UI at runtime. Put it on an always-active
/// object (for example the Player). Hides itself while the intro plays, while the game is
/// paused, or while any object in "Hide While Active" is on (menu screen, etc.).
/// </summary>
public class TutorialSequence : MonoBehaviour
{
    public static bool IsRunning { get; private set; }
    public static bool IsDone { get; private set; }

    [SerializeField] private FirstPersonController player;

    [Header("Steps")]
    [SerializeField]
    private List<TutorialStep> steps = new List<TutorialStep>
    {
        new TutorialStep { text = "<b>WASD</b> to move", condition = TutorialCondition.Move },
        new TutorialStep { text = "Move the <b>mouse</b> to look around", condition = TutorialCondition.Look },
        new TutorialStep { text = "<b>E</b> to interact with objects", condition = TutorialCondition.Interact },
        new TutorialStep { text = "<b>Tab</b> to check your phone", condition = TutorialCondition.OpenPhone },
    };

    [Header("Visuals")]
    [SerializeField] private TMP_FontAsset tutorialFont;
    [SerializeField] private float fontSize = 30f;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private TextAlignmentOptions alignment = TextAlignmentOptions.Center;
    [Tooltip("Outline thickness (0 = off). Helps readability now that there's no background.")]
    [Range(0f, 1f)] [SerializeField] private float outlineWidth = 0f;
    [SerializeField] private Color outlineColor = Color.black;
    [Tooltip("Distance from the bottom of the screen (reference resolution 1920x1080).")]
    [SerializeField] private float bottomOffset = 260f;
    [SerializeField] private Vector2 boxSize = new Vector2(900f, 64f);
    [SerializeField] private int canvasSortingOrder = 40;

    [Header("Hide While Active")]
    [Tooltip("Drag your main menu / pause menu / cutscene objects here. The tutorial is hidden while any of them is active.")]
    [SerializeField] private GameObject[] hideWhileActive;
    [Tooltip("Also hide when Time.timeScale is 0 (typical pause behaviour).")]
    [SerializeField] private bool hideWhenPaused = true;

    [Header("Testing")]
    [SerializeField] private bool skipTutorial = false;

    [Header("Thresholds")]
    [Tooltip("Metres the player must walk to clear the Move step.")]
    [SerializeField] private float moveDistance = 2f;
    [Tooltip("Summed raw mouse movement (pixels) to clear the Look step.")]
    [SerializeField] private float lookDelta = 350f;

    [Header("Timing")]
    [Tooltip("Seconds after the scene starts before the first instruction appears.")]
    [SerializeField] private float startDelay = 5f;
    [SerializeField] private float fadeTime = 0.35f;
    [SerializeField] private float gapTime = 0.5f;

    private GameObject canvasObject;
    private CanvasGroup group;
    private TMP_Text text;
    private float stepAlpha;

    private void Awake()
    {
        BuildUI();
    }

    private void Start()
    {
        if (skipTutorial)
        {
            canvasObject.SetActive(false);
            IsDone = true;
            return;
        }
        if (player == null) player = FindAnyObjectByType<FirstPersonController>();
        StartCoroutine(Run());
    }

    private void Update()
    {
        if (group == null || IsDone) return;
        group.alpha = IsBlocked() ? 0f : stepAlpha;
    }

    private void OnDestroy()
    {
        IsRunning = false;
    }

    // Anything that should hide the tutorial text.
    private bool IsBlocked()
    {
        if (IntroSequence.IsRunning) return true;
        if (hideWhenPaused && Time.timeScale <= 0f) return true;

        if (hideWhileActive != null)
        {
            for (int i = 0; i < hideWhileActive.Length; i++)
            {
                GameObject go = hideWhileActive[i];
                if (go != null && go.activeInHierarchy) return true;
            }
        }
        return false;
    }

    // -------------------------------------------------------------- SEQUENCE
    private IEnumerator Run()
    {
        // Fixed delay first. This also gives IntroSequence time to set IsRunning,
        // so we don't race it on frame 1.
        yield return WaitSeconds(startDelay);

        while (IsBlocked()) yield return null;

        IsRunning = true;

        foreach (TutorialStep step in steps)
        {
            if (string.IsNullOrWhiteSpace(step.text)) continue;

            while (IsBlocked()) yield return null;

            text.text = step.text;
            yield return FadeGroup(0f, 1f);
            yield return WaitForCondition(step.condition);
            yield return FadeGroup(1f, 0f);
            yield return WaitSeconds(gapTime);
        }

        IsRunning = false;
        IsDone = true;
        canvasObject.SetActive(false);
    }

    private IEnumerator WaitForCondition(TutorialCondition condition)
    {
        switch (condition)
        {
            case TutorialCondition.Move:      yield return WaitMove(); break;
            case TutorialCondition.Look:      yield return WaitLook(); break;
            case TutorialCondition.Interact:  yield return WaitInteract(); break;
            case TutorialCondition.OpenPhone: yield return WaitPhone(); break;
        }
    }

    private IEnumerator WaitMove()
    {
        if (player == null) yield break;

        Vector3 last = player.transform.position;
        float accumulated = 0f;

        while (accumulated < moveDistance)
        {
            Vector3 current = player.transform.position;
            Vector3 delta = current - last;
            delta.y = 0f;
            accumulated += delta.magnitude;
            last = current;
            yield return null;
        }
    }

    private IEnumerator WaitLook()
    {
        float accumulated = 0f;
        while (accumulated < lookDelta)
        {
            Mouse mouse = Mouse.current;
            // Don't count mouse movement while a menu/intro is up.
            if (mouse != null && !IsBlocked()) accumulated += mouse.delta.ReadValue().magnitude;
            yield return null;
        }
    }

    private IEnumerator WaitInteract()
    {
        bool done = false;
        System.Action handler = () => done = true;

        Interactor.OnInteracted += handler;
        while (!done) yield return null;
        Interactor.OnInteracted -= handler;
    }

    private IEnumerator WaitPhone()
    {
        if (Phone.HasOpenedOnce) yield break;

        bool done = false;
        System.Action handler = () => done = true;

        Phone.OnOpened += handler;
        while (!done) yield return null;
        Phone.OnOpened -= handler;
    }

    // ----------------------------------------------------------------- FADES
    private IEnumerator FadeGroup(float from, float to)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime);
            stepAlpha = Mathf.Lerp(from, to, Mathf.Clamp01(t));
            yield return null;
        }
        stepAlpha = to;
    }

    private static IEnumerator WaitSeconds(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // ---------------------------------------------------------------------- UI
    private void BuildUI()
    {
        canvasObject = new GameObject("TutorialCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = canvasSortingOrder;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // No Image component = no grey background.
        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
        panelGo.transform.SetParent(canvasObject.transform, false);
        var rt = (RectTransform)panelGo.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, bottomOffset);
        rt.sizeDelta = boxSize;

        group = panelGo.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(panelGo.transform, false);
        var trt = (RectTransform)textGo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        text = textGo.GetComponent<TextMeshProUGUI>();
        text.alignment = alignment;
        if (tutorialFont != null) text.font = tutorialFont;
        text.fontSize = fontSize;
        text.color = textColor;
        text.richText = true;
        text.raycastTarget = false;

        if (outlineWidth > 0f)
        {
            text.outlineWidth = outlineWidth;
            text.outlineColor = outlineColor;
        }
    }
}