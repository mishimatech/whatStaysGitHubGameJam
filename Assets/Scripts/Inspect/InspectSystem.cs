using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum InspectState { Idle, MovingToHover, Inspecting, Carrying, PuttingBack }

/// <summary>
/// Picks an ItemInstance up, floats it in front of the camera (inspect), optionally
/// lets the player carry it in one hand, and puts it back or hands it to a Box.
/// Add ONE of these to the scene (empty GameObject "InspectSystem").
///
/// Flow:  E on item > Inspecting (movement locked)
///        E while inspecting > Carrying (free movement, item in hand)
///        E on a Box while carrying > Box.Interact takes it via ReleaseCarried()
///        Q at any time > item returns to where it came from (world spot or its box)
/// </summary>
public class InspectSystem : MonoBehaviour
{
    public static InspectSystem Instance { get; private set; }

    [Header("References")]
    [SerializeField] private FirstPersonController player;
    [SerializeField] private Camera cam;
    [SerializeField] private TMP_Text hintText;

    [Header("Hover")]
    [SerializeField] private float lerpTime = 0.25f;
    [SerializeField] private float holdDistance = 0.6f;
    [SerializeField] private float minDistance = 0.35f;
    [SerializeField] private float maxDistance = 0.9f;
    [SerializeField] private float zoomStep = 0.05f;
    [Tooltip("Longest side of the held item in metres while inspecting.")]
    [SerializeField] private float defaultInspectSize = 0.25f;
    [Tooltip("Everything EXCEPT the Player layer. Stops the item clipping into walls.")]
    [SerializeField] private LayerMask wallMask = ~0;
    [SerializeField] private float wallPadding = 0.1f;

    [Header("Carry")]
    [Tooltip("Hand position in camera space (right, up, forward).")]
    [SerializeField] private Vector3 carryOffset = new Vector3(0.3f, -0.25f, 0.6f);
    [Tooltip("Longest side of the item in metres while carried.")]
    [SerializeField] private float carrySize = 0.2f;
    [SerializeField] private float minCarryDistance = 0.25f;

    [Header("Rotation")]
    [SerializeField] private float rotateSensitivity = 0.3f;

    public InspectState State { get; private set; } = InspectState.Idle;
    public ItemInstance Current { get; private set; }
    public ItemInstance Carried => State == InspectState.Carrying ? Current : null;
    public bool IsCarrying => State == InspectState.Carrying;
    /// <summary>True on the frame carrying began. Boxes use it to ignore the same E press.</summary>
    public bool CarryStartedThisFrame => Time.frameCount == carryStartFrame;

    public event System.Action<ItemInstance> OnInspectStarted;
    public event System.Action<ItemInstance> OnInspectEnded;

    private PlayerControls controls;

    // Original state of the held item
    private Transform originalParent;
    private Vector3 originalPos;
    private Quaternion originalRot;
    private Vector3 originalLocalScale;
    private Vector3 originalWorldScale;
    private Box returnBox;

    // Held state
    private Vector3 localCenter;
    private float itemExtent;
    private Vector3 inspectBaseScale;
    private Quaternion baseRotation;
    private Quaternion heldRotation;
    private Vector3 targetScale;

    // Carry state
    private Quaternion carryLocalRot;
    private Vector3 carryScale;
    private float carryBlend;
    private int carryStartFrame = -1;

    // Lerp start values
    private Vector3 startPos;
    private Quaternion startRot;
    private Vector3 startScale;
    private float timer;

    // Things we disable while held
    private readonly List<Collider> colliders = new List<Collider>();
    private readonly List<bool> colliderStates = new List<bool>();
    private Rigidbody heldBody;
    private bool bodyWasKinematic;

    // Shadow settings changed while held (restored afterwards)
    private readonly List<Renderer> shadowRenderers = new List<Renderer>();
    private readonly List<UnityEngine.Rendering.ShadowCastingMode> shadowCastModes =
        new List<UnityEngine.Rendering.ShadowCastingMode>();
    private readonly List<bool> shadowReceiveStates = new List<bool>();

    // Hint text
    private string baseHint = "";
    private float messageTimer;

    private void Reset()
    {
        player = FindAnyObjectByType<FirstPersonController>();
        cam = Camera.main;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        controls = new PlayerControls();
        SetHint("");
    }

    private void OnEnable()  => controls.Player.Enable();
    private void OnDisable() => controls.Player.Disable();

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        controls?.Dispose();
    }

    // ------------------------------------------------------------ PUBLIC API
    public void BeginInspect(ItemInstance item)
    {
        if (State != InspectState.Idle || item == null) return;

        Current = item;
        Transform t = item.transform;

        // If the item was sitting in a box, take it out (it goes back there on Q).
        returnBox = item.CurrentBox;
        if (returnBox != null) returnBox.Remove(item);

        originalParent = t.parent;
        originalPos = t.position;
        originalRot = t.rotation;
        originalLocalScale = t.localScale;
        originalWorldScale = t.lossyScale;

        // Visual centre and a scale that makes the item a readable size.
        itemExtent = 1f;
        localCenter = Vector3.zero;
        if (TryGetBounds(item.gameObject, out Bounds b))
        {
            localCenter = t.InverseTransformPoint(b.center);
            itemExtent = Mathf.Max(b.size.x, b.size.y, b.size.z);
        }
        float size = item.InspectSizeOverride > 0f ? item.InspectSizeOverride : defaultInspectSize;
        float factor = Mathf.Clamp(size / Mathf.Max(itemExtent, 0.001f), 0.2f, 10f);

        // Unparent so world scale equals local scale while held.
        t.SetParent(null, true);

        startPos = t.position;
        startRot = t.rotation;
        startScale = t.localScale;
        inspectBaseScale = startScale;
        targetScale = startScale * factor;

        baseRotation = cam.transform.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(item.InspectEuler);
        heldRotation = startRot;

        DisablePhysics(item);
        item.SetHighlighted(false);
        player.InputLocked = true;

        timer = 0f;
        State = InspectState.MovingToHover;
        SetHint($"{item.DisplayName}\nMouse: rotate    Scroll: zoom    E: carry    Q: put back");

        OnInspectStarted?.Invoke(item);
    }

    /// <summary>Inspecting > Carrying. The player can walk with the item.</summary>
    public void BeginCarry()
    {
        if (State != InspectState.Inspecting) return;

        float carryFactor = Mathf.Clamp(carrySize / Mathf.Max(itemExtent, 0.001f), 0.2f, 10f);
        carryScale = inspectBaseScale * carryFactor;
        carryLocalRot = Quaternion.Inverse(cam.transform.rotation) * heldRotation;
        carryBlend = 0f;
        carryStartFrame = Time.frameCount;

        player.InputLocked = false;
        State = InspectState.Carrying;
        SetHint($"{Current.DisplayName}\nE on a box: put in    Q: put back");
    }

    /// <summary>Q. Returns the item to where it came from (world spot or its old box).</summary>
    public void PutBack()
    {
        if (State == InspectState.Idle || State == InspectState.PuttingBack) return;

        Transform t = Current.transform;
        startPos = t.position;
        startRot = t.rotation;
        startScale = t.localScale;

        timer = 0f;
        State = InspectState.PuttingBack;
        SetHint("");
    }

    /// <summary>
    /// Called by a Box that accepts the carried item. Restores colliders and returns
    /// the item. The caller is responsible for parenting and positioning it.
    /// </summary>
    public ItemInstance ReleaseCarried()
    {
        if (State != InspectState.Carrying) return null;

        ItemInstance item = Current;
        RestorePhysics();
        returnBox = null;
        Current = null;
        State = InspectState.Idle;
        SetHint("");

        OnInspectEnded?.Invoke(item);
        return item;
    }

    /// <summary>Temporary message in the hint area (e.g. "No room"). Reverts after a moment.</summary>
    public void ShowMessage(string text, float seconds = 2f)
    {
        messageTimer = seconds;
        if (hintText != null) hintText.text = text;
    }

    // ---------------------------------------------------------------- UPDATE
    private void Update()
    {
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f && hintText != null) hintText.text = baseHint;
        }

        if (State == InspectState.Idle) return;
        if (Time.timeScale <= 0f) return; // paused: no rotating, zooming or carrying behind the menu

        if (State != InspectState.PuttingBack && controls.Player.PutBack.WasPressedThisFrame())
            PutBack();
        else if (State == InspectState.Inspecting && controls.Player.Interact.WasPressedThisFrame())
            BeginCarry();

        Transform t = Current.transform;

        switch (State)
        {
            case InspectState.MovingToHover:
            {
                timer += Time.deltaTime / lerpTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timer));

                heldRotation = Quaternion.Slerp(startRot, baseRotation, k);
                Vector3 scale = Vector3.Lerp(startScale, targetScale, k);
                Vector3 pos = Vector3.Lerp(startPos, CentreToPosition(HoverCentre(), heldRotation, scale), k);
                Apply(t, pos, heldRotation, scale);

                if (timer >= 1f) State = InspectState.Inspecting;
                break;
            }

            case InspectState.Inspecting:
            {
                ReadRotateAndZoom();
                Apply(t, CentreToPosition(HoverCentre(), heldRotation, targetScale), heldRotation, targetScale);
                break;
            }

            case InspectState.Carrying:
            {
                carryBlend = Mathf.MoveTowards(carryBlend, 1f, Time.deltaTime / lerpTime);
                float k = Mathf.SmoothStep(0f, 1f, carryBlend);

                Quaternion rot = Quaternion.Slerp(heldRotation, cam.transform.rotation * carryLocalRot, k);
                Vector3 scale = Vector3.Lerp(targetScale, carryScale, k);
                Vector3 centre = Vector3.Lerp(HoverCentre(), CarryCentre(), k);
                Apply(t, CentreToPosition(centre, rot, scale), rot, scale);
                break;
            }

            case InspectState.PuttingBack:
            {
                timer += Time.deltaTime / lerpTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timer));

                Vector3 pos = Vector3.Lerp(startPos, originalPos, k);
                Quaternion rot = Quaternion.Slerp(startRot, originalRot, k);
                Vector3 scale = Vector3.Lerp(startScale, originalWorldScale, k);
                Apply(t, pos, rot, scale);

                if (timer >= 1f) FinishPutBack();
                break;
            }
        }
    }

    // --------------------------------------------------------------- HELPERS
    private void ReadRotateAndZoom()
    {
        Vector2 d = controls.Player.Look.ReadValue<Vector2>() * rotateSensitivity;
        if (d.sqrMagnitude > 0f)
        {
            Transform c = cam.transform;
            heldRotation = Quaternion.AngleAxis(-d.x, c.up)
                         * Quaternion.AngleAxis(d.y, c.right)
                         * heldRotation;
        }

        float scroll = controls.Player.Zoom.ReadValue<Vector2>().y;
        if (Mathf.Abs(scroll) > 0.01f)
            holdDistance = Mathf.Clamp(holdDistance - Mathf.Sign(scroll) * zoomStep, minDistance, maxDistance);
    }

    private Vector3 HoverCentre()
    {
        Transform c = cam.transform;
        return ClampToWalls(c.position + c.forward * holdDistance, minDistance);
    }

    private Vector3 CarryCentre()
    {
        return ClampToWalls(cam.transform.TransformPoint(carryOffset), minCarryDistance);
    }

    /// <summary>Pulls a desired point toward the camera if a wall is in the way.</summary>
    private Vector3 ClampToWalls(Vector3 desired, float minDist)
    {
        Vector3 origin = cam.transform.position;
        Vector3 dir = desired - origin;
        float len = dir.magnitude;
        if (len < 0.001f) return desired;
        dir /= len;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, len + wallPadding, wallMask,
                QueryTriggerInteraction.Ignore))
        {
            return origin + dir * Mathf.Max(minDist, hit.distance - wallPadding);
        }
        return desired;
    }

    /// <summary>Position that puts the item's visual centre at the given point.</summary>
    private Vector3 CentreToPosition(Vector3 centre, Quaternion rot, Vector3 worldScale)
    {
        return centre - rot * Vector3.Scale(localCenter, worldScale);
    }

    private static void Apply(Transform t, Vector3 pos, Quaternion rot, Vector3 scale)
    {
        t.SetPositionAndRotation(pos, rot);
        t.localScale = scale;
    }

    private void FinishPutBack()
    {
        ItemInstance item = Current;
        Transform t = item.transform;

        t.SetParent(originalParent, true);
        t.SetPositionAndRotation(originalPos, originalRot);
        t.localScale = originalLocalScale;

        RestorePhysics();
        player.InputLocked = false;

        // Item came out of a box: slot it back in.
        if (returnBox != null)
        {
            returnBox.TryPlace(item);
            returnBox = null;
        }

        Current = null;
        State = InspectState.Idle;
        OnInspectEnded?.Invoke(item);
    }

    private void DisablePhysics(ItemInstance item)
    {
        colliders.Clear();
        colliderStates.Clear();
        foreach (Collider col in item.GetComponentsInChildren<Collider>())
        {
            colliders.Add(col);
            colliderStates.Add(col.enabled);
            col.enabled = false;
        }

        // A held item is scaled up and close to the camera, so world shadow maps look
        // jagged on it. Turn shadows off while it is held or carried.
        shadowRenderers.Clear();
        shadowCastModes.Clear();
        shadowReceiveStates.Clear();
        foreach (Renderer r in item.GetComponentsInChildren<Renderer>())
        {
            shadowRenderers.Add(r);
            shadowCastModes.Add(r.shadowCastingMode);
            shadowReceiveStates.Add(r.receiveShadows);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        heldBody = item.GetComponent<Rigidbody>();
        if (heldBody != null)
        {
            bodyWasKinematic = heldBody.isKinematic;
            if (!bodyWasKinematic)
            {
                heldBody.linearVelocity = Vector3.zero;
                heldBody.angularVelocity = Vector3.zero;
            }
            heldBody.isKinematic = true;
        }
    }

    private void RestorePhysics()
    {
        for (int i = 0; i < colliders.Count; i++)
            if (colliders[i] != null) colliders[i].enabled = colliderStates[i];

        if (heldBody != null) heldBody.isKinematic = bodyWasKinematic;

        for (int i = 0; i < shadowRenderers.Count; i++)
        {
            if (shadowRenderers[i] == null) continue;
            shadowRenderers[i].shadowCastingMode = shadowCastModes[i];
            shadowRenderers[i].receiveShadows = shadowReceiveStates[i];
        }
        shadowRenderers.Clear();
        shadowCastModes.Clear();
        shadowReceiveStates.Clear();

        colliders.Clear();
        colliderStates.Clear();
        heldBody = null;
    }

    private static bool TryGetBounds(GameObject go, out Bounds bounds)
    {
        bounds = default;
        bool has = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!has) { bounds = r.bounds; has = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return has;
    }

    private void SetHint(string text)
    {
        baseHint = text;
        messageTimer = 0f;
        if (hintText != null) hintText.text = text;
    }
}