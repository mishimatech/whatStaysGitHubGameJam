using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public enum AudioBus { Master, Music, Ambience, SFX, Voice }

/// <summary>
/// Central audio: mixer volumes, layered music, stingers, pooled SFX and ducking.
/// Add ONE of these to the scene (empty GameObject "AudioManager").
///
/// The AudioMixer must expose these parameters (exact names):
///   MasterVolume, MusicVolume, AmbienceVolume, SFXVolume, VoiceVolume
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup ambienceGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;

    [Header("Music layers")]
    [Tooltip("All stems must be the same length and tempo. They start together and loop.")]
    [SerializeField] private AudioClip[] musicStems;
    [Tooltip("How many stems play at each story stage (index = stage).")]
    [SerializeField] private int[] stemsPerStage = { 1, 2, 3, 4, 4 };
    [SerializeField] private float layerFadeTime = 3f;
    [Range(0f, 1f)] [SerializeField] private float stemVolume = 1f;

    [Header("Stingers and SFX")]
    [SerializeField] private AudioClip heroStinger;
    [Tooltip("Plays (looping) on the ending screen while the stems fade out.")]
    [SerializeField] private AudioClip endingTrack;
    [SerializeField] private AudioClip pickUpClip;
    [SerializeField] private AudioClip putInBoxClip;
    [SerializeField] private int sfxPoolSize = 12;
    [SerializeField] private float sfxMaxDistance = 12f;

    [Header("Ducking (dB)")]
    [SerializeField] private float ambienceDialogueDuckDb = -6f;
    [SerializeField] private float musicDialogueDuckDb = -2f;
    [SerializeField] private float musicStingerDuckDb = -3f;
    [SerializeField] private float duckSpeedDbPerSecond = 30f;

    public AudioMixerGroup AmbienceGroup => ambienceGroup;
    public AudioMixerGroup SfxGroup => sfxGroup;

    private static readonly string[] ParamNames =
        { "MasterVolume", "MusicVolume", "AmbienceVolume", "SFXVolume", "VoiceVolume" };

    private readonly float[] userVolume = { 1f, 1f, 1f, 1f, 1f };
    private readonly float[] duckDb = new float[5];
    private readonly float[] lastApplied = { float.NaN, float.NaN, float.NaN, float.NaN, float.NaN };

    private AudioSource[] stems;
    private float[] stemTarget;
    private AudioSource stingerSource;
    private AudioSource endingSource;
    private bool endingActive;
    private AudioSource[] sfxPool;
    private int sfxIndex;

    private bool dialogueActive;
    private float stingerTimer;
    private int lastBoxedCount;
    private readonly HashSet<string> stingered = new HashSet<string>();

    // ------------------------------------------------------------- LIFECYCLE
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        for (int i = 0; i < userVolume.Length; i++)
            userVolume[i] = PlayerPrefs.GetFloat("vol_" + (AudioBus)i, 1f);

        BuildMusicSources();
        BuildStingerSource();
        BuildSfxPool();
    }

    private void Start()
    {
        // Mixer parameters are reliable from Start onward.
        for (int i = 0; i < ParamNames.Length; i++) ApplyBus((AudioBus)i);

        Stage stage = Stage.Detached;
        if (GameStateManager.Instance != null)
        {
            stage = GameStateManager.Instance.CurrentStage;
            GameStateManager.Instance.OnStageChanged += HandleStageChanged;
        }
        ApplyStage(stage, instant: true);
        StartStems();

        if (DialogueSystem.Instance != null)
        {
            DialogueSystem.Instance.OnLineStarted += HandleLineStarted;
            DialogueSystem.Instance.OnLineEnded += HandleLineEnded;
        }
        if (InspectSystem.Instance != null)
            InspectSystem.Instance.OnInspectStarted += HandleInspectStarted;

        lastBoxedCount = CountBoxedItems();
        BoxSystem.OnBoxesChanged += HandleBoxesChanged;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.OnStageChanged -= HandleStageChanged;
        if (DialogueSystem.Instance != null)
        {
            DialogueSystem.Instance.OnLineStarted -= HandleLineStarted;
            DialogueSystem.Instance.OnLineEnded -= HandleLineEnded;
        }
        if (InspectSystem.Instance != null)
            InspectSystem.Instance.OnInspectStarted -= HandleInspectStarted;
        BoxSystem.OnBoxesChanged -= HandleBoxesChanged;
    }

    private void Update()
    {
        UpdateStems();
        UpdateDucking();
        UpdateEnding();
    }

    // ---------------------------------------------------------------- VOLUME
    public float GetVolume(AudioBus bus) => userVolume[(int)bus];

    /// <summary>Linear 0..1 (use the settings slider value directly). Saved between sessions.</summary>
    public void SetVolume(AudioBus bus, float linear01)
    {
        userVolume[(int)bus] = Mathf.Clamp01(linear01);
        PlayerPrefs.SetFloat("vol_" + bus, userVolume[(int)bus]);
        ApplyBus(bus);
    }

    private void ApplyBus(AudioBus bus)
    {
        if (mixer == null) return;

        int i = (int)bus;
        float v = userVolume[i];
        float db = (v <= 0.0001f ? -80f : Mathf.Log10(v) * 20f) + duckDb[i];
        db = Mathf.Max(-80f, db);

        if (!Mathf.Approximately(db, lastApplied[i]))
        {
            mixer.SetFloat(ParamNames[i], db);
            lastApplied[i] = db;
        }
    }

    // ----------------------------------------------------------------- MUSIC
    private void BuildMusicSources()
    {
        int count = musicStems != null ? musicStems.Length : 0;
        stems = new AudioSource[count];
        stemTarget = new float[count];

        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Stem_" + i);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = musicStems[i];
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.outputAudioMixerGroup = musicGroup;
            stems[i] = src;
        }
    }

    private void StartStems()
    {
        // Schedule on the audio clock so every stem starts on the same sample.
        double startTime = AudioSettings.dspTime + 0.25;
        foreach (AudioSource src in stems)
            if (src != null && src.clip != null) src.PlayScheduled(startTime);
    }

    private void HandleStageChanged(Stage stage) => ApplyStage(stage, instant: false);

    public void ApplyStage(Stage stage, bool instant)
    {
        int active = 1;
        if (stemsPerStage != null && stemsPerStage.Length > 0)
            active = stemsPerStage[Mathf.Min((int)stage, stemsPerStage.Length - 1)];

        for (int i = 0; i < stems.Length; i++)
        {
            stemTarget[i] = i < active ? stemVolume : 0f;
            if (instant && stems[i] != null) stems[i].volume = stemTarget[i];
        }
    }

    private void UpdateStems()
    {
        float step = Time.deltaTime / Mathf.Max(0.01f, layerFadeTime);
        for (int i = 0; i < stems.Length; i++)
        {
            if (stems[i] == null) continue;
            stems[i].volume = Mathf.MoveTowards(stems[i].volume, stemTarget[i], step);
        }
    }

    // -------------------------------------------------------------- STINGERS
    private void BuildStingerSource()
    {
        var go = new GameObject("Stinger");
        go.transform.SetParent(transform, false);
        stingerSource = go.AddComponent<AudioSource>();
        stingerSource.playOnAwake = false;
        stingerSource.spatialBlend = 0f;
        stingerSource.outputAudioMixerGroup = musicGroup;

        var endGo = new GameObject("EndingTrack");
        endGo.transform.SetParent(transform, false);
        endingSource = endGo.AddComponent<AudioSource>();
        endingSource.playOnAwake = false;
        endingSource.loop = true;
        endingSource.spatialBlend = 0f;
        endingSource.volume = 0f;
        endingSource.outputAudioMixerGroup = musicGroup;
    }

    public void PlayStinger(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        stingerSource.PlayOneShot(clip, volume);
        stingerTimer = Mathf.Max(stingerTimer, clip.length);
    }

    // ---------------------------------------------------------------- ENDING
    /// <summary>Fades all music stems out and the ending track in.</summary>
    public void PlayEndingTrack()
    {
        if (endingTrack == null || endingSource == null) return;

        endingActive = true;
        for (int i = 0; i < stemTarget.Length; i++) stemTarget[i] = 0f;

        endingSource.clip = endingTrack;
        endingSource.volume = 0f;
        endingSource.Play();
    }

    private void UpdateEnding()
    {
        if (endingSource == null) return;
        float step = Time.deltaTime / Mathf.Max(0.01f, layerFadeTime);
        endingSource.volume = Mathf.MoveTowards(endingSource.volume, endingActive ? 1f : 0f, step);
    }

    // ------------------------------------------------------------------- SFX
    private void BuildSfxPool()
    {
        sfxPool = new AudioSource[Mathf.Max(1, sfxPoolSize)];
        for (int i = 0; i < sfxPool.Length; i++)
        {
            var go = new GameObject("Sfx_" + i);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 1f;
            src.maxDistance = sfxMaxDistance;
            src.outputAudioMixerGroup = sfxGroup;
            sfxPool[i] = src;
        }
    }

    /// <summary>Positional sound (footsteps, doors, creaks).</summary>
    public void PlaySFX(AudioClip clip, Vector3 position, float volume = 1f, float pitchVariance = 0.05f)
    {
        PlayFromPool(clip, position, 1f, volume, pitchVariance);
    }

    /// <summary>Non-positional sound (pick up, put in box, UI).</summary>
    public void PlaySFX2D(AudioClip clip, float volume = 1f, float pitchVariance = 0f)
    {
        PlayFromPool(clip, Vector3.zero, 0f, volume, pitchVariance);
    }

    private void PlayFromPool(AudioClip clip, Vector3 pos, float spatialBlend, float volume, float pitchVariance)
    {
        if (clip == null) return;

        // Prefer a free source, otherwise steal the next one in the ring.
        AudioSource src = null;
        for (int n = 0; n < sfxPool.Length; n++)
        {
            AudioSource candidate = sfxPool[(sfxIndex + n) % sfxPool.Length];
            if (!candidate.isPlaying) { src = candidate; sfxIndex = (sfxIndex + n + 1) % sfxPool.Length; break; }
        }
        if (src == null)
        {
            src = sfxPool[sfxIndex];
            sfxIndex = (sfxIndex + 1) % sfxPool.Length;
        }

        src.transform.position = pos;
        src.spatialBlend = spatialBlend;
        src.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume);
        src.Play();
    }

    // --------------------------------------------------------------- DUCKING
    private void HandleLineStarted(DialogueLine line) => dialogueActive = true;
    private void HandleLineEnded(DialogueLine line) => dialogueActive = false;

    private void UpdateDucking()
    {
        if (stingerTimer > 0f) stingerTimer -= Time.deltaTime;

        float ambienceTarget = dialogueActive ? ambienceDialogueDuckDb : 0f;
        float musicTarget = Mathf.Min(
            dialogueActive ? musicDialogueDuckDb : 0f,
            stingerTimer > 0f ? musicStingerDuckDb : 0f);

        float step = duckSpeedDbPerSecond * Time.deltaTime;
        duckDb[(int)AudioBus.Ambience] = Mathf.MoveTowards(duckDb[(int)AudioBus.Ambience], ambienceTarget, step);
        duckDb[(int)AudioBus.Music] = Mathf.MoveTowards(duckDb[(int)AudioBus.Music], musicTarget, step);

        ApplyBus(AudioBus.Ambience);
        ApplyBus(AudioBus.Music);
    }

    // --------------------------------------------------------- GAME REACTIONS
    private void HandleInspectStarted(ItemInstance item)
    {
        PlaySFX2D(pickUpClip);

        if (heroStinger != null && item != null && item.Data != null && item.Data.isHero
            && stingered.Add(item.Data.id))
        {
            PlayStinger(heroStinger);
        }
    }

    private void HandleBoxesChanged()
    {
        int count = CountBoxedItems();
        if (count > lastBoxedCount) PlaySFX2D(putInBoxClip);
        lastBoxedCount = count;
    }

    private static int CountBoxedItems()
    {
        int n = 0;
        foreach (Box b in BoxSystem.Boxes) if (b != null) n += b.ItemCount;
        return n;
    }

    // ----------------------------------------------------------- DEBUG MENUS
    [ContextMenu("Debug/Toggle Music Mute")]
    private void DebugToggleMusic() =>
        SetVolume(AudioBus.Music, GetVolume(AudioBus.Music) > 0.5f ? 0f : 1f);

    [ContextMenu("Debug/Play Hero Stinger")]
    private void DebugStinger() => PlayStinger(heroStinger);
}