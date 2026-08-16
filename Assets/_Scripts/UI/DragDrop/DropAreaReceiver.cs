using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DropAreaReceiver : MonoBehaviour
{
    [Header("UI Placement")]
    public RectTransform placementRoot;
    public Vector2 placedItemSize = new Vector2(100f, 100f);

    [Header("World Spawn")]
    public Camera worldCamera;
    public Transform worldSpawnRoot;
    public float worldSpawnZ = 0f;
    public Collider2D worldSpawnBounds;
    public Vector2 worldSpawnOffset;
    public float multiSpawnRadius = 0.6f;

    private RectTransform dropAreaRect;
    private Canvas rootCanvas;
    private int pendingWorldSpawnCount = 1;

    void Awake()
    {
        dropAreaRect = GetComponent<RectTransform>();
        rootCanvas = GetComponentInParent<Canvas>();

        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }
    }

    public void SetPendingSpawnCount(int spawnCount)
    {
        pendingWorldSpawnCount = Mathf.Max(1, spawnCount);
    }

    public bool TryPlaceItem(PointerEventData eventData, GameObject placedItemPrefab, Sprite fallbackSprite, string itemName)
    {
        if (dropAreaRect == null || rootCanvas == null)
        {
            Debug.LogWarning("DropAreaReceiver is missing drop area or canvas reference.", this);
            return false;
        }

        if (!RectTransformUtility.RectangleContainsScreenPoint(dropAreaRect, eventData.position, eventData.pressEventCamera))
        {
            return false;
        }

        if (ShouldSpawnInWorld(placedItemPrefab))
        {
            return TrySpawnWorldObject(eventData, placedItemPrefab, pendingWorldSpawnCount);
        }

        return TryPlaceUiItem(eventData, placedItemPrefab, fallbackSprite, itemName);
    }

    private bool TryPlaceUiItem(PointerEventData eventData, GameObject placedItemPrefab, Sprite fallbackSprite, string itemName)
    {
        if (placementRoot == null)
        {
            Debug.LogWarning("DropAreaReceiver is missing placementRoot reference.", this);
            return false;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(placementRoot, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
        {
            return false;
        }

        GameObject placedItem;

        if (placedItemPrefab != null)
        {
            placedItem = Instantiate(placedItemPrefab, placementRoot);
        }
        else
        {
            placedItem = CreateFallbackPlacedItem(itemName, fallbackSprite);
            placedItem.transform.SetParent(placementRoot, false);
        }

        RectTransform placedRect = placedItem.GetComponent<RectTransform>();
        if (placedRect == null)
        {
            placedRect = placedItem.AddComponent<RectTransform>();
        }

        placedRect.anchoredPosition = localPoint;

        if (placedRect.sizeDelta == Vector2.zero)
        {
            placedRect.sizeDelta = placedItemSize;
        }

        return true;
    }

    private bool TrySpawnWorldObject(PointerEventData eventData, GameObject worldPrefab, int spawnCount)
    {
        if (worldPrefab == null)
        {
            return false;
        }

        Vector3 worldPoint;

        if (worldSpawnBounds != null)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(dropAreaRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                return false;
            }

            Rect rect = dropAreaRect.rect;
            float normalizedX = Mathf.Clamp01(Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x));
            float normalizedY = Mathf.Clamp01(Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y));
            Bounds bounds = worldSpawnBounds.bounds;

            worldPoint = new Vector3(
                Mathf.Lerp(bounds.min.x, bounds.max.x, normalizedX),
                Mathf.Lerp(bounds.min.y, bounds.max.y, normalizedY),
                worldSpawnZ);
        }
        else
        {
            Camera spawnCamera = worldCamera != null ? worldCamera : Camera.main;
            if (spawnCamera == null)
            {
                Debug.LogWarning("DropAreaReceiver could not find a camera for world spawning.", this);
                return false;
            }

            Vector3 screenPoint = eventData.position;
            float spawnDistance = Mathf.Abs(worldSpawnZ - spawnCamera.transform.position.z);
            worldPoint = spawnCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, spawnDistance));
            worldPoint.z = worldSpawnZ;
        }

        worldPoint += (Vector3)worldSpawnOffset;
        int clampedSpawnCount = Mathf.Max(1, spawnCount);

        for (int i = 0; i < clampedSpawnCount; i++)
        {
            Vector3 spawnPosition = worldPoint;

            if (clampedSpawnCount > 1)
            {
                Vector2 randomOffset = Random.insideUnitCircle * multiSpawnRadius;
                spawnPosition += new Vector3(randomOffset.x, randomOffset.y, 0f);
            }

            if (worldSpawnRoot != null)
            {
                Instantiate(worldPrefab, spawnPosition, Quaternion.identity, worldSpawnRoot);
            }
            else
            {
                Instantiate(worldPrefab, spawnPosition, Quaternion.identity);
            }
        }

        return true;
    }

    private bool ShouldSpawnInWorld(GameObject prefab)
    {
        return prefab != null && prefab.GetComponent<RectTransform>() == null;
    }

    private GameObject CreateFallbackPlacedItem(string itemName, Sprite fallbackSprite)
    {
        GameObject placedItem = new GameObject(itemName + "_Placed", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));

        Image image = placedItem.GetComponent<Image>();
        image.raycastTarget = true;
        image.preserveAspect = true;
        image.sprite = fallbackSprite;

        if (fallbackSprite == null)
        {
            image.color = new Color(1f, 0.2f, 0.2f, 0.95f);
        }

        RectTransform rect = placedItem.GetComponent<RectTransform>();
        rect.sizeDelta = placedItemSize;

        return placedItem;
    }
}
