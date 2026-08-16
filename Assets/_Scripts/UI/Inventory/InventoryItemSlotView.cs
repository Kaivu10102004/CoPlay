using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public sealed class InventoryItemSlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject emptyState;
    [SerializeField] private GameObject equippedState;
    [SerializeField] private InventoryDragVisual dragVisual;
    [SerializeField] private float draggingAlpha = 0.35f;

    private CanvasGroup canvasGroup;
    private EquipmentInventoryCatalogSource inventorySource;
    private EquipmentItemDefinition itemDefinition;
    private bool isDragging;
    private float defaultAlpha = 1f;
    private int slotIndex = -1;

    public EquipmentItemDefinition ItemDefinition => itemDefinition;
    public EquipmentInventoryCatalogSource InventorySource => inventorySource;
    public bool HasItem => itemDefinition != null;
    public int SlotIndex => slotIndex;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        defaultAlpha = canvasGroup.alpha;
        ResolveDragVisualIfNeeded();
    }

    private void OnEnable()
    {
        ResolveDragVisualIfNeeded();
    }

    public void SetInventorySource(EquipmentInventoryCatalogSource newInventorySource)
    {
        inventorySource = newInventorySource;
    }

    public void SetDragVisual(InventoryDragVisual newDragVisual)
    {
        dragVisual = newDragVisual;
    }

    public void Bind(int newSlotIndex, EquipmentItemDefinition item, bool isEquipped)
    {
        slotIndex = newSlotIndex;
        itemDefinition = item;

        bool hasItem = item != null;
        if (iconImage != null)
        {
            iconImage.enabled = hasItem && item.HasIconSprite;
            iconImage.sprite = hasItem ? item.IconSprite : null;
            iconImage.preserveAspect = true;
        }

        if (emptyState != null)
        {
            emptyState.SetActive(!hasItem);
        }

        if (equippedState != null)
        {
            equippedState.SetActive(hasItem && isEquipped);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!HasItem)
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
            dragVisual.Show(itemDefinition.IconSprite, GetSlotSize());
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

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData == null || inventorySource == null || slotIndex < 0)
        {
            return;
        }

        GameObject draggedObject = eventData.pointerDrag;
        if (draggedObject == null)
        {
            return;
        }

        InventoryItemSlotView draggedInventorySlot = draggedObject.GetComponent<InventoryItemSlotView>();
        if (draggedInventorySlot != null)
        {
            if (draggedInventorySlot == this || !draggedInventorySlot.HasItem)
            {
                return;
            }

            if (draggedInventorySlot.inventorySource != inventorySource)
            {
                return;
            }

            inventorySource.TryMoveItem(draggedInventorySlot.SlotIndex, slotIndex);
            return;
        }

        EquipmentLoadoutSlotView draggedLoadoutSlot = draggedObject.GetComponent<EquipmentLoadoutSlotView>();
        if (draggedLoadoutSlot == null || !draggedLoadoutSlot.HasEquippedItem)
        {
            return;
        }

        if (inventorySource.IsSlotOccupied(slotIndex))
        {
            return;
        }

        draggedLoadoutSlot.TryMoveEquippedItemToInventorySlot(inventorySource, slotIndex);
    }

    private void ResolveDragVisualIfNeeded()
    {
        if (dragVisual != null)
        {
            return;
        }

        dragVisual = InventoryDragVisualLocator.FindInScene();
    }

    private Vector2 GetSlotSize()
    {
        RectTransform rectTransform = transform as RectTransform;
        return rectTransform != null ? rectTransform.rect.size : Vector2.zero;
    }
}
