using System;

public sealed class EquipmentSourceIdFactory : IEquipmentSourceIdFactory
{
    private const string SourcePrefix = "equipment";

    public string Create(EquipmentSlotType slotType, string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            throw new ArgumentException("Equipment item id cannot be null or empty.", nameof(itemId));
        }

        return string.Format("{0}:{1}:{2}", SourcePrefix, slotType, itemId);
    }
}
