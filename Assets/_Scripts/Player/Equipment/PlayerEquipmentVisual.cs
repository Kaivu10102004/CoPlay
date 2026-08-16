using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

/// <summary>
/// Listens to <see cref="PlayerEquipment"/> events and updates one or more SPUM character
/// visuals (via <see cref="SPUM_Prefabs"/> / <see cref="SPUM_SpriteList"/>) immediately
/// whenever an item is equipped or unequipped via drag-and-drop.
///
/// Setup:
///   1. Place on the same root hierarchy as <see cref="PlayerEquipment"/> (same object or child/parent).
///   2. Add all SPUM_Prefabs targets to the spumTargets array (e.g. in-world character).
///      Use <see cref="extraSpumTargets"/> for scene-placed <see cref="SPUM_Prefabs"/> outside that root.
///      For Photon-instantiated players, use <see cref="RegisterExtraSpumTarget"/> after connect — e.g. resolve the
///      local avatar with <see cref="PlayerEquipmentResolver.FindLocalPlayerEquipmentVisual"/> (see <see cref="CharacterCustomizationPanelController"/> for auto-bind under <c>panelRoot</c>).
///      Null slots or an empty primary list are merged with every <see cref="SPUM_Prefabs"/> under the same
///      <see cref="PlayerEquipment"/> root (or this transform if equipment is missing) — never a global scene search.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(50)]
public sealed class PlayerEquipmentVisual : MonoBehaviour
{
    [Header("References")]
    [Tooltip("PlayerEquipment to listen to. Resolved on same object or parent only (no global search).")]
    [SerializeField] private PlayerEquipment playerEquipment;

    [Tooltip("SPUM_Prefabs under the player / equipment root (auto-merge also appends any found under that root).")]
    [SerializeField] private SPUM_Prefabs[] spumTargets = new SPUM_Prefabs[0];

    [Tooltip("SPUM_Prefabs outside the PlayerEquipment subtree (e.g. Canvas UI preview). Assign here; not auto-discovered.")]
    [SerializeField] private SPUM_Prefabs[] extraSpumTargets = new SPUM_Prefabs[0];

    [Header("Debug")]
    [SerializeField]
    [Tooltip("Log remote snapshot apply + local OnEnable path (enable on Unit3 when testing multiplayer).")]
    private bool debugEquipmentVisual;

    private PhotonView photonViewCache;

    /// <summary>Effective list after merge (inspector + extras + runtime + hierarchy). Do not serialize.</summary>
    private SPUM_Prefabs[] resolvedSpumTargets = Array.Empty<SPUM_Prefabs>();

    /// <summary>Runtime-registered targets (e.g. UI built after the player spawns).</summary>
    private readonly List<SPUM_Prefabs> runtimeExtraSpumTargets = new List<SPUM_Prefabs>();

    // -----------------------------------------------------------------------
    // Unity lifecycle
    // -----------------------------------------------------------------------

    private void Awake()
    {
        ResolveReferences();
        EnsurePhotonViewCached();
    }

    private void OnEnable()
    {
        ResolveReferences();
        if (IsNetworkRemoteAvatar())
        {
            LogVisualDebug("OnEnable: network remote avatar — skip Subscribe/RefreshAll (sync drives SPUM via ApplyRemoteEquipmentSnapshot).");
            return;
        }

        LogVisualDebug("OnEnable: local/offline — Subscribe + RefreshAll from PlayerEquipment.");
        Subscribe();
        RefreshAll();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    // -----------------------------------------------------------------------
    // Event handlers
    // -----------------------------------------------------------------------

    private void HandleItemEquipped(EquipmentItemDefinition previousItem, EquipmentItemDefinition newItem)
    {
        if (newItem == null) return;
        ApplyItem(newItem);
    }

    private void HandleItemUnequipped(EquipmentSlotType slotType, EquipmentItemDefinition removedItem)
    {
        foreach (SPUM_Prefabs target in resolvedSpumTargets)
        {
            SPUM_SpriteList sprites = GetSpriteList(target);
            if (sprites != null) ClearSlot(sprites, slotType);
        }
    }

    /// <summary>
    /// Applies equipment visuals from serialized item ids (same slot order as <see cref="EquipmentSlotType"/> enum).
    /// Used for remote players over the network without mutating <see cref="PlayerEquipment"/>.
    /// </summary>
    public void ApplyRemoteEquipmentSnapshot(EquipmentCatalog catalog, string[] itemIdsBySlotOrder)
    {
        if (catalog == null)
        {
            return;
        }

        ResolveReferences();
        EnsurePhotonViewCached();
        string summary = FormatEquipmentIdsSummary(itemIdsBySlotOrder);
        if (summary == "(all slots empty)" || summary == "(no ids)")
        {
            LogVisualDebug($"ApplyRemoteEquipmentSnapshot: {summary} (expected until owner publishes eq_* props)");
        }
        else
        {
            LogVisualDebug($"ApplyRemoteEquipmentSnapshot: {summary}");
        }

        EquipmentSlotType[] slots = (EquipmentSlotType[])Enum.GetValues(typeof(EquipmentSlotType));
        for (int i = 0; i < slots.Length; i++)
        {
            EquipmentSlotType slotType = slots[i];
            string id = itemIdsBySlotOrder != null && i < itemIdsBySlotOrder.Length ? itemIdsBySlotOrder[i] : string.Empty;

            if (string.IsNullOrWhiteSpace(id))
            {
                foreach (SPUM_Prefabs target in resolvedSpumTargets)
                {
                    SPUM_SpriteList sprites = GetSpriteList(target);
                    if (sprites != null)
                    {
                        ClearSlot(sprites, slotType);
                    }
                }

                continue;
            }

            if (!catalog.TryGetItem(id, out EquipmentItemDefinition definition))
            {
                Debug.LogWarning($"[PlayerEquipmentVisual] Unknown remote equipment id '{id}'.", this);
                continue;
            }

            ApplyItem(definition);
        }
    }

    // -----------------------------------------------------------------------
    // Apply / Clear
    // -----------------------------------------------------------------------

    private void ApplyItem(EquipmentItemDefinition item)
    {
        if (item == null) return;

        EquipmentSpumVisualData visual = item.SpumVisual;
        Sprite[] loadedSprites = null;

        if (visual.HasResourcesPath)
        {
            string path = NormalizeResourcesPath(visual.ResourcesPath);
            loadedSprites = Resources.LoadAll<Sprite>(path);
        }
        else if (item.HasVisualSprite)
        {
#if UNITY_EDITOR
            // If the user assigned a single slice of a SPUM texture, we load ALL slices from that same texture
            // so we can properly map Body, Left, and Right.
            string assetPath = UnityEditor.AssetDatabase.GetAssetPath(item.VisualSprite.texture);
            if (!string.IsNullOrEmpty(assetPath))
            {
                UnityEngine.Object[] objs = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(assetPath);
                System.Collections.Generic.List<Sprite> editorSprites = new System.Collections.Generic.List<Sprite>();
                foreach (UnityEngine.Object obj in objs)
                {
                    if (obj is Sprite s) editorSprites.Add(s);
                }
                
                if (editorSprites.Count > 0)
                {
                    loadedSprites = editorSprites.ToArray();
                }
                else
                {
                    loadedSprites = new[] { item.VisualSprite };
                }
            }
            else
            {
                loadedSprites = new[] { item.VisualSprite };
            }
#else
            loadedSprites = new[] { item.VisualSprite };
#endif
        }
        else
        {
            Debug.LogWarning($"[PlayerEquipmentVisual] Item '{item.ItemId}' has no SPUM visual data or sprite.", this);
            return;
        }

#if UNITY_EDITOR
        // Fallback for Editor: if Resources.LoadAll failed (often due to SPUM_Sprites not being in a Resources folder)
        if (loadedSprites == null || loadedSprites.Length == 0)
        {
            if (visual.HasResourcesPath)
            {
                string path = visual.ResourcesPath;
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Sprite " + fileName);
                
                System.Collections.Generic.List<Sprite> editorSprites = new System.Collections.Generic.List<Sprite>();
                foreach (string guid in guids)
                {
                    string assetPath = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                    if (assetPath.EndsWith(fileName + ".png", System.StringComparison.OrdinalIgnoreCase))
                    {
                        UnityEngine.Object[] objs = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(assetPath);
                        foreach (UnityEngine.Object obj in objs)
                        {
                            if (obj is Sprite s) editorSprites.Add(s);
                        }
                        if (editorSprites.Count > 0) break;
                    }
                }

                if (editorSprites.Count > 0)
                {
                    loadedSprites = editorSprites.ToArray();
                }
            }
        }
#endif

        if (loadedSprites == null || loadedSprites.Length == 0)
        {
            Debug.LogWarning($"[PlayerEquipmentVisual] Could not load sprites for item: {item.ItemId}. Ensure it is in a Resources folder or has a valid VisualSprite.", this);
            return;
        }

        // Broadcast to all targets
        foreach (SPUM_Prefabs target in resolvedSpumTargets)
        {
            SPUM_SpriteList sprites = GetSpriteList(target);
            if (sprites != null) ApplySpritesToSlot(sprites, item, loadedSprites);
        }
    }

    private void ApplySpritesToSlot(SPUM_SpriteList sprites, EquipmentItemDefinition item, Sprite[] spritesArr)
    {
        if (item == null)
        {
            return;
        }

        Sprite first = spritesArr[0];

        switch (item.SlotType)
        {
            case EquipmentSlotType.Helmet:
                // Helmet goes to _hairList[1], clear hair [0]
                SetSprite(sprites._hairList, 1, first);
                SetSprite(sprites._hairList, 0, null);
                break;

            case EquipmentSlotType.Armor:
                // Armor → _armorList distributed by sprite name (Body/Left/Right)
                ApplyNamedSet(sprites._armorList, spritesArr);
                break;

            case EquipmentSlotType.Pant:
                // Pant → _pantList distributed by sprite name (Left/Right)
                ApplyPantSet(sprites._pantList, spritesArr);
                break;

            case EquipmentSlotType.Weapon:
                // Weapon → _weaponList[0] (sword) or [1] (shield), right hand
                ApplyWeapon(sprites._weaponList, 0, 1, first, item.WeaponType);
                break;

            case EquipmentSlotType.Back:
                SetSprite(sprites._backList, 0, first);
                break;
        }
    }

    private void ClearSlot(SPUM_SpriteList sprites, EquipmentSlotType slotType)
    {
        switch (slotType)
        {
            case EquipmentSlotType.Helmet:
                SetSprite(sprites._hairList, 1, null);
                break;

            case EquipmentSlotType.Armor:
                ClearRange(sprites._armorList, 0, 3);
                break;

            case EquipmentSlotType.Pant:
                ClearRange(sprites._pantList, 0, 2);
                break;

            case EquipmentSlotType.Weapon:
                ClearRange(sprites._weaponList, 0, 2);
                break;

            case EquipmentSlotType.Back:
                SetSprite(sprites._backList, 0, null);
                break;
        }
    }

    // -----------------------------------------------------------------------
    // Refresh all slots (called on enable)
    // -----------------------------------------------------------------------

    private void RefreshAll()
    {
        if (playerEquipment == null) return;

        EquipmentSlotType[] allSlots = (EquipmentSlotType[])System.Enum.GetValues(typeof(EquipmentSlotType));
        foreach (EquipmentSlotType slot in allSlots)
        {
            EquipmentItemDefinition item = playerEquipment.GetEquippedItem(slot);
            if (item != null)
            {
                ApplyItem(item);
            }
            else
            {
                foreach (SPUM_Prefabs target in resolvedSpumTargets)
                {
                    SPUM_SpriteList sprites = GetSpriteList(target);
                    if (sprites != null) ClearSlot(sprites, slot);
                }
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite helpers (mirror SPUMEquipmentApplier logic, but use SPUM_SpriteList)
    // -----------------------------------------------------------------------

    private static void ApplyNamedSet(List<SpriteRenderer> renderers, Sprite[] spritesArr)
    {
        ClearRange(renderers, 0, 3);


        foreach (Sprite s in spritesArr)
        {
            switch (s.name)
            {
                case "Body":  SetSprite(renderers, 0, s); break;
                case "Left":  SetSprite(renderers, 1, s); break;
                case "Right": SetSprite(renderers, 2, s); break;
            }
        }
    }

    private static void ApplyPantSet(List<SpriteRenderer> renderers, Sprite[] spritesArr)
    {
        ClearRange(renderers, 0, 2);


        foreach (Sprite s in spritesArr)
        {
            switch (s.name)
            {
                case "Left":  SetSprite(renderers, 0, s); break;
                case "Right": SetSprite(renderers, 1, s); break;
            }
        }
    }

    private static void ApplyWeapon(List<SpriteRenderer> renderers, int weaponIdx, int shieldIdx, Sprite sprite, EquipmentWeaponType weaponType)
    {
        bool isShield = weaponType == EquipmentWeaponType.Shield;
        SetSprite(renderers, weaponIdx, isShield ? null  : sprite);
        SetSprite(renderers, shieldIdx, isShield ? sprite : null);
    }

    private static void ClearRange(List<SpriteRenderer> renderers, int start, int count)
    {
        for (int i = 0; i < count; i++)
            SetSprite(renderers, start + i, null);
    }

    private static void SetSprite(List<SpriteRenderer> renderers, int index, Sprite sprite)
    {
        if (renderers == null || index < 0 || index >= renderers.Count || renderers[index] == null)
            return;
        renderers[index].sprite = sprite;
    }

    private static string NormalizeResourcesPath(string path)
    {
        string normalized = path.Replace("\\", "/");
        normalized = normalized.Replace("Assets/Resources/", "");
        normalized = normalized.Replace(".png", "");
        return normalized;
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static SPUM_SpriteList GetSpriteList(SPUM_Prefabs target)
    {
        return target != null ? target._spriteOBj : null;
    }

    private void Subscribe()
    {
        if (playerEquipment == null) return;
        playerEquipment.OnItemEquipped   -= HandleItemEquipped;
        playerEquipment.OnItemEquipped   += HandleItemEquipped;
        playerEquipment.OnItemUnequipped -= HandleItemUnequipped;
        playerEquipment.OnItemUnequipped += HandleItemUnequipped;
    }

    private void Unsubscribe()
    {
        if (playerEquipment == null) return;
        playerEquipment.OnItemEquipped   -= HandleItemEquipped;
        playerEquipment.OnItemUnequipped -= HandleItemUnequipped;
    }

    /// <summary>
    /// Remote copies do not replicate <see cref="PlayerEquipment"/> over the network; only
    /// <see cref="PlayerNetworkEquipmentSync"/> applies gear via <see cref="ApplyRemoteEquipmentSnapshot"/>.
    /// Subscribing / <see cref="RefreshAll"/> here would clear SPUM from an empty local loadout and fight the sync.
    /// </summary>
    private bool IsNetworkRemoteAvatar()
    {
        EnsurePhotonViewCached();

        if (photonViewCache == null)
        {
            return false;
        }

        return PhotonNetwork.InRoom && !photonViewCache.IsMine;
    }

    private void EnsurePhotonViewCached()
    {
        if (photonViewCache == null)
        {
            photonViewCache = GetComponent<PhotonView>();
        }
    }

    private void LogVisualDebug(string message)
    {
        if (!debugEquipmentVisual)
        {
            return;
        }

        EnsurePhotonViewCached();
        int viewId = photonViewCache != null ? photonViewCache.ViewID : -1;
        bool isMine = photonViewCache != null && photonViewCache.IsMine;
        Debug.Log($"[PlayerEquipmentVisual] {message} | obj={name} viewId={viewId} IsMine={isMine}", this);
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

    private void ResolveReferences()
    {
        if (playerEquipment == null)
        {
            playerEquipment = GetComponent<PlayerEquipment>();
            if (playerEquipment == null)
            {
                playerEquipment = GetComponentInParent<PlayerEquipment>();
            }

            if (playerEquipment == null)
            {
                Debug.LogWarning("[PlayerEquipmentVisual] Assign PlayerEquipment on the same player root, or put this component under that hierarchy. Global lookup is disabled for multiplayer.", this);
            }
        }

        List<SPUM_Prefabs> discovered = CollectSpumPrefabsUnderLocalRoots();
        resolvedSpumTargets = MergeSpumTargets(spumTargets, extraSpumTargets, runtimeExtraSpumTargets, discovered);

        if (resolvedSpumTargets == null || resolvedSpumTargets.Length == 0)
        {
            Debug.LogWarning("[PlayerEquipmentVisual] No SPUM_Prefabs resolved. Assign spumTargets and/or extraSpumTargets, or place SPUM_Prefabs under the PlayerEquipment root.", this);
        }
    }

    /// <summary>
    /// All <see cref="SPUM_Prefabs"/> under the player/equipment subtree only (no global scene search).
    /// </summary>
    private List<SPUM_Prefabs> CollectSpumPrefabsUnderLocalRoots()
    {
        Transform searchRoot = playerEquipment != null ? playerEquipment.transform : transform;
        SPUM_Prefabs[] found = searchRoot.GetComponentsInChildren<SPUM_Prefabs>(includeInactive: true);
        if (found == null || found.Length == 0)
        {
            return new List<SPUM_Prefabs>();
        }

        var unique = new List<SPUM_Prefabs>(found.Length);
        var seen = new HashSet<SPUM_Prefabs>();
        for (int i = 0; i < found.Length; i++)
        {
            SPUM_Prefabs p = found[i];
            if (p == null || !seen.Add(p))
            {
                continue;
            }

            unique.Add(p);
        }

        return unique;
    }

    /// <summary>
    /// Order: primary inspector slots, explicit extras (outside subtree), runtime registrations, then hierarchy discovery.
    /// Duplicates are skipped.
    /// </summary>
    private static SPUM_Prefabs[] MergeSpumTargets(
        SPUM_Prefabs[] primary,
        SPUM_Prefabs[] extraSerialized,
        List<SPUM_Prefabs> runtimeExtras,
        List<SPUM_Prefabs> discovered)
    {
        var merged = new List<SPUM_Prefabs>();
        AddUniqueNonNull(primary, merged);
        AddUniqueNonNull(extraSerialized, merged);

        if (runtimeExtras != null)
        {
            for (int i = 0; i < runtimeExtras.Count; i++)
            {
                SPUM_Prefabs t = runtimeExtras[i];
                if (t == null || merged.Contains(t))
                {
                    continue;
                }

                merged.Add(t);
            }
        }

        if (discovered != null)
        {
            for (int i = 0; i < discovered.Count; i++)
            {
                SPUM_Prefabs p = discovered[i];
                if (p == null || merged.Contains(p))
                {
                    continue;
                }

                merged.Add(p);
            }
        }

        return merged.ToArray();
    }

    private static void AddUniqueNonNull(SPUM_Prefabs[] arr, List<SPUM_Prefabs> merged)
    {
        if (arr == null)
        {
            return;
        }

        for (int i = 0; i < arr.Length; i++)
        {
            SPUM_Prefabs t = arr[i];
            if (t == null || merged.Contains(t))
            {
                continue;
            }

            merged.Add(t);
        }
    }

    /// <summary>
    /// Registers a <see cref="SPUM_Prefabs"/> that lives outside the equipment subtree (e.g. UI spawned at runtime).
    /// </summary>
    public void RegisterExtraSpumTarget(SPUM_Prefabs target)
    {
        if (target == null)
        {
            return;
        }

        if (runtimeExtraSpumTargets.Contains(target))
        {
            return;
        }

        runtimeExtraSpumTargets.Add(target);
        ResolveReferences();

        if (!isActiveAndEnabled)
        {
            return;
        }

        if (IsNetworkRemoteAvatar())
        {
            PlayerNetworkEquipmentSync.ReapplyAllRoomEquipmentToAvatars();
            return;
        }

        RefreshAll();
    }

    /// <summary>
    /// Removes a target previously passed to <see cref="RegisterExtraSpumTarget"/>.
    /// </summary>
    public void UnregisterExtraSpumTarget(SPUM_Prefabs target)
    {
        if (target == null)
        {
            return;
        }

        runtimeExtraSpumTargets.Remove(target);
        ResolveReferences();

        if (!isActiveAndEnabled)
        {
            return;
        }

        if (IsNetworkRemoteAvatar())
        {
            PlayerNetworkEquipmentSync.ReapplyAllRoomEquipmentToAvatars();
            return;
        }

        RefreshAll();
    }
}
