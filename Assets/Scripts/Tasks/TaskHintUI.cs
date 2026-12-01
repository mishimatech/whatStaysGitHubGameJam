using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A small on-screen reminder of the current top task, shown only after the player has
/// pulled out the phone for the first time. Pops in, and when that task is completed a line
/// draws across it from the middle outward (a "scratched off" strike-through) before it
/// fades out and the next task takes its place. Builds its own UI, no manual setup needed.
/// Put this on an always-active object (for example the Player).
/// </summary>
public class TaskHintUI : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] private float popTime = 0.22f;
    [SerializeField] private float strikeTime = 0.35f;
    [SerializeField] private float holdAfterStrike = 0.9f;
    [SerializeField] private float fadeTime = 0.3f;

    [Header("Visuals")]
    [SerializeField] private TMP_FontAsset tutorialFont;
    [SerializeField] private float fontSize = 26f;
    [Tooltip("Outline thickness (0 = off). Helps readability now that there's no background.")]
    [Range(0f, 1f)] [SerializeField] private float outlineWidth = 0f;
    [SerializeField] private Color outlineColor = Color.black;

    [Header("Colours")]
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color doneColor = new Color(0.62f, 0.66f, 0.70f);

    private GameObject canvasObject;
    private CanvasGroup group;
    private RectTransform content;   // scaled for the pop-in
    private TMP_Text text;
    private RectTransform strike;

    private TaskEntry current;
    private bool animating;

    private void Awake()
    {
        BuildUI();
        group.alpha = 0f;
    }

    private void Start()
    {
        if (Phone.HasOpenedOnce) Activate();
        else Phone.OnOpened += HandlePhoneOpened;

        if (TaskManager.Instance != null)
        {
            TaskManager.Instance.OnTasksChanged += HandleTasksChanged;
            TaskManager.Instance.OnTaskCompleted += HandleTaskCompleted;
        }
    }

    private void OnDestroy()
    {
        Phone.OnOpened -= HandlePhoneOpened;
        if (TaskManager.Instance != null)
        {
            TaskManager.Instance.OnTasksChanged -= HandleTasksChanged;
            TaskManager.Instance.OnTaskCompleted -= HandleTaskCompleted;
        }
    }

    private void HandlePhoneOpened()
    {
        Phone.OnOpened -= HandlePhoneOpened;
        Activate();
    }

    private void Activate() => RefreshTask(animatePop: true);

    private void HandleTasksChanged()
    {
        if (current == null && !animating) RefreshTask(animatePop: true);
    }

    private void HandleTaskCompleted(TaskEntry task)
    {
        if (current != null && task.id == current.id && !animating)
            StartCoroutine(PlayCompleteThenNext());
    }

    // --------------------------------------------------------------- DISPLAY
    private void RefreshTask(bool animatePop)
    {
        if (TaskManager.Instance == null) return;

        TaskEntry next = TaskManager.Instance.PeekNextTask();
        if (next == null)
        {
            current = null;
            StartCoroutine(FadeGroup(group.alpha, 0f));
            return;
        }

        current = next;
        text.text = current.text;
        text.color = textColor;
        strike.localScale = new Vector3(0f, 1f, 1f);

        StartCoroutine(ShowSequence(animatePop));
    }

    private IEnumerator ShowSequence(bool pop)
    {
        yield return FadeGroup(group.alpha, 1f);
        if (pop) yield return PopScale();
    }

    private IEnumerator PopScale()
    {
        Vector3 big = Vector3.one * 1.15f;
        float half = Mathf.Max(0.01f, popTime * 0.5f);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / half;
            content.localScale = Vector3.Lerp(Vector3.one, big, Mathf.Clamp01(t));
            yield return null;
        }
        t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / half;
            content.localScale = Vector3.Lerp(big, Vector3.one, Mathf.Clamp01(t));
            yield return null;
        }
        content.localScale = Vector3.one;
    }

    private IEnumerator PlayCompleteThenNext()
    {
        animating = true;
        text.color = doneColor;

        // Size the strike to the actual text width (the box is wider than the text now
        // that there's no background to frame it), centred on the text.
        text.ForceMeshUpdate();
        float boxWidth = ((RectTransform)text.transform).rect.width;
        float w = Mathf.Min(text.preferredWidth, boxWidth) + 8f;
        strike.anchorMin = new Vector2(0f, 0.5f);
        strike.anchorMax = new Vector2(0f, 0.5f);
        strike.pivot = new Vector2(0.5f, 0.5f);
        strike.sizeDelta = new Vector2(w, 3f);
        strike.anchoredPosition = new Vector2(w * 0.5f - 4f, 0f);

        // Pivot is centred, so scaling X from 0 to 1 draws the line outward from the middle.
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, strikeTime);
            strike.localScale = new Vector3(Mathf.Clamp01(t), 1f, 1f);
            yield return null;
        }
        strike.localScale = Vector3.one;

        yield return WaitSeconds(holdAfterStrike);
        yield return FadeGroup(1f, 0f);

        animating = false;
        RefreshTask(animatePop: true);
    }

    // ----------------------------------------------------------------- FADES
    private IEnumerator FadeGroup(float from, float to)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime);
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t));
            yield return null;
        }
        group.alpha = to;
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
        canvasObject = new GameObject("TaskHintCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 35;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // No Image component = no grey background.
        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
        panelGo.transform.SetParent(canvasObject.transform, false);
        var rt = (RectTransform)panelGo.transform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(40f, -40f);
        rt.sizeDelta = new Vector2(520f, 70f);
        content = rt;

        group = panelGo.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(panelGo.transform, false);
        var trt = (RectTransform)textGo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(16f, 8f);
        trt.offsetMax = new Vector2(-16f, -8f);

        text = textGo.GetComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.MidlineLeft;
        if (tutorialFont != null) text.font = tutorialFont;
        text.fontSize = fontSize;
        text.color = textColor;
        text.raycastTarget = false;

        if (outlineWidth > 0f)
        {
            text.outlineWidth = outlineWidth;
            text.outlineColor = outlineColor;
        }

        var strikeGo = new GameObject("Strike", typeof(RectTransform), typeof(Image));
        strikeGo.transform.SetParent(textGo.transform, false);
        var srt = (RectTransform)strikeGo.transform;
        srt.anchorMin = new Vector2(0f, 0.5f);
        srt.anchorMax = new Vector2(0f, 0.5f);
        srt.pivot = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(0f, 3f);
        srt.anchoredPosition = Vector2.zero;
        strike = srt;
        strike.localScale = new Vector3(0f, 1f, 1f);

        Image strikeImg = strikeGo.GetComponent<Image>();
        strikeImg.color = doneColor;
        strikeImg.raycastTarget = false;
    }
}