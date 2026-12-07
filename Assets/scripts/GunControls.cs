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

    public Vector3 GunPosition => gun != null ? gun.transform.position : transform.position;
    public Vector3 GunDirection => gun != null ? gun.transform.forward : transform.forward;

    public bool GetHit(out RaycastHit hit)
    {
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
        if (GetHit(out RaycastHit hit))
        {
            return hit.point;
        }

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
        if (Time.timeScale <= 0f)
        {
            isShooting = false;
            return;
        }

        if (!isShooting || Time.frameCount == CardSelectionUI.LastSelectionFrame || Time.time < nextShotTime)
        {
            return;
        }

        float fireRate = GetStat(StatType.FireRate, 8f);
        if (fireRate <= 0f)
        {
            return;
        }

        nextShotTime = Time.time + 1f / fireRate;
        ShootOnce();
    }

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
        AudioManager.Instance?.PlayGunshot();
        if (!GetHit(out RaycastHit hit))
        {
            return;
        }

        EnemyHealth target = hit.collider.GetComponentInParent<EnemyHealth>();
        if (target != null)
        {
            float damage = GetStat(StatType.Damage, 5f);
            target.TakeDamage(damage);
            if (!target.IsDead() && hitEffects != null)
            {
                var context = new HitContext(target, hit.point, damage);
                foreach (IOnHitEffect effect in hitEffects.Effects)
                    effect.OnHit(in context);
            }
        }
        else {
            Breakable furniture = hit.collider.GetComponentInParent<Breakable>();

            if(furniture != null) {
                furniture.Break();
            }
        }

        if (impactEffect != null)
        {
            GameObject impact = Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
            Destroy(impact, 0.4f);
        }
    }

    private float GetStat(StatType stat, float fallback)
    {
        return playerStats != null ? playerStats.GetStat(stat) : fallback;
    }
}
