using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// "Are you done?" prompt at the van. Warns about key rooms not visited yet,
/// but never stops the player from leaving.
/// Put this on an always-active object (not on the panel itself).
/// </summary>
public class VanConfirmUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button notYetButton;
    [SerializeField] private FirstPersonController player;
    [SerializeField] private EndingController ending;

    private bool previousInputLock;

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
        if (yesButton != null) yesButton.onClick.AddListener(OnYes);
        if (notYetButton != null) notYetButton.onClick.AddListener(OnNotYet);
    }

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<FirstPersonController>();
        if (ending == null) ending = FindAnyObjectByType<EndingController>();
    }

    private void OnDestroy()
    {
        if (IsOpen)
        {
            IsOpen = false;
            CursorManager.Release(this);
        }
    }

    public void Show()
    {
        if (IsOpen || EndingController.IsRunning) return;
        IsOpen = true;

        if (player != null)
        {
            previousInputLock = player.InputLocked;
            player.InputLocked = true;
        }

        if (messageText != null) messageText.text = BuildMessage();
        if (panel != null) panel.SetActive(true);

        CursorManager.RequestUnlocked(this);
        if (EventSystem.current != null && notYetButton != null)
            EventSystem.current.SetSelectedGameObject(notYetButton.gameObject);
    }

    private static string BuildMessage()
    {
        var sb = new StringBuilder("Are you done?");

        GameStateManager state = GameStateManager.Instance;
        if (state != null)
        {
            List<string> missing = state.GetMissingKeyRooms();
            if (missing.Count > 0)
            {
                sb.Append("\n\n<size=70%>You have not been in: ");
                for (int i = 0; i < missing.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(CultureInfo.InvariantCulture.TextInfo.ToTitleCase(missing[i].Replace('_', ' ')));
                }
                sb.Append(".</size>");
            }
        }
        return sb.ToString();
    }

    private void Close()
    {
        IsOpen = false;
        if (panel != null) panel.SetActive(false);
        CursorManager.Release(this);
    }

    private void OnNotYet()
    {
        Close();
        if (player != null) player.InputLocked = previousInputLock;
    }

    private void OnYes()
    {
        Close();
        // The player stays locked; the ending takes over.
        if (ending != null) ending.Begin();
        else Debug.LogWarning("VanConfirmUI: no EndingController found.", this);
    }
}
