using Photon.Pun;
using UnityEngine;

/// <summary>
/// Serializes lightweight presentation state (locomotion / actions / facing) for remote clients.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PhotonView))]
public sealed class PlayerNetworkVisualSync : MonoBehaviourPun, IPunObservable
{
    [SerializeField] private PlayerMovement playerMovement;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (playerMovement == null)
        {
            return;
        }

        if (stream.IsWriting)
        {
            stream.SendNext(playerMovement.BuildNetworkPresentationForSerialization());
            return;
        }

        byte packed = (byte)stream.ReceiveNext();
        playerMovement.ApplyNetworkPresentationFromRemote(packed);
    }
}
