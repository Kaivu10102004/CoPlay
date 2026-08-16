using System;
using System.Collections;
using UnityEngine;

public class BossMonster : MonsterBase
{
    private enum BossPhase { Idle, WaveActive, Vulnerable }

    [Header("Detection")]
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private string playerTag = "Player";

    [Header("Summoning")]
    [SerializeField] private Transform[] summonPoints;
    [SerializeField] private GameObject[] minionPrefabs;

    [Header("Timing")]
    [SerializeField] private float vulnerableWindow = 15f;

    public event Action OnActivated;

    private BossPhase phase = BossPhase.Idle;
    private Transform target;
    private GameObject[] activeWave = new GameObject[4];
    private float vulnerableTimer;
    private bool isActivated;

    protected override void Awake()
    {
        base.Awake();
        movespeed = 0f;
    }

    protected override void Start()
    {
        base.Start();
        TryFindTarget();
    }

    public void Activate()
    {
        isActivated = true;
        OnActivated?.Invoke();
    }

    private void Update()
    {
        if (IsDead || !isActivated) return;

        if (target == null) TryFindTarget();

        switch (phase)
        {
            case BossPhase.Idle:
                if (target != null && Vector2.Distance(transform.position, target.position) <= detectionRange)
                    StartWave();
                break;

            case BossPhase.WaveActive:
                if (IsWaveCleared())
                    StartVulnerablePhase();
                break;

            case BossPhase.Vulnerable:
                vulnerableTimer -= Time.deltaTime;
                if (vulnerableTimer <= 0f)
                    StartWave();
                break;
        }
    }

    public override void TakeDamage(float damage)
    {
        if (phase != BossPhase.Vulnerable) return;
        base.TakeDamage(damage);
    }

    public override void StopMovement()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void ResumeLocomotion()
    {
        if (IsDead) return;
        SetBrainState(MonsterBrainState.Idle);
    }

    protected override void OnDeathStarted()
    {
        base.OnDeathStarted();
        target = null;
        DestroyRemainingMinions();
    }

    private void StartWave()
    {
        phase = BossPhase.WaveActive;

        for (int i = 0; i < activeWave.Length; i++)
        {
            if (summonPoints == null || i >= summonPoints.Length || summonPoints[i] == null) continue;
            if (minionPrefabs == null || minionPrefabs.Length == 0) continue;

            GameObject prefab = minionPrefabs[UnityEngine.Random.Range(0, minionPrefabs.Length)];
            if (prefab == null) continue;

            GameObject spawned = Instantiate(prefab, summonPoints[i].position, Quaternion.identity);
            MonsterBase monster = spawned.GetComponentInChildren<MonsterBase>();
            activeWave[i] = monster != null ? monster.gameObject : spawned;
        }
    }

    private bool IsWaveCleared()
    {
        foreach (GameObject minion in activeWave)
            if (minion != null) return false;
        return true;
    }

    private void StartVulnerablePhase()
    {
        phase = BossPhase.Vulnerable;
        vulnerableTimer = vulnerableWindow;
    }

    private void DestroyRemainingMinions()
    {
        foreach (GameObject minion in activeWave)
            if (minion != null) Destroy(minion);
    }

    private void TryFindTarget()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject != null)
            target = playerObject.transform;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        if (summonPoints != null)
        {
            Gizmos.color = new Color(0.6f, 0f, 1f);
            foreach (Transform point in summonPoints)
                if (point != null) Gizmos.DrawWireSphere(point.position, 0.4f);
        }
    }
#endif
}

/*  ============================================================
    PREVIOUS IMPLEMENTATION (AOE slam + phase 2 charge/summon)
    ============================================================

using System;
using System.Collections;
using UnityEngine;

public class BossMonster : MonsterBase
{
    [Header("Target")]
    [SerializeField] private string playerTag = "Player";

    [Header("Detection & Attack")]
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float slamHitRadius = 3f;
    [SerializeField] private float attackCooldown = 2.5f;
    [SerializeField] private float attackWindup = 0.5f;

    [Header("Phase 2")]
    [SerializeField] private float phase2Threshold = 0.5f;
    [SerializeField] private float summonInterval = 6f;
    [SerializeField] private Transform[] summonPoints;
    [SerializeField] private GameObject[] minionPrefabs;

    public event Action OnActivated;
    public event Action OnPhaseChanged;

    private Transform target;
    private float attackCooldownTimer;
    private float summonTimer;
    private bool isPhase2;

    protected override void Awake()
    {
        base.Awake();
        movespeed = 0f;
        TryFindTarget();
    }

    protected override void Start()
    {
        base.Start();
        summonTimer = summonInterval;
    }

    private void Update()
    {
        if (IsDead) return;
        if (attackCooldownTimer > 0f) attackCooldownTimer -= Time.deltaTime;
        if (target == null) TryFindTarget();
        if (IsBusy) return;

        if (isPhase2)
        {
            summonTimer -= Time.deltaTime;
            if (summonTimer <= 0f) { SummonMinions(); summonTimer = summonInterval; }
        }

        if (target != null && Vector2.Distance(transform.position, target.position) <= detectionRange)
            if (attackCooldownTimer <= 0f) PlayAttack();
    }

    public override void TakeDamage(float damage)
    {
        base.TakeDamage(damage);
        if (!isPhase2 && !IsDead && CurrentHealth <= MaxHealth * phase2Threshold)
            EnterPhase2();
    }

    public override void StopMovement()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void PlayAttack()
    {
        if (attackCooldownTimer > 0f || IsDead) return;
        attackCooldownTimer = attackCooldown;
        base.PlayAttack();
    }

    public override void ResumeLocomotion()
    {
        if (IsDead) return;
        animationDriver?.ReleaseActionLock();
        SetBrainState(MonsterBrainState.Idle);
    }

    protected override void OnAttackStarted()
    {
        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        yield return new WaitForSeconds(attackWindup);
        OnAttackHit();
        yield return new WaitForSeconds(attackCooldown * 0.5f);
        ResumeLocomotion();
    }

    protected override void OnHurtStarted() { }

    protected override void OnAttackHit()
    {
        if (target == null) return;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, slamHitRadius);
        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag(playerTag)) continue;
            PlayerVitality vitality = hit.GetComponent<PlayerVitality>();
            if (vitality != null) vitality.TakeDamage(new DamageContext(attackDamage));
        }
    }

    protected override void OnDeathStarted()
    {
        base.OnDeathStarted();
        target = null;
        locomotionRecoveryTimer = 0f;
    }

    private void EnterPhase2()
    {
        isPhase2 = true;
        summonTimer = 1f;
        OnPhaseChanged?.Invoke();
    }

    private void SummonMinions()
    {
        if (summonPoints == null || summonPoints.Length == 0) return;
        if (minionPrefabs == null || minionPrefabs.Length == 0) return;
        foreach (Transform point in summonPoints)
        {
            if (point == null) continue;
            GameObject prefab = minionPrefabs[UnityEngine.Random.Range(0, minionPrefabs.Length)];
            if (prefab != null) Instantiate(prefab, point.position, Quaternion.identity);
        }
    }

    private void TryFindTarget()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject != null) target = playerObject.transform;
    }
}

    ============================================================ */
