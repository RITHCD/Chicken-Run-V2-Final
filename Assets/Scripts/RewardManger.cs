using UnityEngine;

// Simple rewards: spawns eggs, gold eggs and mystery boxes ahead of the chicken,
// collects them by distance, keeps score, x2 egg reward and shield.
// (Use this INSTEAD of the bigger RewardManager. Needs Reward.cs too.)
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

    [Header("Spawning")]
    public float gap = 30f;              // distance between reward groups
    public float spawnAhead = 100f;      // build rewards this far in front
    public int eggsPerLine = 5;
    public float eggSpacing = 3f;
    [Range(0f, 1f)] public float goldChance = 0.15f;
    [Range(0f, 1f)] public float mysteryChance = 0.12f;
    public float yOffset = 0f;           // raise or lower rewards
    public float clearZ = 4f;            // no reward within this distance of an obstacle in the same lane
    public float recheckDistance = 70f;  // rewards are checked again when they get this close

    [Header("Obstacle detection")]
    // also treated as obstacles when the object (or its parent) has one of these words in its name
    public string[] obstacleNames = { "straw", "wheelbarrow", "fence", "hay", "barrel", "crate" };

    [Header("Collecting")]
    public float pickupRadius = 2f;
    public float pickupHeight = 3f;

    // Read these from UI scripts
    public int Eggs { get; private set; }
    public int Score { get; private set; }
    public bool ShieldOn { get; private set; }
    public float DoubleLeft { get; private set; }

    Transform player;
    PlayerMovement movement;
    float nextZ;
    string message = "";
    float messageTimer;

    void Awake() { Instance = this; }

    void Start()
    {
        movement = FindFirstObjectByType<PlayerMovement>();
        player = movement.transform;
        nextZ = player.position.z + 40f;
    }

    void Update()
    {
        if (DoubleLeft > 0f) DoubleLeft = Mathf.Max(0f, DoubleLeft - Time.deltaTime);
        if (messageTimer > 0f) messageTimer -= Time.deltaTime;

        // 1. build rewards in front of the chicken
        while (nextZ < player.position.z + spawnAhead)
        {
            SpawnGroup(nextZ);
            nextZ += gap;
        }

        // 2. collect the ones the chicken touches, delete the ones left behind
        for (int i = Reward.All.Count - 1; i >= 0; i--)
        {
            Reward r = Reward.All[i];
            Vector3 d = r.transform.position - player.position;

            if (d.z < -30f) { Destroy(r.gameObject); continue; }       // far behind

            // check again when close: an obstacle may have appeared after this reward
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

            if (Mathf.Abs(d.y) > pickupHeight) continue;
            d.y = 0f;
            if (d.sqrMagnitude > pickupRadius * pickupRadius) continue;

            Apply(r.kind);
            r.gameObject.SetActive(false);
            Destroy(r.gameObject);
        }
    }

    // ---------------------------------------------------------------- spawning

    void SpawnGroup(float z)
    {
        int lane = Random.Range(0, 3);          // random lane
        float roll = Random.value;              // random type

        if (roll < mysteryChance)
            Spawn(mysteryBoxPrefab, Reward.Kind.MysteryBox, lane, z);
        else if (roll < mysteryChance + goldChance)
            Spawn(goldEggPrefab, Reward.Kind.GoldEgg, lane, z);
        else
            for (int i = 0; i < eggsPerLine; i++)
                Spawn(eggPrefab, Reward.Kind.Egg, lane, z + i * eggSpacing);
    }

    void Spawn(GameObject prefab, Reward.Kind kind, int lane, float z)
    {
        if (prefab == null) return;

        float x = movement.CenterX + (lane - 1) * movement.laneDistance;
        Vector3 pos = new Vector3(x, movement.GroundY + yOffset, z);
        if (Blocked(pos)) return;               // never on an obstacle

        GameObject g = Instantiate(prefab, pos, prefab.transform.rotation);
        foreach (Collider c in g.GetComponentsInChildren<Collider>()) c.enabled = false;

        Reward r = g.GetComponent<Reward>();
        if (r == null) r = g.AddComponent<Reward>();
        r.kind = kind;
    }

    // True if an obstacle is in this lane near this spot
    bool Blocked(Vector3 p)
    {
        Physics.SyncTransforms();
        Vector3 half = new Vector3(movement.laneDistance * 0.5f, 20f, clearZ);

        foreach (Collider c in Physics.OverlapBox(p, half, Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
            if (IsObstacle(c)) return true;
        return false;
    }

    bool IsObstacle(Collider c)
    {
        if (c.GetComponentInParent<Reward>() != null) return false;
        if (c.GetComponentInParent<Obstacle>() != null) return true;
        if (c.isTrigger) return true;                       // hand-placed obstacles use trigger boxes

        // by name: this object and up to 3 parents
        Transform t = c.transform;
        for (int i = 0; i < 4 && t != null; i++, t = t.parent)
        {
            string n = t.name.ToLower();
            foreach (string word in obstacleNames)
                if (n.Contains(word)) return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- points and skills

    void Apply(Reward.Kind kind)
    {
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
        else   // mystery box: random skill
        {
            if (Random.value < 0.5f) { DoubleLeft = doubleTime; Show("Mystery Box: x2 Egg Reward!"); }
            else { ShieldOn = true; Show("Mystery Box: Shield!"); }
        }
    }

    int AddPoints(int points)
    {
        int total = DoubleLeft > 0f ? points * 2 : points;
        Score += total;
        return total;
    }

    // Called by PlayerPickup when the chicken hits an obstacle
    public bool TryBlockHit()
    {
        if (!ShieldOn) return false;
        ShieldOn = false;
        Show("Shield blocked the hit!");
        return true;
    }

    void Show(string text) { message = text; messageTimer = 2f; }

    // ---------------------------------------------------------------- simple HUD

    void OnGUI()
    {
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        s.normal.textColor = Color.white;

      GUI.Label(new Rect(20, 20, 600, 40), "Eggs: " + Eggs + "    Score: " + (GameManager.Instance != null ? GameManager.Instance.TotalScore : Score), s);
        if (ShieldOn) GUI.Label(new Rect(20, 60, 600, 40), "Shield ON", s);
        if (DoubleLeft > 0f) GUI.Label(new Rect(20, 100, 600, 40), "x2 Egg Reward " + Mathf.CeilToInt(DoubleLeft) + "s", s);
        if (messageTimer > 0f) GUI.Label(new Rect(20, 140, 800, 40), message, s);
    }
}