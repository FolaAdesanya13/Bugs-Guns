using System.Collections.Generic;
using UnityEngine;

// Serializable entries allow base stats to be configured
// through the Unity Inspector.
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

    // Separate the original stat values from modifiers acquired
    // throughout the game so upgrades do not overwrite base stats.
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

        // Separate fixed numerical increases from percentage increases.
        float flatTotal = 0f;
        float percentTotal = 0f;

        foreach (StatModiefiers modifier in modifiers)
        {
            // Only consider modifiers that affect the requested stat.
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

        // Apply fixed increases first, then the combined percentage.
        // For example, base damage of 5 with a flat increase of 2
        // and a 20% increase results in (5 + 2) * 1.2 = 8.4.
        // Adding percentage modifiers together prevents them from
        // multiplying independently with every acquired upgrade.
        return (baseValue + flatTotal) * (1f + percentTotal);
    }

    // Store newly acquired modifiers so different cards can
    // affect the same stat without replacing previous upgrades.
    public void AddModifier(StatModiefiers modifier)
    {
        InitializeBaseStats();
        modifiers.Add(modifier);
    }

    public void RemoveModifiersFromSource(object source)
    {
        // Iterate backward so removing an entry does not
        // cause subsequent entries to be skipped.
        for (int i = modifiers.Count - 1; i >= 0; i--)
        {
            // Identify modifiers by their original source.
            if (ReferenceEquals(modifiers[i].source, source))
            {
                modifiers.RemoveAt(i);
            }
        }
    }

    private void InitializeBaseStats()
    {
        // Initialize only once so retrieving a stat does not
        // repeatedly rebuild the base stat dictionary.
        if (initialized)
        {
            return;
        }

        // Provide default values for all supported stats.
        baseValues[StatType.MoveSpeed] = 10f;
        baseValues[StatType.FireRate] = 8f;
        baseValues[StatType.Damage] = 5f;
        baseValues[StatType.Range] = 100f;

        // Override defaults with Inspector values.
        // Use a HashSet to detect duplicate stat configurations.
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