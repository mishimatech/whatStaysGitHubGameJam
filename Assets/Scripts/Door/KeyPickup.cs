using UnityEngine;

/// <summary>
/// A key lying somewhere in the house. Press E to take it. It disappears and goes into the
/// KeyInventory. Doors with the same Key Id will then unlock.
/// Give it a collider and a mesh. Use the same Key Id on several doors for a master key.
/// </summary>
public class KeyPickup : InteractableBase
{
    [SerializeField] private string keyId = "key_house";
    [Tooltip("Shown in the pickup message, e.g. \"Brother's room key\".")]
    [SerializeField] private string displayName = "Key";

    [Header("Feedback (all optional)")]
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private DialogueLine pickupLine = new DialogueLine { id = "", text = "", priority = 0 };

    public override string Prompt => $"E: take {displayName}";

    public override void Interact(FirstPersonController player)
    {
        KeyInventory.Add(keyId, displayName);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(pickupSound, transform.position);

        if (InspectSystem.Instance != null)
            InspectSystem.Instance.ShowMessage($"Picked up: {displayName}");

        if (DialogueSystem.Instance != null && !string.IsNullOrWhiteSpace(pickupLine.text))
            DialogueSystem.Instance.Play(pickupLine);

        SetHighlighted(false);
        gameObject.SetActive(false);
    }
}
