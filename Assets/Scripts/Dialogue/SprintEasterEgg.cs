using UnityEngine;

/// <summary>
/// Put this on the Player. The first time the player sprints indoors,
/// the narrator mutters a line. Plays once.
/// </summary>
public class SprintEasterEgg : MonoBehaviour
{
    [SerializeField] private FirstPersonController controller;
    [SerializeField] private DialogueLine line = new DialogueLine
    {
        id = "sprint_indoors",
        text = "No running in the house.",
        priority = 0
    };
    [Tooltip("Room ids that count as outdoors (no line there).")]
    [SerializeField] private string[] outdoorRoomIds = { "backyard" };

    private bool played;

    private void Reset()
    {
        controller = GetComponent<FirstPersonController>();
    }

    private void Update()
    {
        if (played || controller == null || !controller.IsSprinting) return;

        string room = GameStateManager.Instance != null ? GameStateManager.Instance.CurrentRoomId : "";
        if (string.IsNullOrEmpty(room) || System.Array.IndexOf(outdoorRoomIds, room) >= 0) return;

        played = true;
        if (DialogueSystem.Instance != null)
            DialogueSystem.Instance.Play(line);
    }
}
