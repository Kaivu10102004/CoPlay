using System;

/// <summary>
/// Default equipment seed data. Each item optionally carries a <see cref="EquipmentSeedDefinition.SpumResourcesPath"/>
/// that maps to an actual sprite file inside Assets/Resources (no extension, forward-slashes).
/// The seeder uses that path to set both <c>VisualSprite</c> (first sprite in the sheet, used as inventory icon)
/// and <c>SpumVisual.ResourcesPath</c> (full sheet path used for character animation layers).
///
/// SPUM Resources folder mapping:
///   Pant    → SPUM/SPUM_Sprites/ItemsRaw/3_Pant/
///   Helmet  → SPUM/SPUM_Sprites/ItemsRaw/4_Helmet/
///   Armor   → SPUM/SPUM_Sprites/ItemsRaw/5_Armor/
///   Weapon  → SPUM/SPUM_Sprites/ItemsRaw/6_Weapons/
///   Back    → SPUM/SPUM_Sprites/ItemsRaw/7_Back/
/// </summary>
public static class EquipmentSeedCatalog
{
    private const float OnePercent = 0.01f;

    // SPUM Resources base paths (no trailing slash)
    private const string SpumPant    = "SPUM/SPUM_Sprites/ItemsRaw/3_Pant";
    private const string SpumHelmet  = "SPUM/SPUM_Sprites/ItemsRaw/4_Helmet";
    private const string SpumArmor   = "SPUM/SPUM_Sprites/ItemsRaw/5_Armor";
    private const string SpumWeapon  = "SPUM/SPUM_Sprites/ItemsRaw/6_Weapons";
    private const string SpumBack    = "SPUM/SPUM_Sprites/ItemsRaw/7_Back";

    public static readonly EquipmentSeedDefinition[] DefaultItems =
    {
        // ── PANT / BOOTS ────────────────────────────────────────────────────
        new EquipmentSeedDefinition("Foot_1", "Apollo Radiant Sandals", EquipmentSlotType.Pant, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 20f),
            CreatePercent(PlayerStatType.MoveSpeed, 25f),
            CreatePercent(PlayerStatType.LifeSteal, 2f)
        }, SpumPant + "/ApolloRadiantSandals"),

        new EquipmentSeedDefinition("Foot_2", "Iron Guard Boots", EquipmentSlotType.Pant, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 50f),
            CreateFlat(PlayerStatType.Shield, 10f),
            CreatePercent(PlayerStatType.Resistance, 5f),
            CreatePercent(PlayerStatType.MoveSpeed, 12f)
        }, SpumPant + "/IronGuardBoots"),

        new EquipmentSeedDefinition("Foot_3", "Hermes Winged Sandals", EquipmentSlotType.Pant, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 30f),
            CreateFlat(PlayerStatType.Shield, 25f),
            CreatePercent(PlayerStatType.Resistance, 2f),
            CreatePercent(PlayerStatType.MoveSpeed, 18f)
        }, SpumPant + "/HermesWingedSandals"),

        new EquipmentSeedDefinition("Foot_4", "Boreas Frost Boots", EquipmentSlotType.Pant, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 60f),
            CreatePercent(PlayerStatType.Resistance, 6f),
            CreatePercent(PlayerStatType.MoveSpeed, 8f)
        }, SpumPant + "/BoreasFrostBoots"),

        new EquipmentSeedDefinition("Foot_5", "Phoenix Winged Sandals", EquipmentSlotType.Pant, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 40f),
            CreateFlat(PlayerStatType.Attack, 10f),
            CreatePercent(PlayerStatType.MoveSpeed, 20f),
            CreatePercent(PlayerStatType.LifeSteal, 5f)
        }, SpumPant + "/PhoenixWingedSandals"),

        // ── HELMET ──────────────────────────────────────────────────────────
        new EquipmentSeedDefinition("Helmet_1", "Iron Guard Helm", EquipmentSlotType.Helmet, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 40f),
            CreateFlat(PlayerStatType.Shield, 10f),
            CreatePercent(PlayerStatType.Resistance, 8f)
        }, SpumHelmet + "/IronGuardHelm"),

        new EquipmentSeedDefinition("Helmet_2", "Knight Captain Helm", EquipmentSlotType.Helmet, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 40f),
            CreateFlat(PlayerStatType.Shield, 40f),
            CreatePercent(PlayerStatType.Resistance, 2f)
        }, SpumHelmet + "/KnightCaptainHelm"),

        new EquipmentSeedDefinition("Helmet_3", "Leather Scout Helm", EquipmentSlotType.Helmet, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 100f),
            CreateFlat(PlayerStatType.Shield, 10f),
            CreatePercent(PlayerStatType.Resistance, 2f)
        }, SpumHelmet + "/LeatherScoutHelm"),

        // ── ARMOR ────────────────────────────────────────────────────────────
        new EquipmentSeedDefinition("Armor_1", "Bone Armor", EquipmentSlotType.Armor, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 150f),
            CreatePercent(PlayerStatType.Resistance, 15f),
            CreatePercent(PlayerStatType.MoveSpeed, -5f)
        }, SpumArmor + "/BoneArmor"),

        new EquipmentSeedDefinition("Armor_2", "Brown Leather Armor", EquipmentSlotType.Armor, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 80f),
            CreateFlat(PlayerStatType.Attack, 15f),
            CreatePercent(PlayerStatType.Resistance, 5f),
            CreatePercent(PlayerStatType.MoveSpeed, 8f)
        }, SpumArmor + "/BrownLeatherArmor"),

        new EquipmentSeedDefinition("Armor_3", "Aqua Scale Armor", EquipmentSlotType.Armor, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 100f),
            CreateFlat(PlayerStatType.Attack, 5f),
            CreatePercent(PlayerStatType.Resistance, 8f),
            CreatePercent(PlayerStatType.LifeSteal, 6f)
        }, SpumArmor + "/AquaScaleArmor"),

        new EquipmentSeedDefinition("Armor_4", "Azure Dragon Armor", EquipmentSlotType.Armor, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 200f),
            CreateFlat(PlayerStatType.Attack, 20f),
            CreatePercent(PlayerStatType.Resistance, 20f),
            CreatePercent(PlayerStatType.MoveSpeed, -8f)
        }, SpumArmor + "/AzureDragonArmor"),

        new EquipmentSeedDefinition("Armor_5", "Bronze Scale Armor", EquipmentSlotType.Armor, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 120f),
            CreateFlat(PlayerStatType.Shield, 30f),
            CreatePercent(PlayerStatType.Resistance, 12f)
        }, SpumArmor + "/BronzeScaleArmor"),

        // ── WEAPONS ──────────────────────────────────────────────────────────
        new EquipmentSeedDefinition("Sword_1", "Aqua Blade", EquipmentSlotType.Weapon, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 10f),
            CreateFlat(PlayerStatType.Attack, 35f),
            CreatePercent(PlayerStatType.MoveSpeed, 5f),
            CreatePercent(PlayerStatType.LifeSteal, 10f)
        }, SpumWeapon + "/AquaBlade", EquipmentWeaponType.Sword),

        new EquipmentSeedDefinition("Sword_2", "Amethyst Sword", EquipmentSlotType.Weapon, new[]
        {
            CreateFlat(PlayerStatType.Attack, 45f),
            CreatePercent(PlayerStatType.MoveSpeed, 3f)
        }, SpumWeapon + "/AmethystSword", EquipmentWeaponType.Sword),

        new EquipmentSeedDefinition("Sword_3", "Flame Sword", EquipmentSlotType.Weapon, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 20f),
            CreateFlat(PlayerStatType.Attack, 55f),
            CreatePercent(PlayerStatType.MoveSpeed, -5f)
        }, SpumWeapon + "/FlameSword", EquipmentWeaponType.Sword),

        new EquipmentSeedDefinition("Bow_1", "Amber Shard Bow", EquipmentSlotType.Weapon, new[]
        {
            CreateFlat(PlayerStatType.Attack, 40f),
            CreatePercent(PlayerStatType.MoveSpeed, 10f)
        }, SpumWeapon + "/AmberShardBow", EquipmentWeaponType.Bow),

        new EquipmentSeedDefinition("Bow_2", "Azure Orb Bow", EquipmentSlotType.Weapon, new[]
        {
            CreateFlat(PlayerStatType.Attack, 35f),
            CreatePercent(PlayerStatType.MoveSpeed, 12f),
            CreatePercent(PlayerStatType.LifeSteal, 3f)
        }, SpumWeapon + "/AzureOrbBow", EquipmentWeaponType.Bow),

        new EquipmentSeedDefinition("Shield_1", "Clock Shield", EquipmentSlotType.Weapon, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 50f),
            CreateFlat(PlayerStatType.Shield, 80f),
            CreateFlat(PlayerStatType.Attack, 10f),
            CreatePercent(PlayerStatType.Resistance, 12f),
            CreatePercent(PlayerStatType.MoveSpeed, -10f)
        }, SpumWeapon + "/ClockShield", EquipmentWeaponType.Shield),

        new EquipmentSeedDefinition("Shield_2", "Crystal Shield", EquipmentSlotType.Weapon, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 60f),
            CreateFlat(PlayerStatType.Shield, 100f),
            CreatePercent(PlayerStatType.Resistance, 15f),
            CreatePercent(PlayerStatType.MoveSpeed, -12f)
        }, SpumWeapon + "/CrystalShield", EquipmentWeaponType.Shield),

        new EquipmentSeedDefinition("Scepter_1", "Branch Scepter", EquipmentSlotType.Weapon, new[]
        {
            CreateFlat(PlayerStatType.Attack, 30f),
            CreatePercent(PlayerStatType.LifeSteal, 8f)
        }, SpumWeapon + "/BranchScepter", EquipmentWeaponType.Magic),

        // ── BACK ─────────────────────────────────────────────────────────────
        new EquipmentSeedDefinition("Back_1", "Ranger Bow Harness", EquipmentSlotType.Back, new[]
        {
            CreateFlat(PlayerStatType.Attack, 15f),
            CreatePercent(PlayerStatType.MoveSpeed, 12f)
        }, SpumBack + "/RangerBowHarness"),

        new EquipmentSeedDefinition("Back_2", "Traveler Back Mantle", EquipmentSlotType.Back, new[]
        {
            CreateFlat(PlayerStatType.MaxHealth, 30f),
            CreatePercent(PlayerStatType.MoveSpeed, 8f),
            CreatePercent(PlayerStatType.Resistance, 3f)
        }, SpumBack + "/TravelerBackMantle"),
    };

    private static PlayerStatModifierDefinition CreateFlat(PlayerStatType statType, float value)
    {
        return new PlayerStatModifierDefinition(statType, value, StatModifierType.Flat);
    }

    private static PlayerStatModifierDefinition CreatePercent(PlayerStatType statType, float percentageValue)
    {
        return new PlayerStatModifierDefinition(statType, percentageValue * OnePercent, StatModifierType.PercentAdd);
    }
}
