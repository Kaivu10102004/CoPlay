using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Toggles two optional roots: one shown for observers (hidden for host in room), one shown only for the
/// room hero authority / solo (hidden for non-player observers).
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerOnlyGameObjectToggle : MonoBehaviourPunCallbacks
{
    [Tooltip("Ẩn khi client là host nắm nhân vật (Master). Hiện cho client observer và khi chưa vào Photon room. " +
             "Không gán chính GameObject đang chứa script này — nếu SetActive(false) lên chính nó, script sẽ không chạy nữa.")]
    [SerializeField] private GameObject targetWhenPlayerAuthority;

    [Tooltip("Chỉ bật khi client là host (player) trong room hoặc khi chưa vào Photon (solo). Tắt khi là client observer (không phải player).")]
    [SerializeField] private GameObject targetVisibleOnlyForPlayer;

    private void OnEnable()
    {
        ApplyVisibility();
    }

    private void Start()
    {
        ApplyVisibility();
    }

    private void LateUpdate()
    {
        ApplyVisibility();
    }

    public override void OnJoinedRoom()
    {
        ApplyVisibility();
    }

    public override void OnLeftRoom()
    {
        ApplyVisibility();
    }

    public override void OnMasterClientSwitched(Player newMaster)
    {
        ApplyVisibility();
    }

    /// <summary>
    /// Gọi sau khi room state ổn định (ví dụ từ <see cref="PunConnectionBootstrap"/>).
    /// </summary>
    public static void ReapplyAllInScene()
    {
        PlayerOnlyGameObjectToggle[] toggles = Object.FindObjectsByType<PlayerOnlyGameObjectToggle>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        for (int i = 0; i < toggles.Length; i++)
        {
            if (toggles[i] != null)
            {
                toggles[i].ApplyVisibility();
            }
        }
    }

    private void ApplyVisibility()
    {
        bool isRoomHostPlayer = PhotonNetwork.InRoom && !CoPlayOnlineSession.IsRoomHeroObserver();
        bool showForNonHostClients = !isRoomHostPlayer;
        bool showOnlyForPlayer = !PhotonNetwork.InRoom || isRoomHostPlayer;

        ApplyOneTarget(targetWhenPlayerAuthority, showForNonHostClients, nameof(targetWhenPlayerAuthority));
        ApplyOneTarget(targetVisibleOnlyForPlayer, showOnlyForPlayer, nameof(targetVisibleOnlyForPlayer));
    }

    private void ApplyOneTarget(GameObject target, bool desiredActive, string fieldNameForLog)
    {
        if (target == null)
        {
            return;
        }

        if (target == gameObject)
        {
            Debug.LogWarning(
                $"[PlayerOnlyGameObjectToggle] {fieldNameForLog}: gán GameObject con hoặc object khác — không gán chính object chứa script này.",
                this);
            return;
        }

        if (target.activeSelf != desiredActive)
        {
            target.SetActive(desiredActive);
        }
    }
}
