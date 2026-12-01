using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Developer overlay and debug keys. Only active in the Editor and Development Builds
/// (the object destroys itself in a release build).
///
///   F1 overlay   F2 next stage   F3 fill Take box   F4 box everything
///   F5 jump to ending   F6 teleport to next room   F7 noclip   F8 reload scene
/// </summary>
public class DebugTools : MonoBehaviour
{
    [SerializeField] private FirstPersonController player;
    [SerializeField] private bool showOverlayAtStart = true;
    [SerializeField] private float noclipSpeed = 6f;

    private bool overlay;
    private bool noclip;
    private float fps = 60f;

    private Interactor interactor;
    private EndingController ending;
    private readonly List<RoomTrigger> rooms = new List<RoomTrigger>();
    private int roomIndex = -1;

    // Noclip state
    private CharacterController characterController;
    private Transform pivot;
    private float flyPitch;

    private readonly StringBuilder sb = new StringBuilder();
    private GUIStyle style;
    private Texture2D background;

    private void Awake()
    {
        if (!Debug.isDebugBuild)
        {
            Destroy(gameObject);
            return;
        }
        overlay = showOverlayAtStart;
    }

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<FirstPersonController>();
        interactor = FindAnyObjectByType<Interactor>();
        ending = FindAnyObjectByType<EndingController>();

        rooms.AddRange(FindObjectsByType<RoomTrigger>());
        rooms.Sort((a, b) => string.CompareOrdinal(a.RoomId, b.RoomId));
    }

    private void OnDestroy()
    {
        if (background != null) Destroy(background);
    }

    // ------------------------------------------------------------------ KEYS
    private void Update()
    {
        fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.f1Key.wasPressedThisFrame) overlay = !overlay;
        if (kb.f2Key.wasPressedThisFrame) NextStage();
        if (kb.f3Key.wasPressedThisFrame) BoxItems(takeOnly: true);
        if (kb.f4Key.wasPressedThisFrame) BoxItems(takeOnly: false);
        if (kb.f5Key.wasPressedThisFrame) JumpToEnding();
        if (kb.f6Key.wasPressedThisFrame) NextRoom();
        if (kb.f7Key.wasPressedThisFrame) SetNoclip(!noclip);
        if (kb.f8Key.wasPressedThisFrame) ReloadScene();
        if (kb.f9Key.wasPressedThisFrame) Lamp.ToggleAll();

        if (noclip) FlyUpdate(kb);
    }

    private void NextStage()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state == null || state.CurrentStage == Stage.Acceptance) return;
        state.SetStage((Stage)((int)state.CurrentStage + 1));
    }

    /// <summary>Puts every loose item into the Take box, then (if not takeOnly) the Sell box.</summary>
    private void BoxItems(bool takeOnly)
    {
        if (InspectSystem.Instance != null && InspectSystem.Instance.State != InspectState.Idle)
        {
            Debug.Log("[Debug] Put down the held item first.");
            return;
        }

        Box take = BoxSystem.GetBox(BoxType.Take);
        Box sell = BoxSystem.GetBox(BoxType.Sell);
        int placed = 0;

        foreach (ItemInstance item in FindObjectsByType<ItemInstance>())
        {
            if (item.CurrentBox != null) continue;
            if (take != null && take.TryPlace(item)) { placed++; continue; }
            if (!takeOnly && sell != null && sell.TryPlace(item)) placed++;
        }
        Debug.Log($"[Debug] Boxed {placed} item(s).");
    }

    private void JumpToEnding()
    {
        if (ending == null) { Debug.Log("[Debug] No EndingController in the scene."); return; }
        ending.Begin();
    }

    private void NextRoom()
    {
        if (player == null || rooms.Count == 0) return;

        roomIndex = (roomIndex + 1) % rooms.Count;
        Collider c = rooms[roomIndex].GetComponent<Collider>();
        if (c == null) return;

        Bounds b = c.bounds;
        Vector3 pos = new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);

        if (noclip) player.transform.position = pos;
        else player.Teleport(pos, player.transform.eulerAngles.y, 0f);

        Debug.Log($"[Debug] Teleported to {rooms[roomIndex].RoomId}.");
    }

    private void ReloadScene()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ----------------------------------------------------------------- NOCLIP
    private void SetNoclip(bool on)
    {
        if (player == null || on == noclip) return;

        if (on)
        {
            characterController = player.GetComponent<CharacterController>();
            pivot = Camera.main != null ? Camera.main.transform.parent : null;
            if (pivot == null || characterController == null) return;

            flyPitch = Mathf.DeltaAngle(0f, pivot.localEulerAngles.x);
            characterController.enabled = false;
            player.enabled = false;
            noclip = true;
        }
        else
        {
            Vector3 pos = player.transform.position;
            player.enabled = true;
            characterController.enabled = true;
            player.Teleport(pos, player.transform.eulerAngles.y, flyPitch);
            noclip = false;
        }
    }

    private void FlyUpdate(Keyboard kb)
    {
        if (Time.timeScale <= 0f || pivot == null) return;

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 d = mouse.delta.ReadValue() * player.LookSensitivity;
            player.transform.Rotate(0f, d.x, 0f);
            flyPitch = Mathf.Clamp(flyPitch - d.y, -85f, 85f);
            pivot.localRotation = Quaternion.Euler(flyPitch, 0f, 0f);
        }

        Vector3 move = Vector3.zero;
        if (kb.wKey.isPressed) move += pivot.forward;
        if (kb.sKey.isPressed) move -= pivot.forward;
        if (kb.dKey.isPressed) move += pivot.right;
        if (kb.aKey.isPressed) move -= pivot.right;
        if (kb.eKey.isPressed) move += Vector3.up;
        if (kb.qKey.isPressed) move -= Vector3.up;

        if (move.sqrMagnitude > 0f)
        {
            float speed = noclipSpeed * (kb.leftShiftKey.isPressed ? 3f : 1f);
            player.transform.position += move.normalized * speed * Time.unscaledDeltaTime;
        }
    }

    // --------------------------------------------------------------- OVERLAY
    private void OnGUI()
    {
        if (!overlay) return;

        if (style == null)
        {
            background = new Texture2D(1, 1);
            background.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.6f));
            background.Apply();

            style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 15,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(10, 10, 8, 8)
            };
            style.normal.textColor = Color.white;
            style.normal.background = background;
        }

        GameStateManager state = GameStateManager.Instance;
        InspectSystem inspect = InspectSystem.Instance;
        Component target = interactor != null ? interactor.CurrentTarget as Component : null;

        sb.Clear();
        sb.Append("FPS ").Append(Mathf.RoundToInt(fps)).Append("    Time x").Append(Time.timeScale.ToString("0.#")).Append('\n');
        if (state != null)
        {
            sb.Append("Stage: ").Append(state.CurrentStage)
              .Append("    Room: ").Append(string.IsNullOrEmpty(state.CurrentRoomId) ? "-" : state.CurrentRoomId)
              .Append("    Inspected: ").Append(state.ItemsInspected).Append('\n');
        }
        sb.Append("Inspect: ").Append(inspect != null ? inspect.State.ToString() : "-")
          .Append("    Target: ").Append(target != null ? target.name : "-").Append('\n');
        sb.Append("Take ").Append(BoxSystem.TakeSlotsUsed).Append(" / ").Append(BoxSystem.TakeCapacity)
          .Append("    Sell ").Append(BoxSystem.GetItems(BoxType.Sell).Count)
          .Append("    Leave ").Append(BoxSystem.GetItems(BoxType.LeaveBehind).Count).Append('\n');
        sb.Append("Noclip: ").Append(noclip ? "ON (WASD, Q/E, Shift)" : "off").Append("\n\n");
        sb.Append("[F1] overlay  [F2] next stage  [F3] fill Take  [F4] box all\n");
        sb.Append("[F5] ending  [F6] next room  [F7] noclip  [F8] reload  [F9] lamps");

        GUI.Box(new Rect(10, 10, 540, 150), sb.ToString(), style);
    }
}