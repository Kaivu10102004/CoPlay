using UnityEngine;

[DisallowMultipleComponent]
public sealed class CameraFollow2D : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("Follow")]
    [SerializeField] private float smoothTime = 0.12f;
    [SerializeField] private bool snapToTargetWhenFound = true;

    [Header("Bounds")]
    [SerializeField] private Transform boundsRoot;
    [SerializeField] private bool clampToBounds = true;

    private Camera targetCamera;
    private Vector3 velocity;
    private bool hasBounds;
    private Bounds mapBounds;
    private bool hasSnappedToTarget;

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        TryFindTarget();
        RecalculateBounds();
    }

    private void LateUpdate()
    {
        if (!IsTargetUsable(target))
        {
            target = null;
            TryFindTarget();
        }

        if (!IsTargetUsable(target))
        {
            return;
        }

        Vector3 desiredPosition = target.position + offset;
        desiredPosition = ClampToMapBounds(desiredPosition);

        if (snapToTargetWhenFound && !hasSnappedToTarget)
        {
            transform.position = desiredPosition;
            velocity = Vector3.zero;
            hasSnappedToTarget = true;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
    }

    private void OnValidate()
    {
        smoothTime = Mathf.Max(0f, smoothTime);
    }

    private void TryFindTarget()
    {
        PlayerEquipment playerEquipment = PlayerEquipmentResolver.FindLocalPlayerEquipment();
        if (playerEquipment != null && IsTargetUsable(playerEquipment.transform))
        {
            target = playerEquipment.transform;
            hasSnappedToTarget = false;
            return;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject != null && playerObject.activeInHierarchy)
        {
            target = playerObject.transform;
            hasSnappedToTarget = false;
        }
    }

    private static bool IsTargetUsable(Transform candidate)
    {
        return candidate != null && candidate.gameObject.activeInHierarchy;
    }

    private void RecalculateBounds()
    {
        hasBounds = false;
        if (boundsRoot == null)
        {
            return;
        }

        Renderer[] renderers = boundsRoot.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            AddBounds(renderers[i].bounds);
        }

        Collider2D[] colliders = boundsRoot.GetComponentsInChildren<Collider2D>();
        for (int i = 0; i < colliders.Length; i++)
        {
            AddBounds(colliders[i].bounds);
        }
    }

    private void AddBounds(Bounds bounds)
    {
        if (!hasBounds)
        {
            mapBounds = bounds;
            hasBounds = true;
            return;
        }

        mapBounds.Encapsulate(bounds);
    }

    private Vector3 ClampToMapBounds(Vector3 position)
    {
        if (!clampToBounds || !hasBounds || targetCamera == null || !targetCamera.orthographic)
        {
            return position;
        }

        float verticalExtent = targetCamera.orthographicSize;
        float horizontalExtent = verticalExtent * targetCamera.aspect;

        float minX = mapBounds.min.x + horizontalExtent;
        float maxX = mapBounds.max.x - horizontalExtent;
        float minY = mapBounds.min.y + verticalExtent;
        float maxY = mapBounds.max.y - verticalExtent;

        if (minX <= maxX)
        {
            position.x = Mathf.Clamp(position.x, minX, maxX);
        }

        if (minY <= maxY)
        {
            position.y = Mathf.Clamp(position.y, minY, maxY);
        }

        return position;
    }
}
