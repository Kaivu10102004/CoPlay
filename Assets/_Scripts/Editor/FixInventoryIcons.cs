#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class FixInventoryIcons
{
    [MenuItem("Tools/Fix Inventory Icons")]
    public static void FixIcons()
    {
        string[] guids = AssetDatabase.FindAssets("t:EquipmentItemDefinition");
        int count = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            EquipmentItemDefinition def = AssetDatabase.LoadAssetAtPath<EquipmentItemDefinition>(path);
            
            if (def != null && def.SpumVisual.HasResourcesPath)
            {
                string resPath = def.SpumVisual.ResourcesPath;
                string fileName = System.IO.Path.GetFileNameWithoutExtension(resPath);
                
                string[] spriteGuids = AssetDatabase.FindAssets("t:Sprite " + fileName);
                foreach(string sGuid in spriteGuids)
                {
                    string sPath = AssetDatabase.GUIDToAssetPath(sGuid);
                    if (sPath.EndsWith(fileName + ".png", System.StringComparison.OrdinalIgnoreCase))
                    {
                        Object[] objs = AssetDatabase.LoadAllAssetsAtPath(sPath);
                        Sprite bodySprite = null;
                        Sprite firstSprite = null;
                        
                        foreach (Object obj in objs)
                        {
                            if (obj is Sprite s)
                            {
                                if (firstSprite == null) firstSprite = s;
                                if (s.name == "Body" || s.name == fileName + "_0" || s.name == fileName)
                                {
                                    bodySprite = s;
                                }
                            }
                        }
                        
                        Sprite chosen = bodySprite != null ? bodySprite : firstSprite;
                        if (chosen != null && def.VisualSprite != chosen)
                        {
                            SerializedObject so = new SerializedObject(def);
                            so.Update();
                            so.FindProperty("visualSprite").objectReferenceValue = chosen;
                            so.ApplyModifiedProperties();
                            count++;
                        }
                        break;
                    }
                }
            }
        }
        Debug.Log($"[FixInventoryIcons] Fixed {count} inventory icons!");
        AssetDatabase.SaveAssets();
    }
}
#endif
