using UnityEngine;
using UnityEngine.InputSystem;

public class GunControls : MonoBehaviour
{
    private bool isShooting;
    [SerializeField] private GameObject gun;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerHitEffects hitEffects;
    [SerializeField] private GameObject impactEffect;
    private float nextShotTime;

    // Use the gun's world-space position and forward direction
    // as the origin and direction of the shooting ray.
    public Vector3 GunPosition => gun != null ? gun.transform.position : transform.position;
    public Vector3 GunDirection => gun != null ? gun.transform.forward : transform.forward;

    // Share the same raycast between shooting and the laser sight
    // so the aiming indicator uses the actual hit detection logic.
    public bool GetHit(out RaycastHit hit)
    {
        // Ignore trigger colliders such as doors and damage sensors
        // so they do not interfere with shooting.
        return Physics.Raycast(
            GunPosition,
            GunDirection,
            out hit,
            GetStat(StatType.Range, 100f),
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    public Vector3 GetAimPoint()
    {
        // Stop the laser at the first detected surface.
        if (GetHit(out RaycastHit hit))
        {
            return hit.point;
        }

        // If nothing is hit, calculate the endpoint using
        // the gun's direction and maximum shooting range.
        return GunPosition + GunDirection * GetStat(StatType.Range, 100f);
    }

    private void Awake()
    {
        if (playerStats == null)
        {
            playerStats = GetComponentInParent<PlayerStats>();
        }

        if (hitEffects == null)
        {
            hitEffects = GetComponentInParent<PlayerHitEffects>();
        }

        if (playerStats == null)
        {
            Debug.LogError("GunControls requires a PlayerStats component on the player or a parent.", this);
        }

        if (gun == null)
        {
            Debug.LogError("Assign the gun transform in GunControls.", this);
        }
    }

    private void Update()
    {
        // Prevent shooting while gameplay is paused.
        if (Time.timeScale <= 0f)
        {
            isShooting = false;
            return;
        }

        // Prevent shooting when selecting a card and enforce
        // the minimum time interval between consecutive shots.
        if (!isShooting || Time.frameCount == CardSelectionUI.LastSelectionFrame || Time.time < nextShotTime)
        {
            return;
        }

        // Retrieve the current fire rate so card upgrades
        // can affect how frequently the player shoots.
        float fireRate = GetStat(StatType.FireRate, 8f);
        if (fireRate <= 0f)
        {
            return;
        }

        // Convert shots per second into seconds between shots.
        nextShotTime = Time.time + 1f / fireRate;
        ShootOnce();
    }

    // Support continuous shooting while the assigned input is held.
    public void Shoot(InputAction.CallbackContext input)
    {
        if (input.started && Time.timeScale > 0f && Time.frameCount != CardSelectionUI.LastSelectionFrame)
        {
            isShooting = true;
        }
        if (input.canceled)
        {
            isShooting = false;
        }
    }

    private void ShootOnce()
    {
        // Play the gunshot regardless of whether the shot hits anything.
        AudioManager.Instance?.PlayGunshot();

        if (!GetHit(out RaycastHit hit))
        {
            return;
        }

        // Search parent objects so a hit on a child collider
        // can still affect the enemy's main health component.
        EnemyHealth target = hit.collider.GetComponentInParent<EnemyHealth>();
        if (target != null)
        {
            float damage = GetStat(StatType.Damage, 5f);
            target.TakeDamage(damage);

            // Apply additional effects acquired through upgrade cards.
            // The interface allows different effects to be executed
            // without GunControls needing to know their specific behavior.
            if (!target.IsDead() && hitEffects != null)
            {
                var context = new HitContext(target, hit.point, damage);
                foreach (IOnHitEffect effect in hitEffects.Effects)
                    effect.OnHit(in context);
            }
        }
        else {
            // Furniture can also be affected by the shooting ray.
            // Destroying furniture reduces the player's score,
            // encouraging more careful aiming.
            Breakable furniture = hit.collider.GetComponentInParent<Breakable>();

            if(furniture != null) {
                furniture.Break();
            }
        }

        // Place the impact effect at the point of collision
        // and orient it using the surface's normal vector.
        if (impactEffect != null)
        {
            GameObject impact = Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
            Destroy(impact, 0.4f);
        }
    }

    // Retrieve the modified stat while providing a default
    // value if PlayerStats is unavailable.
    private float GetStat(StatType stat, float fallback)
    {
        return playerStats != null ? playerStats.GetStat(stat) : fallback;
    }
}