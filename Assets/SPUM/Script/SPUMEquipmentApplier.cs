using UnityEngine;

public class SPUMEquipmentApplier : MonoBehaviour
{
    public enum EquipmentSlot
    {
        Hair,
        FaceHair,
        Cloth,
        Pant,
        Helmet,
        Armor,
        RightWeapon,
        LeftWeapon,
        Back
    }

    [SerializeField] private SPUM_Prefabs prefabs;

    private SPUM_SpriteList SpriteList
    {
        get
        {
            if (prefabs == null)
            {
                prefabs = GetComponent<SPUM_Prefabs>();
            }

            return prefabs != null ? prefabs._spriteOBj : null;
        }
    }

    public void ApplyItemFromResources(EquipmentSlot slot, string resourcesPath)
    {
        SPUM_SpriteList spriteList = SpriteList;
        if (spriteList == null)
        {
            Debug.LogWarning("SPUMEquipmentApplier requires a SPUM_Prefabs reference.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(resourcesPath))
        {
            ClearItem(slot);
            return;
        }

        Sprite[] sprites = Resources.LoadAll<Sprite>(NormalizeResourcesPath(resourcesPath));
        if (sprites == null || sprites.Length == 0)
        {
            Debug.LogWarning("Could not load SPUM item sprites from Resources path: " + resourcesPath, this);
            return;
        }

        ApplySprites(slot, sprites);
    }

    public void ApplyItem(EquipmentSlot slot, Sprite sprite)
    {
        if (sprite == null)
        {
            ClearItem(slot);
            return;
        }

        ApplySprites(slot, new[] { sprite });
    }

    public void ClearItem(EquipmentSlot slot)
    {
        SPUM_SpriteList spriteList = SpriteList;
        if (spriteList == null)
        {
            return;
        }

        switch (slot)
        {
            case EquipmentSlot.Hair:
                SetSprite(spriteList._hairList, 0, null);
                break;
            case EquipmentSlot.FaceHair:
                SetSprite(spriteList._hairList, 3, null);
                break;
            case EquipmentSlot.Cloth:
                ClearRenderers(spriteList._clothList, 0, 3);
                break;
            case EquipmentSlot.Pant:
                ClearRenderers(spriteList._pantList, 0, 2);
                break;
            case EquipmentSlot.Helmet:
                SetSprite(spriteList._hairList, 1, null);
                break;
            case EquipmentSlot.Armor:
                ClearRenderers(spriteList._armorList, 0, 3);
                break;
            case EquipmentSlot.RightWeapon:
                ClearRenderers(spriteList._weaponList, 0, 2);
                break;
            case EquipmentSlot.LeftWeapon:
                ClearRenderers(spriteList._weaponList, 2, 2);
                break;
            case EquipmentSlot.Back:
                SetSprite(spriteList._backList, 0, null);
                break;
        }
    }

    private void ApplySprites(EquipmentSlot slot, Sprite[] sprites)
    {
        SPUM_SpriteList spriteList = SpriteList;
        if (spriteList == null)
        {
            Debug.LogWarning("SPUMEquipmentApplier requires a SPUM_Prefabs reference.", this);
            return;
        }

        Sprite firstSprite = sprites[0];

        switch (slot)
        {
            case EquipmentSlot.Hair:
                SetSprite(spriteList._hairList, 0, firstSprite);
                SetSprite(spriteList._hairList, 1, null);
                break;
            case EquipmentSlot.FaceHair:
                SetSprite(spriteList._hairList, 3, firstSprite);
                break;
            case EquipmentSlot.Cloth:
                ApplyNamedSet(spriteList._clothList, sprites);
                break;
            case EquipmentSlot.Pant:
                ApplyPantSet(spriteList._pantList, sprites);
                break;
            case EquipmentSlot.Helmet:
                SetSprite(spriteList._hairList, 1, firstSprite);
                SetSprite(spriteList._hairList, 0, null);
                break;
            case EquipmentSlot.Armor:
                ApplyNamedSet(spriteList._armorList, sprites);
                break;
            case EquipmentSlot.RightWeapon:
                ApplyWeapon(spriteList._weaponList, 0, 1, firstSprite);
                break;
            case EquipmentSlot.LeftWeapon:
                ApplyWeapon(spriteList._weaponList, 2, 3, firstSprite);
                break;
            case EquipmentSlot.Back:
                SetSprite(spriteList._backList, 0, firstSprite);
                break;
        }
    }

    private static void ApplyNamedSet(System.Collections.Generic.List<SpriteRenderer> renderers, Sprite[] sprites)
    {
        ClearRenderers(renderers, 0, 3);

        foreach (Sprite sprite in sprites)
        {
            switch (sprite.name)
            {
                case "Body":
                    SetSprite(renderers, 0, sprite);
                    break;
                case "Left":
                    SetSprite(renderers, 1, sprite);
                    break;
                case "Right":
                    SetSprite(renderers, 2, sprite);
                    break;
            }
        }
    }

    private static void ApplyPantSet(System.Collections.Generic.List<SpriteRenderer> renderers, Sprite[] sprites)
    {
        ClearRenderers(renderers, 0, 2);

        foreach (Sprite sprite in sprites)
        {
            switch (sprite.name)
            {
                case "Left":
                    SetSprite(renderers, 0, sprite);
                    break;
                case "Right":
                    SetSprite(renderers, 1, sprite);
                    break;
            }
        }
    }

    private static void ApplyWeapon(System.Collections.Generic.List<SpriteRenderer> renderers, int weaponIndex, int shieldIndex, Sprite sprite)
    {
        bool isShield = sprite != null && sprite.name.Contains("Shield");
        SetSprite(renderers, weaponIndex, isShield ? null : sprite);
        SetSprite(renderers, shieldIndex, isShield ? sprite : null);
    }

    private static void ClearRenderers(System.Collections.Generic.List<SpriteRenderer> renderers, int startIndex, int count)
    {
        for (int i = 0; i < count; i++)
        {
            SetSprite(renderers, startIndex + i, null);
        }
    }

    private static void SetSprite(System.Collections.Generic.List<SpriteRenderer> renderers, int index, Sprite sprite)
    {
        if (renderers == null || index < 0 || index >= renderers.Count || renderers[index] == null)
        {
            return;
        }

        renderers[index].sprite = sprite;
    }

    private static string NormalizeResourcesPath(string path)
    {
        string normalized = path.Replace("\\", "/");
        normalized = normalized.Replace("Assets/Resources/", "");
        normalized = normalized.Replace(".png", "");
        return normalized;
    }
}
