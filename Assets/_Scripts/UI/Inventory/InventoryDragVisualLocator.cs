using UnityEngine;

public static class InventoryDragVisualLocator
{
    public static InventoryDragVisual FindInScene()
    {
        InventoryDragVisual[] dragVisuals = Object.FindObjectsByType<InventoryDragVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return dragVisuals.Length > 0 ? dragVisuals[0] : null;
    }
}
