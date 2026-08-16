using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Networked instantiation for monsters, following the same custom-event approach as
/// <see cref="ShopSummonPhotonEventBus"/>.
///
/// <see cref="PhotonNetwork.Instantiate"/> is deliberately not used: it requires every
/// monster prefab to sit under <c>Resources/</c>, while this project keeps them in
/// <c>Assets/_Prefabs/Enemy/</c> and references them by inspector slot. Instead the
/// MasterClient resolves prefab + position and raises an event; each peer instantiates the
/// same prefab at the same point, and the resulting object carries a scene-unique
/// <see cref="PhotonView"/> ID allocated by the master so later RPCs and
/// <c>PhotonTransformView</c> updates line up across clients.
/// </summary>
[DisallowMultipleComponent]
public sealed class MonsterSpawnPhotonEventBus : MonoBehaviour, IOnEventCallback
{
    public const byte MonsterSpawnEventCode = 120;

    private static readonly RaiseEventOptions RaiseToOthers = new RaiseEventOptions { Receivers = ReceiverGroup.Others };

    private static MonsterSpawnPhotonEventBus instance;

    [Tooltip("Every monster prefab that can be spawned over the network. Index is the wire id, so only ever append.")]
    [SerializeField] private GameObject[] networkedMonsterPrefabs;

    [Tooltip("Optional parent for spawned monsters, matching the spawner's own spawnParent.")]
    [SerializeField] private Transform spawnParent;

    private readonly Dictionary<GameObject, int> prefabIds = new Dictionary<GameObject, int>();

    private void Awake()
    {
        instance = this;
        BuildPrefabLookup();
    }

    private void OnEnable()
    {
        PhotonNetwork.AddCallbackTarget(this);
    }

    private void OnDisable()
    {
        PhotonNetwork.RemoveCallbackTarget(this);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void BuildPrefabLookup()
    {
        prefabIds.Clear();
        if (networkedMonsterPrefabs == null)
        {
            return;
        }

        for (int i = 0; i < networkedMonsterPrefabs.Length; i++)
        {
            GameObject prefab = networkedMonsterPrefabs[i];
            if (prefab != null && !prefabIds.ContainsKey(prefab))
            {
                prefabIds[prefab] = i;
            }
        }
    }

    /// <summary>
    /// Spawns a monster on every client, or just locally when offline.
    /// Returns the instance created on this peer, so callers can keep tracking it.
    ///
    /// Only the authoritative peer may call this; observers get their monsters from the event.
    /// </summary>
    public static GameObject SpawnMonster(GameObject prefab, Vector3 position, Transform parent = null)
    {
        if (prefab == null)
        {
            return null;
        }

        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMessageQueueRunning)
        {
            return Object.Instantiate(prefab, position, Quaternion.identity, parent);
        }

        if (instance == null)
        {
            Debug.LogWarning($"{nameof(MonsterSpawnPhotonEventBus)} is missing from the scene — monsters will not replicate.");
            return Object.Instantiate(prefab, position, Quaternion.identity, parent);
        }

        return instance.RaiseAndSpawn(prefab, position, parent);
    }

    private GameObject RaiseAndSpawn(GameObject prefab, Vector3 position, Transform parent)
    {
        if (!prefabIds.TryGetValue(prefab, out int prefabId))
        {
            Debug.LogWarning(
                $"{nameof(MonsterSpawnPhotonEventBus)}: '{prefab.name}' is not in networkedMonsterPrefabs, so it spawns locally only.",
                this);
            return Instantiate(prefab, position, Quaternion.identity, parent);
        }

        // Allocate the view id on the master so both peers register the same monster.
        int viewId = PhotonNetwork.AllocateViewID(false);
        if (viewId == 0)
        {
            Debug.LogWarning($"{nameof(MonsterSpawnPhotonEventBus)}: ran out of view ids; spawning '{prefab.name}' locally only.", this);
            return Instantiate(prefab, position, Quaternion.identity, parent);
        }

        object[] payload = { prefabId, position.x, position.y, viewId };
        PhotonNetwork.RaiseEvent(MonsterSpawnEventCode, payload, RaiseToOthers, SendOptions.SendReliable);

        return CreateMonster(prefabId, new Vector3(position.x, position.y, 0f), viewId, parent);
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != MonsterSpawnEventCode)
        {
            return;
        }

        // Placement is a master-only decision; ignore spawn events from any other peer.
        if (photonEvent.Sender != PhotonNetwork.MasterClient?.ActorNumber)
        {
            return;
        }

        if (photonEvent.CustomData is not object[] data || data.Length < 4)
        {
            return;
        }

        int prefabId = (int)data[0];
        float x = (float)data[1];
        float y = (float)data[2];
        int viewId = (int)data[3];

        CreateMonster(prefabId, new Vector3(x, y, 0f), viewId, spawnParent);
    }

    /// <summary>
    /// Instantiates the monster and binds the shared view id. Runs identically on every peer,
    /// which is what keeps the two screens showing the same creature.
    /// </summary>
    private GameObject CreateMonster(int prefabId, Vector3 position, int viewId, Transform parent)
    {
        if (networkedMonsterPrefabs == null || prefabId < 0 || prefabId >= networkedMonsterPrefabs.Length)
        {
            return null;
        }

        GameObject prefab = networkedMonsterPrefabs[prefabId];
        if (prefab == null)
        {
            return null;
        }

        GameObject monster = Instantiate(prefab, position, Quaternion.identity, parent);

        PhotonView view = monster.GetComponent<PhotonView>();
        if (view == null)
        {
            Debug.LogWarning($"{nameof(MonsterSpawnPhotonEventBus)}: '{prefab.name}' has no PhotonView, so it will not stay in sync.", monster);
            return monster;
        }

        // A prefab may ship with a baked view id, and PUN refuses to overwrite a non-zero one.
        // Clearing it first makes the assignment below take effect on every peer.
        if (view.ViewID != 0)
        {
            view.ViewID = 0;
        }

        // Registering under the master-allocated id is what lets observers receive this
        // monster's transform and health streams.
        view.ViewID = viewId;

        MonsterNetworkIdentity identity = monster.GetComponent<MonsterNetworkIdentity>();
        if (identity != null)
        {
            identity.ApplyAuthority();
        }

        return monster;
    }
}
