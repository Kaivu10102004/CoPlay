using Photon.Pun;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour, IWeaponEffectReceiver
{
    private const float MovementThreshold = 0.01f;
    private const string RunParameter = "Run";
    private const string AttackParameter = "Attack";
    private const string DieParameter = "Die";
    private const string AttackSpeedParameter = "AttackSpeed";
    private const string NormalStateParameter = "NormalState";
    private const string SkillStateParameter = "SkillState";
    private const string RunStateParameter = "RunState";
    private const string AttackStateParameter = "AttackState";
    private const string DefaultDeathStateName = "3_Death";
    /// <summary>Matches <see cref="SPUM_Prefabs.PlayAnimation"/> case 1 (Run) — <c>SetFloat("RunState", 0.5f)</c>.</summary>
    private const float SpumAnimatorRunStateBlend = 0.5f;
    private const float SpumAnimatorAttackBlend = 0f;
    private const float SpumAnimatorSkillBlend = 1f;
    private const float SpumAnimatorSwordBlend = 0f;
    private const float SpumAnimatorBowBlend = 0.5f;
    private const float SpumAnimatorMagicBlend = 1f;
    private const string ObstacleLayerName = "Obstacle";
    private const float InitialOverlapDistance = 0.0001f;

    [Header("Movement")]
    [SerializeField] private float baseMoveSpeed = 1f;

    [Header("Collision")]
    [SerializeField] private LayerMask movementBlockLayers = ~0;
    [SerializeField] private float movementSkinWidth = 0.001f;
    [SerializeField] private Collider2D movementCollider;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private SPUM_Prefabs spumCharacter;
    [SerializeField] private WeaponAnimationType weaponType = WeaponAnimationType.Sword;
    [SerializeField] private float actionDuration = 0.45f;
    [FormerlySerializedAs("attackSpeed")]
    [SerializeField] private float attackSpeedMultiplier = 1f;
    [SerializeField] private int normalState = 0;
    [SerializeField] private int runState = 0;
    [SerializeField] private bool forcePlayDeathState = true;
    [SerializeField] private string deathStateName = DefaultDeathStateName;

    [Header("Stats")]
    [SerializeField] private PlayerStats playerStats;

    [Header("Combat")]
    [SerializeField] private PlayerAttackHitbox attackHitbox;
    [SerializeField] private PlayerEquipment playerEquipment;

    [Header("Input")]
    [Tooltip("If set, this component supplies input. Otherwise uses LocalKeyboardGameplayInput on this GameObject, or legacy single-player keyboard (WASD + arrows + J/K/Space).")]
    [SerializeField] private LocalKeyboardGameplayInput gameplayInputOverride;

    private IGameplayInput gameplayInput;
    private PhotonView photonView;
    private Rigidbody2D rb;
    private readonly RaycastHit2D[] movementHits = new RaycastHit2D[8];
    private Vector2 movementInput;
    private float actionTimer;
    private bool isDead;
    private bool isPerformingAction;
    private bool warnedAboutInvalidStats;
    private bool lastNetworkActionIsSkill;
    private byte networkPresentationPacked;

    /// <summary>Owner: world delta from last <see cref="FixedUpdate"/> <c>MovePosition</c> (reliable for network Run when input samples are zero).</summary>
    private Vector2 lastAuthoritativeWorldMoveStep;

    private enum WeaponAnimationType
    {
        Sword,
        Bow,
        Magic
    }

    private enum NetworkPresentationKind : byte
    {
        Idle = 0,
        Run = 1,
        Attack = 2,
        Skill = 3,
        Death = 4,
    }

    private readonly struct WeaponAnimationProfile
    {
        public WeaponAnimationProfile(float normalStateBlend, int spumAttackIndex, int spumSkillIndex)
        {
            NormalStateBlend = normalStateBlend;
            SpumAttackIndex = spumAttackIndex;
            SpumSkillIndex = spumSkillIndex;
        }

        public float NormalStateBlend { get; }
        public int SpumAttackIndex { get; }
        public int SpumSkillIndex { get; }
    }

    public float MoveSpeed
    {
        get => GetMoveSpeed();
        set
        {
            if (playerStats != null && baseMoveSpeed > 0.0001f)
            {
                playerStats.MoveSpeed = value / baseMoveSpeed;
                return;
            }

            baseMoveSpeed = Mathf.Max(0f, value);
        }
    }

    public float AttackSpeed
    {
        get => attackSpeedMultiplier;
        set
        {
            attackSpeedMultiplier = Mathf.Max(0f, value);
            SetAnimatorFloat(AttackSpeedParameter, attackSpeedMultiplier);
        }
    }

    public float moveSpeed
    {
        get => MoveSpeed;
        set => MoveSpeed = value;
    }

    public float attackSpeed
    {
        get => AttackSpeed;
        set => AttackSpeed = value;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        UseDefaultMovementBlockLayersIfNeeded();

        if (movementCollider == null)
        {
            movementCollider = GetComponent<Collider2D>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (spumCharacter == null)
        {
            spumCharacter = GetComponentInChildren<SPUM_Prefabs>();
        }

        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (attackHitbox == null)
        {
            attackHitbox = GetComponent<PlayerAttackHitbox>();
        }

        if (playerEquipment == null)
        {
            playerEquipment = GetComponent<PlayerEquipment>();
        }

        gameplayInput = ResolveGameplayInput();
        photonView = GetComponent<PhotonView>();

        ApplyAnimatorDefaults();
        RefreshWeaponEffectFromEquipment();
        networkPresentationPacked = PackNetworkPresentation(NetworkPresentationKind.Idle, faceRight: false, weaponType);
    }

    private void OnEnable()
    {
        if (playerEquipment == null)
        {
            playerEquipment = GetComponent<PlayerEquipment>();
        }

        if (playerEquipment != null)
        {
            playerEquipment.OnItemEquipped -= HandleItemEquipped;
            playerEquipment.OnItemEquipped += HandleItemEquipped;
            playerEquipment.OnItemUnequipped -= HandleItemUnequipped;
            playerEquipment.OnItemUnequipped += HandleItemUnequipped;
            RefreshWeaponEffectFromEquipment();
        }
    }

    private void OnDisable()
    {
        if (playerEquipment == null)
        {
            return;
        }

        playerEquipment.OnItemEquipped -= HandleItemEquipped;
        playerEquipment.OnItemUnequipped -= HandleItemUnequipped;
    }

    private void LateUpdate()
    {
        if (!IsLocallyControlled())
        {
            return;
        }

        networkPresentationPacked = BuildNetworkPresentationPacked(movementInput, useAuthoritativeMoveStepHint: true);
    }

    public byte GetNetworkPresentationPacked()
    {
        return networkPresentationPacked;
    }

    /// <summary>
    /// Builds presentation for <see cref="IPunObservable"/> writes. Photon may call this before <see cref="Update"/> / <see cref="FixedUpdate"/>,
    /// so input and <see cref="movementInput"/> can still be zero; we also use <see cref="lastAuthoritativeWorldMoveStep"/> from the last physics step.
    /// </summary>
    public byte BuildNetworkPresentationForSerialization()
    {
        if (!IsLocallyControlled())
        {
            return networkPresentationPacked;
        }

        Vector2 locomotionSample = movementInput;
        if (gameplayInput != null && !isDead && !(actionTimer > 0f && isPerformingAction))
        {
            locomotionSample = gameplayInput.ReadMoveAxisNormalized();
        }

        return BuildNetworkPresentationPacked(locomotionSample, useAuthoritativeMoveStepHint: true);
    }

    /// <summary>
    /// Drives animator and SPUM on non-authoritative copies from serialized owner state.
    /// </summary>
    public void ApplyNetworkPresentationFromRemote(byte packed)
    {
        if (IsLocallyControlled())
        {
            return;
        }

        UnpackNetworkPresentation(packed, out NetworkPresentationKind kind, out bool faceRight, out WeaponAnimationType weapon);

        if (spumCharacter != null)
        {
            Vector3 scale = spumCharacter.transform.localScale;
            float ax = Mathf.Abs(scale.x);
            scale.x = faceRight ? -ax : ax;
            spumCharacter.transform.localScale = scale;
        }

        int spumIndex = GetSpumIndexForPresentation(kind, weapon);
        if (spumCharacter != null && spumIndex >= 0)
        {
            spumCharacter.PlayAnimation(spumIndex);
        }

        ApplyAnimatorNetworkPresentation(kind, weapon);
    }

    private static byte PackNetworkPresentation(NetworkPresentationKind kind, bool faceRight, WeaponAnimationType weapon)
    {
        int w = Mathf.Clamp((int)weapon, 0, 2);
        return (byte)(((int)kind & 0x07) | (faceRight ? 0x08 : 0) | (w << 4));
    }

    private static void UnpackNetworkPresentation(byte packed, out NetworkPresentationKind kind, out bool faceRight, out WeaponAnimationType weapon)
    {
        kind = (NetworkPresentationKind)(packed & 0x07);
        faceRight = (packed & 0x08) != 0;
        weapon = (WeaponAnimationType)Mathf.Clamp(packed >> 4, 0, 2);
    }

    private byte BuildNetworkPresentationPacked(Vector2 locomotionForRunIdle, bool useAuthoritativeMoveStepHint)
    {
        bool faceRight = spumCharacter != null && spumCharacter.transform.localScale.x < 0f;

        if (isDead)
        {
            return PackNetworkPresentation(NetworkPresentationKind.Death, faceRight, weaponType);
        }

        if (actionTimer > 0f && isPerformingAction)
        {
            NetworkPresentationKind actionKind = lastNetworkActionIsSkill ? NetworkPresentationKind.Skill : NetworkPresentationKind.Attack;
            return PackNetworkPresentation(actionKind, faceRight, weaponType);
        }

        bool wantsRun = locomotionForRunIdle.sqrMagnitude > MovementThreshold;
        if (!wantsRun && useAuthoritativeMoveStepHint && lastAuthoritativeWorldMoveStep.sqrMagnitude >= GetMinNetworkMoveStepSqr())
        {
            wantsRun = true;
        }

        if (wantsRun)
        {
            return PackNetworkPresentation(NetworkPresentationKind.Run, faceRight, weaponType);
        }

        return PackNetworkPresentation(NetworkPresentationKind.Idle, faceRight, weaponType);
    }

    private float GetMinNetworkMoveStepSqr()
    {
        float step = GetMoveSpeed() * Time.fixedDeltaTime * 0.04f;
        return Mathf.Max(step * step, 1e-12f);
    }

    private int GetSpumIndexForPresentation(NetworkPresentationKind kind, WeaponAnimationType weapon)
    {
        switch (kind)
        {
            case NetworkPresentationKind.Run:
                return 1;
            case NetworkPresentationKind.Death:
                return 2;
            case NetworkPresentationKind.Attack:
                return GetAttackAnimationIndexForWeapon(weapon);
            case NetworkPresentationKind.Skill:
                return GetSkillAnimationIndexForWeapon(weapon);
            default:
                return 0;
        }
    }

    private int GetAttackAnimationIndexForWeapon(WeaponAnimationType w)
    {
        return GetWeaponAnimationProfile(w).SpumAttackIndex;
    }

    private int GetSkillAnimationIndexForWeapon(WeaponAnimationType w)
    {
        return GetWeaponAnimationProfile(w).SpumSkillIndex;
    }

    /// <summary>
    /// SPUM uses a <b>float</b> <c>RunState</c> (0 idle, <see cref="SpumAnimatorRunStateBlend"/> run) in <see cref="SPUM_Prefabs.PlayAnimation"/>.
    /// Writing int <c>runState</c> (often 0) via <see cref="SetAnimatorStateValue"/> overwrites that float with 0 and removes run on remotes.
    /// </summary>
    private void SetAnimatorRunStateForLocomotion(bool isRunLocomotionBlend)
    {
        if (animator == null)
        {
            return;
        }

        if (!TryGetParameter(RunStateParameter, out AnimatorControllerParameter parameter))
        {
            return;
        }

        if (parameter.type == AnimatorControllerParameterType.Float)
        {
            animator.SetFloat(RunStateParameter, isRunLocomotionBlend ? SpumAnimatorRunStateBlend : 0f);
            return;
        }

        SetAnimatorStateValue(RunStateParameter, isRunLocomotionBlend ? runState : 0);
    }

    private void ApplyAnimatorNetworkPresentation(NetworkPresentationKind kind, WeaponAnimationType weapon)
    {
        if (kind == NetworkPresentationKind.Death)
        {
            SetAnimatorAttack(false);
            SetAnimatorRun(false);
            SetAnimatorBool(DieParameter, true);
            SetAnimatorStateValue(SkillStateParameter, 0);
            SetAnimatorStateValue(AttackStateParameter, 0);

            if (forcePlayDeathState && animator != null && !string.IsNullOrEmpty(deathStateName))
            {
                animator.Play(deathStateName, 0, 0f);
            }

            return;
        }

        SetAnimatorBool(DieParameter, false);

        switch (kind)
        {
            case NetworkPresentationKind.Run:
                SetAnimatorRun(true);
                SetAnimatorAttack(false);
                SetAnimatorStateValue(AttackStateParameter, 0);
                SetAnimatorStateValue(SkillStateParameter, 0);
                SetAnimatorStateValue(NormalStateParameter, normalState);
                SetAnimatorRunStateForLocomotion(true);
                break;

            case NetworkPresentationKind.Attack:
                SetAnimatorRun(false);
                ApplyAnimatorActionState(weapon, isSkill: false);
                SetAnimatorAttack(true);
                SetAnimatorStateValue(RunStateParameter, 0);
                break;

            case NetworkPresentationKind.Skill:
                SetAnimatorRun(false);
                ApplyAnimatorActionState(weapon, isSkill: true);
                SetAnimatorAttack(false);
                SetAnimatorStateValue(RunStateParameter, 0);
                break;

            default:
                SetAnimatorRun(false);
                SetAnimatorAttack(false);
                SetAnimatorStateValue(AttackStateParameter, 0);
                SetAnimatorStateValue(SkillStateParameter, 0);
                SetAnimatorStateValue(NormalStateParameter, normalState);
                SetAnimatorStateValue(RunStateParameter, 0);
                break;
        }
    }

    private bool IsLocallyControlled()
    {
        if (photonView == null)
        {
            return true;
        }

        if (!PhotonNetwork.InRoom)
        {
            return true;
        }

        return photonView.IsMine;
    }

    private IGameplayInput ResolveGameplayInput()
    {
        if (gameplayInputOverride != null)
        {
            return gameplayInputOverride;
        }

        LocalKeyboardGameplayInput onSameObject = GetComponent<LocalKeyboardGameplayInput>();
        if (onSameObject != null)
        {
            return onSameObject;
        }

        return new LegacySharedKeyboardGameplayInput();
    }

    private void OnValidate()
    {
        movementSkinWidth = Mathf.Max(0f, movementSkinWidth);
    }

    private void Update()
    {
        if (isDead)
        {
            movementInput = Vector2.zero;
            UpdateAnimatorLocomotion(false);
            return;
        }

        if (!IsLocallyControlled())
        {
            movementInput = Vector2.zero;
            return;
        }

        HandleActionInput();

        if (actionTimer > 0f)
        {
            actionTimer -= Time.deltaTime;
            movementInput = Vector2.zero;

            if (actionTimer <= 0f)
            {
                isPerformingAction = false;
                SetAnimatorAttack(false);
                SetAnimatorStateValue(AttackStateParameter, 0);
                SetAnimatorStateValue(SkillStateParameter, 0);
            }

            UpdateAnimatorLocomotion(false);
            return;
        }

        movementInput = gameplayInput.ReadMoveAxisNormalized();
        UpdateAnimatorLocomotion(movementInput.sqrMagnitude > MovementThreshold);
        UpdateFacing();
        UpdateSpumAnimation();
    }

    private void FixedUpdate()
    {
        if (!IsLocallyControlled())
        {
            return;
        }

        Vector2 before = rb.position;
        Vector2 nextPosition = GetNextMovePosition();
        lastAuthoritativeWorldMoveStep = nextPosition - before;
        rb.MovePosition(nextPosition);
    }

    private Vector2 GetNextMovePosition()
    {
        Vector2 moveDelta = movementInput * GetMoveSpeed() * Time.fixedDeltaTime;
        if (moveDelta.sqrMagnitude <= 0.000001f || movementCollider == null)
        {
            return rb.position + moveDelta;
        }

        return MoveWithCollisionCast(rb.position, moveDelta);
    }

    private Vector2 MoveWithCollisionCast(Vector2 currentPosition, Vector2 moveDelta)
    {
        float distance = moveDelta.magnitude;
        if (distance <= 0.000001f)
        {
            return currentPosition;
        }

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(movementBlockLayers);
        filter.useLayerMask = true;
        filter.useTriggers = false;

        Vector2 direction = moveDelta / distance;
        int hitCount = movementCollider.Cast(direction, filter, movementHits, distance + movementSkinWidth);
        distance = GetNearestBlockingDistance(distance, hitCount, zoneBlockersOnly: true);

        filter.SetLayerMask(Physics2D.AllLayers);
        filter.useTriggers = true;
        hitCount = movementCollider.Cast(direction, filter, movementHits, distance + movementSkinWidth);
        distance = GetNearestBlockingDistance(distance, hitCount, zoneBlockersOnly: true);

        return currentPosition + direction * distance;
    }

    private float GetNearestBlockingDistance(float currentDistance, int hitCount, bool zoneBlockersOnly)
    {
        float distance = currentDistance;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = movementHits[i];
            if (hit.collider == null)
            {
                continue;
            }

            if (hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (hit.distance <= Mathf.Max(InitialOverlapDistance, movementSkinWidth))
            {
                continue;
            }

            bool isZoneBlocker = MapZoneBlockerBootstrap.IsBlockingZoneCollider(hit.collider);
            if (zoneBlockersOnly && !isZoneBlocker)
            {
                continue;
            }

            if (hit.collider.isTrigger && !isZoneBlocker)
            {
                continue;
            }

            distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - movementSkinWidth));
        }

        return distance;
    }

    private void UseDefaultMovementBlockLayersIfNeeded()
    {
        int obstacleLayer = LayerMask.NameToLayer(ObstacleLayerName);
        if (obstacleLayer >= 0)
        {
            movementBlockLayers = 1 << obstacleLayer;
        }
    }

    private void HandleActionInput()
    {
        if (gameplayInput.WasDeathPressedThisFrame())
        {
            PlayDeathAnimation();
            return;
        }

        if (actionTimer > 0f)
        {
            return;
        }

        if (gameplayInput.WasAttackPressedThisFrame())
        {
            PlayAttackAnimation();
            return;
        }

        if (gameplayInput.WasSkillPressedThisFrame())
        {
            PlaySkillAnimation();
        }
    }

    public void SetWeaponEffect(EquipmentItemDefinition weaponItem)
    {
        weaponType = ConvertWeaponType(weaponItem != null ? weaponItem.WeaponType : EquipmentWeaponType.Sword);
        ApplyAnimatorWeaponStateDefaults();
        networkPresentationPacked = BuildNetworkPresentationPacked(movementInput, useAuthoritativeMoveStepHint: true);
    }

    private void HandleItemEquipped(EquipmentItemDefinition previousItem, EquipmentItemDefinition newItem)
    {
        if (newItem != null && newItem.SlotType == EquipmentSlotType.Weapon)
        {
            SetWeaponEffect(newItem);
        }
    }

    private void HandleItemUnequipped(EquipmentSlotType slotType, EquipmentItemDefinition removedItem)
    {
        if (slotType == EquipmentSlotType.Weapon)
        {
            SetWeaponEffect(null);
        }
    }

    private void RefreshWeaponEffectFromEquipment()
    {
        if (playerEquipment == null)
        {
            return;
        }

        SetWeaponEffect(playerEquipment.GetEquippedItem(EquipmentSlotType.Weapon));
    }

    private static WeaponAnimationType ConvertWeaponType(EquipmentWeaponType equipmentWeaponType)
    {
        switch (equipmentWeaponType)
        {
            case EquipmentWeaponType.Bow:
                return WeaponAnimationType.Bow;
            case EquipmentWeaponType.Magic:
                return WeaponAnimationType.Magic;
            default:
                return WeaponAnimationType.Sword;
        }
    }

    private float GetMoveSpeed()
    {
        if (playerStats == null)
        {
            return baseMoveSpeed;
        }

        if (warnedAboutInvalidStats)
        {
            return baseMoveSpeed;
        }

        try
        {
            return baseMoveSpeed * playerStats.GetValue(PlayerStatType.MoveSpeed);
        }
        catch (System.Exception exception)
        {
            if (!warnedAboutInvalidStats)
            {
                Debug.LogWarning($"{nameof(PlayerMovement)} is falling back to base move speed because {nameof(PlayerStats)} is not ready: {exception.Message}", this);
                warnedAboutInvalidStats = true;
            }

            playerStats = null;
            return baseMoveSpeed;
        }
    }

    private void PlayAttackAnimation()
    {
        lastNetworkActionIsSkill = false;
        isPerformingAction = true;
        actionTimer = actionDuration;
        SetAnimatorRun(false);
        ApplyAnimatorActionState(weaponType, isSkill: false);
        SetAnimatorAttack(true);

        if (spumCharacter != null)
        {
            spumCharacter.PlayAnimation(GetAttackAnimationIndex());
        }

        attackHitbox?.TriggerHit();
    }

    private void PlaySkillAnimation()
    {
        lastNetworkActionIsSkill = true;
        isPerformingAction = true;
        actionTimer = actionDuration;
        SetAnimatorRun(false);
        ApplyAnimatorActionState(weaponType, isSkill: true);
        SetAnimatorAttack(false);

        if (spumCharacter != null)
        {
            spumCharacter.PlayAnimation(GetSkillAnimationIndex());
        }
    }

    public void Die()
    {
        PlayDeathAnimation();
    }

    public void Respawn()
    {
        isDead = false;
        actionTimer = 0f;
        isPerformingAction = false;
        movementInput = Vector2.zero;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        SetAnimatorBool(DieParameter, false);
        SetAnimatorAttack(false);
        SetAnimatorRun(false);
    }

    private void PlayDeathAnimation()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        actionTimer = 0f;
        movementInput = Vector2.zero;
        SetAnimatorAttack(false);
        SetAnimatorRun(false);
        SetAnimatorBool(DieParameter, true);

        if (forcePlayDeathState && animator != null && !string.IsNullOrEmpty(deathStateName))
        {
            animator.Play(deathStateName, 0, 0f);
        }

        if (spumCharacter != null)
        {
            spumCharacter.PlayAnimation(2);
        }
    }

    private void UpdateAnimatorLocomotion(bool isRunning)
    {
        SetAnimatorRun(isRunning && !isPerformingAction);

        if (!isPerformingAction)
        {
            SetAnimatorAttack(false);
            SetAnimatorStateValue(AttackStateParameter, 0);
            SetAnimatorStateValue(SkillStateParameter, 0);
            SetAnimatorStateValue(NormalStateParameter, normalState);
        }
        else
        {
            ApplyAnimatorActionState(weaponType, lastNetworkActionIsSkill);
        }

        if (!isDead)
        {
            SetAnimatorBool(DieParameter, false);
        }

        SetAnimatorRunStateForLocomotion(isRunning);
    }

    private void UpdateSpumAnimation()
    {
        if (spumCharacter == null)
        {
            return;
        }

        if (movementInput.sqrMagnitude > MovementThreshold)
        {
            spumCharacter.PlayAnimation(1);
            return;
        }

        spumCharacter.PlayAnimation(0);
    }

    private void UpdateFacing()
    {
        if (spumCharacter == null || Mathf.Abs(movementInput.x) < MovementThreshold)
        {
            return;
        }

        Vector3 scale = spumCharacter.transform.localScale;
        scale.x = movementInput.x > 0f ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
        spumCharacter.transform.localScale = scale;
    }

    private void ApplyAnimatorDefaults()
    {
        if (animator == null)
        {
            return;
        }

        SetAnimatorBool(RunParameter, false);
        SetAnimatorBool(AttackParameter, false);
        SetAnimatorBool(DieParameter, false);
        SetAnimatorFloat(AttackSpeedParameter, attackSpeedMultiplier);
        SetAnimatorStateValue(NormalStateParameter, normalState);
        SetAnimatorStateValue(SkillStateParameter, 0);
        SetAnimatorStateValue(RunStateParameter, runState);
        SetAnimatorStateValue(AttackStateParameter, 0);
    }

    private void ApplyAnimatorWeaponStateDefaults()
    {
        if (isPerformingAction)
        {
            ApplyAnimatorActionState(weaponType, lastNetworkActionIsSkill);
            return;
        }

        SetAnimatorStateValue(SkillStateParameter, 0);
        SetAnimatorStateValue(AttackStateParameter, 0);
        SetAnimatorStateValue(NormalStateParameter, normalState);
    }

    private void SetAnimatorRun(bool value)
    {
        SetAnimatorBool(RunParameter, value);
    }

    private void SetAnimatorAttack(bool value)
    {
        SetAnimatorBool(AttackParameter, value);
    }

    private void SetAnimatorBool(string parameterName, bool value)
    {
        if (animator == null)
        {
            return;
        }

        if (!TryGetParameter(parameterName, out AnimatorControllerParameter parameter))
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning($"[PlayerMovement] Animator on '{animator.gameObject.name}' has no parameter '{parameterName}'. Controller: {animator.runtimeAnimatorController}", animator);
#endif
            return;
        }

        if (parameter.type == AnimatorControllerParameterType.Bool)
        {
            animator.SetBool(parameterName, value);
            return;
        }

        if (parameter.type == AnimatorControllerParameterType.Trigger)
        {
            if (value)
            {
                animator.SetTrigger(parameterName);
            }
            else
            {
                animator.ResetTrigger(parameterName);
            }
        }
    }

    private void SetAnimatorFloat(string parameterName, float value)
    {
        if (animator == null || !TryGetParameter(parameterName, out AnimatorControllerParameter parameter))
        {
            return;
        }

        if (parameter.type == AnimatorControllerParameterType.Float)
        {
            animator.SetFloat(parameterName, value);
            return;
        }

        if (parameter.type == AnimatorControllerParameterType.Int)
        {
            animator.SetInteger(parameterName, Mathf.RoundToInt(value));
            return;
        }

        if (parameter.type == AnimatorControllerParameterType.Bool)
        {
            animator.SetBool(parameterName, value > 0f);
        }
    }

    private void SetAnimatorStateValue(string parameterName, int value)
    {
        if (animator == null || !TryGetParameter(parameterName, out AnimatorControllerParameter parameter))
        {
            return;
        }

        switch (parameter.type)
        {
            case AnimatorControllerParameterType.Int:
                animator.SetInteger(parameterName, value);
                break;
            case AnimatorControllerParameterType.Float:
                animator.SetFloat(parameterName, value);
                break;
            case AnimatorControllerParameterType.Bool:
                animator.SetBool(parameterName, value != 0);
                break;
            case AnimatorControllerParameterType.Trigger:
                if (value != 0)
                {
                    animator.SetTrigger(parameterName);
                }
                else
                {
                    animator.ResetTrigger(parameterName);
                }
                break;
        }
    }

    private bool TryGetParameter(string parameterName, out AnimatorControllerParameter result)
    {
        result = null;

        if (animator == null || string.IsNullOrEmpty(parameterName))
        {
            return false;
        }

        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter parameter = parameters[i];
            if (parameter.name == parameterName)
            {
                result = parameter;
                return true;
            }
        }

        return false;
    }

    private static WeaponAnimationProfile GetWeaponAnimationProfile(WeaponAnimationType w)
    {
        switch (w)
        {
            case WeaponAnimationType.Bow:
                return new WeaponAnimationProfile(SpumAnimatorBowBlend, 5, 8);
            case WeaponAnimationType.Magic:
                return new WeaponAnimationProfile(SpumAnimatorMagicBlend, 6, 9);
            default:
                return new WeaponAnimationProfile(SpumAnimatorSwordBlend, 4, 7);
        }
    }

    private int GetAttackAnimationIndex()
    {
        return GetAttackAnimationIndexForWeapon(weaponType);
    }

    private int GetSkillAnimationIndex()
    {
        return GetSkillAnimationIndexForWeapon(weaponType);
    }

    private void ApplyAnimatorActionState(WeaponAnimationType actionWeaponType, bool isSkill)
    {
        WeaponAnimationProfile profile = GetWeaponAnimationProfile(actionWeaponType);
        SetAnimatorFloat(AttackStateParameter, isSkill ? SpumAnimatorSkillBlend : SpumAnimatorAttackBlend);
        SetAnimatorFloat(SkillStateParameter, isSkill ? SpumAnimatorSkillBlend : SpumAnimatorAttackBlend);
        SetAnimatorFloat(NormalStateParameter, profile.NormalStateBlend);
    }
}
