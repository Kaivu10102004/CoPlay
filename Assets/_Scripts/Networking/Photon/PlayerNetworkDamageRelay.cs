using Photon.Pun;
using UnityEngine;

/// <summary>
/// Receives PvP damage on the authoritative player instance (<see cref="PhotonView.IsMine"/>).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PhotonView))]
public sealed class PlayerNetworkDamageRelay : MonoBehaviourPun
{
    [SerializeField] private PlayerVitality playerVitality;

    private void Awake()
    {
        if (playerVitality == null)
        {
            playerVitality = GetComponent<PlayerVitality>();
        }
    }

    [PunRPC]
    public void RpcReceivePlayerDamage(float damage)
    {
        if (!photonView.IsMine || playerVitality == null)
        {
            return;
        }

        const float maxRpcDamage = 500f;
        float clamped = Mathf.Clamp(damage, 0f, maxRpcDamage);
        if (clamped <= 0f)
        {
            return;
        }

        playerVitality.TakeDamage(new DamageContext(clamped));
    }
}
