using System;
using UnityEngine;

public sealed class EquipmentStatApplier
{
    private readonly IPlayerStatWriter statWriter;
    private readonly IEquipmentSourceIdFactory sourceIdFactory;

    public EquipmentStatApplier(IPlayerStatWriter statWriter, IEquipmentSourceIdFactory sourceIdFactory)
    {
        this.statWriter = statWriter ?? throw new ArgumentNullException(nameof(statWriter));
        this.sourceIdFactory = sourceIdFactory ?? throw new ArgumentNullException(nameof(sourceIdFactory));
    }

    public void Apply(EquipmentItemDefinition item)
    {
        if (item == null || item.StatModifierSet == null)
        {
            return;
        }

        statWriter.ApplyModifierSet(CreateSourceId(item), item.StatModifierSet);
    }

    public void Remove(EquipmentItemDefinition item)
    {
        if (item == null)
        {
            return;
        }

        statWriter.RemoveModifiersFromSource(CreateSourceId(item));
    }

    private string CreateSourceId(EquipmentItemDefinition item)
    {
        return sourceIdFactory.Create(item.SlotType, item.ItemId);
    }
}
