using Photon.Pun;
using UnityEngine;

/// <summary>
/// Broadcasts respawn so movement, vitality, and rigidbody position stay aligned for all clients.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PhotonView))]
public sealed class PlayerNetworkRespawn : MonoBehaviourPun
{
    [SerializeField] private Rigidbody2D targetRigidbody;

    private void Awake()
    {
        if (targetRigidbody == null)
        {
            targetRigidbody = GetComponent<Rigidbody2D>();
        }
    }

    public bool TryRequestRespawnAllClients()
    {
        if (!PhotonNetwork.InRoom || photonView == null || !photonView.IsMine)
        {
            return false;
        }

        Vector2 p = targetRigidbody != null ? targetRigidbody.position : (Vector2)transform.position;
        photonView.RPC(nameof(RpcApplyRespawn), RpcTarget.All, p.x, p.y);
        return true;
    }

    [PunRPC]
    private void RpcApplyRespawn(float x, float y)
    {
        if (targetRigidbody != null)
        {
            targetRigidbody.position = new Vector2(x, y);
        }

        PlayerVitality vitality = GetComponent<PlayerVitality>();
        if (vitality != null)
        {
            vitality.RestoreToFull();
        }

        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.Respawn();
        }
    }
}
