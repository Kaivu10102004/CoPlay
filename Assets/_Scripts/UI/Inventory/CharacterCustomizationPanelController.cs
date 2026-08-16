using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Controls the character customization overlay panel that sits on top of the SPUM scene.
///
/// Responsibilities:
///   • Toggle the panel open/closed via keyboard shortcut (<see cref="toggleKey"/>, default: C)
///     or an optional UI <see cref="toggleButton"/>.
///   • On open: refresh the inventory grid and all loadout slot views so they show
///     the current <see cref="PlayerEquipment"/> state.
///   • Keep the panel closed by default (set the panel GameObject inactive in the scene).
///
/// Setup in Unity:
///   1. Attach this component to any persistent GameObject in the SPUM scene.
///   2. Assign <see cref="panelRoot"/> to the root GameObject of your inventory/loadout UI.
///   3. Optionally assign <see cref="toggleButton"/> to a "Trang bị" / "Equipment" button.
///   4. <see cref="playerEquipment"/>, <see cref="inventoryGrid"/>, and <see cref="loadoutSlots"/>
///      are auto-resolved from the scene if left empty.
///   5. Optional: assign <see cref="customizationPreviewSpum"/> or place <see cref="SPUM_Prefabs"/> under <see cref="panelRoot"/>;
///      after the networked player spawns, the panel binds that preview to the local avatar's <see cref="PlayerEquipmentVisual"/>
///      so equipment changes mirror on the UI character (no cross-prefab Inspector wiring).
/// </summary>
[DisallowMultipleComponent]
public sealed class CharacterCustomizationPanelController : MonoBehaviour
{
    [Header("Panel")]
    [Tooltip("Root GameObject of the customization panel. Will be toggled active/inactive.")]
    [SerializeField] private GameObject panelRoot;

    [Header("Input")]
    [Tooltip("Keyboard shortcut to toggle the panel open/closed.")]
    [SerializeField] private Key toggleKey = Key.C;

    [Tooltip("Optional UI button that also toggles the panel (e.g. a persistent HUD button).")]
    [SerializeField] private Button toggleButton;

    [Header("References (auto-resolved if empty)")]
    [SerializeField] private PlayerEquipment playerEquipment;
    [SerializeField] private EquipmentInventoryGridPresenter inventoryGrid;

    [Tooltip("All EquipmentLoadoutSlotView components in the panel. Auto-resolved from panelRoot if empty.")]
    [SerializeField] private List<EquipmentLoadoutSlotView> loadoutSlots = new List<EquipmentLoadoutSlotView>();

    [Header("SPUM preview (optional)")]
    [Tooltip("If set, this SPUM_Prefabs (e.g. on the panel) receives the same equipment visuals as the spawned local player. Leave empty to auto-find under panelRoot.")]
    [SerializeField] private SPUM_Prefabs customizationPreviewSpum;

    private bool heroObserverUiSuppressed;

    private PlayerEquipmentVisual equipmentVisualBoundTo;
    private SPUM_Prefabs previewSpumBound;

    // -----------------------------------------------------------------------
    // Unity lifecycle
    // -----------------------------------------------------------------------

    private void Awake()
    {
        ResolveReferences();
        RegisterButtonCallback();

        // Ensure panel starts closed
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        UnregisterButtonCallback();
        UnbindEquipmentVisualPreview();
    }

    private void Update()
    {
        if (heroObserverUiSuppressed)
        {
            return;
        }

        var kb = Keyboard.current;
        if (kb != null && (kb[toggleKey].wasPressedThisFrame || kb[Key.I].wasPressedThisFrame))
            Toggle();
    }

    // -----------------------------------------------------------------------
    // Public API
    // -----------------------------------------------------------------------

    /// <summary>Toggles the panel between open and closed.</summary>
    public void Toggle()
    {
        if (heroObserverUiSuppressed)
        {
            return;
        }

        if (panelRoot == null) return;

        bool willBeOpen = !panelRoot.activeSelf;
        panelRoot.SetActive(willBeOpen);

        if (willBeOpen)
            RefreshAll();
    }

    /// <summary>Opens the panel and refreshes all views.</summary>
    public void Open()
    {
        if (heroObserverUiSuppressed)
        {
            return;
        }

        if (panelRoot == null) return;
        panelRoot.SetActive(true);
        RefreshAll();
    }

    /// <summary>Closes the panel.</summary>
    public void Close()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    /// <summary>
    /// Returns whether the panel is currently open.
    /// </summary>
    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    // -----------------------------------------------------------------------
    // Refresh
    // -----------------------------------------------------------------------

    private void RefreshAll()
    {
        ResolveReferences();

        // Refresh inventory grid (re-binds all slot views from the catalog source)
        if (inventoryGrid != null)
            inventoryGrid.Refresh();

        // Refresh each loadout slot view
        foreach (EquipmentLoadoutSlotView slot in loadoutSlots)
        {
            if (slot != null)
                slot.Refresh();
        }
    }

    // -----------------------------------------------------------------------
    // Reference resolution
    // -----------------------------------------------------------------------

    private void ResolveReferences()
    {
        // PlayerEquipment
        if (playerEquipment != null && PhotonNetwork.InRoom && !PlayerEquipmentResolver.IsAuthoritativeLocalPlayerEquipment(playerEquipment))
        {
            playerEquipment = null;
        }

        if (playerEquipment == null)
        {
            playerEquipment = GetComponent<PlayerEquipment>();
            if (playerEquipment == null)
            {
                playerEquipment = PlayerEquipmentResolver.FindLocalPlayerEquipment();
            }

            if (playerEquipment == null)
            {
                Debug.LogWarning("[CharacterCustomizationPanelController] Cannot find PlayerEquipment in scene.", this);
            }
        }

        // InventoryGridPresenter
        if (inventoryGrid == null && panelRoot != null)
            inventoryGrid = panelRoot.GetComponentInChildren<EquipmentInventoryGridPresenter>(true);

        if (inventoryGrid == null)
            inventoryGrid = FindFirstObjectByType<EquipmentInventoryGridPresenter>(FindObjectsInactive.Include);

        // Loadout slots — gather from panelRoot if list is empty
        if (loadoutSlots == null || loadoutSlots.Count == 0)
        {
            loadoutSlots = new List<EquipmentLoadoutSlotView>();
            if (panelRoot != null)
            {
                EquipmentLoadoutSlotView[] found =
                    panelRoot.GetComponentsInChildren<EquipmentLoadoutSlotView>(true);
                loadoutSlots.AddRange(found);
            }

            if (loadoutSlots.Count == 0)
            {
                EquipmentLoadoutSlotView[] found =
                    FindObjectsByType<EquipmentLoadoutSlotView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                loadoutSlots.AddRange(found);
            }
        }

        TryBindEquipmentVisualPreview();
    }

    private void TryBindEquipmentVisualPreview()
    {
        SPUM_Prefabs preview = customizationPreviewSpum;
        if (preview == null && panelRoot != null)
        {
            preview = panelRoot.GetComponentInChildren<SPUM_Prefabs>(true);
        }

        PlayerEquipmentVisual visual = PlayerEquipmentResolver.FindLocalPlayerEquipmentVisual();
        if (preview == previewSpumBound && visual == equipmentVisualBoundTo)
        {
            return;
        }

        UnbindEquipmentVisualPreview();

        if (visual == null || preview == null)
        {
            return;
        }

        visual.RegisterExtraSpumTarget(preview);
        equipmentVisualBoundTo = visual;
        previewSpumBound = preview;
    }

    private void UnbindEquipmentVisualPreview()
    {
        if (equipmentVisualBoundTo != null && previewSpumBound != null)
        {
            equipmentVisualBoundTo.UnregisterExtraSpumTarget(previewSpumBound);
        }

        equipmentVisualBoundTo = null;
        previewSpumBound = null;
    }

    /// <summary>
    /// Re-binds panel references after the networked player spawns or when another player joins.
    /// </summary>
    public static void ReResolveAllCachedPlayerEquipment()
    {
        CharacterCustomizationPanelController[] panels = Object.FindObjectsByType<CharacterCustomizationPanelController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null)
            {
                panels[i].ForceReResolvePlayerEquipment();
            }
        }
    }

    /// <summary>
    /// When <paramref name="observerSuppressed"/> is true (non-master in shared-hero room), blocks opening the equipment/customization panel and the toggle shortcut.
    /// </summary>
    public static void ApplyOnlineRoomHeroObserverMode(bool observerSuppressed)
    {
        CharacterCustomizationPanelController[] panels = Object.FindObjectsByType<CharacterCustomizationPanelController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < panels.Length; i++)
        {
            CharacterCustomizationPanelController panel = panels[i];
            if (panel == null)
            {
                continue;
            }

            panel.heroObserverUiSuppressed = observerSuppressed;
            if (panel.toggleButton != null)
            {
                panel.toggleButton.interactable = !observerSuppressed;
            }

            if (observerSuppressed && panel.panelRoot != null)
            {
                panel.panelRoot.SetActive(false);
            }
        }
    }

    private void ForceReResolvePlayerEquipment()
    {
        UnbindEquipmentVisualPreview();
        playerEquipment = null;
        ResolveReferences();
        if (heroObserverUiSuppressed && panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        if (panelRoot != null && panelRoot.activeSelf)
        {
            RefreshAll();
        }
    }

    // -----------------------------------------------------------------------
    // Button callback
    // -----------------------------------------------------------------------

    private void RegisterButtonCallback()
    {
        if (toggleButton != null)
            toggleButton.onClick.AddListener(Toggle);
    }

    private void UnregisterButtonCallback()
    {
        if (toggleButton != null)
            toggleButton.onClick.RemoveListener(Toggle);
    }
}
