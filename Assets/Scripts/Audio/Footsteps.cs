using UnityEngine;

[System.Serializable]
public class SurfaceFootsteps
{
    public SurfaceType surface;
    public AudioClip[] clips;
}

/// <summary>
/// Put this on the Player. Plays a footstep every stride of real distance moved,
/// using clips for the surface under the player (see FootstepSurface).
/// Needs an AudioManager in the scene.
/// </summary>
public class Footsteps : MonoBehaviour
{
    [SerializeField] private FirstPersonController controller;

    [Header("Clips")]
    [SerializeField] private SurfaceFootsteps[] surfaces;
    [SerializeField] private SurfaceType defaultSurface = SurfaceType.Wood;

    [Header("Stride (metres per step)")]
    [SerializeField] private float walkStride = 0.75f;
    [SerializeField] private float sprintStride = 0.95f;
    [SerializeField] private float crouchStride = 0.55f;

    [Header("Volume")]
    [Range(0f, 1f)] [SerializeField] private float walkVolume = 0.6f;
    [Range(0f, 1f)] [SerializeField] private float sprintVolume = 0.9f;
    [Range(0f, 1f)] [SerializeField] private float crouchVolume = 0.3f;
    [SerializeField] private float pitchVariance = 0.06f;

    [Header("Ground check")]
    [Tooltip("Everything EXCEPT the Player layer.")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float rayLength = 0.6f;

    private Vector3 lastPosition;
    private float distance;
    private AudioClip lastClip;

    private void Reset()
    {
        controller = GetComponent<FirstPersonController>();
    }

    private void Start()
    {
        lastPosition = transform.position;
    }

    private void Update()
    {
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        delta.y = 0f;

        if (controller == null || !controller.IsGrounded || controller.HorizontalSpeed < 0.3f)
            return;

        // Real distance moved, so pushing into a wall does not make footsteps.
        distance += delta.magnitude;

        float stride = controller.IsCrouching ? crouchStride
                     : controller.IsSprinting ? sprintStride
                     : walkStride;

        if (distance >= stride)
        {
            distance -= stride;
            Step();
        }
    }

    private void Step()
    {
        if (AudioManager.Instance == null) return;

        AudioClip[] clips = GetClips(DetectSurface());
        if (clips == null || clips.Length == 0) return;

        // Avoid playing the same clip twice in a row.
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clips.Length > 1 && clip == lastClip)
            clip = clips[(System.Array.IndexOf(clips, clip) + 1) % clips.Length];
        lastClip = clip;

        float volume = controller.IsCrouching ? crouchVolume
                     : controller.IsSprinting ? sprintVolume
                     : walkVolume;

        AudioManager.Instance.PlaySFX(clip, transform.position, volume, pitchVariance);
    }

    private SurfaceType DetectSurface()
    {
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, groundMask,
                QueryTriggerInteraction.Ignore))
        {
            FootstepSurface marker = hit.collider.GetComponentInParent<FootstepSurface>();
            if (marker != null) return marker.surface;
        }
        return defaultSurface;
    }

    private AudioClip[] GetClips(SurfaceType type)
    {
        if (surfaces == null) return null;
        foreach (SurfaceFootsteps s in surfaces)
            if (s != null && s.surface == type && s.clips != null && s.clips.Length > 0)
                return s.clips;

        // Fall back to the default surface if this one has no clips.
        foreach (SurfaceFootsteps s in surfaces)
            if (s != null && s.surface == defaultSurface) return s.clips;
        return null;
    }
}
