using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Broadcasts shop drag-drop summons via Photon custom events so any client can raise without owning a player <see cref="PhotonView"/>.
/// </summary>
[DisallowMultipleComponent]
public sealed class ShopSummonPhotonEventBus : MonoBehaviour, IOnEventCallback
{
    public const byte ShopSummonEventCode = 119;

    private static readonly RaiseEventOptions RaiseToOthers = new RaiseEventOptions { Receivers = ReceiverGroup.Others };

    private void OnEnable()
    {
        PhotonNetwork.AddCallbackTarget(this);
    }

    private void OnDisable()
    {
        PhotonNetwork.RemoveCallbackTarget(this);
    }

    /// <summary>
    /// Notifies other clients via reliable event; the dragger always runs spawn locally (does not rely on receiving own event).
    /// </summary>
    public static bool TryRaiseShopSummon(DraggableShopItem.AbilityType abilityType, Vector3 worldPos)
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMessageQueueRunning)
        {
            return false;
        }

        object[] payload = { (byte)abilityType, worldPos.x, worldPos.y, worldPos.z };
        if (!PhotonNetwork.RaiseEvent(ShopSummonEventCode, payload, RaiseToOthers, SendOptions.SendReliable))
        {
            return false;
        }

        if (MechanicsTrigger.Instance != null)
        {
            MechanicsTrigger.Instance.ExecuteShopAbility(abilityType, worldPos);
        }

        return true;
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != ShopSummonEventCode)
        {
            return;
        }

        object[] data = photonEvent.CustomData as object[];
        if (data == null || data.Length < 4)
        {
            return;
        }

        var ability = (DraggableShopItem.AbilityType)(byte)data[0];
        float x = (float)data[1];
        float y = (float)data[2];
        float z = (float)data[3];

        if (MechanicsTrigger.Instance != null)
        {
            MechanicsTrigger.Instance.ExecuteShopAbility(ability, new Vector3(x, y, z));
        }
    }
}
