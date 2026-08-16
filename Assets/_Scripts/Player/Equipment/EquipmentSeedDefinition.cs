using System;

[Serializable]
public struct EquipmentSeedDefinition
{
    /// <param name="spumResourcesPath">
    /// Resources-relative path to the SPUM sprite sheet for this item (no extension),
    /// e.g. "SPUM/SPUM_Sprites/ItemsRaw/6_Weapons/AquaBlade".
    /// Leave empty/null if no SPUM visual is associated.
    /// </param>
    public EquipmentSeedDefinition(
        string itemId,
        string displayName,
        EquipmentSlotType slotType,
        PlayerStatModifierDefinition[] modifiers,
        string spumResourcesPath = null,
        EquipmentWeaponType weaponType = EquipmentWeaponType.Auto)
    {
        ItemId = itemId;
        DisplayName = displayName;
        SlotType = slotType;
        Modifiers = modifiers ?? Array.Empty<PlayerStatModifierDefinition>();
        SpumResourcesPath = string.IsNullOrWhiteSpace(spumResourcesPath)
            ? string.Empty
            : spumResourcesPath.Trim();
        WeaponType = weaponType;
    }

    public string ItemId { get; }
    public string DisplayName { get; }
    public EquipmentSlotType SlotType { get; }
    public PlayerStatModifierDefinition[] Modifiers { get; }
    public EquipmentWeaponType WeaponType { get; }

    /// <summary>Resources-relative path (no extension) to the SPUM sprite sheet.</summary>
    public string SpumResourcesPath { get; }

    public bool HasSpumResourcesPath => !string.IsNullOrWhiteSpace(SpumResourcesPath);
}
