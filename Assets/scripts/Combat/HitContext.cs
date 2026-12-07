using UnityEngine;

public readonly struct HitContext
{
    public readonly EnemyHealth target;
    public readonly Vector3 point;
    public readonly float damage;

    public HitContext(EnemyHealth target, Vector3 point, float damage)
    {
        this.target = target;
        this.point = point;
        this.damage = damage;
    }
}
