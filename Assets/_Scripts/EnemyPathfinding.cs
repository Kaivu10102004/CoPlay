using System.Collections.Generic;
using Pathfinding;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Seeker))]
public class EnemyPathfinding : MonoBehaviour
{
    private const string ObstacleLayerName = "Obstacle";

    [SerializeField] private float moveSpeed = 2.4f;
    [SerializeField] private float repathRate = 0.2f;
    [SerializeField] private float nextWaypointDistance = 0.2f;
    [SerializeField] private float endReachedDistance = 0.15f;
    [SerializeField] private float destinationReachedThreshold = 0.35f;
    [SerializeField] private float roamingStepDistance = 1.5f;
    [SerializeField] private float destinationUpdateThreshold = 0.2f;
    [SerializeField] private LayerMask movementBlockLayers;
    [SerializeField] private float movementSkinWidth = 0.01f;
    [SerializeField] private Collider2D movementCollider;

    private readonly List<Vector3> waypoints = new();
    private readonly RaycastHit2D[] movementHits = new RaycastHit2D[8];

    private Rigidbody2D rb;
    private Seeker seeker;
    private Vector2 destination;
    private int currentWaypointIndex;
    private bool hasDestination;
    private bool isStopped = true;
    private float nextRepathTime;

    public Vector2 Destination => destination;
    public bool HasDestination => hasDestination;
    public bool HasReachedDestination => hasDestination && Vector2.Distance(rb.position, destination) <= destinationReachedThreshold;
    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = Mathf.Max(0f, value);
    }

    public float moveSpeedValue
    {
        get => MoveSpeed;
        set => MoveSpeed = value;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        seeker = GetComponent<Seeker>();

        if (movementCollider == null)
        {
            movementCollider = GetComponent<Collider2D>();
        }

        UseDefaultMovementBlockLayersIfNeeded();
    }

    private void OnValidate()
    {
        movementSkinWidth = Mathf.Max(0f, movementSkinWidth);
    }

    private void OnDisable()
    {
        Stop();
    }

    private void Update()
    {
        if (isStopped || !hasDestination || seeker == null)
        {
            return;
        }

        if (Time.time < nextRepathTime || !seeker.IsDone())
        {
            return;
        }

        RequestPath();
    }

    private void FixedUpdate()
    {
        if (isStopped || !hasDestination)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (waypoints.Count == 0)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 currentPosition = rb.position;

        while (currentWaypointIndex < waypoints.Count - 1 &&
               Vector2.Distance(currentPosition, waypoints[currentWaypointIndex]) <= nextWaypointDistance)
        {
            currentWaypointIndex++;
        }

        Vector2 currentWaypoint = waypoints[currentWaypointIndex];
        Vector2 direction = (currentWaypoint - currentPosition).normalized;
        float remainingDistance = Vector2.Distance(currentPosition, destination);
        bool reachedCurrentPathEnd = currentWaypointIndex >= waypoints.Count - 1 &&
                                     Vector2.Distance(currentPosition, currentWaypoint) <= endReachedDistance;
        bool reachedActualDestination = remainingDistance <= destinationReachedThreshold;

        if (reachedCurrentPathEnd && reachedActualDestination)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (direction.sqrMagnitude <= 0.0001f)
        {
            direction = (destination - currentPosition).normalized;
        }

        Vector2 velocity = direction * moveSpeed;
        if (IsMovementBlocked(direction, moveSpeed * Time.fixedDeltaTime))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = velocity;
    }

    public void MoveTo(Vector2 targetPosition)
    {
        bool destinationChanged = !hasDestination || Vector2.Distance(destination, targetPosition) >= destinationUpdateThreshold;

        destination = targetPosition;
        hasDestination = true;
        isStopped = false;

        if (destinationChanged)
        {
            currentWaypointIndex = Mathf.Min(currentWaypointIndex, Mathf.Max(0, waypoints.Count - 1));
            RequestPath(force: true);
        }
    }

    public void MoveInDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            Stop();
            return;
        }

        Vector2 targetPosition = rb.position + direction.normalized * roamingStepDistance;
        MoveTo(targetPosition);
    }

    public void Stop()
    {
        isStopped = true;
        hasDestination = false;
        currentWaypointIndex = 0;
        waypoints.Clear();
        rb.linearVelocity = Vector2.zero;

        if (seeker != null && !seeker.IsDone())
        {
            seeker.CancelCurrentPathRequest();
        }
    }

    private void RequestPath(bool force = false)
    {
        if (seeker == null)
        {
            return;
        }

        if (!force && Time.time < nextRepathTime)
        {
            return;
        }

        nextRepathTime = Time.time + repathRate;
        seeker.StartPath(rb.position, destination, OnPathComplete);
    }

    private void OnPathComplete(Path path)
    {
        if (path == null || path.error)
        {
            waypoints.Clear();
            currentWaypointIndex = 0;
            return;
        }

        waypoints.Clear();
        waypoints.AddRange(path.vectorPath);
        currentWaypointIndex = Mathf.Min(1, waypoints.Count - 1);
    }

    private bool IsMovementBlocked(Vector2 direction, float distance)
    {
        if (movementCollider == null || distance <= 0.000001f || direction.sqrMagnitude <= 0.000001f)
        {
            return false;
        }

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(movementBlockLayers);
        filter.useLayerMask = true;
        filter.useTriggers = false;

        int hitCount = movementCollider.Cast(direction.normalized, filter, movementHits, distance + movementSkinWidth);
        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = movementHits[i];
            if (hit.collider != null && !hit.collider.isTrigger)
            {
                return true;
            }
        }

        return false;
    }

    private void UseDefaultMovementBlockLayersIfNeeded()
    {
        if (movementBlockLayers.value != 0 && movementBlockLayers.value != Physics2D.AllLayers)
        {
            return;
        }

        int obstacleLayer = LayerMask.NameToLayer(ObstacleLayerName);
        if (obstacleLayer >= 0)
        {
            movementBlockLayers = 1 << obstacleLayer;
        }
    }
}
