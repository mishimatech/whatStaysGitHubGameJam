using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Loading screen between scenes: fade to pure black, play a small animation in the bottom-right
/// corner, load the next scene in the background, then fade into it.
///
/// Put ONE of these (best as a prefab) in BOTH the MainMenu and House scenes. The first one that
/// exists survives scene changes; duplicates remove themselves. Anything that changes scene calls
/// SceneLoader.Load("SceneName"), which falls back to a plain load if no SceneLoader exists.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }
    public static bool IsLoading { get; private set; }

    [Header("Loading animation (bottom-right corner)")]
    [Tooltip("Your sprite animation frames, in order.")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 12f;
    [Tooltip("Size on a 1920 x 1080 canvas.")]
    [SerializeField] private Vector2 animationSize = new Vector2(96f, 96f);
    [Tooltip("Distance from the bottom-right corner.")]
    [SerializeField] private Vector2 margin = new Vector2(60f, 60f);
    [Tooltip("Optional. A UI prefab (Image + Animator) used instead of the frames above.")]
    [SerializeField] private GameObject animationPrefab;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeOutTime = 0.6f;
    [Tooltip("The loading screen stays at least this long, so the animation is seen.")]
    [SerializeField] private float minLoadTime = 2.5f;
    [Tooltip("Extra black time after the scene is ready, so start-up hitches happen unseen.")]
    [SerializeField] private float settleTime = 0.6f;
    [SerializeField] private float fadeInTime = 1.0f;
    [SerializeField] private bool fadeAudio = true;

    private GameObject canvasObject;
    private Image blackImage;
    private CanvasGroup animGroup;
    private Image animImage;

    // ------------------------------------------------------------- PUBLIC API
    /// <summary>Loads a scene through the loading screen. Safe to call even if no loader exists.</summary>
    public static void Load(string sceneName)
    {
        if (Instance == null)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }
        Instance.Begin(sceneName);
    }

    // -------------------------------------------------------------- LIFECYCLE
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        transform.SetParent(null);          // DontDestroyOnLoad needs a root object
        DontDestroyOnLoad(gameObject);
        BuildUI();
        canvasObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsLoading = false;
        }
    }

    private void Update()
    {
        // Simple sprite-frame animation on unscaled time (works while paused, survives scene changes).
        if (animImage == null || frames == null || frames.Length == 0 || !canvasObject.activeSelf) return;
        int i = (int)(Time.unscaledTime * Mathf.Max(1f, framesPerSecond)) % frames.Length;
        animImage.sprite = frames[i];
    }

    // -------------------------------------------------------------------- LOAD
    private void Begin(string sceneName)
    {
        if (IsLoading) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"SceneLoader: scene '{sceneName}' is not in the build settings.", this);
            return;
        }
        StartCoroutine(Run(sceneName));
    }

    private IEnumerator Run(string sceneName)
    {
        IsLoading = true;
        float startVolume = AudioListener.volume;

        canvasObject.SetActive(true);
        blackImage.raycastTarget = true;     // blocks clicks while loading
        Cursor.visible = false;

        // Fade to black (and fade the sound out with it).
        yield return FadeBlack(0f, 1f, fadeOutTime, startVolume, 0f);

        // Show the animation.
        yield return FadeGroup(animGroup, 0f, 1f, 0.3f);

        // Load in the background; wait for the minimum time as well.
        float t0 = Time.unscaledTime;
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;
        while (op.progress < 0.9f || Time.unscaledTime - t0 < minLoadTime)
            yield return null;

        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        // Let the new scene's Start() methods run while still black.
        yield return null;
        yield return null;
        yield return WaitUnscaled(settleTime);

        yield return FadeGroup(animGroup, 1f, 0f, 0.3f);
        blackImage.raycastTarget = false;
        yield return FadeBlack(1f, 0f, fadeInTime, 0f, startVolume);

        AudioListener.volume = startVolume;
        canvasObject.SetActive(false);
        IsLoading = false;
    }

    private IEnumerator FadeBlack(float from, float to, float duration, float volFrom, float volTo)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            blackImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, k));
            if (fadeAudio) AudioListener.volume = Mathf.Lerp(volFrom, volTo, k);
            yield return null;
        }
        blackImage.color = new Color(0f, 0f, 0f, to);
        if (fadeAudio) AudioListener.volume = volTo;
    }

    private static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t));
            yield return null;
        }
        group.alpha = to;
    }

    private static IEnumerator WaitUnscaled(float seconds)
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
        canvasObject = new GameObject("LoadingCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;          // above every other canvas

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        // Pure black layer
        var blackGo = new GameObject("Black", typeof(RectTransform), typeof(Image));
        blackGo.transform.SetParent(canvasObject.transform, false);
        var blackRt = (RectTransform)blackGo.transform;
        blackRt.anchorMin = Vector2.zero;
        blackRt.anchorMax = Vector2.one;
        blackRt.offsetMin = Vector2.zero;
        blackRt.offsetMax = Vector2.zero;
        blackImage = blackGo.GetComponent<Image>();
        blackImage.color = new Color(0f, 0f, 0f, 0f);

        // Animation holder (bottom-right)
        var animGo = new GameObject("LoadingAnimation", typeof(RectTransform), typeof(CanvasGroup));
        animGo.transform.SetParent(canvasObject.transform, false);
        var animRt = (RectTransform)animGo.transform;
        animRt.anchorMin = new Vector2(1f, 0f);
        animRt.anchorMax = new Vector2(1f, 0f);
        animRt.pivot = new Vector2(1f, 0f);
        animRt.anchoredPosition = new Vector2(-margin.x, margin.y);
        animRt.sizeDelta = animationSize;

        animGroup = animGo.GetComponent<CanvasGroup>();
        animGroup.alpha = 0f;
        animGroup.interactable = false;
        animGroup.blocksRaycasts = false;

        if (animationPrefab != null)
        {
            GameObject instance = Instantiate(animationPrefab, animRt);
            if (instance.transform is RectTransform r)
            {
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
            }
            // Keep the animation playing even if time is paused.
            foreach (Animator a in instance.GetComponentsInChildren<Animator>())
                a.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
        else
        {
            var imgGo = new GameObject("Frames", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(animRt, false);
            var imgRt = (RectTransform)imgGo.transform;
            imgRt.anchorMin = Vector2.zero;
            imgRt.anchorMax = Vector2.one;
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = Vector2.zero;

            animImage = imgGo.GetComponent<Image>();
            animImage.preserveAspect = true;
            animImage.raycastTarget = false;
            if (frames != null && frames.Length > 0) animImage.sprite = frames[0];
        }
    }
}
