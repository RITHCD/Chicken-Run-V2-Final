using System.Collections.Generic;
using UnityEngine;


public class Obstacle : MonoBehaviour
{
    public static readonly List<Obstacle> All = new List<Obstacle>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetList() { All.Clear(); }

    Bounds bounds;
    bool boundsReady;
    Collider firstCollider;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // One collider of this obstacle (used by PlayerPickup)
    public Collider FirstCollider
    {
        get
        {
            if (firstCollider == null) firstCollider = GetComponentInChildren<Collider>();
            return firstCollider;
        }
    }

    // Box around all colliders. Obstacles do not move, so it is worked out only once.
    public Bounds WorldBounds
    {
        get
        {
            if (!boundsReady)
            {
                Collider[] cols = GetComponentsInChildren<Collider>();
                if (cols.Length == 0) return new Bounds(transform.position, Vector3.one);

                bounds = cols[0].bounds;
                for (int i = 1; i < cols.Length; i++) bounds.Encapsulate(cols[i].bounds);
                boundsReady = true;
            }
            return bounds;
        }
    }
}