using System;
using UnityEngine;

[Serializable]
public struct MonsterAnimationStateConfig
{
    [field: SerializeField] public MonsterAnimationState State { get; private set; }
    [field: SerializeField] public string AnimatorStateName { get; private set; }
    [field: SerializeField] public int AnimatorLayer { get; private set; }
    [field: SerializeField] public float CrossFadeDuration { get; private set; }

    public bool IsValid =>
        State != MonsterAnimationState.None &&
        !string.IsNullOrWhiteSpace(AnimatorStateName);
}
