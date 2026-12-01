using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DialogueLine
{
    public string id;
    public AudioClip clip;
    [TextArea] public string text;
    [Tooltip("Higher priority interrupts lower priority.")]
    public int priority;
}

/// <summary>
/// Plays narration audio and subtitles, one line at a time, with a small queue.
/// Plays an item's line automatically when the player starts inspecting it.
/// Add ONE of these to the scene (empty GameObject "DialogueSystem").
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }

    [Header("References")]
    [SerializeField] private AudioSource voiceSource;
    [SerializeField] private SubtitleUI subtitleUI;

    [Header("Timing")]
    [SerializeField] private float wordsPerSecond = 3f;
    [SerializeField] private float minDuration = 2.5f;
    [Tooltip("Extra time the subtitle stays after the audio ends.")]
    [SerializeField] private float tailPadding = 0.6f;
    [SerializeField] private int maxQueue = 3;

    [Header("Options")]
    [SerializeField] private bool subtitlesEnabled = true;
    [SerializeField] private bool skipNarration = false;
    [Tooltip("An item's line plays only the first time it is inspected.")]
    [SerializeField] private bool playItemLinesOnce = true;

    public bool SubtitlesEnabled
    {
        get => subtitlesEnabled;
        set
        {
            subtitlesEnabled = value;
            if (!value && subtitleUI != null) subtitleUI.Hide();
            else if (value && current != null && subtitleUI != null) subtitleUI.Show(current.text);
        }
    }

    public bool SkipNarration { get => skipNarration; set => skipNarration = value; }
    public bool IsPlaying => current != null;

    public event System.Action<DialogueLine> OnLineStarted;
    public event System.Action<DialogueLine> OnLineEnded;

    private readonly List<DialogueLine> queue = new List<DialogueLine>();
    private readonly HashSet<string> playedIds = new HashSet<string>();
    private DialogueLine current;
    private float timeLeft;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (InspectSystem.Instance != null)
            InspectSystem.Instance.OnInspectStarted += HandleInspectStarted;
        else
            Debug.LogWarning("DialogueSystem: no InspectSystem found, item lines will not play.", this);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (InspectSystem.Instance != null)
            InspectSystem.Instance.OnInspectStarted -= HandleInspectStarted;
    }

    private void Update()
    {
        if (current == null) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) End(true);
    }

    // ------------------------------------------------------------ PUBLIC API
    /// <summary>
    /// Plays a line now if nothing is playing. A higher priority line (or interrupt = true
    /// with equal or higher priority) replaces the current line. Otherwise it is queued.
    /// </summary>
    public void Play(DialogueLine line, bool interrupt = false)
    {
        if (line == null) return;
        if (string.IsNullOrWhiteSpace(line.text) && line.clip == null) return;

        if (current == null)
        {
            Begin(line);
            return;
        }

        if (line.priority > current.priority || (interrupt && line.priority >= current.priority))
        {
            queue.Clear();
            End(false);
            Begin(line);
            return;
        }

        if (queue.Count >= maxQueue) queue.RemoveAt(0);
        queue.Add(line);
    }

    /// <summary>Plays an item's narration and subtitle (once per item by default).</summary>
    public void PlayItemLine(ItemData item)
    {
        if (item == null) return;
        if (string.IsNullOrWhiteSpace(item.subtitle) && item.narration == null) return;
        if (playItemLinesOnce && playedIds.Contains(item.id)) return;

        playedIds.Add(item.id);
        Play(new DialogueLine
        {
            id = item.id,
            clip = item.narration,
            text = item.subtitle,
            priority = 0
        }, interrupt: true);
    }

    public void Clear()
    {
        queue.Clear();
        if (current != null) End(false);
    }

    public bool HasPlayed(string id) => playedIds.Contains(id);
    public void ResetPlayed() => playedIds.Clear();

    // -------------------------------------------------------------- INTERNAL
    private void HandleInspectStarted(ItemInstance item)
    {
        PlayItemLine(item.Data);
    }

    private void Begin(DialogueLine line)
    {
        current = line;

        bool playAudio = line.clip != null && !skipNarration && voiceSource != null;
        if (playAudio)
        {
            voiceSource.Stop();
            voiceSource.clip = line.clip;
            voiceSource.Play();
            timeLeft = line.clip.length + tailPadding;
        }
        else
        {
            float d = TextDuration(line.text);
            timeLeft = skipNarration ? Mathf.Max(1.5f, d * 0.7f) : d;
        }

        if (subtitlesEnabled && subtitleUI != null && !string.IsNullOrWhiteSpace(line.text))
            subtitleUI.Show(line.text);

        OnLineStarted?.Invoke(line);
    }

    private void End(bool playNext)
    {
        if (voiceSource != null) voiceSource.Stop();
        if (subtitleUI != null) subtitleUI.Hide();

        DialogueLine ended = current;
        current = null;
        OnLineEnded?.Invoke(ended);

        if (playNext && queue.Count > 0)
        {
            DialogueLine next = queue[0];
            queue.RemoveAt(0);
            Begin(next);
        }
    }

    private float TextDuration(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return minDuration;
        int words = text.Split(new[] { ' ', '\n', '\t' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
        return Mathf.Max(minDuration, words / Mathf.Max(0.5f, wordsPerSecond) + tailPadding);
    }
}
