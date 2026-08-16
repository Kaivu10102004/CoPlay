using System.Collections;
using UnityEngine;

/// <summary>
/// Scene-placed SPUM preview (e.g. <c>CharacterPreviewActor</c> in UI): registers this object's
/// <see cref="SPUM_Prefabs"/> with the Photon-spawned local player's <see cref="PlayerEquipmentVisual"/>
/// so loadout changes mirror on the preview. Cannot be wired from the player prefab in the Inspector.
/// Runs late and retries for several seconds because the avatar may not exist on the first frame after join.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public sealed class PlayerEquipmentVisualScenePreviewBridge : MonoBehaviour
{
    [Tooltip("Leave empty to use SPUM_Prefabs on this object or under Search Root.")]
    [SerializeField] private SPUM_Prefabs previewSpum;

    [Tooltip("Optional: search for SPUM_Prefabs under this root only. Default: this transform.")]
    [SerializeField] private Transform searchRoot;

    [Header("Retry (spawn timing)")]
    [SerializeField]
    [Tooltip("Keep trying to find the local avatar until this many seconds elapse (Photon spawn can lag a frame or two).")]
    private float bindRetryDurationSeconds = 12f;

    [SerializeField] private float bindRetryIntervalSeconds = 0.2f;

    [Header("Debug")]
    [SerializeField] private bool debugScenePreviewBind;

    private PlayerEquipmentVisual boundVisual;
    private Coroutine bindRetryRoutine;

    private void OnEnable()
    {
        StartBindRetryIfNeeded();
    }

    private void Start()
    {
        StartBindRetryIfNeeded();
    }

    private void OnDisable()
    {
        StopBindRetry();
        Unbind();
    }

    /// <summary>
    /// Resolves preview SPUM, then registers with <see cref="PlayerEquipmentResolver.FindLocalPlayerEquipmentVisual"/> if available.
    /// </summary>
    public void TryBind()
    {
        ResolvePreviewSpum();

        PlayerEquipmentVisual visual = PlayerEquipmentResolver.FindLocalPlayerEquipmentVisual();
        if (previewSpum == null)
        {
            LogDebug("TryBind: previewSpum is null (assign Preview Spum or place SPUM_Prefabs under Search Root / this object).");
            return;
        }

        if (visual == null)
        {
            LogDebug("TryBind: no local PlayerEquipmentVisual yet (avatar not spawned or resolver mismatch).");
            return;
        }

        if (boundVisual == visual)
        {
            return;
        }

        Unbind();
        visual.RegisterExtraSpumTarget(previewSpum);
        boundVisual = visual;
        LogDebug($"TryBind: registered preview on visual obj={visual.gameObject.name}.");
    }

    private void StartBindRetryIfNeeded()
    {
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
        {
            return;
        }

        StopBindRetry();
        bindRetryRoutine = StartCoroutine(BindRetryCoroutine());
    }

    private void StopBindRetry()
    {
        if (bindRetryRoutine != null)
        {
            StopCoroutine(bindRetryRoutine);
            bindRetryRoutine = null;
        }
    }

    private IEnumerator BindRetryCoroutine()
    {
        float deadline = Time.realtimeSinceStartup + Mathf.Max(0.5f, bindRetryDurationSeconds);
        WaitForSecondsRealtime wait = new WaitForSecondsRealtime(Mathf.Max(0.05f, bindRetryIntervalSeconds));

        while (Time.realtimeSinceStartup < deadline && isActiveAndEnabled)
        {
            TryBind();
            if (boundVisual != null)
            {
                break;
            }

            yield return wait;
        }

        if (boundVisual == null && previewSpum != null)
        {
            LogDebug($"BindRetry: gave up after {bindRetryDurationSeconds:0.#}s — still no PlayerEquipmentVisual for local avatar.");
        }

        bindRetryRoutine = null;
    }

    private void ResolvePreviewSpum()
    {
        if (previewSpum != null)
        {
            return;
        }

        Transform root = searchRoot != null ? searchRoot : transform;
        previewSpum = root.GetComponent<SPUM_Prefabs>();
        if (previewSpum == null)
        {
            previewSpum = root.GetComponentInChildren<SPUM_Prefabs>(true);
        }
    }

    private void Unbind()
    {
        if (boundVisual != null && previewSpum != null)
        {
            boundVisual.UnregisterExtraSpumTarget(previewSpum);
        }

        boundVisual = null;
    }

    private void LogDebug(string message)
    {
        if (!debugScenePreviewBind)
        {
            return;
        }

        Debug.Log($"[PlayerEquipmentVisualScenePreviewBridge] {message} | bridgeObj={name}", this);
    }

    /// <summary>
    /// Call after the networked player spawns (see <see cref="PunConnectionBootstrap"/>).
    /// </summary>
    public static void RebindAllToLocalPlayer()
    {
        PlayerEquipmentVisualScenePreviewBridge[] bridges =
            Object.FindObjectsByType<PlayerEquipmentVisualScenePreviewBridge>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < bridges.Length; i++)
        {
            PlayerEquipmentVisualScenePreviewBridge bridge = bridges[i];
            if (bridge == null)
            {
                continue;
            }

            bridge.TryBind();
            bridge.StartBindRetryIfNeeded();
        }
    }
}
