using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public static class BLOX3DPolishBuilder
{
    private const string RootFolder = "Assets/_Project";
    private const string ScenesFolder = RootFolder + "/Scenes";
    private const string MaterialsFolder = RootFolder + "/Materials";
    private const string MainMenuScenePath = ScenesFolder + "/MainMenu.unity";
    private const string GameplayScenePath = ScenesFolder + "/Main.unity";

    private static readonly Vector2Int StartGridPosition = new Vector2Int(-3, -3);
    private static readonly Vector2Int GoalGridPosition = new Vector2Int(3, 3);

    [MenuItem("Tools/Upgrade BLOX3D Full Game")]
    public static void UpgradeBLOX3DFullGame()
    {
        PolishBLOX3D();
    }

    [MenuItem("Tools/Upgrade BLOX3D Levels")]
    public static void UpgradeBLOX3DLevels()
    {
        PolishBLOX3D();
    }

    [MenuItem("Tools/Validate BLOX3D Levels")]
    public static void ValidateBLOX3DLevels()
    {
        if (LevelDatabase.ValidateAll(out string report))
        {
            Debug.Log(report);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("BLOX3D Level Validation", report, "OK");
            }
        }
        else
        {
            Debug.LogError(report);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("BLOX3D Level Validation Failed", report, "OK");
            }
        }
    }

    [MenuItem("Tools/Reset BLOX3D Save Data")]
    public static void ResetBLOX3DSaveData()
    {
        if (EditorUtility.DisplayDialog("Reset BLOX3D Save Data", "This clears unlocked levels, best times, best moves and stars. Audio/language settings stay untouched.", "Reset", "Cancel"))
        {
            SaveManager.ResetProgress();
            Debug.Log("BLOX3D save progress reset.");
        }
    }

    [MenuItem("Tools/Build BLOX3D PC")]
    public static void BuildBLOX3DPC()
    {
        SetBuildSettings();

        string outputFolder = Path.GetFullPath("BLOX3D_PC");
        Directory.CreateDirectory(outputFolder);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = GetEnabledBuildScenePaths(),
            locationPathName = Path.Combine(outputFolder, "BLOX3D.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log("BLOX3D PC build completed: " + options.locationPathName);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("BLOX3D PC Build", "Build completed:\n" + options.locationPathName, "OK");
            }
        }
        else
        {
            Debug.LogError("BLOX3D PC build failed: " + report.summary.result);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("BLOX3D PC Build Failed", "Build failed: " + report.summary.result, "OK");
            }
        }
    }

    [MenuItem("Tools/Polish BLOX3D")]
    public static void PolishBLOX3D()
    {
        if (!ConfirmIfCurrentSceneIsDirty())
        {
            return;
        }

        EnsureProjectFolders();
        ApplyProjectQualityPolish();
        PolishMaterials materials = CreateMaterials();

        BuildMainMenuScene(materials);
        BuildGameplayScene(materials);
        SetBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(
                "BLOX3D Full Game Upgrade",
                "Main Menu, 60 validated levels, progression-locked Level Select, save/continue, hints, undo, mechanics, localization, AudioManager, quality settings and Build Settings are ready.\n\nStart from Assets/_Project/Scenes/MainMenu.unity.",
                "OK"
            );
        }
    }

    private static bool ConfirmIfCurrentSceneIsDirty()
    {
        if (Application.isBatchMode)
        {
            return true;
        }

        Scene activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.isDirty)
        {
            return true;
        }

        return EditorUtility.DisplayDialog(
            "Polish BLOX3D",
            "The current scene has unsaved changes. Save it first if you need those changes.\n\nContinue and rebuild BLOX3D scenes?",
            "Continue",
            "Cancel"
        );
    }

    private static void EnsureProjectFolders()
    {
        EnsureFolder("Assets", "_Project");
        EnsureFolder(RootFolder, "Scripts");
        EnsureFolder(RootFolder + "/Scripts", "Gameplay");
        EnsureFolder(RootFolder + "/Scripts", "Managers");
        EnsureFolder(RootFolder + "/Scripts", "UI");
        EnsureFolder(RootFolder + "/Scripts", "Audio");
        EnsureFolder(RootFolder + "/Scripts", "Effects");
        EnsureFolder(RootFolder + "/Scripts", "Editor");
        EnsureFolder(RootFolder, "Materials");
        EnsureFolder(RootFolder, "Prefabs");
        EnsureFolder(RootFolder, "Scenes");
        EnsureFolder(RootFolder, "Levels");
        EnsureFolder(RootFolder, "Audio");
        EnsureFolder(RootFolder, "Art");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static void ApplyProjectQualityPolish()
    {
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.pixelLightCount = 4;
        QualitySettings.lodBias = 1.4f;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowDistance = 45f;
        QualitySettings.softParticles = true;

        RenderPipelineAsset pipelineAsset = GraphicsSettings.currentRenderPipeline;
        if (pipelineAsset == null)
        {
            return;
        }

        SerializedObject serializedAsset = new SerializedObject(pipelineAsset);
        SetSerializedFloat(serializedAsset, "m_RenderScale", 1.25f);
        SetSerializedInt(serializedAsset, "m_MSAA", 4);
        SetSerializedBool(serializedAsset, "m_SoftShadowsSupported", true);
        SetSerializedInt(serializedAsset, "m_MainLightShadowmapResolution", 2048);
        SetSerializedInt(serializedAsset, "m_AdditionalLightsShadowmapResolution", 1024);
        SetSerializedInt(serializedAsset, "m_ShadowCascadeCount", 2);
        serializedAsset.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipelineAsset);
    }

    private static void SetSerializedFloat(SerializedObject serializedObject, string propertyName, float value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.floatValue = value;
        }
    }

    private static void SetSerializedInt(SerializedObject serializedObject, string propertyName, int value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.intValue = value;
        }
    }

    private static void SetSerializedBool(SerializedObject serializedObject, string propertyName, bool value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.boolValue = value;
        }
    }

    private static PolishMaterials CreateMaterials()
    {
        return new PolishMaterials
        {
            Tile = CreateOrUpdateMaterial("BLOX3D_PolishedTile", new Color(0.22f, 0.31f, 0.38f), 0.52f, Color.black),
            TileEdge = CreateOrUpdateMaterial("BLOX3D_TileEdge", new Color(0.08f, 0.12f, 0.17f), 0.35f, Color.black),
            Goal = CreateOrUpdateMaterial("BLOX3D_PolishedGoal", new Color(0.08f, 0.64f, 0.46f), 0.62f, new Color(0.05f, 0.45f, 0.28f)),
            GoalMark = CreateOrUpdateMaterial("BLOX3D_GoalPulse", new Color(0.54f, 1f, 0.72f), 0.75f, new Color(0.3f, 1f, 0.55f)),
            Player = CreateOrUpdateMaterial("BLOX3D_PolishedPlayer", new Color(0.96f, 0.76f, 0.22f), 0.58f, new Color(0.35f, 0.2f, 0.02f)),
            PlayerRim = CreateOrUpdateMaterial("BLOX3D_PlayerRim", new Color(1f, 0.92f, 0.45f), 0.75f, new Color(0.55f, 0.32f, 0.04f)),
            Void = CreateOrUpdateMaterial("BLOX3D_VoidPlane", new Color(0.035f, 0.045f, 0.06f), 0.15f, Color.black),
            Particle = CreateOrUpdateMaterial("BLOX3D_WinParticle", new Color(0.8f, 1f, 0.7f), 0.3f, new Color(0.45f, 1f, 0.45f)),
            Star = CreateOrUpdateMaterial("BLOX3D_BackgroundStars", new Color(0.48f, 0.72f, 1f), 0.2f, new Color(0.35f, 0.7f, 1f)),
            Grid = CreateOrUpdateMaterial("BLOX3D_BackgroundGrid", new Color(0.07f, 0.14f, 0.2f), 0.2f, new Color(0.02f, 0.12f, 0.18f)),
            Accent = CreateOrUpdateMaterial("BLOX3D_TileAccent", new Color(0.32f, 0.48f, 0.58f), 0.55f, new Color(0.01f, 0.05f, 0.07f)),
            BackdropDeep = CreateOrUpdateMaterial("BLOX3D_BackdropDeep", new Color(0.025f, 0.035f, 0.052f), 0.35f, new Color(0.005f, 0.01f, 0.018f)),
            BackdropGlow = CreateOrUpdateMaterial("BLOX3D_BackdropGlow", new Color(0.035f, 0.17f, 0.2f), 0.45f, new Color(0.03f, 0.18f, 0.22f)),
            Button = CreateOrUpdateMaterial("BLOX3D_Button", new Color(0.12f, 0.78f, 0.5f), 0.62f, new Color(0.02f, 0.32f, 0.18f)),
            HeavyButton = CreateOrUpdateMaterial("BLOX3D_HeavyButton", new Color(0.95f, 0.46f, 0.18f), 0.58f, new Color(0.38f, 0.12f, 0.02f)),
            Bridge = CreateOrUpdateMaterial("BLOX3D_Bridge", new Color(0.38f, 0.56f, 0.62f), 0.55f, new Color(0.03f, 0.14f, 0.16f)),
            BridgeClosed = CreateOrUpdateMaterial("BLOX3D_BridgeClosed", new Color(0.07f, 0.1f, 0.13f), 0.24f, new Color(0.01f, 0.04f, 0.05f)),
            Teleport = CreateOrUpdateMaterial("BLOX3D_Teleport", new Color(0.48f, 0.28f, 1f), 0.72f, new Color(0.38f, 0.18f, 1f)),
            Fragile = CreateOrUpdateMaterial("BLOX3D_Fragile", new Color(0.78f, 0.38f, 0.38f), 0.34f, new Color(0.24f, 0.04f, 0.03f)),
            ThemeTiles = new[]
            {
                CreateOrUpdateMaterial("BLOX3D_Theme01_SoftBlue", new Color(0.22f, 0.31f, 0.38f), 0.52f, Color.black),
                CreateOrUpdateMaterial("BLOX3D_Theme02_PurpleNeon", new Color(0.27f, 0.23f, 0.44f), 0.58f, new Color(0.08f, 0.04f, 0.18f)),
                CreateOrUpdateMaterial("BLOX3D_Theme03_WarmDesert", new Color(0.48f, 0.38f, 0.25f), 0.45f, new Color(0.12f, 0.06f, 0.02f)),
                CreateOrUpdateMaterial("BLOX3D_Theme04_CyberGrid", new Color(0.16f, 0.36f, 0.34f), 0.6f, new Color(0.02f, 0.16f, 0.15f)),
                CreateOrUpdateMaterial("BLOX3D_Theme05_DarkSpace", new Color(0.15f, 0.18f, 0.28f), 0.56f, new Color(0.02f, 0.03f, 0.09f)),
                CreateOrUpdateMaterial("BLOX3D_Theme06_Final", new Color(0.34f, 0.34f, 0.42f), 0.62f, new Color(0.12f, 0.12f, 0.18f))
            }
        };
    }

    private static Material CreateOrUpdateMaterial(string assetName, Color baseColor, float smoothness, Color emissionColor)
    {
        string path = MaterialsFolder + "/" + assetName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(FindLitShader());
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = baseColor;

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", baseColor);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", baseColor);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", smoothness);
        }

        if (material.HasProperty("_Glossiness"))
        {
            material.SetFloat("_Glossiness", smoothness);
        }

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emissionColor);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Shader FindLitShader()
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

    private static void BuildMainMenuScene(PolishMaterials materials)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupEnvironment();

        CreateAudioManager();
        SceneLoader sceneLoader = CreateSceneLoader();
        CreateMenuCamera();
        CreateMenuLights();
        CreateBackgroundVisuals(materials);
        CreateMenuShowcase(materials);
        CreateEventSystem();

        Canvas canvas = CreateCanvas("Main Menu Canvas");
        MainMenuUI mainMenuUI = canvas.gameObject.AddComponent<MainMenuUI>();

        CreateText("Title", canvas.transform, "BLOX3D", 96, TextAnchor.MiddleCenter, new Color(0.95f, 0.98f, 1f), new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(760f, 130f), true);
        CreateText("Subtitle", canvas.transform, "A clean 3D block puzzle", 26, TextAnchor.MiddleCenter, new Color(0.66f, 0.76f, 0.86f), new Vector2(0.5f, 0.73f), new Vector2(0.5f, 0.73f), Vector2.zero, new Vector2(620f, 60f), false);

        Button playButton = CreateButton("Play Button", canvas.transform, "PLAY", new Vector2(0.5f, 0.61f), new Vector2(360f, 54f), true);
        Button continueButton = CreateButton("Continue Button", canvas.transform, "CONTINUE", new Vector2(0.5f, 0.535f), new Vector2(360f, 50f), false);
        Button levelSelectButton = CreateButton("Level Select Button", canvas.transform, "LEVEL SELECT", new Vector2(0.5f, 0.46f), new Vector2(360f, 50f), false);
        Button howButton = CreateButton("How To Play Button", canvas.transform, "HOW TO PLAY", new Vector2(0.5f, 0.385f), new Vector2(360f, 50f), false);
        Button settingsButton = CreateButton("Settings Button", canvas.transform, "SETTINGS", new Vector2(0.5f, 0.31f), new Vector2(360f, 50f), false);
        Button quitButton = CreateButton("Quit Button", canvas.transform, "QUIT", new Vector2(0.5f, 0.235f), new Vector2(360f, 50f), false);

        PanelResult howPanel = CreateHowToPlayPanel(canvas.transform);
        SettingsPanelResult settingsPanel = CreateSettingsPanel(canvas.transform, "Main Menu Settings Panel");
        LevelSelectPanelResult levelSelectPanel = CreateLevelSelectPanel(canvas.transform);

        mainMenuUI.ConfigureFull(sceneLoader, playButton, continueButton, levelSelectButton, howButton, settingsButton, quitButton, howPanel.CloseButton, settingsPanel.CloseButton, levelSelectPanel.CloseButton, levelSelectPanel.LevelButtons, howPanel.Panel, settingsPanel.Panel, levelSelectPanel.Panel);
        howPanel.Panel.SetActive(false);
        settingsPanel.Panel.SetActive(false);
        levelSelectPanel.Panel.SetActive(false);

        EditorSceneManager.SaveScene(scene, MainMenuScenePath);
    }

    private static void BuildGameplayScene(PolishMaterials materials)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupEnvironment();

        CreateAudioManager();
        SceneLoader sceneLoader = CreateSceneLoader();

        GameObject levelsRoot = new GameObject("BLOX3D Levels");
        LevelDefinition[] levelDefinitions = BuildLevels(levelsRoot.transform, materials);
        CreateBackgroundVisuals(materials);
        LevelVisualFrameManager visualFrame = CreateVoidPlane(materials);

        GameObject gameManagerObject = new GameObject("GameManager");
        GameManager gameManager = gameManagerObject.AddComponent<GameManager>();

        GameObject player = CreatePlayer(materials.Player, materials.PlayerRim);
        BlockController blockController = player.GetComponent<BlockController>();
        blockController.Configure(gameManager, StartGridPosition, BlockController.BlockOrientation.Standing, 0.1f);
        gameManager.ConfigureLevels(levelDefinitions);

        CreateGameplayCamera(player.transform);
        CreateGameplayLights();
        SimpleWinEffect winEffect = CreateWinEffect(materials);
        CreateEventSystem();

        GameplayUIResult ui = CreateGameplayUI(sceneLoader, gameManager);
        gameManager.Configure(blockController, ui.GameUIManager, winEffect);
        gameManager.ConfigureVisualHint(CreateVisualHintIndicator(materials));
        gameManager.ConfigureLevelVisualFrame(visualFrame);

        Selection.activeGameObject = player;
        EditorSceneManager.SaveScene(scene, GameplayScenePath);
    }

    private static void SetBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true),
            new EditorBuildSettingsScene(GameplayScenePath, true)
        };
    }

    private static string[] GetEnabledBuildScenePaths()
    {
        List<string> scenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
            {
                scenes.Add(scene.path);
            }
        }

        return scenes.ToArray();
    }

    private static void SetupEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.26f, 0.29f, 0.34f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.035f, 0.045f, 0.06f);
        RenderSettings.fogDensity = 0.016f;
    }

    private static void CreateAudioManager()
    {
        GameObject audioObject = new GameObject("AudioManager");
        audioObject.AddComponent<AudioManager>();
    }

    private static SceneLoader CreateSceneLoader()
    {
        GameObject sceneLoaderObject = new GameObject("SceneLoader");
        return sceneLoaderObject.AddComponent<SceneLoader>();
    }

    private static void CreateEventSystem()
    {
        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
    }

    private static void CreateMenuCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.045f, 0.06f);
        camera.allowMSAA = true;
        camera.allowHDR = true;
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        ApplyCameraQuality(cameraObject);
        cameraObject.transform.position = new Vector3(4.4f, 5.4f, -6.6f);
        cameraObject.transform.LookAt(new Vector3(0.8f, 0.2f, 0.8f));
    }

    private static void ApplyCameraQuality(GameObject cameraObject)
    {
        System.Type cameraDataType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
        if (cameraDataType == null)
        {
            return;
        }

        Component cameraData = cameraObject.GetComponent(cameraDataType);
        if (cameraData == null)
        {
            cameraData = cameraObject.AddComponent(cameraDataType);
        }

        SetProperty(cameraData, "renderPostProcessing", true);
        SetProperty(cameraData, "antialiasing", "SubpixelMorphologicalAntiAliasing");
        SetProperty(cameraData, "antialiasingQuality", "High");
        SetProperty(cameraData, "dithering", true);
        SetProperty(cameraData, "stopNaN", true);
    }

    private static void SetProperty(Component component, string propertyName, object value)
    {
        System.Reflection.PropertyInfo property = component.GetType().GetProperty(propertyName);
        if (property == null || !property.CanWrite)
        {
            return;
        }

        if (property.PropertyType.IsEnum && value is string enumName)
        {
            try
            {
                object enumValue = System.Enum.Parse(property.PropertyType, enumName);
                property.SetValue(component, enumValue, null);
            }
            catch
            {
                return;
            }

            return;
        }

        property.SetValue(component, value, null);
    }

    private static void CreateGameplayCamera(Transform target)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";

        Camera camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.045f, 0.06f);
        camera.allowMSAA = true;
        camera.allowHDR = true;
        camera.orthographic = true;
        camera.orthographicSize = 5.8f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 120f;
        ApplyCameraQuality(cameraObject);

        Vector3 offset = new Vector3(5.8f, 6.8f, -7.4f);
        cameraObject.transform.position = target.position + offset;
        cameraObject.transform.LookAt(target.position + Vector3.up * 0.2f);

        CameraFollow follow = cameraObject.AddComponent<CameraFollow>();
        follow.Configure(target, offset);
        follow.ConfigureCameraLimits(
            LevelVisualFrameManager.RecommendedMinOrthographicSize,
            LevelVisualFrameManager.RecommendedMaxOrthographicSize,
            LevelVisualFrameManager.RecommendedMinPerspectiveDistance,
            LevelVisualFrameManager.RecommendedMaxPerspectiveDistance);
    }

    private static void CreateMenuLights()
    {
        CreateDirectionalLight("Key Light", 1.2f, new Vector3(52f, -35f, 0f));
        CreateDirectionalLight("Soft Fill Light", 0.35f, new Vector3(20f, 130f, 0f));
    }

    private static void CreateGameplayLights()
    {
        CreateDirectionalLight("Directional Light", 1.25f, new Vector3(48f, -38f, 0f));
        CreateDirectionalLight("Soft Rim Light", 0.35f, new Vector3(25f, 135f, 0f));
    }

    private static void CreateDirectionalLight(string name, float intensity, Vector3 eulerAngles)
    {
        GameObject lightObject = new GameObject(name);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.shadows = LightShadows.Soft;
        lightObject.transform.rotation = Quaternion.Euler(eulerAngles);
    }

    private static void CreateMenuShowcase(PolishMaterials materials)
    {
        GameObject root = new GameObject("Menu Showcase");
        root.transform.position = new Vector3(0.2f, -1.35f, 0.3f);

        CreateTile(new Vector2Int(-1, 0), TileType.Normal, root.transform, materials);
        CreateTile(new Vector2Int(0, 0), TileType.Normal, root.transform, materials);
        CreateTile(new Vector2Int(1, 0), TileType.Goal, root.transform, materials);

        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Cube);
        player.name = "Showcase Block";
        player.transform.SetParent(root.transform);
        player.transform.position = new Vector3(-0.5f, 1.1f, 0f);
        player.transform.localScale = new Vector3(1f, 2f, 1f);
        player.GetComponent<Renderer>().sharedMaterial = materials.Player;
        Object.DestroyImmediate(player.GetComponent<Collider>());
    }

    private static LevelDefinition[] BuildLevels(Transform parent, PolishMaterials materials)
    {
        LevelData[] levels = LevelDatabase.CreateLevels();
        List<LevelDefinition> definitions = new List<LevelDefinition>();

        for (int i = 0; i < levels.Length; i++)
        {
            LevelData level = levels[i];
            GameObject levelRoot = new GameObject("Level " + (level.LevelIndex + 1) + " - " + level.LevelName);
            levelRoot.transform.SetParent(parent);

            Dictionary<Vector2Int, SpecialTileData> specialByPosition = new Dictionary<Vector2Int, SpecialTileData>();
            foreach (SpecialTileData special in level.SpecialTiles)
            {
                specialByPosition[special.Position] = special;
            }

            foreach (Vector2Int position in level.TilePositions)
            {
                if (specialByPosition.TryGetValue(position, out SpecialTileData special))
                {
                    CreateTile(position, special.Type, levelRoot.transform, materials, level.ThemeIndex, special);
                }
                else
                {
                    TileType type = position == level.GoalPosition ? TileType.Goal : TileType.Normal;
                    CreateTile(position, type, levelRoot.transform, materials, level.ThemeIndex, null);
                }
            }

            LevelDefinition definition = levelRoot.AddComponent<LevelDefinition>();
            definition.Configure(level);
            levelRoot.SetActive(i == 0);
            definitions.Add(definition);
        }

        return definitions.ToArray();
    }

    private static LevelPlan[] CreateLevelPlans()
    {
        return new[]
        {
            new LevelPlan("First Steps", "RRUURRUU"),
            new LevelPlan("Sky Bend", "UURRUULLDDRR"),
            new LevelPlan("Final Climb", "UURRURDDLLURRUU")
        };
    }

    private static HashSet<Vector2Int> BuildTilePositionsFromSolution(LevelPlan plan, int levelIndex)
    {
        HashSet<Vector2Int> positions = new HashSet<Vector2Int>();
        BlockState state = new BlockState(StartGridPosition, BlockController.BlockOrientation.Standing);
        AddOccupiedPositions(positions, state);

        foreach (char step in plan.Solution)
        {
            state = StepState(state, step);
            AddOccupiedPositions(positions, state);
        }

        AddDecorativeTiles(positions, levelIndex);
        return positions;
    }

    private static void AddDecorativeTiles(HashSet<Vector2Int> positions, int levelIndex)
    {
        Vector2Int[] directions =
        {
            Vector2Int.right,
            Vector2Int.left,
            Vector2Int.up,
            Vector2Int.down
        };

        List<Vector2Int> basePositions = new List<Vector2Int>(positions);
        int added = 0;
        int maxExtras = 4 + levelIndex % 4;

        foreach (Vector2Int position in basePositions)
        {
            foreach (Vector2Int direction in directions)
            {
                Vector2Int candidate = position + direction;
                int hash = Mathf.Abs(candidate.x * 17 + candidate.y * 31 + levelIndex * 13);
                if (hash % 7 == 0 && !positions.Contains(candidate))
                {
                    positions.Add(candidate);
                    added++;
                }

                if (added >= maxExtras)
                {
                    return;
                }
            }
        }
    }

    private static void AddOccupiedPositions(HashSet<Vector2Int> positions, BlockState state)
    {
        if (state.Orientation == BlockController.BlockOrientation.Standing)
        {
            positions.Add(state.GridPosition);
            return;
        }

        if (state.Orientation == BlockController.BlockOrientation.LyingX)
        {
            positions.Add(state.GridPosition);
            positions.Add(state.GridPosition + Vector2Int.right);
            return;
        }

        positions.Add(state.GridPosition);
        positions.Add(state.GridPosition + Vector2Int.up);
    }

    private static BlockState SimulateFinalState(string solution)
    {
        BlockState state = new BlockState(StartGridPosition, BlockController.BlockOrientation.Standing);
        foreach (char step in solution)
        {
            state = StepState(state, step);
        }

        return state;
    }

    private static BlockState StepState(BlockState state, char step)
    {
        Vector2Int direction = StepToDirection(step);
        Vector2Int nextGridPosition = state.GridPosition;
        BlockController.BlockOrientation nextOrientation = state.Orientation;

        if (state.Orientation == BlockController.BlockOrientation.Standing)
        {
            if (direction.x > 0)
            {
                nextGridPosition += Vector2Int.right;
                nextOrientation = BlockController.BlockOrientation.LyingX;
            }
            else if (direction.x < 0)
            {
                nextGridPosition += Vector2Int.left * 2;
                nextOrientation = BlockController.BlockOrientation.LyingX;
            }
            else if (direction.y > 0)
            {
                nextGridPosition += Vector2Int.up;
                nextOrientation = BlockController.BlockOrientation.LyingZ;
            }
            else if (direction.y < 0)
            {
                nextGridPosition += Vector2Int.down * 2;
                nextOrientation = BlockController.BlockOrientation.LyingZ;
            }

            return new BlockState(nextGridPosition, nextOrientation);
        }

        if (state.Orientation == BlockController.BlockOrientation.LyingX)
        {
            if (direction.x > 0)
            {
                nextGridPosition += Vector2Int.right * 2;
                nextOrientation = BlockController.BlockOrientation.Standing;
            }
            else if (direction.x < 0)
            {
                nextGridPosition += Vector2Int.left;
                nextOrientation = BlockController.BlockOrientation.Standing;
            }
            else
            {
                nextGridPosition += direction;
            }

            return new BlockState(nextGridPosition, nextOrientation);
        }

        if (direction.y > 0)
        {
            nextGridPosition += Vector2Int.up * 2;
            nextOrientation = BlockController.BlockOrientation.Standing;
        }
        else if (direction.y < 0)
        {
            nextGridPosition += Vector2Int.down;
            nextOrientation = BlockController.BlockOrientation.Standing;
        }
        else
        {
            nextGridPosition += direction;
        }

        return new BlockState(nextGridPosition, nextOrientation);
    }

    private static Vector2Int StepToDirection(char step)
    {
        switch (step)
        {
            case 'R':
                return Vector2Int.right;
            case 'L':
                return Vector2Int.left;
            case 'U':
                return Vector2Int.up;
            default:
                return Vector2Int.down;
        }
    }

    private static string[] ConvertSolutionToStepNames(string solution)
    {
        string[] steps = new string[solution.Length];
        for (int i = 0; i < solution.Length; i++)
        {
            switch (solution[i])
            {
                case 'R':
                    steps[i] = "D / Right Arrow";
                    break;
                case 'L':
                    steps[i] = "A / Left Arrow";
                    break;
                case 'U':
                    steps[i] = "W / Up Arrow";
                    break;
                default:
                    steps[i] = "S / Down Arrow";
                    break;
            }
        }

        return steps;
    }

    private static void CreateBackgroundVisuals(PolishMaterials materials)
    {
        GameObject root = new GameObject("BLOX3D Atmosphere");
        CreateBackgroundStars(root.transform, materials);
    }

    private static void CreateBackdropPanels(Transform parent, PolishMaterials materials)
    {
        CreateBackdropPanel(parent, "Deep Backdrop", new Vector3(0f, 1.8f, 8.6f), new Vector3(24f, 10f, 0.06f), materials.BackdropDeep);
        CreateBackdropPanel(parent, "Lower Soft Glow", new Vector3(2.6f, -1.2f, 8.52f), new Vector3(9.5f, 3.2f, 0.05f), materials.BackdropGlow);
        CreateBackdropPanel(parent, "Upper Soft Glow", new Vector3(-4.2f, 3.6f, 8.5f), new Vector3(7f, 2.2f, 0.05f), materials.Grid);
    }

    private static void CreateBackdropPanel(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = name;
        panel.transform.SetParent(parent);
        panel.transform.position = position;
        panel.transform.localScale = scale;
        panel.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(panel.GetComponent<Collider>());
    }

    private static void CreateBackgroundGrid(Transform parent, PolishMaterials materials)
    {
        for (int i = -8; i <= 8; i++)
        {
            GameObject xLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            xLine.name = "Void Grid X";
            xLine.transform.SetParent(parent);
            xLine.transform.position = new Vector3(i, -2.75f, 0f);
            xLine.transform.localScale = new Vector3(0.025f, 0.025f, 18f);
            xLine.GetComponent<Renderer>().sharedMaterial = materials.Grid;
            Object.DestroyImmediate(xLine.GetComponent<Collider>());

            GameObject zLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            zLine.name = "Void Grid Z";
            zLine.transform.SetParent(parent);
            zLine.transform.position = new Vector3(0f, -2.74f, i);
            zLine.transform.localScale = new Vector3(18f, 0.025f, 0.025f);
            zLine.GetComponent<Renderer>().sharedMaterial = materials.Grid;
            Object.DestroyImmediate(zLine.GetComponent<Collider>());
        }
    }

    private static void CreateBackgroundStars(Transform parent, PolishMaterials materials)
    {
        for (int i = 0; i < 70; i++)
        {
            float angle = i * 137.5f * Mathf.Deg2Rad;
            float radius = 6f + (i % 11) * 0.65f;
            float height = -1.8f + (i % 9) * 0.38f;

            GameObject star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            star.name = "Soft Background Spark";
            star.transform.SetParent(parent);
            star.transform.position = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            float size = 0.035f + (i % 4) * 0.012f;
            star.transform.localScale = new Vector3(size, size, size);
            star.GetComponent<Renderer>().sharedMaterial = materials.Star;
            Object.DestroyImmediate(star.GetComponent<Collider>());
        }
    }

    private static void BuildLevel(Transform parent, PolishMaterials materials)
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

    private static GameObject CreateTile(Vector2Int gridPosition, TileType type, Transform parent, PolishMaterials materials)
    {
        return CreateTile(gridPosition, type, parent, materials, 0, null);
    }

    private static GameObject CreateTile(Vector2Int gridPosition, TileType type, Transform parent, PolishMaterials materials, int themeIndex, SpecialTileData special)
    {
        GameObject tileObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tileObject.name = type + " Tile " + gridPosition;
        tileObject.transform.SetParent(parent);
        tileObject.transform.position = new Vector3(gridPosition.x, 0f, gridPosition.y);
        tileObject.transform.localScale = new Vector3(0.94f, 0.2f, 0.94f);
        tileObject.GetComponent<Renderer>().sharedMaterial = GetMaterialForTile(type, materials, themeIndex);

        Tile tile = tileObject.AddComponent<Tile>();
        int groupId = special != null ? special.GroupId : 0;
        Vector2Int target = special != null ? special.TargetPosition : Vector2Int.zero;
        bool startsActive = type != TileType.Bridge;
        tile.Setup(type, gridPosition, groupId, target, startsActive);

        GameObject accent = GameObject.CreatePrimitive(PrimitiveType.Cube);
        accent.name = "Top Accent";
        accent.transform.SetParent(tileObject.transform);
        accent.transform.localPosition = new Vector3(0f, 0.56f, 0f);
        accent.transform.localScale = new Vector3(0.72f, 0.032f, 0.72f);
        accent.GetComponent<Renderer>().sharedMaterial = GetAccentMaterialForTile(type, materials);
        Object.DestroyImmediate(accent.GetComponent<Collider>());

        AddTileBevel(tileObject.transform, "North Bevel", new Vector3(0f, 0.54f, 0.49f), new Vector3(0.86f, 0.05f, 0.045f), materials.TileEdge);
        AddTileBevel(tileObject.transform, "South Bevel", new Vector3(0f, 0.54f, -0.49f), new Vector3(0.86f, 0.05f, 0.045f), materials.TileEdge);
        AddTileBevel(tileObject.transform, "East Bevel", new Vector3(0.49f, 0.54f, 0f), new Vector3(0.045f, 0.05f, 0.86f), materials.TileEdge);
        AddTileBevel(tileObject.transform, "West Bevel", new Vector3(-0.49f, 0.54f, 0f), new Vector3(0.045f, 0.05f, 0.86f), materials.TileEdge);

        GameObject underside = GameObject.CreatePrimitive(PrimitiveType.Cube);
        underside.name = "Floating Underside";
        underside.transform.SetParent(tileObject.transform);
        underside.transform.localPosition = new Vector3(0f, -1.05f, 0f);
        underside.transform.localScale = new Vector3(0.82f, 0.58f, 0.82f);
        underside.GetComponent<Renderer>().sharedMaterial = materials.TileEdge;
        Object.DestroyImmediate(underside.GetComponent<Collider>());

        if (type == TileType.Goal)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "Goal Pulse Marker";
            marker.transform.SetParent(tileObject.transform);
            marker.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            marker.transform.localScale = new Vector3(0.62f, 0.055f, 0.62f);
            marker.GetComponent<Renderer>().sharedMaterial = materials.GoalMark;
            marker.AddComponent<GoalPulseEffect>();
            Object.DestroyImmediate(marker.GetComponent<Collider>());
        }
        else if (type == TileType.Button || type == TileType.HeavyButton)
        {
            ButtonTile button = tileObject.AddComponent<ButtonTile>();
            button.Configure(groupId, type == TileType.HeavyButton);
        }
        else if (type == TileType.Bridge)
        {
            BridgeTile bridge = tileObject.AddComponent<BridgeTile>();
            bridge.Configure(groupId, false);
            tileObject.GetComponent<Renderer>().sharedMaterial = materials.BridgeClosed;
        }
        else if (type == TileType.Teleport)
        {
            TeleportTile teleport = tileObject.AddComponent<TeleportTile>();
            teleport.Configure(target, groupId);
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "Teleport Pulse Marker";
            marker.transform.SetParent(tileObject.transform);
            marker.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            marker.transform.localScale = new Vector3(0.52f, 0.05f, 0.52f);
            marker.GetComponent<Renderer>().sharedMaterial = materials.Teleport;
            marker.AddComponent<GoalPulseEffect>();
            Object.DestroyImmediate(marker.GetComponent<Collider>());
        }
        else if (type == TileType.Fragile)
        {
            FragileTile fragile = tileObject.AddComponent<FragileTile>();
            fragile.Configure(special == null || special.BreaksWhenStanding);
        }

        return tileObject;
    }

    private static Material GetMaterialForTile(TileType type, PolishMaterials materials, int themeIndex)
    {
        switch (type)
        {
            case TileType.Goal:
                return materials.Goal;
            case TileType.Button:
                return materials.Button;
            case TileType.HeavyButton:
                return materials.HeavyButton;
            case TileType.Bridge:
                return materials.Bridge;
            case TileType.Teleport:
                return materials.Teleport;
            case TileType.Fragile:
                return materials.Fragile;
            default:
                return materials.GetTileMaterial(themeIndex);
        }
    }

    private static Material GetAccentMaterialForTile(TileType type, PolishMaterials materials)
    {
        if (type == TileType.Goal)
        {
            return materials.GoalMark;
        }

        if (type == TileType.Teleport)
        {
            return materials.Teleport;
        }

        if (type == TileType.Fragile)
        {
            return materials.Fragile;
        }

        return materials.Accent;
    }

    private static void AddTileBevel(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject bevel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bevel.name = name;
        bevel.transform.SetParent(parent);
        bevel.transform.localPosition = localPosition;
        bevel.transform.localScale = localScale;
        bevel.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(bevel.GetComponent<Collider>());
    }

    private static LevelVisualFrameManager CreateVoidPlane(PolishMaterials materials)
    {
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plane.name = "Soft Void Plane";
        plane.transform.position = new Vector3(0f, -3.1f, 0f);
        plane.transform.localScale = new Vector3(LevelVisualFrameManager.MinimumSafeBackgroundSize, 0.2f, LevelVisualFrameManager.MinimumSafeBackgroundSize);
        plane.GetComponent<Renderer>().sharedMaterial = materials.Void;
        Object.DestroyImmediate(plane.GetComponent<Collider>());
        LevelVisualFrameManager visualFrame = plane.AddComponent<LevelVisualFrameManager>();
        visualFrame.Configure(plane.transform, materials.Grid);
        return visualFrame;
    }

    private static GameObject CreatePlayer(Material playerMaterial, Material playerRimMaterial)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Cube);
        player.name = "Player Block";
        player.transform.position = new Vector3(StartGridPosition.x, 1.1f, StartGridPosition.y);
        player.transform.rotation = Quaternion.identity;
        player.transform.localScale = new Vector3(1f, 2f, 1f);
        player.GetComponent<Renderer>().sharedMaterial = playerMaterial;
        player.AddComponent<BlockController>();
        player.AddComponent<PlayerFeedback>();

        AddPlayerDetail(player.transform, "Front Glow", new Vector3(0f, 0.18f, -0.506f), new Vector3(0.72f, 0.66f, 0.035f), playerRimMaterial);
        AddPlayerDetail(player.transform, "Right Glow", new Vector3(0.506f, -0.18f, 0f), new Vector3(0.035f, 0.66f, 0.72f), playerRimMaterial);
        AddPlayerDetail(player.transform, "Top Cap", new Vector3(0f, 0.506f, 0f), new Vector3(0.72f, 0.035f, 0.72f), playerRimMaterial);
        return player;
    }

    private static void AddPlayerDetail(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject detail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        detail.name = name;
        detail.transform.SetParent(parent);
        detail.transform.localPosition = localPosition;
        detail.transform.localScale = localScale;
        detail.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(detail.GetComponent<Collider>());
    }

    private static SimpleWinEffect CreateWinEffect(PolishMaterials materials)
    {
        GameObject effectObject = new GameObject("Win Effect");
        ParticleSystem particleSystem = effectObject.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particleSystem.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.7f;
        main.startLifetime = 0.75f;
        main.startSpeed = 2.1f;
        main.startSize = 0.12f;
        main.maxParticles = 80;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 44) });

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.7f, 1f, 0.65f), 0f),
                new GradientColorKey(new Color(0.25f, 0.9f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = effectObject.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = materials.Particle;

        return effectObject.AddComponent<SimpleWinEffect>();
    }

    private static VisualHintIndicator CreateVisualHintIndicator(PolishMaterials materials)
    {
        GameObject root = new GameObject("Visual Hint Indicator");
        VisualHintIndicator indicator = root.AddComponent<VisualHintIndicator>();

        GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shaft.name = "Arrow Shaft";
        shaft.transform.SetParent(root.transform);
        shaft.transform.localPosition = new Vector3(0f, 0f, 0.25f);
        shaft.transform.localScale = new Vector3(0.12f, 0.08f, 0.5f);
        shaft.GetComponent<Renderer>().sharedMaterial = materials.GoalMark;
        Object.DestroyImmediate(shaft.GetComponent<Collider>());

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Arrow Head";
        head.transform.SetParent(root.transform);
        head.transform.localPosition = new Vector3(0f, 0f, 0.62f);
        head.transform.localScale = new Vector3(0.34f, 0.09f, 0.24f);
        head.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
        head.GetComponent<Renderer>().sharedMaterial = materials.GoalMark;
        Object.DestroyImmediate(head.GetComponent<Collider>());

        root.SetActive(false);
        return indicator;
    }

    private static Canvas CreateCanvas(string name)
    {
        GameObject canvasObject = new GameObject(name);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static GameplayUIResult CreateGameplayUI(SceneLoader sceneLoader, GameManager gameManager)
    {
        Canvas canvas = CreateCanvas("Gameplay Canvas");
        GameUIManager gameUIManager = canvas.gameObject.AddComponent<GameUIManager>();
        PauseMenuUI pauseMenuUI = canvas.gameObject.AddComponent<PauseMenuUI>();

        GameObject movePanel = CreatePanel("Move Counter Panel", canvas.transform, new Color(0.04f, 0.055f, 0.075f, 0.82f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -24f), new Vector2(220f, 56f), new Vector2(0f, 1f));
        Text moveText = CreateText("Move Counter Text", movePanel.transform, "MOVES  0", 25, TextAnchor.MiddleCenter, new Color(0.9f, 0.96f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(198f, 42f), true);

        GameObject timerPanel = CreatePanel("Timer Panel", canvas.transform, new Color(0.04f, 0.055f, 0.075f, 0.82f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -24f), new Vector2(220f, 56f), new Vector2(1f, 1f));
        Text timerText = CreateText("Timer Text", timerPanel.transform, "TIME  00:00", 25, TextAnchor.MiddleCenter, new Color(0.9f, 0.96f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(198f, 42f), true);

        GameObject levelPanel = CreatePanel("Level Info Panel", canvas.transform, new Color(0.04f, 0.055f, 0.075f, 0.82f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -92f), new Vector2(300f, 70f), new Vector2(1f, 1f));
        Text levelInfoText = CreateText("Level Info Text", levelPanel.transform, "LEVEL 1 / 3\nFirst Steps", 20, TextAnchor.MiddleCenter, new Color(0.9f, 0.96f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(274f, 56f), true);

        GameObject hintPanel = CreatePanel("Hint Panel", canvas.transform, new Color(0.04f, 0.055f, 0.075f, 0.78f), new Vector2(1f, 0.58f), new Vector2(1f, 0.58f), new Vector2(-24f, -8f), new Vector2(306f, 208f), new Vector2(1f, 0.5f));
        Button hintButton = CreateButton("Hint Button", hintPanel.transform, "HINT", new Vector2(0.5f, 0.82f), new Vector2(210f, 40f), true, "hint");
        Text hintText = CreateText("Hint Text", hintPanel.transform, "Need a nudge?\nPress H or HINT to reveal one step.", 18, TextAnchor.UpperLeft, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(252f, 96f), false);

        GameObject undoPanel = CreatePanel("Undo Panel", canvas.transform, new Color(0.04f, 0.055f, 0.075f, 0.72f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 26f), new Vector2(168f, 38f), new Vector2(0f, 0f));
        Text undoText = CreateText("Undo Text", undoPanel.transform, "Z: UNDO", 18, TextAnchor.MiddleCenter, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(148f, 30f), false);

        GameObject tipsPanel = CreatePanel("Start Tips Panel", canvas.transform, new Color(0.035f, 0.05f, 0.065f, 0.94f), new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), new Vector2(0f, -12f), new Vector2(620f, 136f), new Vector2(0.5f, 0.5f));
        Text tipsTitle = CreateText("Tips Title", tipsPanel.transform, "QUICK TIPS", 22, TextAnchor.MiddleCenter, new Color(0.86f, 1f, 0.82f), new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(0f, 38f), new Vector2(500f, 32f), true);
        Text tipsBody = CreateText("Tips Body", tipsPanel.transform, "Move with WASD / Arrow Keys   |   Reach the glowing goal while standing upright\nPress H for next hint   |   R to restart   |   ESC to pause", 16, TextAnchor.MiddleCenter, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.48f), new Vector2(0f, 2f), new Vector2(560f, 54f), false);
        Button closeTipsButton = CreateButton("Close Tips Button", tipsPanel.transform, "GOT IT", new Vector2(0.5f, 0.18f), new Vector2(144f, 32f), false, "got_it");

        GameObject levelCompletePanel = CreatePanel("Level Complete Panel", canvas.transform, new Color(0.035f, 0.05f, 0.065f, 0.94f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(850f, 430f), new Vector2(0.5f, 0.5f));
        CanvasGroup levelCompleteGroup = levelCompletePanel.AddComponent<CanvasGroup>();
        Text levelCompleteTitle = CreateText("Level Complete Title", levelCompletePanel.transform, "LEVEL COMPLETE", 54, TextAnchor.MiddleCenter, new Color(0.78f, 1f, 0.76f), new Vector2(0.5f, 0.81f), new Vector2(0.5f, 0.81f), Vector2.zero, new Vector2(720f, 72f), true);
        Text finalMovesText = CreateText("Final Moves Text", levelCompletePanel.transform, "Moves: 0\nTime: 00:00", 23, TextAnchor.MiddleCenter, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.5f, 0.53f), new Vector2(0.5f, 0.53f), Vector2.zero, new Vector2(700f, 160f), false);
        Button nextLevelButton = CreateButton("Next Level Button", levelCompletePanel.transform, "NEXT LEVEL", new Vector2(0.2f, 0.18f), new Vector2(180f, 48f), true, "next_level");
        Button retryButton = CreateButton("Retry Level Button", levelCompletePanel.transform, "RESTART", new Vector2(0.4f, 0.18f), new Vector2(180f, 48f), false, "restart");
        Button completeLevelSelectButton = CreateButton("Complete Level Select Button", levelCompletePanel.transform, "LEVEL SELECT", new Vector2(0.6f, 0.18f), new Vector2(180f, 48f), false, "level_select_short");
        Button completeMainMenuButton = CreateButton("Complete Main Menu Button", levelCompletePanel.transform, "MAIN MENU", new Vector2(0.8f, 0.18f), new Vector2(180f, 48f), false, "main_menu");

        GameObject pauseOverlay = CreatePanel("Pause Overlay", canvas.transform, new Color(0f, 0f, 0f, 0.58f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        GameObject pausePanel = CreatePanel("Pause Menu Panel", pauseOverlay.transform, new Color(0.04f, 0.055f, 0.075f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 520f), new Vector2(0.5f, 0.5f));
        AddLocalizedText(CreateText("Pause Title", pausePanel.transform, "PAUSED", 56, TextAnchor.MiddleCenter, new Color(0.95f, 0.98f, 1f), new Vector2(0.5f, 0.83f), new Vector2(0.5f, 0.83f), Vector2.zero, new Vector2(440f, 72f), true), "pause");

        Button continueButton = CreateButton("Continue Button", pausePanel.transform, "CONTINUE", new Vector2(0.5f, 0.65f), new Vector2(340f, 52f), true, "continue");
        Button restartButton = CreateButton("Restart Level Button", pausePanel.transform, "RESTART LEVEL", new Vector2(0.5f, 0.53f), new Vector2(340f, 52f), false, "restart_level");
        Button mainMenuButton = CreateButton("Main Menu Button", pausePanel.transform, "MAIN MENU", new Vector2(0.5f, 0.41f), new Vector2(340f, 52f), false, "main_menu");
        Button settingsButton = CreateButton("Pause Settings Button", pausePanel.transform, "SETTINGS", new Vector2(0.5f, 0.29f), new Vector2(340f, 52f), false, "settings");
        Button quitButton = CreateButton("Quit Game Button", pausePanel.transform, "QUIT GAME", new Vector2(0.5f, 0.17f), new Vector2(340f, 52f), false, "quit_game");

        SettingsPanelResult settingsPanel = CreateSettingsPanel(pauseOverlay.transform, "Pause Settings Panel");

        gameUIManager.ConfigureFull(moveText, timerText, levelInfoText, hintText, undoText, hintButton, tipsPanel, tipsTitle, tipsBody, closeTipsButton, levelCompletePanel, levelCompleteTitle, finalMovesText, levelCompleteGroup, nextLevelButton, retryButton, completeLevelSelectButton, completeMainMenuButton);
        pauseMenuUI.Configure(gameManager, sceneLoader, continueButton, restartButton, mainMenuButton, settingsButton, quitButton, settingsPanel.CloseButton, pauseOverlay, settingsPanel.Panel);

        levelCompletePanel.SetActive(false);
        pauseOverlay.SetActive(false);
        settingsPanel.Panel.SetActive(false);

        return new GameplayUIResult { GameUIManager = gameUIManager };
    }

    private static PanelResult CreateHowToPlayPanel(Transform parent)
    {
        GameObject panel = CreatePanel("How To Play Panel", parent, new Color(0.035f, 0.05f, 0.065f, 0.96f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 430f), new Vector2(0.5f, 0.5f));
        AddLocalizedText(CreateText("How To Play Title", panel.transform, "HOW TO PLAY", 46, TextAnchor.MiddleCenter, new Color(0.95f, 0.98f, 1f), new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(600f, 70f), true), "how_to_play");
        AddLocalizedText(CreateText("How To Play Body", panel.transform, "Move: WASD / Arrow Keys\nHint: H\nRestart: R\nPause: ESC\nGoal: Reach the glowing target while standing upright", 26, TextAnchor.MiddleLeft, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.49f), Vector2.zero, new Vector2(590f, 210f), false), "how_body");
        Button closeButton = CreateButton("Close How To Play Button", panel.transform, "CLOSE", new Vector2(0.5f, 0.18f), new Vector2(280f, 52f), false, "close");
        return new PanelResult { Panel = panel, CloseButton = closeButton };
    }

    private static LevelSelectPanelResult CreateLevelSelectPanel(Transform parent)
    {
        GameObject panel = CreatePanel("Level Select Panel", parent, new Color(0.035f, 0.05f, 0.065f, 0.96f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 620f), new Vector2(0.5f, 0.5f));
        AddLocalizedText(CreateText("Level Select Title", panel.transform, "LEVEL SELECT", 46, TextAnchor.MiddleCenter, new Color(0.95f, 0.98f, 1f), new Vector2(0.5f, 0.9f), new Vector2(0.5f, 0.9f), Vector2.zero, new Vector2(700f, 70f), true), "level_select");

        GameObject viewport = CreatePanel("Level Select Viewport", panel.transform, new Color(0.02f, 0.03f, 0.04f, 0.35f), new Vector2(0.5f, 0.51f), new Vector2(0.5f, 0.51f), Vector2.zero, new Vector2(790f, 390f), new Vector2(0.5f, 0.5f));
        Mask mask = viewport.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        ScrollRect scrollRect = panel.AddComponent<ScrollRect>();
        scrollRect.viewport = viewport.GetComponent<RectTransform>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        GameObject content = new GameObject("Level Select Content");
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 1020f);
        scrollRect.content = contentRect;

        Button[] buttons = new Button[LevelDatabase.LevelCount];
        int columns = 5;
        Vector2 start = new Vector2(92f, -42f);
        Vector2 spacing = new Vector2(150f, 78f);
        for (int i = 0; i < buttons.Length; i++)
        {
            int row = i / columns;
            int column = i % columns;
            GameObject buttonObject = CreatePanel("Level " + (i + 1) + " Button", content.transform, i == 0 ? new Color(0.16f, 0.72f, 0.52f, 0.95f) : new Color(0.12f, 0.18f, 0.24f, 0.92f), new Vector2(0f, 1f), new Vector2(0f, 1f), start + new Vector2(column * spacing.x, -row * spacing.y), new Vector2(128f, 58f), new Vector2(0.5f, 0.5f));
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            buttonObject.AddComponent<ButtonSound>();
            CreateText("Label", buttonObject.transform, "LEVEL " + (i + 1), 18, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 50f), false);
            buttons[i] = button;
        }

        Button closeButton = CreateButton("Close Level Select Button", panel.transform, "CLOSE", new Vector2(0.5f, 0.09f), new Vector2(280f, 52f), false);
        return new LevelSelectPanelResult { Panel = panel, CloseButton = closeButton, LevelButtons = buttons };
    }

    private static SettingsPanelResult CreateSettingsPanel(Transform parent, string panelName)
    {
        GameObject panel = CreatePanel(panelName, parent, new Color(0.035f, 0.05f, 0.065f, 0.97f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 520f), new Vector2(0.5f, 0.5f));
        SettingsUI settingsUI = panel.AddComponent<SettingsUI>();

        AddLocalizedText(CreateText("Settings Title", panel.transform, "SETTINGS", 46, TextAnchor.MiddleCenter, new Color(0.95f, 0.98f, 1f), new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(560f, 70f), true), "settings");
        AddLocalizedText(CreateText("Music Label", panel.transform, "MUSIC", 24, TextAnchor.MiddleLeft, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.28f, 0.62f), new Vector2(0.28f, 0.62f), Vector2.zero, new Vector2(160f, 40f), false), "music_volume");
        Text musicValue = CreateText("Music Value", panel.transform, "55%", 22, TextAnchor.MiddleRight, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.77f, 0.62f), new Vector2(0.77f, 0.62f), Vector2.zero, new Vector2(90f, 40f), false);
        Slider musicSlider = CreateSlider("Music Slider", panel.transform, new Vector2(0.5f, 0.55f), new Vector2(440f, 34f), 0.55f);

        AddLocalizedText(CreateText("SFX Label", panel.transform, "SFX", 24, TextAnchor.MiddleLeft, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.28f, 0.43f), new Vector2(0.28f, 0.43f), Vector2.zero, new Vector2(160f, 40f), false), "sfx_volume");
        Text sfxValue = CreateText("SFX Value", panel.transform, "85%", 22, TextAnchor.MiddleRight, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.77f, 0.43f), new Vector2(0.77f, 0.43f), Vector2.zero, new Vector2(90f, 40f), false);
        Slider sfxSlider = CreateSlider("SFX Slider", panel.transform, new Vector2(0.5f, 0.36f), new Vector2(440f, 34f), 0.85f);

        Toggle musicMuteToggle = CreateToggle("Music Mute Toggle", panel.transform, "MUTE MUSIC", new Vector2(0.39f, 0.25f), new Vector2(240f, 42f));
        Toggle sfxMuteToggle = CreateToggle("SFX Mute Toggle", panel.transform, "MUTE SFX", new Vector2(0.64f, 0.25f), new Vector2(220f, 42f));
        AddLocalizedText(CreateText("Language Label", panel.transform, "LANGUAGE", 24, TextAnchor.MiddleLeft, new Color(0.78f, 0.86f, 0.94f), new Vector2(0.28f, 0.16f), new Vector2(0.28f, 0.16f), Vector2.zero, new Vector2(170f, 40f), false), "language");
        Button englishButton = CreateButton("English Language Button", panel.transform, "ENGLISH", new Vector2(0.52f, 0.16f), new Vector2(170f, 42f), false, "english");
        Button turkishButton = CreateButton("Turkish Language Button", panel.transform, "TÜRKÇE", new Vector2(0.72f, 0.16f), new Vector2(170f, 42f), false, "turkish");
        Button closeButton = CreateButton("Close Settings Button", panel.transform, "CLOSE", new Vector2(0.5f, 0.07f), new Vector2(280f, 52f), false, "close");

        settingsUI.ConfigureFull(musicSlider, sfxSlider, musicMuteToggle, sfxMuteToggle, musicValue, sfxValue, englishButton, turkishButton);
        return new SettingsPanelResult { Panel = panel, CloseButton = closeButton };
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 pivot)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);

        RectTransform rectTransform = panel.AddComponent<RectTransform>();
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;

        Image image = panel.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = color.a > 0.01f;

        return panel;
    }

    private static Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta, bool shadow)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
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

        if (shadow)
        {
            Shadow textShadow = textObject.AddComponent<Shadow>();
            textShadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            textShadow.effectDistance = new Vector2(2f, -2f);
        }

        return text;
    }

    private static void AddLocalizedText(Text text, string localizationKey)
    {
        if (text != null)
        {
            text.gameObject.AddComponent<LocalizedText>().Configure(localizationKey);
        }
    }

    private static Button CreateButton(string name, Transform parent, string label, Vector2 anchor, Vector2 size, bool primary)
    {
        return CreateButton(name, parent, label, anchor, size, primary, null);
    }

    private static Button CreateButton(string name, Transform parent, string label, Vector2 anchor, Vector2 size, bool primary, string localizationKey)
    {
        GameObject buttonObject = CreatePanel(name, parent, primary ? new Color(0.16f, 0.72f, 0.52f, 0.95f) : new Color(0.12f, 0.18f, 0.24f, 0.92f), anchor, anchor, Vector2.zero, size, new Vector2(0.5f, 0.5f));
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        buttonObject.AddComponent<ButtonSound>();

        ColorBlock colors = button.colors;
        colors.normalColor = primary ? new Color(0.16f, 0.72f, 0.52f, 0.95f) : new Color(0.12f, 0.18f, 0.24f, 0.92f);
        colors.highlightedColor = primary ? new Color(0.22f, 0.86f, 0.64f, 1f) : new Color(0.18f, 0.26f, 0.34f, 1f);
        colors.pressedColor = new Color(0.08f, 0.12f, 0.16f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        Text labelText = CreateText("Label", buttonObject.transform, label, 24, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, false);
        if (!string.IsNullOrEmpty(localizationKey))
        {
            labelText.gameObject.AddComponent<LocalizedText>().Configure(localizationKey);
        }

        return button;
    }

    private static Slider CreateSlider(string name, Transform parent, Vector2 anchor, Vector2 size, float value)
    {
        GameObject sliderObject = new GameObject(name);
        sliderObject.transform.SetParent(parent, false);
        RectTransform sliderRect = sliderObject.AddComponent<RectTransform>();
        sliderRect.anchorMin = anchor;
        sliderRect.anchorMax = anchor;
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = Vector2.zero;
        sliderRect.sizeDelta = size;

        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = value;

        GameObject background = CreatePanel("Background", sliderObject.transform, new Color(0.1f, 0.15f, 0.2f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        GameObject fillArea = CreatePanel("Fill Area", sliderObject.transform, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, 0f), new Vector2(0.5f, 0.5f));
        GameObject fill = CreatePanel("Fill", fillArea.transform, new Color(0.16f, 0.72f, 0.52f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        GameObject handle = CreatePanel("Handle", sliderObject.transform, new Color(0.9f, 0.96f, 1f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(24f, 38f), new Vector2(0.5f, 0.5f));

        slider.targetGraphic = handle.GetComponent<Image>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();

        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.offsetMin = new Vector2(0f, 8f);
        backgroundRect.offsetMax = new Vector2(0f, -8f);

        return slider;
    }

    private static Toggle CreateToggle(string name, Transform parent, string label, Vector2 anchor, Vector2 size)
    {
        GameObject toggleObject = new GameObject(name);
        toggleObject.transform.SetParent(parent, false);
        RectTransform toggleRect = toggleObject.AddComponent<RectTransform>();
        toggleRect.anchorMin = anchor;
        toggleRect.anchorMax = anchor;
        toggleRect.pivot = new Vector2(0.5f, 0.5f);
        toggleRect.sizeDelta = size;

        Toggle toggle = toggleObject.AddComponent<Toggle>();
        GameObject box = CreatePanel("Box", toggleObject.transform, new Color(0.1f, 0.15f, 0.2f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(34f, 34f), new Vector2(0f, 0.5f));
        GameObject check = CreatePanel("Checkmark", box.transform, new Color(0.16f, 0.72f, 0.52f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f), new Vector2(0.5f, 0.5f));
        Text labelText = CreateText("Label", toggleObject.transform, label, 22, TextAnchor.MiddleLeft, new Color(0.78f, 0.86f, 0.94f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f, 0f), new Vector2(150f, 40f), false);
        if (label == "MUTE MUSIC")
        {
            labelText.gameObject.AddComponent<LocalizedText>().Configure("mute_music");
        }
        else if (label == "MUTE SFX")
        {
            labelText.gameObject.AddComponent<LocalizedText>().Configure("mute_sfx");
        }

        toggle.targetGraphic = box.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.isOn = false;
        return toggle;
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

    private sealed class PolishMaterials
    {
        public Material Tile;
        public Material TileEdge;
        public Material Goal;
        public Material GoalMark;
        public Material Player;
        public Material PlayerRim;
        public Material Void;
        public Material Particle;
        public Material Star;
        public Material Grid;
        public Material Accent;
        public Material BackdropDeep;
        public Material BackdropGlow;
        public Material Button;
        public Material HeavyButton;
        public Material Bridge;
        public Material BridgeClosed;
        public Material Teleport;
        public Material Fragile;
        public Material[] ThemeTiles;

        public Material GetTileMaterial(int themeIndex)
        {
            if (ThemeTiles == null || ThemeTiles.Length == 0)
            {
                return Tile;
            }

            return ThemeTiles[Mathf.Clamp(themeIndex, 0, ThemeTiles.Length - 1)];
        }
    }

    private sealed class PanelResult
    {
        public GameObject Panel;
        public Button CloseButton;
    }

    private sealed class SettingsPanelResult
    {
        public GameObject Panel;
        public Button CloseButton;
    }

    private sealed class LevelSelectPanelResult
    {
        public GameObject Panel;
        public Button CloseButton;
        public Button[] LevelButtons;
    }

    private sealed class GameplayUIResult
    {
        public GameUIManager GameUIManager;
    }

    private sealed class LevelPlan
    {
        public string Name;
        public string Solution;

        public LevelPlan(string name, string solution)
        {
            Name = name;
            Solution = solution;
        }
    }

    private struct BlockState
    {
        public Vector2Int GridPosition;
        public BlockController.BlockOrientation Orientation;

        public BlockState(Vector2Int gridPosition, BlockController.BlockOrientation orientation)
        {
            GridPosition = gridPosition;
            Orientation = orientation;
        }
    }
}
