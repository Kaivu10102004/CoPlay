using System;
using System.Collections.Generic;
using System.Text;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Pushes equipped item ids into <see cref="Player.CustomProperties"/> for the owning player
/// and applies other players' ids onto <see cref="PlayerEquipmentVisual"/> for proxies.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PhotonView))]
[DefaultExecutionOrder(-50)]
public sealed class PlayerNetworkEquipmentSync : MonoBehaviourPunCallbacks
{
    private const string PropertyKeyPrefix = "eq_";

    private PhotonView photonViewOnPlayer;

    [SerializeField] private PlayerEquipment playerEquipment;
    [SerializeField] private PlayerEquipmentVisual equipmentVisual;
    [SerializeField] private EquipmentCatalog equipmentCatalog;

    [Header("Debug")]
    [SerializeField]
    [Tooltip("Log loadout publish + property apply (enable on Unit3 prefab when testing two clients).")]
    private bool debugEquipmentSync;

    private bool subscribedToLoadout;

    private void Awake()
    {
        photonViewOnPlayer = GetComponent<PhotonView>();

        if (playerEquipment == null)
        {
            playerEquipment = GetComponent<PlayerEquipment>();
        }

        if (equipmentVisual == null)
        {
            equipmentVisual = GetComponent<PlayerEquipmentVisual>();
        }
    }

    public override void OnEnable()
    {
        base.OnEnable();
        TrySubscribeLoadout();
        TryApplyAllRoomPlayersEquipment();
        if (PhotonNetwork.InRoom && photonViewOnPlayer != null && photonViewOnPlayer.IsMine)
        {
            PublishLocalLoadoutToProperties();
        }
    }

    public override void OnDisable()
    {
        base.OnDisable();
        UnsubscribeLoadout();
    }

    public override void OnJoinedRoom()
    {
        TrySubscribeLoadout();
        TryApplyAllRoomPlayersEquipment();
        if (photonViewOnPlayer != null && photonViewOnPlayer.IsMine)
        {
            PublishLocalLoadoutToProperties();
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        TryApplyEquipmentForPlayer(newPlayer);
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        // Do not filter on changedProps: Photon may omit keys or use non-string key types in edge cases;
        // ShouldApplyThisPlayersEquipmentProps already limits which avatar updates.
        if (debugEquipmentSync && photonViewOnPlayer != null && photonViewOnPlayer.IsMine)
        {
            LogDebug($"OnPlayerPropertiesUpdate targetActor={targetPlayer?.ActorNumber} ({targetPlayer?.NickName}) changedEqKeys={FormatEquipmentKeysInHashtable(changedProps)}");
        }

        TryApplyEquipmentForPlayer(targetPlayer);
    }

    private void TrySubscribeLoadout()
    {
        if (subscribedToLoadout || playerEquipment == null || photonViewOnPlayer == null || !photonViewOnPlayer.IsMine)
        {
            return;
        }

        playerEquipment.OnLoadoutChanged += HandleLocalLoadoutChanged;
        subscribedToLoadout = true;
        LogDebug("Subscribed to PlayerEquipment.OnLoadoutChanged (will push eq_* to LocalPlayer.CustomProperties).");
    }

    private void UnsubscribeLoadout()
    {
        if (!subscribedToLoadout || playerEquipment == null)
        {
            return;
        }

        playerEquipment.OnLoadoutChanged -= HandleLocalLoadoutChanged;
        subscribedToLoadout = false;
    }

    private void HandleLocalLoadoutChanged()
    {
        LogDebug("OnLoadoutChanged → publishing custom properties.");
        PublishLocalLoadoutToProperties();
    }

    private void TryApplyAllRoomPlayersEquipment()
    {
        if (!PhotonNetwork.InRoom || photonViewOnPlayer == null)
        {
            return;
        }

        Player[] players = PhotonNetwork.PlayerList;
        for (int i = 0; i < players.Length; i++)
        {
            TryApplyEquipmentForPlayer(players[i]);
        }
    }

    private void TryApplyEquipmentForPlayer(Player player)
    {
        if (player == null || photonViewOnPlayer == null || equipmentVisual == null || equipmentCatalog == null)
        {
            return;
        }

        // Own avatar: visuals come from <see cref="PlayerEquipment"/> (equip events + RefreshAll), not from mirroring
        // <see cref="Player.CustomProperties"/> — those keys are often still empty at spawn before the first publish,
        // which would briefly clear SPUM and confuse debug logs.
        if (photonViewOnPlayer.IsMine
            && PhotonNetwork.LocalPlayer != null
            && player.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
        {
            return;
        }

        // Local player's CustomProperties must only drive the local-controlled avatar (IsMine).
        // Remote players drive avatars where PhotonView.Owner matches that player — OwnerActorNr alone can alias wrongly in edge cases.
        if (!ShouldApplyThisPlayersEquipmentProps(player))
        {
            return;
        }

        string[] ids = ReadEquipmentIdsFromProperties(player.CustomProperties);
        LogDebug($"Apply snapshot for actor {player.ActorNumber} ({player.NickName}): {FormatEquipmentIdsSummary(ids)}");
        equipmentVisual.ApplyRemoteEquipmentSnapshot(equipmentCatalog, ids);
    }

    private bool ShouldApplyThisPlayersEquipmentProps(Player player)
    {
        if (PhotonNetwork.LocalPlayer != null && player.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
        {
            return photonViewOnPlayer.IsMine;
        }

        Player owner = photonViewOnPlayer.Owner;
        if (owner != null && owner.ActorNumber == player.ActorNumber)
        {
            return true;
        }

        // Owner can be null briefly on proxies; OwnerActorNr is still authoritative for "this view is that actor".
        return photonViewOnPlayer.OwnerActorNr == player.ActorNumber;
    }

    private void PublishLocalLoadoutToProperties()
    {
        if (!PhotonNetwork.InRoom || photonViewOnPlayer == null || !photonViewOnPlayer.IsMine || playerEquipment == null)
        {
            return;
        }

        Hashtable table = new Hashtable();
        EquipmentSlotType[] slots = (EquipmentSlotType[])Enum.GetValues(typeof(EquipmentSlotType));
        for (int i = 0; i < slots.Length; i++)
        {
            EquipmentSlotType slot = slots[i];
            EquipmentItemDefinition equipped = playerEquipment.GetEquippedItem(slot);
            string id = equipped != null ? equipped.ItemId : string.Empty;
            table[GetPropertyKey(slot)] = id;
        }

        bool accepted = PhotonNetwork.LocalPlayer.SetCustomProperties(table);
        LogDebug($"SetCustomProperties accepted={accepted} | {FormatEquipmentIdsFromTable(table)}");
    }

    private void LogDebug(string message)
    {
        if (!debugEquipmentSync)
        {
            return;
        }

        int viewId = photonViewOnPlayer != null ? photonViewOnPlayer.ViewID : -1;
        bool isMine = photonViewOnPlayer != null && photonViewOnPlayer.IsMine;
        Debug.Log($"[PlayerNetworkEquipmentSync] {message} | obj={name} viewId={viewId} IsMine={isMine}", this);
    }

    private static string FormatEquipmentIdsFromTable(Hashtable table)
    {
        if (table == null || table.Count == 0)
        {
            return "(empty table)";
        }

        var keys = new List<object>();
        foreach (object k in table.Keys)
        {
            keys.Add(k);
        }

        keys.Sort((a, b) => string.CompareOrdinal(a?.ToString(), b?.ToString()));
        var sb = new StringBuilder();
        for (int i = 0; i < keys.Count; i++)
        {
            if (i > 0)
            {
                sb.Append("; ");
            }

            object v = table[keys[i]];
            sb.Append(keys[i]);
            sb.Append('=');
            sb.Append(v is string s && s.Length > 0 ? s : "(empty)");
        }

        return sb.ToString();
    }

    private static string FormatEquipmentIdsSummary(string[] ids)
    {
        if (ids == null || ids.Length == 0)
        {
            return "(no ids)";
        }

        EquipmentSlotType[] slots = (EquipmentSlotType[])Enum.GetValues(typeof(EquipmentSlotType));
        var parts = new List<string>();
        int n = Math.Min(ids.Length, slots.Length);
        for (int i = 0; i < n; i++)
        {
            if (!string.IsNullOrWhiteSpace(ids[i]))
            {
                parts.Add($"{slots[i]}={ids[i]}");
            }
        }

        return parts.Count == 0 ? "(all slots empty)" : string.Join(", ", parts);
    }

    private static string FormatEquipmentKeysInHashtable(Hashtable changed)
    {
        if (changed == null || changed.Count == 0)
        {
            return "(none or null)";
        }

        var keys = new List<string>();
        foreach (object k in changed.Keys)
        {
            string ks = k?.ToString();
            if (!string.IsNullOrEmpty(ks) && ks.StartsWith(PropertyKeyPrefix, StringComparison.Ordinal))
            {
                keys.Add(ks);
            }
        }

        if (keys.Count == 0)
        {
            return "(no eq_* in delta)";
        }

        keys.Sort(StringComparer.Ordinal);
        return string.Join(", ", keys);
    }

    private static string GetPropertyKey(EquipmentSlotType slot)
    {
        return PropertyKeyPrefix + slot.ToString();
    }

    private static string[] ReadEquipmentIdsFromProperties(Hashtable props)
    {
        EquipmentSlotType[] slots = (EquipmentSlotType[])Enum.GetValues(typeof(EquipmentSlotType));
        string[] result = new string[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            EquipmentSlotType slot = slots[i];
            string key = GetPropertyKey(slot);
            if (props != null && props.ContainsKey(key))
            {
                object raw = props[key];
                if (raw is string s && !string.IsNullOrWhiteSpace(s))
                {
                    result[i] = s;
                }
                else
                {
                    result[i] = string.Empty;
                }
            }
            else
            {
                result[i] = string.Empty;
            }
        }

        return result;
    }

    /// <summary>
    /// Re-applies room equipment custom properties to every avatar's <see cref="PlayerEquipmentVisual"/>.
    /// Used after a scene preview registers as an extra SPUM target on a network proxy so snapshots repaint all targets.
    /// </summary>
    public static void ReapplyAllRoomEquipmentToAvatars()
    {
        PlayerNetworkEquipmentSync[] syncs =
            UnityEngine.Object.FindObjectsByType<PlayerNetworkEquipmentSync>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < syncs.Length; i++)
        {
            PlayerNetworkEquipmentSync sync = syncs[i];
            if (sync == null || !sync.isActiveAndEnabled)
            {
                continue;
            }

            sync.TryApplyAllRoomPlayersEquipment();
        }
    }
}
