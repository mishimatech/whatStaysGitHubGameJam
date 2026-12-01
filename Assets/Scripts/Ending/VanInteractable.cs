using UnityEngine;

/// <summary>
/// Put this on the moving van (it needs a collider). E opens the "Are you done?" prompt.
/// </summary>
public class VanInteractable : InteractableBase
{
    [SerializeField] private VanConfirmUI confirmUI;

    public override string Prompt => "E: load the van";

    public override bool CanInteract =>
        !PauseMenu.IsPaused
        && !VanConfirmUI.IsOpen
        && !EndingController.IsRunning
        && (InspectSystem.Instance == null || InspectSystem.Instance.State == InspectState.Idle);

    protected override void Awake()
    {
        base.Awake();
        if (confirmUI == null) confirmUI = FindAnyObjectByType<VanConfirmUI>();
    }

    public override void Interact(FirstPersonController player)
    {
        if (confirmUI == null)
        {
            Debug.LogWarning("VanInteractable: no VanConfirmUI in the scene. Run Tools > UI > Build Ending UI.", this);
            return;
        }
        confirmUI.Show();
    }
}
