using TMPro;
using UnityEngine;

/// <summary>
/// Put this on the Main Camera. Casts from the screen centre, finds an
/// IInteractable, highlights it, shows its prompt and calls Interact on E.
///
/// Targeting rules (nearest hit first):
///  - a solid collider that is not interactable blocks the view (walls)
///  - an interactable with CanInteract == false is looked through
///    (e.g. items in a box while you are carrying something)
///  - the first interactable with CanInteract == true becomes the target
/// </summary>
public class Interactor : MonoBehaviour
{
    [SerializeField] private FirstPersonController player;
    [SerializeField] private TMP_Text promptText;

    [Header("Raycast")]
    [SerializeField] private float range = 2.5f;
    [Tooltip("Small radius makes tiny items easier to aim at.")]
    [SerializeField] private float aimRadius = 0.05f;
    [Tooltip("Everything EXCEPT the Player layer.")]
    [SerializeField] private LayerMask raycastMask = ~0;

    public IInteractable CurrentTarget => current;

    /// <summary>Fires right after an interactable is actually used. Used by the tutorial.</summary>
    public static event System.Action OnInteracted;

    private readonly RaycastHit[] hits = new RaycastHit[16];
    private PlayerControls controls;
    private IInteractable current;
    private string shownPrompt = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnInteracted = null;

    private void Reset()
    {
        player = GetComponentInParent<FirstPersonController>();
    }

    private void Awake()
    {
        controls = new PlayerControls();
    }

    private void OnEnable()  => controls.Player.Enable();
    private void OnDisable()
    {
        controls.Player.Disable();
        ClearTarget();
    }
    private void OnDestroy() => controls.Dispose();

    private void Update()
    {
        // Target destroyed or disabled since last frame.
        if (current is Object unityObj && unityObj == null)
            current = null;

        IInteractable found = player.InputLocked ? null : FindTarget();

        if (found != current)
        {
            current?.SetHighlighted(false);
            current = found;
            current?.SetHighlighted(true);
        }

        UpdatePrompt();

        if (current != null && controls.Player.Interact.WasPressedThisFrame())
        {
            current.Interact(player);
            OnInteracted?.Invoke();
        }
    }

    private IInteractable FindTarget()
    {
        Transform t = transform;
        int count = Physics.SphereCastNonAlloc(t.position, aimRadius, t.forward, hits, range,
            raycastMask, QueryTriggerInteraction.Ignore);

        // Sort nearest first (insertion sort, no allocations).
        for (int i = 1; i < count; i++)
        {
            RaycastHit key = hits[i];
            int j = i - 1;
            while (j >= 0 && hits[j].distance > key.distance)
            {
                hits[j + 1] = hits[j];
                j--;
            }
            hits[j + 1] = key;
        }

        for (int i = 0; i < count; i++)
        {
            IInteractable target = hits[i].collider.GetComponentInParent<IInteractable>();
            if (target == null) return null;        // solid thing blocks the view
            if (target.CanInteract) return target;  // usable target
            // interactable but disabled right now: look through it
        }
        return null;
    }

    private void UpdatePrompt()
    {
        if (promptText == null) return;

        string wanted = current != null ? current.Prompt : "";
        if (wanted != shownPrompt)
        {
            shownPrompt = wanted;
            promptText.text = wanted;
        }
    }

    private void ClearTarget()
    {
        if (current is Object o && o != null)
            current.SetHighlighted(false);
        current = null;
        if (promptText != null) promptText.text = "";
        shownPrompt = "";
    }
}