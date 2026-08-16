using System;
using UnityEngine;

[Serializable]
public struct PlayerStatModifierDefinition
{
    [SerializeField] private PlayerStatType statType;
    [SerializeField] private float value;
    [SerializeField] private StatModifierType modifierType;
    [SerializeField] private int order;

    public PlayerStatModifierDefinition(PlayerStatType statType, float value, StatModifierType modifierType, int order = 0)
    {
        this.statType = statType;
        this.value = value;
        this.modifierType = modifierType;
        this.order = order;
    }

    public PlayerStatType StatType => statType;
    public float Value => value;
    public StatModifierType ModifierType => modifierType;
    public int Order => order;
}
