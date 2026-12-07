using System.Collections.Generic;
using UnityEngine;

public class PlayerHitEffects : MonoBehaviour
{
    private readonly List<IOnHitEffect> effects = new();
    public IReadOnlyList<IOnHitEffect> Effects => effects;

    public void Add(IOnHitEffect effect)
    {
        if (effect == null)
        {
            Debug.LogError("Cannot add a null on-hit effect.", this);
            return;
        }

        if (!effects.Contains(effect)) effects.Add(effect);
    }
}
