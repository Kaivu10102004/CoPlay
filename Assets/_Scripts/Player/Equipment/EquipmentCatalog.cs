using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EquipmentCatalog", menuName = "Game/Player/Equipment Catalog")]
public sealed class EquipmentCatalog : ScriptableObject
{
    [SerializeField] private EquipmentItemDefinition[] items = Array.Empty<EquipmentItemDefinition>();

    private readonly Dictionary<string, EquipmentItemDefinition> itemsById = new Dictionary<string, EquipmentItemDefinition>(StringComparer.Ordinal);
    private bool isCacheBuilt;

    public EquipmentItemDefinition[] Items => items;

    public bool TryGetItem(string itemId, out EquipmentItemDefinition item)
    {
        BuildCacheIfNeeded();
        return itemsById.TryGetValue(itemId, out item);
    }

    public EquipmentItemDefinition GetItemOrDefault(string itemId)
    {
        return TryGetItem(itemId, out EquipmentItemDefinition item) ? item : null;
    }

    public void SetItems(EquipmentItemDefinition[] newItems)
    {
        items = newItems ?? Array.Empty<EquipmentItemDefinition>();
        InvalidateCache();
    }

    private void OnValidate()
    {
        InvalidateCache();
        ValidateDuplicateIds();
    }

    private void BuildCacheIfNeeded()
    {
        if (isCacheBuilt)
        {
            return;
        }

        itemsById.Clear();
        for (int i = 0; i < items.Length; i++)
        {
            EquipmentItemDefinition item = items[i];
            if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
            {
                continue;
            }

            itemsById[item.ItemId] = item;
        }

        isCacheBuilt = true;
    }

    private void InvalidateCache()
    {
        isCacheBuilt = false;
        itemsById.Clear();
    }

    private void ValidateDuplicateIds()
    {
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < items.Length; i++)
        {
            EquipmentItemDefinition item = items[i];
            if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
            {
                continue;
            }

            if (!ids.Add(item.ItemId))
            {
                Debug.LogWarning(string.Format("Duplicate equipment item id '{0}' found in catalog '{1}'.", item.ItemId, name), this);
            }
        }
    }
}
