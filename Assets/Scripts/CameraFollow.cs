using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target & Position")]
    public Transform target;                                // drag Player here
    public Vector3 offset = new Vector3(0f, 5f, -8f);       // behind and above the chicken

    [Header("Smooth Damping")]
    public float smooth = 10f;                              // rotation smoothing speed
    public float xSmoothTime = 0.14f;                       // smooth glide when switching lanes
    public float ySmoothTime = 0.18f;                       // gentle vertical follow when jumping
    [Range(0f, 1f)]
    public float jumpFollowFactor = 0.35f;                  // how much the camera lifts during a jump

    [Header("Look Target")]
    public float lookHeight = 1.5f;
    public float lookAheadZ = 4f;

    private PlayerMovement movement;
    private float baseY;
    private float velX;
    private float velY;
    private float smoothLookX;
    private float smoothLookY;
    private float lookVelX;
    private float lookVelY;

    void Start()
    {
        if (target == null) return;

        movement = target.GetComponent<PlayerMovement>();
        baseY = target.position.y;

        // Snap cleanly to the starting pose on frame 1 (no awkward intro swoop)
        Vector3 startPos = new Vector3(
            target.position.x + offset.x,
            baseY + offset.y,
            target.position.z + offset.z
        );
        transform.position = startPos;

        smoothLookX = target.position.x;
        smoothLookY = baseY + lookHeight;
        transform.LookAt(new Vector3(smoothLookX, smoothLookY, target.position.z + lookAheadZ));
    }

    void LateUpdate()
    {
        if (target == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float groundY = movement != null ? movement.GroundY : baseY;
        float jumpOffset = Mathf.Max(0f, target.position.y - groundY);

        // Lock Z directly to prevent forward micro-jitter; smoothly damp X (lanes) and Y (jumps)
        float targetX = target.position.x + offset.x;
        float targetY = groundY + jumpOffset * jumpFollowFactor + offset.y;
        float targetZ = target.position.z + offset.z;

        Vector3 pos = transform.position;
        pos.x = Mathf.SmoothDamp(pos.x, targetX, ref velX, xSmoothTime);
        pos.y = Mathf.SmoothDamp(pos.y, targetY, ref velY, ySmoothTime);
        pos.z = targetZ;
        transform.position = pos;

        // Smooth the look-at point and rotation so lane changes and jumps don't whip the camera
        smoothLookX = Mathf.SmoothDamp(smoothLookX, target.position.x, ref lookVelX, xSmoothTime);
        float wantedLookY = groundY + jumpOffset * (jumpFollowFactor * 0.7f) + lookHeight;
        smoothLookY = Mathf.SmoothDamp(smoothLookY, wantedLookY, ref lookVelY, ySmoothTime);

        Vector3 lookPoint = new Vector3(smoothLookX, smoothLookY, target.position.z + lookAheadZ);
        Vector3 lookDir = lookPoint - transform.position;
        if (lookDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir);
            float rotT = 1f - Mathf.Exp(-smooth * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotT);
        }
    }
}