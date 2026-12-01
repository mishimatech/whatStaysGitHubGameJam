using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[System.Serializable]
public class StageGrade
{
    [Range(-100f, 100f)] public float saturation = 100f;
    public Color colorFilter = Color.white;
    public float postExposure = -3.45f;
    [Range(0f, 1f)] public float vignette = 0.25f;
}

/// <summary>
/// Drives three URP Volumes:
///  - Global volume: colour grading and vignette that shift with the story stage.
///  - Inspect volume: depth of field and stronger vignette while an item is held for inspection.
///  - Ripple volume: a short desaturation and chromatic aberration pulse on hero items.
/// Add ONE of these to the scene (empty GameObject "PostFX").
/// </summary>
public class PostFXController : MonoBehaviour
{
    [Header("Volumes")]
    [Tooltip("Priority 0. Needs Color Adjustments and Vignette overrides.")]
    [SerializeField] private Volume globalVolume;
    [Tooltip("Priority 1. Depth of Field + Vignette. Weight is driven by this script.")]
    [SerializeField] private Volume inspectVolume;
    [Tooltip("Priority 2. Color Adjustments (saturation) + Chromatic Aberration.")]
    [SerializeField] private Volume rippleVolume;

    [Header("Stage grading (index = story stage)")]
    [SerializeField] private StageGrade[] grades = new StageGrade[5];
    [SerializeField] private float gradeBlendTime = 6f;

    [Header("Inspect")]
    [SerializeField] private float inspectBlendTime = 0.25f;

    [Header("Memory ripple")]
    [SerializeField] private float rippleDuration = 0.5f;
    [SerializeField] private AnimationCurve rippleCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f));
    [Tooltip("Ripple only the first time each hero item is inspected.")]
    [SerializeField] private bool rippleOnlyFirstTime = true;

    private struct GradeState
    {
        public float saturation, postExposure, vignette;
        public Color colorFilter;

        public static GradeState From(StageGrade g) => new GradeState
        {
            saturation = g.saturation,
            postExposure = g.postExposure,
            vignette = g.vignette,
            colorFilter = g.colorFilter
        };

        public static GradeState Lerp(GradeState a, GradeState b, float t) => new GradeState
        {
            saturation = Mathf.Lerp(a.saturation, b.saturation, t),
            postExposure = Mathf.Lerp(a.postExposure, b.postExposure, t),
            vignette = Mathf.Lerp(a.vignette, b.vignette, t),
            colorFilter = Color.Lerp(a.colorFilter, b.colorFilter, t)
        };
    }

    private ColorAdjustments colorAdjustments;
    private Vignette vignette;

    private GradeState applied, from, to;
    private float gradeT;
    private bool gradeBlending;

    private float rippleT;
    private bool rippling;
    private readonly HashSet<string> rippled = new HashSet<string>();

    private void Awake()
    {
        if (globalVolume != null && globalVolume.profile != null)
        {
            if (!globalVolume.profile.TryGet(out colorAdjustments))
                Debug.LogWarning("PostFX: global volume has no Color Adjustments override.", this);
            if (!globalVolume.profile.TryGet(out vignette))
                Debug.LogWarning("PostFX: global volume has no Vignette override.", this);
        }
        else
        {
            Debug.LogWarning("PostFX: no global volume assigned.", this);
        }

        if (inspectVolume != null) inspectVolume.weight = 0f;
        if (rippleVolume != null) rippleVolume.weight = 0f;
    }

    private void Start()
    {
        Stage start = Stage.Detached;
        if (GameStateManager.Instance != null)
        {
            start = GameStateManager.Instance.CurrentStage;
            GameStateManager.Instance.OnStageChanged += HandleStageChanged;
        }
        ApplyStage(start, instant: true);

        if (InspectSystem.Instance != null)
            InspectSystem.Instance.OnInspectStarted += HandleInspectStarted;
    }

    private void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.OnStageChanged -= HandleStageChanged;
        if (InspectSystem.Instance != null)
            InspectSystem.Instance.OnInspectStarted -= HandleInspectStarted;
    }

    private void Update()
    {
        UpdateGrade();
        UpdateInspectVolume();
        UpdateRipple();
    }

    // ------------------------------------------------------------ PUBLIC API
    public void ApplyStage(Stage stage, bool instant)
    {
        StageGrade g = GetGrade(stage);
        if (g == null) return;

        to = GradeState.From(g);
        if (instant)
        {
            gradeBlending = false;
            ApplyGrade(to);
            return;
        }

        from = applied;
        gradeT = 0f;
        gradeBlending = true;
    }

    public void PlayRipple()
    {
        if (rippleVolume == null) return;
        rippleT = 0f;
        rippling = true;
    }

    // -------------------------------------------------------------- INTERNAL
    private void HandleStageChanged(Stage stage) => ApplyStage(stage, instant: false);

    private void HandleInspectStarted(ItemInstance item)
    {
        if (item == null || item.Data == null || !item.Data.isHero) return;
        if (rippleOnlyFirstTime && !rippled.Add(item.Data.id)) return;
        PlayRipple();
    }

    private StageGrade GetGrade(Stage stage)
    {
        if (grades == null || grades.Length == 0) return null;
        for (int i = Mathf.Min((int)stage, grades.Length - 1); i >= 0; i--)
            if (grades[i] != null) return grades[i];
        return null;
    }

    private void UpdateGrade()
    {
        if (!gradeBlending) return;

        gradeT += Time.deltaTime / Mathf.Max(0.01f, gradeBlendTime);
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gradeT));
        ApplyGrade(GradeState.Lerp(from, to, k));

        if (gradeT >= 1f) gradeBlending = false;
    }

    private void ApplyGrade(GradeState s)
    {
        applied = s;

        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.Override(s.saturation);
            colorAdjustments.postExposure.Override(s.postExposure);
            colorAdjustments.colorFilter.Override(s.colorFilter);
        }
        if (vignette != null)
            vignette.intensity.Override(s.vignette);
    }

    private void UpdateInspectVolume()
    {
        if (inspectVolume == null) return;

        bool wantInspect = false;
        if (InspectSystem.Instance != null)
        {
            InspectState st = InspectSystem.Instance.State;
            wantInspect = st == InspectState.MovingToHover || st == InspectState.Inspecting;
        }

        inspectVolume.weight = Mathf.MoveTowards(
            inspectVolume.weight, wantInspect ? 1f : 0f,
            Time.deltaTime / Mathf.Max(0.01f, inspectBlendTime));
    }

    private void UpdateRipple()
    {
        if (rippleVolume == null || !rippling) return;

        rippleT += Time.deltaTime / Mathf.Max(0.05f, rippleDuration);
        rippleVolume.weight = Mathf.Clamp01(rippleCurve.Evaluate(Mathf.Clamp01(rippleT)));

        if (rippleT >= 1f)
        {
            rippling = false;
            rippleVolume.weight = 0f;
        }
    }
}
