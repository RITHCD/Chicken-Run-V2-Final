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
        new Level { name = "EASY",   startTime = 0f,   speed = 20f, rowSeconds = 2.8f, twoChance = 0f },
        new Level { name = "NORMAL", startTime = 30f,  speed = 24f, rowSeconds = 2.0f, twoChance = 0.2f },
        new Level { name = "HARD",   startTime = 75f,  speed = 28f, rowSeconds = 1.5f, twoChance = 0.4f },
        new Level { name = "EXTREME",startTime = 130f, speed = 32f, rowSeconds = 1.2f, twoChance = 0.55f },
    };
    public float speedUpRate = 1.5f;      // how fast speed rises to the next level
    public float endlessSpeedUp = 0.2f;   // after the last level, speed added every second (no limit)

    readonly List<GameObject> spawned = new List<GameObject>();
    float nextZ, centerX, groundY, runTime;
    int level;
    PlayerMovement movement;

    void Start()
    {
        movement = player.GetComponent<PlayerMovement>();
        movement.playerSpeed = levels[0].speed;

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

        float target = now.speed;
        if (level == levels.Length - 1)
            target += Mathf.Max(0f, runTime - now.startTime) * endlessSpeedUp;
        movement.playerSpeed = Mathf.MoveTowards(movement.playerSpeed, target, speedUpRate * Time.deltaTime);

        while (nextZ < player.position.z + Mathf.Max(spawnAhead, movement.playerSpeed * 4f))
        {
            SpawnRow(nextZ);
            // gap follows speed, so the player always has time to react
            nextZ += movement.playerSpeed * now.rowSeconds * Random.Range(0.9f, 1.2f);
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

    void SpawnRow(float z)
    {
        // 1 or 2 obstacles, never all 3 lanes
        int count = Random.value < levels[level].twoChance ? 2 : 1;
        List<int> lanes = new List<int> { 0, 1, 2 };

        for (int i = 0; i < count; i++)
        {
            int pick = Random.Range(0, lanes.Count);
            int lane = lanes[pick];
            lanes.RemoveAt(pick);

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
        // shows the level name at the top right, only after Play
        // shows the level name only while the HUD is on screen
    void OnGUI()
    {
        if (GameObject.Find("HUD") == null) return;

        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
        s.normal.textColor = Color.white;
        GUI.Label(new Rect(Screen.width - 320, 20, 300, 40), levels[level].name, s);
    }
}