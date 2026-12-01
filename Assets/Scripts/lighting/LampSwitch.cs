using UnityEngine;

/// <summary>
/// A wall switch or button. E turns a group of lamps on (or off, if any are on).
/// Leave Controlled empty to control every lamp in the house, or list the lamps of one room.
/// Needs a collider.
/// </summary>
public class LampSwitch : InteractableBase
{
    [Tooltip("Empty = all lamps in the scene.")]
    [SerializeField] private Lamp[] controlled;
    [Tooltip("Shown in the prompt, e.g. \"all lights\" or \"living room lights\".")]
    [SerializeField] private string label = "all lights";
    [SerializeField] private AudioClip switchSound;

    public override string Prompt => IsAnyOn() ? $"E: turn off {label}" : $"E: turn on {label}";

    public override void Interact(FirstPersonController player)
    {
        bool turnOn = !IsAnyOn();

        if (controlled == null || controlled.Length == 0)
        {
            Lamp.SetAll(turnOn);
        }
        else
        {
            foreach (Lamp lamp in controlled)
                if (lamp != null) lamp.SetOn(turnOn, instant: false, playSound: false);
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(switchSound, transform.position);
    }

    private bool IsAnyOn()
    {
        if (controlled == null || controlled.Length == 0) return Lamp.AnyOn;

        foreach (Lamp lamp in controlled)
            if (lamp != null && lamp.IsOn) return true;
        return false;
    }
}
