using Photon.Pun;
using UnityEngine;

/// <summary>
/// Makes a monster network-authoritative: the MasterClient runs its AI, everyone else
/// mirrors the result.
///
/// The project uses a "single shared hero" room (see <see cref="CoPlayOnlineSession"/>),
/// so the master is the only sensible owner for monster brains — it is the peer whose
/// player the monsters chase. Observers must not run <see cref="MonsterBase"/> or
/// <see cref="EnemyPathfinding"/> logic at all, because both pick their own random roam
/// targets and would drift apart within seconds even from an identical spawn.
///
/// Put this on every monster prefab, next to a <c>PhotonView</c>. Health and death are
/// replicated by <see cref="MonsterNetworkVitalitySync"/>; position by a
/// <c>PhotonTransformView</c> on the same object.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PhotonView))]
public sealed class MonsterNetworkIdentity : MonoBehaviourPun
{
    [Tooltip("Behaviours that must only run on the authoritative peer. Auto-filled on Awake when left empty.")]
    [SerializeField] private MonoBehaviour[] authorityOnlyBehaviours;

    [Tooltip("Freeze the rigidbody on observers so replicated transforms are not fought by local physics.")]
    [SerializeField] private bool freezeRigidbodyOnObservers = true;

    private Rigidbody2D body;

    /// <summary>
    /// True when this peer owns the monster's behaviour. Offline that is always true, so
    /// single-player and the editor testbed keep working unchanged.
    /// </summary>
    public static bool HasMonsterAuthority => !PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();

        if (authorityOnlyBehaviours == null || authorityOnlyBehaviours.Length == 0)
        {
            authorityOnlyBehaviours = CollectDefaultAuthorityBehaviours();
        }
    }

    private void Start()
    {
        ApplyAuthority();
    }

    /// <summary>
    /// Re-applies authority. Call after a master migration, when a peer that used to be an
    /// observer becomes responsible for the monsters it already has in its scene.
    /// </summary>
    public void ApplyAuthority()
    {
        bool authoritative = HasMonsterAuthority;

        for (int i = 0; i < authorityOnlyBehaviours.Length; i++)
        {
            if (authorityOnlyBehaviours[i] != null)
            {
                authorityOnlyBehaviours[i].enabled = authoritative;
            }
        }

        if (!freezeRigidbodyOnObservers || body == null)
        {
            return;
        }

        // Kinematic observers accept PhotonTransformView writes without physics resisting them.
        body.bodyType = authoritative ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
        if (!authoritative)
        {
            body.linearVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// The brain and the mover. Anything else on the prefab (animator, health bar, hit FX)
    /// is presentation and must keep running on observers so they still see the monster act.
    /// </summary>
    private MonoBehaviour[] CollectDefaultAuthorityBehaviours()
    {
        MonsterBase brain = GetComponent<MonsterBase>();
        EnemyPathfinding mover = GetComponent<EnemyPathfinding>();

        if (brain != null && mover != null)
        {
            return new MonoBehaviour[] { brain, mover };
        }

        if (brain != null)
        {
            return new MonoBehaviour[] { brain };
        }

        return mover != null ? new MonoBehaviour[] { mover } : System.Array.Empty<MonoBehaviour>();
    }
}
