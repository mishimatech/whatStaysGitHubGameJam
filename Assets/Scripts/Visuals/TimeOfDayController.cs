using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Blends the scene's lighting between presets whenever the story stage changes.
/// Add ONE of these to the scene (empty GameObject "TimeOfDay").
/// </summary>
public class TimeOfDayController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light sun;
    [Tooltip("Practical lights (lamps). Their current intensity is treated as 'fully on'.")]
    [SerializeField] private Light[] lamps;
    [Tooltip("Window meshes that glow at dusk. Their material needs Emission ticked.")]
    [SerializeField] private Renderer[] windows;
    [ColorUsage(false, true)]
    [SerializeField] private Color windowEmissionColor = new Color(1f, 0.75f, 0.4f);

    [Header("Presets (index = story stage)")]
    [Tooltip("Detached, Cracking, Raw, Parents, Acceptance. Missing entries reuse the one before.")]
    [SerializeField] private LightingPreset[] presets = new LightingPreset[5];

    [Header("Blending")]
    [SerializeField] private float blendTime = 6f;
    [SerializeField] private bool forceFlatAmbient = true;

    private struct LightState
    {
        public Quaternion sunRot;
        public Color sunColor, ambient, fog, skyTint;
        public float sunIntensity, fogDensity, exposure, lamp, window;

        public static LightState FromPreset(LightingPreset p) => new LightState
        {
            sunRot = Quaternion.Euler(p.sunEuler),
            sunColor = p.sunColor,
            sunIntensity = p.sunIntensity,
            ambient = p.ambientColor,
            fog = p.fogColor,
            fogDensity = p.fogDensity,
            skyTint = p.skyTint,
            exposure = p.skyExposure,
            lamp = p.lampAmount,
            window = p.windowGlow
        };

        public static LightState Lerp(LightState a, LightState b, float t) => new LightState
        {
            sunRot = Quaternion.Slerp(a.sunRot, b.sunRot, t),
            sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            ambient = Color.Lerp(a.ambient, b.ambient, t),
            fog = Color.Lerp(a.fog, b.fog, t),
            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
            skyTint = Color.Lerp(a.skyTint, b.skyTint, t),
            exposure = Mathf.Lerp(a.exposure, b.exposure, t),
            lamp = Mathf.Lerp(a.lamp, b.lamp, t),
            window = Mathf.Lerp(a.window, b.window, t)
        };
    }

    private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
    private static readonly int TintId = Shader.PropertyToID("_Tint");
    private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private Material skyMat;
    private float[] lampFull;
    private MaterialPropertyBlock windowBlock;

    private LightState applied;
    private LightState from, to;
    private float blendT;
    private bool blending;

    private void Awake()
    {
        // Work on a copy so the skybox asset is never changed in the project.
        if (RenderSettings.skybox != null)
        {
            skyMat = new Material(RenderSettings.skybox);
            RenderSettings.skybox = skyMat;
        }

        if (forceFlatAmbient)
            RenderSettings.ambientMode = AmbientMode.Flat;

        lampFull = new float[lamps != null ? lamps.Length : 0];
        for (int i = 0; i < lampFull.Length; i++)
            lampFull[i] = lamps[i] != null ? lamps[i].intensity : 0f;

        windowBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        if (sun == null)
        {
            Debug.LogWarning("TimeOfDayController: no sun assigned.", this);
            enabled = false;
            return;
        }

        Stage start = Stage.Detached;
        if (GameStateManager.Instance != null)
        {
            start = GameStateManager.Instance.CurrentStage;
            GameStateManager.Instance.OnStageChanged += HandleStageChanged;
        }
        else
        {
            Debug.LogWarning("TimeOfDayController: no GameStateManager found.", this);
        }

        ApplyStage(start, instant: true);
    }

    private void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.OnStageChanged -= HandleStageChanged;
        if (skyMat != null) Destroy(skyMat);
    }

    private void HandleStageChanged(Stage stage) => ApplyStage(stage, instant: false);

    private void Update()
    {
        if (!blending) return;

        blendT += Time.deltaTime / Mathf.Max(0.01f, blendTime);
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendT));
        Apply(LightState.Lerp(from, to, k));

        if (blendT >= 1f) blending = false;
    }

    // ------------------------------------------------------------ PUBLIC API
    public void ApplyStage(Stage stage, bool instant)
    {
        LightingPreset preset = GetPreset(stage);
        if (preset == null) return;

        to = LightState.FromPreset(preset);

        if (instant)
        {
            blending = false;
            Apply(to);
            return;
        }

        // Start from whatever is on screen right now, so interrupted blends stay smooth.
        from = applied;
        blendT = 0f;
        blending = true;
    }

    private LightingPreset GetPreset(Stage stage)
    {
        if (presets == null || presets.Length == 0) return null;
        for (int i = Mathf.Min((int)stage, presets.Length - 1); i >= 0; i--)
            if (presets[i] != null) return presets[i];
        return null;
    }

    // ---------------------------------------------------------------- APPLY
    private void Apply(LightState s)
    {
        applied = s;

        sun.transform.rotation = s.sunRot;
        sun.color = s.sunColor;
        sun.intensity = s.sunIntensity;

        RenderSettings.ambientLight = s.ambient;
        RenderSettings.fogColor = s.fog;
        RenderSettings.fogDensity = s.fogDensity;

        if (skyMat != null)
        {
            if (skyMat.HasProperty(SkyTintId)) skyMat.SetColor(SkyTintId, s.skyTint);
            else if (skyMat.HasProperty(TintId)) skyMat.SetColor(TintId, s.skyTint);
            if (skyMat.HasProperty(ExposureId)) skyMat.SetFloat(ExposureId, s.exposure);
        }

        for (int i = 0; i < lampFull.Length; i++)
        {
            if (lamps[i] == null) continue;
            lamps[i].intensity = lampFull[i] * s.lamp;
            lamps[i].enabled = s.lamp > 0.01f;
        }

        if (windows != null)
        {
            Color glow = windowEmissionColor * s.window;
            foreach (Renderer r in windows)
            {
                if (r == null) continue;
                r.GetPropertyBlock(windowBlock);
                windowBlock.SetColor(EmissionId, glow);
                r.SetPropertyBlock(windowBlock);
            }
        }
    }
}
