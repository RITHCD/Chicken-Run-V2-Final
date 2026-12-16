using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class ChickenAnimator : MonoBehaviour
{
    [Header("Model")]
    public Transform modelRoot;
    public float facingYawOffset = 0f;

    [Header("Animation")]
    public float runAnimSpeed = 1.5f;
    public float crossFadeDuration = 0.12f;

    [Header("Lane Banking")]
    public float bankAngle = 15f;
    public float yawAngle = 10f;
    public float bankSmooth = 12f;

    private PlayerMovement movement;
    private Animation legacyAnim;
    private Animator mecanimAnimator;
    private string currentClip;
    private float currentBank;

    void Start()
    {
        movement = GetComponent<PlayerMovement>();

        if (modelRoot == null)
            modelRoot = transform.Find("ChickenModel");

        if (modelRoot == null)
            return;

        legacyAnim = modelRoot.GetComponentInChildren<Animation>(true);
        mecanimAnimator = modelRoot.GetComponentInChildren<Animator>(true);

        if (legacyAnim != null)
        {
            ConfigureLegacyClip("run", WrapMode.Loop, runAnimSpeed);
            ConfigureLegacyClip("walk", WrapMode.Loop, 1.2f);
            ConfigureLegacyClip("idle", WrapMode.Loop, 1f);
            ConfigureLegacyClip("fall", WrapMode.Loop, 1f);
            ConfigureLegacyClip("jump", WrapMode.ClampForever, 1f);
        }

        PlayAnimation(movement != null && movement.playerSpeed > 0.1f ? "run" : "idle", immediate: true);
    }

    void Update()
    {
        if (movement == null || modelRoot == null)
            return;

        string targetClip;
        if (!movement.IsGrounded)
        {
            targetClip = movement.VerticalVelocity > 0.25f ? "jump" : "fall";
        }
        else if (movement.playerSpeed > 0.1f)
        {
            targetClip = "run";
        }
        else
        {
            targetClip = "idle";
        }

        PlayAnimation(targetClip, immediate: false);

        // Subtle lean & turn when switching lanes
        float targetBank = 0f;
        if (movement.horizontalSpeed > 0.01f)
            targetBank = Mathf.Clamp(movement.LateralVelocity / movement.horizontalSpeed, -1f, 1f);

        currentBank = Mathf.Lerp(currentBank, targetBank, bankSmooth * Time.deltaTime);
        modelRoot.localRotation = Quaternion.Euler(
            0f,
            facingYawOffset + currentBank * yawAngle,
            -currentBank * bankAngle
        );
    }

    void ConfigureLegacyClip(string clipName, WrapMode wrapMode, float speed)
    {
        if (legacyAnim == null)
            return;

        AnimationState state = legacyAnim[clipName];
        if (state == null)
            return;

        state.wrapMode = wrapMode;
        state.speed = speed;
    }

    void PlayAnimation(string clipName, bool immediate)
    {
        if (clipName == currentClip)
            return;

        if (legacyAnim != null)
        {
            string resolved = ResolveLegacyClip(clipName);
            if (string.IsNullOrEmpty(resolved) || resolved == currentClip)
                return;

            if (resolved == "run" && legacyAnim[resolved] != null)
                legacyAnim[resolved].speed = runAnimSpeed;

            if (immediate)
                legacyAnim.Play(resolved);
            else
                legacyAnim.CrossFade(resolved, crossFadeDuration);

            currentClip = resolved;
        }
        else if (mecanimAnimator != null && mecanimAnimator.runtimeAnimatorController != null)
        {
            int stateHash = Animator.StringToHash(clipName);
            if (!mecanimAnimator.HasState(0, stateHash))
                return;

            if (immediate)
                mecanimAnimator.Play(stateHash, 0, 0f);
            else
                mecanimAnimator.CrossFade(stateHash, crossFadeDuration, 0);

            currentClip = clipName;
        }
    }

    string ResolveLegacyClip(string desired)
    {
        if (legacyAnim.GetClip(desired) != null)
            return desired;

        if (desired == "fall" && legacyAnim.GetClip("jump") != null)
            return "jump";

        if (legacyAnim.GetClip("run") != null)
            return "run";

        if (legacyAnim.GetClip("idle") != null)
            return "idle";

        return null;
    }
}
