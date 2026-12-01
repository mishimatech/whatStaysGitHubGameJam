using UnityEngine;

/// <summary>
/// Base class for anything the player can look at and press E on.
/// Highlight is a simple colour tint for now. It will be replaced by the
/// outline Renderer Feature when the shader/outline system is built.
/// </summary>
public abstract class InteractableBase : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "E: interact";
    [Tooltip("Leave empty to use all child renderers.")]
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private Color highlightColor = new Color(1f, 0.85f, 0.5f);
    [Range(0f, 1f)]
    [SerializeField] private float highlightStrength = 0.35f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private MaterialPropertyBlock block;

    public virtual string Prompt => prompt;
    public virtual bool CanInteract => true;

    public abstract void Interact(FirstPersonController player);

    protected virtual void Awake()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    public virtual void SetHighlighted(bool highlighted)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;

            if (!highlighted)
            {
                r.SetPropertyBlock(null);
                continue;
            }

            Color original = r.sharedMaterial != null && r.sharedMaterial.HasProperty(BaseColorId)
                ? r.sharedMaterial.GetColor(BaseColorId)
                : Color.white;

            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, Color.Lerp(original, highlightColor, highlightStrength));
            r.SetPropertyBlock(block);
        }
    }
}
