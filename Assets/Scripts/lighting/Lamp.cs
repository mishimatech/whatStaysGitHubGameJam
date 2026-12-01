using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A lamp the player can switch on and off with E. Fades its Light(s) and an emissive shade.
/// Put it on the lamp object (with a collider). Lights are found automatically in the children.
///
/// Light Mode on the lamp's Light must be Realtime or Mixed. Baked lights cannot be switched.
/// </summary>
public class Lamp : InteractableBase
{
    // All lamps currently in the scene (they register themselves).
    private static readonly List<Lamp> all = new List<Lamp>();
    public static IReadOnlyList<Lamp> All => all;

    [Header("Lights")]
    [Tooltip("Leave empty to use every Light in this object and its children.")]
    [SerializeField] private Light[] lights;

    [Header("Glow (the lampshade or bulb mesh)")]
    [SerializeField] private Renderer[] glowRenderers;
    [ColorUsage(false, true)]
    [SerializeField] private Color glowColor = new Color(1f, 0.8f, 0.5f);
    [Tooltip("Emission strength when on. Above 1 makes it bloom.")]
    [SerializeField] private float glowIntensity = 3f;

    [Header("Behaviour")]
    [SerializeField] private bool startOn = false;
    [SerializeField] private float fadeTime = 0.25f;
    [SerializeField] private string lampName = "lamp";

    [Header("Sounds (optional)")]
    [SerializeField] private AudioClip onSound;
    [SerializeField] private AudioClip offSound;

    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private float[] baseIntensity;
    private MaterialPropertyBlock glowBlock;
    private float level;      // 0 = off, 1 = fully on
    private float target;

    public bool IsOn => target > 0.5f;
    public override string Prompt => IsOn ? $"E: turn off {lampName}" : $"E: turn on {lampName}";

    // ------------------------------------------------------------ STATIC API
    public static bool AnyOn
    {
        get
        {
            foreach (Lamp l in all) if (l != null && l.IsOn) return true;
            return false;
        }
    }

    /// <summary>Switches every lamp in the scene. No sound (the caller plays one).</summary>
    public static void SetAll(bool on)
    {
        foreach (Lamp l in all) if (l != null) l.SetOn(on, instant: false, playSound: false);
    }

    /// <summary>If any lamp is on, turns them all off. Otherwise turns them all on.</summary>
    public static void ToggleAll() => SetAll(!AnyOn);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => all.Clear();

    // -------------------------------------------------------------- LIFECYCLE
    protected override void Awake()
    {
        base.Awake();

        if (lights == null || lights.Length == 0) lights = GetComponentsInChildren<Light>(true);

        baseIntensity = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            baseIntensity[i] = lights[i] != null ? lights[i].intensity : 0f;

        glowBlock = new MaterialPropertyBlock();

        target = level = startOn ? 1f : 0f;
        ApplyLevel(level);
    }

    private void OnEnable()
    {
        if (!all.Contains(this)) all.Add(this);
    }

    private void OnDisable()
    {
        all.Remove(this);
    }

    private void Update()
    {
        if (Mathf.Approximately(level, target)) return;

        level = Mathf.MoveTowards(level, target, Time.deltaTime / Mathf.Max(0.01f, fadeTime));
        ApplyLevel(level);
    }

    // -------------------------------------------------------------- INTERACT
    public override void Interact(FirstPersonController player)
    {
        SetOn(!IsOn);
    }

    public void Toggle() => SetOn(!IsOn);

    public void SetOn(bool on, bool instant = false, bool playSound = true)
    {
        if (on == IsOn && !instant) return;

        target = on ? 1f : 0f;
        if (instant)
        {
            level = target;
            ApplyLevel(level);
        }

        if (playSound && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(on ? onSound : offSound, transform.position);
    }

    // ----------------------------------------------------------------- APPLY
    private void ApplyLevel(float value)
    {
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            lights[i].intensity = baseIntensity[i] * value;
            lights[i].enabled = value > 0.01f;
        }
        ApplyGlow(value);
    }

    private void ApplyGlow(float value)
    {
        if (glowRenderers == null) return;

        Color c = glowColor * (glowIntensity * value);
        foreach (Renderer r in glowRenderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(glowBlock);
            glowBlock.SetColor(EmissionId, c);
            r.SetPropertyBlock(glowBlock);
        }
    }

    /// <summary>
    /// The highlight tint clears property blocks when it ends, which would wipe the glow.
    /// So the glow is applied again after every highlight change.
    /// </summary>
    public override void SetHighlighted(bool highlighted)
    {
        base.SetHighlighted(highlighted);
        ApplyGlow(level);
    }

#if UNITY_EDITOR
    /// <summary>Editor only: preview the lamp on or off and store it as the starting state.</summary>
    public void EditorPreview(bool on)
    {
        startOn = on;
        UnityEditor.EditorUtility.SetDirty(this);

        Light[] found = (lights != null && lights.Length > 0) ? lights : GetComponentsInChildren<Light>(true);
        foreach (Light l in found)
        {
            if (l == null) continue;
            l.enabled = on;
            UnityEditor.EditorUtility.SetDirty(l);
        }

        var block = new MaterialPropertyBlock();
        if (glowRenderers != null)
        {
            foreach (Renderer r in glowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, on ? glowColor * glowIntensity : Color.black);
                r.SetPropertyBlock(block);
            }
        }
    }
#endif
}
