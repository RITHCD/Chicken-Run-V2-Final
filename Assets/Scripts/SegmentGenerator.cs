using System.Collections.Generic;
using UnityEngine;

public class SegmentGenerator : MonoBehaviour
{
    public Transform player;           // drag Player
    public Transform startSegment;     // drag StartSegment from the Hierarchy
    public GameObject[] segments;      // drag the 3 segment PREFABS from Project
    public float segmentLength = 270f; // real length of one segment
    public float spawnAhead = 300f;    // build the road this far in front
    public float removeBehind = 400f;  // delete segments this far behind

    readonly List<GameObject> spawned = new List<GameObject>();
    float nextZ;

    void Start()
    {
        //Prepare the next road position
        nextZ = startSegment.position.z + segmentLength;
    }

    void Update()
    {
        // Spawn until there is enough road in front of the player
        while (nextZ - segmentLength / 2f < player.position.z + spawnAhead)
            Spawn();

        // Delete the oldest segment once it is fully behind the player
        if (spawned.Count > 0 &&
            spawned[0].transform.position.z + segmentLength / 2f < player.position.z - removeBehind)
        {
            Destroy(spawned[0]);
            spawned.RemoveAt(0);
        }
    }

    void Spawn()
    {//Choose a random road
        GameObject prefab = segments[Random.Range(0, segments.Length)];
        //Put the road in the correct position
        Vector3 pos = new Vector3(startSegment.position.x, startSegment.position.y, nextZ);
        spawned.Add(Instantiate(prefab, pos, Quaternion.identity));
        nextZ += segmentLength;
    }
}