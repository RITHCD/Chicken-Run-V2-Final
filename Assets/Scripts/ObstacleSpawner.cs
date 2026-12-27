using System.Collections.Generic;
using UnityEngine;
public class ObstacleSpawner : MonoBehaviour
{
    public Transform player;              // drag Player
    public GameObject[] obstaclePrefabs;  // drag prefabs from Project (fence_01, straw_02, wheelbarrow)
    public float laneDistance = 2f;       // same as Player Movement
    public float yOffset = 0f;            // raise or lower obstacles if they float or sink
    public float firstDistance = 40f;     // first obstacle appears this far ahead
    public float spawnAhead = 100f;       // build obstacles this far in front
    public float removeBehind = 20f;      // delete obstacles this far behind

    [System.Serializable]
    public class Level
    {
        public string name;
        public float startTime;                       // seconds of running when this level begins
        public float speed;                           // chicken speed
        public float rowSeconds;                      // seconds between obstacle rows (bigger = easier)
        [Range(0f, 1f)] public float twoChance;       // chance of 2 obstacles in one row
    }

    [Header("Difficulty (change these in the Inspector)")]
    public Level[] levels =
    {
        new Level { name = "EASY",   startTime = 0f,   speed = 12f, rowSeconds = 2.8f, twoChance = 0f },
        new Level { name = "NORMAL", startTime = 30f,  speed = 18f, rowSeconds = 2.0f, twoChance = 0.2f },
        new Level { name = "HARD",   startTime = 75f,  speed = 25f, rowSeconds = 1.5f, twoChance = 0.4f },
        new Level { name = "EXTREME",startTime = 130f, speed = 32f, rowSeconds = 1.2f, twoChance = 0.55f },
    };
    public float speedUpRate = 1.5f;      // how fast speed rises to the target
    public float endlessSpeedUp = 0.2f;   // after the last level, extra speed every second

    [Header("The longer you run, the harder it gets")]
    public float startSpeed = 35f;               // speed at the very start (try 30 to 40)
    public float speedMultiplier = 1.25f;        // makes the level jumps bigger (1 = same as before)
    public float extraSpeedPerSecond = 0.2f;     // extra speed added for every second of running
    public float speedCap = 120f;                // top speed. Set 0 for NO limit (not safe)
    public float obstacleDensity = 1.25f;        // 1 = same as before, 1.25 = 25% more rows, 1.5 = 50% more
    public float extraTwoChance = 0.1f;          // added to the chance of a double row
    public float rowSecondsMin = 1.1f;           // fastest obstacle rhythm (keep above 1 so the player can switch lane)
    public float rowShrinkPerSecond = 0.004f;    // rows come closer in time as you run longer
    public float maxTwoChance = 0.85f;           // most double rows allowed
    public float twoChanceGrowPerSecond = 0.002f;// double rows get more common over time

    readonly List<GameObject> spawned = new List<GameObject>();
    float nextZ, centerX, groundY, runTime;
    int level;
    int safeLane = 1;                     // the lane that is always free in the last row
    PlayerMovement movement;
    public int CurrentLevel { get { return level; } }   // 0 EASY, 1 NORMAL, 2 HARD, 3 EXTREME

    void Start()
    {
        movement = player.GetComponent<PlayerMovement>();
        movement.playerSpeed = startSpeed;

        centerX = player.position.x;
        groundY = player.position.y;

        // Find the ground under the player
        RaycastHit hit;
        if (Physics.Raycast(player.position + Vector3.up * 5f, Vector3.down, out hit, 50f))
            groundY = hit.point.y;

        nextZ = player.position.z + firstDistance;
    }

    void Update()
    {
        runTime += Time.deltaTime;        // stays still while paused or in the menu
        while (level < levels.Length - 1 && runTime >= levels[level + 1].startTime) level++;
        Level now = levels[level];

        // ----- speed: gets faster the longer you run -----
        float target = startSpeed + (now.speed - levels[0].speed) * speedMultiplier + runTime * extraSpeedPerSecond;
        if (level == levels.Length - 1)
            target += Mathf.Max(0f, runTime - now.startTime) * endlessSpeedUp;
        if (speedCap > 0f) target = Mathf.Min(target, speedCap);
        movement.playerSpeed = Mathf.MoveTowards(movement.playerSpeed, target, speedUpRate * Time.deltaTime);

        // ----- obstacles: more rows and more double rows over time -----
        float rowSeconds = Mathf.Max(rowSecondsMin, (now.rowSeconds - runTime * rowShrinkPerSecond) / obstacleDensity);
        float twoChance = Mathf.Min(maxTwoChance, now.twoChance + extraTwoChance + runTime * twoChanceGrowPerSecond);

        while (nextZ < player.position.z + Mathf.Max(spawnAhead, movement.playerSpeed * 4f))
        {
            SpawnRow(nextZ, twoChance);
            // gap follows speed, so the player always has time to react
            nextZ += movement.playerSpeed * rowSeconds * Random.Range(0.9f, 1.2f);
        }

        for (int i = spawned.Count - 1; i >= 0; i--)
        {
            if (spawned[i] == null) { spawned.RemoveAt(i); continue; }
            if (spawned[i].transform.position.z < player.position.z - removeBehind)
            {
                Destroy(spawned[i]);
                spawned.RemoveAt(i);
            }
        }
    }

    void SpawnRow(float z, float twoChance)
    {
        if (obstaclePrefabs == null || obstaclePrefabs.Length == 0) return;

        // The free lane moves at most 1 lane from the last row,
        // so there is always a way through (one free lane every row).
        List<int> options = new List<int>();
        for (int l = Mathf.Max(0, safeLane - 1); l <= Mathf.Min(2, safeLane + 1); l++) options.Add(l);
        safeLane = options[Random.Range(0, options.Count)];

        List<int> blocked = new List<int>();
        for (int l = 0; l < 3; l++) if (l != safeLane) blocked.Add(l);

        // 1 or 2 obstacles, never all 3 lanes
        int count = Random.value < twoChance ? 2 : 1;

        for (int i = 0; i < count; i++)
        {
            int pick = Random.Range(0, blocked.Count);
            int lane = blocked[pick];
            blocked.RemoveAt(pick);

            GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
            Vector3 pos = new Vector3(centerX + (lane - 1) * laneDistance, groundY + yOffset, z);
            GameObject g = Instantiate(prefab, pos, prefab.transform.rotation);

            // Make it hit-able
            foreach (Collider c in g.GetComponentsInChildren<Collider>()) c.isTrigger = true;
            if (g.GetComponent<Obstacle>() == null) g.AddComponent<Obstacle>();

            spawned.Add(g);
        }
    }

    // shows the level name at the top right
    void OnGUI()
    {
        if (GameObject.Find("HUD") == null) return;

        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
        s.normal.textColor = Color.white;
        GUI.Label(new Rect(Screen.width - 320, 20, 300, 40), levels[level].name, s);

        GUIStyle small = new GUIStyle(s) { fontSize = 20 };
        float spd = movement != null ? movement.playerSpeed : 0f;
        GUI.Label(new Rect(Screen.width - 320, 55, 300, 30), "Speed " + Mathf.RoundToInt(spd), small);
    }
}