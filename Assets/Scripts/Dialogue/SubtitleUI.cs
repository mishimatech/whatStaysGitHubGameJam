using TMPro;
using UnityEngine;

/// <summary>
/// Put this on the subtitle panel (needs a CanvasGroup). Fades in and out.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class SubtitleUI : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private float fadeSpeed = 6f;

    private CanvasGroup group;
    private float targetAlpha;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
    }

    public void Show(string line)
    {
        if (text != null) text.text = line;
        targetAlpha = 1f;
    }

    public void Hide()
    {
        targetAlpha = 0f;
    }

    private void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
    }
}
