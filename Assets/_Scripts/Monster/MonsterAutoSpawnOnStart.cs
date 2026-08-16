using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed class MonsterAutoSpawnOnStart : MonoBehaviour
{
    [Serializable]
    public struct MonsterSpawnEntry
    {
        [Tooltip("Disable this monster type for the current scene without removing its config.")]
        public bool disabled;

        [Tooltip("Monster prefab to spawn for this scene.")]
        public GameObject monsterPrefab;

        [Min(0)]
        [Tooltip("Minimum number of this monster type to spawn.")]
        public int minCount;

        [Min(0)]
        [Tooltip("Maximum number of this monster type to spawn.")]
        public int maxCount;

        public bool IsEnabled => !disabled && monsterPrefab != null && maxCount > 0;

        public void Validate()
        {
            minCount = Mathf.Max(0, minCount);
            maxCount = Mathf.Max(minCount, maxCount);
        }
    }

    [Header("References")]
    [SerializeField] private MonsterNavigationSurface navigationSurface;
    [SerializeField] private Transform spawnParent;

    [Header("Scene Monster Types")]
    [SerializeField] private MonsterSpawnEntry[] monsterSpawns;

    [Header("Legacy Fallback")]
    [HideInInspector]
    [SerializeField] private GameObject slimePrefab;
    [HideInInspector]
    [SerializeField] private int minSlimes = 4;
    [HideInInspector]
    [SerializeField] private int maxSlimes = 8;

    [Header("Spacing")]
    [FormerlySerializedAs("minDistanceBetweenSlimes")]
    [SerializeField] private float minDistanceBetweenMonsters = 1.2f;
    [FormerlySerializedAs("attemptsPerSlime")]
    [SerializeField] private int attemptsPerMonster = 24;

    private void Awake()
    {
        if (navigationSurface == null)
        {
            navigationSurface = FindFirstObjectByType<MonsterNavigationSurface>();
        }
    }

    private void OnValidate()
    {
        minSlimes = Mathf.Max(0, minSlimes);
        maxSlimes = Mathf.Max(minSlimes, maxSlimes);
        minDistanceBetweenMonsters = Mathf.Max(0f, minDistanceBetweenMonsters);
        attemptsPerMonster = Mathf.Max(1, attemptsPerMonster);

        if (monsterSpawns == null)
        {
            return;
        }

        for (int i = 0; i < monsterSpawns.Length; i++)
        {
            monsterSpawns[i].Validate();
        }
    }

    private IEnumerator Start()
    {
        yield return null;
        SpawnConfiguredMonsters();
    }

    private void SpawnConfiguredMonsters()
    {
        // Counts and positions are both random, so only the authoritative peer may roll them.
        // Observers receive the results through MonsterSpawnPhotonEventBus instead; letting
        // them spawn too is what made the two screens differ from the very first second.
        if (!MonsterNetworkIdentity.HasMonsterAuthority)
        {
            return;
        }

        if (navigationSurface == null)
        {
            Debug.LogWarning($"{nameof(MonsterAutoSpawnOnStart)} needs a navigation surface.", this);
            return;
        }

        navigationSurface.RebuildCache();

        int totalMaxCount = GetTotalMaxSpawnCount();
        if (totalMaxCount <= 0)
        {
            return;
        }

        Vector2[] spawnedPositions = new Vector2[totalMaxCount];
        int spawnedCount = SpawnMonsterEntries(spawnedPositions, 0);
        if (spawnedCount <= 0)
        {
            Debug.LogWarning($"{nameof(MonsterAutoSpawnOnStart)} could not find any valid monster spawn positions.", this);
        }

        if (HasMonsterEntries())
        {
            return;
        }

        SpawnMonsterGroup(slimePrefab, minSlimes, maxSlimes, spawnedPositions, ref spawnedCount);
    }

    private int SpawnMonsterEntries(Vector2[] spawnedPositions, int spawnedCount)
    {
        if (!HasMonsterEntries())
        {
            return spawnedCount;
        }

        for (int i = 0; i < monsterSpawns.Length; i++)
        {
            MonsterSpawnEntry entry = monsterSpawns[i];
            if (!entry.IsEnabled)
            {
                continue;
            }

            SpawnMonsterGroup(entry.monsterPrefab, entry.minCount, entry.maxCount, spawnedPositions, ref spawnedCount);
        }

        return spawnedCount;
    }

    private void SpawnMonsterGroup(GameObject monsterPrefab, int minCount, int maxCount, Vector2[] spawnedPositions, ref int spawnedCount)
    {
        if (monsterPrefab == null)
        {
            return;
        }

        int count = UnityEngine.Random.Range(minCount, maxCount + 1);
        for (int i = 0; i < count && spawnedCount < spawnedPositions.Length; i++)
        {
            if (!TryGetSeparatedSpawnPosition(spawnedPositions, spawnedCount, out Vector2 spawnPosition))
            {
                continue;
            }

            MonsterSpawnPhotonEventBus.SpawnMonster(monsterPrefab, spawnPosition, spawnParent);
            spawnedPositions[spawnedCount] = spawnPosition;
            spawnedCount++;
        }
    }

    private int GetTotalMaxSpawnCount()
    {
        if (!HasMonsterEntries())
        {
            return maxSlimes;
        }

        int total = 0;
        for (int i = 0; i < monsterSpawns.Length; i++)
        {
            if (!monsterSpawns[i].IsEnabled)
            {
                continue;
            }

            total += Mathf.Max(0, monsterSpawns[i].maxCount);
        }

        return total;
    }

    private bool HasMonsterEntries()
    {
        return monsterSpawns != null && monsterSpawns.Length > 0;
    }

    private bool TryGetSeparatedSpawnPosition(Vector2[] spawnedPositions, int spawnedCount, out Vector2 spawnPosition)
    {
        int attempts = Mathf.Max(attemptsPerMonster, spawnedPositions.Length * 4);
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            if (!navigationSurface.TryGetRandomSpawnPosition(out spawnPosition))
            {
                break;
            }

            if (IsFarEnoughFromOtherMonsters(spawnPosition, spawnedPositions, spawnedCount))
            {
                return true;
            }
        }

        spawnPosition = transform.position;
        return false;
    }

    private bool IsFarEnoughFromOtherMonsters(Vector2 position, Vector2[] spawnedPositions, int spawnedCount)
    {
        for (int i = 0; i < spawnedCount; i++)
        {
            if (Vector2.Distance(position, spawnedPositions[i]) < minDistanceBetweenMonsters)
            {
                return false;
            }
        }

        return true;
    }
}
