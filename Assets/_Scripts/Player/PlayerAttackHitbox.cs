using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerAttackHitbox : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float hitRadius = 1f;
    [SerializeField] private float fallbackDamage = 5f;

    [Header("References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PhotonView ownerPhotonView;

    private void Awake()
    {
        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (ownerPhotonView == null)
        {
            ownerPhotonView = GetComponentInParent<PhotonView>();
        }
    }

    public void TriggerHit()
    {
        float damage = GetAttackDamage();
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, hitRadius);

        // Use a HashSet to avoid hitting the same monster twice
        // in case it has multiple colliders.
        HashSet<MonsterBase> hitMonsters = new HashSet<MonsterBase>();
        HashSet<ExplosiveObject> hitExplosives = new HashSet<ExplosiveObject>();
        HashSet<int> hitPlayerViewIds = new HashSet<int>();

        foreach (Collider2D hit in hits)
        {
            MonsterBase monster = hit.GetComponentInParent<MonsterBase>();
            if (monster != null && hitMonsters.Add(monster))
            {
                monster.TakeDamage(damage);
            }

            ExplosiveObject explosiveObject = hit.GetComponentInParent<ExplosiveObject>();
            if (explosiveObject != null && hitExplosives.Add(explosiveObject))
            {
                explosiveObject.TakeDamage(damage);
            }

            TryApplyPlayerVersusPlayerDamage(hit, damage, hitPlayerViewIds);
        }
    }

    private void TryApplyPlayerVersusPlayerDamage(Collider2D hit, float damage, HashSet<int> hitPlayerViewIds)
    {
        if (!PhotonNetwork.InRoom || ownerPhotonView == null || !ownerPhotonView.IsMine)
        {
            return;
        }

        PlayerVitality otherVitality = hit.GetComponentInParent<PlayerVitality>();
        if (otherVitality == null)
        {
            return;
        }

        PhotonView otherView = otherVitality.GetComponent<PhotonView>();
        if (otherView == null || otherView.ViewID == ownerPhotonView.ViewID)
        {
            return;
        }

        if (!hitPlayerViewIds.Add(otherView.ViewID))
        {
            return;
        }

        otherView.RPC(nameof(PlayerNetworkDamageRelay.RpcReceivePlayerDamage), RpcTarget.All, damage);
    }

    private float GetAttackDamage()
    {
        if (playerStats != null)
        {
            float statDamage = playerStats.GetValue(PlayerStatType.Attack);
            if (statDamage > 0f)
            {
                return statDamage;
            }
        }

        return fallbackDamage;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
#endif
}
