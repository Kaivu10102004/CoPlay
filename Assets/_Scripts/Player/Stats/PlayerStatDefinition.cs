using System;
using UnityEngine;

[Serializable]
public struct PlayerStatDefinition
{
    [SerializeField] private PlayerStatType statType;
    [SerializeField] private float baseValue;

    public PlayerStatDefinition(PlayerStatType statType, float baseValue)
    {
        this.statType = statType;
        this.baseValue = baseValue;
    }

    public PlayerStatType StatType => statType;
    public float BaseValue => baseValue;
}
