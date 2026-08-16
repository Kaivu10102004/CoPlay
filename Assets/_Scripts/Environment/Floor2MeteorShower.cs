using System.Collections;
using UnityEngine;

public sealed class Floor2MeteorShower : MonoBehaviour
{
    [SerializeField] private GameObject meteoriteEffectPrefab;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Vector2 intervalRange = new Vector2(3f, 6f);
    [SerializeField, Range(0f, 1f)] private float dropChancePerInterval = 0.25f;
    [SerializeField] private Vector2 impactOffset = Vector2.zero;
    [SerializeField] private Vector2 randomOffsetRange = new Vector2(4f, 2.5f);
    [SerializeField] private Vector2Int meteorsPerDropRange = new Vector2Int(1, 3);
    [SerializeField] private float minDistanceBetweenMeteors = 0.8f;
    [SerializeField] private float spawnZ = 0f;
    [SerializeField] private bool dropImmediatelyOnStart = false;

    private Transform player;
    private Coroutine dropRoutine;

    public void Initialize(GameObject effectPrefab)
    {
        meteoriteEffectPrefab = effectPrefab;
    }

    private void OnEnable()
    {
        dropRoutine = StartCoroutine(DropRoutine());
    }

    private void OnDisable()
    {
        if (dropRoutine != null)
        {
            StopCoroutine(dropRoutine);
            dropRoutine = null;
        }
    }

    private IEnumerator DropRoutine()
    {
        if (dropImmediatelyOnStart)
        {
            yield return null;
            TryDropMeteorite();
        }

        while (enabled)
        {
            float minInterval = Mathf.Max(0.1f, Mathf.Min(intervalRange.x, intervalRange.y));
            float maxInterval = Mathf.Max(minInterval, Mathf.Max(intervalRange.x, intervalRange.y));
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));

            TryDropMeteorite();
        }
    }

    private void TryDropMeteorite()
    {
        if (meteoriteEffectPrefab == null)
        {
            return;
        }

        if (player == null)
        {
            TryFindPlayer();
        }

        if (player == null || Random.value > dropChancePerInterval)
        {
            return;
        }

        int minMeteors = Mathf.Max(1, Mathf.Min(meteorsPerDropRange.x, meteorsPerDropRange.y));
        int maxMeteors = Mathf.Max(minMeteors, Mathf.Max(meteorsPerDropRange.x, meteorsPerDropRange.y));
        int meteorCount = Random.Range(minMeteors, maxMeteors + 1);
        Vector2[] spawnedPositions = new Vector2[meteorCount];
        int spawnedCount = 0;

        for (int i = 0; i < meteorCount; i++)
        {
            Vector3 position = GetRandomImpactPosition(spawnedPositions, spawnedCount);
            position.z = spawnZ;
            Instantiate(meteoriteEffectPrefab, position, Quaternion.identity);
            spawnedPositions[spawnedCount] = position;
            spawnedCount++;
        }
    }

    private Vector3 GetRandomImpactPosition(Vector2[] spawnedPositions, int spawnedCount)
    {
        const int maxAttempts = 12;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            Vector3 candidate = GetRandomImpactPositionNearViewer();
            if (IsFarEnoughFromOtherMeteors(candidate, spawnedPositions, spawnedCount))
            {
                return candidate;
            }
        }

        return GetRandomImpactPositionNearViewer();
    }

    private Vector3 GetRandomImpactPositionNearViewer()
    {
        Vector3 center = GetViewerCenter();
        Vector2 randomOffset = new Vector2(
            Random.Range(-Mathf.Abs(randomOffsetRange.x), Mathf.Abs(randomOffsetRange.x)),
            Random.Range(-Mathf.Abs(randomOffsetRange.y), Mathf.Abs(randomOffsetRange.y)));

        return center + (Vector3)(impactOffset + randomOffset);
    }

    private Vector3 GetViewerCenter()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            Vector3 cameraPosition = mainCamera.transform.position;
            cameraPosition.z = player != null ? player.position.z : 0f;
            return cameraPosition;
        }

        return player != null ? player.position : Vector3.zero;
    }

    private bool IsFarEnoughFromOtherMeteors(Vector2 candidate, Vector2[] spawnedPositions, int spawnedCount)
    {
        if (minDistanceBetweenMeteors <= 0f)
        {
            return true;
        }

        for (int i = 0; i < spawnedCount; i++)
        {
            if (Vector2.Distance(candidate, spawnedPositions[i]) < minDistanceBetweenMeteors)
            {
                return false;
            }
        }

        return true;
    }

    private void TryFindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject != null)
        {
            player = playerObject.transform;
            return;
        }

        PlayerController playerController = FindFirstObjectByType<PlayerController>();
        if (playerController != null)
        {
            player = playerController.transform;
            return;
        }

        PlayerMovement playerMovement = FindFirstObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            player = playerMovement.transform;
            return;
        }

        PlayerVitality playerVitality = FindFirstObjectByType<PlayerVitality>();
        player = playerVitality != null ? playerVitality.transform : null;
    }
}
