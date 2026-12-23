using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Put this on the Player. Player needs a Collider and a Rigidbody (Is Kinematic ON, Use Gravity OFF).
[RequireComponent(typeof(Collider))]
public class PlayerPickup : MonoBehaviour
{
    [Header("References (auto-found if empty)")]
    public FoxChase foxChase;
    public PlayerMovement movement;

    [Header("Hit Settings")]
    public float hitCooldown = 1.2f;
    public float fallbackSlowFactor = 0.5f;
    public float fallbackSlowDuration = 0.6f;
    public float stopPadding = 0.5f;

    [Header("Hit Blink (Subway Surfers Style)")]
    public float blinkDuration = 1.2f;
    public float blinkInterval = 0.1f;

    // Other scripts (animation, audio) can subscribe to this
    public event Action<Obstacle> OnObstacleHit;

    [Header("Fast speed hit check")]
    public float sweepMinMove = 0.5f;   // only check when the chicken moved more than this in one frame
    public float checkAhead = 60f;      // only check obstacles this close

    Collider ownCollider;
    Vector3 lastPos;
    bool hasLastPos;
    readonly List<Obstacle> sweepHits = new List<Obstacle>();

    float lastHitTime = -99f;
    float slowTimer;
    Coroutine blinkRoutine;
    readonly List<Renderer> activeRenderers = new List<Renderer>();

    void Start()
    {
        ownCollider = GetComponent<Collider>();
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

    // At high speed the chicken moves several units in one frame and the normal physics
    // can skip thin obstacles (like the fence). This checks the whole path of the frame.
    void LateUpdate()
    {
        if (ownCollider == null) return;
        if (movement != null && !movement.enabled) { hasLastPos = false; return; }   // caught

        Vector3 pos = transform.position;
        if (!hasLastPos) { lastPos = pos; hasLastPos = true; return; }

        Vector3 delta = pos - lastPos;
        lastPos = pos;
        if (delta.z < sweepMinMove) return;   // slow: normal physics is enough

        // box that covers where the chicken was and where it is now
        Bounds now = ownCollider.bounds;
        Bounds sweep = now;
        sweep.Encapsulate(new Bounds(now.center - delta, now.size));

        sweepHits.Clear();
        List<Obstacle> all = Obstacle.All;
        for (int i = 0; i < all.Count; i++)
        {
            Obstacle o = all[i];
            if (o == null || !o.gameObject.activeInHierarchy) continue;

            float dz = o.transform.position.z - pos.z;
            if (dz > checkAhead || dz < -checkAhead) continue;

            if (sweep.Intersects(o.WorldBounds)) sweepHits.Add(o);
        }

        for (int i = 0; i < sweepHits.Count; i++)
        {
            Obstacle o = sweepHits[i];
            if (o == null) continue;

            Collider c = o.FirstCollider;
            if (c != null) HandleHit(c);
        }

        lastPos = transform.position;   // the chicken may have been moved back by the hit
    }

    void OnTriggerEnter(Collider other) { HandleHit(other); }
    void OnCollisionEnter(Collision collision) { HandleHit(collision.collider); }

    void HandleHit(Collider other)
    {
        if (other == null) return;

        Obstacle obstacle = other.GetComponentInParent<Obstacle>();
        if (obstacle == null) return;

        Bounds obstacleBounds = GetObstacleBounds(obstacle, other);

        // During blink invincibility, still prevent clipping through obstacles without taking another hit
        if (Time.time < lastHitTime + hitCooldown)
        {
            PreventPassThrough(obstacle, obstacleBounds, removeIfHeadOn: true);
            return;
        }

        lastHitTime = Time.time;

        // Shield (from Mystery Box) blocks this hit
        if (RewardManager.Instance != null && RewardManager.Instance.TryBlockHit())
        {
            PreventPassThrough(obstacle, obstacleBounds, removeIfHeadOn: true);
            StartBlink();
            return;
        }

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

        bool caught = movement != null && !movement.enabled;
        if (caught)
        {
            StopBlink();
            SnapBehindObstacle(obstacleBounds);
        }
        else
        {
            PreventPassThrough(obstacle, obstacleBounds, removeIfHeadOn: true);
            StartBlink();
        }
    }

    Bounds GetObstacleBounds(Obstacle obstacle, Collider hitCollider)
    {
        Collider[] cols = obstacle.GetComponentsInChildren<Collider>();
        if (cols.Length == 0)
            return hitCollider.bounds;

        Bounds b = cols[0].bounds;
        for (int i = 1; i < cols.Length; i++)
            b.Encapsulate(cols[i].bounds);
        return b;
    }

    void PreventPassThrough(Obstacle obstacle, Bounds obstacleBounds, bool removeIfHeadOn)
    {
        // Side hit while switching lanes: bounce back to the previous lane like Subway Surfers
        if (movement != null && movement.TryBounceBackFromSideHit(obstacleBounds.center.x))
            return;

        // Head-on hit: keep player from clipping through the obstacle and clear it
        SnapBehindObstacle(obstacleBounds);

        if (removeIfHeadOn && obstacle != null)
        {
            obstacle.gameObject.SetActive(false);
            Destroy(obstacle.gameObject);
        }
    }

    void SnapBehindObstacle(Bounds obstacleBounds)
    {
        Vector3 pos = transform.position;
        float frontZ = obstacleBounds.min.z - stopPadding;
        if (pos.z > frontZ)
        {
            pos.z = frontZ;
            transform.position = pos;
        }
    }

    void StartBlink()
    {
        StopBlink();
        blinkRoutine = StartCoroutine(BlinkRoutine());
    }

    void StopBlink()
    {
        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }

        SetRenderersVisible(true);
        activeRenderers.Clear();
    }

    IEnumerator BlinkRoutine()
    {
        activeRenderers.Clear();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(false))
        {
            if (r.enabled)
                activeRenderers.Add(r);
        }

        if (activeRenderers.Count == 0)
        {
            blinkRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        bool visible = true;
        float step = Mathf.Max(0.03f, blinkInterval);

        while (elapsed < blinkDuration)
        {
            visible = !visible;
            SetRenderersVisible(visible);
            yield return new WaitForSeconds(step);
            elapsed += step;
        }

        SetRenderersVisible(true);
        activeRenderers.Clear();
        blinkRoutine = null;
    }

    void SetRenderersVisible(bool visible)
    {
        for (int i = 0; i < activeRenderers.Count; i++)
        {
            if (activeRenderers[i] != null)
                activeRenderers[i].enabled = visible;
        }
    }

    void OnDisable()
    {
        StopBlink();
    }
}