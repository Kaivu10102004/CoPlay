using UnityEngine;
using UnityEngine.SceneManagement;

public static class Floor2EnvironmentEffectBootstrap
{
    private const string Floor2SceneName = "Floor_02";
    private const string ManagerName = "Floor 2 Meteor Shower";
    private const string MeteoritePrefabPath = "Environment/Floor_2/MeteoriteImpact";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ConfigureInitialScene()
    {
        ConfigureForScene(SceneManager.GetActiveScene());
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ConfigureForScene(scene);
    }

    private static void ConfigureForScene(Scene scene)
    {
        if (!IsFloor2Scene(scene) && !LooksLikeFloor2Scene())
        {
            return;
        }

        if (GameObject.Find(ManagerName) != null)
        {
            return;
        }

        GameObject meteoritePrefab = Resources.Load<GameObject>(MeteoritePrefabPath);
        if (meteoritePrefab == null)
        {
            Debug.LogWarning($"Cannot load Floor 2 meteorite effect prefab at Resources/{MeteoritePrefabPath}.");
            return;
        }

        GameObject managerObject = new GameObject(ManagerName);
        Floor2MeteorShower meteorShower = managerObject.AddComponent<Floor2MeteorShower>();
        meteorShower.Initialize(meteoritePrefab);
    }

    private static bool IsFloor2Scene(Scene scene)
    {
        return ContainsFloor2(scene.name) || ContainsFloor2(scene.path);
    }

    private static bool LooksLikeFloor2Scene()
    {
        return GameObject.Find("zone_water") != null ||
               GameObject.Find("zone_lava") != null ||
               GameObject.Find("collision_boundary") != null;
    }

    private static bool ContainsFloor2(string value)
    {
        return !string.IsNullOrEmpty(value) &&
               value.IndexOf(Floor2SceneName, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
