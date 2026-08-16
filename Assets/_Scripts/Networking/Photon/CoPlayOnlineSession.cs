using Photon.Pun;
using UnityEngine;

/// <summary>
/// Online room role for the "single shared hero" flow: only the MasterClient instantiates the player;
/// other peers are observers (see host avatar, shop drag-drop only).
/// </summary>
public static class CoPlayOnlineSession
{
    /// <summary>
    /// True when connected to a Photon room as a non-master client (no local <see cref="PhotonNetwork.Instantiate"/> hero in this architecture).
    /// </summary>
    public static bool IsRoomHeroObserver()
    {
        return PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient;
    }
}
