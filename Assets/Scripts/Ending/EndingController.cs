using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Plays the ending after the player confirms at the van:
/// fade out, move to the look-back spot, fade in on the house, hold, fade to black,
/// then show what was taken, sold and left behind, and the epilogue.
/// Add ONE of these to the scene (the UI builder creates it).
/// </summary>
public class EndingController : MonoBehaviour
{
    public static bool IsRunning { get; private set; }

    [Header("References")]
    [SerializeField] private FirstPersonController player;
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private CanvasGroup screen;
    [SerializeField] private TMP_Text tookText;
    [SerializeField] private TMP_Text soldText;
    [SerializeField] private TMP_Text leftText;
    [SerializeField] private TMP_Text epilogueText;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;

    [Header("Look-back shot")]
    [Tooltip("Empty object where the player stands for the final look at the house. " +
             "Its rotation is where the camera looks. Leave empty to skip the move.")]
    [SerializeField] private Transform lookBackPoint;
    [SerializeField] private DialogueLine lookBackLine = new DialogueLine
    {
        id = "ending_lookback",
        text = "That's everything.",
        priority = 2
    };

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeOutTime = 1.5f;
    [SerializeField] private float fadeInTime = 2.5f;
    [SerializeField] private float holdTime = 6f;
    [SerializeField] private float fadeToBlackTime = 2f;
    [SerializeField] private float screenFadeTime = 2f;

    [Header("Text")]
    [SerializeField] private EpilogueTexts epilogueTexts;
    [SerializeField] private string currency = "Rs. ";
    [SerializeField] private string mainMenuScene = "MainMenu";

    private void Awake()
    {
        if (screen != null)
        {
            screen.alpha = 0f;
            screen.interactable = false;
            screen.blocksRaycasts = false;
        }
        if (fade != null) fade.alpha = 0f;

        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);
    }

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<FirstPersonController>();
    }

    private void OnDestroy()
    {
        IsRunning = false;
        CursorManager.Release(this);
    }

    // ------------------------------------------------------------ PUBLIC API
    public void Begin()
    {
        if (IsRunning) return;
        StartCoroutine(Run());
    }

    // -------------------------------------------------------------- SEQUENCE
    private IEnumerator Run()
    {
        IsRunning = true;
        if (player != null) player.InputLocked = true;

        BuildSummary();

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.SetStage(Stage.Acceptance);

        yield return Fade(fade, 0f, 1f, fadeOutTime);

        if (lookBackPoint != null && player != null)
        {
            float pitch = Mathf.DeltaAngle(0f, lookBackPoint.eulerAngles.x);
            player.Teleport(lookBackPoint.position, lookBackPoint.eulerAngles.y, pitch);
        }

        yield return new WaitForSeconds(0.4f);
        if (DialogueSystem.Instance != null) DialogueSystem.Instance.Play(lookBackLine, interrupt: true);

        yield return Fade(fade, 1f, 0f, fadeInTime);
        yield return new WaitForSeconds(holdTime);
        yield return Fade(fade, 0f, 1f, fadeToBlackTime);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayEndingTrack();

        yield return Fade(screen, 0f, 1f, screenFadeTime);

        screen.interactable = true;
        screen.blocksRaycasts = true;
        CursorManager.RequestUnlocked(this);
    }

    private static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null) yield break;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
            yield return null;
        }
        group.alpha = to;
    }

    // --------------------------------------------------------------- SUMMARY
    private void BuildSummary()
    {
        List<ItemInstance> took = BoxSystem.GetItems(BoxType.Take);
        List<ItemInstance> sold = BoxSystem.GetItems(BoxType.Sell);

        // ---- Took
        var sb = new StringBuilder("WHAT YOU TOOK\n\n");
        if (took.Count == 0) sb.Append("Nothing.");
        foreach (ItemInstance item in took) sb.Append("- ").Append(Caption(item)).Append('\n');
        if (tookText != null) tookText.text = sb.ToString();

        // ---- Sold
        sb.Clear();
        sb.Append("WHAT YOU SOLD\n\n");
        if (sold.Count == 0)
        {
            sb.Append("Nothing.");
        }
        else
        {
            int total = 0;
            foreach (ItemInstance item in sold) total += item.SellValue;
            sb.Append(sold.Count == 1 ? "1 thing" : sold.Count + " things");
            sb.Append(" for ").Append(currency).Append(total).Append(".\n");

            ItemInstance personal = MostPersonal(sold);
            if (personal != null && Weight(personal) >= 2)
            {
                sb.Append("\nIncluding ").Append(personal.DisplayName).Append('.');
                if (personal.Data != null && !string.IsNullOrWhiteSpace(personal.Data.sellLine))
                    sb.Append('\n').Append(personal.Data.sellLine);
            }
        }
        if (soldText != null) soldText.text = sb.ToString();

        // ---- Left behind
        sb.Clear();
        sb.Append("WHAT YOU LEFT\n\n");
        List<ItemInstance> left = PickLeftBehind();
        if (left.Count == 0) sb.Append("Nothing that mattered.");
        foreach (ItemInstance item in left)
        {
            sb.Append("- ").Append(item.DisplayName);
            if (item.Data != null && !string.IsNullOrWhiteSpace(item.Data.leaveBehindLine))
                sb.Append(": ").Append(item.Data.leaveBehindLine);
            sb.Append('\n');
        }
        if (leftText != null) leftText.text = sb.ToString();

        // ---- Epilogue
        var takenData = new List<ItemData>();
        foreach (ItemInstance item in took) takenData.Add(item.Data);
        EpilogueType type = PickEpilogue(takenData);

        if (epilogueText != null)
            epilogueText.text = epilogueTexts != null ? epilogueTexts.Get(type) : type.ToString();
    }

    private static string Caption(ItemInstance item)
    {
        if (item.Data != null && !string.IsNullOrWhiteSpace(item.Data.endingCaption))
            return item.Data.endingCaption;
        return item.DisplayName;
    }

    /// <summary>How strongly an item stands for something personal. Used to pick what to mention.</summary>
    private static int Weight(ItemInstance item)
    {
        ItemData d = item.Data;
        if (d == null) return 0;

        int w = 0;
        if ((d.tags & ItemTags.Heirloom) != 0) w += 3;
        if (d.isHero) w += 2;
        if (!string.IsNullOrWhiteSpace(d.leaveBehindLine)) w += 1;
        if (d.owner != Owner.Household) w += 1;
        return w;
    }

    private static ItemInstance MostPersonal(List<ItemInstance> items)
    {
        ItemInstance best = null;
        foreach (ItemInstance item in items)
            if (best == null || Weight(item) > Weight(best)) best = item;
        return best;
    }

    /// <summary>Up to two of the most personal items that did not leave with the player.</summary>
    private static List<ItemInstance> PickLeftBehind()
    {
        var candidates = new List<ItemInstance>();
        foreach (ItemInstance item in Object.FindObjectsByType<ItemInstance>())
        {
            bool inTakeOrSell = item.CurrentBox != null && item.CurrentBox.Type != BoxType.LeaveBehind;
            if (!inTakeOrSell) candidates.Add(item);
        }

        // Most personal first; names break ties so the result is stable.
        candidates.Sort((a, b) =>
        {
            int c = Weight(b).CompareTo(Weight(a));
            return c != 0 ? c : string.CompareOrdinal(a.DisplayName, b.DisplayName);
        });

        var result = new List<ItemInstance>();
        foreach (ItemInstance item in candidates)
        {
            if (result.Count >= 2) break;
            if (Weight(item) >= 2 || result.Count == 0) result.Add(item);
        }
        return result;
    }

    // -------------------------------------------------------------- EPILOGUE
    /// <summary>
    /// Counts what was taken: parents', siblings', or own/practical. Each item counts once.
    /// The leading group must have at least 40 percent and be strictly ahead, otherwise Mixed.
    /// </summary>
    public static EpilogueType PickEpilogue(IReadOnlyList<ItemData> taken)
    {
        if (taken == null || taken.Count == 0) return EpilogueType.Empty;

        int parent = 0, sibling = 0, self = 0;
        foreach (ItemData d in taken)
        {
            if (d == null) { self++; continue; }

            if ((d.tags & ItemTags.Parent) != 0 || d.owner == Owner.Mom || d.owner == Owner.Dad) parent++;
            else if ((d.tags & ItemTags.Sibling) != 0 || d.owner == Owner.Brother || d.owner == Owner.Sister) sibling++;
            else self++;
        }

        int total = taken.Count;
        int max = Mathf.Max(parent, Mathf.Max(sibling, self));
        int leaders = (parent == max ? 1 : 0) + (sibling == max ? 1 : 0) + (self == max ? 1 : 0);

        if (leaders > 1 || max * 5 < total * 2) return EpilogueType.Mixed;
        if (parent == max) return EpilogueType.HeldOnToPast;
        if (sibling == max) return EpilogueType.WishedFamilyTogether;
        return EpilogueType.MovingOn;
    }

    // --------------------------------------------------------------- BUTTONS
    private void GoToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogWarning($"EndingController: scene '{mainMenuScene}' is not in the build settings yet.", this);
            return;
        }
        SceneLoader.Load(mainMenuScene);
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