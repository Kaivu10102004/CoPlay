#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Logs GameObjects that reference a deleted or unknown MonoBehaviour (Unity shows "The referenced script (Unknown) on this Behaviour is missing!").
/// </summary>
public static class MissingScriptSceneScanner
{
    private const string MenuPath = "Tools/Debug/Log Missing Scripts (Loaded Scenes)";

    [MenuItem(MenuPath)]
    public static void LogMissingScriptsInLoadedScenes()
    {
        var report = new StringBuilder();
        int totalMissing = 0;

        for (int s = 0; s < SceneManager.sceneCount; s++)
        {
            Scene scene = SceneManager.GetSceneAt(s);
            if (!scene.isLoaded)
            {
                continue;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                LogMissingUnder(root, scene.name, report, ref totalMissing);
            }
        }

        if (totalMissing == 0)
        {
            Debug.Log("[MissingScriptSceneScanner] No missing MonoBehaviour slots found in loaded scenes.");
            return;
        }

        Debug.LogWarning($"[MissingScriptSceneScanner] Found {totalMissing} missing script slot(s):\n{report}", null);
    }

    private static void LogMissingUnder(GameObject go, string sceneName, StringBuilder report, ref int totalMissing)
    {
        if (go == null)
        {
            return;
        }

        Component[] components = go.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] != null)
            {
                continue;
            }

            totalMissing++;
            string path = $"{sceneName}/{GetHierarchyPath(go)}";
            report.AppendLine($"  [{totalMissing}] {path}");
            Debug.LogWarning($"[MissingScriptSceneScanner] Missing script on '{path}' (GameObject instance ID {go.GetInstanceID()}). Remove the slot in Inspector or re-assign the script.", go);
        }

        for (int c = 0; c < go.transform.childCount; c++)
        {
            LogMissingUnder(go.transform.GetChild(c).gameObject, sceneName, report, ref totalMissing);
        }
    }

    private static string GetHierarchyPath(GameObject go)
    {
        if (go.transform.parent == null)
        {
            return go.name;
        }

        return $"{GetHierarchyPath(go.transform.parent.gameObject)}/{go.name}";
    }
}
#endif
