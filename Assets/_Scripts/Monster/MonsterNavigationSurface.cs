using System.Collections.Generic;
using Pathfinding;
using SuperTiled2Unity;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MonsterNavigationSurface : MonoBehaviour
{
    private readonly struct SpawnCandidate
    {
        public SpawnCandidate(Vector2 position, GraphNode node)
        {
            Position = position;
            Node = node;
        }

        public Vector2 Position { get; }
        public GraphNode Node { get; }
    }

    private const string ObstacleLayerName = "Obstacle";

    [Header("Spawn")]
    [SerializeField] private LayerMask blockedLayers;
    [SerializeField] private float spawnClearanceRadius = 0.45f;
    [SerializeField] private float minDistanceFromPlayer = 3f;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private int maxAttempts = 128;
    [SerializeField] private bool rejectBlockedByAnyCollider;
    [SerializeField] private bool requirePlayerPhysicsReachability = true;
    [SerializeField] private bool usePlayerColliderFootprint = true;
    [SerializeField] private float playerFootprintPadding = 0.05f;

    [Header("Map Bounds")]
    [SerializeField] private bool constrainToMapBounds = true;
    [SerializeField] private float mapBoundsPadding = 0.25f;

    private readonly List<SpawnCandidate> walkablePositions = new();
    private readonly List<SpawnCandidate> spawnablePositions = new();
    private readonly List<SpawnCandidate> reachablePositions = new();
    private readonly Dictionary<GraphNode, SpawnCandidate> candidatesByNode = new();
    private readonly HashSet<GraphNode> reachableNodes = new();

    private Transform player;
    private Collider2D playerCollider;
    private Bounds mapBounds;
    private bool hasMapBounds;
    private bool reachabilityCacheBuilt;

    private void Awake()
    {
        UseDefaultBlockedLayersIfNeeded();
        TryFindPlayer();
        RebuildCache();
    }

    private void Start()
    {
        RebuildCache();
    }

    private void OnValidate()
    {
        spawnClearanceRadius = Mathf.Max(0f, spawnClearanceRadius);
        minDistanceFromPlayer = Mathf.Max(0f, minDistanceFromPlayer);
        maxAttempts = Mathf.Max(1, maxAttempts);
        playerFootprintPadding = Mathf.Max(0f, playerFootprintPadding);
        mapBoundsPadding = Mathf.Max(0f, mapBoundsPadding);
    }

    public bool TryGetRandomSpawnPosition(out Vector2 position)
    {
        if (spawnablePositions.Count == 0)
        {
            RebuildCache();
        }

        if (requirePlayerPhysicsReachability)
        {
            EnsureReachabilityCache();
        }

        bool requireReachableCandidate = requirePlayerPhysicsReachability && reachablePositions.Count > 0;
        List<SpawnCandidate> spawnSource = requireReachableCandidate ? reachablePositions : spawnablePositions;

        for (int i = 0; i < maxAttempts && spawnSource.Count > 0; i++)
        {
            SpawnCandidate candidate = spawnSource[Random.Range(0, spawnSource.Count)];
            if (!IsSpawnPositionValid(candidate, requireReachableCandidate))
            {
                continue;
            }

            position = candidate.Position;
            return true;
        }

        position = transform.position;
        return false;
    }

    public void RebuildCache()
    {
        walkablePositions.Clear();
        spawnablePositions.Clear();
        reachablePositions.Clear();
        candidatesByNode.Clear();
        reachableNodes.Clear();
        reachabilityCacheBuilt = false;

        UseDefaultBlockedLayersIfNeeded();
        TryFindPlayer();
        CacheMapBounds();
        CacheWalkablePositions();
    }

    private void CacheWalkablePositions()
    {
        if (AstarPath.active == null || AstarPath.active.data == null || AstarPath.active.data.graphs == null)
        {
            return;
        }

        AstarPath.active.data.GetNodes(node =>
        {
            if (node == null || !node.Walkable)
            {
                return;
            }

            SpawnCandidate candidate = new SpawnCandidate((Vector3)node.position, node);
            if (!IsInsideMapBounds(candidate.Position))
            {
                return;
            }

            walkablePositions.Add(candidate);
            candidatesByNode[node] = candidate;

            if (IsClearForMonster(candidate.Position) && IsClearForPlayer(candidate.Position))
            {
                spawnablePositions.Add(candidate);
            }
        });
    }

    private bool IsSpawnPositionValid(SpawnCandidate candidate, bool requireReachableCandidate)
    {
        if (!IsInsideMapBounds(candidate.Position) || !IsClearForMonster(candidate.Position) || !IsClearForPlayer(candidate.Position))
        {
            return false;
        }

        if (player == null)
        {
            TryFindPlayer();
        }

        if (player == null)
        {
            return true;
        }

        if (Vector2.Distance(candidate.Position, player.position) < minDistanceFromPlayer)
        {
            return false;
        }

        if (requireReachableCandidate)
        {
            return reachableNodes.Contains(candidate.Node);
        }

        return TryGetPlayerNode(out GraphNode playerNode) && PathUtilities.IsPathPossible(playerNode, candidate.Node);
    }

    private void EnsureReachabilityCache()
    {
        if (reachabilityCacheBuilt)
        {
            return;
        }

        reachablePositions.Clear();
        reachableNodes.Clear();
        reachabilityCacheBuilt = true;

        if (spawnablePositions.Count == 0)
        {
            RebuildCache();
        }

        if (player == null)
        {
            TryFindPlayer();
        }

        if (player == null || spawnablePositions.Count == 0)
        {
            return;
        }

        SpawnCandidate start = FindNearestClearCandidate(player.position);
        if (start.Node == null)
        {
            return;
        }

        Queue<SpawnCandidate> pending = new Queue<SpawnCandidate>();
        pending.Enqueue(start);
        reachableNodes.Add(start.Node);

        while (pending.Count > 0)
        {
            SpawnCandidate current = pending.Dequeue();
            reachablePositions.Add(current);

            current.Node.GetConnections(neighbor =>
            {
                if (neighbor == null || reachableNodes.Contains(neighbor) || !candidatesByNode.TryGetValue(neighbor, out SpawnCandidate next))
                {
                    return;
                }

                if (!IsClearForMonster(next.Position) || !IsClearForPlayer(next.Position))
                {
                    return;
                }

                if (IsBlockedBetween(current.Position, next.Position))
                {
                    return;
                }

                reachableNodes.Add(neighbor);
                pending.Enqueue(next);
            });
        }
    }

    private SpawnCandidate FindNearestClearCandidate(Vector2 origin)
    {
        SpawnCandidate best = default;
        float bestDistance = float.PositiveInfinity;

        for (int i = 0; i < spawnablePositions.Count; i++)
        {
            SpawnCandidate candidate = spawnablePositions[i];
            float distance = Vector2.SqrMagnitude(candidate.Position - origin);
            if (distance >= bestDistance)
            {
                continue;
            }

            best = candidate;
            bestDistance = distance;
        }

        return best;
    }

    private bool IsClearForMonster(Vector2 position)
    {
        if (spawnClearanceRadius <= 0f)
        {
            return true;
        }

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(position, spawnClearanceRadius, GetBlockedLayerMask());
        return !ContainsBlockingCollider(overlaps, ignoreDynamicBodies: true);
    }

    private bool IsClearForPlayer(Vector2 position)
    {
        if (!usePlayerColliderFootprint || playerCollider == null)
        {
            return IsClearForMonster(position);
        }

        Collider2D[] overlaps = Physics2D.OverlapBoxAll(GetPlayerFootprintCenter(position), GetPlayerFootprintSize(), 0f, GetBlockedLayerMask());
        return !ContainsBlockingCollider(overlaps, ignoreDynamicBodies: true);
    }

    private bool IsBlockedBetween(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        float distance = delta.magnitude;
        if (distance <= 0.001f)
        {
            return false;
        }

        Vector2 direction = delta / distance;
        int layerMask = GetBlockedLayerMask();

        RaycastHit2D[] monsterHits = Physics2D.CircleCastAll(from, spawnClearanceRadius, direction, distance, layerMask);
        if (ContainsBlockingCollider(monsterHits, ignoreDynamicBodies: true))
        {
            return true;
        }

        if (!usePlayerColliderFootprint || playerCollider == null)
        {
            return false;
        }

        RaycastHit2D[] playerHits = Physics2D.BoxCastAll(GetPlayerFootprintCenter(from), GetPlayerFootprintSize(), 0f, direction, distance, layerMask);
        return ContainsBlockingCollider(playerHits, ignoreDynamicBodies: true);
    }

    private Vector2 GetPlayerFootprintCenter(Vector2 position)
    {
        return position + ((Vector2)playerCollider.bounds.center - (Vector2)player.position);
    }

    private Vector2 GetPlayerFootprintSize()
    {
        Vector2 size = playerCollider.bounds.size;
        size.x += playerFootprintPadding * 2f;
        size.y += playerFootprintPadding * 2f;
        return size;
    }

    private bool ContainsBlockingCollider(Collider2D[] colliders, bool ignoreDynamicBodies)
    {
        for (int i = 0; i < colliders.Length; i++)
        {
            if (IsBlockingCollider(colliders[i], ignoreDynamicBodies))
            {
                return true;
            }
        }

        return false;
    }

    private bool ContainsBlockingCollider(RaycastHit2D[] hits, bool ignoreDynamicBodies)
    {
        for (int i = 0; i < hits.Length; i++)
        {
            if (IsBlockingCollider(hits[i].collider, ignoreDynamicBodies))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsBlockingCollider(Collider2D collider, bool ignoreDynamicBodies)
    {
        if (collider == null || collider.isTrigger)
        {
            return false;
        }

        if (player != null && collider.transform.IsChildOf(player))
        {
            return false;
        }

        if (ignoreDynamicBodies && collider.attachedRigidbody != null)
        {
            return false;
        }

        return blockedLayers.value != 0 || rejectBlockedByAnyCollider;
    }

    private bool TryGetPlayerNode(out GraphNode playerNode)
    {
        playerNode = null;

        if (player == null || AstarPath.active == null)
        {
            return false;
        }

        playerNode = AstarPath.active.GetNearest(player.position, NNConstraint.Default).node;
        return playerNode != null && playerNode.Walkable;
    }

    private void TryFindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject == null)
        {
            return;
        }

        player = playerObject.transform;
        playerCollider = player.GetComponentInChildren<Collider2D>();
        reachabilityCacheBuilt = false;
    }

    private void CacheMapBounds()
    {
        hasMapBounds = false;

        if (!constrainToMapBounds)
        {
            return;
        }

        SuperMap[] maps = Object.FindObjectsOfType<SuperMap>(true);
        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] == null)
            {
                continue;
            }

            EncapsulateMapBounds(maps[i].GetComponentsInChildren<Renderer>(true));
            EncapsulateMapBounds(maps[i].GetComponentsInChildren<Collider2D>(true));
        }

        if (hasMapBounds)
        {
            mapBounds.Expand(mapBoundsPadding * 2f);
        }
    }

    private void EncapsulateMapBounds(Renderer[] renderers)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                EncapsulateBounds(renderers[i].bounds);
            }
        }
    }

    private void EncapsulateMapBounds(Collider2D[] colliders)
    {
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                EncapsulateBounds(colliders[i].bounds);
            }
        }
    }

    private void EncapsulateBounds(Bounds bounds)
    {
        if (!hasMapBounds)
        {
            mapBounds = bounds;
            hasMapBounds = true;
            return;
        }

        mapBounds.Encapsulate(bounds);
    }

    private bool IsInsideMapBounds(Vector2 position)
    {
        return !constrainToMapBounds || !hasMapBounds || mapBounds.Contains(position);
    }

    private int GetBlockedLayerMask()
    {
        return blockedLayers.value != 0 ? blockedLayers.value : Physics2D.AllLayers;
    }

    private void UseDefaultBlockedLayersIfNeeded()
    {
        if (blockedLayers.value != 0)
        {
            return;
        }

        int obstacleLayer = LayerMask.NameToLayer(ObstacleLayerName);
        if (obstacleLayer >= 0)
        {
            blockedLayers = 1 << obstacleLayer;
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, spawnClearanceRadius);

        if (hasMapBounds)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(mapBounds.center, mapBounds.size);
        }
    }
#endif
}
