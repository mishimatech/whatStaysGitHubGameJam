using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// Tab opens a notebook: rooms visited, Take slots, items sold, items looked at.
/// Does not pause the game.
/// </summary>
public class ChecklistUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private float fadeSpeed = 8f;

    private PlayerControls controls;
    private readonly List<string> roomIds = new List<string>();
    private readonly StringBuilder sb = new StringBuilder();
    private bool open;
    private float refreshTimer;

    private void Awake()
    {
        controls = new PlayerControls();
        if (group != null) group.alpha = 0f;
    }

    private void OnEnable()  => controls.Player.Enable();
    private void OnDisable() => controls.Player.Disable();
    private void OnDestroy() => controls?.Dispose();

    private void Start()
    {
        // Every RoomTrigger in the scene defines a room, listed alphabetically.
        var seen = new HashSet<string>();
        foreach (RoomTrigger t in FindObjectsByType<RoomTrigger>())
            if (!string.IsNullOrEmpty(t.RoomId) && seen.Add(t.RoomId)) roomIds.Add(t.RoomId);
        roomIds.Sort();
    }

    private void Update()
    {
        if (group == null) return;

        if (Time.timeScale > 0f && controls.Player.Checklist.WasPressedThisFrame())
        {
            open = !open;
            if (open) Rebuild();
        }

        if (open)
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f) Rebuild();
        }

        group.alpha = Mathf.MoveTowards(group.alpha, open ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
    }

    private void Rebuild()
    {
        refreshTimer = 0.5f;
        if (bodyText == null) return;

        GameStateManager state = GameStateManager.Instance;
        sb.Clear();
        sb.AppendLine("CHECKLIST");
        sb.AppendLine();

        foreach (string id in roomIds)
        {
            bool visited = state != null && state.HasVisited(id);
            bool key = state != null && IsKeyRoom(state, id);
            sb.Append(visited ? "[x] " : "[  ] ");
            sb.Append(Pretty(id));
            if (key && !visited) sb.Append("   <- check this room");
            sb.AppendLine();
        }

        sb.AppendLine();
        int cap = BoxSystem.TakeCapacity;
        if (cap > 0) sb.AppendLine($"Take:  {BoxSystem.TakeSlotsUsed} / {cap}");
        sb.AppendLine($"Sell:  {BoxSystem.GetItems(BoxType.Sell).Count} item(s)");
        if (state != null) sb.AppendLine($"Looked at:  {state.ItemsInspected} item(s)");

        bodyText.text = sb.ToString();
    }

    private static bool IsKeyRoom(GameStateManager state, string id)
    {
        foreach (string k in state.KeyRoomIds) if (k == id) return true;
        return false;
    }

    private static string Pretty(string id)
    {
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(id.Replace('_', ' '));
    }
}