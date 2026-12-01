using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Disables renderers on every registered CullableObject that is outside the camera's view
/// frustum (or past its Max Distance). Spreads the checks across several frames so the cost
/// per frame stays small even with hundreds of objects, which matters most on WebGL.
///
/// Add ONE of these to the scene (empty GameObject "FrustumCuller"). CullableObject registers
/// and unregisters itself automatically; nothing else needs to reference this.
/// </summary>
public class FrustumCuller : MonoBehaviour
{
    private static FrustumCuller instance;
    private static readonly List<CullableObject> all = new List<CullableObject>();
    // Queued while no FrustumCuller exists yet, so load order does not matter.
    private static readonly List<CullableObject> pending = new List<CullableObject>();

    [Tooltip("Defaults to the Main Camera.")]
    [SerializeField] private Camera targetCamera;
    [Tooltip("How many objects are tested per frame. Higher = culling reacts faster but costs more per frame.")]
    [SerializeField] private int objectsPerFrame = 60;
    [Tooltip("Recalculate the frustum planes this many times per second (they are cheap; this just avoids doing it when nothing moved).")]
    [SerializeField] private float planeRefreshRate = 30f;

    private readonly Plane[] planes = new Plane[6];
    private int cursor;
    private float planeTimer;
    private Vector3 camPos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        all.Clear();
        pending.Clear();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        if (targetCamera == null) targetCamera = Camera.main;

        // Anything that registered before this object woke up joins the live list now.
        all.AddRange(pending);
        pending.Clear();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ------------------------------------------------------------- REGISTRY
    public static void Register(CullableObject obj)
    {
        if (instance == null) { if (!pending.Contains(obj)) pending.Add(obj); return; }
        if (!all.Contains(obj)) all.Add(obj);
    }

    public static void Unregister(CullableObject obj)
    {
        all.Remove(obj);
        pending.Remove(obj);
    }

    // ------------------------------------------------------------------ LOOP
    private void Update()
    {
        if (targetCamera == null || all.Count == 0) return;

        planeTimer -= Time.unscaledDeltaTime;
        if (planeTimer <= 0f)
        {
            planeTimer = 1f / Mathf.Max(1f, planeRefreshRate);
            GeometryUtility.CalculateFrustumPlanes(targetCamera, planes);
            camPos = targetCamera.transform.position;
        }

        int count = Mathf.Min(objectsPerFrame, all.Count);
        for (int i = 0; i < count; i++)
        {
            cursor = (cursor + 1) % all.Count;
            CullableObject obj = all[cursor];
            if (obj == null) continue;

            bool visible = obj.HasBounds && GeometryUtility.TestPlanesAABB(planes, obj.WorldBounds);

            if (visible && obj.MaxDistance > 0f)
            {
                float dist = Vector3.Distance(camPos, obj.WorldBounds.center);
                if (dist > obj.MaxDistance) visible = false;
            }

            obj.SetVisible(visible);
        }
    }
}
