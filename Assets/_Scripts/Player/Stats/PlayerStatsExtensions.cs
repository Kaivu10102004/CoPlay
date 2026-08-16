public static class PlayerStatsExtensions
{
    public static void ApplyModifierSet(this IPlayerStatWriter statWriter, string sourceId, PlayerStatModifierSet modifierSet)
    {
        if (statWriter == null || modifierSet == null)
        {
            return;
        }

        PlayerStatModifierDefinition[] modifierDefinitions = modifierSet.Modifiers;
        for (int i = 0; i < modifierDefinitions.Length; i++)
        {
            PlayerStatModifierDefinition definition = modifierDefinitions[i];
            statWriter.AddModifier(definition.StatType, PlayerStatModifierFactory.Create(sourceId, definition));
        }
    }
}
