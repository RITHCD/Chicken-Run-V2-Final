using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
   
    public float playerSpeed = 12f;                       // base speed (GameManager grows it 12 -> 32)
    [HideInInspector] public float speedMultiplier = 1f;  // fox trip, mud, boost change this
    public float horizontalSpeed = 10f; // switching lane
    public float jumpForce = 22f;
    public float gravity = 38f;

    
    public Renderer road;            // drag the road object here (optional)
    public float roadWidth = 6f;     // used if no road is assigned
    public float laneDistance;       // filled automatically

    private int lane = 1;            // 0 = left, 1 = middle, 2 = right
    private float centerX;
    private float startY;
    private float velocityY;

    // Properties read by other scripts (CameraFollow, ChickenAnimator, RewardManager)
    public float CurrentSpeed { get { return playerSpeed * speedMultiplier; } }
    public float CenterX { get { return centerX; } }
    public float GroundY { get { return startY; } }
    public bool IsGrounded { get; private set; } = true;
    public float VerticalVelocity { get { return velocityY; } }
    public float LateralVelocity { get; private set; }

    // Notifies ChickenAnimator when the chicken switches lanes (-1 = left, +1 = right)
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
        MoveForward();
        CheckLaneInput();
        MoveToLane();
        HandleJumpAndGravity();
    }

    void MoveForward()
    {
        float moveZ = CurrentSpeed * Time.deltaTime;
        transform.Translate(0f, 0f, moveZ, Space.World);
    }

    void CheckLaneInput()
    {
        // Move left (A or Left Arrow)
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
        {
            if (lane > 0)
            {
                lane = lane - 1;
                NotifyTurn(-1);
            }
        }
        // Move right (D or Right Arrow)
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            if (lane < 2)
            {
                lane = lane + 1;
                NotifyTurn(1);
            }
        }
    }

    void MoveToLane()
    {
        // Find the X position of the target lane
        float targetX = centerX;
        if (lane == 0)
        {
            targetX = centerX - laneDistance; // left lane
        }
        else if (lane == 2)
        {
            targetX = centerX + laneDistance; // right lane
        }

        Vector3 pos = transform.position;
        float oldX = pos.x;

        pos.x = Mathf.MoveTowards(pos.x, targetX, horizontalSpeed * Time.deltaTime);
        transform.position = pos;

        if (Time.deltaTime > 0f)
        {
            LateralVelocity = (pos.x - oldX) / Time.deltaTime;
        }
        else
        {
            LateralVelocity = 0f;
        }
    }

    void HandleJumpAndGravity()
    {
        Vector3 pos = transform.position;

        // Jump when Space, W, or Up Arrow is pressed on the ground
        bool jumpPressed = Input.GetKeyDown(KeyCode.Space)
                        || Input.GetKeyDown(KeyCode.W)
                        || Input.GetKeyDown(KeyCode.UpArrow);

        if (IsGrounded && jumpPressed)
        {
            velocityY = jumpForce;
            IsGrounded = false;
        }

        // Apply gravity to pull the chicken down
        velocityY = velocityY - gravity * Time.deltaTime;
        pos.y = pos.y + velocityY * Time.deltaTime;

        // Land back on the ground
        if (pos.y <= startY)
        {
            pos.y = startY;
            velocityY = 0f;
            IsGrounded = true;
        }
        else
        {
            IsGrounded = false;
        }

        transform.position = pos;
    }

    void NotifyTurn(int direction)
    {
        if (OnTurn != null)
        {
            OnTurn(direction);
        }
    }

    // Draws the 3 lanes in the Scene view when Player is selected
    void OnDrawGizmosSelected()
    {
        float width = roadWidth;
        float cx = transform.position.x;

        if (road != null)
        {
            width = road.bounds.size.x;
            cx = road.bounds.center.x;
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
