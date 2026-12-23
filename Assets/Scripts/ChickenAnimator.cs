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

    // Runs once at the start: finds components, listens for lane turns, and plays the starting animation
    void Start()
    {
        movement = GetComponent<PlayerMovement>();
        if (movement != null)
            movement.OnTurn += HandleTurn; // listen for left/right lane switches

        // Auto-find the 3D chicken child if not assigned in the Inspector
        if (modelRoot == null)
            modelRoot = transform.Find("ChickenModel");

        if (modelRoot == null)
            return;

        // Support either Legacy Animation or modern Animator (Mecanim)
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

        // Start running or idling immediately on frame 1
        PlayAnimation(movement != null && movement.playerSpeed > 0.1f ? "run" : "idle", immediate: true);
    }

    // Runs every frame: picks the current animation clip and updates turn + lean rotation
    void Update()
    {
        if (movement == null || modelRoot == null)
            return;

        // Pick animation based on whether the chicken is jumping, falling, running, or idle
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

        // Turn left/right then smoothly look back forward (3 phases: turn in -> hold -> return)
        if (turnTimer >= 0f)
        {
            turnTimer += Time.deltaTime;
            float inEnd = Mathf.Max(0.001f, turnInDuration);
            float holdEnd = inEnd + Mathf.Max(0f, turnHoldDuration);
            float totalEnd = holdEnd + Mathf.Max(0.001f, turnReturnDuration);

            if (turnTimer < inEnd)
            {
                // Phase 1: quickly turn toward left (-45°) or right (+45°)
                float t = Mathf.Clamp01(turnTimer / inEnd);
                float eased = 1f - (1f - t) * (1f - t);
                currentTurnYaw = Mathf.Lerp(startTurnYaw, peakTurnYaw, eased);
            }
            else if (turnTimer < holdEnd)
            {
                // Phase 2: briefly hold the side look
                currentTurnYaw = peakTurnYaw;
            }
            else if (turnTimer < totalEnd)
            {
                // Phase 3: smoothly rotate back to facing forward (0°)
                float t = Mathf.Clamp01((turnTimer - holdEnd) / (totalEnd - holdEnd));
                float eased = Mathf.SmoothStep(0f, 1f, t);
                currentTurnYaw = Mathf.Lerp(peakTurnYaw, 0f, eased);
            }
            else
            {
                // Finished turning: reset to straight forward
                currentTurnYaw = 0f;
                turnTimer = -1f;
            }
        }

        // Subtle side lean (banking) synced with the turn and lane switch
        float targetBank = 0f;
        if (turnLookAngle > 0.01f && Mathf.Abs(currentTurnYaw) > 0.01f)
            targetBank = Mathf.Clamp(currentTurnYaw / turnLookAngle, -1f, 1f);
        else if (movement.horizontalSpeed > 0.01f)
            targetBank = Mathf.Clamp(movement.LateralVelocity / movement.horizontalSpeed, -1f, 1f);

        currentBank = Mathf.Lerp(currentBank, targetBank, bankSmooth * Time.deltaTime);

        // Apply Y-axis turn look and Z-axis side lean to the 3D chicken model
        modelRoot.localRotation = Quaternion.Euler(
            0f,
            facingYawOffset + currentTurnYaw,
            -currentBank * bankAngle
        );
    }

    // Cleans up the OnTurn event listener when the player is destroyed
    void OnDestroy()
    {
        if (movement != null)
            movement.OnTurn -= HandleTurn;
    }

    // Called by PlayerMovement when switching lanes (-1 = left, +1 = right) to start the turn animation
    void HandleTurn(int direction)
    {
        startTurnYaw = currentTurnYaw;       // blend smoothly from current angle (no snap)
        peakTurnYaw = direction * turnLookAngle;
        turnTimer = 0f;
    }

    // Configures loop mode and playback speed for a Legacy Animation clip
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

    // Plays or smoothly crossfades to the requested animation clip
    void PlayAnimation(string clipName, bool immediate)
    {
        if (clipName == currentClip)
            return; // already playing this clip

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
                return; // skip if this state does not exist in the Animator Controller

            if (immediate)
                mecanimAnimator.Play(stateHash, 0, 0f);
            else
                mecanimAnimator.CrossFade(stateHash, crossFadeDuration, 0);

            currentClip = clipName;
        }
    }

    // Picks a fallback Legacy Animation clip if the desired clip is missing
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
