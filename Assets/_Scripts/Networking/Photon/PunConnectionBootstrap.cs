using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Minimal PUN2 flow: connect → join/create room → <b>only MasterClient</b> may spawn one networked player.
/// Late joiners never instantiate a hero: they see the host's replicated avatar and use shop UI only
/// (<see cref="ShopSummonPhotonEventBus"/>, <see cref="CoPlayOnlineSession"/>).
/// Scene-placed duplicate heroes are hidden while in a room so they do not stack with the networked copy.
/// </summary>
[DisallowMultipleComponent]
public class PunConnectionBootstrap : MonoBehaviourPunCallbacks
{
    private const string AppIdConfiguredLabel = "Configured";
    private const string AppIdMissingLabel = "Missing";
    private const string NotAvailableLabel = "N/A";
    private const int VisibleAppIdPrefixLength = 8;

    [Header("Matchmaking")]
    [Tooltip("Clients with different versions never join the same room.")]
    [SerializeField] private string gameVersion = "0.1";

    [SerializeField] private string roomName = "CoPlayRoom";

    [SerializeField] private byte maxPlayers = 8;

    [Header("Spawn")]
    [Tooltip("Path inside a Resources folder, without extension. Default matches Assets/Resources/SPUM/SPUM_Units/Unit3.prefab")]
    [SerializeField] private string playerPrefabResourcePath = "SPUM/SPUM_Units/Unit3";

    [SerializeField] private Vector2 spawnOrigin;

    [Tooltip("Optional: world-space point where the player avatar should spawn. If empty, spawnParent + spawnOrigin is used.")]
    [SerializeField] private Transform playerSpawnPoint;

    [Tooltip("Optional: parent for spawned object (e.g. Canvas transform for UI-rooted characters).")]
    [SerializeField] private Transform spawnParent;

    [Header("Flow")]
    [SerializeField] private bool connectOnStart = true;

    [Header("Gỡ lỗi (không cần Canvas)")]
    [Tooltip("Vẽ panel IMGUI góc màn hình: trạng thái + nút Kết nối / Ngắt. Tắt khi đã có UI uGUI riêng.")]
    [SerializeField] private bool showRuntimeDebugHud = true;

    private string lastStatusMessage = "Idle";
    private string lastErrorMessage = string.Empty;

    private static readonly List<GameObject> ScenePlayerRootsHiddenForOnlineRoom = new List<GameObject>(4);

    private Coroutine deferredEquipmentUiRoutine;

    private void Awake()
    {
        if (GetComponent<ShopSummonPhotonEventBus>() == null)
        {
            gameObject.AddComponent<ShopSummonPhotonEventBus>();
        }
    }

    private void Start()
    {
        if (!connectOnStart)
        {
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            HandleRoomReady();
            return;
        }

        TryConnect();
    }

    /// <summary>Call from UI (e.g. Play Online button) if connectOnStart is false.</summary>
    public void TryConnect()
    {
        if (string.IsNullOrEmpty(PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime))
        {
            SetError("App Id (Realtime / PUN) is empty. Open PhotonServerSettings and paste your PUN App Id from the Photon Dashboard.");
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            SetStatus($"Already in room '{PhotonNetwork.CurrentRoom?.Name}'.");
            HandleRoomReady();
            return;
        }

        if (PhotonNetwork.IsConnectedAndReady)
        {
            JoinConfiguredRoom();
            return;
        }

        if (IsClientConnectingToServers())
        {
            SetStatus($"Already connecting: {PhotonNetwork.NetworkClientState}.");
            return;
        }

        lastErrorMessage = string.Empty;
        PhotonNetwork.AutomaticallySyncScene = false;
        PhotonNetwork.GameVersion = gameVersion;
        SetStatus($"Connecting to Photon. Version={gameVersion}, AppId={GetMaskedAppId()}, FixedRegion={GetFixedRegionLabel()}.");
        PhotonNetwork.ConnectUsingSettings();
    }

    public override void OnConnected()
    {
        SetStatus($"Connected to Photon name server. State={PhotonNetwork.NetworkClientState}.");
    }

    public override void OnConnectedToMaster()
    {
        SetStatus($"Connected to master. CloudRegion={GetCloudRegionLabel()}.");
        JoinConfiguredRoom();
    }

    public override void OnJoinedRoom()
    {
        SetStatus($"Joined room '{PhotonNetwork.CurrentRoom.Name}'. Players={PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}.");
        HandleRoomReady();
    }

    private void HandleRoomReady()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            TrySpawnSingleMasterPlayerAvatar();
        }

        HideScenePlacedPlayerDuplicatesForOnlineRoom();
        ApplyObserverUiAfterRoomJoin();
        RebindEquipmentUiToNetworkedPlayer();
    }

    public override void OnLeftRoom()
    {
        RestoreScenePlacedPlayersHiddenForOnlineRoom();
        CharacterCustomizationPanelController.ApplyOnlineRoomHeroObserverMode(false);
        PlayerOnlyGameObjectToggle.ReapplyAllInScene();
    }

    public override void OnMasterClientSwitched(Player newMaster)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            TrySpawnSingleMasterPlayerAvatar();
        }

        ApplyObserverUiAfterRoomJoin();
        RebindEquipmentUiToNetworkedPlayer();
    }

    private static void ApplyObserverUiAfterRoomJoin()
    {
        CharacterCustomizationPanelController.ApplyOnlineRoomHeroObserverMode(CoPlayOnlineSession.IsRoomHeroObserver());
        PlayerOnlyGameObjectToggle.ReapplyAllInScene();
    }

    /// <summary>
    /// Disables scene-authored player roots (PhotonView not runtime-instantiated + PlayerEquipment) so only the networked clone is visible.
    /// </summary>
    private static void HideScenePlacedPlayerDuplicatesForOnlineRoom()
    {
        if (!PhotonNetwork.InRoom)
        {
            return;
        }

        PhotonView[] views = Object.FindObjectsByType<PhotonView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < views.Length; i++)
        {
            PhotonView view = views[i];
            if (view == null || view.isRuntimeInstantiated)
            {
                continue;
            }

            if (view.GetComponent<PlayerEquipment>() == null)
            {
                continue;
            }

            GameObject root = view.gameObject;
            if (!root.activeInHierarchy)
            {
                continue;
            }

            if (ScenePlayerRootsHiddenForOnlineRoom.Contains(root))
            {
                continue;
            }

            root.SetActive(false);
            ScenePlayerRootsHiddenForOnlineRoom.Add(root);
        }
    }

    private static void RestoreScenePlacedPlayersHiddenForOnlineRoom()
    {
        for (int i = 0; i < ScenePlayerRootsHiddenForOnlineRoom.Count; i++)
        {
            GameObject root = ScenePlayerRootsHiddenForOnlineRoom[i];
            if (root != null)
            {
                root.SetActive(true);
            }
        }

        ScenePlayerRootsHiddenForOnlineRoom.Clear();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RebindEquipmentUiToNetworkedPlayer();
    }

    /// <summary>
    /// Spawns at most one runtime player prefab for the room: skip if an authoritative networked avatar already exists.
    /// </summary>
    private void TrySpawnSingleMasterPlayerAvatar()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient)
        {
            return;
        }

        Vector3 worldPos = ResolvePlayerSpawnWorldPosition();
        GameObject existingPlayer = FindMasterOwnedRuntimePlayerAvatar();
        if (existingPlayer != null)
        {
            existingPlayer.transform.position = worldPos;
            if (spawnParent != null)
            {
                existingPlayer.transform.SetParent(spawnParent, true);
            }

            SetStatus("Phòng đã có nhân vật networked (Master) — đưa về PlayerSpawnPoint hiện tại.");
            return;
        }

        GameObject player = PhotonNetwork.Instantiate(playerPrefabResourcePath, worldPos, Quaternion.identity);

        if (spawnParent != null)
        {
            player.transform.SetParent(spawnParent, true);
        }
    }

    private Vector3 ResolvePlayerSpawnWorldPosition()
    {
        if (playerSpawnPoint != null)
        {
            return playerSpawnPoint.position;
        }

        Vector3 localSpawnOrigin = new Vector3(spawnOrigin.x, spawnOrigin.y, 0f);
        return spawnParent != null ? spawnParent.TransformPoint(localSpawnOrigin) : localSpawnOrigin;
    }

    private static GameObject FindMasterOwnedRuntimePlayerAvatar()
    {
        Player master = PhotonNetwork.MasterClient;
        if (master == null)
        {
            return null;
        }

        int masterActor = master.ActorNumber;
        PhotonView[] views = Object.FindObjectsByType<PhotonView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < views.Length; i++)
        {
            PhotonView view = views[i];
            if (view == null || !view.isRuntimeInstantiated || view.OwnerActorNr != masterActor)
            {
                continue;
            }

            if (view.GetComponent<PlayerEquipment>() != null)
            {
                return view.gameObject;
            }
        }

        return null;
    }

    private static void RebindEquipmentUiToNetworkedPlayer()
    {
        EquipmentLoadoutSlotView.InvalidateAllCachedPlayerEquipmentBindings();
        CharacterCustomizationPanelController.ReResolveAllCachedPlayerEquipment();
        PlayerEquipmentVisualScenePreviewBridge.RebindAllToLocalPlayer();

        PunConnectionBootstrap bootstrap = Object.FindFirstObjectByType<PunConnectionBootstrap>();
        if (bootstrap != null)
        {
            bootstrap.ScheduleDeferredEquipmentUiRebind();
        }
    }

    /// <summary>
    /// Avatar Awake/Photon ownership can settle one frame after <see cref="PhotonNetwork.Instantiate"/>; re-run preview bind + snapshot apply.
    /// </summary>
    private void ScheduleDeferredEquipmentUiRebind()
    {
        if (deferredEquipmentUiRoutine != null)
        {
            StopCoroutine(deferredEquipmentUiRoutine);
        }

        deferredEquipmentUiRoutine = StartCoroutine(DeferredEquipmentUiRebindRoutine());
    }

    private IEnumerator DeferredEquipmentUiRebindRoutine()
    {
        yield return null;
        PlayerEquipmentVisualScenePreviewBridge.RebindAllToLocalPlayer();
        PlayerNetworkEquipmentSync.ReapplyAllRoomEquipmentToAvatars();
        deferredEquipmentUiRoutine = null;
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        SetError($"Create room failed: {returnCode} {message}");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        SetError($"Join room failed: {returnCode} {message}");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        RestoreScenePlacedPlayersHiddenForOnlineRoom();
        CharacterCustomizationPanelController.ApplyOnlineRoomHeroObserverMode(false);
        PlayerOnlyGameObjectToggle.ReapplyAllInScene();
        SetError($"Disconnected: {cause}");
    }

    private void OnGUI()
    {
        if (!showRuntimeDebugHud)
        {
            return;
        }

        const float width = 300f;
        const float height = 150f;
        GUILayout.BeginArea(new Rect(8f, 8f, width, height), GUI.skin.box);
        GUILayout.Label($"Photon: {PhotonNetwork.NetworkClientState}");
        GUILayout.Label($"AppId: {GetAppIdConfiguredLabel()} | Region: {GetCloudRegionLabel()}");
        GUILayout.Label($"Status: {lastStatusMessage}");

        if (!string.IsNullOrEmpty(lastErrorMessage))
        {
            GUILayout.Label($"Lỗi: {lastErrorMessage}");
        }

        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
        {
            Room room = PhotonNetwork.CurrentRoom;
            GUILayout.Label($"Room: {room.Name}  |  Người chơi: {room.PlayerCount}/{room.MaxPlayers}");
        }
        else
        {
            GUILayout.Label("Chưa vào room");
        }

        GUILayout.Space(4f);

        if (!PhotonNetwork.IsConnected && !IsClientConnectingToServers())
        {
            if (GUILayout.Button("Kết nối Photon"))
            {
                TryConnect();
            }
        }
        else if (PhotonNetwork.IsConnected)
        {
            if (GUILayout.Button("Ngắt kết nối"))
            {
                PhotonNetwork.Disconnect();
            }
        }
        else
        {
            GUILayout.Label("Đang kết nối…");
        }

        GUILayout.EndArea();
    }

    private void JoinConfiguredRoom()
    {
        lastErrorMessage = string.Empty;
        RoomOptions roomOptions = new RoomOptions { MaxPlayers = maxPlayers };
        SetStatus($"Joining or creating room '{roomName}' with maxPlayers={maxPlayers}.");
        PhotonNetwork.JoinOrCreateRoom(roomName, roomOptions, TypedLobby.Default);
    }

    private void SetStatus(string message)
    {
        lastStatusMessage = message;
        Debug.Log($"[PunConnectionBootstrap] {message}", this);
    }

    private void SetError(string message)
    {
        lastErrorMessage = message;
        Debug.LogError($"[PunConnectionBootstrap] {message}", this);
    }

    private static string GetAppIdConfiguredLabel()
    {
        return string.IsNullOrEmpty(PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime)
            ? AppIdMissingLabel
            : AppIdConfiguredLabel;
    }

    private static string GetMaskedAppId()
    {
        string appId = PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime;
        if (string.IsNullOrEmpty(appId))
        {
            return AppIdMissingLabel;
        }

        int visibleLength = Mathf.Min(VisibleAppIdPrefixLength, appId.Length);
        return $"{appId.Substring(0, visibleLength)}...";
    }

    private static string GetFixedRegionLabel()
    {
        string fixedRegion = PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion;
        return string.IsNullOrEmpty(fixedRegion) ? NotAvailableLabel : fixedRegion;
    }

    private static string GetCloudRegionLabel()
    {
        return string.IsNullOrEmpty(PhotonNetwork.CloudRegion) ? NotAvailableLabel : PhotonNetwork.CloudRegion;
    }

    private static bool IsClientConnectingToServers()
    {
        switch (PhotonNetwork.NetworkClientState)
        {
            case ClientState.ConnectingToNameServer:
            case ClientState.ConnectingToMasterServer:
            case ClientState.ConnectingToGameServer:
            case ClientState.Authenticating:
            case ClientState.Joining:
                return true;
            default:
                return false;
        }
    }
}
