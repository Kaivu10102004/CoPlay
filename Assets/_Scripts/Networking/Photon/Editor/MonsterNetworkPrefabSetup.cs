using System.Collections.Generic;
using Photon.Pun;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-shot editor utility that makes every enemy prefab network-ready: PhotonView +
/// PhotonTransformView + <see cref="MonsterNetworkIdentity"/> +
/// <see cref="MonsterNetworkVitalitySync"/>, with the two custom components registered as
/// the view's observed list.
///
/// Doing this through the Unity API rather than by editing prefab YAML keeps the file
/// format, component ordering and serialized references correct. Re-running is safe: each
/// step is skipped when the component is already present.
/// </summary>
public static class MonsterNetworkPrefabSetup
{
    private const string EnemyPrefabRoot = "Assets/_Prefabs/Enemy";

    [MenuItem("Nexus/Networking/Setup Monster Prefabs For Photon")]
    public static void SetupMonsterPrefabs()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { EnemyPrefabRoot });
        int changed = 0;
        List<string> touched = new List<string>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);

            try
            {
                // Only real monsters need networking; the spawn manager prefab is a plain
                // scene helper with no MonsterBase on it.
                if (root.GetComponent<MonsterBase>() == null)
                {
                    continue;
                }

                if (ConfigureMonster(root))
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    touched.Add(path);
                    changed++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[MonsterNetworkPrefabSetup] Updated {changed} prefab(s):\n{string.Join("\n", touched)}");
    }

    private static bool ConfigureMonster(GameObject root)
    {
        bool dirty = false;

        PhotonView view = root.GetComponent<PhotonView>();
        if (view == null)
        {
            view = root.AddComponent<PhotonView>();
            dirty = true;
        }

        PhotonTransformView transformView = root.GetComponent<PhotonTransformView>();
        if (transformView == null)
        {
            transformView = root.AddComponent<PhotonTransformView>();
            dirty = true;
        }

        MonsterNetworkIdentity identity = root.GetComponent<MonsterNetworkIdentity>();
        if (identity == null)
        {
            root.AddComponent<MonsterNetworkIdentity>();
            dirty = true;
        }

        MonsterNetworkVitalitySync vitality = root.GetComponent<MonsterNetworkVitalitySync>();
        if (vitality == null)
        {
            vitality = root.AddComponent<MonsterNetworkVitalitySync>();
            dirty = true;
        }

        // A prefab-baked view id would make PUN refuse the runtime id the master allocates.
        if (view.ViewID != 0)
        {
            view.ViewID = 0;
            dirty = true;
        }

        // Manual observation: position comes from PhotonTransformView, health from the
        // vitality sync. Anything else on the prefab is presentation and stays local.
        if (view.ObservedComponents == null)
        {
            view.ObservedComponents = new List<Component>();
            dirty = true;
        }

        dirty |= AddObserved(view, transformView);
        dirty |= AddObserved(view, vitality);

        if (view.Synchronization != ViewSynchronization.UnreliableOnChange)
        {
            view.Synchronization = ViewSynchronization.UnreliableOnChange;
            dirty = true;
        }

        if (view.OwnershipTransfer != OwnershipOption.Fixed)
        {
            view.OwnershipTransfer = OwnershipOption.Fixed;
            dirty = true;
        }

        return dirty;
    }

    private static bool AddObserved(PhotonView view, Component component)
    {
        if (component == null || view.ObservedComponents.Contains(component))
        {
            return false;
        }

        view.ObservedComponents.Add(component);
        return true;
    }
}
