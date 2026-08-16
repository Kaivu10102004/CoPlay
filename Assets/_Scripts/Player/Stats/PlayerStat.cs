using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PlayerStat
{
    private readonly List<PlayerStatModifier> modifiers = new List<PlayerStatModifier>();

    [SerializeField] private float baseValue;

    public PlayerStat(float baseValue)
    {
        this.baseValue = baseValue;
    }

    public float BaseValue => baseValue;
    public float Value => CalculateFinalValue();

    public void SetBaseValue(float value)
    {
        baseValue = value;
    }

    public void AddModifier(PlayerStatModifier modifier)
    {
        if (modifier == null)
        {
            return;
        }

        modifiers.Add(modifier);
        modifiers.Sort(CompareModifierOrder);
    }

    public bool RemoveModifiersFromSource(string sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return false;
        }

        int removedCount = modifiers.RemoveAll(modifier => modifier.SourceId == sourceId);
        return removedCount > 0;
    }

    private float CalculateFinalValue()
    {
        float finalValue = baseValue;
        float additivePercent = 0f;

        for (int i = 0; i < modifiers.Count; i++)
        {
            PlayerStatModifier modifier = modifiers[i];

            switch (modifier.ModifierType)
            {
                case StatModifierType.Flat:
                    finalValue += modifier.Value;
                    break;
                case StatModifierType.PercentAdd:
                    additivePercent += modifier.Value;
                    break;
                case StatModifierType.PercentMultiply:
                    finalValue *= 1f + modifier.Value;
                    break;
            }
        }

        finalValue *= 1f + additivePercent;
        return Mathf.Max(0f, finalValue);
    }

    private static int CompareModifierOrder(PlayerStatModifier left, PlayerStatModifier right)
    {
        return left.Order.CompareTo(right.Order);
    }
}
