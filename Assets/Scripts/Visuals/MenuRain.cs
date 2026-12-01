using UnityEngine;

/// <summary>
/// Rain made entirely from a particle system configured in code, so no assets are needed.
/// Put this on an empty GameObject (it adds the ParticleSystem for you). The rain box follows
/// the camera, so it always fills the view.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class MenuRain : MonoBehaviour
{
    [Tooltip("Defaults to the Main Camera.")]
    [SerializeField] private Transform follow;

    [Header("Rain")]
    [Tooltip("Particles per second. 800 light, 1800 steady, 3500 heavy.")]
    [SerializeField] private float density = 1800f;
    [SerializeField] private float fallSpeed = 22f;
    [Tooltip("Sideways push in m/s squared. 0 = straight down.")]
    [SerializeField] private float wind = 2f;
    [Tooltip("Streak width in metres (min, max).")]
    [SerializeField] private Vector2 streakWidth = new Vector2(0.015f, 0.04f);
    [Tooltip("Streak length grows with speed. Higher = longer streaks.")]
    [SerializeField] private float streakLength = 0.03f;
    [SerializeField] private Color colorA = new Color(0.78f, 0.84f, 0.92f, 0.30f);
    [SerializeField] private Color colorB = new Color(0.92f, 0.95f, 1.00f, 0.60f);

    [Header("Area (around the camera)")]
    [SerializeField] private Vector2 area = new Vector2(34f, 34f);
    [Tooltip("How far above the camera the rain starts.")]
    [SerializeField] private float height = 14f;
    [Tooltip("Pushes the rain box ahead of the camera so the visible area is filled.")]
    [SerializeField] private float forwardOffset = 6f;

    [Header("Optional")]
    [Tooltip("Leave empty to use the built-in Sprites/Default shader (works in builds, no setup).")]
    [SerializeField] private Material material;

    private ParticleSystem ps;
    private Material runtimeMaterial;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        if (follow == null && Camera.main != null) follow = Camera.main.transform;

        // Configure from a stopped state (duration cannot be changed while playing).
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Local +Z of a Box shape is the emit direction. Rotate so it points straight down.
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        float lifetime = (height + 8f) / Mathf.Max(1f, fallSpeed);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = lifetime;
        main.startSpeed = fallSpeed;
        main.startSize = new ParticleSystem.MinMaxCurve(streakWidth.x, streakWidth.y);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = 0f;
        main.maxParticles = Mathf.CeilToInt(density * lifetime * 1.3f) + 200;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = density;

        // Box lying flat above the camera: x/y are the ground area, z is its thickness.
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(area.x, area.y, 0.1f);

        var force = ps.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.World;
        force.x = wind;
        force.y = 0f;
        force.z = 0f;

        var r = GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 1f;
        r.velocityScale = streakLength;
        r.cameraVelocityScale = 0f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = ResolveMaterial();

        ps.Play();
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
    }

    private Material ResolveMaterial()
    {
        if (material != null) return material;

        // Sprites/Default is always available, supports vertex-colour alpha and needs no texture.
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");

        runtimeMaterial = new Material(shader) { name = "RainRuntime" };
        return runtimeMaterial;
    }

    private void LateUpdate()
    {
        if (follow == null) return;

        Vector3 forward = follow.forward;
        forward.y = 0f;
        forward = forward.sqrMagnitude < 0.01f ? Vector3.forward : forward.normalized;

        transform.position = follow.position + forward * forwardOffset + Vector3.up * height;
    }
}
