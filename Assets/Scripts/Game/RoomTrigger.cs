using UnityEngine;

/// <summary>
/// Put this on an empty GameObject with a Box Collider covering a room.
/// Reports the player entering and leaving to the GameStateManager.
/// </summary>
[RequireComponent(typeof(Collider))]
public class RoomTrigger : MonoBehaviour
{
    [Tooltip("Unique id, e.g. kitchen, parents_room. Match ItemData.roomId.")]
    [SerializeField] private string roomId;
    [Tooltip("Stage the story moves to when entering (used only in ByRoom mode).")]
    [SerializeField] private Stage stageOnEnter = Stage.Detached;

    public string RoomId => roomId;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<FirstPersonController>() == null) return;
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.EnterRoom(roomId, stageOnEnter);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<FirstPersonController>() == null) return;
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ExitRoom(roomId);
    }

    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = new Color(0.2f, 0.8f, 0.8f, 0.25f);
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        Gizmos.color = new Color(0.2f, 0.8f, 0.8f, 0.9f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
