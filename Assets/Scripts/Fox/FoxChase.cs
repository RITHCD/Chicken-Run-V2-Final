using UnityEngine;
using UnityEngine.SceneManagement;

public class FoxChase : MonoBehaviour
{
    public Transform player;           // drag Player
    public PlayerMovement movement;    // drag Player again
    public GameObject fox;             // the fox object (starts hidden)

    public float distanceBehind = 4f;  // how close the fox runs behind the chicken
    public float catchDistance = 1.2f; // how close the fox lunges to the chicken's spot when catching it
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
    Animator foxAnimator;
    GameObject chickenModel;
    bool attackPlayed;

    void Start()
    {
        foxY = fox.transform.position.y;           // fox keeps the height you placed it at
        foxAnimator = fox.GetComponentInChildren<Animator>(true);
        if (player != null)
        {
            Transform model = player.Find("ChickenModel");
            if (model != null) chickenModel = model.gameObject;
        }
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
            attackPlayed = false;
            if (movement != null) movement.enabled = false;   // chicken stops
            restartTimer = catchDelay;
        }
        else
        {
            // first hit: trip and the fox appears
            state = State.Chasing;
            attackPlayed = false;
            timer = recoverTime;
            foxX = player.position.x;
            foxZ = player.position.z - startBehind;
            fox.transform.rotation = Quaternion.identity;
            fox.SetActive(true);
            if (foxAnimator != null) foxAnimator.Play("Fox_Run_InPlace", 0, 0f);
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
                float catchZ = player.position.z - catchDistance;
                foxZ = Mathf.MoveTowards(foxZ, catchZ, 30f * dt);

                // Pounce/attack once the fox reaches the chicken and hide the chicken so meshes never overlap
                if (!attackPlayed && Mathf.Abs(foxZ - catchZ) < 0.5f)
                {
                    attackPlayed = true;
                    if (chickenModel != null) chickenModel.SetActive(false);
                    if (foxAnimator != null) foxAnimator.CrossFade("Fox_Attack_Paws", 0.08f);
                }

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
        float smoothTime = state == State.Caught ? 0.08f : 0.15f;
        foxX = Mathf.SmoothDamp(foxX, player.position.x, ref velX, smoothTime);   // fox follows the lane
        fox.transform.position = new Vector3(foxX, foxY, foxZ);

        // Aim the fox cleanly at the chicken when catching it
        if (state == State.Caught)
        {
            Vector3 lookDir = new Vector3(player.position.x - foxX, 0f, player.position.z - foxZ);
            if (lookDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                fox.transform.rotation = Quaternion.Slerp(fox.transform.rotation, targetRot, 12f * Time.deltaTime);
            }
        }
        else
        {
            fox.transform.rotation = Quaternion.Slerp(fox.transform.rotation, Quaternion.identity, 10f * Time.deltaTime);
        }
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