using TMPro;
using UnityEngine;

/// <summary>
/// An in-world phone. Tab pulls it up into view (it slides and tilts up from below the screen),
/// and Tab again puts it away. The screen shows the task list from the TaskManager.
///
/// Setup: make the phone model a child of the Main Camera, put a TMP text on its screen, and put
/// THIS script on a separate object that is always active (for example the Player).
/// </summary>
public class Phone : MonoBehaviour
{
    public static bool IsOut { get; private set; }

    /// <summary>True from the first time the phone is ever pulled out, for the rest of the session.</summary>
    public static bool HasOpenedOnce { get; private set; }

    /// <summary>Fires the first time the phone is pulled out. Used by the tutorial and the task hint.</summary>
    public static event System.Action OnOpened;

    [Header("References")]
    [Tooltip("The phone model (child of the camera). It is switched off while put away.")]
    [SerializeField] private Transform phoneRoot;
    [Tooltip("The text on the phone screen (TextMeshPro UGUI on a world-space canvas, or 3D TextMeshPro).")]
    [SerializeField] private TMP_Text screenText;
    [SerializeField] private Camera cam;
    [Tooltip("Everything EXCEPT the Player layer. Keeps the phone out of walls.")]
    [SerializeField] private LayerMask wallMask = ~0;

    [Header("Pose (relative to the camera)")]
    [Tooltip("Where the phone sits when held up (right, up, forward in metres).")]
    [SerializeField] private Vector3 shownPosition = new Vector3(0.12f, -0.13f, 0.38f);
    [SerializeField] private Vector3 shownEuler = Vector3.zero;
    [Tooltip("Added to the shown position while put away: how far below and behind it hides.")]
    [SerializeField] private Vector3 hiddenOffset = new Vector3(0.05f, -0.45f, -0.05f);
    [Tooltip("Rotation while put away (tilted back).")]
    [SerializeField] private Vector3 hiddenEuler = new Vector3(40f, 0f, 0f);
    [SerializeField] private float moveTime = 0.35f;
    [SerializeField] private float swayAmount = 0.003f;
    [SerializeField] private float minDistance = 0.2f;

    [Header("Sounds (optional)")]
    [SerializeField] private AudioClip pullOutSound;
    [SerializeField] private AudioClip putAwaySound;

    private PlayerControls controls;
    private FirstPersonController player;
    private float amount;          // 0 = away, 1 = held up
    private bool wantOut;
    private float refreshTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsOut = false;
        HasOpenedOnce = false;
        OnOpened = null;
    }

    private void Awake()
    {
        controls = new PlayerControls();
        if (phoneRoot != null) phoneRoot.gameObject.SetActive(false);
    }

    private void OnEnable()  => controls.Player.Enable();
    private void OnDisable() => controls.Player.Disable();

    private void OnDestroy()
    {
        controls?.Dispose();
        IsOut = false;
        if (TaskManager.Instance != null)
            TaskManager.Instance.OnTasksChanged -= RefreshScreen;
    }

    private void Start()
    {
        if (cam == null) cam = Camera.main;
        player = FindAnyObjectByType<FirstPersonController>();

        if (TaskManager.Instance != null)
            TaskManager.Instance.OnTasksChanged += RefreshScreen;
    }

    private void Update()
    {
        bool canUse = CanUsePhone();

        if (canUse && controls.Player.Checklist.WasPressedThisFrame())
        {
            wantOut = !wantOut;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX2D(wantOut ? pullOutSound : putAwaySound);

            if (wantOut)
            {
                RefreshScreen();
                if (!HasOpenedOnce)
                {
                    HasOpenedOnce = true;
                    OnOpened?.Invoke();
                }
            }
        }

        // If something takes over (inspect, pause, ending...), put the phone away.
        if (!canUse) wantOut = false;

        amount = Mathf.MoveTowards(amount, wantOut ? 1f : 0f,
            Time.unscaledDeltaTime / Mathf.Max(0.05f, moveTime));
        IsOut = amount > 0.5f;

        if (phoneRoot == null) return;

        bool visible = amount > 0.001f;
        if (phoneRoot.gameObject.activeSelf != visible) phoneRoot.gameObject.SetActive(visible);
        if (!visible) return;

        ApplyPose();

        if (wantOut)
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f) RefreshScreen();
        }
    }

    // ------------------------------------------------------------------ RULES
    private bool CanUsePhone()
    {
        if (PauseMenu.IsPaused || SceneLoader.IsLoading) return false;
        if (IntroSequence.IsRunning || EndingController.IsRunning || VanConfirmUI.IsOpen) return false;

        InspectSystem inspect = InspectSystem.Instance;
        if (inspect != null)
        {
            InspectState s = inspect.State;
            if (s != InspectState.Idle && s != InspectState.Carrying) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------- POSE
    private void ApplyPose()
    {
        float k = Mathf.SmoothStep(0f, 1f, amount);

        // Pull the phone toward the camera if a wall is right in front of the player.
        Vector3 held = shownPosition;
        if (cam != null)
        {
            Transform c = cam.transform;
            if (Physics.Raycast(c.position, c.forward, out RaycastHit hit, held.z + 0.1f, wallMask,
                    QueryTriggerInteraction.Ignore))
            {
                held.z = Mathf.Max(minDistance, hit.distance - 0.08f);
            }
        }

        Vector3 pos = Vector3.Lerp(held + hiddenOffset, held, k);
        Quaternion rot = Quaternion.Slerp(Quaternion.Euler(hiddenEuler), Quaternion.Euler(shownEuler), k);

        // Tiny sway so it feels held, not glued to the screen.
        float t = Time.unscaledTime;
        pos += new Vector3(Mathf.Sin(t * 1.1f), Mathf.Sin(t * 1.7f + 1f), 0f) * swayAmount * k;

        phoneRoot.localPosition = pos;
        phoneRoot.localRotation = rot;
    }

    // ----------------------------------------------------------------- SCREEN
    private void RefreshScreen()
    {
        refreshTimer = 0.5f;
        if (screenText == null) return;

        screenText.text = TaskManager.Instance != null
            ? TaskManager.Instance.BuildText()
            : "<b>TASKS</b>\n\nNothing to do yet.";
    }
}