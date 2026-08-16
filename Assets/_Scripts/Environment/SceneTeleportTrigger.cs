using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public sealed class SceneTeleportTrigger : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private string targetSceneName = "Floor02BossZoom";
    [SerializeField] private bool usePhotonLoadLevelWhenInRoom = false;

    [Header("Player Filter")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool requireLocalAuthority = true;

    private bool isTeleporting;

    private void Reset()
    {
        Collider2D triggerCollider = GetComponent<Collider2D>();
        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
    }

    private void Awake()
    {
        Collider2D triggerCollider = GetComponent<Collider2D>();
        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTeleporting || !IsValidPlayer(other))
        {
            return;
        }

        LoadTargetScene();
    }

    private bool IsValidPlayer(Collider2D other)
    {
        if (other == null || !other.CompareTag(playerTag))
        {
            return false;
        }

        if (!requireLocalAuthority || !PhotonNetwork.InRoom)
        {
            return true;
        }

        PhotonView photonView = other.GetComponentInParent<PhotonView>();
        return photonView != null && photonView.IsMine;
    }

    private void LoadTargetScene()
    {
        if (string.IsNullOrWhiteSpace(targetSceneName))
        {
            Debug.LogWarning($"{nameof(SceneTeleportTrigger)} on '{name}' has no target scene.", this);
            return;
        }

        isTeleporting = true;

        if (usePhotonLoadLevelWhenInRoom && PhotonNetwork.InRoom)
        {
            PhotonNetwork.LoadLevel(targetSceneName);
            return;
        }

        SceneManager.LoadScene(targetSceneName);
    }
}
