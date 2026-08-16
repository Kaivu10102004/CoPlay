using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class EquipmentInventoryTabFilterBar : MonoBehaviour
{
    [SerializeField] private EquipmentInventoryCatalogSource inventorySource;
    [SerializeField] private Button allButton;
    [SerializeField] private List<EquipmentInventoryFilterButtonBinding> filterButtons = new List<EquipmentInventoryFilterButtonBinding>();

    private void Awake()
    {
        ResolveDependenciesIfNeeded();
        RegisterButtonCallbacks();
    }

    private void OnDestroy()
    {
        UnregisterButtonCallbacks();
    }

    private void ResolveDependenciesIfNeeded()
    {
        if (inventorySource != null)
        {
            return;
        }

        inventorySource = GetComponentInParent<EquipmentInventoryCatalogSource>();
        if (inventorySource == null)
        {
            inventorySource = FindFirstObjectByType<EquipmentInventoryCatalogSource>(FindObjectsInactive.Include);
        }
    }

    private void RegisterButtonCallbacks()
    {
        if (allButton != null)
        {
            allButton.onClick.AddListener(HandleAllButtonClicked);
        }

        for (int i = 0; i < filterButtons.Count; i++)
        {
            EquipmentInventoryFilterButtonBinding binding = filterButtons[i];
            if (binding == null || binding.Button == null)
            {
                continue;
            }

            binding.Button.onClick.AddListener(binding.HandleClick);
            binding.Initialize(HandleFilterButtonClicked);
        }
    }

    private void UnregisterButtonCallbacks()
    {
        if (allButton != null)
        {
            allButton.onClick.RemoveListener(HandleAllButtonClicked);
        }

        for (int i = 0; i < filterButtons.Count; i++)
        {
            EquipmentInventoryFilterButtonBinding binding = filterButtons[i];
            if (binding == null || binding.Button == null)
            {
                continue;
            }

            binding.Button.onClick.RemoveListener(binding.HandleClick);
            binding.Initialize(null);
        }
    }

    private void HandleAllButtonClicked()
    {
        if (inventorySource == null)
        {
            return;
        }

        inventorySource.ClearFilter();
    }

    private void HandleFilterButtonClicked(EquipmentSlotType slotType)
    {
        if (inventorySource == null)
        {
            return;
        }

        inventorySource.SetFilter(slotType);
    }
}

[Serializable]
public sealed class EquipmentInventoryFilterButtonBinding
{
    [SerializeField] private EquipmentSlotType slotType;
    [SerializeField] private Button button;

    private Action<EquipmentSlotType> onClicked;

    public Button Button => button;

    public void Initialize(Action<EquipmentSlotType> clickHandler)
    {
        onClicked = clickHandler;
    }

    public void HandleClick()
    {
        onClicked?.Invoke(slotType);
    }
}
