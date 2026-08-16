using System;
using UnityEngine;

[Serializable]
public sealed class EquipmentSlotState
{
    [SerializeField] private EquipmentSlotType slotType;
    [SerializeField] private EquipmentItemDefinition equippedItem;

    public EquipmentSlotState(EquipmentSlotType slotType)
    {
        this.slotType = slotType;
    }

    public EquipmentSlotType SlotType => slotType;
    public EquipmentItemDefinition EquippedItem => equippedItem;
    public bool IsEmpty => equippedItem == null;

    public void Equip(EquipmentItemDefinition item)
    {
        equippedItem = item;
    }

    public EquipmentItemDefinition Unequip()
    {
        EquipmentItemDefinition previousItem = equippedItem;
        equippedItem = null;
        return previousItem;
    }
}
