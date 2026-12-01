using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Scales a button up while the mouse is over it (or it is selected with the keyboard),
/// so it is clear which button you are on. Only one button is highlighted at a time.
/// Normally added automatically by MenuButtonHoverInstaller.
/// </summary>
[RequireComponent(typeof(Button))]
public class MenuButtonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private float hoverScale = 1.12f;
    [Tooltip("Higher = snappier.")]
    [SerializeField] private float speed = 14f;

    [Header("Optional sound")]
    [SerializeField] private AudioClip hoverSound;
    [Range(0f, 1f)] [SerializeField] private float soundVolume = 0.5f;

    private Button button;
    private Vector3 baseScale = Vector3.one;
    private bool scaleCaptured;
    private bool highlighted;
    private int lastPointerFrame = -1;

    public void Configure(float scale, float lerpSpeed, AudioClip sound, float volume)
    {
        hoverScale = scale;
        speed = lerpSpeed;
        if (sound != null) hoverSound = sound;
        soundVolume = volume;
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        CaptureScale();
    }

    private void CaptureScale()
    {
        if (scaleCaptured) return;
        baseScale = transform.localScale;
        scaleCaptured = true;
    }

    private void OnEnable()
    {
        CaptureScale();
        highlighted = false;
        transform.localScale = baseScale;
    }

    private void OnDisable()
    {
        highlighted = false;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        Vector3 target = (highlighted && button.interactable) ? baseScale * hoverScale : baseScale;

        // Frame-rate independent smoothing; unscaled so it still works if time is paused.
        float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, target, t);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable) return;

        highlighted = true;
        lastPointerFrame = Time.frameCount;
        PlayHover();

        // Selecting the hovered button clears the previous one (no two buttons look active).
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        highlighted = false;
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnSelect(BaseEventData eventData)
    {
        highlighted = true;
        // Keyboard navigation: play the sound too, but not twice for a mouse hover.
        if (Time.frameCount != lastPointerFrame) PlayHover();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        highlighted = false;
    }

    private void PlayHover()
    {
        if (hoverSound == null) return;
        Vector3 pos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        AudioSource.PlayClipAtPoint(hoverSound, pos, soundVolume);
    }
}
