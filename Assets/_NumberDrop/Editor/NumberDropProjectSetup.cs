using System;
using System.Collections.Generic;
using System.IO;
using NumberDrop.Config;
using NumberDrop.Domain;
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
        private enum ButtonStyle { Primary, Secondary, Danger, Ghost }
        public const string ConfigFolder = "Assets/_NumberDrop/Config/Default";
        public const string GameConfigPath = ConfigFolder + "/GameConfig.asset";
        public const string BootScenePath = "Assets/_NumberDrop/Scenes/Boot.unity";
        public const string GameScenePath = "Assets/_NumberDrop/Scenes/Game.unity";
        public const string TilePrefabPath = "Assets/_NumberDrop/Prefabs/TileView.prefab";
        public const string RoundedSpritePath = "Assets/_NumberDrop/Art/Generated/RoundedPanel.png";
        public const string TileSpritePath = "Assets/_NumberDrop/Art/Generated/ArcadeBlockSquare.png";
        public const string BackdropSpritePath = "Assets/_NumberDrop/Art/Generated/DeepNavyBackdrop.png";
        private static VisualTheme _activeTheme;

        [MenuItem("Tools/Number Drop/Build or Repair Project")]
        public static void BuildAll()
        {
            List<string> report = new List<string>();
            EnsureFolders(report);
            EnsureTmpResources(report);
            GameConfig gameConfig = CreateDefaultConfigInternal(report);
            Sprite rounded = EnsureRoundedSprite(report);
            Sprite tileSprite = EnsureTileSprite(report);
            Sprite backdrop = EnsureBackdropSprite(report);
            TileView tilePrefab = BuildTilePrefab(tileSprite, gameConfig.VisualTheme, report);
            BuildBootScene(gameConfig, report);
            BuildGameScene(gameConfig, tilePrefab, rounded, tileSprite, backdrop, report);
            ConfigureBuildSettings(report);
            ConfigurePlayerSettings(report);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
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
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Screenshots/Before", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Screenshots/After", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Screenshots/RedesignV2", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Screenshots/RedesignV2/Before", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Screenshots/RedesignV2/After", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Video", report);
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
            board.ApplyVisualDefaults();
            visual.ApplyDefaults();
            visual.SetPrimaryFontIfMissing(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"));
            EditorUtility.SetDirty(board);
            EditorUtility.SetDirty(visual);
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
            if (sprite != null && sprite.rect.width >= 64f) return sprite;
            const int size = 64;
            const float radius = 16f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(radius + 0.65f - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(RoundedSpritePath), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(RoundedSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RoundedSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f;
            importer.spriteBorder = new Vector4(16f, 16f, 16f, 16f);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            report.Add("Created polished antialiased rounded nine-slice sprite.");
            return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
        }

        private static Sprite EnsureBackdropSprite(List<string> report)
        {
            const int width = 432;
            const int height = 960;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            Color top = new Color(0.067f, 0.075f, 0.106f, 1f);
            Color bottom = new Color(0.018f, 0.023f, 0.038f, 1f);
            for (int y = 0; y < height; y++)
            {
                float vertical = y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float horizontal = x / (float)(width - 1);
                    Color color = Color.Lerp(bottom, top, vertical);
                    float vignette = Mathf.Clamp01((Mathf.Abs(horizontal - 0.5f) * 1.55f) +
                                                   (Mathf.Abs(vertical - 0.5f) * 0.72f));
                    color *= Mathf.Lerp(1f, 0.70f, vignette * vignette);
                    float diagonal = Mathf.Clamp01(1f - Mathf.Abs((horizontal * 1.25f + vertical) - 1.12f) * 5.2f);
                    Color accent = new Color(0.08f, 0.22f, 0.38f, 1f);
                    color = Color.Lerp(color, accent, diagonal * 0.055f);
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(BackdropSpritePath), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            report.Add("Created static navy gradient backdrop with subtle vignette.");
            AssetDatabase.ImportAsset(BackdropSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(BackdropSpritePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            report.Add("Verified static deep-navy V2 backdrop.");
            return AssetDatabase.LoadAssetAtPath<Sprite>(BackdropSpritePath);
        }

        private static Sprite EnsureTileSprite(List<string> report)
        {
            const int size = VisualTheme.TileSpriteSizePixels;
            const int radius = VisualTheme.TileCornerRadiusPixels;
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(TileSpritePath);
            TextureImporter currentImporter = AssetImporter.GetAtPath(TileSpritePath) as TextureImporter;
            if (existing != null && Mathf.Approximately(existing.rect.width, size) && currentImporter != null &&
                Mathf.Approximately(currentImporter.spriteBorder.x, radius))
            {
                report.Add("Verified 64x64 arcade block sprite with 10px corner radius.");
                return existing;
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(radius + 0.65f - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(TileSpritePath), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(TileSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(TileSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size;
            importer.spriteBorder = new Vector4(radius, radius, radius, radius);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            report.Add("Created 64x64 arcade block sprite; radius 10px (15.625%).");
            return AssetDatabase.LoadAssetAtPath<Sprite>(TileSpritePath);
        }

        private static TileView BuildTilePrefab(Sprite tileSprite, VisualTheme theme, List<string> report)
        {
            GameObject root;
            bool existed = AssetDatabase.LoadAssetAtPath<GameObject>(TilePrefabPath) != null;
            root = existed ? PrefabUtility.LoadPrefabContents(TilePrefabPath) : new GameObject("TileView", typeof(RectTransform));
            RectTransform rect = EnsureSingleComponent<RectTransform>(root, report);
            rect.sizeDelta = new Vector2(72f, 72f);
            Image image = EnsureSingleComponent<Image>(root, report);
            image.sprite = tileSprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            Shadow shadow = EnsureSingleComponent<Shadow>(root, report);
            shadow.effectColor = theme.Shadow;
            shadow.effectDistance = new Vector2(0f, -2.5f);
            shadow.useGraphicAlpha = true;
            Outline outline = EnsureSingleComponent<Outline>(root, report);
            outline.effectColor = new Color(0.02f, 0.025f, 0.04f, 0.78f);
            outline.effectDistance = new Vector2(1.25f, -1.25f);
            outline.useGraphicAlpha = true;
            CanvasGroup group = EnsureSingleComponent<CanvasGroup>(root, report);
            GameObject highlightObject = EnsureChild(root, "Highlight", true, report);
            SetAnchors(highlightObject, new Vector2(0.10f, 0.73f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero);
            Image highlight = EnsureSingleComponent<Image>(highlightObject, report);
            highlight.sprite = tileSprite;
            highlight.type = Image.Type.Sliced;
            highlight.color = new Color(1f, 1f, 1f, theme.TileHighlightOpacity);
            highlight.raycastTarget = false;
            GameObject topEdgeObject = EnsureChild(root, "TopEdge", true, report);
            SetAnchors(topEdgeObject, new Vector2(0.14f, 0.84f), new Vector2(0.86f, 0.885f), Vector2.zero, Vector2.zero);
            Image topEdge = EnsureSingleComponent<Image>(topEdgeObject, report);
            topEdge.sprite = null;
            topEdge.color = new Color(1f, 1f, 1f, 0.22f);
            topEdge.raycastTarget = false;
            GameObject labelObject = EnsureChild(root, "ValueLabel", true, report);
            StretchToParent(labelObject.GetComponent<RectTransform>());
            labelObject.transform.SetAsLastSibling();
            TMP_Text label = EnsureText(labelObject, "2", theme.TileFontSize, TextAlignmentOptions.Center, theme.PrimaryText);
            if (theme.PrimaryFont != null) label.font = theme.PrimaryFont;
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = theme.TileFontSize;
            label.margin = new Vector4(4f, 1f, 4f, 1f);
            TileView tile = EnsureSingleComponent<TileView>(root, report);
            tile.Configure(rect, image, label, group, highlight);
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

        private static void BuildGameScene(GameConfig gameConfig, TileView tilePrefab, Sprite rounded, Sprite tileSprite, Sprite backdrop, List<string> report)
        {
            _activeTheme = gameConfig.VisualTheme;
            Scene scene = OpenOrCreateScene(GameScenePath, report);
            GameObject cameraObject = EnsureSingleRoot(scene, "Main Camera", report);
            Camera camera = EnsureSingleComponent<Camera>(cameraObject, report);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = gameConfig.VisualTheme.BackgroundBottom;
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
            scaler.matchWidthOrHeight = 0.35f;
            EnsureSingleComponent<GraphicRaycaster>(canvasObject, report);
            GameObject background = EnsureChild(canvasObject, "Background", true, report);
            StretchToParent(background.GetComponent<RectTransform>());
            Image backgroundImage = EnsureSingleComponent<Image>(background, report);
            backgroundImage.sprite = backdrop;
            backgroundImage.type = Image.Type.Simple;
            backgroundImage.preserveAspect = false;
            backgroundImage.color = backdrop == null ? gameConfig.VisualTheme.BackgroundTop : Color.white;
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
            SetAnchors(headerRoot, new Vector2(0.04f, 0.855f), new Vector2(0.96f, 0.98f), Vector2.zero, Vector2.zero);
            GameObject nextRoot = EnsureChild(gameRoot, "NextTileRoot", true, report);
            SetAnchors(nextRoot, new Vector2(0.27f, 0.795f), new Vector2(0.73f, 0.852f), Vector2.zero, Vector2.zero);
            GameObject boardRoot = EnsureChild(gameRoot, "BoardRoot", true, report);
            SetAnchors(boardRoot, new Vector2(0.04f, 0.105f), new Vector2(0.96f, 0.79f), Vector2.zero, Vector2.zero);
            GameObject controlsRoot = EnsureChild(gameRoot, "ControlsRoot", true, report);
            SetAnchors(controlsRoot, new Vector2(0.04f, 0.025f), new Vector2(0.96f, 0.095f), Vector2.zero, Vector2.zero);
            GameObject overlayRoot = EnsureChild(safeArea, "OverlayRoot", true, report);
            StretchToParent(overlayRoot.GetComponent<RectTransform>());
            overlayRoot.transform.SetAsLastSibling();

            TileVisualCatalog catalog = EnsureSingleComponent<TileVisualCatalog>(gameRoot, report);
            catalog.Configure(gameConfig.VisualTheme);
            BuildHeader(headerRoot, rounded, gameConfig.VisualTheme, out HudView hud, out Button settingsButton);
            NextTileView nextView = BuildNextTile(nextRoot, rounded, tileSprite, catalog);
            BuildBoard(boardRoot, rounded, tileSprite, tilePrefab, gameConfig, catalog, report,
                out BoardView boardView, out TileViewPool pool, out DropPreviewView preview, out TouchInputController touch,
                out RectTransform boardVisualRoot, out MergeFeedbackPool mergeEffects);
            BuildControls(controlsRoot, rounded, gameConfig.VisualTheme,
                out Button undoButton, out Button restartButton, out Button pauseButton, out GameplayHintView hint);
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
            feedback.ConfigureEffects(mergeEffects);
            KeyboardInputController keyboard = EnsureSingleComponent<KeyboardInputController>(gameRoot, report);
            keyboard.Configure(controller);
            touch.Configure(controller);
            animations.Configure(boardView, gameConfig.Animation);
            controller.Configure(boardView, animations, nextView, preview, hud, feedback, touch, keyboard,
                pauseView, restartView, gameOverView, settingsView);
            controller.ConfigureHint(hint);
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
            _activeTheme = null;
        }

        private static void BuildHeader(
            GameObject root, Sprite rounded, VisualTheme theme,
            out HudView hud, out Button settings)
        {
            Image panel = EnsureSingleComponent<Image>(root, null);
            panel.sprite = null;
            panel.color = Color.clear;
            Shadow oldShadow = root.GetComponent<Shadow>();
            if (oldShadow != null) UnityEngine.Object.DestroyImmediate(oldShadow);
            string[] obsolete = { "BrandTitle", "DifficultyPill" };
            for (int i = 0; i < obsolete.Length; i++)
            {
                GameObject child = FindDirectChild(root, obsolete[i]);
                if (child != null) UnityEngine.Object.DestroyImmediate(child);
            }

            GameObject scorePanel = EnsureChild(root, "ScorePanel", true, null);
            SetAnchors(scorePanel, new Vector2(0.25f, 0.20f), new Vector2(0.75f, 0.98f), Vector2.zero, Vector2.zero);
            Image scoreSurface = EnsureSingleComponent<Image>(scorePanel, null);
            scoreSurface.sprite = null;
            scoreSurface.color = Color.clear;
            TMP_Text score = CreatePositionedText(scorePanel, "ScoreValue", "0", theme.ScoreFontSize, TextAlignmentOptions.Center,
                new Vector2(0.02f, 0.13f), new Vector2(0.98f, 0.79f), theme.PrimaryText);
            score.fontStyle = FontStyles.Bold;
            score.characterSpacing = 0.5f;
            CreatePositionedText(scorePanel, "ScoreTitle", "PUNTOS", 11f, TextAlignmentOptions.Center,
                new Vector2(0f, 0.76f), new Vector2(1f, 0.98f), theme.Accent);

            GameObject bestPanel = EnsureChild(root, "BestScorePanel", true, null);
            SetAnchors(bestPanel, new Vector2(0.25f, 0.01f), new Vector2(0.50f, 0.23f), Vector2.zero, Vector2.zero);
            TMP_Text best = CreatePositionedText(bestPanel, "BestLabel", "BEST 0", 10.5f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, theme.SecondaryText);
            GameObject weeklyPanel = EnsureChild(root, "WeeklyScorePanel", true, null);
            SetAnchors(weeklyPanel, new Vector2(0.50f, 0.01f), new Vector2(0.75f, 0.23f), Vector2.zero, Vector2.zero);
            TMP_Text weekly = CreatePositionedText(weeklyPanel, "WeeklyLabel", "WEEK 0", 10.5f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, theme.SecondaryText);
            TMP_Text difficulty = CreatePositionedText(root, "DifficultyLabel", "NORMAL", 9.5f, TextAlignmentOptions.Left,
                new Vector2(0.01f, 0.02f), new Vector2(0.20f, 0.20f), theme.SecondaryText);
            settings = CreateButton(root, "SettingsButton", "SET", rounded, theme, ButtonStyle.Ghost,
                new Vector2(0.91f, 0.02f), new Vector2(0.995f, 0.28f));
            hud = EnsureSingleComponent<HudView>(root, null);
            hud.Configure(score, best, weekly, difficulty, null, null);
        }

        private static NextTileView BuildNextTile(GameObject root, Sprite rounded, Sprite tileSprite, TileVisualCatalog catalog)
        {
            VisualTheme theme = catalog.Theme;
            Image panel = EnsureSingleComponent<Image>(root, null);
            panel.sprite = rounded; panel.type = Image.Type.Sliced; panel.color = new Color(theme.Surface.r, theme.Surface.g, theme.Surface.b, 0.46f);
            CreatePositionedText(root, "DropTitle", "AHORA", 10.5f, TextAlignmentOptions.Left,
                new Vector2(0.05f, 0.10f), new Vector2(0.31f, 0.90f), theme.SecondaryText);
            GameObject tile = EnsureChild(root, "CurrentTile", true, null);
            SetAnchors(tile, new Vector2(0.50f, 0.50f), new Vector2(0.50f, 0.50f), Vector2.zero, Vector2.zero);
            tile.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 48f);
            Image image = EnsureSingleComponent<Image>(tile, null);
            image.sprite = tileSprite; image.type = Image.Type.Sliced; image.raycastTarget = false;
            Outline outline = EnsureSingleComponent<Outline>(tile, null);
            outline.effectColor = new Color(0.01f, 0.015f, 0.025f, 0.75f);
            outline.effectDistance = new Vector2(1f, -1f);
            Shadow tileShadow = EnsureSingleComponent<Shadow>(tile, null);
            tileShadow.effectColor = theme.Shadow; tileShadow.effectDistance = new Vector2(0f, -2f); tileShadow.useGraphicAlpha = true;
            GameObject highlightObject = EnsureChild(tile, "Highlight", true, null);
            SetAnchors(highlightObject, new Vector2(0.11f, 0.73f), new Vector2(0.89f, 0.90f), Vector2.zero, Vector2.zero);
            Image highlight = EnsureSingleComponent<Image>(highlightObject, null);
            highlight.sprite = tileSprite; highlight.type = Image.Type.Sliced;
            highlight.color = new Color(1f, 1f, 1f, theme.TileHighlightOpacity); highlight.raycastTarget = false;
            TMP_Text label = CreatePositionedText(tile, "ValueLabel", "2", theme.TileFontSize, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Color.white);
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true; label.fontSizeMin = 11f; label.fontSizeMax = theme.TileFontSize;
            TMP_Text following = CreatePositionedText(root, "FollowingValue", "SIGUIENTE  4", 10.5f, TextAlignmentOptions.Right,
                new Vector2(0.66f, 0.10f), new Vector2(0.95f, 0.90f), theme.SecondaryText);
            NextTileView view = EnsureSingleComponent<NextTileView>(root, null);
            view.Configure(label, following, image, catalog);
            return view;
        }

        private static void BuildBoard(
            GameObject root, Sprite rounded, Sprite tileSprite, TileView tilePrefab, GameConfig gameConfig, TileVisualCatalog catalog,
            List<string> report, out BoardView boardView, out TileViewPool pool, out DropPreviewView preview,
            out TouchInputController touch, out RectTransform visualRect, out MergeFeedbackPool mergeEffects)
        {
            GameObject visual = EnsureChild(root, "BoardVisualRoot", true, report);
            StretchToParent(visual.GetComponent<RectTransform>()); visualRect = visual.GetComponent<RectTransform>();
            GameObject boardBackground = EnsureChild(visual, "BoardBackground", true, report);
            StretchToParent(boardBackground.GetComponent<RectTransform>());
            Image background = EnsureSingleComponent<Image>(boardBackground, report);
            background.sprite = rounded; background.type = Image.Type.Sliced; background.color = gameConfig.VisualTheme.BoardFill;
            background.raycastTarget = false;
            Outline boardOutline = EnsureSingleComponent<Outline>(boardBackground, report);
            boardOutline.effectColor = gameConfig.VisualTheme.BoardBorder;
            boardOutline.effectDistance = new Vector2(1f, -1f);
            boardOutline.useGraphicAlpha = true;
            Shadow boardShadow = EnsureSingleComponent<Shadow>(boardBackground, report);
            boardShadow.effectColor = gameConfig.VisualTheme.Shadow;
            boardShadow.effectDistance = new Vector2(0f, -4f);
            boardShadow.useGraphicAlpha = true;
            RectTransform grid = CreateLayer(visual, "GridLayer", report);
            RectTransform staticTiles = CreateLayer(visual, "StaticTileLayer", report);
            RectTransform animatedTiles = CreateLayer(visual, "AnimatedTileLayer", report);
            RectTransform previewLayer = CreateLayer(visual, "PreviewLayer", report);
            RectTransform effects = CreateLayer(visual, "EffectsLayer", report);
            for (int i = grid.childCount - 1; i >= 0; i--)
            {
                Transform child = grid.GetChild(i);
                if (child.name.StartsWith("Cell_", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
            for (int column = 1; column < GameRules.DefaultColumns; column++)
            {
                GameObject divider = EnsureChild(grid.gameObject, "ColumnDivider_" + column, true, report);
                RectTransform dividerRect = divider.GetComponent<RectTransform>();
                float x = column / (float)GameRules.DefaultColumns;
                dividerRect.anchorMin = new Vector2(x, 0.025f);
                dividerRect.anchorMax = new Vector2(x, 0.975f);
                dividerRect.sizeDelta = new Vector2(1.25f, 0f);
                dividerRect.anchoredPosition = Vector2.zero;
                Image dividerImage = EnsureSingleComponent<Image>(divider, report);
                dividerImage.sprite = null;
                dividerImage.color = gameConfig.VisualTheme.CellFill;
                dividerImage.raycastTarget = false;
            }
            RectTransform[] cells = new RectTransform[0];
            GameObject poolRoot = EnsureChild(root, "TilePoolRoot", true, report);
            StretchToParent(poolRoot.GetComponent<RectTransform>());
            pool = EnsureSingleComponent<TileViewPool>(poolRoot, report);
            pool.Configure(tilePrefab, poolRoot.GetComponent<RectTransform>(), 40);
            boardView = EnsureSingleComponent<BoardView>(root, report);
            boardView.Configure(visualRect, visualRect, grid, staticTiles, animatedTiles, previewLayer, effects,
                pool, catalog, gameConfig.Board, cells);

            GameObject glowObject = EnsureChild(previewLayer.gameObject, "ColumnGlow", true, report);
            RectTransform glowRect = glowObject.GetComponent<RectTransform>();
            glowRect.anchorMin = glowRect.anchorMax = new Vector2(0.5f, 0.5f);
            Image glowImage = EnsureSingleComponent<Image>(glowObject, report);
            glowImage.sprite = rounded; glowImage.type = Image.Type.Sliced;
            glowImage.color = new Color(gameConfig.VisualTheme.Accent.r, gameConfig.VisualTheme.Accent.g, gameConfig.VisualTheme.Accent.b, 0.10f);
            glowImage.raycastTarget = false;

            GameObject previewObject = EnsureChild(previewLayer.gameObject, "DropPreview", true, report);
            Image previewImage = EnsureSingleComponent<Image>(previewObject, report);
            previewImage.sprite = tileSprite; previewImage.type = Image.Type.Sliced; previewImage.raycastTarget = false;
            Outline previewOutline = EnsureSingleComponent<Outline>(previewObject, report);
            previewOutline.effectColor = new Color(0.01f, 0.015f, 0.025f, 0.82f);
            previewOutline.effectDistance = new Vector2(1.25f, -1.25f);
            Shadow previewShadow = EnsureSingleComponent<Shadow>(previewObject, report);
            previewShadow.effectColor = gameConfig.VisualTheme.Shadow;
            previewShadow.effectDistance = new Vector2(0f, -4f);
            previewShadow.useGraphicAlpha = true;
            preview = EnsureSingleComponent<DropPreviewView>(previewObject, report);
            GameObject previewHighlightObject = EnsureChild(previewObject, "Highlight", true, report);
            SetAnchors(previewHighlightObject, new Vector2(0.10f, 0.73f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero);
            Image previewHighlight = EnsureSingleComponent<Image>(previewHighlightObject, report);
            previewHighlight.sprite = tileSprite; previewHighlight.type = Image.Type.Sliced;
            previewHighlight.color = new Color(1f, 1f, 1f, gameConfig.VisualTheme.TileHighlightOpacity);
            previewHighlight.raycastTarget = false;
            TMP_Text previewLabel = CreatePositionedText(previewObject, "ValueLabel", "2", gameConfig.VisualTheme.TileFontSize,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Color.white);
            previewLabel.fontStyle = FontStyles.Bold;
            previewLabel.enableAutoSizing = true; previewLabel.fontSizeMin = 12f; previewLabel.fontSizeMax = gameConfig.VisualTheme.TileFontSize;
            preview.Configure(previewObject.GetComponent<RectTransform>(), previewImage, previewLabel, catalog);
            preview.ConfigureSelection(glowRect, glowImage, previewHighlight);
            previewObject.transform.SetAsLastSibling();

            GameObject feedbackRoot = EnsureChild(effects.gameObject, "MergeFeedbackPool", true, report);
            StretchToParent(feedbackRoot.GetComponent<RectTransform>());
            Image[] particles = new Image[24];
            for (int i = 0; i < particles.Length; i++)
            {
                GameObject particle = EnsureChild(feedbackRoot, "Particle_" + i.ToString("00"), true, report);
                RectTransform rect = particle.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(7f, 7f);
                Image particleImage = EnsureSingleComponent<Image>(particle, report);
                particleImage.sprite = null; particleImage.color = gameConfig.VisualTheme.Accent;
                particleImage.raycastTarget = false;
                particles[i] = particleImage;
            }
            TMP_Text[] texts = new TMP_Text[6];
            for (int i = 0; i < texts.Length; i++)
            {
                GameObject textObject = EnsureChild(feedbackRoot, "Score_" + i.ToString("00"), true, report);
                RectTransform rect = textObject.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(116f, 36f);
                texts[i] = EnsureText(textObject, "+0", 18f, TextAlignmentOptions.Center, gameConfig.VisualTheme.PrimaryText);
                texts[i].fontStyle = FontStyles.Bold;
                texts[i].raycastTarget = false;
            }
            mergeEffects = EnsureSingleComponent<MergeFeedbackPool>(feedbackRoot, report);
            mergeEffects.Configure(feedbackRoot.GetComponent<RectTransform>(), particles, texts, 12);

            GameObject inputSurface = EnsureChild(visual, "InputSurface", true, report);
            StretchToParent(inputSurface.GetComponent<RectTransform>());
            Image inputImage = EnsureSingleComponent<Image>(inputSurface, report);
            inputImage.color = new Color(1f, 1f, 1f, 0.001f); inputImage.raycastTarget = true;
            touch = EnsureSingleComponent<TouchInputController>(inputSurface, report);
            inputSurface.transform.SetAsLastSibling();
        }

        private static void BuildControls(
            GameObject root, Sprite rounded, VisualTheme theme,
            out Button undo, out Button restart, out Button pause, out GameplayHintView hint)
        {
            string[] migrated = { "UndoButton", "RestartButton", "PauseButton" };
            for (int i = 0; i < migrated.Length; i++)
            {
                GameObject legacy = FindDirectChild(root, migrated[i]);
                if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy);
            }
            GameObject header = root.transform.parent.Find("HeaderRoot").gameObject;
            undo = CreateButton(header, "UndoButton", "UNDO ×1", rounded, theme, ButtonStyle.Secondary,
                new Vector2(0.005f, 0.36f), new Vector2(0.225f, 0.83f));
            restart = CreateButton(header, "RestartButton", "REINICIAR", rounded, theme, ButtonStyle.Ghost,
                new Vector2(0.775f, 0.36f), new Vector2(0.995f, 0.83f));
            pause = CreateButton(header, "PauseButton", "II", rounded, theme, ButtonStyle.Ghost,
                new Vector2(0.80f, 0.02f), new Vector2(0.89f, 0.28f));

            Image rootImage = root.GetComponent<Image>();
            if (rootImage != null) UnityEngine.Object.DestroyImmediate(rootImage);
            TMP_Text instruction = CreatePositionedText(root, "InstructionLabel", "ARRASTRA Y SUELTA PARA JUGAR", 12f,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, theme.SecondaryText);
            instruction.characterSpacing = 1.1f;
            CanvasGroup hintGroup = EnsureSingleComponent<CanvasGroup>(root, null);
            hintGroup.blocksRaycasts = false;
            hintGroup.interactable = false;
            hint = EnsureSingleComponent<GameplayHintView>(root, null);
            hint.Configure(hintGroup, instruction, 8f);

            HudView hud = header.GetComponent<HudView>();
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
            GameObject pauseObject = BuildOverlay(root, "PauseOverlay", "PAUSED", rounded, theme, out GameObject pausePanel);
            pause = EnsureSingleComponent<PauseView>(pauseObject, null);
            pause.ConfigureOverlay(pauseObject.GetComponent<CanvasGroup>(), pausePanel.GetComponent<RectTransform>(), theme.ModalEnterDuration);
            CreatePositionedText(pausePanel, "Subtitle", "TAKE A BREATH", theme.LabelFontSize, TextAlignmentOptions.Center,
                new Vector2(0.10f, 0.70f), new Vector2(0.90f, 0.78f), theme.SecondaryText);
            resume = CreateButton(pausePanel, "ResumeButton", "RESUME", rounded, theme, ButtonStyle.Primary, new Vector2(0.12f, 0.48f), new Vector2(0.88f, 0.64f));
            pauseSettings = CreateButton(pausePanel, "SettingsButton", "SETTINGS", rounded, theme, ButtonStyle.Secondary, new Vector2(0.12f, 0.29f), new Vector2(0.88f, 0.45f));
            pauseRestart = CreateButton(pausePanel, "RestartButton", "RESTART", rounded, theme, ButtonStyle.Danger, new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.26f));

            GameObject restartObject = BuildOverlay(root, "RestartConfirmationOverlay", "RESTART GAME?", rounded, theme, out GameObject restartPanel);
            restart = EnsureSingleComponent<RestartConfirmationView>(restartObject, null);
            restart.ConfigureOverlay(restartObject.GetComponent<CanvasGroup>(), restartPanel.GetComponent<RectTransform>(), theme.ModalEnterDuration);
            CreatePositionedText(restartPanel, "Subtitle", "YOUR CURRENT BOARD WILL BE CLEARED", 11f, TextAlignmentOptions.Center,
                new Vector2(0.09f, 0.61f), new Vector2(0.91f, 0.72f), theme.SecondaryText);
            restartConfirm = CreateButton(restartPanel, "ConfirmButton", "RESTART", rounded, theme, ButtonStyle.Danger, new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.51f));
            restartCancel = CreateButton(restartPanel, "CancelButton", "CANCEL", rounded, theme, ButtonStyle.Secondary, new Vector2(0.12f, 0.14f), new Vector2(0.88f, 0.31f));

            GameObject gameOverObject = BuildOverlay(root, "GameOverOverlay", "GAME OVER", rounded, theme, out GameObject gameOverPanel);
            gameOver = EnsureSingleComponent<GameOverView>(gameOverObject, null);
            gameOver.ConfigureOverlay(gameOverObject.GetComponent<CanvasGroup>(), gameOverPanel.GetComponent<RectTransform>(), theme.ModalEnterDuration);
            TMP_Text finalScore = CreatePositionedText(gameOverPanel, "FinalScore", "SCORE\n0", 26f, TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.75f), theme.PrimaryText);
            TMP_Text records = CreatePositionedText(gameOverPanel, "Records", "BEST 0   WEEK 0", 13f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.48f), new Vector2(0.94f, 0.57f), theme.SecondaryText);
            TMP_Text highest = CreatePositionedText(gameOverPanel, "Highest", "HIGHEST 0", 13f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.48f), theme.SecondaryText);
            TMP_Text record = CreatePositionedText(gameOverPanel, "RecordIndicator", "", 16f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.33f), new Vector2(0.94f, 0.41f), theme.Accent);
            gameOver.ConfigureScore(finalScore, records, highest, record);
            newGame = CreateButton(gameOverPanel, "NewGameButton", "NEW GAME", rounded, theme, ButtonStyle.Primary, new Vector2(0.12f, 0.16f), new Vector2(0.88f, 0.31f));
            gameOverSettings = CreateButton(gameOverPanel, "SettingsButton", "SETTINGS", rounded, theme, ButtonStyle.Secondary, new Vector2(0.12f, 0.035f), new Vector2(0.88f, 0.14f));

            GameObject settingsObject = BuildOverlay(root, "SettingsOverlay", "SETTINGS", rounded, theme, out GameObject settingsPanel, new Vector2(360f, 700f));
            settings = EnsureSingleComponent<SettingsView>(settingsObject, null);
            settings.ConfigureOverlay(settingsObject.GetComponent<CanvasGroup>(), settingsPanel.GetComponent<RectTransform>(), theme.ModalEnterDuration);
            settingsButtons = new Dictionary<string, Button>(StringComparer.Ordinal);
            float y = 0.77f;
            settingsButtons["FPS"] = CreateButton(settingsPanel, "FpsButton", "60 FPS", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.07f));
            TMP_Text fps = settingsButtons["FPS"].GetComponentInChildren<TMP_Text>(); y -= 0.085f;
            settingsButtons["Difficulty"] = CreateButton(settingsPanel, "DifficultyButton", "NEXT: NORMAL", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.07f));
            TMP_Text difficulty = settingsButtons["Difficulty"].GetComponentInChildren<TMP_Text>(); y -= 0.085f;
            settingsButtons["Shake"] = CreateButton(settingsPanel, "ShakeButton", "SCREEN SHAKE", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.07f)); y -= 0.085f;
            settingsButtons["Haptics"] = CreateButton(settingsPanel, "HapticsButton", "HAPTICS", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.07f)); y -= 0.085f;
            settingsButtons["Music"] = CreateButton(settingsPanel, "MusicButton", "MUSIC", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.07f)); y -= 0.085f;
            settingsButtons["Effects"] = CreateButton(settingsPanel, "EffectsButton", "EFFECTS", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + 0.07f)); y -= 0.085f;
            settingsButtons["MusicMinus"] = CreateButton(settingsPanel, "MusicMinus", "MUSIC -", rounded, theme, ButtonStyle.Ghost, new Vector2(0.08f, y), new Vector2(0.48f, y + 0.07f));
            settingsButtons["MusicPlus"] = CreateButton(settingsPanel, "MusicPlus", "MUSIC +", rounded, theme, ButtonStyle.Ghost, new Vector2(0.52f, y), new Vector2(0.92f, y + 0.07f)); y -= 0.085f;
            settingsButtons["EffectsMinus"] = CreateButton(settingsPanel, "EffectsMinus", "FX -", rounded, theme, ButtonStyle.Ghost, new Vector2(0.08f, y), new Vector2(0.48f, y + 0.07f));
            settingsButtons["EffectsPlus"] = CreateButton(settingsPanel, "EffectsPlus", "FX +", rounded, theme, ButtonStyle.Ghost, new Vector2(0.52f, y), new Vector2(0.92f, y + 0.07f));
            settingsButtons["Close"] = CreateButton(settingsPanel, "CloseButton", "CLOSE", rounded, theme, ButtonStyle.Primary, new Vector2(0.20f, 0.02f), new Vector2(0.80f, 0.085f));
            TMP_Text status = CreatePositionedText(settingsPanel, "StatusLabel", "SHAKE ON  HAPTICS ON\nMUSIC ON 70%  FX ON 100%", 10f,
                TextAlignmentOptions.Center, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.16f), theme.SecondaryText);
            settings.ConfigureLabels(fps, difficulty, status);
        }

        private static GameObject BuildOverlay(GameObject root, string name, string title, Sprite rounded, VisualTheme theme, out GameObject panel)
        { return BuildOverlay(root, name, title, rounded, theme, out panel, new Vector2(340f, 430f)); }

        private static GameObject BuildOverlay(GameObject root, string name, string title, Sprite rounded, VisualTheme theme, out GameObject panel, Vector2 panelSize)
        {
            GameObject overlay = EnsureChild(root, name, true, null); StretchToParent(overlay.GetComponent<RectTransform>());
            Image shade = EnsureSingleComponent<Image>(overlay, null); shade.color = theme.OverlayShade; shade.raycastTarget = true;
            EnsureSingleComponent<CanvasGroup>(overlay, null);
            panel = EnsureChild(overlay, "Panel", true, null);
            RectTransform panelRect = panel.GetComponent<RectTransform>(); panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f); panelRect.sizeDelta = panelSize; panelRect.anchoredPosition = Vector2.zero;
            Image panelImage = EnsureSingleComponent<Image>(panel, null); panelImage.sprite = rounded; panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(theme.SurfaceElevated.r, theme.SurfaceElevated.g, theme.SurfaceElevated.b, 0.985f);
            Outline modalOutline = EnsureSingleComponent<Outline>(panel, null);
            modalOutline.effectColor = new Color(theme.Accent.r, theme.Accent.g, theme.Accent.b, 0.34f);
            modalOutline.effectDistance = new Vector2(1.25f, -1.25f);
            modalOutline.useGraphicAlpha = true;
            Shadow modalShadow = EnsureSingleComponent<Shadow>(panel, null); modalShadow.effectColor = theme.Shadow; modalShadow.effectDistance = new Vector2(0f, -5f); modalShadow.useGraphicAlpha = true;
            GameObject accentLine = EnsureChild(panel, "AccentLine", true, null);
            SetAnchors(accentLine, new Vector2(0.36f, 0.785f), new Vector2(0.64f, 0.795f), Vector2.zero, Vector2.zero);
            Image accentImage = EnsureSingleComponent<Image>(accentLine, null);
            accentImage.sprite = null; accentImage.color = theme.Accent; accentImage.raycastTarget = false;
            TMP_Text titleText = CreatePositionedText(panel, "Title", title, theme.TitleFontSize + 5f, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.96f), theme.PrimaryText);
            titleText.fontStyle = FontStyles.Bold;
            titleText.characterSpacing = 1.5f;
            return overlay;
        }

        private static RectTransform CreateLayer(GameObject parent, string name, List<string> report)
        {
            GameObject layer = EnsureChild(parent, name, true, report);
            StretchToParent(layer.GetComponent<RectTransform>());
            return layer.GetComponent<RectTransform>();
        }

        private static Button CreateButton(GameObject parent, string name, string text, Sprite rounded, VisualTheme theme,
            ButtonStyle style, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject buttonObject = EnsureChild(parent, name, true, null);
            SetAnchors(buttonObject, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image image = EnsureSingleComponent<Image>(buttonObject, null); image.sprite = rounded; image.type = Image.Type.Sliced;
            Color normal = style == ButtonStyle.Primary ? theme.Accent :
                (style == ButtonStyle.Danger ? theme.Danger :
                (style == ButtonStyle.Ghost ? new Color(theme.ButtonFill.r, theme.ButtonFill.g, theme.ButtonFill.b, 0.58f) : theme.ButtonFill));
            image.color = normal;
            Shadow buttonShadow = EnsureSingleComponent<Shadow>(buttonObject, null);
            buttonShadow.effectColor = theme.Shadow; buttonShadow.effectDistance = new Vector2(0f, -2f); buttonShadow.useGraphicAlpha = true;
            Button button = EnsureSingleComponent<Button>(buttonObject, null); button.targetGraphic = image; button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, theme.Accent, 0.08f);
            colors.pressedColor = Color.Lerp(Color.white, theme.ButtonPressed, 0.26f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = theme.ButtonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            Navigation navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
            MobileButtonFeedback feedback = EnsureSingleComponent<MobileButtonFeedback>(buttonObject, null);
            feedback.Configure(buttonObject.GetComponent<RectTransform>(), theme.PressedScale);
            GameObject labelObject = EnsureChild(buttonObject, "Label", true, null); StretchToParent(labelObject.GetComponent<RectTransform>());
            Color labelColor = style == ButtonStyle.Primary ? theme.DarkTileText : theme.PrimaryText;
            TMP_Text label = EnsureText(labelObject, text, theme.ButtonFontSize, TextAlignmentOptions.Center, labelColor);
            label.fontStyle = FontStyles.Bold;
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
            if (_activeTheme != null && _activeTheme.PrimaryFont != null) text.font = _activeTheme.PrimaryFont;
            text.enableAutoSizing = true; text.fontSizeMin = Mathf.Max(8f, size * 0.55f); text.fontSizeMax = size;
            text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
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
            PlayerSettings.bundleVersion = "0.1.1";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            report.Add("Configured Android Portrait, IL2CPP, ARM64, API 26, version 0.1.1 (2).");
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
            T[] assignable = target.GetComponents<T>();
            T component = null;
            for (int i = 0; i < assignable.Length; i++)
            {
                if (assignable[i].GetType() != typeof(T)) continue;
                if (component == null) component = assignable[i];
                else
                {
                    UnityEngine.Object.DestroyImmediate(assignable[i]);
                    if (report != null) report.Add("Removed duplicate " + typeof(T).Name + " on " + target.name + ".");
                }
            }
            if (component == null)
            {
                component = target.AddComponent<T>();
                if (report != null) report.Add("Added " + typeof(T).Name + " to " + target.name + ".");
            }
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
