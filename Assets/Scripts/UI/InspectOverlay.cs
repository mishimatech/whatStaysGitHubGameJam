using TMPro;
using UnityEngine;

/// <summary>
/// Shows the held item's name and owner, and its handwritten note while the item
/// is turned to face the camera.
/// </summary>
public class InspectOverlay : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text ownerText;
    [SerializeField] private TMP_Text noteText;
    [SerializeField] private Camera cam;
    [Tooltip("1 = item faces the camera exactly. The note shows above this value.")]
    [SerializeField] private float noteFacingDot = 0.7f;
    [SerializeField] private float fadeSpeed = 6f;

    private string shownTitle = "";
    private string shownOwner = "";
    private string shownNote = "";

    private void Reset()
    {
        group = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        if (cam == null) cam = Camera.main;
    }

    private void Update()
    {
        if (group == null) return;

        InspectSystem inspect = InspectSystem.Instance;
        ItemInstance item = inspect != null ? inspect.Current : null;

        bool show = item != null && inspect.State != InspectState.PuttingBack;

        if (show)
        {
            SetText(titleText, ref shownTitle, item.DisplayName);
            SetText(ownerText, ref shownOwner, OwnerLabel(item.Owner));

            string note = "";
            bool inspecting = inspect.State == InspectState.Inspecting || inspect.State == InspectState.MovingToHover;
            if (inspecting && cam != null && item.Data != null && !string.IsNullOrWhiteSpace(item.Data.scribbledNote))
            {
                // The item's +Z axis points at the camera when its front is facing us.
                float facing = Vector3.Dot(item.transform.forward, -cam.transform.forward);
                if (facing > noteFacingDot) note = item.Data.scribbledNote;
            }
            SetText(noteText, ref shownNote, note);
        }

        float target = show ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
    }

    private static void SetText(TMP_Text label, ref string cache, string value)
    {
        if (label == null || cache == value) return;
        cache = value;
        label.text = value;
    }

    public static string OwnerLabel(Owner owner)
    {
        switch (owner)
        {
            case Owner.Me:      return "Yours";
            case Owner.Mom:     return "Mom's";
            case Owner.Dad:     return "Dad's";
            case Owner.Brother: return "Brother's";
            case Owner.Sister:  return "Sister's";
            default:            return "";
        }
    }
}
