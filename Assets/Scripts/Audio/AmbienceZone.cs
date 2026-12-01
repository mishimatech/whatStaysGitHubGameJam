using UnityEngine;

/// <summary>
/// Looping ambience for an area (clock ticking in the drawing room, wind in the backyard).
/// Put on an empty GameObject with a trigger collider and an AudioSource with the clip assigned.
/// Fades in when the player enters and out when they leave.
/// </summary>
[RequireComponent(typeof(Collider), typeof(AudioSource))]
public class AmbienceZone : MonoBehaviour
{
    [Range(0f, 1f)] [SerializeField] private float targetVolume = 0.5f;
    [SerializeField] private float fadeTime = 1.5f;

    private AudioSource source;
    private bool playerInside;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
        AudioSource s = GetComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
    }

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }

    private void Start()
    {
        // Route through the Ambience mixer group so ducking and volume settings apply.
        if (AudioManager.Instance != null && source.outputAudioMixerGroup == null)
            source.outputAudioMixerGroup = AudioManager.Instance.AmbienceGroup;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<FirstPersonController>() == null) return;
        playerInside = true;
        if (!source.isPlaying) source.Play();
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<FirstPersonController>() == null) return;
        playerInside = false;
    }

    private void Update()
    {
        float target = playerInside ? targetVolume : 0f;
        source.volume = Mathf.MoveTowards(source.volume, target,
            targetVolume * Time.deltaTime / Mathf.Max(0.05f, fadeTime));

        if (!playerInside && source.volume <= 0.001f && source.isPlaying)
            source.Stop();
    }

    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;
        Gizmos.color = new Color(0.9f, 0.7f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
