using UnityEngine;

/// <summary>
/// Subtle head bob. Put this on the Main Camera (child of CameraPivot).
/// It only offsets the camera's LOCAL position, so look and crouch are unaffected.
/// </summary>
public class HeadBob : MonoBehaviour
{
    [SerializeField] private FirstPersonController controller;

    [Header("Amount (metres)")]
    [SerializeField] private float verticalAmount = 0.025f;
    [SerializeField] private float horizontalAmount = 0.015f;

    [Header("Feel")]
    [Tooltip("Steps per metre travelled. Bob scales with speed so sprinting is faster.")]
    [SerializeField] private float stepsPerMetre = 1.2f;
    [Tooltip("How quickly the bob fades in/out when starting or stopping.")]
    [SerializeField] private float blendSpeed = 6f;
    [SerializeField] private float sprintMultiplier = 1.25f;

    /// <summary>Hook this to a settings toggle later.</summary>
    public bool BobEnabled { get; set; } = true;

    private float phase;
    private float blend;

    private void Reset()
    {
        controller = GetComponentInParent<FirstPersonController>();
    }

    private void Update()
    {
        float speed = controller.HorizontalSpeed;
        bool moving = BobEnabled && controller.IsGrounded && speed > 0.1f;

        blend = Mathf.MoveTowards(blend, moving ? 1f : 0f, blendSpeed * Time.deltaTime);

        if (moving)
            phase += speed * stepsPerMetre * Mathf.PI * Time.deltaTime;

        float intensity = blend * (controller.IsSprinting ? sprintMultiplier : 1f);

        // Vertical bob completes one cycle per step, side sway one per two steps.
        float y = Mathf.Sin(phase * 2f) * verticalAmount * intensity;
        float x = Mathf.Cos(phase) * horizontalAmount * intensity;

        transform.localPosition = new Vector3(x, y, 0f);
    }
}