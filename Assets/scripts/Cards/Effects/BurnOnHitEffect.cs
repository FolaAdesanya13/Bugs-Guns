using UnityEngine;

[CreateAssetMenu(menuName = "Cards/Effects/Burn On Hit")]
public class BurnOnHitEffect : CardEffect, IOnHitEffect
{
    [Min(0f)] public float duration = 3f;
    [Min(0f)] public float damagePerSecond = 10f;
    [Min(0.01f)] public float tickInterval = 0.5f;
    public GameObject hitVfxPrefab;

    public override void Apply(CardContext context)
    {
        context.HitEffects.Add(this);
    }

    public void OnHit(in HitContext context)
    {
        if (context.target == null || context.target.IsDead()) return;

        BurnStatus.ApplyTo(context.target, duration, damagePerSecond, tickInterval);
        if (hitVfxPrefab != null)
        {
            GameObject vfx = Instantiate(hitVfxPrefab, context.point, Quaternion.identity);
            Destroy(vfx, 1f);
        }
    }
}
