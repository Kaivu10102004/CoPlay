using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
public sealed class PlayerEquipment : MonoBehaviour
{
    [SerializeField] private PlayerStats playerStats;

    private EquipmentLoadout loadout;
    private EquipmentStatApplier statApplier;
    private bool isInitialized;

    public event Action<EquipmentItemDefinition, EquipmentItemDefinition> OnItemEquipped;
    public event Action<EquipmentSlotType, EquipmentItemDefinition> OnItemUnequipped;
    public event Action OnLoadoutChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    public EquipmentItemDefinition GetEquippedItem(EquipmentSlotType slotType)
    {
        EnsureInitialized();
        return loadout.GetEquippedItem(slotType);
    }

    public bool IsEquipped(string itemId)
    {
        EnsureInitialized();

        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        EquipmentSlotType[] slotTypes = (EquipmentSlotType[])Enum.GetValues(typeof(EquipmentSlotType));
        for (int i = 0; i < slotTypes.Length; i++)
        {
            EquipmentItemDefinition equippedItem = loadout.GetEquippedItem(slotTypes[i]);
            if (equippedItem != null && string.Equals(equippedItem.ItemId, itemId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public void Equip(EquipmentItemDefinition item)
    {
        EnsureInitialized();

        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        EquipmentItemDefinition previousItem = loadout.GetEquippedItem(item.SlotType);
        if (ReferenceEquals(previousItem, item))
        {
            return;
        }

        if (previousItem != null)
        {
            statApplier.Remove(previousItem);
        }

        loadout.Equip(item);
        statApplier.Apply(item);
        RaiseItemEquipped(previousItem, item);
    }

    public EquipmentItemDefinition Unequip(EquipmentSlotType slotType)
    {
        EnsureInitialized();

        EquipmentItemDefinition removedItem = loadout.Unequip(slotType);
        if (removedItem == null)
        {
            return null;
        }

        statApplier.Remove(removedItem);
        RaiseItemUnequipped(slotType, removedItem);
        return removedItem;
    }

    private void EnsureInitialized()
    {
        if (isInitialized)
        {
            return;
        }

        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (playerStats == null)
        {
            throw new InvalidOperationException(string.Format("{0} on {1} requires a {2} reference.", nameof(PlayerEquipment), name, nameof(PlayerStats)));
        }

        loadout = new EquipmentLoadout();
        statApplier = new EquipmentStatApplier(playerStats, new EquipmentSourceIdFactory());
        isInitialized = true;
    }

    private void RaiseItemEquipped(EquipmentItemDefinition previousItem, EquipmentItemDefinition newItem)
    {
        if (OnItemEquipped != null)
        {
            OnItemEquipped(previousItem, newItem);
        }

        RaiseLoadoutChanged();
    }

    private void RaiseItemUnequipped(EquipmentSlotType slotType, EquipmentItemDefinition removedItem)
    {
        if (OnItemUnequipped != null)
        {
            OnItemUnequipped(slotType, removedItem);
        }

        RaiseLoadoutChanged();
    }

    private void RaiseLoadoutChanged()
    {
        if (OnLoadoutChanged != null)
        {
            OnLoadoutChanged();
        }
    }
}
