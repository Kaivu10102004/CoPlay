using Photon.Pun;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public sealed class EquipmentLoadoutSlotView : MonoBehaviour, IDropHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private EquipmentSlotType slotType;
    [SerializeField] private PlayerEquipment playerEquipment;
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject emptyState;
    [SerializeField] private InventoryDragVisual dragVisual;
    [SerializeField] private float draggingAlpha = 0.35f;

    private CanvasGroup canvasGroup;
    private EquipmentItemDefinition equippedItem;
    private bool isDragging;
    private float defaultAlpha = 1f;

    public EquipmentSlotType SlotType => slotType;
    public EquipmentItemDefinition EquippedItem => equippedItem;
    public bool HasEquippedItem => equippedItem != null;

    /// <summary>
    /// Clears cached <see cref="PlayerEquipment"/> and re-binds to the correct local avatar after Photon spawn / room join.
    /// </summary>
    public static void InvalidateAllCachedPlayerEquipmentBindings()
    {
        EquipmentLoadoutSlotView[] slots = Object.FindObjectsByType<EquipmentLoadoutSlotView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null)
            {
                slots[i].InvalidateCachedPlayerEquipmentAndRefresh();
            }
        }
    }

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        defaultAlpha = canvasGroup.alpha;
        ResolvePlayerEquipmentIfNeeded();
        ResolveDragVisualIfNeeded();
    }

    private void OnEnable()
    {
        ResolvePlayerEquipmentIfNeeded();
        ResolveDragVisualIfNeeded();
        Subscribe();
        Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    public void OnDrop(PointerEventData eventData)
    {
        ResolvePlayerEquipmentIfNeeded();

        if (eventData == null || playerEquipment == null)
        {
            return;
        }

        GameObject draggedObject = eventData.pointerDrag;
        if (draggedObject == null)
        {
            return;
        }

        InventoryItemSlotView draggedSlot = draggedObject.GetComponent<InventoryItemSlotView>();
        if (draggedSlot == null || !draggedSlot.HasItem)
        {
            return;
        }

        EquipmentItemDefinition item = draggedSlot.ItemDefinition;
        if (item.SlotType != slotType)
        {
            return;
        }

        EquipmentInventoryCatalogSource source = draggedSlot.InventorySource;
        if (source == null)
        {
            return;
        }

        EquipmentItemDefinition inventoryItem = source.RemoveItemAt(draggedSlot.SlotIndex);
        if (inventoryItem == null)
        {
            return;
        }

        EquipmentItemDefinition previousEquippedItem = playerEquipment.GetEquippedItem(slotType);
        playerEquipment.Equip(inventoryItem);

        if (previousEquippedItem != null)
        {
            source.SetItem(draggedSlot.SlotIndex, previousEquippedItem);
        }

        Refresh();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData == null || playerEquipment == null)
        {
            return;
        }

        if (eventData.button != PointerEventData.InputButton.Right)
        {
            return;
        }

        playerEquipment.Unequip(slotType);
        Refresh();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!HasEquippedItem)
        {
            isDragging = false;
            return;
        }

        ResolveDragVisualIfNeeded();

        isDragging = true;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = draggingAlpha;

        if (dragVisual != null)
        {
            dragVisual.Show(equippedItem.IconSprite, GetSlotSize());
            dragVisual.UpdatePosition(eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || dragVisual == null)
        {
            return;
        }

        dragVisual.UpdatePosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        isDragging = false;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = defaultAlpha;

        if (dragVisual != null)
        {
            dragVisual.Hide();
        }
    }

    public bool TryMoveEquippedItemToInventorySlot(EquipmentInventoryCatalogSource inventorySource, int slotIndex)
    {
        ResolvePlayerEquipmentIfNeeded();
        if (playerEquipment == null || inventorySource == null || slotIndex < 0)
        {
            return false;
        }

        if (!HasEquippedItem || inventorySource.IsSlotOccupied(slotIndex))
        {
            return false;
        }

        EquipmentItemDefinition removedItem = playerEquipment.Unequip(slotType);
        if (removedItem == null)
        {
            return false;
        }

        inventorySource.SetItem(slotIndex, removedItem);
        return true;
    }

    [ContextMenu("Refresh Loadout Slot")]
    public void Refresh()
    {
        ResolvePlayerEquipmentIfNeeded();
        equippedItem = playerEquipment != null
            ? playerEquipment.GetEquippedItem(slotType)
            : null;

        bool hasItem = equippedItem != null;
        if (iconImage != null)
        {
            iconImage.enabled = hasItem && equippedItem.HasIconSprite;
            iconImage.sprite = hasItem ? equippedItem.IconSprite : null;
            iconImage.preserveAspect = true;
        }

        if (emptyState != null)
        {
            emptyState.SetActive(!hasItem);
        }
    }

    private void ResolvePlayerEquipmentIfNeeded()
    {
        if (playerEquipment != null)
        {
            if (!PhotonNetwork.InRoom || PlayerEquipmentResolver.IsAuthoritativeLocalPlayerEquipment(playerEquipment))
            {
                return;
            }

            playerEquipment = null;
        }

        playerEquipment = GetComponentInParent<PlayerEquipment>();
        if (playerEquipment != null)
        {
            return;
        }

        playerEquipment = PlayerEquipmentResolver.FindLocalPlayerEquipment();
    }

    private void InvalidateCachedPlayerEquipmentAndRefresh()
    {
        Unsubscribe();
        playerEquipment = null;
        ResolvePlayerEquipmentIfNeeded();
        Subscribe();
        Refresh();
    }

    private void ResolveDragVisualIfNeeded()
    {
        if (dragVisual != null)
        {
            return;
        }

        dragVisual = InventoryDragVisualLocator.FindInScene();
    }

    private void Subscribe()
    {
        if (playerEquipment == null)
        {
            return;
        }

        playerEquipment.OnLoadoutChanged -= Refresh;
        playerEquipment.OnLoadoutChanged += Refresh;
    }

    private void Unsubscribe()
    {
        if (playerEquipment == null)
        {
            return;
        }

        playerEquipment.OnLoadoutChanged -= Refresh;
    }

    private Vector2 GetSlotSize()
    {
        RectTransform rectTransform = transform as RectTransform;
        return rectTransform != null ? rectTransform.rect.size : Vector2.zero;
    }
}
