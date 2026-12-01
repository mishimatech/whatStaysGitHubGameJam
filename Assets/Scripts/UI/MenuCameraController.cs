using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Put this on the Main Camera in the MainMenu scene. The camera leans and turns toward
/// the mouse cursor (parallax) and slowly drifts on its own so the scene always feels alive.
/// Place the camera where you want the "rest" view; this only adds offsets around it.
/// </summary>
public class MenuCameraController : MonoBehaviour
{
    [Header("Cursor parallax")]
    [Tooltip("How far the camera slides, in metres, at the screen edge (right/left, up/down).")]
    [SerializeField] private Vector2 moveRange = new Vector2(0.4f, 0.25f);
    [Tooltip("How far the camera turns, in degrees, at the screen edge (yaw, pitch).")]
    [SerializeField] private Vector2 rotateRange = new Vector2(5f, 3f);
    [Tooltip("Higher = slower, softer following.")]
    [SerializeField] private float smoothTime = 0.3f;
    [Tooltip("Tick to move the camera away from the cursor instead of toward it.")]
    [SerializeField] private bool invert = false;

    [Header("Idle drift")]
    [SerializeField] private float driftMove = 0.06f;
    [SerializeField] private float driftRotate = 0.4f;
    [SerializeField] private float driftSpeed = 0.25f;

    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Vector2 current;
    private Vector2 velocity;
    private Coroutine pushRoutine;

    private void Awake()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
    }

    private void Update()
    {
        Vector2 target = Vector2.zero;
        if (Mouse.current != null && Screen.width > 0 && Screen.height > 0)
        {
            Vector2 p = Mouse.current.position.ReadValue();
            target = new Vector2(p.x / Screen.width, p.y / Screen.height) * 2f - Vector2.one;
            target = Vector2.ClampMagnitude(target, 1.4f);
            target.x = Mathf.Clamp(target.x, -1f, 1f);
            target.y = Mathf.Clamp(target.y, -1f, 1f);
        }
        if (invert) target = -target;

        current = Vector2.SmoothDamp(current, target, ref velocity, smoothTime,
            Mathf.Infinity, Time.unscaledDeltaTime);

        // Two slow sine waves per axis (different speeds) give a gentle wandering drift.
        float t = Time.unscaledTime * driftSpeed;
        Vector2 drift = new Vector2(Mathf.Sin(t * 1.3f), Mathf.Sin(t * 0.9f + 1.7f));

        Vector3 localOffset = new Vector3(
            current.x * moveRange.x + drift.x * driftMove,
            current.y * moveRange.y + drift.y * driftMove,
            0f);

        // Mouse right = turn right. Mouse up = look up (negative pitch in Unity).
        float yaw = current.x * rotateRange.x + drift.x * driftRotate;
        float pitch = -current.y * rotateRange.y - drift.y * driftRotate;

        transform.localPosition = basePosition + baseRotation * localOffset;
        transform.localRotation = baseRotation * Quaternion.Euler(pitch, yaw, 0f);
    }

    /// <summary>
    /// Optional: slides the camera forward (for a push-in when pressing Start).
    /// Call from your own code; nothing calls it automatically.
    /// </summary>
    public void PushIn(float distance = 1.5f, float duration = 1.2f)
    {
        if (pushRoutine != null) StopCoroutine(pushRoutine);
        pushRoutine = StartCoroutine(PushRoutine(distance, duration));
    }

    private IEnumerator PushRoutine(float distance, float duration)
    {
        Vector3 start = basePosition;
        Vector3 end = basePosition + baseRotation * Vector3.forward * distance;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
            basePosition = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        basePosition = end;
    }
}
