using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
public sealed class PlayerVitality : MonoBehaviour
{
    private PlayerStats playerStats;

    public event Action<float, float> OnHealthChanged;
    public event Action<float, float> OnShieldChanged;
    public event Action OnDied;

    public float CurrentHealth { get; private set; }
    public float CurrentShield { get; private set; }
    public bool IsDead { get; private set; }

    private void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
        RestoreToFull();
    }

    public float GetNetworkMaxHealthForSerialization()
    {
        return playerStats != null ? playerStats.GetValue(PlayerStatType.MaxHealth) : 1f;
    }

    /// <summary>
    /// Updates replicated health for non-owner puppets. Does not run on the authoritative local player.
    /// </summary>
    public void ApplyNetworkHealthMirror(float health, float shield, bool dead, float maxHealthDisplay)
    {
        bool wasDead = IsDead;
        CurrentHealth = health;
        CurrentShield = shield;
        IsDead = dead;

        float maxH = maxHealthDisplay > 0.01f ? maxHealthDisplay : GetNetworkMaxHealthForSerialization();
        float maxShieldDisplay = playerStats != null ? playerStats.GetValue(PlayerStatType.Shield) : 0f;

        OnHealthChanged?.Invoke(CurrentHealth, maxH);
        OnShieldChanged?.Invoke(CurrentShield, maxShieldDisplay);

        if (dead && !wasDead)
        {
            OnDied?.Invoke();
        }
    }

    public void RestoreToFull()
    {
        IsDead = false;
        CurrentHealth = playerStats.GetValue(PlayerStatType.MaxHealth);
        CurrentShield = playerStats.GetValue(PlayerStatType.Shield);
        NotifyStateChanged();
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        float maxHealth = playerStats.GetValue(PlayerStatType.MaxHealth);
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void AddShield(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        float maxShield = playerStats.GetValue(PlayerStatType.Shield);
        CurrentShield = Mathf.Min(maxShield, CurrentShield + amount);
        OnShieldChanged?.Invoke(CurrentShield, maxShield);
    }

    public void TakeDamage(DamageContext damageContext)
    {
        if (IsDead || damageContext.RawDamage <= 0f)
        {
            return;
        }

        float mitigatedDamage = CalculateMitigatedDamage(damageContext.RawDamage);
        float remainingDamage = ConsumeShield(mitigatedDamage);
        ApplyHealthDamage(remainingDamage);
    }

    private float CalculateMitigatedDamage(float rawDamage)
    {
        float resistance = Mathf.Clamp01(playerStats.GetValue(PlayerStatType.Resistance));
        return rawDamage * (1f - resistance);
    }

    private float ConsumeShield(float incomingDamage)
    {
        if (incomingDamage <= 0f)
        {
            return 0f;
        }

        if (CurrentShield <= 0f)
        {
            return incomingDamage;
        }

        float absorbedDamage = Mathf.Min(CurrentShield, incomingDamage);
        CurrentShield -= absorbedDamage;
        OnShieldChanged?.Invoke(CurrentShield, playerStats.GetValue(PlayerStatType.Shield));
        return incomingDamage - absorbedDamage;
    }

    private void ApplyHealthDamage(float incomingDamage)
    {
        if (incomingDamage <= 0f)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0f, CurrentHealth - incomingDamage);
        OnHealthChanged?.Invoke(CurrentHealth, playerStats.GetValue(PlayerStatType.MaxHealth));

        if (CurrentHealth > 0f)
        {
            return;
        }

        IsDead = true;
        OnDied?.Invoke();
    }

    private void NotifyStateChanged()
    {
        OnHealthChanged?.Invoke(CurrentHealth, playerStats.GetValue(PlayerStatType.MaxHealth));
        OnShieldChanged?.Invoke(CurrentShield, playerStats.GetValue(PlayerStatType.Shield));
    }
}
