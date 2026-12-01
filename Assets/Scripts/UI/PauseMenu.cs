using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Esc (or P) pauses. Freezes time and audio, frees the cursor and locks the player.
/// Put this on an always-active object (not on the panel itself).
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [SerializeField] private FirstPersonController player;
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private SettingsMenu settings;
    [Tooltip("Scene name for the main menu. Must be in File > Build Profiles.")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    private PlayerControls controls;
    private bool previousInputLock;

    private void Awake()
    {
        controls = new PlayerControls();
        if (panel != null) panel.SetActive(false);

        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (settingsButton != null) settingsButton.onClick.AddListener(() => { if (settings != null) settings.Open(); });
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);
    }

    private void OnEnable()  => controls.Player.Enable();
    private void OnDisable() => controls.Player.Disable();

    private void OnDestroy()
    {
        controls?.Dispose();
        if (IsPaused) Unfreeze();
    }

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<FirstPersonController>();
    }

    private void Update()
    {
        if (VanConfirmUI.IsOpen || EndingController.IsRunning || SceneLoader.IsLoading) return;
        if (!controls.Player.Pause.WasPressedThisFrame()) return;

        if (!IsPaused) Pause();
        else if (settings != null && settings.IsOpen) settings.Close();
        else Resume();
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;

        if (player != null)
        {
            previousInputLock = player.InputLocked;
            player.InputLocked = true;
        }

        Time.timeScale = 0f;
        AudioListener.pause = true;
        CursorManager.RequestUnlocked(this);

        if (panel != null) panel.SetActive(true);
        if (EventSystem.current != null && resumeButton != null)
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    public void Resume()
    {
        if (!IsPaused) return;

        if (settings != null) settings.Close();
        if (panel != null) panel.SetActive(false);

        Unfreeze();
        if (player != null) player.InputLocked = previousInputLock;
    }

    private void Unfreeze()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        CursorManager.Release(this);
    }

    private void GoToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogWarning($"PauseMenu: scene '{mainMenuScene}' is not in the build settings yet.", this);
            return;
        }

        if (settings != null) settings.Close();
        if (panel != null) panel.SetActive(false);
        Unfreeze();
        SceneLoader.Load(mainMenuScene);
    }
}