using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu logic. Lives in the MainMenu scene (the builder creates it).
/// Put this on an always-active object, not on a panel.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("Name of the house scene. Both scenes must be in File > Build Profiles > Scene List.")]
    [SerializeField] private string gameScene = "House";

    [Header("Panels")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private SettingsMenu settings;

    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button creditsBackButton;

    private void Awake()
    {
        if (creditsPanel != null) creditsPanel.SetActive(false);

        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(() => { if (settings != null) settings.Open(); });
        if (creditsButton != null) creditsButton.onClick.AddListener(() => ShowCredits(true));
        if (creditsBackButton != null) creditsBackButton.onClick.AddListener(() => ShowCredits(false));
        if (quitButton != null) quitButton.onClick.AddListener(Quit);
    }

    private void Start()
    {
        // Coming back from the game: undo anything the pause menu left behind.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        CursorManager.RequestUnlocked(this);
    }

    private void OnDestroy()
    {
        CursorManager.Release(this);
    }

    private void StartGame()
    {
        if (!Application.CanStreamedLevelBeLoaded(gameScene))
        {
            Debug.LogWarning($"MainMenu: scene '{gameScene}' is not in the build settings.", this);
            return;
        }
        SceneLoader.Load(gameScene);
    }

    private void ShowCredits(bool show)
    {
        if (menuPanel != null) menuPanel.SetActive(!show);
        if (creditsPanel != null) creditsPanel.SetActive(show);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}