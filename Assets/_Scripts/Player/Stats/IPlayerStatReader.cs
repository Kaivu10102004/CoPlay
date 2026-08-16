public interface IPlayerStatReader
{
    float GetValue(PlayerStatType statType);
    float GetBaseValue(PlayerStatType statType);
}
