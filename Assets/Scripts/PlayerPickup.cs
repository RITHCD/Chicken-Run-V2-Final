using System;
using UnityEngine;

// Put this on the Player. Player needs a Collider and a Rigidbody (Is Kinematic ON, Use Gravity OFF).
[RequireComponent(typeof(Collider))]
public class PlayerPickup : MonoBehaviour
{
    [Header("References (auto-found if empty)")]
    public FoxChase foxChase;
    public PlayerMovement movement;

    [Header("Hit Settings")]
    public float hitCooldown = 1f;
    public float fallbackSlowFactor = 0.5f;
    public float fallbackSlowDuration = 0.6f;

    // Other scripts (animation, audio) can subscribe to this
    public event Action<Obstacle> OnObstacleHit;

    float lastHitTime = -99f;
    float slowTimer;

    void Start()
    {
        if (movement == null) movement = GetComponent<PlayerMovement>();
        if (foxChase == null) foxChase = FindFirstObjectByType<FoxChase>();
    }

    void Update()
    {
        // only used when there is no FoxChase in the scene
        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f && movement != null) movement.speedMultiplier = 1f;
        }
    }

    void OnTriggerEnter(Collider other) { HandleHit(other); }
    void OnCollisionEnter(Collision collision) { HandleHit(collision.collider); }

    void HandleHit(Collider other)
    {
        if (other == null) return;

        Obstacle obstacle = other.GetComponentInParent<Obstacle>();
        if (obstacle == null) return;

        if (Time.time < lastHitTime + hitCooldown) return;
        lastHitTime = Time.time;

        // Shield (from Mystery Box) blocks this hit
        if (RewardManager.Instance != null && RewardManager.Instance.TryBlockHit()) return;

        Debug.Log("[PlayerPickup] Hit obstacle: " + obstacle.name);

        // Obstacle hit sound
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayObstacleSound();

        OnObstacleHit?.Invoke(obstacle);

        if (foxChase != null)
        {
            foxChase.PlayerHit();
        }
        else if (movement != null)
        {
            movement.speedMultiplier = fallbackSlowFactor;
            slowTimer = fallbackSlowDuration;
        }
    }
}