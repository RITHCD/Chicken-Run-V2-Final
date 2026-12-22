using System.Collections.Generic;
using UnityEngine;

// Goes on every egg / gold egg / mystery box. RewardManager adds it automatically,
// so the prefabs do not need to be edited.
public class Reward : MonoBehaviour
{
    public enum Kind { Egg, GoldEgg, MysteryBox }
    public Kind kind;

    public float spinSpeed = 120f;
    public float bobHeight = 0.25f;
    public float bobSpeed = 3f;

    [HideInInspector] public bool verified;   // used by the bigger RewardManager (safe to leave)

    // Every reward that exists right now (RewardManager checks these for pickup)
    public static readonly List<Reward> All = new List<Reward>();

    Vector3 startPos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetList() { All.Clear(); }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
    void Start() { startPos = transform.position; }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = startPos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
    }
}