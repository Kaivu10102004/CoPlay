using System;
using UnityEngine;

[Serializable]
public struct EquipmentSpumVisualData
{
    [SerializeField] private SPUMEquipmentApplier.EquipmentSlot slot;
    [SerializeField] private string resourcesPath;

    public SPUMEquipmentApplier.EquipmentSlot Slot => slot;
    public string ResourcesPath => string.IsNullOrWhiteSpace(resourcesPath) ? string.Empty : resourcesPath.Trim();
    public bool HasResourcesPath => !string.IsNullOrWhiteSpace(resourcesPath);
}

[CreateAssetMenu(fileName = "EquipmentItemDefinition", menuName = "Game/Player/Equipment Item")]
public sealed class EquipmentItemDefinition : ScriptableObject
{
    [SerializeField] private string itemId;
    [SerializeField] private string displayName;
    [SerializeField] private EquipmentSlotType slotType;
    [SerializeField] private EquipmentWeaponType weaponType = EquipmentWeaponType.Auto;
    [SerializeField] private PlayerStatModifierSet statModifierSet;
    [SerializeField] private Sprite iconSprite;
    [SerializeField] private Sprite visualSprite;
    [SerializeField] private EquipmentSpumVisualData spumVisual;

    public string ItemId => itemId;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public EquipmentSlotType SlotType => slotType;
    public EquipmentWeaponType WeaponType => slotType == EquipmentSlotType.Weapon ? ResolveWeaponType() : EquipmentWeaponType.Auto;
    public PlayerStatModifierSet StatModifierSet => statModifierSet;
    public Sprite IconSprite => iconSprite != null ? iconSprite : visualSprite;
    public Sprite VisualSprite => visualSprite;
    public EquipmentSpumVisualData SpumVisual => spumVisual;
    public bool HasStatModifiers => statModifierSet != null;
    public bool HasIconSprite => iconSprite != null || visualSprite != null;
    public bool HasVisualSprite => visualSprite != null;
    public bool HasSpumVisual => spumVisual.HasResourcesPath || visualSprite != null;

    public void Configure(
        string newItemId,
        string newDisplayName,
        EquipmentSlotType newSlotType,
        PlayerStatModifierSet newStatModifierSet,
        Sprite newVisualSprite = null,
        EquipmentSpumVisualData newSpumVisual = default,
        EquipmentWeaponType newWeaponType = EquipmentWeaponType.Auto)
    {
        itemId = newItemId == null ? string.Empty : newItemId.Trim();
        displayName = newDisplayName == null ? string.Empty : newDisplayName.Trim();
        slotType = newSlotType;
        weaponType = newWeaponType;
        statModifierSet = newStatModifierSet;
        visualSprite = newVisualSprite;
        spumVisual = newSpumVisual;
    }

    private EquipmentWeaponType ResolveWeaponType()
    {
        if (weaponType != EquipmentWeaponType.Auto)
        {
            return weaponType;
        }

        return EquipmentWeaponAnimationClassifier.Infer(slotType, itemId, displayName, spumVisual.ResourcesPath);
    }
}
