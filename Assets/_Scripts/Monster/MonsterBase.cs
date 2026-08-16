using System;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public abstract class MonsterBase : MonoBehaviour
{
    protected enum MonsterBrainState
    {
        Idle,
        Roaming,
        Chasing,
        Attacking,
        Hurt,
        Dead,
    }

    [Header("Stats")]
    [SerializeField] private float maxHealth = 10f;
    [FormerlySerializedAs("attackDamage")]
    [SerializeField] private float attackDamageValue = 3f;
    [FormerlySerializedAs("defend")]
    [SerializeField] private float defendValue;
    [SerializeField] public float movespeed;
    [SerializeField] private float attackHitRadius = 1.5f;
    [SerializeField] private float deathDestroyDelay = 2f;

    [Header("Behavior")]
    [SerializeField] private MonsterBrainState locomotionState = MonsterBrainState.Roaming;

    [Header("References")]
    [SerializeField] protected Rigidbody2D rb;
    [SerializeField] protected EnemyPathfinding pathfinding;
    [SerializeField] protected MonsterAnimator monsterAnimator;
    [SerializeField] protected MonsterMovementAnimationDriver animationDriver;

    public event Action<float, float> OnHealthChanged;

    public float MaxHealth
    {
        get => maxHealth;
        set
        {
            float previousMaxHealth = maxHealth;
            maxHealth = Mathf.Max(0f, value);

            if (previousMaxHealth <= 0f || CurrentHealth <= 0f)
            {
                CurrentHealth = maxHealth;
                OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
                return;
            }

            CurrentHealth = Mathf.Min(CurrentHealth, maxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }

    public float AttackDamage
    {
        get => attackDamageValue;
        set => attackDamageValue = Mathf.Max(0f, value);
    }

    public float Defend
    {
        get => defendValue;
        set => defendValue = Mathf.Clamp01(value);
    }

    public float MoveSpeed
    {
        get => pathfinding != null ? pathfinding.MoveSpeed : movespeed;
        set
        {
            movespeed = Mathf.Max(0f, value);

            if (pathfinding != null)
            {
                pathfinding.MoveSpeed = movespeed;
            }
        }
    }

    public float maxHealthValue
    {
        get => MaxHealth;
        set => MaxHealth = value;
    }

    public float attackDamage
    {
        get => AttackDamage;
        set => AttackDamage = value;
    }

    public float defense
    {
        get => Defend;
        set => Defend = value;
    }

    public float defend
    {
        get => Defend;
        set => Defend = value;
    }

    public float moveSpeed
    {
        get => MoveSpeed;
        set => MoveSpeed = value;
    }

    protected MonsterBrainState BrainState { get; private set; } = MonsterBrainState.Idle;
    protected float CurrentHealth { get; private set; }

    /// <summary>Health as seen by <see cref="MonsterNetworkVitalitySync"/> when streaming state.</summary>
    public float NetworkCurrentHealth => CurrentHealth;

    /// <summary>Max health as seen by <see cref="MonsterNetworkVitalitySync"/>.</summary>
    public float NetworkMaxHealth => maxHealth;

    /// <summary>Death flag as seen by <see cref="MonsterNetworkVitalitySync"/>.</summary>
    public bool NetworkIsDead => IsDead;

    protected bool IsDead => BrainState == MonsterBrainState.Dead;
    protected bool IsBusy => BrainState == MonsterBrainState.Attacking;



    protected virtual void Awake()
    {
        CurrentHealth = maxHealth;

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (pathfinding == null)
        {
            pathfinding = GetComponent<EnemyPathfinding>();
        }

        if (monsterAnimator == null)
        {
            monsterAnimator = GetComponent<MonsterAnimator>();
        }

        if (animationDriver == null)
        {
            animationDriver = GetComponent<MonsterMovementAnimationDriver>();
        }
    }

    protected virtual void Start()
    {
        SetBrainState(locomotionState);
    }

    public void SetDistraction(Transform Pos)
    {

    }
    /// <summary>
    /// Overwrites health from the authoritative peer. Observers never compute damage
    /// themselves, so this is the only way their health moves.
    /// </summary>
    public void ApplyNetworkVitalityMirror(float health, float networkMaxHealth)
    {
        maxHealth = Mathf.Max(0f, networkMaxHealth);
        CurrentHealth = Mathf.Clamp(health, 0f, maxHealth);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    /// <summary>
    /// Runs the death presentation on an observer after the owner reported the monster dead.
    /// Goes through <see cref="Die"/> so the animation, physics freeze and cleanup all match.
    /// </summary>
    public void PlayNetworkDeath()
    {
        Die();
    }

    public virtual void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f)
        {
            return;
        }

        // Only the peer running the AI resolves damage; observers receive the result instead.
        if (!MonsterNetworkIdentity.HasMonsterAuthority)
        {
            return;
        }

        float mitigatedDamage = damage * (1f - Mathf.Clamp01(defendValue));
        CurrentHealth = Mathf.Max(0f, CurrentHealth - mitigatedDamage);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f)
        {
            Die();
            return;
        }

        PlayHurt();
    }

    public virtual void PlayAttack()
    {
        if (IsDead)
        {
            return;
        }

        StopMovement();
        SetBrainState(MonsterBrainState.Attacking);
        animationDriver?.PlayAction(MonsterAnimationState.Attack);
        OnAttackStarted();
    }

    public virtual void PlayHurt()
    {
        if (IsDead)
        {
            return;
        }

        if (BrainState == MonsterBrainState.Attacking)
        {
            return;
        }

        animationDriver?.PlayAction(MonsterAnimationState.Hurt, lockState: false);
        OnHurtStarted();
    }

    public virtual void Die()
    {
        if (IsDead)
        {
            return;
        }

        CurrentHealth = 0f;
        StopMovement();
        SetBrainState(MonsterBrainState.Dead);
        animationDriver?.PlayAction(MonsterAnimationState.Death, lockState: true, forceRestart: true);
        OnDeathStarted();
        Destroy(gameObject, deathDestroyDelay);
    }

    public virtual void ResumeLocomotion()
    {
        if (IsDead)
        {
            return;
        }

        animationDriver?.ReleaseActionLock();
        SetBrainState(locomotionState);
        OnLocomotionResumed();
    }

    public virtual void StopMovement()
    {
        if (pathfinding != null)
        {
            pathfinding.Stop();
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    protected void SetMoveDirection(Vector2 direction)
    {
        if (pathfinding == null)
        {
            return;
        }

        pathfinding.MoveInDirection(direction.normalized);
    }

    protected void SetFacingDirection(Vector2 direction)
    {
        monsterAnimator?.SetFacingDirection(direction);
    }

    protected void SetMoveTarget(Vector2 targetPosition)
    {
        if (pathfinding == null)
        {
            return;
        }

        pathfinding.MoveTo(targetPosition);
    }

    protected void SetBrainState(MonsterBrainState nextState)
    {
        BrainState = nextState;
    }

    protected virtual void OnAttackStarted()
    {
        // If an animation driver is available it already handles action playback and locking.
        // As a safe fallback, ensure the animator plays the attack state when no driver is present.
        if (animationDriver == null)
        {
            monsterAnimator?.Play(MonsterAnimationState.Attack, forceRestart: true);
        }
    }

    protected virtual void OnHurtStarted()
    {
        // If an animation driver is available it already handles action playback.
        // As a safe fallback, ensure the animator plays the hurt state when no driver is present.
        if (animationDriver == null)
        {
            monsterAnimator?.Play(MonsterAnimationState.Hurt, forceRestart: true);
        }
    }

    protected virtual void OnDeathStarted()
    {
        // Disable physics and pathfinding when dead.
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        if (pathfinding != null)
        {
            pathfinding.Stop();
        }
    }

    protected virtual void OnLocomotionResumed()
    {
        // Hook for subclasses: implement state changes when returning to normal movement.
        // Example: SlimeMonster checks if target is still in range and updates the brain state.
    }

    public void AnimationEvent_AttackHit()
    {
        if (!IsDead)
        {
            OnAttackHit();
        }
    }

    public void AnimationEvent_ActionFinished()
    {
        ResumeLocomotion();
    }

    public void AnimationEvent_DeathFinished()
    {
        OnDeathFinished();
    }

    protected virtual void OnAttackHit()
    {
        // Default implementation: search for player and deal damage if in range.
        // Subclasses can override to customize attack effects (knockback, special FX, etc.).

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerObject.transform.position);
        if (distanceToPlayer > attackHitRadius)
        {
            return;
        }

        PlayerVitality playerVitality = playerObject.GetComponent<PlayerVitality>();
        if (playerVitality != null)
        {
            playerVitality.TakeDamage(new DamageContext(attackDamageValue));
        }
    }

    protected virtual void OnDeathFinished()
    {
        // Default implementation: destroy the monster after the death animation finishes.
        // Subclasses can override to customize (spawn loot, particles, sounds, etc.).

        Destroy(gameObject);
    }
}
