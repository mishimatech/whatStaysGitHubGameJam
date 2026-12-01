using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Settings panel. Saves to PlayerPrefs and applies to the live game objects.
/// Put this on an always-active object (not on the panel itself), so saved
/// settings are applied at startup even while the panel is hidden.
/// Works without a player or audio manager (e.g. in the main menu): it just saves.
/// </summary>
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button closeButton;

    [Header("Volume sliders (0..1)")]
    [SerializeField] private Slider master;
    [SerializeField] private Slider music;
    [SerializeField] private Slider ambience;
    [SerializeField] private Slider sfx;
    [SerializeField] private Slider voice;

    [Header("Controls")]
    [SerializeField] private Slider sensitivity;
    [SerializeField] private Toggle invertY;
    [SerializeField] private Toggle headBob;

    [Header("Narration")]
    [SerializeField] private Toggle subtitles;
    [SerializeField] private Toggle skipNarration;

    public const float DefaultSensitivity = 0.1f;
    private const string SensKey = "set_sens";
    private const string InvertKey = "set_invertY";
    private const string BobKey = "set_bob";
    private const string SubsKey = "set_subs";
    private const string SkipKey = "set_skip";

    public bool IsOpen => panel != null && panel.activeSelf;
    public event System.Action Closed;

    private FirstPersonController player;
    private HeadBob bob;

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);

        if (closeButton != null) closeButton.onClick.AddListener(Close);

        Listen(master, v => SetVolume(AudioBus.Master, v));
        Listen(music, v => SetVolume(AudioBus.Music, v));
        Listen(ambience, v => SetVolume(AudioBus.Ambience, v));
        Listen(sfx, v => SetVolume(AudioBus.SFX, v));
        Listen(voice, v => SetVolume(AudioBus.Voice, v));

        if (sensitivity != null)
        {
            sensitivity.minValue = 0.02f;
            sensitivity.maxValue = 0.4f;
            sensitivity.onValueChanged.AddListener(v =>
            {
                PlayerPrefs.SetFloat(SensKey, v);
                if (player != null) player.LookSensitivity = v;
            });
        }

        Listen(invertY, on => { Save(InvertKey, on); if (player != null) player.InvertY = on; });
        Listen(headBob, on => { Save(BobKey, on); if (bob != null) bob.BobEnabled = on; });
        Listen(subtitles, on =>
        {
            Save(SubsKey, on);
            if (DialogueSystem.Instance != null) DialogueSystem.Instance.SubtitlesEnabled = on;
        });
        Listen(skipNarration, on =>
        {
            Save(SkipKey, on);
            if (DialogueSystem.Instance != null) DialogueSystem.Instance.SkipNarration = on;
        });
    }

    private void Start()
    {
        player = FindAnyObjectByType<FirstPersonController>();
        bob = FindAnyObjectByType<HeadBob>();
        ApplySavedToGame();
    }

    // ------------------------------------------------------------ PUBLIC API
    public void Open()
    {
        if (panel == null) return;
        RefreshUI();
        panel.SetActive(true);
    }

    public void Close()
    {
        if (panel == null || !panel.activeSelf) return;
        panel.SetActive(false);
        PlayerPrefs.Save();
        Closed?.Invoke();
    }

    // -------------------------------------------------------------- INTERNAL
    /// <summary>Pushes saved values onto the player, head bob and dialogue system.</summary>
    private void ApplySavedToGame()
    {
        if (player != null)
        {
            player.LookSensitivity = PlayerPrefs.GetFloat(SensKey, DefaultSensitivity);
            player.InvertY = GetBool(InvertKey, false);
        }
        if (bob != null) bob.BobEnabled = GetBool(BobKey, true);
        if (DialogueSystem.Instance != null)
        {
            DialogueSystem.Instance.SubtitlesEnabled = GetBool(SubsKey, true);
            DialogueSystem.Instance.SkipNarration = GetBool(SkipKey, false);
        }
    }

    /// <summary>Sets the controls to the saved values without firing change events.</summary>
    private void RefreshUI()
    {
        Set(master, GetVolume(AudioBus.Master));
        Set(music, GetVolume(AudioBus.Music));
        Set(ambience, GetVolume(AudioBus.Ambience));
        Set(sfx, GetVolume(AudioBus.SFX));
        Set(voice, GetVolume(AudioBus.Voice));

        Set(sensitivity, PlayerPrefs.GetFloat(SensKey, DefaultSensitivity));
        Set(invertY, GetBool(InvertKey, false));
        Set(headBob, GetBool(BobKey, true));
        Set(subtitles, GetBool(SubsKey, true));
        Set(skipNarration, GetBool(SkipKey, false));
    }

    private static float GetVolume(AudioBus bus)
    {
        return AudioManager.Instance != null
            ? AudioManager.Instance.GetVolume(bus)
            : PlayerPrefs.GetFloat("vol_" + bus, 1f);
    }

    private static void SetVolume(AudioBus bus, float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetVolume(bus, value);
        else PlayerPrefs.SetFloat("vol_" + bus, value);
    }

    private static bool GetBool(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) == 1;
    private static void Save(string key, bool value) => PlayerPrefs.SetInt(key, value ? 1 : 0);

    private static void Listen(Slider s, UnityEngine.Events.UnityAction<float> action)
    {
        if (s != null) s.onValueChanged.AddListener(action);
    }

    private static void Listen(Toggle t, UnityEngine.Events.UnityAction<bool> action)
    {
        if (t != null) t.onValueChanged.AddListener(action);
    }

    private static void Set(Slider s, float value) { if (s != null) s.SetValueWithoutNotify(value); }
    private static void Set(Toggle t, bool value) { if (t != null) t.SetIsOnWithoutNotify(value); }
}