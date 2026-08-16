using Photon.Pun;
using UnityEngine;

/// <summary>
/// Replicates health / shield / death flag for non-owner observers. Owner remains authoritative locally.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PhotonView))]
public sealed class PlayerNetworkVitalitySync : MonoBehaviourPun, IPunObservable
{
    [SerializeField] private PlayerVitality playerVitality;

    private void Awake()
    {
        if (playerVitality == null)
        {
            playerVitality = GetComponent<PlayerVitality>();
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (playerVitality == null)
        {
            return;
        }

        if (stream.IsWriting)
        {
            stream.SendNext(playerVitality.CurrentHealth);
            stream.SendNext(playerVitality.CurrentShield);
            stream.SendNext(playerVitality.IsDead);
            stream.SendNext(playerVitality.GetNetworkMaxHealthForSerialization());
            return;
        }

        if (photonView.IsMine)
        {
            return;
        }

        float health = (float)stream.ReceiveNext();
        float shield = (float)stream.ReceiveNext();
        bool dead = (bool)stream.ReceiveNext();
        float maxHealth = (float)stream.ReceiveNext();
        playerVitality.ApplyNetworkHealthMirror(health, shield, dead, maxHealth);
    }
}
