using UnityEngine;

// Simple rewards: spawns eggs, gold eggs and mystery boxes ahead of the chicken,
// collects them by distance, keeps score, x2 egg reward and shield.
public class RewardManager : MonoBehaviour
{
    public static RewardManager Instance { get; private set; }

    [Header("Drag from Assets/Prefabs/Reward")]
    public GameObject eggPrefab;
    public GameObject goldEggPrefab;
    public GameObject mysteryBoxPrefab;

    [Header("Points and skills")]
    public int eggPoints = 10;
    public int goldPoints = 50;
    public float doubleTime = 10f;
    public float shieldTime = 10f;       // shield disappears after this many seconds

    [Header("Spawning")]
    public float gap = 30f;
    public float spawnAhead = 100f;
    public int eggsPerLine = 5;
    public float eggSpacing = 3f;
    [Range(0f, 1f)] public float goldChance = 0.15f;
    [Range(0f, 1f)] public float mysteryChance = 0.12f;
    public float yOffset = 0f;
    public float clearZ = 4f;
    public float recheckDistance = 70f;

    [Header("Obstacle detection")]
    public string[] obstacleNames =
    {
        "straw",
        "wheelbarrow",
        "fence",
        "hay",
        "barrel",
        "crate"
    };

    [Header("Collecting")]
    public float pickupRadius = 2f;
    public float pickupHeight = 3f;

    // Read these from UI scripts
    public int Eggs { get; private set; }
    public int Score { get; private set; }
    public float ShieldLeft { get; private set; }
    public bool ShieldOn { get { return ShieldLeft > 0f; } }
    public float DoubleLeft { get; private set; }

    Transform player;
    PlayerMovement movement;

    float nextZ;
    string message = "";
    float messageTimer;

    // Controls whether the game has started
    bool gameStarted = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        movement = FindFirstObjectByType<PlayerMovement>();

        if (movement != null)
        {
            player = movement.transform;
            nextZ = player.position.z + 40f;
        }
    }

    // Called when the player clicks the Play button
    public void BeginGame()
    {
        gameStarted = true;

        // Start spawning rewards from the player's current position
        if (player != null)
        {
            nextZ = player.position.z + 40f;
        }
    }

    void Update()
    {
        // Don't run reward gameplay before Play is clicked
        if (!gameStarted)
            return;

        if (ShieldLeft > 0f)
            ShieldLeft = Mathf.Max(0f, ShieldLeft - Time.deltaTime);

        if (DoubleLeft > 0f)
            DoubleLeft = Mathf.Max(0f, DoubleLeft - Time.deltaTime);

        if (messageTimer > 0f)
            messageTimer -= Time.deltaTime;

        // 1. Build rewards in front of the chicken

        while (nextZ < player.position.z + spawnAhead)
        {
            SpawnGroup(nextZ);
            nextZ += gap;
        }

        // 2. Collect rewards

        for (int i = Reward.All.Count - 1; i >= 0; i--)
        {
            Reward r = Reward.All[i];

            Vector3 d = r.transform.position - player.position;

            // Far behind
            if (d.z < -30f)
            {
                Destroy(r.gameObject);
                continue;
            }

            // Check again when close
            if (!r.verified && d.z < recheckDistance)
            {
                r.verified = true;

                if (Blocked(r.transform.position))
                {
                    r.gameObject.SetActive(false);
                    Destroy(r.gameObject);
                    continue;
                }
            }

            // Check height
            if (Mathf.Abs(d.y) > pickupHeight)
                continue;

            d.y = 0f;

            // Check pickup distance
            if (d.sqrMagnitude > pickupRadius * pickupRadius)
                continue;

            // Collect reward
            Apply(r.kind);

            r.gameObject.SetActive(false);
            Destroy(r.gameObject);
        }
    }

    // ------------------------------------------------------------
    // SPAWNING
    // ------------------------------------------------------------

    void SpawnGroup(float z)
    {
        int lane = Random.Range(0, 3);
        float roll = Random.value;

        if (roll < mysteryChance)
        {
            Spawn(
                mysteryBoxPrefab,
                Reward.Kind.MysteryBox,
                lane,
                z
            );
        }
        else if (roll < mysteryChance + goldChance)
        {
            Spawn(
                goldEggPrefab,
                Reward.Kind.GoldEgg,
                lane,
                z
            );
        }
        else
        {
            for (int i = 0; i < eggsPerLine; i++)
            {
                Spawn(
                    eggPrefab,
                    Reward.Kind.Egg,
                    lane,
                    z + i * eggSpacing
                );
            }
        }
    }

    void Spawn(
        GameObject prefab,
        Reward.Kind kind,
        int lane,
        float z
    )
    {
        if (prefab == null)
            return;

        float x =
            movement.CenterX +
            (lane - 1) * movement.laneDistance;

        Vector3 pos = new Vector3(
            x,
            movement.GroundY + yOffset,
            z
        );

        // Never spawn on an obstacle
        if (Blocked(pos))
            return;

        GameObject g = Instantiate(
            prefab,
            pos,
            prefab.transform.rotation
        );

        // Disable reward colliders
        foreach (Collider c in g.GetComponentsInChildren<Collider>())
        {
            c.enabled = false;
        }

        Reward r = g.GetComponent<Reward>();

        if (r == null)
            r = g.AddComponent<Reward>();

        r.kind = kind;
    }

    // ------------------------------------------------------------
    // OBSTACLE DETECTION
    // ------------------------------------------------------------

    bool Blocked(Vector3 p)
    {
        Physics.SyncTransforms();

        Vector3 half = new Vector3(
            movement.laneDistance * 0.5f,
            20f,
            clearZ
        );

        foreach (
            Collider c in Physics.OverlapBox(
                p,
                half,
                Quaternion.identity,
                ~0,
                QueryTriggerInteraction.Collide
            )
        )
        {
            if (IsObstacle(c))
                return true;
        }

        return false;
    }

    bool IsObstacle(Collider c)
    {
        if (c.GetComponentInParent<Reward>() != null)
            return false;

        if (c.GetComponentInParent<Obstacle>() != null)
            return true;

        if (c.isTrigger)
            return true;

        // Check object name and up to 3 parents
        Transform t = c.transform;

        for (
            int i = 0;
            i < 4 && t != null;
            i++, t = t.parent
        )
        {
            string n = t.name.ToLower();

            foreach (string word in obstacleNames)
            {
                if (n.Contains(word))
                    return true;
            }
        }

        return false;
    }

    // ------------------------------------------------------------
    // POINTS AND SKILLS
    // ------------------------------------------------------------

    void Apply(Reward.Kind kind)
    {
        // Sound for eggs and gold eggs
        if (kind != Reward.Kind.MysteryBox && AudioManager.Instance != null)
            AudioManager.Instance.PlayEggSound();

        if (kind == Reward.Kind.Egg)
        {
            Eggs++;

            AddPoints(eggPoints);
        }
        else if (kind == Reward.Kind.GoldEgg)
        {
            Eggs++;

            Show(
                "Gold Egg! +" +
                AddPoints(goldPoints)
            );
        }
        else
        {
            // Mystery box
            if (Random.value < 0.5f)
            {
                DoubleLeft = doubleTime;

                Show(
                    "Mystery Box: x2 Egg Reward!"
                );
            }
            else
            {
                ShieldLeft = shieldTime;

                Show(
                    "Mystery Box: Shield!"
                );
            }
        }
    }

    int AddPoints(int points)
    {
        int total =
            DoubleLeft > 0f
                ? points * 2
                : points;

        Score += total;

        return total;
    }

    // Called by PlayerPickup when chicken hits an obstacle
    public bool TryBlockHit()
    {
        if (!ShieldOn)
            return false;

        ShieldLeft = 0f;

        Show("Shield blocked the hit!");

        return true;
    }

    void Show(string text)
    {
        message = text;
        messageTimer = 2f;
    }

    // ------------------------------------------------------------
    // HUD
    // ------------------------------------------------------------

    void OnGUI()
    {
        // Hide HUD while paused
        if (Time.timeScale == 0f)
            return;

        // Don't show Eggs / Score before Play
        if (!gameStarted)
            return;

        GUIStyle s = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold
        };

        s.normal.textColor = Color.white;

        // Get complete score including distance and rewards
        int displayScore = GameManager.Instance != null
            ? GameManager.Instance.TotalScore
            : Score;

        // Eggs and complete Score
        GUI.Label(
            new Rect(20, 20, 600, 40),
            "Eggs: " + Eggs + "    Score: " + displayScore,
            s
        );

        // Shield
        if (ShieldOn)
        {
            GUI.Label(
                new Rect(20, 60, 600, 40),
                "Shield ON " + Mathf.CeilToInt(ShieldLeft) + "s",
                s
            );
        }

        // x2 reward
        if (DoubleLeft > 0f)
        {
            GUI.Label(
                new Rect(20, 100, 600, 40),
                "x2 Egg Reward " +
                Mathf.CeilToInt(DoubleLeft) + "s",
                s
            );
        }

        // Message
        if (messageTimer > 0f)
        {
            GUI.Label(
                new Rect(20, 140, 800, 40),
                message,
                s
            );
        }
    }
}