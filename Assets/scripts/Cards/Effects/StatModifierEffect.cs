using UnityEngine;

[CreateAssetMenu(menuName = "Cards/Effects/Stat Modifier")]
public class StatModifierEffect : CardEffect
{
    public StatType stat;
    public ModifierMode mode;
    public float value;

    public override void Apply(CardContext context)
    {
        context.Stats.AddModifier(new StatModiefiers
        {
            stat = stat,
            mode = mode,
            value = value,
            source = this
        });
    }
}
