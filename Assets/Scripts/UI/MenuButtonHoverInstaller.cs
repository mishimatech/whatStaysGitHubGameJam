using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put this on UI_MainMenu (or any parent). On start it adds MenuButtonHover to every
/// Button below it, including ones on hidden panels (credits, settings), so you do not
/// have to add the effect to each button by hand.
/// </summary>
public class MenuButtonHoverInstaller : MonoBehaviour
{
    [SerializeField] private float hoverScale = 1.12f;
    [SerializeField] private float speed = 14f;
    [SerializeField] private AudioClip hoverSound;
    [Range(0f, 1f)] [SerializeField] private float soundVolume = 0.5f;

    private void Awake()
    {
        foreach (Button b in GetComponentsInChildren<Button>(true))
        {
            MenuButtonHover hover = b.GetComponent<MenuButtonHover>();
            if (hover == null) hover = b.gameObject.AddComponent<MenuButtonHover>();
            hover.Configure(hoverScale, speed, hoverSound, soundVolume);
        }
    }
}
