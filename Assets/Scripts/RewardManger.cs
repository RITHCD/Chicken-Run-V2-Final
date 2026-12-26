
using UnityEngine;
using TMPro;

// Spawns and manages eggs, gold eggs and mystery boxes.
public class RewardManager : MonoBehaviour
{
    public static RewardManager Instance { get; private set; }

    [Header("Reward Prefabs")]
    public GameObject eggPrefab;
    public GameObject goldEggPrefab;
    public GameObject mysteryBoxPrefab;

    [Header("Points and Skills")]
    public int eggPoints = 10;
    public int goldPoints = 50;
    public float doubleTime = 10f;

    [Header("Spawning")]
    public float gap = 30f;
    public float spawnAhead = 100f;
    public int eggsPerLine = 5;
    public float eggSpacing = 3f;

    [Range(0f, 1f)]
    public float goldChance = 0.15f;

    [Range(0f, 1f)]
    public float mysteryChance = 0.12f;

    public float yOffset = 0f;
    public float clearZ = 4f;
    public float recheckDistance = 70f;

    [Header("Obstacle Detection")]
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

    [Header("HUD References")]
    public TMP_Text eggText;
    public TMP_Text scoreText;

    [Header("Shield Effect")]
    public GameObject shieldEffect;

    // Reward data
    public int Eggs { get; private set; }
    public int Score { get; private set; }
    public bool ShieldOn { get; private set; }
    public float DoubleLeft { get; private set; }

    Transform player;
    PlayerMovement movement;

    float nextZ;

    string message = "";
    float messageTimer;

    bool gameStarted = false;

    // ------------------------------------------------
    // AWAKE
    // ------------------------------------------------

    void Awake()
    {
        Instance = this;
    }

    // ------------------------------------------------
    // START
    // ------------------------------------------------

    void Start()
    {
        movement = FindFirstObjectByType<PlayerMovement>();

        if (movement != null)
        {
            player = movement.transform;
            nextZ = player.position.z + 40f;
        }

        // Hide shield effect initially
        SetShieldEffect(false);

        RefreshHUD(0);
    }

    // ------------------------------------------------
    // BEGIN GAME
    // ------------------------------------------------

    public void BeginGame()
    {
        if (movement == null)
            movement = FindFirstObjectByType<PlayerMovement>();

        if (movement != null)
            player = movement.transform;

        if (player == null)
        {
            Debug.LogError("RewardManager: Player not found!");
            return;
        }

        gameStarted = true;

        nextZ = player.position.z + 40f;

        RefreshHUD(
            GameManager.Instance != null
                ? GameManager.Instance.TotalScore
                : Score
        );
    }

    // ------------------------------------------------
    // UPDATE
    // ------------------------------------------------

    void Update()
    {
        if (!gameStarted || player == null)
            return;

        if (DoubleLeft > 0f)
            DoubleLeft = Mathf.Max(
                0f,
                DoubleLeft - Time.deltaTime
            );

        if (messageTimer > 0f)
            messageTimer -= Time.deltaTime;

        // Spawn rewards ahead of the chicken

        while (nextZ < player.position.z + spawnAhead)
        {
            SpawnGroup(nextZ);
            nextZ += gap;
        }

        // Collect rewards

        for (int i = Reward.All.Count - 1; i >= 0; i--)
        {
            Reward r = Reward.All[i];

            if (r == null)
                continue;

            Vector3 d = r.transform.position - player.position;

            // Destroy rewards far behind

            if (d.z < -30f)
            {
                Destroy(r.gameObject);
                continue;
            }

            // Check obstacles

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

        // Refresh icon HUD

        int totalScore = GameManager.Instance != null
            ? GameManager.Instance.TotalScore
            : Score;

        RefreshHUD(totalScore);
    }

    // ------------------------------------------------
    // HUD
    // ------------------------------------------------

    public void RefreshHUD(int totalScore)
    {
        if (eggText != null)
            eggText.text = Eggs.ToString();

        if (scoreText != null)
            scoreText.text = totalScore.ToString();
    }

    // ------------------------------------------------
    // SPAWNING
    // ------------------------------------------------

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

    // ------------------------------------------------
    // OBSTACLE DETECTION
    // ------------------------------------------------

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

    // ------------------------------------------------
    // POINTS AND SKILLS
    // ------------------------------------------------

    void Apply(Reward.Kind kind)
    {
        if (
            kind != Reward.Kind.MysteryBox &&
            AudioManager.Instance != null
        )
        {
            AudioManager.Instance.PlayEggSound();
        }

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
                // Double reward

                DoubleLeft = doubleTime;

                Show("Mystery Box: x2 Egg Reward!");
            }
            else
            {
                // Shield reward

                ShieldOn = true;

                // Activate shield visual effect
                SetShieldEffect(true);

                Show("Mystery Box: Shield!");

                Debug.Log("SHIELD ACTIVATED!");
            }
        }
    }

    int AddPoints(int points)
    {
        int total = DoubleLeft > 0f
            ? points * 2
            : points;

        Score += total;

        return total;
    }

    // ------------------------------------------------
    // SHIELD EFFECT
    // ------------------------------------------------

    void SetShieldEffect(bool active)
    {
        if (shieldEffect == null)
            return;

        if (active)
        {
            shieldEffect.SetActive(true);

            // Play all child particle systems again
            ParticleSystem[] particles =
                shieldEffect.GetComponentsInChildren<ParticleSystem>(true);

            foreach (ParticleSystem ps in particles)
            {
                ps.Play(true);
            }
        }
        else
        {
            // Stop and clear particles
            ParticleSystem[] particles =
                shieldEffect.GetComponentsInChildren<ParticleSystem>(true);

            foreach (ParticleSystem ps in particles)
            {
                ps.Stop(
                    true,
                    ParticleSystemStopBehavior.StopEmittingAndClear
                );
            }

            shieldEffect.SetActive(false);
        }
    }

    // ------------------------------------------------
    // BLOCK OBSTACLE HIT
    // ------------------------------------------------

    public bool TryBlockHit()
    {
        if (!ShieldOn)
            return false;

        ShieldOn = false;

        // Remove shield visual effect
        SetShieldEffect(false);

        Show("Shield blocked the hit!");

        Debug.Log("SHIELD BLOCKED THE HIT!");

        return true;
    }

    // ------------------------------------------------
    // MESSAGE
    // ------------------------------------------------

    void Show(string text)
    {
        message = text;
        messageTimer = 2f;
    }

    // ------------------------------------------------
    // EXTRA HUD INFORMATION
    // ------------------------------------------------

    void OnGUI()
    {
        if (Time.timeScale == 0f)
            return;

        if (!gameStarted)
            return;

        GUIStyle s = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold
        };

        s.normal.textColor = Color.white;

        // Shield

        if (ShieldOn)
        {
            GUI.Label(
                new Rect(20, 60, 600, 40),
                "Shield ON",
                s
            );
        }

        // Double reward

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
