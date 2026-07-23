using System;
using System.Collections.Generic;
using System.IO;
using NumberDrop.Config;
using NumberDrop.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NumberDrop.Editor
{
    public static class NumberDropProjectSetup
    {
        public const string ConfigFolder = "Assets/_NumberDrop/Config/Default";
        public const string GameConfigPath = ConfigFolder + "/GameConfig.asset";
        public const string BootScenePath = "Assets/_NumberDrop/Scenes/Boot.unity";
        public const string GameScenePath = "Assets/_NumberDrop/Scenes/Game.unity";
        public const string TilePrefabPath = "Assets/_NumberDrop/Prefabs/TileView.prefab";
        public const string RoundedSpritePath = "Assets/_NumberDrop/Art/Generated/RoundedPanel.png";

        [MenuItem("Tools/Number Drop/Build or Repair Project")]
        public static void BuildAll()
        {
            List<string> report = new List<string>();
            EnsureFolders(report);
            EnsureTmpResources(report);
            GameConfig gameConfig = CreateDefaultConfigInternal(report);
            Sprite rounded = EnsureRoundedSprite(report);
            TileView tilePrefab = BuildTilePrefab(rounded, report);
            BuildBootScene(gameConfig, report);
            BuildGameScene(gameConfig, tilePrefab, rounded, report);
            ConfigureBuildSettings(report);
            ConfigurePlayerSettings(report);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            string message = "Number Drop setup completed.\n\n" + string.Join("\n", report.ToArray());
            Debug.Log(message);
            if (!UnityEngine.Application.isBatchMode) EditorUtility.DisplayDialog("Number Drop", message, "OK");
        }

        [MenuItem("Tools/Number Drop/Create Default Config")]
        public static void CreateDefaultConfig()
        {
            List<string> report = new List<string>();
            EnsureFolders(report);
            Selection.activeObject = CreateDefaultConfigInternal(report);
            AssetDatabase.SaveAssets();
            Debug.Log("Number Drop config completed.\n" + string.Join("\n", report.ToArray()));
        }

        public static void ImportTmpResourcesBatch()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0)
            {
                EditorApplication.Exit(0);
                return;
            }

            AssetDatabase.importPackageCompleted += packageName =>
            {
                if (!packageName.Contains("TMP Essential Resources")) return;
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                EditorApplication.Exit(0);
            };
            AssetDatabase.importPackageFailed += (packageName, error) =>
            {
                Debug.LogError("TMP resource import failed: " + packageName + ": " + error);
                EditorApplication.Exit(1);
            };
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        [MenuItem("Tools/Number Drop/Open Documentation")]
        public static void OpenDocumentation()
        {
            UnityEngine.Object documentation = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
                "Assets/_NumberDrop/Documentation/PRESENTATION.md");
            if (documentation == null)
                documentation = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/_NumberDrop/Documentation/ARCHITECTURE.md");
            if (documentation != null) AssetDatabase.OpenAsset(documentation);
            else Debug.LogError("Number Drop documentation was not found.");
        }

        private static void EnsureFolders(List<string> report)
        {
            EnsureAssetFolder("Assets/_NumberDrop/Config/Default", report);
            EnsureAssetFolder("Assets/_NumberDrop/Scenes", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Screenshots", report);
            EnsureAssetFolder("Assets/_NumberDrop/Prefabs", report);
            EnsureAssetFolder("Assets/_NumberDrop/Art/Generated", report);
        }

        private static void EnsureTmpResources(List<string> report)
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return;
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            report.Add("Imported TMP Essential Resources.");
        }

        private static GameConfig CreateDefaultConfigInternal(List<string> report)
        {
            BoardConfig board = GetOrCreate<BoardConfig>(ConfigFolder + "/BoardConfig.asset", value => value.ApplyDefaults(), report);
            GeneratorConfig generator = GetOrCreate<GeneratorConfig>(ConfigFolder + "/GeneratorConfig.asset", value => value.ApplyDefaults(), report);
            ScoringConfig scoring = GetOrCreate<ScoringConfig>(ConfigFolder + "/ScoringConfig.asset", value => value.ApplyDefaults(), report);
            AnimationConfig animation = GetOrCreate<AnimationConfig>(ConfigFolder + "/AnimationConfig.asset", value => value.ApplyDefaults(), report);
            VisualTheme visual = GetOrCreate<VisualTheme>(ConfigFolder + "/VisualTheme.asset", value => value.ApplyDefaults(), report);
            AudioConfig audio = GetOrCreate<AudioConfig>(ConfigFolder + "/AudioConfig.asset", value => value.ApplyDefaults(), report);
            MobileConfig mobile = GetOrCreate<MobileConfig>(ConfigFolder + "/MobileConfig.asset", value => value.ApplyDefaults(), report);
            GameConfig root = GetOrCreate<GameConfig>(GameConfigPath, null, report);
            root.SetReferencesIfMissing(board, generator, scoring, animation, visual, audio, mobile);
            EditorUtility.SetDirty(root);
            report.Add("Verified GameConfig child references.");
            return root;
        }

        private static T GetOrCreate<T>(string path, Action<T> initialize, List<string> report) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) { report.Add("Kept existing " + path + "."); return asset; }
            asset = ScriptableObject.CreateInstance<T>();
            if (initialize != null) initialize(asset);
            AssetDatabase.CreateAsset(asset, path);
            EditorUtility.SetDirty(asset);
            report.Add("Created " + path + ".");
            return asset;
        }

        private static Sprite EnsureRoundedSprite(List<string> report)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
            if (sprite != null) return sprite;
            Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color32 clear = new Color32(255, 255, 255, 0);
            Color32 white = new Color32(255, 255, 255, 255);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float cx = x < 8 ? 7.5f : (x > 23 ? 23.5f : x);
                    float cy = y < 8 ? 7.5f : (y > 23 ? 23.5f : y);
                    float dx = x - cx;
                    float dy = y - cy;
                    texture.SetPixel(x, y, dx * dx + dy * dy <= 64f ? white : clear);
                }
            }
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(RoundedSpritePath), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(RoundedSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RoundedSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.spriteBorder = new Vector4(8f, 8f, 8f, 8f);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            report.Add("Created provisional rounded nine-slice sprite.");
            return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
        }

        private static TileView BuildTilePrefab(Sprite rounded, List<string> report)
        {
            GameObject root;
            bool existed = AssetDatabase.LoadAssetAtPath<GameObject>(TilePrefabPath) != null;
            root = existed ? PrefabUtility.LoadPrefabContents(TilePrefabPath) : new GameObject("TileView", typeof(RectTransform));
            RectTransform rect = EnsureSingleComponent<RectTransform>(root, report);
            rect.sizeDelta = new Vector2(69f, 48.5f);
            Image image = EnsureSingleComponent<Image>(root, report);
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            CanvasGroup group = EnsureSingleComponent<CanvasGroup>(root, report);
            GameObject labelObject = EnsureChild(root, "ValueLabel", true, report);
            StretchToParent(labelObject.GetComponent<RectTransform>());
            TMP_Text label = EnsureText(labelObject, "2", 26f, TextAlignmentOptions.Center, Color.white);
            TileView tile = EnsureSingleComponent<TileView>(root, report);
            tile.Configure(rect, image, label, group);
            PrefabUtility.SaveAsPrefabAsset(root, TilePrefabPath);
            if (existed) PrefabUtility.UnloadPrefabContents(root); else UnityEngine.Object.DestroyImmediate(root);
            report.Add("Verified pooled TileView prefab.");
            return AssetDatabase.LoadAssetAtPath<GameObject>(TilePrefabPath).GetComponent<TileView>();
        }

        private static void BuildBootScene(GameConfig gameConfig, List<string> report)
        {
            Scene scene = OpenOrCreateScene(BootScenePath, report);
            GameObject root = EnsureSingleRoot(scene, "BootRoot", report);
            GameBootstrapper bootstrapper = EnsureSingleComponent<GameBootstrapper>(root, report);
            SerializedObject serialized = new SerializedObject(bootstrapper);
            serialized.FindProperty("gameConfig").objectReferenceValue = gameConfig;
            serialized.FindProperty("gameSceneName").stringValue = "Game";
            serialized.FindProperty("loadGameScene").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            RemoveDuplicateComponentsInScene<GameBootstrapper>(scene, bootstrapper, report);
            EditorSceneManager.SaveScene(scene, BootScenePath);
            report.Add("Verified structural Boot scene.");
        }

        private static void BuildGameScene(GameConfig gameConfig, TileView tilePrefab, Sprite rounded, List<string> report)
        {
            Scene scene = OpenOrCreateScene(GameScenePath, report);
            GameObject cameraObject = EnsureSingleRoot(scene, "Main Camera", report);
            Camera camera = EnsureSingleComponent<Camera>(cameraObject, report);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = gameConfig.VisualTheme.BackgroundTop;
            cameraObject.tag = "MainCamera";
            AudioListener listener = EnsureSingleComponent<AudioListener>(cameraObject, report);
            RemoveDuplicateComponentsInScene<AudioListener>(scene, listener, report);

            GameObject lightObject = EnsureSingleRoot(scene, "Global Light 2D", report);
            Light2D light = EnsureSingleComponent<Light2D>(lightObject, report);
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;

            GameObject canvasObject = EnsureSingleRoot(scene, "Canvas", report, true);
            Canvas canvas = EnsureSingleComponent<Canvas>(canvasObject, report);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = EnsureSingleComponent<CanvasScaler>(canvasObject, report);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(432f, 960f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            EnsureSingleComponent<GraphicRaycaster>(canvasObject, report);
            GameObject background = EnsureChild(canvasObject, "Background", true, report);
            StretchToParent(background.GetComponent<RectTransform>());
            Image backgroundImage = EnsureSingleComponent<Image>(background, report);
            backgroundImage.color = gameConfig.VisualTheme.BackgroundTop;
            backgroundImage.raycastTarget = false;
            background.transform.SetAsFirstSibling();

            GameObject safeArea = EnsureChild(canvasObject, "SafeAreaRoot", true, report);
            StretchToParent(safeArea.GetComponent<RectTransform>());
            EnsureSingleComponent<SafeAreaController>(safeArea, report);
            GameObject legacyHud = FindDirectChild(safeArea, "HudRoot");
            if (legacyHud != null) UnityEngine.Object.DestroyImmediate(legacyHud);

            GameObject gameRoot = EnsureChild(safeArea, "GameRoot", true, report);
            StretchToParent(gameRoot.GetComponent<RectTransform>());
            GameObject headerRoot = EnsureChild(gameRoot, "HeaderRoot", true, report);
            SetAnchors(headerRoot, new Vector2(0.04f, 0.81f), new Vector2(0.96f, 0.98f), Vector2.zero, Vector2.zero);
            GameObject nextRoot = EnsureChild(gameRoot, "NextTileRoot", true, report);
            SetAnchors(nextRoot, new Vector2(0.33f, 0.735f), new Vector2(0.67f, 0.82f), Vector2.zero, Vector2.zero);
            GameObject boardRoot = EnsureChild(gameRoot, "BoardRoot", true, report);
            SetAnchors(boardRoot, new Vector2(0.04f, 0.19f), new Vector2(0.96f, 0.735f), Vector2.zero, Vector2.zero);
            GameObject controlsRoot = EnsureChild(gameRoot, "ControlsRoot", true, report);
            SetAnchors(controlsRoot, new Vector2(0.04f, 0.035f), new Vector2(0.96f, 0.17f), Vector2.zero, Vector2.zero);
            GameObject overlayRoot = EnsureChild(safeArea, "OverlayRoot", true, report);
            StretchToParent(overlayRoot.GetComponent<RectTransform>());
            overlayRoot.transform.SetAsLastSibling();

            TileVisualCatalog catalog = EnsureSingleComponent<TileVisualCatalog>(gameRoot, report);
            catalog.Configure(gameConfig.VisualTheme);
            BuildHeader(headerRoot, rounded, gameConfig.VisualTheme, out HudView hud, out Button settingsButton);
            NextTileView nextView = BuildNextTile(nextRoot, rounded, catalog);
            BuildBoard(boardRoot, rounded, tilePrefab, gameConfig, catalog, report,
                out BoardView boardView, out TileViewPool pool, out DropPreviewView preview, out TouchInputController touch,
                out RectTransform boardVisualRoot);
            BuildControls(controlsRoot, rounded, gameConfig.VisualTheme,
                out Button undoButton, out Button restartButton, out Button pauseButton);
            BuildOverlays(overlayRoot, rounded, gameConfig.VisualTheme,
                out PauseView pauseView, out Button resumeButton, out Button pauseSettingsButton, out Button pauseRestartButton,
                out RestartConfirmationView restartView, out Button restartConfirmButton, out Button restartCancelButton,
                out GameOverView gameOverView, out Button newGameButton, out Button gameOverSettingsButton,
                out SettingsView settingsView, out Dictionary<string, Button> settingsButtons);

            GamePresentationController controller = EnsureSingleComponent<GamePresentationController>(gameRoot, report);
            AnimationCoordinator animations = EnsureSingleComponent<AnimationCoordinator>(gameRoot, report);
            ScreenShakeController shake = EnsureSingleComponent<ScreenShakeController>(gameRoot, report);
            shake.Configure(boardVisualRoot);
            FeedbackController feedback = EnsureSingleComponent<FeedbackController>(gameRoot, report);
            feedback.Configure(shake, gameConfig.Animation, null);
            KeyboardInputController keyboard = EnsureSingleComponent<KeyboardInputController>(gameRoot, report);
            keyboard.Configure(controller);
            touch.Configure(controller);
            animations.Configure(boardView, gameConfig.Animation);
            controller.Configure(boardView, animations, nextView, preview, hud, feedback, touch, keyboard,
                pauseView, restartView, gameOverView, settingsView);
            PresentationValidator presentationValidator = EnsureSingleComponent<PresentationValidator>(gameRoot, report);
            presentationValidator.Configure(controller, boardView, pool, catalog, touch, keyboard);

            Bind(undoButton, controller.RequestUndo);
            Bind(restartButton, controller.OpenRestartConfirmation);
            Bind(pauseButton, controller.TogglePause);
            Bind(settingsButton, controller.OpenSettings);
            Bind(resumeButton, controller.Resume);
            Bind(pauseSettingsButton, controller.OpenSettings);
            Bind(pauseRestartButton, controller.OpenRestartConfirmation);
            Bind(restartConfirmButton, controller.ConfirmRestart);
            Bind(restartCancelButton, controller.CloseRestartConfirmation);
            Bind(newGameButton, controller.StartNewGame);
            Bind(gameOverSettingsButton, controller.OpenSettings);
            Bind(settingsButtons["Close"], controller.CloseSettings);
            Bind(settingsButtons["FPS"], controller.ToggleFrameRate);
            Bind(settingsButtons["Difficulty"], controller.ToggleNextDifficulty);
            Bind(settingsButtons["Shake"], controller.ToggleScreenShake);
            Bind(settingsButtons["Haptics"], controller.ToggleHaptics);
            Bind(settingsButtons["Music"], controller.ToggleMusic);
            Bind(settingsButtons["Effects"], controller.ToggleEffects);
            Bind(settingsButtons["MusicMinus"], controller.DecreaseMusicVolume);
            Bind(settingsButtons["MusicPlus"], controller.IncreaseMusicVolume);
            Bind(settingsButtons["EffectsMinus"], controller.DecreaseEffectsVolume);
            Bind(settingsButtons["EffectsPlus"], controller.IncreaseEffectsVolume);

            GameObject eventSystemObject = EnsureSingleRoot(scene, "EventSystem", report);
            EventSystem eventSystem = EnsureSingleComponent<EventSystem>(eventSystemObject, report);
            InputSystemUIInputModule inputModule = EnsureSingleComponent<InputSystemUIInputModule>(eventSystemObject, report);
            RemoveDuplicateComponentsInScene<EventSystem>(scene, eventSystem, report);
            RemoveDuplicateComponentsInScene<InputSystemUIInputModule>(scene, inputModule, report);
            GameObject lifecycleObject = EnsureSingleRoot(scene, "LifecycleController", report);
            EnsureSingleComponent<ApplicationLifecycleController>(lifecycleObject, report);

            pauseView.Hide(); restartView.Hide(); gameOverView.Hide(); settingsView.Hide(); preview.Hide();
            EditorUtility.SetDirty(gameRoot);
            EditorSceneManager.SaveScene(scene, GameScenePath);
            report.Add("Verified complete playable Game presentation.");
        }

        private static void BuildHeader(
            GameObject root, Sprite rounded, VisualTheme theme,
            out HudView hud, out Button settings)
        {
            Image panel = EnsureSingleComponent<Image>(root, null);
            panel.sprite = rounded; panel.type = Image.Type.Sliced; panel.color = new Color(1f, 1f, 1f, 0.055f);
            GameObject scorePanel = EnsureChild(root, "ScorePanel", true, null);
            SetAnchors(scorePanel, new Vector2(0.28f, 0.43f), new Vector2(0.72f, 0.96f), Vector2.zero, Vector2.zero);
            TMP_Text score = CreatePositionedText(scorePanel, "ScoreValue", "0", 38f, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 0.82f), theme.PrimaryText);
            CreatePositionedText(scorePanel, "ScoreTitle", "SCORE", 13f, TextAlignmentOptions.Center,
                new Vector2(0f, 0.74f), new Vector2(1f, 1f), theme.SecondaryText);
            GameObject bestPanel = EnsureChild(root, "BestScorePanel", true, null);
            SetAnchors(bestPanel, new Vector2(0.03f, 0.08f), new Vector2(0.48f, 0.40f), Vector2.zero, Vector2.zero);
            TMP_Text best = CreatePositionedText(bestPanel, "BestLabel", "BEST 0", 14f, TextAlignmentOptions.Left,
                Vector2.zero, Vector2.one, theme.SecondaryText);
            GameObject weeklyPanel = EnsureChild(root, "WeeklyScorePanel", true, null);
            SetAnchors(weeklyPanel, new Vector2(0.52f, 0.08f), new Vector2(0.97f, 0.40f), Vector2.zero, Vector2.zero);
            TMP_Text weekly = CreatePositionedText(weeklyPanel, "WeeklyLabel", "WEEK 0", 14f, TextAlignmentOptions.Right,
                Vector2.zero, Vector2.one, theme.SecondaryText);
            TMP_Text difficulty = CreatePositionedText(root, "DifficultyLabel", "NORMAL", 12f, TextAlignmentOptions.Left,
                new Vector2(0.03f, 0.55f), new Vector2(0.28f, 0.87f), theme.SecondaryText);
            settings = CreateButton(root, "SettingsButton", "SET", rounded, new Vector2(0.84f, 0.52f), new Vector2(0.97f, 0.90f));
            hud = EnsureSingleComponent<HudView>(root, null);
            hud.Configure(score, best, weekly, difficulty, null, null);
        }

        private static NextTileView BuildNextTile(GameObject root, Sprite rounded, TileVisualCatalog catalog)
        {
            CreatePositionedText(root, "DropTitle", "DROP", 12f, TextAlignmentOptions.Center,
                new Vector2(0f, 0.72f), new Vector2(1f, 1f), new Color(1f, 1f, 1f, 0.68f));
            GameObject tile = EnsureChild(root, "CurrentTile", true, null);
            SetAnchors(tile, new Vector2(0.27f, 0.04f), new Vector2(0.73f, 0.78f), Vector2.zero, Vector2.zero);
            Image image = EnsureSingleComponent<Image>(tile, null);
            image.sprite = rounded; image.type = Image.Type.Sliced;
            TMP_Text label = CreatePositionedText(tile, "ValueLabel", "2", 24f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Color.white);
            TMP_Text following = CreatePositionedText(root, "FollowingValue", "NEXT 4", 11f, TextAlignmentOptions.Center,
                new Vector2(0f, -0.20f), new Vector2(1f, 0.04f), new Color(1f, 1f, 1f, 0.68f));
            NextTileView view = EnsureSingleComponent<NextTileView>(root, null);
            view.Configure(label, following, image, catalog);
            return view;
        }

        private static void BuildBoard(
            GameObject root, Sprite rounded, TileView tilePrefab, GameConfig gameConfig, TileVisualCatalog catalog,
            List<string> report, out BoardView boardView, out TileViewPool pool, out DropPreviewView preview,
            out TouchInputController touch, out RectTransform visualRect)
        {
            GameObject visual = EnsureChild(root, "BoardVisualRoot", true, report);
            StretchToParent(visual.GetComponent<RectTransform>()); visualRect = visual.GetComponent<RectTransform>();
            GameObject boardBackground = EnsureChild(visual, "BoardBackground", true, report);
            StretchToParent(boardBackground.GetComponent<RectTransform>());
            Image background = EnsureSingleComponent<Image>(boardBackground, report);
            background.sprite = rounded; background.type = Image.Type.Sliced; background.color = gameConfig.VisualTheme.BoardFill;
            background.raycastTarget = false;
            RectTransform grid = CreateLayer(visual, "GridLayer", report);
            RectTransform staticTiles = CreateLayer(visual, "StaticTileLayer", report);
            RectTransform animatedTiles = CreateLayer(visual, "AnimatedTileLayer", report);
            RectTransform previewLayer = CreateLayer(visual, "PreviewLayer", report);
            RectTransform effects = CreateLayer(visual, "EffectsLayer", report);
            RectTransform[] cells = new RectTransform[40];
            for (int i = 0; i < cells.Length; i++)
            {
                GameObject cell = EnsureChild(grid.gameObject, "Cell_" + i.ToString("00"), true, report);
                Image image = EnsureSingleComponent<Image>(cell, report);
                image.sprite = rounded; image.type = Image.Type.Sliced; image.color = new Color(1f, 1f, 1f, 0.06f); image.raycastTarget = false;
                cells[i] = cell.GetComponent<RectTransform>();
            }
            GameObject poolRoot = EnsureChild(root, "TilePoolRoot", true, report);
            StretchToParent(poolRoot.GetComponent<RectTransform>());
            pool = EnsureSingleComponent<TileViewPool>(poolRoot, report);
            pool.Configure(tilePrefab, poolRoot.GetComponent<RectTransform>(), 40);
            boardView = EnsureSingleComponent<BoardView>(root, report);
            boardView.Configure(visualRect, visualRect, grid, staticTiles, animatedTiles, previewLayer, effects,
                pool, catalog, gameConfig.Board, cells);

            GameObject previewObject = EnsureChild(previewLayer.gameObject, "DropPreview", true, report);
            Image previewImage = EnsureSingleComponent<Image>(previewObject, report);
            previewImage.sprite = rounded; previewImage.type = Image.Type.Sliced; previewImage.raycastTarget = false;
            preview = EnsureSingleComponent<DropPreviewView>(previewObject, report);
            TMP_Text previewLabel = CreatePositionedText(previewObject, "ValueLabel", "2", 20f,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Color.white);
            preview.Configure(previewObject.GetComponent<RectTransform>(), previewImage, previewLabel, catalog);
            GameObject inputSurface = EnsureChild(visual, "InputSurface", true, report);
            StretchToParent(inputSurface.GetComponent<RectTransform>());
            Image inputImage = EnsureSingleComponent<Image>(inputSurface, report);
            inputImage.color = new Color(1f, 1f, 1f, 0.001f); inputImage.raycastTarget = true;
            touch = EnsureSingleComponent<TouchInputController>(inputSurface, report);
            inputSurface.transform.SetAsLastSibling();
        }

        private static void BuildControls(
            GameObject root, Sprite rounded, VisualTheme theme,
            out Button undo, out Button restart, out Button pause)
        {
            undo = CreateButton(root, "UndoButton", "UNDO 1", rounded, new Vector2(0f, 0.12f), new Vector2(0.31f, 0.88f));
            restart = CreateButton(root, "RestartButton", "RESTART", rounded, new Vector2(0.345f, 0.12f), new Vector2(0.655f, 0.88f));
            pause = CreateButton(root, "PauseButton", "PAUSE", rounded, new Vector2(0.69f, 0.12f), new Vector2(1f, 0.88f));
            HudView hud = root.transform.parent.Find("HeaderRoot").GetComponent<HudView>();
            TMP_Text undoLabel = undo.GetComponentInChildren<TMP_Text>(true);
            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("undoLabel").objectReferenceValue = undoLabel;
            so.FindProperty("undoButton").objectReferenceValue = undo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildOverlays(
            GameObject root, Sprite rounded, VisualTheme theme,
            out PauseView pause, out Button resume, out Button pauseSettings, out Button pauseRestart,
            out RestartConfirmationView restart, out Button restartConfirm, out Button restartCancel,
            out GameOverView gameOver, out Button newGame, out Button gameOverSettings,
            out SettingsView settings, out Dictionary<string, Button> settingsButtons)
        {
            GameObject pauseObject = BuildOverlay(root, "PauseOverlay", "PAUSED", rounded, out GameObject pausePanel);
            pause = EnsureSingleComponent<PauseView>(pauseObject, null); pause.ConfigureOverlay(pauseObject.GetComponent<CanvasGroup>());
            resume = CreateButton(pausePanel, "ResumeButton", "RESUME", rounded, new Vector2(0.12f, 0.48f), new Vector2(0.88f, 0.64f));
            pauseSettings = CreateButton(pausePanel, "SettingsButton", "SETTINGS", rounded, new Vector2(0.12f, 0.29f), new Vector2(0.88f, 0.45f));
            pauseRestart = CreateButton(pausePanel, "RestartButton", "RESTART", rounded, new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.26f));

            GameObject restartObject = BuildOverlay(root, "RestartConfirmationOverlay", "RESTART GAME?", rounded, out GameObject restartPanel);
            restart = EnsureSingleComponent<RestartConfirmationView>(restartObject, null); restart.ConfigureOverlay(restartObject.GetComponent<CanvasGroup>());
            restartConfirm = CreateButton(restartPanel, "ConfirmButton", "RESTART", rounded, new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.51f));
            restartCancel = CreateButton(restartPanel, "CancelButton", "CANCEL", rounded, new Vector2(0.12f, 0.14f), new Vector2(0.88f, 0.31f));

            GameObject gameOverObject = BuildOverlay(root, "GameOverOverlay", "GAME OVER", rounded, out GameObject gameOverPanel);
            gameOver = EnsureSingleComponent<GameOverView>(gameOverObject, null); gameOver.ConfigureOverlay(gameOverObject.GetComponent<CanvasGroup>());
            TMP_Text finalScore = CreatePositionedText(gameOverPanel, "FinalScore", "SCORE\n0", 26f, TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.75f), Color.white);
            TMP_Text records = CreatePositionedText(gameOverPanel, "Records", "BEST 0   WEEK 0", 13f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.48f), new Vector2(0.94f, 0.57f), theme.SecondaryText);
            TMP_Text highest = CreatePositionedText(gameOverPanel, "Highest", "HIGHEST 0", 13f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.48f), theme.SecondaryText);
            TMP_Text record = CreatePositionedText(gameOverPanel, "RecordIndicator", "", 16f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.33f), new Vector2(0.94f, 0.41f), new Color(1f, 0.78f, 0.28f, 1f));
            gameOver.ConfigureScore(finalScore, records, highest, record);
            newGame = CreateButton(gameOverPanel, "NewGameButton", "NEW GAME", rounded, new Vector2(0.12f, 0.16f), new Vector2(0.88f, 0.31f));
            gameOverSettings = CreateButton(gameOverPanel, "SettingsButton", "SETTINGS", rounded, new Vector2(0.12f, 0.035f), new Vector2(0.88f, 0.14f));

            GameObject settingsObject = BuildOverlay(root, "SettingsOverlay", "SETTINGS", rounded, out GameObject settingsPanel, new Vector2(360f, 700f));
            settings = EnsureSingleComponent<SettingsView>(settingsObject, null); settings.ConfigureOverlay(settingsObject.GetComponent<CanvasGroup>());
            settingsButtons = new Dictionary<string, Button>(StringComparer.Ordinal);
            float y = 0.77f;
            settingsButtons["FPS"] = CreateButton(settingsPanel, "FpsButton", "60 FPS", rounded, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.075f));
            TMP_Text fps = settingsButtons["FPS"].GetComponentInChildren<TMP_Text>(); y -= 0.09f;
            settingsButtons["Difficulty"] = CreateButton(settingsPanel, "DifficultyButton", "NEXT: NORMAL", rounded, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.075f));
            TMP_Text difficulty = settingsButtons["Difficulty"].GetComponentInChildren<TMP_Text>(); y -= 0.09f;
            settingsButtons["Shake"] = CreateButton(settingsPanel, "ShakeButton", "SCREEN SHAKE", rounded, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.075f)); y -= 0.09f;
            settingsButtons["Haptics"] = CreateButton(settingsPanel, "HapticsButton", "HAPTICS", rounded, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.075f)); y -= 0.09f;
            settingsButtons["Music"] = CreateButton(settingsPanel, "MusicButton", "MUSIC", rounded, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.075f)); y -= 0.09f;
            settingsButtons["Effects"] = CreateButton(settingsPanel, "EffectsButton", "EFFECTS", rounded, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.075f)); y -= 0.09f;
            settingsButtons["MusicMinus"] = CreateButton(settingsPanel, "MusicMinus", "MUSIC −", rounded, new Vector2(0.08f, y), new Vector2(0.48f, y + 0.075f));
            settingsButtons["MusicPlus"] = CreateButton(settingsPanel, "MusicPlus", "MUSIC +", rounded, new Vector2(0.52f, y), new Vector2(0.92f, y + 0.075f)); y -= 0.09f;
            settingsButtons["EffectsMinus"] = CreateButton(settingsPanel, "EffectsMinus", "FX −", rounded, new Vector2(0.08f, y), new Vector2(0.48f, y + 0.075f));
            settingsButtons["EffectsPlus"] = CreateButton(settingsPanel, "EffectsPlus", "FX +", rounded, new Vector2(0.52f, y), new Vector2(0.92f, y + 0.075f));
            settingsButtons["Close"] = CreateButton(settingsPanel, "CloseButton", "CLOSE", rounded, new Vector2(0.20f, 0.025f), new Vector2(0.80f, 0.09f));
            TMP_Text status = CreatePositionedText(settingsPanel, "StatusLabel", "SHAKE ON  HAPTICS ON\nMUSIC ON 70%  FX ON 100%", 10f,
                TextAlignmentOptions.Center, new Vector2(0.05f, 0.095f), new Vector2(0.95f, 0.17f), theme.SecondaryText);
            settings.ConfigureLabels(fps, difficulty, status);
        }

        private static GameObject BuildOverlay(GameObject root, string name, string title, Sprite rounded, out GameObject panel)
        { return BuildOverlay(root, name, title, rounded, out panel, new Vector2(340f, 430f)); }

        private static GameObject BuildOverlay(GameObject root, string name, string title, Sprite rounded, out GameObject panel, Vector2 panelSize)
        {
            GameObject overlay = EnsureChild(root, name, true, null); StretchToParent(overlay.GetComponent<RectTransform>());
            Image shade = EnsureSingleComponent<Image>(overlay, null); shade.color = new Color(0.015f, 0.018f, 0.03f, 0.93f); shade.raycastTarget = true;
            EnsureSingleComponent<CanvasGroup>(overlay, null);
            panel = EnsureChild(overlay, "Panel", true, null);
            RectTransform panelRect = panel.GetComponent<RectTransform>(); panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f); panelRect.sizeDelta = panelSize; panelRect.anchoredPosition = Vector2.zero;
            Image panelImage = EnsureSingleComponent<Image>(panel, null); panelImage.sprite = rounded; panelImage.type = Image.Type.Sliced; panelImage.color = new Color(0.10f, 0.12f, 0.18f, 1f);
            CreatePositionedText(panel, "Title", title, 30f, TextAlignmentOptions.Center, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.96f), Color.white);
            return overlay;
        }

        private static RectTransform CreateLayer(GameObject parent, string name, List<string> report)
        {
            GameObject layer = EnsureChild(parent, name, true, report);
            StretchToParent(layer.GetComponent<RectTransform>());
            return layer.GetComponent<RectTransform>();
        }

        private static Button CreateButton(GameObject parent, string name, string text, Sprite rounded, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject buttonObject = EnsureChild(parent, name, true, null);
            SetAnchors(buttonObject, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image image = EnsureSingleComponent<Image>(buttonObject, null); image.sprite = rounded; image.type = Image.Type.Sliced; image.color = new Color(1f, 1f, 1f, 0.11f);
            Button button = EnsureSingleComponent<Button>(buttonObject, null); button.targetGraphic = image;
            GameObject labelObject = EnsureChild(buttonObject, "Label", true, null); StretchToParent(labelObject.GetComponent<RectTransform>());
            EnsureText(labelObject, text, 15f, TextAlignmentOptions.Center, Color.white);
            return button;
        }

        private static TMP_Text CreatePositionedText(GameObject parent, string name, string value, float size,
            TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject textObject = EnsureChild(parent, name, true, null);
            SetAnchors(textObject, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            return EnsureText(textObject, value, size, alignment, color);
        }

        private static TMP_Text EnsureText(GameObject target, string value, float size, TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI text = EnsureSingleComponent<TextMeshProUGUI>(target, null);
            text.text = value; text.fontSize = size; text.alignment = alignment; text.color = color;
            text.enableAutoSizing = true; text.fontSizeMin = Mathf.Max(8f, size * 0.55f); text.fontSizeMax = size;
            text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private static void Bind(Button button, UnityAction action)
        {
            while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
            UnityEventTools.AddPersistentListener(button.onClick, action);
            EditorUtility.SetDirty(button);
        }

        private static void ConfigureBuildSettings(List<string> report)
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
            report.Add("Configured build order: Boot, Game.");
        }

        private static void ConfigurePlayerSettings(List<string> report)
        {
            PlayerSettings.companyName = "Alejandro Li";
            PlayerSettings.productName = "Number Drop";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.alejandroli.numberdrop");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            report.Add("Configured Android Portrait, IL2CPP, ARM64, API 26, version 0.1.0 (1).");
        }

        private static Scene OpenOrCreateScene(string path, List<string> report)
        {
            if (File.Exists(Path.GetFullPath(path))) { report.Add("Opened existing " + path + "."); return EditorSceneManager.OpenScene(path, OpenSceneMode.Single); }
            report.Add("Created " + path + "."); return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static GameObject EnsureSingleRoot(Scene scene, string name, List<string> report, bool rectTransform = false)
        {
            GameObject found = null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (!string.Equals(roots[i].name, name, StringComparison.Ordinal)) continue;
                if (found == null) found = roots[i]; else { UnityEngine.Object.DestroyImmediate(roots[i]); report.Add("Removed duplicate root " + name + "."); }
            }
            if (found != null) return found;
            found = rectTransform ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
            SceneManager.MoveGameObjectToScene(found, scene); report.Add("Created root " + name + "."); return found;
        }

        private static GameObject EnsureChild(GameObject parent, string name, bool rectTransform, List<string> report)
        {
            Transform found = null;
            for (int i = parent.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.transform.GetChild(i);
                if (!string.Equals(child.name, name, StringComparison.Ordinal)) continue;
                if (found == null) found = child; else { UnityEngine.Object.DestroyImmediate(child.gameObject); if (report != null) report.Add("Removed duplicate child " + name + "."); }
            }
            if (found != null) return found.gameObject;
            GameObject created = rectTransform ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
            created.transform.SetParent(parent.transform, false); if (report != null) report.Add("Created child " + name + "."); return created;
        }

        private static GameObject FindDirectChild(GameObject parent, string name)
        {
            Transform child = parent.transform.Find(name);
            return child == null ? null : child.gameObject;
        }

        private static T EnsureSingleComponent<T>(GameObject target, List<string> report) where T : Component
        {
            T[] components = target.GetComponents<T>();
            T component = components.Length == 0 ? target.AddComponent<T>() : components[0];
            for (int i = components.Length - 1; i > 0; i--) { UnityEngine.Object.DestroyImmediate(components[i]); if (report != null) report.Add("Removed duplicate " + typeof(T).Name + " on " + target.name + "."); }
            if (components.Length == 0 && report != null) report.Add("Added " + typeof(T).Name + " to " + target.name + ".");
            return component;
        }

        private static void RemoveDuplicateComponentsInScene<T>(Scene scene, T authority, List<string> report) where T : Component
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                T[] components = roots[i].GetComponentsInChildren<T>(true);
                for (int j = 0; j < components.Length; j++) if (components[j] != authority) { UnityEngine.Object.DestroyImmediate(components[j]); report.Add("Removed duplicate scene component " + typeof(T).Name + "."); }
            }
        }

        private static void StretchToParent(RectTransform transform)
        {
            if (transform == null) return;
            transform.anchorMin = Vector2.zero; transform.anchorMax = Vector2.one;
            transform.offsetMin = Vector2.zero; transform.offsetMax = Vector2.zero;
        }

        private static void SetAnchors(GameObject target, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = target.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }

        private static void EnsureAssetFolder(string path, List<string> report)
        {
            string[] pieces = path.Split('/'); string current = pieces[0];
            for (int i = 1; i < pieces.Length; i++)
            {
                string next = current + "/" + pieces[i];
                if (!AssetDatabase.IsValidFolder(next)) { AssetDatabase.CreateFolder(current, pieces[i]); report.Add("Created folder " + next + "."); }
                current = next;
            }
        }
    }
}
