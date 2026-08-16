using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public sealed class InventoryDragVisual : MonoBehaviour
{
    [SerializeField] private Canvas rootCanvas;
    [SerializeField] private RectTransform dragRoot;
    [SerializeField] private Image dragIcon;
    [SerializeField] private Vector2 fallbackSize = new Vector2(100f, 100f);

    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        if (dragIcon != null)
        {
            dragIcon.raycastTarget = false;
        }

        Hide();
    }

    public void Show(Sprite iconSprite, Vector2 sourceSize)
    {
        if (dragRoot == null || dragIcon == null)
        {
            return;
        }

        dragIcon.raycastTarget = false;
        dragIcon.sprite = iconSprite;
        dragIcon.enabled = iconSprite != null;
        dragRoot.sizeDelta = sourceSize == Vector2.zero ? fallbackSize : sourceSize;
        gameObject.SetActive(true);
    }

    public void UpdatePosition(PointerEventData eventData)
    {
        if (eventData == null || rootCanvas == null || dragRoot == null)
        {
            return;
        }

        RectTransform canvasRect = rootCanvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
        {
            return;
        }

        dragRoot.localPosition = localPoint;
    }

    public void Hide()
    {
        if (dragIcon != null)
        {
            dragIcon.raycastTarget = false;
            dragIcon.sprite = null;
            dragIcon.enabled = false;
        }

        gameObject.SetActive(false);
    }
}
