using System;

public static class EquipmentWeaponAnimationClassifier
{
    public static EquipmentWeaponType Infer(EquipmentSlotType slotType, string itemId, string displayName, string resourcesPath)
    {
        if (slotType != EquipmentSlotType.Weapon)
        {
            return EquipmentWeaponType.Auto;
        }

        string signature = string.Concat(itemId, " ", displayName, " ", resourcesPath);
        if (Contains(signature, "bow"))
        {
            return EquipmentWeaponType.Bow;
        }

        if (Contains(signature, "wand")
            || Contains(signature, "scepter")
            || Contains(signature, "staff")
            || Contains(signature, "magic")
            || Contains(signature, "ward")
            || Contains(signature, "lightning"))
        {
            return EquipmentWeaponType.Magic;
        }

        if (Contains(signature, "shield") || Contains(signature, "buckler"))
        {
            return EquipmentWeaponType.Shield;
        }

        return EquipmentWeaponType.Sword;
    }

    private static bool Contains(string value, string token)
    {
        return value != null && value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
