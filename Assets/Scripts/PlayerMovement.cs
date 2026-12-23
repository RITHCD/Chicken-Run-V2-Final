
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float playerSpeed = 12;
    [HideInInspector] public float speedMultiplier = 1f;

    public float CurrentSpeed
    {
        get { return playerSpeed * speedMultiplier; }
    }

    public float horizontalSpeed = 10;
    public float jumpForce = 22f;
    public float gravity = 38f;

    [Header("Sound Effects")]
    public float movementSoundCooldown = 0.3f;

    private float lastMovementSoundTime = -1f;
    public AudioSource jumpAudioSource;
    public AudioClip jumpSound;
    public AudioClip moveLeftSound;
    public AudioClip moveRightSound;

    [Header("Lanes")]
    public Renderer road;
    public float roadWidth = 6f;
    public float laneDistance;

    int lane = 1;
    float centerX, startY, velocityY;

    // Properties read by other scripts (CameraFollow, ChickenAnimator, RewardManager)
    public float CurrentSpeed { get { return playerSpeed * speedMultiplier; } }
    public float CenterX { get { return centerX; } }
    public float GroundY { get { return startY; } }
    public bool IsGrounded { get; private set; } = true;
    public float VerticalVelocity { get { return velocityY; } }
    public float LateralVelocity { get; private set; }

    public event System.Action<int> OnTurn;

    void Start()
    {
        startY = transform.position.y;
        centerX = transform.position.x;

        if (road != null)
        {
            roadWidth = road.bounds.size.x;
            centerX = road.bounds.center.x;
        }

        laneDistance = roadWidth / 3f;
    }

    void Update()
    {
        // Forward movement
        transform.Translate(
            Vector3.forward * CurrentSpeed * Time.deltaTime,
            Space.World
        );

        // Left and right movement
        int previousLane = lane;

        if (Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.LeftArrow))
        {
            lane = Mathf.Max(0, lane - 1);
        }

        if (Input.GetKeyDown(KeyCode.D) ||
            Input.GetKeyDown(KeyCode.RightArrow))
        {
            lane = Mathf.Min(2, lane + 1);
        }

        if (lane != previousLane)
        {
            int direction = lane > previousLane ? 1 : -1;

            OnTurn?.Invoke(direction);

            // Play left or right sound
            if (jumpAudioSource != null &&
    Time.time - lastMovementSoundTime >= movementSoundCooldown)
{
    AudioClip movementSound =
        direction < 0 ? moveLeftSound : moveRightSound;

    if (movementSound != null)
    {
        jumpAudioSource.PlayOneShot(movementSound);
        lastMovementSoundTime = Time.time;
    }
}
        }

    void HandleJumpAndGravity()
    {
        Vector3 pos = transform.position;
        float prevX = pos.x;

        pos.x = Mathf.MoveTowards(
            pos.x,
            centerX + (lane - 1) * laneDistance,
            horizontalSpeed * Time.deltaTime
        );

        // Jump
        bool onGround = pos.y <= startY + 0.01f;

        if (onGround &&
            (Input.GetKeyDown(KeyCode.Space) ||
             Input.GetKeyDown(KeyCode.W) ||
             Input.GetKeyDown(KeyCode.UpArrow)))
        {
            Debug.Log("JUMP KEY PRESSED!");

            velocityY = jumpForce;
            IsGrounded = false;
        }

            if (jumpAudioSource != null && jumpSound != null)
            {
                jumpAudioSource.PlayOneShot(jumpSound);
                Debug.Log("JUMP SOUND PLAYING!");
            }
            else
            {
                Debug.LogWarning("Jump Audio Source or Jump Sound is missing!");
            }
        }

        // Gravity
        velocityY -= gravity * Time.deltaTime;
        pos.y += velocityY * Time.deltaTime;

        if (pos.y <= startY)
        {
            pos.y = startY;
            velocityY = 0f;
        }

        LateralVelocity = Time.deltaTime > 0f
            ? (pos.x - prevX) / Time.deltaTime
            : 0f;

        IsGrounded = pos.y <= startY + 0.01f;

        transform.position = pos;
    }

    void OnDrawGizmosSelected()
    {
        float w = roadWidth;
        float cx = transform.position.x;

        if (road != null)
        {
            w = road.bounds.size.x;
            cx = road.bounds.center.x;
        }

        float d = w / 3f;

        Gizmos.color = Color.yellow;

        for (int i = -1; i <= 1; i++)
        {
            Vector3 p = new Vector3(
                cx + i * d,
                transform.position.y,
                transform.position.z
            );

            Gizmos.DrawLine(
                p,
                p + Vector3.forward * 60f
            );
        }

        Gizmos.color = Color.red;

        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 p = new Vector3(
                cx + s * w / 2f,
                transform.position.y,
                transform.position.z
            );

            Gizmos.DrawLine(
                p,
                p + Vector3.forward * 60f
            );
        }

        float dist = width / 3f;
        float y = transform.position.y;
        float z = transform.position.z;

        // Draw the 3 lane lines in yellow
        Gizmos.color = Color.yellow;
        DrawForwardLine(cx - dist, y, z); // left lane
        DrawForwardLine(cx, y, z);        // middle lane
        DrawForwardLine(cx + dist, y, z); // right lane

        // Draw the 2 road edges in red
        Gizmos.color = Color.red;
        DrawForwardLine(cx - width / 2f, y, z); // left edge
        DrawForwardLine(cx + width / 2f, y, z); // right edge
    }

    void DrawForwardLine(float x, float y, float z)
    {
        Vector3 start = new Vector3(x, y, z);
        Vector3 end = start + Vector3.forward * 60f;
        Gizmos.DrawLine(start, end);
    }
}
