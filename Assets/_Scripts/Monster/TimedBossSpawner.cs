using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TimedBossSpawner : MonoBehaviour
{
    [Header("Boss")]
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform spawnParent;

    [Header("Timing")]
    [SerializeField] private float spawnDelay = 30f;
    [SerializeField] private bool spawnOnStart = true;

    private bool hasSpawned;

    private IEnumerator Start()
    {
        if (!spawnOnStart)
        {
            yield break;
        }

        if (spawnDelay > 0f)
        {
            yield return new WaitForSeconds(spawnDelay);
        }

        SpawnBoss();
    }

    public void SpawnBoss()
    {
        if (hasSpawned || bossPrefab == null)
        {
            return;
        }

        // Each client runs its own timer, so without this guard every peer would spawn its
        // own boss. The authoritative peer spawns once and replicates it to the others.
        if (!MonsterNetworkIdentity.HasMonsterAuthority)
        {
            return;
        }

        Transform targetSpawnPoint = spawnPoint != null ? spawnPoint : transform;
        MonsterSpawnPhotonEventBus.SpawnMonster(bossPrefab, targetSpawnPoint.position, spawnParent);
        hasSpawned = true;
    }
}
