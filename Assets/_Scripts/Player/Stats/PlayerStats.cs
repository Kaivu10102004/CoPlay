using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerStats : MonoBehaviour, IPlayerStatReader, IPlayerStatWriter
{
    [SerializeField] private PlayerStatsConfig config;

    private PlayerStatCollection statCollection;
    private bool isInitialized;

    public event Action<PlayerStatType, float> OnStatValueChanged;

    public float MoveSpeed
    {
        get => GetValue(PlayerStatType.MoveSpeed);
        set => SetBaseValue(PlayerStatType.MoveSpeed, value);
    }

    public float AttackDamage
    {
        get => GetValue(PlayerStatType.Attack);
        set => SetBaseValue(PlayerStatType.Attack, value);
    }

    public float Defend
    {
        get => GetValue(PlayerStatType.Resistance);
        set => SetBaseValue(PlayerStatType.Resistance, value);
    }

    public float moveSpeed
    {
        get => MoveSpeed;
        set => MoveSpeed = value;
    }

    public float attackDamage
    {
        get => AttackDamage;
        set => AttackDamage = value;
    }

    public float defend
    {
        get => Defend;
        set => Defend = value;
    }

    private void Awake()
    {
        EnsureInitialized();
        RaiseAllStatsChanged();
    }

    public float GetValue(PlayerStatType statType)
    {
        EnsureInitialized();
        return statCollection.GetValue(statType);
    }

    public float GetBaseValue(PlayerStatType statType)
    {
        EnsureInitialized();
        return statCollection.GetBaseValue(statType);
    }

    public void SetBaseValue(PlayerStatType statType, float value)
    {
        EnsureInitialized();
        statCollection.SetBaseValue(statType, value);
        RaiseStatChanged(statType);
    }

    public void AddModifier(PlayerStatType statType, PlayerStatModifier modifier)
    {
        EnsureInitialized();
        statCollection.AddModifier(statType, modifier);
        RaiseStatChanged(statType);
    }

    public void RemoveModifiersFromSource(string sourceId)
    {
        EnsureInitialized();

        if (!statCollection.RemoveModifiersFromSource(sourceId))
        {
            return;
        }

        RaiseAllStatsChanged();
    }

    private void EnsureInitialized()
    {
        if (isInitialized)
        {
            return;
        }

        if (config == null)
        {
            throw new InvalidOperationException(string.Format("{0} on {1} requires a {2} reference.", nameof(PlayerStats), name, nameof(PlayerStatsConfig)));
        }

        statCollection = new PlayerStatCollection(config.BaseStats);
        isInitialized = true;
    }

    private void RaiseAllStatsChanged()
    {
        PlayerStatType[] statTypes = (PlayerStatType[])Enum.GetValues(typeof(PlayerStatType));
        for (int i = 0; i < statTypes.Length; i++)
        {
            RaiseStatChanged(statTypes[i]);
        }
    }

    private void RaiseStatChanged(PlayerStatType statType)
    {
        if (OnStatValueChanged != null)
        {
            OnStatValueChanged(statType, statCollection.GetValue(statType));
        }
    }
}
