using UnityEngine;

[CreateAssetMenu(fileName = "PlayerStatsConfig", menuName = "Game/Player/Stats Config")]
public sealed class PlayerStatsConfig : ScriptableObject
{
    [SerializeField] private PlayerStatDefinition[] baseStats =
    {
        new PlayerStatDefinition(PlayerStatType.MaxHealth, 100f),
        new PlayerStatDefinition(PlayerStatType.Shield, 0f),
        new PlayerStatDefinition(PlayerStatType.Attack, 20f),
        new PlayerStatDefinition(PlayerStatType.Resistance, 0f),
        new PlayerStatDefinition(PlayerStatType.MoveSpeed, 1f),
        new PlayerStatDefinition(PlayerStatType.LifeSteal, 0f)
    };

    public PlayerStatDefinition[] BaseStats => baseStats;
}
