#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor menu tools for generating <see cref="EquipmentCatalog"/> and related SO assets.
///
/// Menu: Tools ▶ Equipment
///   • Generate Default Equipment Assets  — creates items defined in <see cref="EquipmentSeedCatalog"/>.
///   • Scan SPUM Folders → Full Catalog   — auto-discovers every PNG in SPUM ItemsRaw folders
///                                          and generates one <see cref="EquipmentItemDefinition"/> per file.
/// </summary>
public static class EquipmentCatalogSeeder
{
    // ── Output SO paths ──────────────────────────────────────────────────────
    private const string RootFolderPath         = "Assets/_SO/Equipment";
    private const string ItemsFolderPath        = RootFolderPath + "/Items";
    private const string ModifierSetsFolderPath = RootFolderPath + "/ModifierSets";
    private const string CatalogAssetPath       = RootFolderPath + "/EquipmentCatalog.asset";

    // ── SPUM Resources folders (relative to Assets/Resources) ────────────────
    private const string SpumItemsRawRoot = "Assets/Resources/SPUM/SPUM_Sprites/ItemsRaw";

    // Maps EquipmentSlotType → folder name under ItemsRaw
    private static readonly Dictionary<EquipmentSlotType, string> SlotFolderMap =
        new Dictionary<EquipmentSlotType, string>
        {
            { EquipmentSlotType.Pant,   "3_Pant"    },
            { EquipmentSlotType.Helmet, "4_Helmet"  },
            { EquipmentSlotType.Armor,  "5_Armor"   },
            { EquipmentSlotType.Weapon, "6_Weapons" },
            { EquipmentSlotType.Back,   "7_Back"    },
        };

    // ── Menu: Generate Default (seed-based) ──────────────────────────────────

    [MenuItem("Tools/Equipment/Generate Default Equipment Assets")]
    public static void GenerateDefaultEquipmentAssets()
    {
        EnsureOutputFolders();

        EquipmentItemDefinition[] items = new EquipmentItemDefinition[EquipmentSeedCatalog.DefaultItems.Length];
        for (int i = 0; i < EquipmentSeedCatalog.DefaultItems.Length; i++)
        {
            EquipmentSeedDefinition seed = EquipmentSeedCatalog.DefaultItems[i];
            PlayerStatModifierSet modifierSet = CreateOrUpdateModifierSet(seed);
            items[i] = CreateOrUpdateItemFromSeed(seed, modifierSet);
        }

        EquipmentCatalog catalog = CreateOrUpdateCatalog(items);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = catalog;

        Debug.Log($"[EquipmentCatalogSeeder] Generated {items.Length} default items → {CatalogAssetPath}");
    }

    // ── Menu: Scan SPUM Folders → Full Catalog ───────────────────────────────

    [MenuItem("Tools/Equipment/Scan SPUM Folders → Full Catalog")]
    public static void ScanSpumFoldersAndGenerateCatalog()
    {
        EnsureOutputFolders();

        List<EquipmentItemDefinition> allItems = new List<EquipmentItemDefinition>();

        foreach (KeyValuePair<EquipmentSlotType, string> kvp in SlotFolderMap)
        {
            EquipmentSlotType slotType  = kvp.Key;
            string            subFolder = kvp.Value;
            string            folderPath = SpumItemsRawRoot + "/" + subFolder;

            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                Debug.LogWarning($"[EquipmentCatalogSeeder] SPUM folder not found: {folderPath}");
                continue;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);

                // Skip .meta proxy files that Unity sometimes surfaces
                if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    continue;

                // Derive a stable item ID from the file name (no extension)
                string fileNameNoExt = Path.GetFileNameWithoutExtension(assetPath);
                string itemId        = slotType.ToString() + "_" + fileNameNoExt;
                string displayName   = fileNameNoExt; // human readable as-is

                // Resources-relative path (no extension) for runtime loading
                string resourcesPath = AssetPathToResourcesPath(assetPath);

                // Load the first (or only) sprite for the icon
                Sprite iconSprite = LoadFirstSprite(assetPath);

                EquipmentItemDefinition item = CreateOrUpdateScannedItem(
                    itemId, displayName, slotType, resourcesPath, iconSprite);

                if (item != null)
                    allItems.Add(item);
            }
        }

        EquipmentCatalog catalog = CreateOrUpdateCatalog(allItems.ToArray());
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = catalog;

        Debug.Log($"[EquipmentCatalogSeeder] Scanned SPUM folders → {allItems.Count} items → {CatalogAssetPath}");
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private static EquipmentItemDefinition CreateOrUpdateItemFromSeed(
        EquipmentSeedDefinition seed, PlayerStatModifierSet modifierSet)
    {
        string assetPath = $"{ItemsFolderPath}/{seed.ItemId}.asset";
        EquipmentItemDefinition item = LoadOrCreateAsset<EquipmentItemDefinition>(assetPath);

        // Resolve sprite from SPUM Resources path if provided
        Sprite iconSprite = null;
        string spumPath   = seed.SpumResourcesPath;

        if (seed.HasSpumResourcesPath)
        {
            // Convert Resources-relative path to asset path for editor loading
            string fullAssetPath = "Assets/Resources/" + spumPath + ".png";
            iconSprite = LoadFirstSprite(fullAssetPath);

            if (iconSprite == null)
                Debug.LogWarning($"[EquipmentCatalogSeeder] No sprite found at: {fullAssetPath}");
        }

        EquipmentSpumVisualData spumVisual = default;
        if (seed.HasSpumResourcesPath)
        {
            SerializedObject soVisual = new SerializedObject(item);
            // We'll write the spumVisual fields after Configure() via SerializedObject below
        }

        item.Configure(seed.ItemId, seed.DisplayName, seed.SlotType, modifierSet, iconSprite, default, seed.WeaponType);

        // Write SpumVisual via SerializedObject (private field)
        if (seed.HasSpumResourcesPath)
        {
            WriteSpumVisual(item, spumPath);
        }

        EditorUtility.SetDirty(item);
        return item;
    }

    private static EquipmentItemDefinition CreateOrUpdateScannedItem(
        string itemId,
        string displayName,
        EquipmentSlotType slotType,
        string resourcesPath,
        Sprite iconSprite)
    {
        string assetPath = $"{ItemsFolderPath}/{itemId}.asset";
        EquipmentItemDefinition item = LoadOrCreateAsset<EquipmentItemDefinition>(assetPath);

        // Stat modifiers: scanned items get no stats (fill in Inspector if desired)
        item.Configure(itemId, displayName, slotType, null, iconSprite, default, InferWeaponType(itemId, displayName, resourcesPath));

        if (!string.IsNullOrWhiteSpace(resourcesPath))
        {
            WriteSpumVisual(item, resourcesPath);
        }

        EditorUtility.SetDirty(item);
        return item;
    }

    /// <summary>
    /// Writes the private <c>spumVisual</c> field on an <see cref="EquipmentItemDefinition"/>
    /// using SerializedObject so we don't need to expose a separate setter.
    /// </summary>
    private static void WriteSpumVisual(EquipmentItemDefinition item, string resourcesPath)
    {
        SerializedObject   so       = new SerializedObject(item);
        SerializedProperty svProp   = so.FindProperty("spumVisual");
        if (svProp == null)
        {
            Debug.LogWarning($"[EquipmentCatalogSeeder] 'spumVisual' field not found on {item.name}. " +
                             "Check that EquipmentItemDefinition still has a [SerializeField] private EquipmentSpumVisualData spumVisual;");
            return;
        }

        SerializedProperty pathProp = svProp.FindPropertyRelative("resourcesPath");
        if (pathProp != null)
            pathProp.stringValue = resourcesPath;

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static EquipmentWeaponType InferWeaponType(string itemId, string displayName, string resourcesPath)
    {
        return EquipmentWeaponAnimationClassifier.Infer(EquipmentSlotType.Weapon, itemId, displayName, resourcesPath);
    }

    private static PlayerStatModifierSet CreateOrUpdateModifierSet(EquipmentSeedDefinition seed)
    {
        string assetPath = $"{ModifierSetsFolderPath}/{seed.ItemId}_Modifiers.asset";
        PlayerStatModifierSet modifierSet = LoadOrCreateAsset<PlayerStatModifierSet>(assetPath);

        SerializedObject   so                = new SerializedObject(modifierSet);
        SerializedProperty modifiersProperty = so.FindProperty("modifiers");
        modifiersProperty.arraySize = seed.Modifiers.Length;

        for (int i = 0; i < seed.Modifiers.Length; i++)
        {
            PlayerStatModifierDefinition modifier = seed.Modifiers[i];
            SerializedProperty modifierProperty = modifiersProperty.GetArrayElementAtIndex(i);
            modifierProperty.FindPropertyRelative("statType").enumValueIndex    = (int)modifier.StatType;
            modifierProperty.FindPropertyRelative("value").floatValue           = modifier.Value;
            modifierProperty.FindPropertyRelative("modifierType").enumValueIndex = (int)modifier.ModifierType;
            modifierProperty.FindPropertyRelative("order").intValue             = modifier.Order;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(modifierSet);
        return modifierSet;
    }

    private static EquipmentCatalog CreateOrUpdateCatalog(EquipmentItemDefinition[] items)
    {
        EquipmentCatalog catalog = LoadOrCreateAsset<EquipmentCatalog>(CatalogAssetPath);
        catalog.SetItems(items);
        return catalog;
    }

    // ── Sprite loading ───────────────────────────────────────────────────────

    /// <summary>
    /// Loads the first <see cref="Sprite"/> sub-asset at <paramref name="assetPath"/>.
    /// Works for both single-sprite textures and multi-sprite sprite sheets.
    /// </summary>
    private static Sprite LoadFirstSprite(string assetPath)
    {
        // Try direct load (single sprite texture)
        Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (direct != null) return direct;

        // Try loading all sub-assets (multi-sprite sprite sheet)
        UnityEngine.Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (UnityEngine.Object obj in allAssets)
        {
            if (obj is Sprite s) return s;
        }

        return null;
    }

    // ── Path utilities ───────────────────────────────────────────────────────

    /// <summary>
    /// Converts an AssetDatabase path like "Assets/Resources/SPUM/…/Foo.png"
    /// to a Resources-relative path without extension: "SPUM/…/Foo".
    /// </summary>
    private static string AssetPathToResourcesPath(string assetPath)
    {
        const string marker = "/Resources/";
        int idx = assetPath.IndexOf(marker, StringComparison.Ordinal);
        if (idx < 0) return string.Empty;

        string relative = assetPath.Substring(idx + marker.Length);
        // Remove extension
        int dotIdx = relative.LastIndexOf('.');
        if (dotIdx > 0) relative = relative.Substring(0, dotIdx);
        return relative;
    }

    // ── Folder / asset utilities ─────────────────────────────────────────────

    private static void EnsureOutputFolders()
    {
        EnsureFolder("Assets/_SO", "Equipment");
        EnsureFolder(RootFolderPath, "Items");
        EnsureFolder(RootFolderPath, "ModifierSets");
    }

    private static T LoadOrCreateAsset<T>(string assetPath) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (asset != null) return asset;

        T created = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(created, assetPath);
        return created;
    }

    private static void EnsureFolder(string parentFolderPath, string folderName)
    {
        string folderPath = $"{parentFolderPath}/{folderName}";
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string parentGuid = AssetDatabase.AssetPathToGUID(parentFolderPath);
        if (string.IsNullOrWhiteSpace(parentGuid))
            throw new DirectoryNotFoundException($"Parent folder not found: {parentFolderPath}");

        AssetDatabase.CreateFolder(parentFolderPath, folderName);
    }
}
#endif
