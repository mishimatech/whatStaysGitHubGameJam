using UnityEngine;

/// <summary>
/// First-person controller built on CharacterController.
/// Hierarchy:  Player (this + CharacterController, origin at the FLOOR)
///               └ CameraPivot (pitch is applied here)
///                    └ Main Camera (HeadBob lives here)
/// Reads input from the generated PlayerControls class.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraPivot;

    [Header("Look")]
    [Tooltip("Degrees per mouse pixel. Expose this in the settings menu later.")]
    [SerializeField] private float lookSensitivity = 0.1f;
    [SerializeField] private float maxPitch = 85f;
    [SerializeField] private bool invertY = false;

    [Header("Movement (m/s)")]
    [SerializeField] private float walkSpeed = 2.0f;
    [SerializeField] private float sprintSpeed = 3.5f;
    [SerializeField] private float crouchSpeed = 1.0f;
    [Tooltip("How quickly speed changes. Higher = snappier, lower = heavier.")]
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float gravity = -20f;

    [Header("Height")]
    [SerializeField] private float standHeight = 1.8f;
    [SerializeField] private float crouchHeight = 1.1f;
    [Tooltip("Distance from the top of the head down to the eyes.")]
    [SerializeField] private float eyeOffset = 0.12f;
    [Tooltip("How fast the capsule and camera change height (m/s).")]
    [SerializeField] private float heightChangeSpeed = 4f;
    [Tooltip("Layers that block standing up. Everything EXCEPT the Player layer.")]
    [SerializeField] private LayerMask obstructionMask = ~0;

    // ---- Public state (read by HeadBob, Footsteps, Inspect, etc.) ----
    public bool InputLocked { get; set; }
    public bool IsSprinting { get; private set; }
    public bool IsCrouching { get; private set; }
    public bool IsGrounded => controller.isGrounded;
    public float HorizontalSpeed => new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude;
    public float LookSensitivity { get => lookSensitivity; set => lookSensitivity = Mathf.Max(0.01f, value); }
    public bool InvertY { get => invertY; set => invertY = value; }

    private PlayerControls controls;
    private CharacterController controller;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float pitch;
    private float currentHeight;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        controls = new PlayerControls();

        currentHeight = standHeight;
        ApplyHeight();
    }

    private void OnEnable()  => controls.Player.Enable();
    private void OnDisable() => controls.Player.Disable();
    private void OnDestroy() => controls.Dispose();

    private void Start()
    {
        // Temporary. A CursorManager will own this later (menus, inspect, pause).
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleLook();
        HandleCrouch();
        HandleMovement();
    }

    // -------------------------------------------------------------- TELEPORT
    /// <summary>Moves the player and sets where they are looking. Used by the ending shot.</summary>
    public void Teleport(Vector3 position, float yaw, float pitchDegrees)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        controller.enabled = true;

        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;

        pitch = Mathf.Clamp(pitchDegrees, -maxPitch, maxPitch);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    /// <summary>Sets where the player is looking without moving them. Used by the intro head turn.</summary>
    public void SetLook(float yaw, float pitchDegrees)
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        pitch = Mathf.Clamp(pitchDegrees, -maxPitch, maxPitch);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // ------------------------------------------------------------------ LOOK
    private void HandleLook()
    {
        if (InputLocked) return;

        // Mouse delta is already "per frame". Do NOT multiply by Time.deltaTime.
        Vector2 delta = controls.Player.Look.ReadValue<Vector2>() * lookSensitivity;

        // Yaw rotates the whole body so "forward" always matches where you look.
        transform.Rotate(0f, delta.x, 0f);

        // Pitch only tilts the camera pivot, so walking stays flat.
        pitch += invertY ? delta.y : -delta.y;
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // ---------------------------------------------------------------- CROUCH
    private void HandleCrouch()
    {
        bool wantsCrouch = !InputLocked && controls.Player.Crouch.IsPressed();

        if (wantsCrouch)
            IsCrouching = true;
        else if (IsCrouching && CanStand())
            IsCrouching = false;

        float targetHeight = IsCrouching ? crouchHeight : standHeight;
        currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, heightChangeSpeed * Time.deltaTime);
        ApplyHeight();
    }

    private void ApplyHeight()
    {
        // Player origin is at the feet, so the capsule centre is half the height up.
        controller.height = currentHeight;
        controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);

        // Camera follows the head.
        cameraPivot.localPosition = new Vector3(0f, currentHeight - eyeOffset, 0f);
    }

    /// <summary>Checks the space between the current head and standing head.</summary>
    private bool CanStand()
    {
        float r = controller.radius * 0.95f;
        Vector3 p = transform.position;
        Vector3 bottom = p + Vector3.up * (currentHeight - r);
        Vector3 top = p + Vector3.up * (standHeight - r);
        return !Physics.CheckCapsule(bottom, top, r, obstructionMask, QueryTriggerInteraction.Ignore);
    }

    // -------------------------------------------------------------- MOVEMENT
    private void HandleMovement()
    {
        Vector2 input = InputLocked ? Vector2.zero : controls.Player.Move.ReadValue<Vector2>();

        // Sprint only when moving forward-ish and standing.
        IsSprinting = !InputLocked
                      && controls.Player.Sprint.IsPressed()
                      && input.y > 0.1f
                      && !IsCrouching;

        float speed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);

        Vector3 wishDir = transform.right * input.x + transform.forward * input.y;
        wishDir = Vector3.ClampMagnitude(wishDir, 1f);

        // Smooth acceleration gives the "heavy house" feel instead of instant stops.
        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity, wishDir * speed, acceleration * Time.deltaTime);

        // Gravity. Small negative value while grounded keeps us glued to stairs/slopes.
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 motion = horizontalVelocity + Vector3.up * verticalVelocity;
        controller.Move(motion * Time.deltaTime);
    }
}