public static class PlayerStatModifierFactory
{
    public static PlayerStatModifier Create(string sourceId, PlayerStatModifierDefinition definition)
    {
        return new PlayerStatModifier(sourceId, definition.Value, definition.ModifierType, definition.Order);
    }
}
