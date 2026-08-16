using System;

[Serializable]
public sealed class PlayerStatModifier
{
    public PlayerStatModifier(string sourceId, float value, StatModifierType modifierType, int order = 0)
    {
        SourceId = sourceId;
        Value = value;
        ModifierType = modifierType;
        Order = order;
    }

    public string SourceId { get; }
    public float Value { get; }
    public StatModifierType ModifierType { get; }
    public int Order { get; }
}
