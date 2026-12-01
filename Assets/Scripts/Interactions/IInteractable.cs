public interface IInteractable
{
    /// <summary>Text shown on the HUD, e.g. "E: pick up".</summary>
    string Prompt { get; }

    /// <summary>If false the object is ignored by the Interactor.</summary>
    bool CanInteract { get; }

    void Interact(FirstPersonController player);

    /// <summary>Called by the Interactor when the crosshair enters/leaves the object.</summary>
    void SetHighlighted(bool highlighted);
}
