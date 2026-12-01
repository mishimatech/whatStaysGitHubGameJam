using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum TaskType
{
    /// <summary>Done when the player has entered the room with this id (RoomTrigger).</summary>
    VisitRoom,
    /// <summary>Done when the player has inspected the item with this ItemData id.</summary>
    InspectItem,
    /// <summary>Done when the player has picked up the key with this Key Id.</summary>
    HaveKey,
    /// <summary>Done when the door with this Door Id has been unlocked.</summary>
    UnlockDoor,
    /// <summary>Done when at least Count items are in the box named in Target (Take, Sell or LeaveBehind).</summary>
    BoxItems,
    /// <summary>Done only when code calls TaskManager.Complete(id).</summary>
    Manual
}

[System.Serializable]
public class TaskEntry
{
    public string id;
    [TextArea] public string text;
    public TaskType type;
    [Tooltip("Room id, item id, key id, door id or box name, depending on the type.")]
    public string target;
    [Tooltip("Only used by BoxItems.")]
    public int count = 1;
    [Tooltip("Only appears after the task with this id is done. Leave empty to show from the start.")]
    public string showAfter;

    [System.NonSerialized] public bool completed;
}

/// <summary>
/// The list of tasks shown on the phone. Tasks complete themselves when their condition is met.
/// Add ONE of these to the scene (empty GameObject "TaskManager").
/// </summary>
public class TaskManager : MonoBehaviour
{
    public static TaskManager Instance { get; private set; }

    [SerializeField] private List<TaskEntry> tasks = new List<TaskEntry>
    {
        new TaskEntry { id = "visit_parents", text = "Go through Mom and Dad's room", type = TaskType.VisitRoom, target = "parents_room" },
        new TaskEntry { id = "find_keys",     text = "Find the keys hidden around the house", type = TaskType.HaveKey, target = "key_house" },
        new TaskEntry { id = "open_brother",  text = "Open your brother's room", type = TaskType.UnlockDoor, target = "door_brother", showAfter = "find_keys" },
        new TaskEntry { id = "open_sister",   text = "Open your sister's room", type = TaskType.UnlockDoor, target = "door_sister", showAfter = "find_keys" },
        new TaskEntry { id = "box_take",      text = "Choose five things to take with you", type = TaskType.BoxItems, target = "Take", count = 5 },
        new TaskEntry { id = "load_van",      text = "Load the van when you are ready", type = TaskType.Manual }
    };

    [SerializeField] private float checkInterval = 0.25f;
    [SerializeField] private AudioClip completeSound;

    public event System.Action OnTasksChanged;
    public event System.Action<TaskEntry> OnTaskCompleted;

    private float timer;
    private readonly StringBuilder sb = new StringBuilder();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        foreach (TaskEntry t in tasks) t.completed = false;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = checkInterval;

        bool changed = false;
        foreach (TaskEntry t in tasks)
        {
            if (t.completed || !IsVisible(t)) continue;
            if (Check(t))
            {
                Finish(t);
                changed = true;
            }
        }
        if (changed) OnTasksChanged?.Invoke();
    }

    // ------------------------------------------------------------ PUBLIC API
    /// <summary>Marks a Manual task (or any task) as done.</summary>
    public void Complete(string id)
    {
        foreach (TaskEntry t in tasks)
        {
            if (t.id != id || t.completed) continue;
            Finish(t);
            OnTasksChanged?.Invoke();
            return;
        }
    }

    public bool IsComplete(string id)
    {
        foreach (TaskEntry t in tasks) if (t.id == id) return t.completed;
        return false;
    }

    /// <summary>The first visible, not-yet-done task, in list order. Null if none. Used by the task hint.</summary>
    public TaskEntry PeekNextTask()
    {
        foreach (TaskEntry t in tasks)
            if (!t.completed && IsVisible(t)) return t;
        return null;
    }

    /// <summary>The text for the phone screen.</summary>
    public string BuildText()
    {
        sb.Clear();
        sb.Append("<b>TASKS</b>\n\n");

        int done = 0, total = 0;
        foreach (TaskEntry t in tasks)
        {
            if (!IsVisible(t)) continue;
            total++;

            if (t.completed)
            {
                done++;
                sb.Append("<color=#7F8A90><s>").Append(t.text).Append("</s></color>\n\n");
            }
            else
            {
                sb.Append(t.text).Append("\n\n");
            }
        }

        if (total == 0) return "<b>TASKS</b>\n\nNothing to do yet.";
        sb.Append("<size=70%><color=#7F8A90>").Append(done).Append(" / ").Append(total).Append(" done</color></size>");
        return sb.ToString();
    }

    // -------------------------------------------------------------- INTERNAL
    private bool IsVisible(TaskEntry t)
    {
        return string.IsNullOrEmpty(t.showAfter) || IsComplete(t.showAfter);
    }

    private void Finish(TaskEntry t)
    {
        t.completed = true;
        OnTaskCompleted?.Invoke(t);

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX2D(completeSound);
        if (InspectSystem.Instance != null) InspectSystem.Instance.ShowMessage("Task done: " + t.text, 2.5f);
    }

    private static bool Check(TaskEntry t)
    {
        GameStateManager state = GameStateManager.Instance;

        switch (t.type)
        {
            case TaskType.VisitRoom:
                return state != null && state.HasVisited(t.target);

            case TaskType.InspectItem:
                return state != null && state.HasInspected(t.target);

            case TaskType.HaveKey:
                return KeyInventory.Has(t.target);

            case TaskType.UnlockDoor:
                return KeyInventory.IsDoorUnlocked(t.target);

            case TaskType.BoxItems:
                if (!System.Enum.TryParse(t.target, true, out BoxType type)) type = BoxType.Take;
                return BoxSystem.GetItems(type).Count >= Mathf.Max(1, t.count);

            default:
                return false;
        }
    }
}