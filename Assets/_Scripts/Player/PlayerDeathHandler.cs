using Photon.Pun;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerDeathHandler : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerVitality playerVitality;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerNetworkRespawn networkRespawn;

    [Header("UI")]
    [Tooltip("The root GameObject of your death screen UI. Shown on death, hidden on respawn.")]
    [SerializeField] private GameObject deathScreen;

    private void Awake()
    {
        if (playerVitality == null)
        {
            playerVitality = GetComponent<PlayerVitality>();
        }

        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (networkRespawn == null)
        {
            networkRespawn = GetComponent<PlayerNetworkRespawn>();
        }

        if (deathScreen != null)
        {
            deathScreen.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (playerVitality != null)
        {
            playerVitality.OnDied += HandleDied;
        }
    }

    private void OnDisable()
    {
        if (playerVitality != null)
        {
            playerVitality.OnDied -= HandleDied;
        }
    }

    private void HandleDied()
    {
        if (playerMovement != null)
        {
            playerMovement.Die();
        }

        if (!ShouldShowLocalDeathUi())
        {
            return;
        }

        if (deathScreen != null)
        {
            deathScreen.SetActive(true);
        }
    }

    private bool ShouldShowLocalDeathUi()
    {
        PhotonView view = GetComponent<PhotonView>();
        if (view == null || !PhotonNetwork.InRoom)
        {
            return true;
        }

        return view.IsMine;
    }

    // Call this from a UI Button's OnClick event to respawn the player.
    public void Respawn()
    {
        if (networkRespawn != null && networkRespawn.TryRequestRespawnAllClients())
        {
            if (ShouldShowLocalDeathUi() && deathScreen != null)
            {
                deathScreen.SetActive(false);
            }

            return;
        }

        if (playerVitality != null)
        {
            playerVitality.RestoreToFull();
        }

        if (playerMovement != null)
        {
            playerMovement.Respawn();
        }

        if (deathScreen != null)
        {
            deathScreen.SetActive(false);
        }
    }
}
