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

    [Header("Obstacle Detection")]
    public string[] obstacleNames = { "straw", "wheelbarrow", "fence", "hay", "barrel", "crate" };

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
    public float ShieldLeft { get; private set; }
    public bool ShieldOn { get { return ShieldLeft > 0f; } }
    public float DoubleLeft { get; private set; }

    Transform player;
    PlayerMovement movement;
    float nextZ;
    string message = "";
    float messageTimer;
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

        SetShieldEffect(false);
        RefreshHUD(0);
    }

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

        RefreshHUD(GameManager.Instance != null ? GameManager.Instance.TotalScore : Score);
    }

    void Update()
    {
        if (!gameStarted || player == null)
            return;

        if (ShieldLeft > 0f)
        {
            ShieldLeft = Mathf.Max(0f, ShieldLeft - Time.deltaTime);

            if (ShieldLeft <= 0f)
                SetShieldEffect(false);
        }

        if (DoubleLeft > 0f)
            DoubleLeft = Mathf.Max(0f, DoubleLeft - Time.deltaTime);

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

            if (Mathf.Abs(d.y) > pickupHeight)
                continue;

            d.y = 0f;

            if (d.sqrMagnitude > pickupRadius * pickupRadius)
                continue;

            Apply(r.kind);

            r.gameObject.SetActive(false);
            Destroy(r.gameObject);
        }

        RefreshHUD(GameManager.Instance != null ? GameManager.Instance.TotalScore : Score);
    }

    public void RefreshHUD(int totalScore)
    {
        if (eggText != null)
            eggText.text = Eggs.ToString();

        if (scoreText != null)
            scoreText.text = totalScore.ToString();
    }

    void SpawnGroup(float z)
    {
        int lane = Random.Range(0, 3);
        float roll = Random.value;

        if (roll < mysteryChance)
        {
            Spawn(mysteryBoxPrefab, Reward.Kind.MysteryBox, lane, z);
        }
        else if (roll < mysteryChance + goldChance)
        {
            Spawn(goldEggPrefab, Reward.Kind.GoldEgg, lane, z);
        }
        else
        {
            for (int i = 0; i < eggsPerLine; i++)
                Spawn(eggPrefab, Reward.Kind.Egg, lane, z + i * eggSpacing);
        }
    }

    void Spawn(GameObject prefab, Reward.Kind kind, int lane, float z)
    {
        if (prefab == null)
            return;

        float x = movement.CenterX + (lane - 1) * movement.laneDistance;
        Vector3 pos = new Vector3(x, movement.GroundY + yOffset, z);

        if (Blocked(pos))
            return;

        GameObject g = Instantiate(prefab, pos, prefab.transform.rotation);

        // Disable reward colliders
        foreach (Collider c in g.GetComponentsInChildren<Collider>())
            c.enabled = false;

        Reward r = g.GetComponent<Reward>();

        if (r == null)
            r = g.AddComponent<Reward>();

        r.kind = kind;
    }

    bool Blocked(Vector3 p)
    {
        Physics.SyncTransforms();

        Vector3 half = new Vector3(movement.laneDistance * 0.5f, 20f, clearZ);

        foreach (Collider c in Physics.OverlapBox(p, half, Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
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

        for (int i = 0; i < 4 && t != null; i++, t = t.parent)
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

    void Apply(Reward.Kind kind)
    {
        if (AudioManager.Instance != null)
        {
            if (kind == Reward.Kind.MysteryBox)
                AudioManager.Instance.PlayMysteryBoxSound();
            else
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
            Show("Gold Egg! +" + AddPoints(goldPoints));
        }
        else
        {
            // Mystery box
            if (Random.value < 0.5f)
            {
                DoubleLeft = doubleTime;
                Show("Mystery Box: x2 Egg Reward!");
            }
            else
            {
                ShieldLeft = shieldTime;
                SetShieldEffect(true);
                Show("Mystery Box: Shield!");
            }
        }
    }

    int AddPoints(int points)
    {
        int total = DoubleLeft > 0f ? points * 2 : points;
        Score += total;
        return total;
    }

    void SetShieldEffect(bool active)
    {
        if (shieldEffect == null)
            return;

        if (active)
            shieldEffect.SetActive(true);

        foreach (ParticleSystem ps in shieldEffect.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (active)
                ps.Play(true);
            else
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (!active)
            shieldEffect.SetActive(false);
    }

    public bool TryBlockHit()
    {
        if (!ShieldOn)
            return false;

        ShieldLeft = 0f;
        SetShieldEffect(false);

        Show("Shield blocked the hit!");
        return true;
    }

    void Show(string text)
    {
        message = text;
        messageTimer = 2f;
    }

    // Text under the score boxes
    void OnGUI()
    {
        if (Time.timeScale == 0f || !gameStarted)
            return;

        GUIStyle s = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(Screen.height * 0.025f),
            fontStyle = FontStyle.Bold
        };

        s.normal.textColor = Color.white;

        float top = Screen.height * 0.17f;    // bigger number = lower
        float line = Screen.height * 0.035f;  // space between lines

        if (ShieldOn)
            GUI.Label(new Rect(20, top, 600, line * 1.5f),
                "Shield ON " + Mathf.CeilToInt(ShieldLeft) + "s", s);

        // x2 reward
        if (DoubleLeft > 0f)
            GUI.Label(new Rect(20, top + line, 600, line * 1.5f),
                "x2 Egg Reward " + Mathf.CeilToInt(DoubleLeft) + "s", s);

        if (messageTimer > 0f)
            GUI.Label(new Rect(20, top + line * 2, 800, line * 1.5f), message, s);
    }
}