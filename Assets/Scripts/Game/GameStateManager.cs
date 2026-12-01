using System.Collections.Generic;
using UnityEngine;

public enum Stage { Detached, Cracking, Raw, Parents, Acceptance }

/// <summary>How the story stage advances.</summary>
public enum StageMode
{
    /// <summary>By unique items inspected. Smooth pacing, independent of route (default).</summary>
    ByProgress,
    /// <summary>By the room the player enters (each RoomTrigger has a stage).</summary>
    ByRoom
}

/// <summary>
/// Central game state: story stage, rooms visited, items inspected.
/// Other systems (lighting, audio, post-processing, UI) subscribe to its events.
/// Add ONE of these to the scene (empty GameObject "GameStateManager").
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    [Header("Stage rules")]
    [SerializeField] private StageMode stageMode = StageMode.ByProgress;
    [Tooltip("Unique items inspected to reach Cracking, Raw and Parents (in that order). " +
             "Acceptance is set by the ending, not by progress.")]
    [SerializeField] private int[] progressThresholds = { 5, 12, 20 };

    [Header("Rooms")]
    [Tooltip("Rooms the player should visit before finishing (used for the van warning).")]
    [SerializeField] private string[] keyRoomIds = { "parents_room" };

    [Header("Optional narrator line when a stage begins (index = stage order)")]
    [SerializeField] private DialogueLine[] stageLines = new DialogueLine[5];

    [Header("Debug")]
    [SerializeField] private bool logEvents = true;

    public Stage CurrentStage { get; private set; } = Stage.Detached;
    public string CurrentRoomId { get; private set; } = "";
    public int ItemsInspected => inspected.Count;
    public IReadOnlyCollection<string> RoomsVisited => roomsVisited;
    public IReadOnlyList<string> KeyRoomIds => keyRoomIds;

    public event System.Action<Stage> OnStageChanged;
    /// <summary>roomId, firstVisit</summary>
    public event System.Action<string, bool> OnRoomEntered;
    public event System.Action<ItemInstance> OnItemInspected;

    private readonly HashSet<string> roomsVisited = new HashSet<string>();
    private readonly HashSet<object> inspected = new HashSet<object>();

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
            InspectSystem.Instance.OnInspectStarted += RegisterInspect;
        else
            Debug.LogWarning("GameStateManager: no InspectSystem found, progress will not be tracked.", this);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (InspectSystem.Instance != null)
            InspectSystem.Instance.OnInspectStarted -= RegisterInspect;
    }

    // ----------------------------------------------------------------- ROOMS
    /// <summary>Called by RoomTrigger when the player walks in.</summary>
    public void EnterRoom(string roomId, Stage roomStage)
    {
        if (string.IsNullOrEmpty(roomId)) return;

        CurrentRoomId = roomId;
        bool first = roomsVisited.Add(roomId);
        if (logEvents) Debug.Log($"[State] Entered {roomId}{(first ? " (first visit)" : "")}");
        OnRoomEntered?.Invoke(roomId, first);

        if (stageMode == StageMode.ByRoom) AdvanceTo(roomStage);
    }

    /// <summary>Called by RoomTrigger when the player leaves.</summary>
    public void ExitRoom(string roomId)
    {
        if (CurrentRoomId == roomId) CurrentRoomId = "";
    }

    public bool HasVisited(string roomId) => roomsVisited.Contains(roomId);

    /// <summary>True once the item with this ItemData id has been inspected.</summary>
    public bool HasInspected(string itemId) => !string.IsNullOrEmpty(itemId) && inspected.Contains(itemId);

    public List<string> GetMissingKeyRooms()
    {
        var missing = new List<string>();
        foreach (string id in keyRoomIds)
            if (!string.IsNullOrEmpty(id) && !roomsVisited.Contains(id)) missing.Add(id);
        return missing;
    }

    public bool HasVisitedKeyRooms() => GetMissingKeyRooms().Count == 0;

    // ----------------------------------------------------------------- ITEMS
    public void RegisterInspect(ItemInstance item)
    {
        if (item == null) return;

        // Items with ItemData are keyed by id; test items without data by the object itself.
        object key = item.Data != null && !string.IsNullOrEmpty(item.Data.id)
            ? (object)item.Data.id
            : item;

        if (!inspected.Add(key)) return; // already inspected before

        if (logEvents) Debug.Log($"[State] Inspected {item.DisplayName} ({inspected.Count} unique)");
        OnItemInspected?.Invoke(item);

        if (stageMode == StageMode.ByProgress) EvaluateProgress();
    }

    private void EvaluateProgress()
    {
        Stage target = Stage.Detached;
        for (int i = 0; i < progressThresholds.Length && i < 3; i++)
        {
            if (inspected.Count >= progressThresholds[i]) target = (Stage)(i + 1);
        }
        AdvanceTo(target);
    }

    // ---------------------------------------------------------------- STAGES
    /// <summary>Moves forward only. Ignored if the stage is already this or later.</summary>
    public void AdvanceTo(Stage stage)
    {
        if ((int)stage <= (int)CurrentStage) return;
        SetStage(stage);
    }

    /// <summary>Sets the stage directly (can go backwards). For the ending and debug tools.</summary>
    public void SetStage(Stage stage)
    {
        if (stage == CurrentStage) return;

        CurrentStage = stage;
        if (logEvents) Debug.Log($"[State] Stage > {stage}");
        OnStageChanged?.Invoke(stage);

        int index = (int)stage;
        if (stageLines != null && index < stageLines.Length && stageLines[index] != null
            && DialogueSystem.Instance != null)
        {
            DialogueLine line = stageLines[index];
            line.priority = Mathf.Max(line.priority, 1);
            DialogueSystem.Instance.Play(line);
        }
    }

    // ----------------------------------------------------------- DEBUG MENUS
    [ContextMenu("Debug/Next Stage")]
    private void DebugNextStage()
    {
        if (CurrentStage != Stage.Acceptance) SetStage((Stage)((int)CurrentStage + 1));
    }

    [ContextMenu("Debug/Reset Stage")]
    private void DebugResetStage() => SetStage(Stage.Detached);
}