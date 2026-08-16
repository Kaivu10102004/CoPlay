using SuperTiled2Unity;
using System.Collections;
using System.Collections.Generic;
using System;
using System.Globalization;
using System.IO;
using System.Xml;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MapZoneBlockerBootstrap
{
    private const string WaterZoneLayerName = "zone_water";
    private const string WaterZoneTypoLayerName = "zone_wanter";
    private const string LavaZoneLayerName = "zone_lava";
    private const string CollisionBoundaryLayerName = "collision_boundary";
    private const string ObstacleLayerName = "Obstacle";
    private const string RunnerName = "Map Zone Blocker Bootstrap";
    private const string GeneratedTmxBlockerSuffix = "_GeneratedZoneBlockers";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedCallback()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureRunner();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ConfigureInitialScene()
    {
        ConfigureZoneBlockers();
        EnsureRunner().RunDelayedConfigure();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ConfigureZoneBlockers();
        EnsureRunner().RunDelayedConfigure();
    }

    private static void ConfigureZoneBlockers()
    {
        int obstacleLayer = LayerMask.NameToLayer(ObstacleLayerName);
        SuperObjectLayer[] objectLayers = UnityEngine.Object.FindObjectsOfType<SuperObjectLayer>(true);

        for (int i = 0; i < objectLayers.Length; i++)
        {
            SuperObjectLayer objectLayer = objectLayers[i];
            if (objectLayer == null || !IsBlockingZoneLayer(objectLayer))
            {
                continue;
            }

            ConfigureLayerObject(objectLayer.gameObject, obstacleLayer, IsCollisionBoundaryLayer(objectLayer));
        }

        ConfigureTmxZoneBlockers(obstacleLayer);
    }

    private static bool IsBlockingZoneLayer(SuperObjectLayer objectLayer)
    {
        return IsBlockingZoneName(objectLayer.m_TiledName) || IsBlockingZoneName(objectLayer.name);
    }

    private static bool IsCollisionBoundaryLayer(SuperObjectLayer objectLayer)
    {
        return IsCollisionBoundaryName(objectLayer.m_TiledName) || IsCollisionBoundaryName(objectLayer.name);
    }

    public static bool IsBlockingZoneCollider(Collider2D collider)
    {
        if (collider == null)
        {
            return false;
        }

        return IsBlockingZoneTransform(collider.transform);
    }

    public static bool IsBlockingZoneTransform(Transform transform)
    {
        while (transform != null)
        {
            SuperObjectLayer objectLayer = transform.GetComponent<SuperObjectLayer>();
            if (objectLayer != null && IsBlockingZoneLayer(objectLayer))
            {
                return true;
            }

            if (IsBlockingZoneName(transform.name))
            {
                return true;
            }

            transform = transform.parent;
        }

        return false;
    }

    private static bool IsBlockingZoneName(string layerName)
    {
        return !string.IsNullOrEmpty(layerName) &&
               (layerName.StartsWith(WaterZoneLayerName, StringComparison.OrdinalIgnoreCase) ||
                layerName.StartsWith(WaterZoneTypoLayerName, StringComparison.OrdinalIgnoreCase) ||
                layerName.StartsWith(LavaZoneLayerName, StringComparison.OrdinalIgnoreCase) ||
                layerName.StartsWith(CollisionBoundaryLayerName, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsCollisionBoundaryName(string layerName)
    {
        return !string.IsNullOrEmpty(layerName) &&
               layerName.StartsWith(CollisionBoundaryLayerName, StringComparison.OrdinalIgnoreCase);
    }

    private static void ConfigureLayerObject(GameObject layerObject, int obstacleLayer, bool isCollisionBoundary)
    {
        EnsureObjectColliders(layerObject);

        if (isCollisionBoundary)
        {
            ConvertBoundaryPolygonsToEdges(layerObject);
        }

        if (obstacleLayer >= 0)
        {
            SetLayerRecursively(layerObject.transform, obstacleLayer);
        }

        Collider2D[] colliders = layerObject.GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider2D collider = colliders[i];
            if (collider == null)
            {
                continue;
            }

            collider.isTrigger = false;

            if (obstacleLayer >= 0)
            {
                collider.gameObject.layer = obstacleLayer;
            }
        }
    }

    private static void ConvertBoundaryPolygonsToEdges(GameObject layerObject)
    {
        PolygonCollider2D[] polygons = layerObject.GetComponentsInChildren<PolygonCollider2D>(true);
        for (int i = 0; i < polygons.Length; i++)
        {
            PolygonCollider2D polygon = polygons[i];
            if (polygon == null)
            {
                continue;
            }

            for (int pathIndex = 0; pathIndex < polygon.pathCount; pathIndex++)
            {
                Vector2[] points = polygon.GetPath(pathIndex);
                if (points == null || points.Length < 2)
                {
                    continue;
                }

                EdgeCollider2D edge = pathIndex == 0
                    ? GetOrAddBoundaryEdge(polygon)
                    : GetOrCreateBoundaryEdgeChild(polygon, pathIndex);

                if (edge == null)
                {
                    continue;
                }

                edge.points = ClosePath(points);
                edge.isTrigger = false;
            }

            polygon.enabled = false;
        }
    }

    private static EdgeCollider2D GetOrAddBoundaryEdge(PolygonCollider2D polygon)
    {
        EdgeCollider2D edge = polygon.GetComponent<EdgeCollider2D>();
        if (edge == null)
        {
            edge = polygon.gameObject.AddComponent<EdgeCollider2D>();
        }

        return edge;
    }

    private static EdgeCollider2D GetOrCreateBoundaryEdgeChild(PolygonCollider2D polygon, int pathIndex)
    {
        string edgeName = $"{polygon.name}_BoundaryEdge_{pathIndex}";
        Transform existingChild = polygon.transform.Find(edgeName);
        if (existingChild != null)
        {
            EdgeCollider2D existingEdge = existingChild.GetComponent<EdgeCollider2D>();
            if (existingEdge != null)
            {
                return existingEdge;
            }
        }

        GameObject edgeObject = new GameObject(edgeName);
        edgeObject.transform.SetParent(polygon.transform, false);
        return edgeObject.AddComponent<EdgeCollider2D>();
    }

    private static Vector2[] ClosePath(Vector2[] points)
    {
        if (points.Length > 1 && Vector2.Distance(points[0], points[points.Length - 1]) <= 0.0001f)
        {
            return points;
        }

        Vector2[] closedPoints = new Vector2[points.Length + 1];
        for (int i = 0; i < points.Length; i++)
        {
            closedPoints[i] = points[i];
        }

        closedPoints[closedPoints.Length - 1] = points[0];
        return closedPoints;
    }

    private static void EnsureObjectColliders(GameObject layerObject)
    {
        SuperObject[] superObjects = layerObject.GetComponentsInChildren<SuperObject>(true);
        for (int i = 0; i < superObjects.Length; i++)
        {
            SuperObject superObject = superObjects[i];
            if (superObject == null || superObject.GetComponent<Collider2D>() != null)
            {
                continue;
            }

            if (superObject.m_Width <= 0f || superObject.m_Height <= 0f)
            {
                continue;
            }

            float pixelsPerUnit = GetPixelsPerUnit(superObject);
            BoxCollider2D collider = superObject.gameObject.AddComponent<BoxCollider2D>();
            collider.offset = new Vector2(superObject.m_Width * 0.5f / pixelsPerUnit, -superObject.m_Height * 0.5f / pixelsPerUnit);
            collider.size = new Vector2(superObject.m_Width / pixelsPerUnit, superObject.m_Height / pixelsPerUnit);
            collider.isTrigger = false;
        }
    }

    private static float GetPixelsPerUnit(SuperObject superObject)
    {
        SuperMap map = superObject.GetComponentInParent<SuperMap>();
        if (map != null && map.m_TileWidth > 0)
        {
            return map.m_TileWidth;
        }

        return 16f;
    }

    private static void ConfigureTmxZoneBlockers(int obstacleLayer)
    {
        SuperMap[] maps = UnityEngine.Object.FindObjectsOfType<SuperMap>(true);
        for (int i = 0; i < maps.Length; i++)
        {
            SuperMap map = maps[i];
            if (map == null)
            {
                continue;
            }

            string tmxPath = FindTmxPathForMap(map);
            if (string.IsNullOrEmpty(tmxPath))
            {
                continue;
            }

            CreateGeneratedZoneBlockers(map, tmxPath, obstacleLayer);
        }
    }

    private static string FindTmxPathForMap(SuperMap map)
    {
        string mapName = GetCleanMapName(map.name);
        if (string.IsNullOrEmpty(mapName) || string.IsNullOrEmpty(Application.dataPath) || !Directory.Exists(Application.dataPath))
        {
            return string.Empty;
        }

        string expectedFileName = mapName + ".tmx";
        string[] matches = Directory.GetFiles(Application.dataPath, expectedFileName, SearchOption.AllDirectories);
        return matches.Length > 0 ? matches[0] : string.Empty;
    }

    private static string GetCleanMapName(string mapName)
    {
        if (string.IsNullOrEmpty(mapName))
        {
            return string.Empty;
        }

        const string cloneSuffix = "(Clone)";
        return mapName.EndsWith(cloneSuffix, StringComparison.Ordinal)
            ? mapName.Substring(0, mapName.Length - cloneSuffix.Length).Trim()
            : mapName.Trim();
    }

    private static void CreateGeneratedZoneBlockers(SuperMap map, string tmxPath, int obstacleLayer)
    {
        XmlDocument document = new XmlDocument();
        try
        {
            document.Load(tmxPath);
        }
        catch (XmlException exception)
        {
            Debug.LogWarning($"Failed to read TMX zone blockers from '{tmxPath}': {exception.Message}");
            return;
        }

        XmlNodeList objectGroups = document.GetElementsByTagName("objectgroup");
        for (int i = 0; i < objectGroups.Count; i++)
        {
            XmlElement objectGroup = objectGroups[i] as XmlElement;
            if (objectGroup == null)
            {
                continue;
            }

            string layerName = objectGroup.GetAttribute("name");
            if (!IsBlockingZoneName(layerName))
            {
                continue;
            }

            string generatedRootName = layerName + GeneratedTmxBlockerSuffix;
            if (map.transform.Find(generatedRootName) != null)
            {
                continue;
            }

            GameObject layerObject = new GameObject(generatedRootName);
            layerObject.transform.SetParent(map.transform, false);

            if (obstacleLayer >= 0)
            {
                layerObject.layer = obstacleLayer;
            }

            float pixelsPerUnit = map.m_TileWidth > 0 ? map.m_TileWidth : 16f;
            bool isCollisionBoundary = IsCollisionBoundaryName(layerName);
            float offsetX = GetFloatAttribute(objectGroup, "offsetx", 0f);
            float offsetY = GetFloatAttribute(objectGroup, "offsety", 0f);
            XmlNodeList objects = objectGroup.GetElementsByTagName("object");

            for (int objectIndex = 0; objectIndex < objects.Count; objectIndex++)
            {
                XmlElement objectElement = objects[objectIndex] as XmlElement;
                if (objectElement == null)
                {
                    continue;
                }

                CreateGeneratedZoneCollider(
                    layerObject.transform,
                    objectElement,
                    layerName,
                    pixelsPerUnit,
                    offsetX,
                    offsetY,
                    obstacleLayer,
                    isCollisionBoundary);
            }
        }
    }

    private static void CreateGeneratedZoneCollider(
        Transform parent,
        XmlElement objectElement,
        string layerName,
        float pixelsPerUnit,
        float offsetX,
        float offsetY,
        int obstacleLayer,
        bool isCollisionBoundary)
    {
        string objectId = objectElement.GetAttribute("id");
        GameObject zoneObject = new GameObject($"{layerName}_Object_{objectId}");
        zoneObject.transform.SetParent(parent, false);

        float objectX = GetFloatAttribute(objectElement, "x", 0f) + offsetX;
        float objectY = GetFloatAttribute(objectElement, "y", 0f) + offsetY;
        zoneObject.transform.localPosition = new Vector3(objectX / pixelsPerUnit, -objectY / pixelsPerUnit, 0f);

        if (obstacleLayer >= 0)
        {
            zoneObject.layer = obstacleLayer;
        }

        XmlElement polygonElement = objectElement["polygon"];
        if (polygonElement != null)
        {
            Vector2[] points = ParseTmxPoints(polygonElement.GetAttribute("points"), pixelsPerUnit);
            if (points.Length >= 2)
            {
                if (isCollisionBoundary)
                {
                    EdgeCollider2D edge = zoneObject.AddComponent<EdgeCollider2D>();
                    edge.points = ClosePath(points);
                    edge.isTrigger = false;
                }
                else if (points.Length >= 3)
                {
                    PolygonCollider2D polygon = zoneObject.AddComponent<PolygonCollider2D>();
                    polygon.points = points;
                    polygon.isTrigger = false;
                }
            }

            return;
        }

        float width = GetFloatAttribute(objectElement, "width", 0f);
        float height = GetFloatAttribute(objectElement, "height", 0f);
        if (width <= 0f || height <= 0f)
        {
            return;
        }

        BoxCollider2D box = zoneObject.AddComponent<BoxCollider2D>();
        box.offset = new Vector2(width * 0.5f / pixelsPerUnit, -height * 0.5f / pixelsPerUnit);
        box.size = new Vector2(width / pixelsPerUnit, height / pixelsPerUnit);
        box.isTrigger = false;
    }

    private static Vector2[] ParseTmxPoints(string rawPoints, float pixelsPerUnit)
    {
        if (string.IsNullOrEmpty(rawPoints))
        {
            return new Vector2[0];
        }

        string[] rawPairs = rawPoints.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        List<Vector2> points = new List<Vector2>(rawPairs.Length);
        for (int i = 0; i < rawPairs.Length; i++)
        {
            string[] coordinates = rawPairs[i].Split(',');
            if (coordinates.Length != 2)
            {
                continue;
            }

            float x = ParseFloat(coordinates[0]);
            float y = ParseFloat(coordinates[1]);
            points.Add(new Vector2(x / pixelsPerUnit, -y / pixelsPerUnit));
        }

        return points.ToArray();
    }

    private static float GetFloatAttribute(XmlElement element, string attributeName, float fallback)
    {
        if (element == null || !element.HasAttribute(attributeName))
        {
            return fallback;
        }

        return ParseFloat(element.GetAttribute(attributeName));
    }

    private static float ParseFloat(string value)
    {
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result) ? result : 0f;
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;

        for (int i = 0; i < root.childCount; i++)
        {
            SetLayerRecursively(root.GetChild(i), layer);
        }
    }

    private static MapZoneBlockerBootstrapRunner EnsureRunner()
    {
        MapZoneBlockerBootstrapRunner runner = UnityEngine.Object.FindObjectOfType<MapZoneBlockerBootstrapRunner>();
        if (runner != null)
        {
            return runner;
        }

        GameObject runnerObject = new GameObject(RunnerName);
        UnityEngine.Object.DontDestroyOnLoad(runnerObject);
        return runnerObject.AddComponent<MapZoneBlockerBootstrapRunner>();
    }

    public sealed class MapZoneBlockerBootstrapRunner : MonoBehaviour
    {
        private Coroutine delayedConfigureCoroutine;

        public void RunDelayedConfigure()
        {
            if (delayedConfigureCoroutine != null)
            {
                StopCoroutine(delayedConfigureCoroutine);
            }

            delayedConfigureCoroutine = StartCoroutine(ConfigureAcrossFrames());
        }

        private IEnumerator ConfigureAcrossFrames()
        {
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                ConfigureZoneBlockers();
            }

            delayedConfigureCoroutine = null;
        }
    }
}
