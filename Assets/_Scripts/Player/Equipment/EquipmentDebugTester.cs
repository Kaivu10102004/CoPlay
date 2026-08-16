using UnityEngine;

public sealed class EquipmentDebugTester : MonoBehaviour
{
    [SerializeField] private PlayerEquipment playerEquipment;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private EquipmentCatalog equipmentCatalog;
    [SerializeField] private string testItemId = "Sword_1";
    [SerializeField] private bool equipOnStart;

    private void Awake()
    {
        if (playerEquipment == null)
        {
            playerEquipment = GetComponent<PlayerEquipment>();
        }

        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }
    }

    private void Start()
    {
        if (!equipOnStart)
        {
            return;
        }

        EquipTestItem();
    }

    [ContextMenu("Equip Test Item")]
    public void EquipTestItem()
    {
        if (!TryGetDependencies())
        {
            return;
        }

        if (!equipmentCatalog.TryGetItem(testItemId, out EquipmentItemDefinition item))
        {
            Debug.LogWarning(string.Format("Equipment item '{0}' was not found in catalog '{1}'.", testItemId, equipmentCatalog.name), this);
            return;
        }

        LogTrackedStats("Before Equip");
        playerEquipment.Equip(item);
        LogTrackedStats(string.Format("After Equip '{0}'", item.ItemId));
    }

    [ContextMenu("Unequip Test Slot")]
    public void UnequipTestItemSlot()
    {
        if (!TryGetDependencies())
        {
            return;
        }

        if (!equipmentCatalog.TryGetItem(testItemId, out EquipmentItemDefinition item))
        {
            Debug.LogWarning(string.Format("Equipment item '{0}' was not found in catalog '{1}'.", testItemId, equipmentCatalog.name), this);
            return;
        }

        LogTrackedStats("Before Unequip");
        playerEquipment.Unequip(item.SlotType);
        LogTrackedStats(string.Format("After Unequip '{0}' slot", item.SlotType));
    }

    private bool TryGetDependencies()
    {
        if (playerEquipment == null)
        {
            Debug.LogWarning("Missing PlayerEquipment reference for equipment debug test.", this);
            return false;
        }

        if (playerStats == null)
        {
            Debug.LogWarning("Missing PlayerStats reference for equipment debug test.", this);
            return false;
        }

        if (equipmentCatalog == null)
        {
            Debug.LogWarning("Missing EquipmentCatalog reference for equipment debug test.", this);
            return false;
        }

        if (string.IsNullOrWhiteSpace(testItemId))
        {
            Debug.LogWarning("Test item id is empty.", this);
            return false;
        }

        return true;
    }

    private void LogTrackedStats(string label)
    {
        string message = string.Format(
            "{0} | HP: {1} | Shield: {2} | Attack: {3} | Resistance: {4} | MoveSpeed: {5} | LifeSteal: {6}",
            label,
            playerStats.GetValue(PlayerStatType.MaxHealth),
            playerStats.GetValue(PlayerStatType.Shield),
            playerStats.GetValue(PlayerStatType.Attack),
            playerStats.GetValue(PlayerStatType.Resistance),
            playerStats.GetValue(PlayerStatType.MoveSpeed),
            playerStats.GetValue(PlayerStatType.LifeSteal));

        Debug.Log(message, this);
    }
}
