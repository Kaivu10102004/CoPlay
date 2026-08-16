#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public static class SPUMInventoryUIBuilder
{
    [MenuItem("Tools/Equipment/Setup Inventory UI in Scene")]
    public static void SetupUI()
    {
        // 1. Event System
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        // 2. Canvas
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // 3. DragVisual
        GameObject dragVisualObj = new GameObject("DragVisual");
        dragVisualObj.transform.SetParent(canvas.transform, false);
        CanvasGroup dragGroup = dragVisualObj.AddComponent<CanvasGroup>();
        dragGroup.blocksRaycasts = false;
        dragGroup.interactable = false;
        InventoryDragVisual dragVisual = dragVisualObj.AddComponent<InventoryDragVisual>();
        
        GameObject dragIconObj = new GameObject("DragIcon");
        dragIconObj.transform.SetParent(dragVisualObj.transform, false);
        Image dragIcon = dragIconObj.AddComponent<Image>();
        dragIcon.raycastTarget = false;

        // 4. Toggle Button
        GameObject toggleBtnObj = new GameObject("ToggleButton");
        toggleBtnObj.transform.SetParent(canvas.transform, false);
        Image toggleBtnImg = toggleBtnObj.AddComponent<Image>();
        toggleBtnImg.color = Color.white;
        Button toggleBtn = toggleBtnObj.AddComponent<Button>();
        RectTransform toggleRect = toggleBtnObj.GetComponent<RectTransform>();
        toggleRect.anchorMin = new Vector2(1, 1);
        toggleRect.anchorMax = new Vector2(1, 1);
        toggleRect.anchoredPosition = new Vector2(-100, -50);
        toggleRect.sizeDelta = new Vector2(160, 50);

        // 5. Panel
        GameObject panelObj = new GameObject("CharacterCustomizationPanel");
        panelObj.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;
        Image panelBg = panelObj.AddComponent<Image>();
        panelBg.color = new Color(0, 0, 0, 0.85f);
        
        CharacterCustomizationPanelController panelController = panelObj.AddComponent<CharacterCustomizationPanelController>();

        // 6. Loadout Section & Source
        GameObject loadoutObj = new GameObject("LoadoutSection");
        loadoutObj.transform.SetParent(panelObj.transform, false);
        EquipmentInventoryCatalogSource catalogSource = loadoutObj.AddComponent<EquipmentInventoryCatalogSource>();
        
        // Find Catalog SO
        string[] catalogGuids = AssetDatabase.FindAssets("t:EquipmentCatalog");
        if (catalogGuids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(catalogGuids[0]);
            EquipmentCatalog catalog = AssetDatabase.LoadAssetAtPath<EquipmentCatalog>(path);
            
            SerializedObject so = new SerializedObject(catalogSource);
            so.FindProperty("equipmentCatalog").objectReferenceValue = catalog;
            so.ApplyModifiedProperties();
        }

        EquipmentSlotType[] slots = { EquipmentSlotType.Helmet, EquipmentSlotType.Armor, EquipmentSlotType.Pant, EquipmentSlotType.Weapon, EquipmentSlotType.Back };
        foreach (var slot in slots)
        {
            GameObject slotObj = new GameObject("Slot" + slot.ToString());
            slotObj.transform.SetParent(loadoutObj.transform, false);
            slotObj.AddComponent<CanvasGroup>();
            Image slotBg = slotObj.AddComponent<Image>();
            slotBg.color = Color.gray;
            
            EquipmentLoadoutSlotView slotView = slotObj.AddComponent<EquipmentLoadoutSlotView>();
            
            SerializedObject so = new SerializedObject(slotView);
            so.FindProperty("slotType").enumValueIndex = (int)slot;
            
            GameObject iconObj = new GameObject("IconImage");
            iconObj.transform.SetParent(slotObj.transform, false);
            Image iconImg = iconObj.AddComponent<Image>();
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            
            GameObject emptyObj = new GameObject("EmptyState");
            emptyObj.transform.SetParent(slotObj.transform, false);
            so.FindProperty("emptyState").objectReferenceValue = emptyObj;
            so.FindProperty("dragVisual").objectReferenceValue = dragVisual;
            
            so.ApplyModifiedProperties();
        }

        // 7. Grid Presenter & Template
        GameObject gridObj = new GameObject("InventoryGrid");
        gridObj.transform.SetParent(panelObj.transform, false);
        RectTransform gridRect = gridObj.AddComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.5f, 0);
        gridRect.anchorMax = new Vector2(1f, 1f); // Take right half of the panel
        gridRect.sizeDelta = Vector2.zero;
        
        GridLayoutGroup gridLayout = gridObj.AddComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(80, 80);
        gridLayout.spacing = new Vector2(10, 10);
        gridLayout.padding = new RectOffset(20, 20, 20, 20);

        EquipmentInventoryGridPresenter gridPresenter = gridObj.AddComponent<EquipmentInventoryGridPresenter>();
        
        GameObject templateObj = new GameObject("SlotTemplate");
        templateObj.transform.SetParent(gridObj.transform, false);
        templateObj.AddComponent<CanvasGroup>();
        Image tplBg = templateObj.AddComponent<Image>();
        tplBg.color = new Color(0.2f, 0.2f, 0.2f, 1f); // Dark background for slot
        InventoryItemSlotView tplView = templateObj.AddComponent<InventoryItemSlotView>();
        
        GameObject tplIconObj = new GameObject("IconImage");
        tplIconObj.transform.SetParent(templateObj.transform, false);
        RectTransform iconRect = tplIconObj.AddComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero; iconRect.anchorMax = Vector2.one;
        iconRect.sizeDelta = Vector2.zero;
        Image tplIconImg = tplIconObj.AddComponent<Image>();
        tplIconImg.preserveAspect = true;
        
        GameObject tplEmptyObj = new GameObject("EmptyState");
        tplEmptyObj.transform.SetParent(templateObj.transform, false);
        RectTransform emptyRect = tplEmptyObj.AddComponent<RectTransform>();
        emptyRect.anchorMin = Vector2.zero; emptyRect.anchorMax = Vector2.one;
        emptyRect.sizeDelta = Vector2.zero;
        Image emptyBg = tplEmptyObj.AddComponent<Image>();
        emptyBg.color = new Color(0, 0, 0, 0.5f);
        
        SerializedObject tplSo = new SerializedObject(tplView);
        tplSo.FindProperty("iconImage").objectReferenceValue = tplIconImg;
        tplSo.FindProperty("emptyState").objectReferenceValue = tplEmptyObj;
        tplSo.FindProperty("dragVisual").objectReferenceValue = dragVisual;
        tplSo.ApplyModifiedProperties();

        // Wire Controller
        SerializedObject ctrlSo = new SerializedObject(panelController);
        ctrlSo.FindProperty("panelRoot").objectReferenceValue = panelObj;
        ctrlSo.FindProperty("toggleButton").objectReferenceValue = toggleBtn;
        ctrlSo.FindProperty("inventoryGrid").objectReferenceValue = gridPresenter;
        ctrlSo.ApplyModifiedProperties();

        // Wire DragVisual
        SerializedObject dragSo = new SerializedObject(dragVisual);
        dragSo.FindProperty("rootCanvas").objectReferenceValue = canvas;
        dragSo.FindProperty("dragRoot").objectReferenceValue = dragVisualObj.GetComponent<RectTransform>();
        dragSo.FindProperty("dragIcon").objectReferenceValue = dragIcon;
        dragSo.ApplyModifiedProperties();

        // Wire Grid Presenter
        SerializedObject gridSo = new SerializedObject(gridPresenter);
        gridSo.FindProperty("inventorySource").objectReferenceValue = catalogSource;
        gridSo.FindProperty("contentRoot").objectReferenceValue = gridObj.GetComponent<RectTransform>();
        gridSo.FindProperty("slotPrefab").objectReferenceValue = tplView;
        gridSo.FindProperty("dragVisual").objectReferenceValue = dragVisual;
        gridSo.ApplyModifiedProperties();

        panelObj.SetActive(false);
        Undo.RegisterCreatedObjectUndo(dragVisualObj, "Setup SPUM UI");
        
        Debug.Log("SPUM Inventory UI setup successfully! Please arrange the UI layout (sizes, grid layout groups, etc.) in the Editor.");
    }
}
#endif
