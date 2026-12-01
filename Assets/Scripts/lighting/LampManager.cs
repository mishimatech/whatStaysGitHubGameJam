using UnityEngine;

/// <summary>
/// Optional helper for lamps. In the Inspector it has buttons to turn every lamp in the scene on
/// or off while you work. It can also switch all the lamps on automatically when the story
/// reaches a stage (for example when evening falls).
/// Put it on an empty GameObject "LampManager".
/// </summary>
public class LampManager : MonoBehaviour
{
    [Header("Automation (optional)")]
    [SerializeField] private bool turnOnAtStage = false;
    [Tooltip("The first time the story reaches this stage or later, all lamps turn on.")]
    [SerializeField] private Stage stage = Stage.Parents;

    private bool done;

    private void Start()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.OnStageChanged += HandleStageChanged;
    }

    private void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.OnStageChanged -= HandleStageChanged;
    }

    private void HandleStageChanged(Stage current)
    {
        if (!turnOnAtStage || done || (int)current < (int)stage) return;
        done = true;
        Lamp.SetAll(true);
    }

    [ContextMenu("Turn all lamps on")]
    private void AllOn() => Lamp.SetAll(true);

    [ContextMenu("Turn all lamps off")]
    private void AllOff() => Lamp.SetAll(false);
}
