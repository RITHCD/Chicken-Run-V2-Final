using System;
using UnityEngine;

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

    // Other scripts (animation, audio, game manager) can subscribe to this
    public event Action<Obstacle> OnObstacleHit;

    private float lastHitTime = -99f;
    private float slowTimer;
    private float originalSpeed;
    private bool isSlowed;

    void Start()
    {
        if (movement == null)
            movement = GetComponent<PlayerMovement>();

        if (foxChase == null)
            foxChase = FindFirstObjectByType<FoxChase>();

        if (movement != null)
            originalSpeed = movement.playerSpeed;
    }

    void Update()
    {
        // Restore speed after fallback stumble (only used if FoxChase is not in the scene yet)
        if (isSlowed)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f)
            {
                isSlowed = false;
                if (movement != null)
                    movement.playerSpeed = originalSpeed;
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        HandleHit(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.collider);
    }

    void HandleHit(Collider other)
    {
        if (other == null)
            return;

        Obstacle obstacle = other.GetComponentInParent<Obstacle>();
        if (obstacle == null)
            return;

        if (Time.time < lastHitTime + hitCooldown)
            return;

        lastHitTime = Time.time;
        Debug.Log($"[PlayerPickup] Hit obstacle: {obstacle.name}");

        OnObstacleHit?.Invoke(obstacle);

        if (foxChase != null)
        {
            foxChase.PlayerHit();
        }
        else if (movement != null)
        {
            // Fallback stumble so you can test hits even before FoxChase is placed in the scene
            if (!isSlowed)
                originalSpeed = movement.playerSpeed;

            movement.playerSpeed = originalSpeed * fallbackSlowFactor;
            slowTimer = fallbackSlowDuration;
            isSlowed = true;
        }
    }
}
