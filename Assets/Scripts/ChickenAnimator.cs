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

    [Header("Turn Look Animation")]
    public float turnLookAngle = 45f;
    public float turnInDuration = 0.09f;
    public float turnHoldDuration = 0.05f;
    public float turnReturnDuration = 0.22f;

    private PlayerMovement movement;
    private Animation legacyAnim;
    private Animator mecanimAnimator;
    private string currentClip;
    private float currentBank;
    private float turnTimer = -1f;
    private float startTurnYaw;
    private float peakTurnYaw;
    private float currentTurnYaw;

    void Start()
    {
        movement = GetComponent<PlayerMovement>();
        if (movement != null)
            movement.OnTurn += HandleTurn;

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

        // Turn left/right then smoothly look back forward
        if (turnTimer >= 0f)
        {
            turnTimer += Time.deltaTime;
            float inEnd = Mathf.Max(0.001f, turnInDuration);
            float holdEnd = inEnd + Mathf.Max(0f, turnHoldDuration);
            float totalEnd = holdEnd + Mathf.Max(0.001f, turnReturnDuration);

            if (turnTimer < inEnd)
            {
                float t = Mathf.Clamp01(turnTimer / inEnd);
                float eased = 1f - (1f - t) * (1f - t); // snappy ease-out toward the side
                currentTurnYaw = Mathf.Lerp(startTurnYaw, peakTurnYaw, eased);
            }
            else if (turnTimer < holdEnd)
            {
                currentTurnYaw = peakTurnYaw;
            }
            else if (turnTimer < totalEnd)
            {
                float t = Mathf.Clamp01((turnTimer - holdEnd) / (totalEnd - holdEnd));
                float eased = Mathf.SmoothStep(0f, 1f, t); // smooth return to facing forward
                currentTurnYaw = Mathf.Lerp(peakTurnYaw, 0f, eased);
            }
            else
            {
                currentTurnYaw = 0f;
                turnTimer = -1f;
            }
        }

        // Subtle side lean synced with turn & lane switch
        float targetBank = 0f;
        if (turnLookAngle > 0.01f && Mathf.Abs(currentTurnYaw) > 0.01f)
            targetBank = Mathf.Clamp(currentTurnYaw / turnLookAngle, -1f, 1f);
        else if (movement.horizontalSpeed > 0.01f)
            targetBank = Mathf.Clamp(movement.LateralVelocity / movement.horizontalSpeed, -1f, 1f);

        currentBank = Mathf.Lerp(currentBank, targetBank, bankSmooth * Time.deltaTime);
        modelRoot.localRotation = Quaternion.Euler(
            0f,
            facingYawOffset + currentTurnYaw,
            -currentBank * bankAngle
        );
    }

    void OnDestroy()
    {
        if (movement != null)
            movement.OnTurn -= HandleTurn;
    }

    void HandleTurn(int direction)
    {
        startTurnYaw = currentTurnYaw;
        peakTurnYaw = direction * turnLookAngle;
        turnTimer = 0f;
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
