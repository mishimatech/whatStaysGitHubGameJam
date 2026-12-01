using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Opening of the game. The player starts at the van with a black screen (thinking), then opens
/// their eyes slowly, blinks once, opens them fully, and turns their head from the van to the house.
/// The eyelids and black screen are created at runtime, so no UI setup is needed.
///
/// Put this on an empty GameObject in the house scene. Create an empty "StartPoint" at the van:
/// its position is where the player stands, and its rotation (blue arrow) is where they end up looking.
/// </summary>
public class IntroSequence : MonoBehaviour
{
    public static bool IsRunning { get; private set; }

    [Header("References")]
    [SerializeField] private FirstPersonController player;
    [Tooltip("Where the player stands at the van. Its forward direction should face the house.")]
    [SerializeField] private Transform startPoint;
    [Tooltip("Optional. A global Volume with Depth of Field (Gaussian) so the world starts blurry and sharpens.")]
    [SerializeField] private Volume blurVolume;
    [Tooltip("Objects to hide during the intro, e.g. the crosshair.")]
    [SerializeField] private GameObject[] hideDuringIntro;

    [Header("Testing")]
    [Tooltip("Tick to skip the intro while you work on other things.")]
    [SerializeField] private bool skipIntro = false;
    [Tooltip("Space or Enter skips the intro.")]
    [SerializeField] private bool allowSkip = true;

    [Header("Timing (seconds)")]
    [Tooltip("Black screen before the eyes start to open.")]
    [SerializeField] private float blackHold = 2.2f;
    [Range(0f, 1f)] [SerializeField] private float firstOpenAmount = 0.25f;
    [SerializeField] private float firstOpenTime = 1.6f;
    [SerializeField] private float partialHold = 0.5f;
    [SerializeField] private float blinkCloseTime = 0.25f;
    [SerializeField] private float closedHold = 0.35f;
    [SerializeField] private float finalOpenTime = 3.0f;

    [Header("Head turn (van to house)")]
    [Tooltip("Degrees to the side the player is facing at the start. Use a negative number to start on the other side.")]
    [SerializeField] private float startYawOffset = 50f;
    [Tooltip("Degrees looking down at the start.")]
    [SerializeField] private float startPitchOffset = 15f;
    [SerializeField] private float lookDelay = 0.8f;
    [SerializeField] private float lookTime = 3.5f;

    [Header("Thoughts")]
    [SerializeField] private float thoughtDelay = 0.5f;
    [SerializeField] private DialogueLine thoughtLine = new DialogueLine
    {
        id = "intro_thought",
        text = "It's just a house. It's just a house.",
        priority = 1
    };
    [SerializeField] private DialogueLine openLine = new DialogueLine
    {
        id = "intro_open",
        text = "Let's get this over with.",
        priority = 1
    };

    // Runtime UI
    private GameObject canvasObject;
    private RectTransform topLid;
    private RectTransform bottomLid;
    private Image fullBlack;
    private Texture2D lidTexture;
    private Sprite lidSprite;

    private bool skip;
    private float startTime;

    private void Start()
    {
        if (skipIntro)
        {
            enabled = false;
            return;
        }
        if (player == null) player = FindAnyObjectByType<FirstPersonController>();
        if (player == null)
        {
            Debug.LogWarning("IntroSequence: no FirstPersonController found.", this);
            enabled = false;
            return;
        }
        StartCoroutine(Run());
    }

    private void OnDestroy()
    {
        IsRunning = false;
        if (canvasObject != null) Destroy(canvasObject);
        if (lidSprite != null) Destroy(lidSprite);
        if (lidTexture != null) Destroy(lidTexture);
    }

    private void Update()
    {
        if (!IsRunning || !allowSkip || skip) return;
        if (Time.time - startTime < 0.8f) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            skip = true;
    }

    // -------------------------------------------------------------- SEQUENCE
    private IEnumerator Run()
    {
        IsRunning = true;
        startTime = Time.time;

        BuildEyelids();
        SetEyes(0f);

        player.InputLocked = true;
        foreach (GameObject go in hideDuringIntro) if (go != null) go.SetActive(false);

        // Place the player at the van, looking to the side and down.
        Vector3 pos = startPoint != null ? startPoint.position : player.transform.position;
        float finalYaw = startPoint != null ? startPoint.eulerAngles.y : player.transform.eulerAngles.y;
        float finalPitch = startPoint != null ? Mathf.DeltaAngle(0f, startPoint.eulerAngles.x) : 0f;
        float startYaw = finalYaw + startYawOffset;
        float startPitch = finalPitch + startPitchOffset;
        player.Teleport(pos, startYaw, startPitch);

        // Black screen: thinking.
        yield return Wait(thoughtDelay);
        Say(thoughtLine);
        yield return Wait(Mathf.Max(0f, blackHold - thoughtDelay));

        // Eyes open a little (blurry), blink, then open fully.
        yield return Animate(0f, firstOpenAmount, firstOpenTime);
        yield return Wait(partialHold);
        yield return Animate(firstOpenAmount, 0f, blinkCloseTime);
        yield return Wait(closedHold);

        Coroutine turn = StartCoroutine(Turn(startYaw, startPitch, finalYaw, finalPitch));
        yield return Animate(0f, 1f, finalOpenTime);
        yield return turn;

        Say(openLine);
        Finish(finalYaw, finalPitch);
    }

    private void Finish(float finalYaw, float finalPitch)
    {
        player.SetLook(finalYaw, finalPitch);
        SetEyes(1f);
        if (blurVolume != null) blurVolume.weight = 0f;

        foreach (GameObject go in hideDuringIntro) if (go != null) go.SetActive(true);
        if (canvasObject != null) canvasObject.SetActive(false);

        player.InputLocked = false;
        IsRunning = false;
    }

    private IEnumerator Turn(float fromYaw, float fromPitch, float toYaw, float toPitch)
    {
        yield return Wait(lookDelay);

        float t = 0f;
        while (t < 1f && !skip)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, lookTime);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            player.SetLook(Mathf.LerpAngle(fromYaw, toYaw, k), Mathf.Lerp(fromPitch, toPitch, k));
            yield return null;
        }
        player.SetLook(toYaw, toPitch);
    }

    private IEnumerator Animate(float from, float to, float duration)
    {
        float t = 0f;
        while (t < 1f && !skip)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            SetEyes(Mathf.SmoothStep(from, to, Mathf.Clamp01(t)));
            yield return null;
        }
        SetEyes(to);
    }

    private IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds && !skip)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    private void Say(DialogueLine line)
    {
        if (skip || line == null || string.IsNullOrWhiteSpace(line.text)) return;
        if (DialogueSystem.Instance != null) DialogueSystem.Instance.Play(line, interrupt: true);
    }

    // ---------------------------------------------------------------- EYELIDS
    /// <summary>0 = eyes closed (all black), 1 = eyes fully open.</summary>
    private void SetEyes(float open)
    {
        open = Mathf.Clamp01(open);

        if (topLid != null)
        {
            topLid.anchorMin = new Vector2(0f, Mathf.Lerp(0.5f, 1f, open));
            topLid.anchorMax = Vector2.one;
        }
        if (bottomLid != null)
        {
            bottomLid.anchorMin = Vector2.zero;
            bottomLid.anchorMax = new Vector2(1f, Mathf.Lerp(0.5f, 0f, open));
        }

        // A solid black layer hides the seam where the soft lid edges meet. It fades out
        // as soon as the eyes begin to open, leaving a thin slit of light.
        if (fullBlack != null)
            fullBlack.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, open / 0.04f));

        if (blurVolume != null)
            blurVolume.weight = 1f - Mathf.SmoothStep(0f, 1f, open);
    }

    private void BuildEyelids()
    {
        // Below the main canvas (order 0) so subtitles stay visible on top of the black.
        canvasObject = new GameObject("IntroCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10;

        MakeLidSprite();

        fullBlack = NewImage("FullBlack", null, Color.black, false);
        topLid = NewImage("TopLid", lidSprite, Color.black, false).rectTransform;
        bottomLid = NewImage("BottomLid", lidSprite, Color.black, true).rectTransform;
    }

    private Image NewImage(string name, Sprite sprite, Color color, bool flipY)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvasObject.transform, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        if (flipY) rt.localScale = new Vector3(1f, -1f, 1f);

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>A black gradient: transparent at the bottom edge, solid toward the top. Makes a soft eyelid edge.</summary>
    private void MakeLidSprite()
    {
        const int h = 128;
        lidTexture = new Texture2D(2, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int y = 0; y < h; y++)
        {
            float t = y / (float)(h - 1);
            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.4f));
            for (int x = 0; x < 2; x++) lidTexture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
        }
        lidTexture.Apply();

        lidSprite = Sprite.Create(lidTexture, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
    }
}
