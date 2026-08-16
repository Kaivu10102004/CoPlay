public interface IPlayerStatWriter
{
    void SetBaseValue(PlayerStatType statType, float value);
    void AddModifier(PlayerStatType statType, PlayerStatModifier modifier);
    void RemoveModifiersFromSource(string sourceId);
}
