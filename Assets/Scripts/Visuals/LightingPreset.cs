using UnityEngine;

/// <summary>
/// One look of the house at a point in the day. Create via
/// Create > Lighting > Preset. Assigned per story stage in TimeOfDayController.
/// </summary>
[CreateAssetMenu(menuName = "Lighting/Preset", fileName = "LP_NewPreset")]
public class LightingPreset : ScriptableObject
{
    [Header("Sun")]
    [Tooltip("X = height (0 horizon, 90 straight down), Y = compass direction.")]
    public Vector3 sunEuler = new Vector3(50f, -30f, 0f);
    public Color sunColor = Color.white;
    public float sunIntensity = 1f;

    [Header("Environment")]
    public Color ambientColor = new Color(0.5f, 0.5f, 0.55f);
    public Color fogColor = new Color(0.75f, 0.78f, 0.8f);
    public float fogDensity = 0.005f;
    public Color skyTint = Color.white;
    public float skyExposure = 1f;

    [Header("Practical lights")]
    [Tooltip("0 = lamps off, 1 = lamps at their full scene intensity.")]
    [Range(0f, 1f)] public float lampAmount = 0f;
    [Tooltip("Multiplier for the window glow (emission).")]
    public float windowGlow = 0f;
}
