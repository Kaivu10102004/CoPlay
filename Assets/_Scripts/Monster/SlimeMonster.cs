using UnityEngine;

public class SlimeMonster : MonsterBase
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string playerTag = "Player";

    [Header("Detection")]
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private float attackRange = 1.2f;

    [Header("Movement")]
    [SerializeField] private float roamingInterval = 2f;
    [SerializeField] private float idleBetweenRoams = 0.2f;
    [SerializeField] private float roamingCooldownAfterLostTarget = 0.15f;

    [Header("Attack")]
    [SerializeField] private float attackCooldown = 1.25f;

    [Header("Death Effect")]
    [SerializeField] private bool dropMeteoriteOnDeath;
    [SerializeField] private string deathMeteoriteResourcePath = "Environment/Floor_2/MeteoriteImpact";
    [SerializeField] private Vector2 deathMeteoriteOffset = Vector2.zero;
    [SerializeField] private float deathMeteoriteSpawnZ = 0f;

    private float roamingTimer;
    private float idleTimer;
    private float attackCooldownTimer;
    private float locomotionRecoveryTimer;
    private bool isAggro;

    public float AttackSpeed
    {
        get => attackCooldown > 0.0001f ? 1f / attackCooldown : 0f;
        set => attackCooldown = value > 0.0001f ? 1f / value : float.PositiveInfinity;
    }

    public float attackSpeed
    {
        get => AttackSpeed;
        set => AttackSpeed = value;
    }

    public float AttackCooldown
    {
        get => attackCooldown;
        set => attackCooldown = Mathf.Max(0f, value);
    }

    protected bool CanStartAttack => attackCooldownTimer <= 0f && !IsDead;

    protected override void Awake()
    {
        base.Awake();
        TryFindTarget();
    }

    protected override void Start()
    {
        base.Start();
        ResetRoamingTimer();
    }

    private void Update()
    {
        if (IsDead)
        {
            return;
        }

        if (attackCooldownTimer > 0f)
        {
            attackCooldownTimer -= Time.deltaTime;
        }

        if (locomotionRecoveryTimer > 0f)
        {
            locomotionRecoveryTimer -= Time.deltaTime;
        }

        if (target == null)
        {
            TryFindTarget();
        }

        if (IsBusy)
        {
            if (locomotionRecoveryTimer <= 0f)
            {
                ResumeLocomotion();
            }

            return;
        }

        bool targetInDetectionRange = HasTargetInDetectionRange();
        bool targetInAttackRange = HasTargetInAttackRange();

        if (!isAggro && (targetInDetectionRange || targetInAttackRange))
        {
            isAggro = true;
        }

        if (isAggro && target != null)
        {
            UpdateCombatMovement();
            return;
        }

        if (isAggro)
        {
            isAggro = false;
            target = null;
            StopMovement();
            StartRoamingRecovery();
        }

        UpdateRoaming();
    }

    private void UpdateCombatMovement()
    {
        Vector2 toTarget = target.position - transform.position;
        float distance = toTarget.magnitude;
        SetFacingDirection(toTarget);

        if (TryStartSpecialAttack(distance, toTarget))
        {
            return;
        }

        if (distance <= attackRange)
        {
            StopMovement();

            if (attackCooldownTimer <= 0f)
            {
                PlayAttack();
            }

            return;
        }

        SetBrainState(MonsterBrainState.Chasing);
        SetMoveTarget(target.position);
    }

    protected virtual bool TryStartSpecialAttack(float distanceToTarget, Vector2 toTarget)
    {
        return false;
    }

    private void UpdateRoaming()
    {
        if (BrainState == MonsterBrainState.Roaming && pathfinding != null && pathfinding.HasDestination)
        {
            if (pathfinding.HasReachedDestination)
            {
                StopMovement();
                idleTimer = idleBetweenRoams;
                SetBrainState(MonsterBrainState.Idle);
            }

            return;
        }

        if (idleTimer > 0f)
        {
            idleTimer -= Time.deltaTime;

            if (BrainState != MonsterBrainState.Idle)
            {
                StopMovement();
                SetBrainState(MonsterBrainState.Idle);
            }

            return;
        }

        roamingTimer -= Time.deltaTime;

        if (roamingTimer > 0f)
        {
            if (BrainState != MonsterBrainState.Idle)
            {
                StopMovement();
                SetBrainState(MonsterBrainState.Idle);
            }

            return;
        }

        SetBrainState(MonsterBrainState.Roaming);
        SetMoveDirection(GetRandomDirection());
        ResetRoamingTimer();
    }

    public override void PlayAttack()
    {
        if (attackCooldownTimer > 0f || IsDead)
        {
            return;
        }

        attackCooldownTimer = attackCooldown;
        base.PlayAttack();
    }

    public override void ResumeLocomotion()
    {
        if (IsDead)
        {
            return;
        }

        animationDriver?.ReleaseActionLock();

        if (isAggro && target != null)
        {
            isAggro = true;
            SetBrainState(MonsterBrainState.Chasing);
            return;
        }

        isAggro = false;
        target = null;
        StartRoamingRecovery();
        SetBrainState(MonsterBrainState.Roaming);
    }

    protected override void OnAttackStarted()
    {
        locomotionRecoveryTimer = attackCooldown * 0.5f;
    }

    protected override void OnHurtStarted()
    {
        locomotionRecoveryTimer = 0.2f;
    }

    protected override void OnDeathStarted()
    {
        base.OnDeathStarted();

        isAggro = false;
        target = null;
        locomotionRecoveryTimer = 0f;

        if (dropMeteoriteOnDeath)
        {
            DropDeathMeteorite();
        }
    }

    private void DropDeathMeteorite()
    {
        if (string.IsNullOrWhiteSpace(deathMeteoriteResourcePath))
        {
            return;
        }

        GameObject meteoritePrefab = Resources.Load<GameObject>(deathMeteoriteResourcePath);
        if (meteoritePrefab == null)
        {
            Debug.LogWarning($"Cannot load lava slime death meteorite prefab at Resources/{deathMeteoriteResourcePath}.", this);
            return;
        }

        Vector3 spawnPosition = transform.position + (Vector3)deathMeteoriteOffset;
        spawnPosition.z = deathMeteoriteSpawnZ;
        Instantiate(meteoritePrefab, spawnPosition, Quaternion.identity);
    }

    private bool HasTargetInDetectionRange()
    {
        if (target == null)
        {
            return false;
        }

        return Vector2.Distance(transform.position, target.position) <= detectionRange;
    }

    private bool HasTargetInAttackRange()
    {
        if (target == null)
        {
            return false;
        }

        return Vector2.Distance(transform.position, target.position) <= attackRange;
    }

    private void TryFindTarget()
    {
        if (target != null)
        {
            return;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject != null)
        {
            target = playerObject.transform;
        }
    }

    private void ResetRoamingTimer()
    {
        roamingTimer = roamingInterval;
    }

    private void StartRoamingRecovery()
    {
        locomotionRecoveryTimer = roamingCooldownAfterLostTarget;
        idleTimer = roamingCooldownAfterLostTarget;
        ResetRoamingTimer();
    }

    private Vector2 GetRandomDirection()
    {
        return new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
#endif
}
