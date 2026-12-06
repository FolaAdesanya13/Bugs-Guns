using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct StatEntry
{
    public StatType stat;
    public float baseValue;
}

public class PlayerStats : MonoBehaviour
{
    [SerializeField] private StatEntry[] baseStats =
    {
        new StatEntry { stat = StatType.MoveSpeed, baseValue = 10f },
        new StatEntry { stat = StatType.FireRate, baseValue = 8f },
        new StatEntry { stat = StatType.Damage, baseValue = 5f },
        new StatEntry { stat = StatType.Range, baseValue = 100f }
    };

    private readonly Dictionary<StatType, float> baseValues = new();
    private readonly List<StatModiefiers> modifiers = new();
    private bool initialized;

    private void Awake()
    {
        InitializeBaseStats();
    }

    public float GetStat(StatType stat)
    {
        InitializeBaseStats();

        if (!baseValues.TryGetValue(stat, out float baseValue))
        {
            throw new System.ArgumentOutOfRangeException(nameof(stat), stat, "Unknown player stat.");
        }

        float flatTotal = 0f;
        float percentTotal = 0f;

        foreach (StatModiefiers modifier in modifiers)
        {
            if (modifier.stat != stat)
            {
                continue;
            }

            if (modifier.mode == ModifierMode.Flat)
            {
                flatTotal += modifier.value;
            }
            else if (modifier.mode == ModifierMode.PercentAdd)
            {
                percentTotal += modifier.value;
            }
        }

        return (baseValue + flatTotal) * (1f + percentTotal);
    }

    public void AddModifier(StatModiefiers modifier)
    {
        InitializeBaseStats();
        modifiers.Add(modifier);
    }

    public void RemoveModifiersFromSource(object source)
    {
        for (int i = modifiers.Count - 1; i >= 0; i--)
        {
            if (ReferenceEquals(modifiers[i].source, source))
            {
                modifiers.RemoveAt(i);
            }
        }
    }

    private void InitializeBaseStats()
    {
        if (initialized)
        {
            return;
        }

        baseValues[StatType.MoveSpeed] = 10f;
        baseValues[StatType.FireRate] = 8f;
        baseValues[StatType.Damage] = 5f;
        baseValues[StatType.Range] = 100f;

        var configuredStats = new HashSet<StatType>();
        if (baseStats != null)
        {
            foreach (StatEntry entry in baseStats)
            {
                if (!configuredStats.Add(entry.stat))
                {
                    Debug.LogWarning($"Duplicate base stat {entry.stat} on {name}; using its first configured value.", this);
                    continue;
                }

                baseValues[entry.stat] = entry.baseValue;
            }
        }

        initialized = true;
    }
}