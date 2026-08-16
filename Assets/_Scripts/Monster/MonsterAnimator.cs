using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class MonsterAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private MonsterAnimationState defaultState = MonsterAnimationState.Idle;
    [SerializeField] private List<MonsterAnimationStateConfig> stateConfigs = new();
    [SerializeField] private bool useDirectionalStateNames;
    [SerializeField] private string frontSuffix = "_f";
    [SerializeField] private string backSuffix = "_b";
    [SerializeField] private string leftSuffix = "_l";
    [SerializeField] private string rightSuffix = "_r";

    private readonly Dictionary<MonsterAnimationState, MonsterAnimationStateConfig> stateLookup = new();
    private string currentDirectionSuffix = "_f";
    private string currentAnimatorStateName;

    public MonsterAnimationState CurrentState { get; private set; } = MonsterAnimationState.None;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        RebuildLookup();
    }

    private void Start()
    {
        Play(defaultState, true);
    }

    public void Play(MonsterAnimationState state, bool forceRestart = false)
    {
        if (animator == null)
        {
            Debug.LogWarning($"{nameof(MonsterAnimator)} on {name} has no Animator assigned.", this);
            return;
        }

        if (!TryGetConfig(state, out MonsterAnimationStateConfig config))
        {
            Debug.LogWarning($"No animation config found for state {state} on {name}.", this);
            return;
        }

        if (!forceRestart && CurrentState == state)
        {
            return;
        }

        string animatorStateName = ResolveAnimatorStateName(state, config.AnimatorStateName);
        animator.CrossFade(animatorStateName, config.CrossFadeDuration, config.AnimatorLayer);
        CurrentState = state;
        currentAnimatorStateName = animatorStateName;
    }

    public bool HasState(MonsterAnimationState state)
    {
        return stateLookup.ContainsKey(state);
    }

    public bool IsStateFinished(MonsterAnimationState state, float normalizedTimeThreshold = 0.98f)
    {
        if (animator == null || !TryGetConfig(state, out MonsterAnimationStateConfig config))
        {
            return false;
        }

        if (animator.IsInTransition(config.AnimatorLayer))
        {
            return false;
        }

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(config.AnimatorLayer);
        string animatorStateName = CurrentState == state && !string.IsNullOrWhiteSpace(currentAnimatorStateName)
            ? currentAnimatorStateName
            : ResolveAnimatorStateName(state, config.AnimatorStateName);
        int stateHash = Animator.StringToHash(animatorStateName);

        return stateInfo.shortNameHash == stateHash && stateInfo.normalizedTime >= normalizedTimeThreshold;
    }

    public void SetFacingDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        currentDirectionSuffix = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? direction.x < 0f ? leftSuffix : rightSuffix
            : direction.y < 0f ? frontSuffix : backSuffix;
    }

    public void RebuildLookup()
    {
        stateLookup.Clear();

        foreach (MonsterAnimationStateConfig config in stateConfigs)
        {
            if (!config.IsValid)
            {
                continue;
            }

            stateLookup[config.State] = config;
        }
    }

    private bool TryGetConfig(MonsterAnimationState state, out MonsterAnimationStateConfig config)
    {
        return stateLookup.TryGetValue(state, out config);
    }

    private string ResolveAnimatorStateName(MonsterAnimationState state, string configuredStateName)
    {
        if (!useDirectionalStateNames || !IsDirectionalState(state))
        {
            return configuredStateName;
        }

        string baseName = StripDirectionSuffix(configuredStateName);
        return $"{baseName}{currentDirectionSuffix}";
    }

    private bool IsDirectionalState(MonsterAnimationState state)
    {
        return state == MonsterAnimationState.Idle ||
            state == MonsterAnimationState.Walk ||
            state == MonsterAnimationState.Run ||
            state == MonsterAnimationState.Hurt ||
            state == MonsterAnimationState.Attack ||
            state == MonsterAnimationState.Death;
    }

    private string StripDirectionSuffix(string stateName)
    {
        if (stateName.EndsWith(frontSuffix) ||
            stateName.EndsWith(backSuffix) ||
            stateName.EndsWith(leftSuffix) ||
            stateName.EndsWith(rightSuffix))
        {
            return stateName.Substring(0, stateName.Length - 2);
        }

        return stateName;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        RebuildLookup();
    }
#endif
}
