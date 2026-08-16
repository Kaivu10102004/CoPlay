using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EquipmentInventoryGridPresenter : MonoBehaviour
{
    [SerializeField] private EquipmentInventoryCatalogSource inventorySource;
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private InventoryItemSlotView slotPrefab;
    [SerializeField] private InventoryDragVisual dragVisual;
    [SerializeField] private int minimumSlotCount = 36;

    private readonly List<InventoryItemSlotView> slotViews = new List<InventoryItemSlotView>();

    private void OnEnable()
    {
        ResolveDependenciesIfNeeded();
        SubscribeToChanges();
        Refresh();
    }

    private void OnDisable()
    {
        UnsubscribeFromChanges();
    }

    [ContextMenu("Refresh Inventory UI")]
    public void Refresh()
    {
        ResolveDependenciesIfNeeded();
        ResolveDragVisualIfNeeded();
        HideTemplateSlotIfNeeded();

        if (inventorySource == null)
        {
            return;
        }

        inventorySource.EnsureCapacity(minimumSlotCount);
        EnsureSlotCount(inventorySource.SlotCount);

        for (int i = 0; i < slotViews.Count; i++)
        {
            InventoryItemSlotView slotView = slotViews[i];
            if (slotView == null)
            {
                continue;
            }

            slotView.SetInventorySource(inventorySource);
            slotView.SetDragVisual(dragVisual);

            bool isVisible = i < inventorySource.SlotCount && inventorySource.IsSlotVisible(i);
            if (!isVisible)
            {
                slotView.Bind(i, null, false);
                slotView.gameObject.SetActive(false);
                continue;
            }

            slotView.Bind(i, inventorySource.GetItemAt(i), false);
            slotView.gameObject.SetActive(true);
        }
    }

    private void EnsureSlotCount(int requiredSlotCount)
    {
        RebuildSlotCache();

        if (contentRoot == null || slotPrefab == null)
        {
            return;
        }

        for (int i = slotViews.Count; i < requiredSlotCount; i++)
        {
            InventoryItemSlotView instance = Instantiate(slotPrefab, contentRoot);
            instance.name = string.Format("InventorySlot_{0:00}", i);
            instance.gameObject.SetActive(true);
            instance.SetInventorySource(inventorySource);
            instance.SetDragVisual(dragVisual);
            slotViews.Add(instance);
        }
    }

    private void RebuildSlotCache()
    {
        slotViews.Clear();

        if (contentRoot == null)
        {
            return;
        }

        InventoryItemSlotView[] childSlots = contentRoot.GetComponentsInChildren<InventoryItemSlotView>(true);
        for (int i = 0; i < childSlots.Length; i++)
        {
            InventoryItemSlotView slotView = childSlots[i];
            if (slotView == slotPrefab)
            {
                continue;
            }

            slotViews.Add(slotView);
        }
    }

    private void HideTemplateSlotIfNeeded()
    {
        if (slotPrefab == null || contentRoot == null)
        {
            return;
        }

        if (slotPrefab.transform.parent != contentRoot)
        {
            return;
        }

        slotPrefab.gameObject.SetActive(false);
    }

    private void ResolveDependenciesIfNeeded()
    {
        if (inventorySource == null)
        {
            inventorySource = GetComponentInParent<EquipmentInventoryCatalogSource>();
            if (inventorySource == null)
            {
                inventorySource = FindFirstObjectByType<EquipmentInventoryCatalogSource>(FindObjectsInactive.Include);
            }
        }

        if (contentRoot == null)
        {
            contentRoot = transform as RectTransform;
        }

        if (slotPrefab == null)
        {
            slotPrefab = GetComponentInChildren<InventoryItemSlotView>(true);
        }
    }

    private void ResolveDragVisualIfNeeded()
    {
        if (dragVisual != null)
        {
            return;
        }

        dragVisual = InventoryDragVisualLocator.FindInScene();
    }

    private void SubscribeToChanges()
    {
        if (inventorySource == null)
        {
            return;
        }

        inventorySource.OnInventoryChanged -= Refresh;
        inventorySource.OnInventoryChanged += Refresh;
        inventorySource.OnFilterChanged -= Refresh;
        inventorySource.OnFilterChanged += Refresh;
    }

    private void UnsubscribeFromChanges()
    {
        if (inventorySource == null)
        {
            return;
        }

        inventorySource.OnInventoryChanged -= Refresh;
        inventorySource.OnFilterChanged -= Refresh;
    }
}
