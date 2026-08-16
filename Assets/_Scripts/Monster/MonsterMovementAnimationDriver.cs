using UnityEngine;

[DisallowMultipleComponent]
public class MonsterMovementAnimationDriver : MonoBehaviour
{
    [SerializeField] private MonsterAnimator monsterAnimator;
    [SerializeField] private Rigidbody2D targetRigidbody;
    [SerializeField] private float walkEnterThreshold = 0.08f;
    [SerializeField] private float walkExitThreshold = 0.04f;
    [SerializeField] private float runEnterThreshold = 2f;
    [SerializeField] private float runExitThreshold = 1.7f;
    [SerializeField] private bool lockAnimationDuringAction = true;
    [SerializeField] private bool autoReleaseActionLock = true;
    [SerializeField] private float actionFinishedThreshold = 0.98f;

    private bool isActionLocked;
    private MonsterAnimationState lockedActionState = MonsterAnimationState.None;
    private MonsterAnimationState locomotionState = MonsterAnimationState.Idle;

    private void Awake()
    {
        if (monsterAnimator == null)
        {
            monsterAnimator = GetComponent<MonsterAnimator>();
        }

        if (targetRigidbody == null)
        {
            targetRigidbody = GetComponent<Rigidbody2D>();
        }
    }

    private void Update()
    {
        if (monsterAnimator == null || targetRigidbody == null)
        {
            return;
        }

        if (lockAnimationDuringAction && isActionLocked)
        {
            if (autoReleaseActionLock && monsterAnimator.IsStateFinished(lockedActionState, actionFinishedThreshold))
            {
                ReleaseActionLock();
            }
            else
            {
                return;
            }
        }

        float speed = targetRigidbody.linearVelocity.magnitude;
        if (speed >= walkExitThreshold)
        {
            monsterAnimator.SetFacingDirection(targetRigidbody.linearVelocity);
        }

        locomotionState = ResolveLocomotionState(speed);
        monsterAnimator.Play(locomotionState);
    }

    public void PlayAction(MonsterAnimationState actionState, bool lockState = true, bool forceRestart = true)
    {
        if (monsterAnimator == null)
        {
            return;
        }

        isActionLocked = lockAnimationDuringAction && lockState;
        lockedActionState = isActionLocked ? actionState : MonsterAnimationState.None;
        monsterAnimator.Play(actionState, forceRestart);
    }

    public void ReleaseActionLock()
    {
        isActionLocked = false;
        lockedActionState = MonsterAnimationState.None;
    }

    private MonsterAnimationState ResolveLocomotionState(float speed)
    {
        bool hasRun = monsterAnimator.HasState(MonsterAnimationState.Run);
        bool hasWalk = monsterAnimator.HasState(MonsterAnimationState.Walk);

        switch (locomotionState)
        {
            case MonsterAnimationState.Run:
                if (hasRun && speed >= runExitThreshold)
                {
                    return MonsterAnimationState.Run;
                }

                if (hasWalk && speed >= walkEnterThreshold)
                {
                    return MonsterAnimationState.Walk;
                }

                return MonsterAnimationState.Idle;

            case MonsterAnimationState.Walk:
                if (hasRun && speed >= runEnterThreshold)
                {
                    return MonsterAnimationState.Run;
                }

                if (hasWalk && speed >= walkExitThreshold)
                {
                    return MonsterAnimationState.Walk;
                }

                return MonsterAnimationState.Idle;

            default:
                if (hasRun && speed >= runEnterThreshold)
                {
                    return MonsterAnimationState.Run;
                }

                if (hasWalk && speed >= walkEnterThreshold)
                {
                    return MonsterAnimationState.Walk;
                }

                return MonsterAnimationState.Idle;
        }
    }
}
