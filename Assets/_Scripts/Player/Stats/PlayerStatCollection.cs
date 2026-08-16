using System;
using System.Collections.Generic;

public sealed class PlayerStatCollection
{
    private readonly Dictionary<PlayerStatType, PlayerStat> stats = new Dictionary<PlayerStatType, PlayerStat>();

    public PlayerStatCollection(PlayerStatDefinition[] definitions)
    {
        for (int i = 0; i < definitions.Length; i++)
        {
            PlayerStatDefinition definition = definitions[i];
            stats[definition.StatType] = new PlayerStat(definition.BaseValue);
        }
    }

    public float GetValue(PlayerStatType statType)
    {
        return GetStat(statType).Value;
    }

    public float GetBaseValue(PlayerStatType statType)
    {
        return GetStat(statType).BaseValue;
    }

    public void SetBaseValue(PlayerStatType statType, float value)
    {
        GetStat(statType).SetBaseValue(value);
    }

    public void AddModifier(PlayerStatType statType, PlayerStatModifier modifier)
    {
        GetStat(statType).AddModifier(modifier);
    }

    public bool RemoveModifiersFromSource(string sourceId)
    {
        bool removedAnyModifier = false;

        foreach (PlayerStat stat in stats.Values)
        {
            removedAnyModifier |= stat.RemoveModifiersFromSource(sourceId);
        }

        return removedAnyModifier;
    }

    private PlayerStat GetStat(PlayerStatType statType)
    {
        if (stats.TryGetValue(statType, out PlayerStat stat))
        {
            return stat;
        }

        throw new ArgumentOutOfRangeException(nameof(statType), statType, "Player stat is not configured.");
    }
}
