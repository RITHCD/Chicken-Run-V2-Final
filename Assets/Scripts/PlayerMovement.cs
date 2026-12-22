using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float playerSpeed = 12;                        // base speed (GameManager grows it 12 -> 32)
    [HideInInspector] public float speedMultiplier = 1f;  // fox trip, mud, boost change this
    public float CurrentSpeed { get { return playerSpeed * speedMultiplier; } }

    public float horizontalSpeed = 10;
    public float jumpForce = 22f;
    public float gravity = 38f;

    [Header("Lanes")]
    public Renderer road;            // drag the road object here (optional)
    public float roadWidth = 6f;     // used if no road is assigned
    public float laneDistance;       // filled automatically

    int lane = 1;                    // 0 = left, 1 = middle, 2 = right
    float centerX, startY, velocityY;

    public float CenterX { get { return centerX; } }
    public float GroundY { get { return startY; } }

    public bool IsGrounded { get; private set; } = true;
    public float VerticalVelocity => velocityY;
    public float LateralVelocity { get; private set; }
    public event System.Action<int> OnTurn; // -1 = left, +1 = right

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
        transform.Translate(Vector3.forward * CurrentSpeed * Time.deltaTime, Space.World);

        int previousLane = lane;
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) lane = Mathf.Max(0, lane - 1);
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) lane = Mathf.Min(2, lane + 1);
        if (lane != previousLane)
            OnTurn?.Invoke(lane > previousLane ? 1 : -1);

        Vector3 pos = transform.position;
        float prevX = pos.x;
        pos.x = Mathf.MoveTowards(pos.x, centerX + (lane - 1) * laneDistance, horizontalSpeed * Time.deltaTime);

        bool onGround = pos.y <= startY + 0.01f;
        if (onGround && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)))
            velocityY = jumpForce;

        velocityY -= gravity * Time.deltaTime;
        pos.y += velocityY * Time.deltaTime;
        if (pos.y <= startY) { pos.y = startY; velocityY = 0f; }

        LateralVelocity = Time.deltaTime > 0f ? (pos.x - prevX) / Time.deltaTime : 0f;
        IsGrounded = pos.y <= startY + 0.01f;

        transform.position = pos;
    }

    // Draws the 3 lanes in the Scene view when Player is selected
    void OnDrawGizmosSelected()
    {
        float w = roadWidth, cx = transform.position.x;
        if (road != null) { w = road.bounds.size.x; cx = road.bounds.center.x; }
        float d = w / 3f;
        Gizmos.color = Color.yellow;
        for (int i = -1; i <= 1; i++)
        {
            Vector3 p = new Vector3(cx + i * d, transform.position.y, transform.position.z);
            Gizmos.DrawLine(p, p + Vector3.forward * 60f);
        }
        Gizmos.color = Color.red;   // road edges
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 p = new Vector3(cx + s * w / 2f, transform.position.y, transform.position.z);
            Gizmos.DrawLine(p, p + Vector3.forward * 60f);
        }
    }
}