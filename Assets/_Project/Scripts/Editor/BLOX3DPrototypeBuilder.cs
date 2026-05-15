using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BLOX3DPrototypeBuilder
{
    private const string RootFolder = "Assets/_Project";
    private const string ScriptsFolder = RootFolder + "/Scripts";
    private const string MaterialsFolder = RootFolder + "/Materials";
    private const string ScenesFolder = RootFolder + "/Scenes";
    private const string ScenePath = ScenesFolder + "/Main.unity";

    private static readonly Vector2Int StartGridPosition = new Vector2Int(-3, -3);
    private static readonly Vector2Int GoalGridPosition = new Vector2Int(3, 3);

    [MenuItem("Tools/Build BLOX3D Prototype")]
    public static void BuildPrototype()
    {
        EnsureProjectFolders();

        Scene activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.isDirty)
        {
            bool shouldContinue = EditorUtility.DisplayDialog(
                "Build BLOX3D Prototype",
                "A new prototype scene will be created. Save your current scene first if you need it.",
                "Continue",
                "Cancel"
            );

            if (!shouldContinue)
            {
                return;
            }
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        PrototypeMaterials materials = CreatePrototypeMaterials();
        SetupEnvironment();

        GameObject levelRoot = new GameObject("BLOX3D Level");
        BuildLevel(levelRoot.transform, materials);

        GameObject gameManagerObject = new GameObject("GameManager");
        GameManager gameManager = gameManagerObject.AddComponent<GameManager>();

        GameObject player = CreatePlayer(materials.Player);
        BlockController blockController = player.GetComponent<BlockController>();
        blockController.Configure(gameManager, StartGridPosition, BlockController.BlockOrientation.Standing, 0.1f);

        CreateOrConfigureCamera(player.transform);
        CreateOrConfigureDirectionalLight();

        CreateCanvas(out Text moveCounterText, out Text levelCompleteText);
        gameManager.Configure(blockController, moveCounterText, levelCompleteText);

        Selection.activeGameObject = player;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "BLOX3D Prototype Ready",
            "Prototype scene saved to:\n" + ScenePath + "\n\nPress Play and use WASD or arrow keys.",
            "OK"
        );
    }

    private static void EnsureProjectFolders()
    {
        EnsureFolder("Assets", "_Project");
        EnsureFolder(RootFolder, "Scripts");
        EnsureFolder(ScriptsFolder, "Editor");
        EnsureFolder(RootFolder, "Materials");
        EnsureFolder(RootFolder, "Prefabs");
        EnsureFolder(RootFolder, "Scenes");
        EnsureFolder(RootFolder, "Levels");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static PrototypeMaterials CreatePrototypeMaterials()
    {
        PrototypeMaterials materials = new PrototypeMaterials
        {
            Tile = CreateOrUpdateMaterial(MaterialsFolder + "/BLOX3D_NormalTile.mat", new Color(0.24f, 0.34f, 0.43f), 0.35f),
            Goal = CreateOrUpdateMaterial(MaterialsFolder + "/BLOX3D_GoalTile.mat", new Color(0.13f, 0.78f, 0.55f), 0.45f),
            GoalMark = CreateOrUpdateMaterial(MaterialsFolder + "/BLOX3D_GoalMark.mat", new Color(0.78f, 1f, 0.82f), 0.6f),
            Player = CreateOrUpdateMaterial(MaterialsFolder + "/BLOX3D_PlayerBlock.mat", new Color(0.93f, 0.77f, 0.25f), 0.4f),
            Underside = CreateOrUpdateMaterial(MaterialsFolder + "/BLOX3D_TileUnderside.mat", new Color(0.09f, 0.13f, 0.18f), 0.2f)
        };

        return materials;
    }

    private static Material CreateOrUpdateMaterial(string path, Color color, float smoothness)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(FindDefaultShader());
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Glossiness"))
        {
            material.SetFloat("_Glossiness", smoothness);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", smoothness);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Shader FindDefaultShader()
    {
        Shader shader = null;

        if (GraphicsSettings.currentRenderPipeline != null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            shader = Shader.Find("Diffuse");
        }

        return shader;
    }

    private static void SetupEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.32f, 0.35f, 0.4f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.055f, 0.06f, 0.075f);
        RenderSettings.fogDensity = 0.018f;
    }

    private static void BuildLevel(Transform parent, PrototypeMaterials materials)
    {
        HashSet<Vector2Int> tilePositions = new HashSet<Vector2Int>
        {
            new Vector2Int(-3, -3), new Vector2Int(-2, -3), new Vector2Int(-1, -3), new Vector2Int(0, -3),
            new Vector2Int(-3, -2), new Vector2Int(-2, -2), new Vector2Int(0, -2),
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(2, -1),
            new Vector2Int(-2, 0), new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0),
            new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(3, 1),
            new Vector2Int(2, 2), new Vector2Int(3, 2),
            new Vector2Int(2, 3), new Vector2Int(3, 3)
        };

        foreach (Vector2Int position in tilePositions)
        {
            TileType type = position == GoalGridPosition ? TileType.Goal : TileType.Normal;
            CreateTile(position, type, parent, materials);
        }
    }

    private static GameObject CreateTile(Vector2Int gridPosition, TileType type, Transform parent, PrototypeMaterials materials)
    {
        GameObject tileObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tileObject.name = type + " Tile " + gridPosition;
        tileObject.transform.SetParent(parent);
        tileObject.transform.position = new Vector3(gridPosition.x, 0f, gridPosition.y);
        tileObject.transform.localScale = new Vector3(0.94f, 0.2f, 0.94f);

        Renderer renderer = tileObject.GetComponent<Renderer>();
        renderer.sharedMaterial = type == TileType.Goal ? materials.Goal : materials.Tile;

        Tile tile = tileObject.AddComponent<Tile>();
        tile.Setup(type, gridPosition);

        GameObject underside = GameObject.CreatePrimitive(PrimitiveType.Cube);
        underside.name = "Underside";
        underside.transform.SetParent(tileObject.transform);
        underside.transform.localPosition = new Vector3(0f, -0.85f, 0f);
        underside.transform.localRotation = Quaternion.identity;
        underside.transform.localScale = new Vector3(0.86f, 0.45f, 0.86f);
        underside.GetComponent<Renderer>().sharedMaterial = materials.Underside;
        Object.DestroyImmediate(underside.GetComponent<Collider>());

        if (type == TileType.Goal)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "Goal Marker";
            marker.transform.SetParent(tileObject.transform);
            marker.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            marker.transform.localRotation = Quaternion.identity;
            marker.transform.localScale = new Vector3(0.62f, 0.05f, 0.62f);
            marker.GetComponent<Renderer>().sharedMaterial = materials.GoalMark;
            Object.DestroyImmediate(marker.GetComponent<Collider>());
        }

        return tileObject;
    }

    private static GameObject CreatePlayer(Material playerMaterial)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Cube);
        player.name = "Player Block";
        player.transform.position = new Vector3(StartGridPosition.x, 1.1f, StartGridPosition.y);
        player.transform.rotation = Quaternion.identity;
        player.transform.localScale = new Vector3(1f, 2f, 1f);
        player.GetComponent<Renderer>().sharedMaterial = playerMaterial;
        player.AddComponent<BlockController>();

        return player;
    }

    private static Camera CreateOrConfigureCamera(Transform target)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.055f, 0.06f, 0.075f);
        camera.orthographic = true;
        camera.orthographicSize = 5.7f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;

        Vector3 offset = new Vector3(5.5f, 6.5f, -7f);
        cameraObject.transform.position = target.position + offset;
        cameraObject.transform.LookAt(target.position);

        CameraFollow follow = cameraObject.AddComponent<CameraFollow>();
        follow.Configure(target, offset);

        return camera;
    }

    private static Light CreateOrConfigureDirectionalLight()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        lightObject.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        return light;
    }

    private static void CreateCanvas(out Text moveCounterText, out Text levelCompleteText)
    {
        GameObject canvasObject = new GameObject("Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        moveCounterText = CreateText(
            "Move Counter Text",
            canvasObject.transform,
            "MOVES: 0",
            34,
            TextAnchor.UpperLeft,
            new Color(0.92f, 0.95f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(34f, -28f),
            new Vector2(380f, 70f)
        );

        levelCompleteText = CreateText(
            "Level Complete Text",
            canvasObject.transform,
            "LEVEL COMPLETE",
            76,
            TextAnchor.MiddleCenter,
            new Color(0.82f, 1f, 0.78f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(980f, 150f)
        );

        levelCompleteText.gameObject.SetActive(false);
    }

    private static Text CreateText(
        string name,
        Transform parent,
        string value,
        int fontSize,
        TextAnchor alignment,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = anchorMin;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;

        Text text = textObject.AddComponent<Text>();
        text.text = value;
        text.font = GetDefaultFont();
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;

        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        shadow.effectDistance = new Vector2(2f, -2f);

        return text;
    }

    private static Font GetDefaultFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        return font;
    }

    private sealed class PrototypeMaterials
    {
        public Material Tile;
        public Material Goal;
        public Material GoalMark;
        public Material Player;
        public Material Underside;
    }
}
