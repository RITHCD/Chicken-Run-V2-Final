
using UnityEngine;

public class FoxChase : MonoBehaviour
{
    public Transform player;
    public PlayerMovement movement;
    public GameObject fox;

    [Header("Fox Animation")]
    public Animator foxAnimator;

    [Header("Fox Settings")]
    public float distanceBehind = 4f;
    public float startBehind = 25f;
    public float closeInSpeed = 30f;
    public float recoverTime = 10f;
    public float leaveDistance = 35f;
    public float leaveSpeed = 12f;

    [Header("Player Settings")]
    public float slowFactor = 0.5f;
    public float slowDuration = 1f;
    public float hitCooldown = 1f;

    [Header("Game Settings")]
    public float catchDelay = 1.5f;
    public bool testKey = true;
    public bool startChasing = false;

    [Header("Sound")]
    public float barkInterval = 2.5f;

    private float barkTimer;

    enum State
    {
        Hidden,
        Chasing,
        Leaving,
        Caught,
        Finished
    }

    State state = State.Hidden;

    float foxX, foxY, foxZ, velX;
    float timer, slowTimer, lastHit = -99f, restartTimer;
    float originalSpeed;

    void Start()
    {
        foxY = fox.transform.position.y;

        if (movement != null)
            originalSpeed = movement.playerSpeed;

        // Automatically find fox Animator
        if (foxAnimator == null)
            foxAnimator = fox.GetComponentInChildren<Animator>();

        fox.SetActive(false);

        if (startChasing)
            BeginChase();
    }

    // Called when player clicks Play
    public void BeginChase()
    {
        if (state != State.Hidden)
            return;

        state = State.Chasing;
        timer = recoverTime;

        foxX = player.position.x;
        foxZ = player.position.z - startBehind;

        fox.SetActive(true);

        Place();
        Bark();
    }

    // Called when chicken hits an obstacle
    public void PlayerHit()
    {
        if (state == State.Caught || state == State.Finished)
            return;

        if (Time.time < lastHit + hitCooldown)
            return;

        lastHit = Time.time;

        bool foxNear = state == State.Chasing ||
                       (state == State.Leaving &&
                       player.position.z - foxZ < 15f);

        if (foxNear)
        {
            // Fox catches the chicken
            state = State.Caught;

            Bark();

            if (movement != null)
                movement.enabled = false;

            restartTimer = catchDelay;
        }
        else
        {
            // Fox appears and starts chasing
            state = State.Chasing;
            timer = recoverTime;

            foxX = player.position.x;
            foxZ = player.position.z - startBehind;

            fox.SetActive(true);

            // Play fox running animation
            if (foxAnimator != null)
            {
                foxAnimator.Play("Fox_Run_InPlace", 0, 0f);
            }

            Place();
            Bark();

            // Slow down chicken temporarily
            if (movement != null)
            {
                movement.playerSpeed = originalSpeed * slowFactor;
                slowTimer = slowDuration;
            }
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // Press F to test obstacle hit
        if (testKey && Input.GetKeyDown(KeyCode.F))
            PlayerHit();

        // Restore chicken speed
        if (slowTimer > 0f)
        {
            slowTimer -= dt;

            if (slowTimer <= 0f &&
                movement != null &&
                state != State.Caught)
            {
                movement.playerSpeed = originalSpeed;
            }
        }

        switch (state)
        {
            case State.Chasing:

                timer -= dt;

                // Fox barking interval
                barkTimer -= dt;

                if (barkTimer <= 0f)
                    Bark();

                // Fox follows chicken
                foxZ = Mathf.MoveTowards(
                    foxZ,
                    player.position.z - distanceBehind,
                    closeInSpeed * dt
                );

                if (timer <= 0f)
                    state = State.Leaving;

                break;

            case State.Leaving:

                foxZ += (originalSpeed - leaveSpeed) * dt;

                if (player.position.z - foxZ > leaveDistance)
                {
                    state = State.Hidden;
                    fox.SetActive(false);
                }

                break;

            case State.Caught:

                // Fox approaches chicken
                foxZ = Mathf.MoveTowards(
                    foxZ,
                    player.position.z,
                    40f * dt
                );

                restartTimer -= dt;

                // Show Game Over
                if (restartTimer <= 0f)
                {
                    state = State.Finished;

                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.GameOver();
                    }
                    else
                    {
                        Debug.LogError(
                            "GameManager.Instance is missing!"
                        );
                    }
                }

                break;
        }

        if (state != State.Hidden)
            Place();
    }

    void Bark()
    {
        barkTimer = barkInterval;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayFoxBark();
    }

    void Place()
    {
        foxX = Mathf.SmoothDamp(
            foxX,
            player.position.x,
            ref velX,
            0.15f
        );

        fox.transform.position = new Vector3(
            foxX,
            foxY,
            foxZ
        );
    }

    void OnGUI()
    {
        // Hide fox text while paused
        if (Time.timeScale == 0f)
            return;

        GUIStyle s = new GUIStyle(GUI.skin.label)
        {
            fontSize = 32,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };

        s.normal.textColor = Color.red;

        Rect r = new Rect(0, 20, Screen.width, 50);

        if (state == State.Chasing)
        {
            GUI.Label(
                r,
                "FOX! Stay safe for " +
                Mathf.CeilToInt(timer) + "s",
                s
            );
        }
        else if (state == State.Caught)
        {
            GUI.Label(r, "The fox caught you!", s);
        }
    }
}
