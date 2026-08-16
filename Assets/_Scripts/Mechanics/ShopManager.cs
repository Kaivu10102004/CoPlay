using UnityEngine;
using System.Collections.Generic;

public class ShopManager : MonoBehaviour
{
    private List<DraggableShopItem> allShopItems = new List<DraggableShopItem>();

    void Start()
    {
        allShopItems.AddRange(GetComponentsInChildren<DraggableShopItem>(true));
    }

    public void FilterByRarity(string rarityName)
    {
        DraggableShopItem.Rarity selectedRarity = (DraggableShopItem.Rarity)System.Enum.Parse(typeof(DraggableShopItem.Rarity), rarityName);

        foreach (var item in allShopItems)
        {
            bool shouldShow = item.itemRarity == selectedRarity;
            item.gameObject.SetActive(shouldShow);
        }
    }

    public void ShowAll()
    {
        foreach (var item in allShopItems)
        {
            item.gameObject.SetActive(true);
        }
    }
}