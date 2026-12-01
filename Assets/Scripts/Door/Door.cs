using System.Collections;
using UnityEngine;

/// <summary>
/// An interactable door. Press E to open or close. It swings around its local Z axis
/// (+90 or -90 degrees) with a small overshoot, so the door's pivot must sit on the hinge edge.
///
/// Locked doors need the key whose id matches Required Key Id. The parents' room door is simply
/// a Door with Locked unticked. Give the door a collider.
/// </summary>
public class Door : InteractableBase
{
    public enum Axis { X, Y, Z }

    [Header("Identity")]
    [Tooltip("Unique id, used by tasks. Defaults to the object name.")]
    [SerializeField] private string doorId;

    [Header("Lock")]
    [SerializeField] private bool locked = true;
    [Tooltip("The Key Id of the KeyPickup that opens this door. Same id on several doors = master key.")]
    [SerializeField] private string requiredKeyId = "key_house";
    [Tooltip("Remove the key from the inventory after using it.")]
    [SerializeField] private bool consumeKey = false;
    [SerializeField] private string lockedMessage = "It's locked.";
    [SerializeField] private DialogueLine lockedLine = new DialogueLine { id = "", text = "", priority = 0 };
    [Tooltip("Played the first time this door is opened (e.g. hesitation at the parents' door).")]
    [SerializeField] private DialogueLine firstOpenLine = new DialogueLine { id = "", text = "", priority = 0 };

    [Header("Swing")]
    [Tooltip("The part that rotates. Leave empty to rotate this object.")]
    [SerializeField] private Transform hinge;
    [SerializeField] private float openAngle = 90f;
    [Tooltip("Opens away from whichever side the player is on. Untick for a fixed direction.")]
    [SerializeField] private bool openAwayFromPlayer = true;
    [Tooltip("The door's thickness axis (the direction it faces). Try the other one if it always opens toward you.")]
    [SerializeField] private Axis facingAxis = Axis.Y;
    [Tooltip("Tick if the door swings the wrong way (toward you instead of away).")]
    [SerializeField] private bool flipDirection = false;
    [SerializeField] private float swingTime = 0.7f;
    [Tooltip("Goes slightly past 1 and settles back, which gives the door a little weight.")]
    [SerializeField] private AnimationCurve swingCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.7f, 1.05f), new Keyframe(1f, 1f));

    [Header("Sounds (optional)")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private AudioClip lockedSound;
    [SerializeField] private AudioClip unlockSound;

    public string DoorId => doorId;
    public bool IsOpen { get; private set; }
    public bool IsLocked => locked;

    private Quaternion closedRotation;
    private float openSign = 1f;
    private bool animating;
    private bool openedBefore;
    private bool lockedLinePlayed;

    public override string Prompt
    {
        get
        {
            if (animating) return "";
            if (locked) return KeyInventory.Has(requiredKeyId) ? "E: unlock" : "E: locked";
            return IsOpen ? "E: close" : "E: open";
        }
    }

    protected override void Awake()
    {
        base.Awake();
        if (hinge == null) hinge = transform;
        if (string.IsNullOrEmpty(doorId)) doorId = name;
        closedRotation = hinge.localRotation;
    }

    public override void Interact(FirstPersonController player)
    {
        if (animating) return;

        if (locked)
        {
            if (!KeyInventory.Has(requiredKeyId))
            {
                Rattle();
                return;
            }
            Unlock();
        }

        Toggle(player.transform.position);
    }

    // -------------------------------------------------------------- LOCKING
    private void Unlock()
    {
        locked = false;
        KeyInventory.MarkDoorUnlocked(doorId);
        if (consumeKey) KeyInventory.Remove(requiredKeyId);

        PlaySound(unlockSound);
        if (InspectSystem.Instance != null) InspectSystem.Instance.ShowMessage("Unlocked.", 1.5f);
    }

    private void Rattle()
    {
        PlaySound(lockedSound);
        if (InspectSystem.Instance != null) InspectSystem.Instance.ShowMessage(lockedMessage, 2f);

        if (!lockedLinePlayed && DialogueSystem.Instance != null && !string.IsNullOrWhiteSpace(lockedLine.text))
        {
            lockedLinePlayed = true;
            DialogueSystem.Instance.Play(lockedLine);
        }
    }

    // ---------------------------------------------------------------- SWING
    private void Toggle(Vector3 playerPosition)
    {
        if (!IsOpen)
        {
            openSign = ChooseSign(playerPosition);
            Quaternion target = closedRotation * Quaternion.Euler(0f, 0f, openAngle * openSign);
            StartCoroutine(Swing(hinge.localRotation, target, opening: true));

            if (!openedBefore)
            {
                openedBefore = true;
                if (DialogueSystem.Instance != null && !string.IsNullOrWhiteSpace(firstOpenLine.text))
                    DialogueSystem.Instance.Play(firstOpenLine);
            }
        }
        else
        {
            StartCoroutine(Swing(hinge.localRotation, closedRotation, opening: false));
        }
    }

    /// <summary>+1 or -1, so the door swings away from the player.</summary>
    private float ChooseSign(Vector3 playerPosition)
    {
        float sign = 1f;
        if (openAwayFromPlayer)
        {
            Vector3 axis = facingAxis == Axis.X ? Vector3.right : facingAxis == Axis.Y ? Vector3.up : Vector3.forward;
            Vector3 facing = hinge.TransformDirection(axis);
            float side = Vector3.Dot(playerPosition - hinge.position, facing);
            sign = side >= 0f ? -1f : 1f;
        }
        return flipDirection ? -sign : sign;
    }

    private IEnumerator Swing(Quaternion from, Quaternion to, bool opening)
    {
        animating = true;
        PlaySound(opening ? openSound : closeSound);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, swingTime);
            float k = swingCurve.Evaluate(Mathf.Clamp01(t));
            hinge.localRotation = Quaternion.SlerpUnclamped(from, to, k);
            yield return null;
        }

        hinge.localRotation = to;
        IsOpen = opening;
        animating = false;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(clip, transform.position);
    }
}
