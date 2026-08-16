using Photon.Pun;
using UnityEngine;

/// <summary>
/// Replicates monster health and death from the authoritative peer to observers, mirroring
/// how <see cref="PlayerNetworkVitalitySync"/> handles the hero.
///
/// Damage is never applied on an observer: it is dealt where the AI runs, and the resulting
/// health is streamed. That keeps a single source of truth, so a monster cannot be alive on
/// one screen and dead on another.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PhotonView))]
public sealed class MonsterNetworkVitalitySync : MonoBehaviourPun, IPunObservable
{
    [SerializeField] private MonsterBase monster;

    private bool appliedRemoteDeath;

    private void Awake()
    {
        if (monster == null)
        {
            monster = GetComponent<MonsterBase>();
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (monster == null)
        {
            return;
        }

        if (stream.IsWriting)
        {
            stream.SendNext(monster.NetworkCurrentHealth);
            stream.SendNext(monster.NetworkMaxHealth);
            stream.SendNext(monster.NetworkIsDead);
            return;
        }

        float health = (float)stream.ReceiveNext();
        float maxHealth = (float)stream.ReceiveNext();
        bool dead = (bool)stream.ReceiveNext();

        monster.ApplyNetworkVitalityMirror(health, maxHealth);

        // Death plays the animation and schedules destruction, so it must fire exactly once.
        if (dead && !appliedRemoteDeath)
        {
            appliedRemoteDeath = true;
            monster.PlayNetworkDeath();
        }
    }
}
