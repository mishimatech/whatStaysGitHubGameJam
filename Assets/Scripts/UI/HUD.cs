using TMPro;
using UnityEngine;

/// <summary>
/// Shows the Take slot counter (e.g. "TAKE  3 / 8") while the player holds or carries
/// an item, and for a few seconds after anything is boxed or taken out.
/// </summary>
public class HUD : MonoBehaviour
{
    [SerializeField] private TMP_Text takeText;
    [SerializeField] private CanvasGroup takeGroup;
    [SerializeField] private float fadeSpeed = 5f;
    [SerializeField] private float showAfterChange = 3f;

    private float showTimer;

    private void Start()
    {
        BoxSystem.OnBoxesChanged += HandleBoxesChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        BoxSystem.OnBoxesChanged -= HandleBoxesChanged;
    }

    private void HandleBoxesChanged()
    {
        Refresh();
        showTimer = showAfterChange;
    }

    private void Refresh()
    {
        if (takeText == null) return;

        int cap = BoxSystem.TakeCapacity;
        takeText.text = cap > 0 ? $"TAKE  {BoxSystem.TakeSlotsUsed} / {cap}" : "";
    }

    private void Update()
    {
        if (takeGroup == null) return;

        if (showTimer > 0f) showTimer -= Time.unscaledDeltaTime;

        bool holding = false;
        if (InspectSystem.Instance != null)
        {
            InspectState s = InspectSystem.Instance.State;
            holding = s == InspectState.MovingToHover || s == InspectState.Inspecting || s == InspectState.Carrying;
        }

        float target = (holding || showTimer > 0f) ? 1f : 0f;
        takeGroup.alpha = Mathf.MoveTowards(takeGroup.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
    }
}
