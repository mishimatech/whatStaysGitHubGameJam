using UnityEngine;
using UnityEngine.Events;

/// <summary>Test object. Logs to the console and fires a UnityEvent when used.</summary>
public class DebugInteractable : InteractableBase
{
    [SerializeField] private UnityEvent onInteract;

    public override void Interact(FirstPersonController player)
    {
        Debug.Log($"Interacted with {name}", this);
        onInteract?.Invoke();
    }
}
