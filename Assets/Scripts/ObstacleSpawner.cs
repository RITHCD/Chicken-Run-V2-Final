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
    public float minGap = 15f, maxGap = 30f;

    readonly List<GameObject> spawned = new List<GameObject>();
    float nextZ, centerX, groundY;

    void Start()
    {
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
        while (nextZ < player.position.z + spawnAhead)
        {
            SpawnRow(nextZ);
            nextZ += Random.Range(minGap, maxGap);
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
        int count = Random.value < 0.35f ? 2 : 1;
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
}