using UnityEngine;
using UnityEngine.SceneManagement;

public class FoxChase : MonoBehaviour
{
    public Transform player;           // drag Player
    public PlayerMovement movement;    // drag Player again
    public GameObject fox;             // the fox object (starts hidden)

    public float distanceBehind = 4f;  // how close the fox runs behind the chicken
    public float startBehind = 25f;    // where the fox appears at the first hit
    public float closeInSpeed = 30f;   // how fast the fox catches up
    public float recoverTime = 10f;    // safe seconds before the fox leaves
    public float leaveDistance = 35f;  // fox disappears when this far behind
    public float leaveSpeed = 12f;     // how slow the fox runs while leaving
    public float slowFactor = 0.5f;    // chicken speed after a trip
    public float slowDuration = 1f;
    public float hitCooldown = 1f;     // ignore extra hits right after one
    public float catchDelay = 1.5f;    // time before Game Over after the catch
    public bool testKey = false;       // press F to simulate an obstacle hit (testing only)
    public bool startChasing = false;  // testing only: fox chases from the start

    enum State { Hidden, Chasing, Leaving, Caught }
    State state = State.Hidden;

    float foxX, foxY, foxZ, velX;
    float timer, slowTimer, lastHit = -99f, restartTimer;

    void Start()
    {
        foxY = fox.transform.position.y;           // fox keeps the height you placed it at
        fox.SetActive(false);
        if (startChasing) PlayerHit();
    }

    // Called by PlayerPickup when the chicken hits an obstacle
    public void PlayerHit()
    {
        if (state == State.Caught) return;
        if (Time.time < lastHit + hitCooldown) return;
        lastHit = Time.time;

        bool foxNear = state == State.Chasing ||
                       (state == State.Leaving && player.position.z - foxZ < 15f);

        if (foxNear)
        {
            // second hit: the fox catches the chicken
            state = State.Caught;
            if (movement != null) movement.enabled = false;   // chicken stops
            restartTimer = catchDelay;
        }
        else
        {
            // first hit: trip and the fox appears
            state = State.Chasing;
            timer = recoverTime;
            foxX = player.position.x;
            foxZ = player.position.z - startBehind;
            fox.SetActive(true);
            Place();

            if (movement != null)
            {
                movement.speedMultiplier = slowFactor;
                slowTimer = slowDuration;
            }
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (testKey && Input.GetKeyDown(KeyCode.F)) PlayerHit();

        // chicken gets its speed back after the trip
        if (slowTimer > 0f)
        {
            slowTimer -= dt;
            if (slowTimer <= 0f && movement != null && state != State.Caught)
                movement.speedMultiplier = 1f;
        }

        switch (state)
        {
            case State.Chasing:
                timer -= dt;
                foxZ = Mathf.MoveTowards(foxZ, player.position.z - distanceBehind, closeInSpeed * dt);
                if (timer <= 0f) state = State.Leaving;
                break;

            case State.Leaving:
                // fox runs slower than the chicken, so it drops behind
                float chickenSpeed = movement != null ? movement.playerSpeed : 12f;
                foxZ += (chickenSpeed - leaveSpeed) * dt;
                if (player.position.z - foxZ > leaveDistance)
                {
                    state = State.Hidden;
                    fox.SetActive(false);
                }
                break;

            case State.Caught:
                foxZ = Mathf.MoveTowards(foxZ, player.position.z, 40f * dt);
                restartTimer -= dt;
                if (restartTimer <= 0f)
                {
                    if (GameManager.Instance != null) GameManager.Instance.GameOver();
                    else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
                break;
        }

        if (state != State.Hidden) Place();
    }

    void Place()
    {
        foxX = Mathf.SmoothDamp(foxX, player.position.x, ref velX, 0.15f);   // fox follows the lane
        fox.transform.position = new Vector3(foxX, foxY, foxZ);
    }

    void OnGUI()
    {
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
        s.normal.textColor = Color.red;
        Rect r = new Rect(0, 20, Screen.width, 50);

        if (state == State.Chasing) GUI.Label(r, "FOX! Stay safe for " + Mathf.CeilToInt(timer) + "s", s);
        else if (state == State.Caught) GUI.Label(r, "The fox caught you!", s);
    }
}