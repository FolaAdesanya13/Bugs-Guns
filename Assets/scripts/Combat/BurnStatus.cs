using UnityEngine;

[RequireComponent(typeof(EnemyHealth))]
public class BurnStatus : MonoBehaviour
{
    private EnemyHealth health;
    private float remaining;
    private float damagePerSecond;
    private float tickInterval;
    private float tickElapsed;

    public static void ApplyTo(EnemyHealth target, float duration, float dps, float interval)
    {
        if (target == null || target.IsDead()) return;
        if (duration <= 0f || dps <= 0f || interval <= 0f)
        {
            Debug.LogError("Burn duration, damage and tick interval must be positive.", target);
            return;
        }

        BurnStatus burn = target.GetComponent<BurnStatus>();
        if (burn == null) burn = target.gameObject.AddComponent<BurnStatus>();
        burn.Refresh(duration, dps, interval);
    }

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    private void Refresh(float duration, float dps, float interval)
    {
        remaining = Mathf.Max(remaining, duration);
        damagePerSecond = Mathf.Max(damagePerSecond, dps);
        tickInterval = interval;
    }

    private void Update()
    {
        float elapsed = Mathf.Min(Time.deltaTime, remaining);
        remaining -= elapsed;
        tickElapsed += elapsed;

        while (tickElapsed + 0.00001f >= tickInterval && !health.IsDead())
        {
            tickElapsed = Mathf.Max(0f, tickElapsed - tickInterval);
            health.TakeDamage(damagePerSecond * tickInterval);
        }

        if (remaining <= 0f || health.IsDead()) Destroy(this);
    }

    private void OnDisable()
    {
        remaining = 0f;
        tickElapsed = 0f;
        damagePerSecond = 0f;
        Destroy(this);
    }
}
