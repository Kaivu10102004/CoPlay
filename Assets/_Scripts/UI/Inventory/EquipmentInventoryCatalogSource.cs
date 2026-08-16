using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EquipmentInventoryCatalogSource : MonoBehaviour
{
    [SerializeField] private EquipmentCatalog equipmentCatalog;
    [SerializeField] private bool sortByDisplayName = true;

    private readonly List<EquipmentItemDefinition> slotItems = new List<EquipmentItemDefinition>();
    private EquipmentSlotType? activeSlotFilter;
    private bool isInitialized;

    public event Action OnFilterChanged;
    public event Action OnInventoryChanged;

    public int SlotCount
    {
        get
        {
            EnsureInitialized();
            return slotItems.Count;
        }
    }

    public void EnsureCapacity(int requiredSlotCount)
    {
        EnsureInitialized();
        if (requiredSlotCount <= slotItems.Count)
        {
            return;
        }

        int slotsToAdd = requiredSlotCount - slotItems.Count;
        for (int i = 0; i < slotsToAdd; i++)
        {
            slotItems.Add(null);
        }
    }

    public EquipmentItemDefinition GetItemAt(int slotIndex)
    {
        EnsureInitialized();
        return IsValidSlotIndex(slotIndex) ? slotItems[slotIndex] : null;
    }

    public bool IsSlotOccupied(int slotIndex)
    {
        return GetItemAt(slotIndex) != null;
    }

    public bool IsSlotVisible(int slotIndex)
    {
        EnsureInitialized();
        if (!IsValidSlotIndex(slotIndex))
        {
            return false;
        }

        EquipmentItemDefinition item = slotItems[slotIndex];
        if (item == null || !activeSlotFilter.HasValue)
        {
            return true;
        }

        return item.SlotType == activeSlotFilter.Value;
    }

    public bool TryMoveItem(int fromSlotIndex, int toSlotIndex)
    {
        EnsureInitialized();
        if (!IsValidSlotIndex(fromSlotIndex) || !IsValidSlotIndex(toSlotIndex))
        {
            return false;
        }

        if (fromSlotIndex == toSlotIndex)
        {
            return true;
        }

        EquipmentItemDefinition sourceItem = slotItems[fromSlotIndex];
        if (sourceItem == null)
        {
            return false;
        }

        EquipmentItemDefinition targetItem = slotItems[toSlotIndex];
        slotItems[toSlotIndex] = sourceItem;
        slotItems[fromSlotIndex] = targetItem;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public void SetItem(int slotIndex, EquipmentItemDefinition item)
    {
        EnsureInitialized();
        if (slotIndex < 0)
        {
            return;
        }

        EnsureCapacity(slotIndex + 1);
        slotItems[slotIndex] = item;
        OnInventoryChanged?.Invoke();
    }

    public EquipmentItemDefinition RemoveItemAt(int slotIndex)
    {
        EnsureInitialized();
        if (!IsValidSlotIndex(slotIndex))
        {
            return null;
        }

        EquipmentItemDefinition removedItem = slotItems[slotIndex];
        if (removedItem == null)
        {
            return null;
        }

        slotItems[slotIndex] = null;
        OnInventoryChanged?.Invoke();
        return removedItem;
    }

    public int StoreItem(EquipmentItemDefinition item)
    {
        EnsureInitialized();
        if (item == null)
        {
            return -1;
        }

        for (int i = 0; i < slotItems.Count; i++)
        {
            if (slotItems[i] != null)
            {
                continue;
            }

            slotItems[i] = item;
            OnInventoryChanged?.Invoke();
            return i;
        }

        slotItems.Add(item);
        OnInventoryChanged?.Invoke();
        return slotItems.Count - 1;
    }

    public void SetFilter(EquipmentSlotType slotType)
    {
        if (activeSlotFilter == slotType)
        {
            return;
        }

        activeSlotFilter = slotType;
        OnFilterChanged?.Invoke();
    }

    public void ClearFilter()
    {
        if (!activeSlotFilter.HasValue)
        {
            return;
        }

        activeSlotFilter = null;
        OnFilterChanged?.Invoke();
    }

    private void EnsureInitialized()
    {
        if (isInitialized)
        {
            return;
        }

        BuildInitialSlots();
        isInitialized = true;
    }

    private void BuildInitialSlots()
    {
        slotItems.Clear();

        if (equipmentCatalog == null || equipmentCatalog.Items == null)
        {
            return;
        }

        List<EquipmentItemDefinition> initialItems = new List<EquipmentItemDefinition>(equipmentCatalog.Items.Length);
        EquipmentItemDefinition[] catalogItems = equipmentCatalog.Items;
        for (int i = 0; i < catalogItems.Length; i++)
        {
            EquipmentItemDefinition item = catalogItems[i];
            if (item == null)
            {
                continue;
            }

            initialItems.Add(item);
        }

        if (sortByDisplayName)
        {
            initialItems.Sort(CompareByDisplayName);
        }

        slotItems.AddRange(initialItems);
    }

    private bool IsValidSlotIndex(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < slotItems.Count;
    }

    private static int CompareByDisplayName(EquipmentItemDefinition left, EquipmentItemDefinition right)
    {
        string leftName = left != null ? left.DisplayName : string.Empty;
        string rightName = right != null ? right.DisplayName : string.Empty;
        return string.Compare(leftName, rightName, StringComparison.OrdinalIgnoreCase);
    }
}
