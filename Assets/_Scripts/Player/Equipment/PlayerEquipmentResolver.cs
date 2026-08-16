using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Resolves <see cref="PlayerEquipment"/> for the local human player without grabbing a wrong duplicate
/// (e.g. a scene-placed Unit3 vs the <see cref="PhotonNetwork.Instantiate"/> avatar under <c>PunConnectionBootstrap</c>).
/// </summary>
public static class PlayerEquipmentResolver
{
    /// <summary>
    /// When in a Photon room: prefers runtime avatar owned by <see cref="PhotonNetwork.LocalPlayer"/>;
    /// if none (observer client), falls back to the MasterClient's runtime avatar when only the host spawns one player.
    /// Offline / not in room: first <see cref="PlayerEquipment"/> in the scene.
    /// </summary>
    public static PlayerEquipment FindLocalPlayerEquipment()
    {
        if (PhotonNetwork.InRoom)
        {
            Player localPlayer = PhotonNetwork.LocalPlayer;
            if (localPlayer != null)
            {
                PlayerEquipment mine = FindRuntimePlayerEquipmentForActor(localPlayer.ActorNumber);
                if (mine != null)
                {
                    return mine;
                }
            }

            Player master = PhotonNetwork.MasterClient;
            if (master != null)
            {
                return FindRuntimePlayerEquipmentForActor(master.ActorNumber);
            }

            return null;
        }

        return Object.FindFirstObjectByType<PlayerEquipment>(FindObjectsInactive.Include);
    }

    private static PlayerEquipment FindRuntimePlayerEquipmentForActor(int ownerActorNumber)
    {
        PhotonView[] views = Object.FindObjectsByType<PhotonView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < views.Length; i++)
        {
            PhotonView view = views[i];
            if (view == null || !view.isRuntimeInstantiated || view.OwnerActorNr != ownerActorNumber)
            {
                continue;
            }

            PlayerEquipment equipment = view.GetComponent<PlayerEquipment>()
                ?? view.GetComponentInChildren<PlayerEquipment>(true);
            if (equipment != null)
            {
                return equipment;
            }
        }

        return null;
    }

    /// <summary>
    /// True if this equipment belongs to the local player's Photon-instantiated avatar (not a stray scene duplicate).
    /// </summary>
    public static bool IsAuthoritativeLocalPlayerEquipment(PlayerEquipment equipment)
    {
        if (equipment == null)
        {
            return false;
        }

        if (!PhotonNetwork.InRoom)
        {
            return true;
        }

        PhotonView photonView = equipment.GetComponent<PhotonView>();
        return photonView != null && photonView.isRuntimeInstantiated && photonView.IsMine;
    }

    /// <summary>
    /// <see cref="PlayerEquipmentVisual"/> for the same avatar as <see cref="FindLocalPlayerEquipment"/> (runtime Photon
    /// instance or offline scene). Use with <see cref="PlayerEquipmentVisual.RegisterExtraSpumTarget"/> when UI preview
    /// lives outside the player prefab and cannot be wired in the Inspector.
    /// </summary>
    public static PlayerEquipmentVisual FindLocalPlayerEquipmentVisual()
    {
        PlayerEquipment equipment = FindLocalPlayerEquipment();
        if (equipment != null)
        {
            PlayerEquipmentVisual fromEquipment = equipment.GetComponent<PlayerEquipmentVisual>()
                ?? equipment.GetComponentInParent<PlayerEquipmentVisual>()
                ?? equipment.GetComponentInChildren<PlayerEquipmentVisual>(true);
            if (fromEquipment != null)
            {
                return fromEquipment;
            }
        }

        if (!PhotonNetwork.InRoom)
        {
            return Object.FindFirstObjectByType<PlayerEquipmentVisual>(FindObjectsInactive.Include);
        }

        return FindMineRuntimePlayerEquipmentVisual();
    }

    /// <summary>
    /// Fallback when <see cref="PlayerEquipment"/> is not on the same transform as <see cref="PhotonView"/> but the mine avatar still has <see cref="PlayerEquipmentVisual"/>.
    /// </summary>
    private static PlayerEquipmentVisual FindMineRuntimePlayerEquipmentVisual()
    {
        PhotonView[] views = Object.FindObjectsByType<PhotonView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < views.Length; i++)
        {
            PhotonView view = views[i];
            if (view == null || !view.isRuntimeInstantiated || !view.IsMine)
            {
                continue;
            }

            PlayerEquipmentVisual visual = view.GetComponent<PlayerEquipmentVisual>()
                ?? view.GetComponentInChildren<PlayerEquipmentVisual>(true);
            if (visual != null)
            {
                return visual;
            }
        }

        return null;
    }
}
