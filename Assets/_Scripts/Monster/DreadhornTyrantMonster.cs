using System.Collections.Generic;
using UnityEngine;

public sealed class DreadhornTyrantMonster : SlimeMonster
{
    private enum AttackMode
    {
        Normal,
        Skill01,
        Skill02,
        Skill03,
    }

    [Header("Boss Skills")]
    [SerializeField, Range(0f, 1f)] private float skillChance = 0.45f;
    [SerializeField, Range(0f, 1f)] private float skill01Weight = 0.5f;
    [SerializeField] private float skill01Damage = 22f;
    [SerializeField] private float skill01Radius = 2.2f;
    [SerializeField] private Vector2 skill01Offset = Vector2.zero;
    [SerializeField] private float skill02Damage = 28f;
    [SerializeField] private float skill02Radius = 3.2f;
    [SerializeField] private Vector2 skill02Offset = Vector2.zero;
    [SerializeField] private float skill03Damage = 35f;
    [SerializeField] private float skill03Radius = 2.8f;
    [SerializeField] private Vector2 skill03LandingOffset = Vector2.zero;
    [SerializeField] private float skill03MinDistance = 5f;
    [SerializeField] private float skill03MaxDistance = 14f;
    [SerializeField, Range(0f, 1f)] private float skill03Chance = 0.35f;

    [Header("Skill Targeting")]
    [SerializeField] private string targetPlayerTag = "Player";

    private AttackMode pendingAttackMode = AttackMode.Normal;
    private Vector3 pendingSkill03LandingPosition;

    public override void PlayAttack()
    {
        pendingAttackMode = RollAttackMode();
        base.PlayAttack();
    }

    protected override void OnAttackHit()
    {
        switch (pendingAttackMode)
        {
            case AttackMode.Skill01:
                CastSkill01();
                break;

            case AttackMode.Skill02:
                CastSkill02();
                break;

            case AttackMode.Skill03:
                CastSkill03();
                break;

            default:
                base.OnAttackHit();
                break;
        }

        pendingAttackMode = AttackMode.Normal;
    }

    protected override void OnAttackStarted()
    {
        base.OnAttackStarted();

        switch (pendingAttackMode)
        {
            case AttackMode.Skill01:
                PlayBossAction(MonsterAnimationState.Skill01);
                break;

            case AttackMode.Skill02:
                PlayBossAction(MonsterAnimationState.Skill02);
                break;

            case AttackMode.Skill03:
                PlayBossAction(MonsterAnimationState.Skill03);
                break;
        }
    }

    protected override bool TryStartSpecialAttack(float distanceToTarget, Vector2 toTarget)
    {
        if (!CanStartAttack ||
            distanceToTarget < skill03MinDistance ||
            distanceToTarget > skill03MaxDistance ||
            Random.value > skill03Chance)
        {
            return false;
        }

        pendingAttackMode = AttackMode.Skill03;
        pendingSkill03LandingPosition = GetPlayerPositionOrSelf() + (Vector3)skill03LandingOffset;
        base.PlayAttack();
        return true;
    }

    private void PlayBossAction(MonsterAnimationState state)
    {
        if (animationDriver != null)
        {
            animationDriver.PlayAction(state);
            return;
        }

        monsterAnimator?.Play(state, forceRestart: true);
    }

    private AttackMode RollAttackMode()
    {
        if (Random.value > skillChance)
        {
            return AttackMode.Normal;
        }

        return Random.value <= skill01Weight ? AttackMode.Skill01 : AttackMode.Skill02;
    }

    private void CastSkill01()
    {
        Vector3 center = GetPlayerPositionOrSelf() + (Vector3)skill01Offset;
        DamagePlayersInRadius(center, skill01Radius, skill01Damage);
    }

    private void CastSkill02()
    {
        Vector3 center = transform.position + (Vector3)skill02Offset;
        DamagePlayersInRadius(center, skill02Radius, skill02Damage);
    }

    private void CastSkill03()
    {
        Vector3 landingPosition = pendingSkill03LandingPosition;
        landingPosition.z = transform.position.z;
        transform.position = landingPosition;

        if (rb != null)
        {
            rb.position = landingPosition;
            rb.linearVelocity = Vector2.zero;
        }

        DamagePlayersInRadius(landingPosition, skill03Radius, skill03Damage);
    }

    private Vector3 GetPlayerPositionOrSelf()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(targetPlayerTag);
        return playerObject != null ? playerObject.transform.position : transform.position;
    }

    private void DamagePlayersInRadius(Vector3 center, float radius, float damage)
    {
        if (damage <= 0f || radius <= 0f)
        {
            return;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        HashSet<PlayerVitality> damagedPlayers = new HashSet<PlayerVitality>();
        for (int i = 0; i < hits.Length; i++)
        {
            PlayerVitality playerVitality = hits[i].GetComponentInParent<PlayerVitality>();
            if (playerVitality == null || !damagedPlayers.Add(playerVitality))
            {
                continue;
            }

            playerVitality.TakeDamage(new DamageContext(damage));
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.35f, 0f, 0.7f);
        Gizmos.DrawWireSphere(GetPlayerPositionOrSelf() + (Vector3)skill01Offset, skill01Radius);

        Gizmos.color = new Color(0.45f, 0f, 1f, 0.7f);
        Gizmos.DrawWireSphere(transform.position + (Vector3)skill02Offset, skill02Radius);

        Gizmos.color = new Color(1f, 0f, 0.75f, 0.7f);
        Gizmos.DrawWireSphere(GetPlayerPositionOrSelf() + (Vector3)skill03LandingOffset, skill03Radius);
    }
#endif
}
