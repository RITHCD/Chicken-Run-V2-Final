using UnityEngine;

public class FoxChase : MonoBehaviour
{
    public Transform player;
    public PlayerMovement movement;
    public GameObject fox;

    [Header("Fox Settings")]
    public float distanceBehind = 4f;
    public float catchDistance = 1.2f;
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
    public int oneHitFromLevel = 99;  // 99 = never: always two hits
    ObstacleSpawner spawner;
    public bool testKey = false;
    public bool startChasing = false;

    [Header("Sound")]
    public float barkInterval = 2.5f;   // seconds between barks while chasing
    float barkTimer;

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
    Animator foxAnimator;
    GameObject chickenModel;
    bool attackPlayed;
    bool startRun;                    // the chase at the start is not a hit

    void Start()
    {
        foxY = fox.transform.position.y;
        spawner = FindFirstObjectByType<ObstacleSpawner>();
        foxAnimator = fox.GetComponentInChildren<Animator>(true);

        if (player != null)
        {
            Transform model = player.Find("ChickenModel");
            if (model != null) chickenModel = model.gameObject;
        }

        fox.SetActive(false);

        if (startChasing)
            BeginChase();
    }

    // Called when the player clicks Play
    public void BeginChase()
    {
        if (state != State.Hidden)
            return;

        startRun = true;
        state = State.Chasing;
        attackPlayed = false;
        timer = recoverTime;

        foxX = player.position.x;
        foxZ = player.position.z - startBehind;

        fox.SetActive(true);
        if (foxAnimator != null) foxAnimator.Play("Fox_Run_InPlace", 0, 0f);
        Place();
        Bark();
    }

    // Called when the chicken hits an obstacle
    public void PlayerHit()
    {
        if (state == State.Caught || state == State.Finished)
            return;

        if (Time.time < lastHit + hitCooldown)
            return;

        lastHit = Time.time;

        bool foxNear = !startRun && (state == State.Chasing ||
                       (state == State.Leaving &&
                       player.position.z - foxZ < 15f));
        startRun = false;

        bool oneHit = spawner != null && spawner.CurrentLevel >= oneHitFromLevel;

        if (foxNear || oneHit)
        {
            // bring the fox in if it was not already close
            if (!foxNear)
            {
                foxX = player.position.x;
                foxZ = player.position.z - 10f;
                fox.SetActive(true);
                Place();
            }

            // Fox catches the chicken
            state = State.Caught;
            attackPlayed = false;
            Bark();

            if (movement != null)
                movement.enabled = false;

            restartTimer = catchDelay;
        }
        else
        {
            // First obstacle hit: fox appears and chases
            state = State.Chasing;
            attackPlayed = false;
            timer = recoverTime;

            foxX = player.position.x;
            foxZ = player.position.z - startBehind;

            fox.SetActive(true);
            if (foxAnimator != null) foxAnimator.Play("Fox_Run_InPlace", 0, 0f);
            Place();
            Bark();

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

        // Press F to test obstacle hit
        if (testKey && Input.GetKeyDown(KeyCode.F))
            PlayerHit();

        // Restore chicken speed after slowing down
        if (slowTimer > 0f)
        {
            slowTimer -= dt;

            if (slowTimer <= 0f &&
                movement != null &&
                state != State.Caught)
            {
                movement.speedMultiplier = 1f;
            }
        }

        switch (state)
        {
            case State.Chasing:

                timer -= dt;

                barkTimer -= dt;
                if (barkTimer <= 0f)
                    Bark();

                // fox always runs faster than the chicken, so it can catch up
                float chickenNow = movement != null ? movement.CurrentSpeed : 12f;
                float catchUpSpeed = Mathf.Max(closeInSpeed, chickenNow + 20f);

                foxZ = Mathf.MoveTowards(
                    foxZ,
                    player.position.z - distanceBehind,
                    catchUpSpeed * dt
                );

                if (timer <= 0f)
                    state = State.Leaving;

                break;

            case State.Leaving:

                foxZ += ((movement != null ? movement.playerSpeed : 12f) - leaveSpeed) * dt;

                if (player.position.z - foxZ > leaveDistance)
                {
                    state = State.Hidden;
                    fox.SetActive(false);
                }

                break;

            case State.Caught:

                // Fox approaches the chicken
                float catchZ = player.position.z - catchDistance;
                foxZ = Mathf.MoveTowards(
                    foxZ,
                    catchZ,
                    40f * dt
                );

                // Pounce/attack once the fox reaches the chicken
                if (!attackPlayed && Mathf.Abs(foxZ - catchZ) < 0.5f)
                {
                    attackPlayed = true;
                    if (chickenModel != null) chickenModel.SetActive(false);
                    if (foxAnimator != null) foxAnimator.CrossFade("Fox_Attack_Paws", 0.08f);
                }

                restartTimer -= dt;

                // Show Game Over instead of reloading scene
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