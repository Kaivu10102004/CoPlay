using System;
using System.Collections.Generic;

[Serializable]
public sealed class EquipmentLoadout
{
    private readonly Dictionary<EquipmentSlotType, EquipmentSlotState> slotStates;

    public EquipmentLoadout()
    {
        slotStates = CreateDefaultSlotStates();
    }

    public EquipmentItemDefinition GetEquippedItem(EquipmentSlotType slotType)
    {
        return GetSlotState(slotType).EquippedItem;
    }

    public EquipmentItemDefinition Equip(EquipmentItemDefinition item)
    {
        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        EquipmentSlotState slotState = GetSlotState(item.SlotType);
        EquipmentItemDefinition previousItem = slotState.EquippedItem;
        slotState.Equip(item);
        return previousItem;
    }

    public EquipmentItemDefinition Unequip(EquipmentSlotType slotType)
    {
        return GetSlotState(slotType).Unequip();
    }

    public bool HasEquippedItem(EquipmentSlotType slotType)
    {
        return GetEquippedItem(slotType) != null;
    }

    private EquipmentSlotState GetSlotState(EquipmentSlotType slotType)
    {
        if (slotStates.TryGetValue(slotType, out EquipmentSlotState slotState))
        {
            return slotState;
        }

        throw new ArgumentOutOfRangeException(nameof(slotType), slotType, "Equipment slot is not configured.");
    }

    private static Dictionary<EquipmentSlotType, EquipmentSlotState> CreateDefaultSlotStates()
    {
        EquipmentSlotType[] slotTypes = (EquipmentSlotType[])Enum.GetValues(typeof(EquipmentSlotType));
        Dictionary<EquipmentSlotType, EquipmentSlotState> states = new Dictionary<EquipmentSlotType, EquipmentSlotState>(slotTypes.Length);
        for (int i = 0; i < slotTypes.Length; i++)
        {
            EquipmentSlotType slotType = slotTypes[i];
            states[slotType] = new EquipmentSlotState(slotType);
        }

        return states;
    }
}
