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
using UnityEngine.TextCore.LowLevel;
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
        public const string CircleSpritePath = "Assets/_NumberDrop/Art/Generated/CircleButton.png";
        public const string BackdropSpritePath = "Assets/_NumberDrop/Art/Generated/DeepNavyBackdrop.png";
        public const string DangerGradientSpritePath = "Assets/_NumberDrop/Art/Generated/DangerTopGradient.png";
        public const string DropTrailSpritePath = "Assets/_NumberDrop/Art/Generated/DropTrailGradient.png";
        public const string SoftGlowSpritePath = "Assets/_NumberDrop/Art/Generated/SoftGlowCircle.png";
        public const string ShockwaveRingSpritePath = "Assets/_NumberDrop/Art/Generated/ShockwaveRing.png";
        public const string IconBackSpritePath = "Assets/_NumberDrop/Art/Generated/IconBack.png";
        public const string IconRestartSpritePath = "Assets/_NumberDrop/Art/Generated/IconRestart.png";
        public const string IconUndoSpritePath = "Assets/_NumberDrop/Art/Generated/IconUndo.png";
        public const string IconCrownSpritePath = "Assets/_NumberDrop/Art/Generated/IconCrown.png";
        public const string IconHomeSpritePath = "Assets/_NumberDrop/Art/Generated/IconHome.png";
        public const string IconTrophySpritePath = "Assets/_NumberDrop/Art/Generated/IconTrophy.png";
        public const string IconGearSpritePath = "Assets/_NumberDrop/Art/Generated/IconGear.png";
        public const string IconSmileSpritePath = "Assets/_NumberDrop/Art/Generated/IconSmile.png";
        public const string HollowSquareSpritePath = "Assets/_NumberDrop/Art/Generated/HollowSquare.png";
        public const string TilePrestigeBorderSpritePath = "Assets/_NumberDrop/Art/Generated/TilePrestigeBorder.png";
        public const string UndoCircleSpritePath = "Assets/_NumberDrop/Art/Generated/UndoButtonCircle.png";
        public const string MenuHeaderBackdropSpritePath = "Assets/_NumberDrop/Art/Generated/MenuHeaderBackdrop.png";
        public const string MascotMaterialPath = "Assets/_NumberDrop/Art/Materials/MascotVectorSDF.mat";
        public const string MascotShaderName = "NumberDrop/MascotVectorSDF";
        public const string AppIconPath = "Assets/_NumberDrop/Art/Icons/AppIcon.png";
        public const string AppIconAdaptiveBgPath = "Assets/_NumberDrop/Art/Icons/AppIconAdaptiveBg.png";
        public const string AppIconAdaptiveFgPath = "Assets/_NumberDrop/Art/Icons/AppIconAdaptiveFg.png";
        public const string FontsFolder = "Assets/_NumberDrop/Fonts";
        public const string UiFontSourcePath = FontsFolder + "/Montserrat-Black.ttf";
        public const string DigitFontSourcePath = FontsFolder + "/Montserrat-Black.ttf";
        public const string UiFontAssetPath = FontsFolder + "/NumberDropUi SDF.asset";
        public const string DigitFontAssetPath = FontsFolder + "/NumberDropDigits SDF.asset";
        public const string SfxFolder = "Assets/_NumberDrop/Audio/SFX";
        private static VisualTheme _activeTheme;
        private static Sprite _dangerGradientSprite;
        private static Sprite _dropTrailSprite;
        private static Sprite _softGlowSprite;
        private static Sprite _shockwaveRingSprite;
        private static Sprite _iconBackSprite;
        private static Sprite _iconRestartSprite;
        private static Sprite _iconUndoSprite;
        private static Sprite _iconCrownSprite;
        private static Sprite _iconHomeSprite;
        private static Sprite _iconTrophySprite;
        private static Sprite _iconGearSprite;
        private static Sprite _iconSmileSprite;
        private static Sprite _hollowSquareSprite;
        private static Sprite _tilePrestigeBorderSprite;
        private static Sprite _undoCircleSprite;
        private static Sprite _menuHeaderBackdropSprite;
        private static Material _mascotMaterial;
        private static TMP_FontAsset _cleanBodyFont;

        private static bool _suppressDialogs;

        [MenuItem("Tools/Number Drop/Build or Repair Project")]
        public static void BuildAll()
        {
            List<string> report = new List<string>();
            EnsureFolders(report);
            EnsureTmpResources(report);
            GameConfig gameConfig = CreateDefaultConfigInternal(report);
            Sprite rounded = EnsureRoundedSprite(report);
            Sprite tileSprite = EnsureTileSprite(report);
            Sprite circle = EnsureCircleSprite(report);
            Sprite backdrop = EnsureBackdropSprite(report);
            _dangerGradientSprite = EnsureDangerGradientSprite(report);
            _dropTrailSprite = EnsureDropTrailSprite(report);
            _softGlowSprite = EnsureSoftGlowSprite(report);
            _shockwaveRingSprite = EnsureShockwaveRingSprite(report);
            _iconBackSprite = EnsureBackIconSprite(report);
            _iconRestartSprite = EnsureRestartIconSprite(report);
            _iconUndoSprite = EnsureUndoIconSprite(report);
            _iconCrownSprite = EnsureCrownIconSprite(report);
            _iconHomeSprite = EnsureHomeIconSprite(report);
            _iconTrophySprite = EnsureTrophyIconSprite(report);
            _iconGearSprite = EnsureGearIconSprite(report);
            _iconSmileSprite = EnsureSmileIconSprite(report);
            _hollowSquareSprite = EnsureHollowSquareSprite(report);
            _tilePrestigeBorderSprite = EnsureTilePrestigeBorderSprite(report);
            _undoCircleSprite = EnsureUndoCircleSprite(report);
            _menuHeaderBackdropSprite = EnsureMenuHeaderBackdropSprite(report);
            _mascotMaterial = EnsureMascotMaterial(report);
            _cleanBodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            EnsureAudioClips(gameConfig.Audio, report);
            TileView tilePrefab = BuildTilePrefab(tileSprite, gameConfig.VisualTheme, report);
            BuildBootScene(gameConfig, report);
            BuildGameScene(gameConfig, tilePrefab, rounded, tileSprite, circle, backdrop, report);
            ConfigureBuildSettings(report);
            ConfigurePlayerSettings(report);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string message = "Number Drop setup completed.\n\n" + string.Join("\n", report.ToArray());
            Debug.Log(message);
            if (!UnityEngine.Application.isBatchMode && !_suppressDialogs)
                EditorUtility.DisplayDialog("Number Drop", message, "OK");
        }

        public static void BuildAllUnattended()
        {
            _suppressDialogs = true;
            try
            {
                BuildAll();
            }
            finally
            {
                _suppressDialogs = false;
            }
        }

        public static void BuildValidateAndCaptureUnattended()
        {
            _suppressDialogs = true;
            try
            {
                BuildAll();
                NumberDropProjectValidator.ValidateAllBatch();
                NumberDropVisualValidation.CaptureReferenceComparisonBatch();
                NumberDropVisualValidation.CaptureScreenshotsBatch();
            }
            finally
            {
                _suppressDialogs = false;
            }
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
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Screenshots/FlatStagingAudioUndoV3", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Screenshots/ReferenceRedesignV4", report);
            EnsureAssetFolder("Assets/_NumberDrop/Documentation/Video", report);
            EnsureAssetFolder("Assets/_NumberDrop/Prefabs", report);
            EnsureAssetFolder("Assets/_NumberDrop/Art/Generated", report);
            EnsureAssetFolder("Assets/_NumberDrop/Art/Icons", report);
            EnsureAssetFolder("Assets/_NumberDrop/Art/Materials", report);
            EnsureAssetFolder("Assets/_NumberDrop/Shaders", report);
            EnsureAssetFolder(FontsFolder, report);
            EnsureAssetFolder("Assets/_NumberDrop/Audio", report);
            EnsureAssetFolder(SfxFolder, report);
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
            board.SetDimensions(GameRules.DefaultColumns, GameRules.DefaultRows);
            board.ApplyVisualDefaults();
            animation.ApplyDefaults();
            visual.ApplyDefaults();
            audio.ApplyDefaults();
            TMP_FontAsset uiFont = EnsureBakedFontAsset(UiFontSourcePath, UiFontAssetPath, "NumberDropUi SDF", false, report);
            TMP_FontAsset digitFont = EnsureBakedFontAsset(DigitFontSourcePath, DigitFontAssetPath, "NumberDropDigits SDF", true, report);
            TMP_FontAsset fallbackFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            visual.SetFonts(uiFont != null ? uiFont : fallbackFont, digitFont != null ? digitFont : (uiFont != null ? uiFont : fallbackFont));
            visual.SetPrimaryFontIfMissing(fallbackFont);
            EditorUtility.SetDirty(board);
            EditorUtility.SetDirty(animation);
            EditorUtility.SetDirty(visual);
            EditorUtility.SetDirty(audio);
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
            const int width = 32;
            const int height = 32;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            Color baseColor = new Color(0.0902f, 0.0941f, 0.1098f, 1f); // #17181C clean matte charcoal
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    texture.SetPixel(x, y, baseColor);
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(BackdropSpritePath), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(BackdropSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(BackdropSpritePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 128;
                importer.SaveAndReimport();
            }
            report.Add("Created clean matte charcoal reference backdrop (#17181C).");
            return AssetDatabase.LoadAssetAtPath<Sprite>(BackdropSpritePath);
        }

        private static TMP_FontAsset EnsureBakedFontAsset(
            string ttfAssetPath,
            string fontAssetPath,
            string displayName,
            bool styleTileDigits,
            List<string> report)
        {
            const string glyphs =
                "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
                "ÁÉÍÓÚÜÑáéíóúüñ¿¡.,:;!?%+-×/()<>•·—'\" ";

            AssetDatabase.ImportAsset(ttfAssetPath, ImportAssetOptions.ForceSynchronousImport);
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfAssetPath);
            if (sourceFont == null)
            {
                report.Add("Source font not found at " + ttfAssetPath + "; falling back.");
                return null;
            }

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontAssetPath);
            bool matchesSource = existing != null &&
                existing.sourceFontFile == sourceFont &&
                existing.atlasTexture != null &&
                existing.material != null &&
                existing.characterTable != null &&
                existing.characterTable.Count >= 60;
            if (matchesSource)
            {
                ApplyFontMaterialStyle(existing.material, styleTileDigits);
                EditorUtility.SetDirty(existing.material);
                EditorUtility.SetDirty(existing);
                report.Add("Verified baked TMP font asset " + fontAssetPath + ".");
                return existing;
            }

            if (existing != null) AssetDatabase.DeleteAsset(fontAssetPath);

            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                72,
                8,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                false);
            if (created == null)
            {
                report.Add("Failed to create TMP font asset from " + ttfAssetPath + ".");
                return null;
            }

            created.name = displayName;
            string missing;
            created.TryAddCharacters(glyphs, out missing);
            created.atlasPopulationMode = AtlasPopulationMode.Static;
            Texture2D atlas = created.atlasTexture;
            if (atlas != null) atlas.name = displayName + " Atlas";
            Material mat = created.material;
            if (mat != null)
            {
                mat.name = displayName + " Material";
                if (atlas != null) mat.mainTexture = atlas;
                ApplyFontMaterialStyle(mat, styleTileDigits);
            }

            AssetDatabase.CreateAsset(created, fontAssetPath);
            if (atlas != null) AssetDatabase.AddObjectToAsset(atlas, created);
            if (mat != null) AssetDatabase.AddObjectToAsset(mat, created);
            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(fontAssetPath, ImportAssetOptions.ForceSynchronousImport);
            report.Add("Created baked SDF TMP font asset " + fontAssetPath + " (" + created.characterTable.Count + " glyphs).");
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontAssetPath);
        }

        private static void ApplyFontMaterialStyle(Material mat, bool styleTileDigits)
        {
            if (mat == null) return;
            if (styleTileDigits)
            {
                mat.EnableKeyword("OUTLINE_ON");
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.06f, 0.07f, 0.10f, 0.22f));
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.055f);
                mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.05f);
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.02f, 0.03f, 0.06f, 0.25f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.32f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.04f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.24f);
            }
            else
            {
                mat.DisableKeyword("OUTLINE_ON");
                mat.DisableKeyword("UNDERLAY_ON");
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            }
        }

        private static Sprite SaveGeneratedSprite(string path, Texture2D texture, float ppu, bool clamp = true)
        {
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite EnsureDangerGradientSprite(List<string> report)
        {
            const int w = 4;
            const int h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color red = new Color(0.32f, 0.10f, 0.13f, 1f);
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1); // 0 = bottom, 1 = top
                float a = Mathf.Pow(t, 1.65f) * 0.36f;
                Color c = new Color(red.r, red.g, red.b, a);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            report.Add("Generated smooth subtle maroon danger top gradient sprite.");
            return SaveGeneratedSprite(DangerGradientSpritePath, tex, 64f);
        }

        private static Sprite EnsureDropTrailSprite(List<string> report)
        {
            const int w = 4;
            const int h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float t = 1f - y / (float)(h - 1); // 1 at bottom (tile edge), 0 at top
                // Lush gentle fade all the way up the trail, with a soft feather in the top 14%.
                float feather = t < 0.14f ? (t / 0.14f) : 1f;
                float a = Mathf.Pow(t, 0.95f) * feather;
                Color c = new Color(1f, 1f, 1f, a);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            report.Add("Generated vertical drop trail gradient sprite.");
            return SaveGeneratedSprite(DropTrailSpritePath, tex, 64f);
        }

        private static Sprite EnsureSoftGlowSprite(List<string> report)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxR = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            report.Add("Generated soft radial glow sprite for merge bloom.");
            return SaveGeneratedSprite(SoftGlowSpritePath, tex, size);
        }

        private static Sprite EnsureShockwaveRingSprite(List<string> report)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float ringR = size * 0.40f;
            float ringHalfW = size * 0.045f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), center);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - ringR) / ringHalfW);
                    float halo = Mathf.Clamp01(1f - Mathf.Abs(r - ringR) / (size * 0.13f)) * 0.45f;
                    float a = Mathf.Clamp01(ring * ring + halo * halo);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            report.Add("Generated golden shockwave ring sprite for COMBO xN!.");
            return SaveGeneratedSprite(ShockwaveRingSpritePath, tex, size);
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        private static float TriangleEdgeDistance(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(DistanceToSegment(p, a, b), Mathf.Min(DistanceToSegment(p, b, c), DistanceToSegment(p, c, a)));
            return PointInTriangle(p, a, b, c) ? -d : d;
        }

        private static Sprite EnsureBackIconSprite(List<string> report)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 tip = new Vector2(19f, 32f);
            Vector2 top = new Vector2(41f, 51f);
            Vector2 bot = new Vector2(41f, 13f);
            const float halfStroke = 5.4f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Min(DistanceToSegment(p, tip, top), DistanceToSegment(p, tip, bot));
                    float a = Mathf.Clamp01(halfStroke + 0.7f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            report.Add("Generated bold crisp back chevron icon sprite.");
            return SaveGeneratedSprite(IconBackSpritePath, tex, size);
        }

        private static Sprite EnsureRestartIconSprite(List<string> report)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(32f, 32f);
            const float ringR = 17.5f;
            const float halfStroke = 4.2f;
            // Exact reference orientation: counter-clockwise arc from 226 deg -> 270 -> 0 -> 90 -> 178 deg,
            // with the bold arrowhead at 178 deg (9 o'clock) pointing straight DOWN and open gap at 182..226 deg.
            float headAngle = 178f * Mathf.Deg2Rad;
            Vector2 headBase = center + new Vector2(Mathf.Cos(headAngle), Mathf.Sin(headAngle)) * ringR;
            Vector2 tangentCcw = new Vector2(-Mathf.Sin(headAngle), Mathf.Cos(headAngle)); // points straight down at 180 deg!
            Vector2 radial = new Vector2(Mathf.Cos(headAngle), Mathf.Sin(headAngle));
            Vector2 triA = headBase + tangentCcw * 11.5f;
            Vector2 triB = headBase - tangentCcw * 3.0f + radial * 9.5f;
            Vector2 triC = headBase - tangentCcw * 3.0f - radial * 9.5f;
            float gapStart = 178f;
            float gapEnd = 226f;
            Vector2 capEnd = center + new Vector2(Mathf.Cos(gapEnd * Mathf.Deg2Rad), Mathf.Sin(gapEnd * Mathf.Deg2Rad)) * ringR;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 v = p - center;
                    float r = v.magnitude;
                    float deg = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                    if (deg < 0f) deg += 360f;
                    bool inGap = deg > gapStart && deg < gapEnd;
                    float dArc = !inGap ? Mathf.Abs(r - ringR) : 99f;
                    float dRing = Mathf.Min(dArc, Vector2.Distance(p, capEnd)) - halfStroke;
                    float dTri = TriangleEdgeDistance(p, triA, triB, triC) - 0.6f;
                    float d = Mathf.Min(dRing, dTri);
                    float a = Mathf.Clamp01(0.75f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            report.Add("Generated exact counter-clockwise reference restart arrow icon sprite.");
            return SaveGeneratedSprite(IconRestartSpritePath, tex, size);
        }

        private static Sprite EnsureUndoIconSprite(List<string> report)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            // Sleek reference U-turn arrow with crisp open inner loop
            const float halfStroke = 3.0f;
            Vector2 arcCenter = new Vector2(38.5f, 30.0f);
            const float arcR = 12.5f;
            Vector2 topStart = new Vector2(18.5f, 42.5f);
            Vector2 topEnd = new Vector2(38.5f, 42.5f);
            Vector2 botStart = new Vector2(18.5f, 17.5f);
            Vector2 botEnd = new Vector2(38.5f, 17.5f);
            Vector2 headTip = new Vector2(11.0f, 42.5f);
            Vector2 headTop = new Vector2(22.0f, 52.5f);
            Vector2 headBot = new Vector2(22.0f, 32.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dTop = DistanceToSegment(p, topStart, topEnd) - halfStroke;
                    float dBot = DistanceToSegment(p, botStart, botEnd) - halfStroke;
                    float dArc = 99f;
                    if (p.x >= arcCenter.x)
                        dArc = Mathf.Abs(Vector2.Distance(p, arcCenter) - arcR) - halfStroke;
                    float dHead = Mathf.Min(
                        DistanceToSegment(p, headTip, headTop),
                        DistanceToSegment(p, headTip, headBot)) - halfStroke;
                    float d = Mathf.Min(Mathf.Min(dTop, dBot), Mathf.Min(dArc, dHead));
                    float a = Mathf.Clamp01(0.75f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            report.Add("Generated sleek reference U-turn undo arrow icon sprite.");
            return SaveGeneratedSprite(IconUndoSpritePath, tex, size);
        }

        private static Sprite EnsureCrownIconSprite(List<string> report)
        {
            const int w = 64;
            const int h = 48;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside =
                        (p.x >= 10f && p.x <= 54f && p.y >= 8f && p.y <= 18f) ||
                        PointInTriangle(p, new Vector2(10f, 16f), new Vector2(12f, 38f), new Vector2(27f, 16f)) ||
                        PointInTriangle(p, new Vector2(20f, 16f), new Vector2(32f, 42f), new Vector2(44f, 16f)) ||
                        PointInTriangle(p, new Vector2(37f, 16f), new Vector2(52f, 38f), new Vector2(54f, 16f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, inside ? 1f : 0f));
                }
            }
            report.Add("Generated crown watermark sprite.");
            return SaveGeneratedSprite(IconCrownSpritePath, tex, 64f);
        }

        private static Sprite EnsureHomeIconSprite(List<string> report)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 roofTop = new Vector2(32f, 52f);
            Vector2 roofLeft = new Vector2(10f, 33f);
            Vector2 roofRight = new Vector2(54f, 33f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    bool roof = PointInTriangle(p, roofTop, roofLeft, roofRight);
                    bool body = p.x >= 16f && p.x <= 48f && p.y >= 12f && p.y <= 35f;
                    bool door = p.x >= 27f && p.x <= 37f && p.y >= 12f && p.y <= 25f;
                    bool filled = (roof || body) && !door;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, filled ? 1f : 0f));
                }
            }
            report.Add("Generated crisp home icon sprite.");
            return SaveGeneratedSprite(IconHomeSpritePath, tex, size);
        }

        private static Sprite EnsureTrophyIconSprite(List<string> report)
        {
            const int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    bool cupTop = p.x >= 13f && p.x <= 35f && p.y >= 24f && p.y <= 40f;
                    bool cupBowl = Vector2.Distance(p, new Vector2(24f, 26f)) <= 11f && p.y <= 26f;
                    bool stem = p.x >= 21f && p.x <= 27f && p.y >= 11f && p.y <= 18f;
                    bool baseFoot = p.x >= 15f && p.x <= 33f && p.y >= 7f && p.y <= 12f;
                    bool leftHandle = Mathf.Abs(Vector2.Distance(p, new Vector2(13f, 32f)) - 5.5f) <= 1.8f && p.x <= 13f;
                    bool rightHandle = Mathf.Abs(Vector2.Distance(p, new Vector2(35f, 32f)) - 5.5f) <= 1.8f && p.x >= 35f;
                    bool filled = cupTop || cupBowl || stem || baseFoot || leftHandle || rightHandle;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, filled ? 1f : 0f));
                }
            }
            report.Add("Generated crisp trophy icon sprite.");
            return SaveGeneratedSprite(IconTrophySpritePath, tex, size);
        }

        private static Sprite EnsureGearIconSprite(List<string> report)
        {
            // Bold chunky 6-tooth arcade gear matching reference menu header
            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float aSum = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            Vector2 p = new Vector2(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f) - center;
                            float r = p.magnitude;
                            float angle = Mathf.Atan2(p.y, p.x);
                            // 6 chunky rounded rectangular teeth
                            float toothAngle = Mathf.Repeat(angle + Mathf.PI / 6f, Mathf.PI / 3f) - Mathf.PI / 6f;
                            float cosT = Mathf.Cos(toothAngle);
                            float sinT = Mathf.Abs(Mathf.Sin(toothAngle));
                            float px = r * cosT;
                            float py = r * sinT;
                            // Rounded tooth box: x in [20..38], |y| <= 8.5, corner r = 4.2
                            float dx = Mathf.Max(px - 34.5f, 0f);
                            float dy = Mathf.Max(py - 5.2f, 0f);
                            float dTooth = Mathf.Sqrt(dx * dx + dy * dy) - 4.2f;
                            if (px < 20f) dTooth = 99f;
                            float dBody = r - 28.5f;
                            float dOuter = Mathf.Min(dBody, dTooth);
                            float outerAlpha = Mathf.Clamp01(0.75f - dOuter);
                            float holeAlpha = Mathf.Clamp01(r - 12.2f);
                            aSum += Mathf.Min(outerAlpha, holeAlpha);
                        }
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, aSum * 0.25f));
                }
            }
            report.Add("Generated bold 6-tooth arcade settings gear icon sprite.");
            return SaveGeneratedSprite(IconGearSpritePath, tex, size);
        }

        private static Sprite EnsureMenuHeaderBackdropSprite(List<string> report)
        {
            // Subtle dark-teal scrim with softly blurred colorful Number Drop tile silhouettes (matches reference header)
            const int w = 256;
            const int h = 192;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color topBg = new Color(0.086f, 0.137f, 0.165f, 1f);    // #16232A
            Color botBg = new Color(0.114f, 0.149f, 0.173f, 1f);    // #1D262C

            // Soft translucent tile blocks in background mosaic (x0, y0, x1, y1, color, alpha)
            Vector4[] rects =
            {
                new Vector4( 80f, 108f, 148f, 176f), // purple 4 (upper mid)
                new Vector4( 78f,  34f, 148f, 102f), // warm peach 64 (lower mid)
                new Vector4(154f,  60f, 224f, 128f), // green 16 (right)
                new Vector4(230f,  20f, 260f,  92f), // green edge
                new Vector4(  4f,  10f,  72f,  32f), // cyan bottom-left sliver
                new Vector4( 78f,   0f, 148f,  28f), // coral bottom-mid sliver
                new Vector4(154f,   0f, 224f,  28f), // yellow bottom-right sliver
                new Vector4(230f,   0f, 260f,  28f)  // cyan edge sliver
            };
            Color[] colors =
            {
                new Color(0.46f, 0.36f, 0.72f, 0.13f),
                new Color(0.86f, 0.56f, 0.32f, 0.14f),
                new Color(0.32f, 0.68f, 0.34f, 0.12f),
                new Color(0.28f, 0.64f, 0.38f, 0.10f),
                new Color(0.24f, 0.62f, 0.86f, 0.16f),
                new Color(0.86f, 0.34f, 0.36f, 0.16f),
                new Color(0.92f, 0.72f, 0.14f, 0.16f),
                new Color(0.22f, 0.56f, 0.78f, 0.15f)
            };

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                Color rowBase = Color.Lerp(botBg, topBg, ny);
                for (int x = 0; x < w; x++)
                {
                    Color c = rowBase;
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    for (int i = 0; i < rects.Length; i++)
                    {
                        Vector4 r = rects[i];
                        const float corner = 10f;
                        float cx = Mathf.Clamp(p.x, r.x + corner, r.z - corner);
                        float cy = Mathf.Clamp(p.y, r.y + corner, r.w - corner);
                        float d = Vector2.Distance(p, new Vector2(cx, cy)) - corner;
                        // Soft 4px Gaussian-like feather
                        float mask = Mathf.Clamp01((2.5f - d) / 5.0f);
                        if (mask > 0f)
                        {
                            float a = colors[i].a * mask;
                            c = Color.Lerp(c, new Color(colors[i].r, colors[i].g, colors[i].b, 1f), a);
                        }
                    }
                    // Subtle top vignette so title stays ultra crisp
                    float topShade = Mathf.SmoothStep(0.75f, 1.0f, ny) * 0.22f;
                    c = Color.Lerp(c, new Color(0.06f, 0.08f, 0.10f, 1f), topShade);
                    tex.SetPixel(x, y, c);
                }
            }
            report.Add("Generated subtle blurred tile-mosaic header backdrop sprite.");
            return SaveGeneratedSprite(MenuHeaderBackdropSpritePath, tex, 64f);
        }

        private static Sprite EnsureMascotSprite(string path, int difficultyMode, List<string> report)
        {
            // 256x256 4x-supersampled SDF vector mascot emblem matching reference Easy/Medium/Hard icons pixel-for-pixel
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color haloColor = new Color(0.220f, 0.216f, 0.231f, 1f);   // #38373B thick outer gray silhouette
            Color blackColor = new Color(0.012f, 0.012f, 0.020f, 1f);  // #030305 bold inner stroke & features
            Color faceColor = difficultyMode == 0
                ? StartMenuView.EasyColor
                : (difficultyMode == 1 ? StartMenuView.MediumColor : StartMenuView.HardColor);

            // Normalized coordinate space: [-1, 1] x [-1, 1], center slightly lowered on Hard so horns fit cleanly
            Vector2 headCenter = difficultyMode == 2 ? new Vector2(0f, -0.07f) : Vector2.zero;
            const float rFace = 0.54f;
            const float rBlack = 0.69f;
            const float rHalo = 0.86f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color accum = Color.clear;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float u = ((x + 0.25f + sx * 0.5f) / size) * 2f - 1f;
                            float v = ((y + 0.25f + sy * 0.5f) / size) * 2f - 1f;
                            Vector2 p = new Vector2(u, v) - headCenter;

                            // 1. Head + optional demon horns SDF
                            float dHeadFace = p.magnitude - rFace;
                            float dHeadBlack = p.magnitude - rBlack;
                            float dHeadHalo = p.magnitude - rHalo;

                            if (difficultyMode == 2)
                            {
                                // Symmetrical chunky curved demon horns extending up-outward at +-43 deg
                                Vector2 pm = new Vector2(Mathf.Abs(p.x), p.y);
                                // Two-segment gently curved horn capsule
                                float dHorn1 = DistanceToSegment(pm, new Vector2(0.34f, 0.36f), new Vector2(0.54f, 0.56f)) - 0.155f;
                                float dHorn2 = DistanceToSegment(pm, new Vector2(0.54f, 0.56f), new Vector2(0.65f, 0.72f)) - 0.130f;
                                float dHornBlack = Mathf.Min(dHorn1, dHorn2);
                                float dHornHalo = dHornBlack - 0.155f;
                                dHeadBlack = Mathf.Min(dHeadBlack, dHornBlack);
                                dHeadHalo = Mathf.Min(dHeadHalo, dHornHalo);
                            }

                            // Soft anti-alias edge width
                            const float aa = 0.012f;
                            float haloMask = Mathf.Clamp01(0.5f - dHeadHalo / aa);
                            if (haloMask <= 0f) continue;

                            Color sample = new Color(haloColor.r, haloColor.g, haloColor.b, haloMask);
                            float blackMask = Mathf.Clamp01(0.5f - dHeadBlack / aa);
                            if (blackMask > 0f)
                                sample = Color.Lerp(sample, new Color(blackColor.r, blackColor.g, blackColor.b, haloMask), blackMask);

                            float faceMask = Mathf.Clamp01(0.5f - dHeadFace / aa);
                            if (faceMask > 0f)
                            {
                                Color fCol = faceColor;
                                // Draw expressive eyes, eyelids, glints, and mouth inside the face
                                Vector2 pm = new Vector2(Mathf.Abs(p.x), p.y);

                                if (difficultyMode == 0)
                                {
                                    // EASY: cute big round eyes with soft smile cheek cutout + large white specular catchlights + tilted happy open grin
                                    float dEye = Vector2.Distance(pm, new Vector2(0.225f, 0.055f)) - 0.150f;
                                    // Soft happy cheek indentation under eye
                                    float dCheek = Vector2.Distance(pm, new Vector2(0.235f, -0.145f)) - 0.115f;
                                    float eyeMask = Mathf.Clamp01(0.5f - Mathf.Max(dEye, -dCheek) / aa);
                                    fCol = Color.Lerp(fCol, blackColor, eyeMask);

                                    // Big crisp white eye catchlight + secondary sparkle
                                    float dGlint1 = Vector2.Distance(p, new Vector2(-0.185f, 0.105f)) - 0.048f;
                                    float dGlint2 = Vector2.Distance(p, new Vector2( 0.265f, 0.105f)) - 0.048f;
                                    float dGlint3 = Vector2.Distance(p, new Vector2(-0.265f, 0.035f)) - 0.020f;
                                    float dGlint4 = Vector2.Distance(p, new Vector2( 0.185f, 0.035f)) - 0.020f;
                                    float glintMask = Mathf.Clamp01(0.5f - Mathf.Min(Mathf.Min(dGlint1, dGlint2), Mathf.Min(dGlint3, dGlint4)) / aa) * eyeMask;
                                    fCol = Color.Lerp(fCol, Color.white, glintMask);

                                    // Cute asymmetric tilted D-grin
                                    Vector2 mp = p - new Vector2(-0.04f, -0.21f);
                                    float ca = Mathf.Cos(0.20f); float sa = Mathf.Sin(0.20f);
                                    Vector2 mr = new Vector2(mp.x * ca - mp.y * sa, mp.x * sa + mp.y * ca);
                                    float dSmileArc = Vector2.Distance(mr, new Vector2(0f, 0.10f)) - 0.21f;
                                    float dSmileInner = 0.12f - Vector2.Distance(mr, new Vector2(0f, 0.12f));
                                    float dSmileTop = mr.y - 0.025f;
                                    float dSmileSide = Mathf.Abs(mr.x) - 0.175f;
                                    float dMouth = Mathf.Max(Mathf.Max(dSmileArc, dSmileInner), Mathf.Max(dSmileTop, dSmileSide));
                                    float mouthMask = Mathf.Clamp01(0.5f - dMouth / aa);
                                    fCol = Color.Lerp(fCol, blackColor, mouthMask);
                                }
                                else if (difficultyMode == 1)
                                {
                                    // MEDIUM: determined half-moon eyes sliced by confident slightly-angled brows + glints + bold confident smirk
                                    float dEye = Vector2.Distance(pm, new Vector2(0.220f, 0.045f)) - 0.155f;
                                    float lidLine = pm.y - (0.045f + 0.22f * pm.x); // gently angled inward V-brow
                                    float eyeMask = Mathf.Clamp01(0.5f - Mathf.Max(dEye, lidLine) / aa);
                                    fCol = Color.Lerp(fCol, blackColor, eyeMask);

                                    float dGlintL = Vector2.Distance(p, new Vector2(-0.265f, 0.085f)) - 0.042f;
                                    float dGlintR = Vector2.Distance(p, new Vector2( 0.185f, 0.085f)) - 0.042f;
                                    float glintMask = Mathf.Clamp01(0.5f - Mathf.Min(dGlintL, dGlintR) / aa) * eyeMask;
                                    fCol = Color.Lerp(fCol, Color.white, glintMask);

                                    // Bold thick slightly-curved confident mouth
                                    float dMouth = Mathf.Abs(Vector2.Distance(p, new Vector2(0f, 0.18f)) - 0.44f) - 0.050f;
                                    float dMouthCap = Mathf.Max(dMouth, Mathf.Abs(p.x) - 0.155f);
                                    float dEnds = Mathf.Min(
                                        Vector2.Distance(p, new Vector2(-0.155f, -0.232f)),
                                        Vector2.Distance(p, new Vector2( 0.155f, -0.232f))) - 0.050f;
                                    float mouthMask = Mathf.Clamp01(0.5f - Mathf.Min(dMouthCap, dEnds) / aa);
                                    fCol = Color.Lerp(fCol, blackColor, mouthMask);
                                }
                                else
                                {
                                    // HARD: fierce V-angled eyebrows slicing chunky black eyes + clear white glints + cocky tilted devil smirk
                                    float dEye = Vector2.Distance(pm, new Vector2(0.220f, 0.015f)) - 0.165f;
                                    float lidLine = pm.y - (0.042f + 0.42f * pm.x); // sharp devil V-angle leaving chunky full eyes!
                                    float eyeMask = Mathf.Clamp01(0.5f - Mathf.Max(dEye, lidLine) / aa);
                                    fCol = Color.Lerp(fCol, blackColor, eyeMask);

                                    float dGlintL = Vector2.Distance(p, new Vector2(-0.270f, 0.068f)) - 0.044f;
                                    float dGlintR = Vector2.Distance(p, new Vector2( 0.180f, 0.068f)) - 0.044f;
                                    float glintMask = Mathf.Clamp01(0.5f - Mathf.Min(dGlintL, dGlintR) / aa) * eyeMask;
                                    fCol = Color.Lerp(fCol, Color.white, glintMask);

                                    // Cocky tilted devil smirk rising to the right
                                    Vector2 mp = p - new Vector2(0.06f, -0.235f);
                                    float ca = Mathf.Cos(-0.30f); float sa = Mathf.Sin(-0.30f);
                                    Vector2 mr = new Vector2(mp.x * ca - mp.y * sa, mp.x * sa + mp.y * ca);
                                    float dMouth = Mathf.Abs(Vector2.Distance(mr, new Vector2(0f, 0.24f)) - 0.26f) - 0.052f;
                                    float dMouthClip = Mathf.Max(dMouth, Mathf.Abs(mr.x) - 0.145f);
                                    float dCaps = Mathf.Min(
                                        Vector2.Distance(mr, new Vector2(-0.145f, 0.024f)),
                                        Vector2.Distance(mr, new Vector2( 0.145f, 0.024f))) - 0.052f;
                                    float mouthMask = Mathf.Clamp01(0.5f - Mathf.Min(dMouthClip, dCaps) / aa);
                                    fCol = Color.Lerp(fCol, blackColor, mouthMask);
                                }

                                sample = Color.Lerp(sample, new Color(fCol.r, fCol.g, fCol.b, haloMask), faceMask);
                            }

                            accum += sample;
                        }
                    }
                    tex.SetPixel(x, y, accum * 0.25f);
                }
            }
            report.Add("Generated 256x256 SDF vector mascot sprite: " + Path.GetFileName(path) + ".");
            return SaveGeneratedSprite(path, tex, size);
        }

        private static Sprite EnsureSmileIconSprite(List<string> report)
        {
            const int w = 64;
            const int h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Vector2 arcCenter = new Vector2(32f, 36f);
            const float arcR = 24f;
            const float halfThick = 4.6f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dx = Mathf.Abs(p.x - 32f);
                    float dArc = Mathf.Abs(Vector2.Distance(p, arcCenter) - arcR) - halfThick;
                    Vector2 leftCap = new Vector2(14f, 19.5f);
                    Vector2 rightCap = new Vector2(50f, 19.5f);
                    float d = dx <= 18f
                        ? dArc
                        : Mathf.Min(Vector2.Distance(p, leftCap), Vector2.Distance(p, rightCap)) - halfThick;
                    float a = p.y <= 24f ? Mathf.Clamp01(0.85f - d) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            report.Add("Generated crisp mascot smile icon sprite.");
            return SaveGeneratedSprite(IconSmileSpritePath, tex, 64f);
        }

        private static Sprite EnsureHollowSquareSprite(List<string> report)
        {
            const int size = 64;
            const float radius = 10f;
            const float border = 7.5f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float cx = Mathf.Clamp(p.x, radius, size - radius);
                    float cy = Mathf.Clamp(p.y, radius, size - radius);
                    float outerDist = Vector2.Distance(p, new Vector2(cx, cy)) - radius;
                    float outerAlpha = Mathf.Clamp01(0.75f - outerDist);

                    float innerMargin = border;
                    float innerR = Mathf.Max(2f, radius - border * 0.65f);
                    float icx = Mathf.Clamp(p.x, innerMargin + innerR, size - innerMargin - innerR);
                    float icy = Mathf.Clamp(p.y, innerMargin + innerR, size - innerMargin - innerR);
                    float innerDist = Vector2.Distance(p, new Vector2(icx, icy)) - innerR;
                    float holeAlpha = Mathf.Clamp01(innerDist + 0.75f);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Min(outerAlpha, holeAlpha)));
                }
            }
            report.Add("Generated crisp hollow rounded square particle sprite for Game Over.");
            return SaveGeneratedSprite(HollowSquareSpritePath, tex, size);
        }

        private static Sprite EnsureTilePrestigeBorderSprite(List<string> report)
        {
            const int size = VisualTheme.TileSpriteSizePixels;
            const float radius = VisualTheme.TileCornerRadiusPixels + 2f;
            const float border = 5.4f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float cx = Mathf.Clamp(p.x, radius, size - radius);
                    float cy = Mathf.Clamp(p.y, radius, size - radius);
                    float outerDist = Vector2.Distance(p, new Vector2(cx, cy)) - radius;
                    float outerAlpha = Mathf.Clamp01(0.70f - outerDist);

                    float innerR = Mathf.Max(2f, radius - border);
                    float icx = Mathf.Clamp(p.x, border + innerR, size - border - innerR);
                    float icy = Mathf.Clamp(p.y, border + innerR, size - border - innerR);
                    float innerDist = Vector2.Distance(p, new Vector2(icx, icy)) - innerR;
                    float holeAlpha = Mathf.Clamp01(innerDist + 0.70f);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Min(outerAlpha, holeAlpha)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(TilePrestigeBorderSpritePath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(TilePrestigeBorderSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(TilePrestigeBorderSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size;
            importer.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            report.Add("Generated crisp 9-sliced white prestige border sprite for 1024+ tiles.");
            return AssetDatabase.LoadAssetAtPath<Sprite>(TilePrestigeBorderSpritePath);
        }

        private static Sprite EnsureUndoCircleSprite(List<string> report)
        {
            const int size = 64;
            const float radius = 31f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            Vector2 innerShift = new Vector2(size * 0.5f, size * 0.5f + 4.2f);
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float distOuter = Vector2.Distance(p, center);
                    float alpha = Mathf.Clamp01(radius + 0.75f - distOuter);
                    float distTopCap = Vector2.Distance(p, innerShift);
                    float rimMask = Mathf.Clamp01((distTopCap - (radius - 2.2f)) / 2.6f);
                    float shade = Mathf.Lerp(1.0f, 0.84f, rimMask);
                    float greenWarm = Mathf.Lerp(1.0f, 0.79f, rimMask);
                    tex.SetPixel(x, y, new Color(shade, greenWarm, shade * 0.90f, alpha));
                }
            }
            report.Add("Generated 3D bottom-rimmed circle sprite for Undo button.");
            return SaveGeneratedSprite(UndoCircleSpritePath, tex, size);
        }

        private static Sprite EnsureCircleSprite(List<string> report)
        {
            const int size = 64;
            const float radius = 31f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(
                        new Vector2(x + 0.5f, y + 0.5f),
                        new Vector2(size * 0.5f, size * 0.5f));
                    float alpha = Mathf.Clamp01(radius + 0.75f - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(CircleSpritePath), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(CircleSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(CircleSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            report.Add("Verified circular sprite for reference-style icon controls.");
            return AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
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

        private static void EnsureAudioClips(AudioConfig config, List<string> report)
        {
            if (config == null) throw new InvalidOperationException("AudioConfig is required.");
            Array cues = Enum.GetValues(typeof(SfxCue));
            for (int i = 0; i < cues.Length; i++)
            {
                SfxCue cue = (SfxCue)cues.GetValue(i);
                string path = SfxFolder + "/" + GetCueFileName(cue) + ".wav";
                byte[] bytes = ProceduralPuzzleSfxGenerator.GenerateWav(cue);
                string absolute = Path.GetFullPath(path);
                bool write = !File.Exists(absolute) ||
                    !ByteArraysEqual(File.ReadAllBytes(absolute), bytes);
                if (write) File.WriteAllBytes(absolute, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer != null)
                {
                    importer.forceToMono = true;
                    importer.loadInBackground = false;
                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                    settings.sampleRateOverride = ProceduralPuzzleSfxGenerator.SampleRate;
                    settings.preloadAudioData = true;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
                config.SetClip(cue, AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            EditorUtility.SetDirty(config);
            report.Add("Generated and assigned 16 warm modern puzzle SFX clips (44.1 kHz PCM).");
        }

        private static string GetCueFileName(SfxCue cue)
        {
            switch (cue)
            {
                case SfxCue.DropStart: return "drop-start";
                case SfxCue.Landing: return "landing";
                case SfxCue.Merge: return "merge";
                case SfxCue.Cascade: return "cascade";
                case SfxCue.MergeBig: return "merge-big";
                case SfxCue.Invalid: return "invalid";
                case SfxCue.Undo: return "undo";
                case SfxCue.Restart: return "restart";
                case SfxCue.GameOver: return "game-over";
                case SfxCue.NewRecord: return "new-record";
                case SfxCue.UiPress: return "ui-press";
                case SfxCue.OverlayOpen: return "overlay-open";
                case SfxCue.OverlayClose: return "overlay-close";
                case SfxCue.Confirm: return "confirm";
                case SfxCue.Cancel: return "cancel";
                case SfxCue.OptionChanged: return "option-changed";
                default: return cue.ToString().ToLowerInvariant();
            }
        }

        private static bool ByteArraysEqual(byte[] left, byte[] right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (left == null || right == null || left.Length != right.Length) return false;
            for (int i = 0; i < left.Length; i++)
                if (left[i] != right[i]) return false;
            return true;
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
            image.pixelsPerUnitMultiplier = 2.0f;
            image.raycastTarget = false;
            Shadow oldShadow = root.GetComponent<Shadow>();
            if (oldShadow != null) UnityEngine.Object.DestroyImmediate(oldShadow);
            Outline oldOutline = root.GetComponent<Outline>();
            if (oldOutline != null) UnityEngine.Object.DestroyImmediate(oldOutline);
            CanvasGroup group = EnsureSingleComponent<CanvasGroup>(root, report);
            RemoveDirectChild(root, "Highlight", report);
            RemoveDirectChild(root, "TopEdge", report);

            GameObject borderObj = EnsureChild(root, "PrestigeBorder", true, report);
            RectTransform borderRect = borderObj.GetComponent<RectTransform>();
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = new Vector2(-2.6f, -2.6f);
            borderRect.offsetMax = new Vector2(2.6f, 2.6f);
            Image borderImage = EnsureSingleComponent<Image>(borderObj, report);
            borderImage.sprite = _tilePrestigeBorderSprite;
            borderImage.type = Image.Type.Sliced;
            borderImage.pixelsPerUnitMultiplier = 2.0f;
            borderImage.color = Color.white;
            borderImage.raycastTarget = false;
            borderObj.SetActive(false);

            GameObject labelObject = EnsureChild(root, "ValueLabel", true, report);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(-0.08f, 0f);
            labelRect.anchorMax = new Vector2(1.08f, 1f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            labelRect.localScale = new Vector3(0.84f, 1f, 1f);
            labelObject.transform.SetAsLastSibling();
            TMP_Text label = EnsureText(labelObject, "2", 44f, TextAlignmentOptions.Center, theme.PrimaryText);
            if (theme.DigitFont != null) label.font = theme.DigitFont;
            label.fontStyle = FontStyles.Normal;
            label.enableAutoSizing = true;
            label.fontSizeMin = 15f;
            label.fontSizeMax = 44f;
            label.characterSpacing = -2.0f;
            label.margin = new Vector4(4.5f, 2f, 4.5f, 2f);
            TileView tile = EnsureSingleComponent<TileView>(root, report);
            tile.Configure(rect, image, label, group, borderImage);
            PrefabUtility.SaveAsPrefabAsset(root, TilePrefabPath);
            if (existed) PrefabUtility.UnloadPrefabContents(root); else UnityEngine.Object.DestroyImmediate(root);
            report.Add("Verified pooled TileView prefab with tight corners, Display Digits font, and 1024+ PrestigeBorder.");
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

        private static void BuildGameScene(
            GameConfig gameConfig,
            TileView tilePrefab,
            Sprite rounded,
            Sprite tileSprite,
            Sprite circle,
            Sprite backdrop,
            List<string> report)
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
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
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
            SetAnchors(headerRoot, new Vector2(0.025f, 0.780f), new Vector2(0.975f, 0.958f), Vector2.zero, Vector2.zero);
            GameObject nextRoot = EnsureChild(gameRoot, "NextTileRoot", true, report);
            SetAnchors(nextRoot, new Vector2(0.784f, 0.809f), new Vector2(0.897f, 0.862f), Vector2.zero, Vector2.zero);
            GameObject stagingRoot = EnsureChild(gameRoot, "DropStagingArea", true, report);
            SetAnchors(stagingRoot, new Vector2(0.0524f, 0.6442f), new Vector2(0.9476f, 0.7210f), Vector2.zero, Vector2.zero);
            GameObject boardRoot = EnsureChild(gameRoot, "BoardRoot", true, report);
            SetAnchors(boardRoot, new Vector2(0.0524f, 0.1490f), new Vector2(0.9476f, 0.6440f), Vector2.zero, Vector2.zero);
            GameObject controlsRoot = EnsureChild(gameRoot, "ControlsRoot", true, report);
            SetAnchors(controlsRoot, new Vector2(0.14f, 0.060f), new Vector2(0.86f, 0.120f), Vector2.zero, Vector2.zero);
            GameObject overlayRoot = EnsureChild(safeArea, "OverlayRoot", true, report);
            StretchToParent(overlayRoot.GetComponent<RectTransform>());
            overlayRoot.transform.SetAsLastSibling();

            TileVisualCatalog catalog = EnsureSingleComponent<TileVisualCatalog>(gameRoot, report);
            catalog.Configure(gameConfig.VisualTheme);
            BuildHeader(headerRoot, rounded, circle, gameConfig.VisualTheme, out HudView hud, out Button settingsButton);
            NextTileView nextView = BuildNextTile(nextRoot, rounded, tileSprite, catalog);
            BuildDropStagingArea(stagingRoot, rounded, gameConfig.VisualTheme);
            BuildBoard(boardRoot, stagingRoot, rounded, tileSprite, tilePrefab, gameConfig, catalog, report,
                out BoardView boardView, out TileViewPool pool, out DropPreviewView preview, out TouchInputController touch,
                out RectTransform boardVisualRoot, out MergeFeedbackPool mergeEffects, out Image dropTrailImage);
            BuildControls(controlsRoot, rounded, circle, gameConfig.VisualTheme,
                out Button undoButton, out Button restartButton, out Button pauseButton, out GameplayHintView hint);
            BuildOverlays(overlayRoot, rounded, tileSprite, circle, gameConfig.VisualTheme,
                out StartMenuView startMenuView, out Button menuPlayButton, out Button menuHelpButton, out Button menuSettingsButton,
                out ContinueGameView continueView, out Button continueRestartButton, out Button continueResumeButton,
                out QuickHelpView quickHelpView, out Button quickHelpCloseButton,
                out PauseView pauseView, out Button resumeButton, out Button pauseSettingsButton, out Button pauseRestartButton,
                out RestartConfirmationView restartView, out Button restartConfirmButton, out Button restartCancelButton,
                out GameOverView gameOverView, out Button gameOverUndoButton, out Button newGameButton, out Button gameOverSettingsButton,
                out SettingsView settingsView, out Dictionary<string, Button> settingsButtons);

            GamePresentationController controller = EnsureSingleComponent<GamePresentationController>(gameRoot, report);
            AnimationCoordinator animations = EnsureSingleComponent<AnimationCoordinator>(gameRoot, report);
            ScreenShakeController shake = EnsureSingleComponent<ScreenShakeController>(gameRoot, report);
            shake.Configure(boardVisualRoot);
            FeedbackController feedback = EnsureSingleComponent<FeedbackController>(gameRoot, report);
            feedback.Configure(shake, gameConfig.Animation, null);
            feedback.ConfigureEffects(mergeEffects);
            KeyboardInputController keyboard = EnsureSingleComponent<KeyboardInputController>(gameRoot, report);
            BuildAudio(gameRoot, gameConfig.Audio, report,
                out AudioService audioService,
                out GameplaySfxController gameplaySfx,
                out UiSfxController uiSfx);
            keyboard.Configure(controller);
            touch.Configure(controller);
            animations.Configure(boardView, gameConfig.Animation);
            animations.ConfigureTrail(dropTrailImage);
            controller.Configure(boardView, animations, nextView, preview, hud, feedback, touch, keyboard,
                pauseView, restartView, gameOverView, settingsView);
            controller.ConfigureMenuOverlays(startMenuView, continueView, quickHelpView);
            controller.ConfigureHint(hint);
            controller.ConfigureAudio(audioService, gameplaySfx, uiSfx);
            PresentationValidator presentationValidator = EnsureSingleComponent<PresentationValidator>(gameRoot, report);
            presentationValidator.Configure(controller, boardView, pool, catalog, touch, keyboard);

            Bind(undoButton, controller.RequestUndo);
            Bind(restartButton, controller.OpenRestartConfirmation);
            Bind(pauseButton, controller.ReturnToMenuFromGameplay);
            Bind(settingsButton, controller.OpenSettings);
            Bind(menuPlayButton, controller.RequestPlayFromMenu);
            Bind(menuHelpButton, controller.OpenQuickHelp);
            Bind(menuSettingsButton, controller.OpenSettings);
            Bind(continueRestartButton, controller.ConfirmRestartFromContinueModal);
            Bind(continueResumeButton, controller.ConfirmContinueSavedGame);
            Bind(quickHelpCloseButton, controller.CloseQuickHelp);
            Bind(resumeButton, controller.Resume);
            Bind(pauseSettingsButton, controller.OpenSettings);
            Bind(pauseRestartButton, controller.OpenRestartConfirmation);
            Bind(restartConfirmButton, controller.ConfirmRestart);
            Bind(restartCancelButton, controller.CloseRestartConfirmation);
            Bind(gameOverUndoButton, controller.RequestUndo);
            Bind(newGameButton, controller.StartNewGame);
            Bind(gameOverSettingsButton, controller.ReturnToMenuFromGameplay);
            Bind(settingsButtons["Close"], controller.CloseSettings);
            Bind(settingsButtons["FPS"], controller.ToggleFrameRate);
            Bind(settingsButtons["Difficulty"], controller.ToggleNextDifficulty);
            Bind(settingsButtons["Shake"], controller.ToggleScreenShake);
            Bind(settingsButtons["Haptics"], controller.ToggleHaptics);
            Bind(settingsButtons["Effects"], controller.ToggleEffects);
            Bind(settingsButtons["EffectsMinus"], controller.DecreaseEffectsVolume);
            Bind(settingsButtons["EffectsPlus"], controller.IncreaseEffectsVolume);

            GameObject eventSystemObject = EnsureSingleRoot(scene, "EventSystem", report);
            EventSystem eventSystem = EnsureSingleComponent<EventSystem>(eventSystemObject, report);
            InputSystemUIInputModule inputModule = EnsureSingleComponent<InputSystemUIInputModule>(eventSystemObject, report);
            RemoveDuplicateComponentsInScene<EventSystem>(scene, eventSystem, report);
            RemoveDuplicateComponentsInScene<InputSystemUIInputModule>(scene, inputModule, report);
            GameObject lifecycleObject = EnsureSingleRoot(scene, "LifecycleController", report);
            EnsureSingleComponent<ApplicationLifecycleController>(lifecycleObject, report);

            startMenuView.Hide(); continueView.Hide(); quickHelpView.Hide();
            pauseView.Hide(); restartView.Hide(); gameOverView.Hide(); settingsView.Hide(); preview.Hide();
            EditorUtility.SetDirty(gameRoot);
            EditorSceneManager.SaveScene(scene, GameScenePath);
            report.Add("Verified complete playable Game presentation.");
            _activeTheme = null;
        }

        private static void BuildHeader(
            GameObject root, Sprite rounded, Sprite circle, VisualTheme theme,
            out HudView hud, out Button settings)
        {
            Image panel = EnsureSingleComponent<Image>(root, null);
            panel.sprite = null;
            panel.color = Color.clear;
            panel.raycastTarget = false;
            Shadow oldShadow = root.GetComponent<Shadow>();
            if (oldShadow != null) UnityEngine.Object.DestroyImmediate(oldShadow);
            string[] obsolete = { "BrandTitle", "DifficultyPill" };
            for (int i = 0; i < obsolete.Length; i++)
            {
                GameObject child = FindDirectChild(root, obsolete[i]);
                if (child != null) UnityEngine.Object.DestroyImmediate(child);
            }

            GameObject scorePanel = EnsureChild(root, "ScorePanel", true, null);
            SetAnchors(scorePanel, new Vector2(0.223f, 0.624f), new Vector2(0.477f, 0.902f), Vector2.zero, Vector2.zero);
            Image scoreSurface = EnsureSingleComponent<Image>(scorePanel, null);
            scoreSurface.sprite = rounded;
            scoreSurface.type = Image.Type.Sliced;
            scoreSurface.pixelsPerUnitMultiplier = 2.8f;
            scoreSurface.color = new Color(0.059f, 0.063f, 0.071f, 0.99f); // #0F1012 crisp rounded rect
            scoreSurface.raycastTarget = false;
            Shadow oldScoreShadow = scorePanel.GetComponent<Shadow>();
            if (oldScoreShadow != null) UnityEngine.Object.DestroyImmediate(oldScoreShadow);
            TMP_Text score = CreatePositionedText(scorePanel, "ScoreValue", "0", 19.5f, TextAlignmentOptions.Center,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.56f), theme.PrimaryText);
            if (theme.PrimaryFont != null) score.font = theme.PrimaryFont;
            score.fontStyle = FontStyles.Normal;
            score.fontSizeMin = 12f;
            score.fontSizeMax = 19.5f;
            score.characterSpacing = -1.2f;
            RemoveDirectChild(scorePanel, "ScoreTitle", null);
            RemoveDirectChild(root, "DifficultyLabel", null);
            TMP_Text difficulty = CreatePositionedText(scorePanel, "DifficultyLabel", "MODO MEDIO", 10.6f,
                TextAlignmentOptions.Center, new Vector2(0.03f, 0.56f), new Vector2(0.97f, 0.92f), theme.PrimaryText);
            difficulty.fontStyle = FontStyles.Normal;
            difficulty.fontSizeMin = 8f;
            difficulty.fontSizeMax = 10.6f;
            difficulty.characterSpacing = 0f;

            GameObject bestPanel = EnsureChild(root, "BestScorePanel", true, null);
            SetAnchors(bestPanel, new Vector2(0.39f, 0.31f), new Vector2(0.61f, 0.45f), Vector2.zero, Vector2.zero);
            Image bestSurface = EnsureSingleComponent<Image>(bestPanel, null);
            bestSurface.color = Color.clear;
            bestSurface.raycastTarget = false;
            TMP_Text best = CreatePositionedText(bestPanel, "BestLabel", "RÉCORD 0", 9.5f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Color.clear);

            // Embossed dark crown + slender flanking dashes sitting right on top of the HOY box (exact reference silhouette)
            Color emblemDark = new Color(0.055f, 0.059f, 0.067f, 0.99f);
            GameObject crownEmblem = EnsureChild(root, "HoyCrownEmblem", true, null);
            SetAnchors(crownEmblem, new Vector2(0.555f, 0.892f), new Vector2(0.745f, 1.005f), Vector2.zero, Vector2.zero);
            GameObject crownDashL = EnsureChild(crownEmblem, "DashLeft", true, null);
            SetAnchors(crownDashL, new Vector2(0.02f, 0.20f), new Vector2(0.28f, 0.33f), Vector2.zero, Vector2.zero);
            Image dashLImg = EnsureSingleComponent<Image>(crownDashL, null);
            dashLImg.sprite = rounded; dashLImg.type = Image.Type.Sliced; dashLImg.pixelsPerUnitMultiplier = 6f;
            dashLImg.color = emblemDark; dashLImg.raycastTarget = false;
            GameObject crownDashR = EnsureChild(crownEmblem, "DashRight", true, null);
            SetAnchors(crownDashR, new Vector2(0.72f, 0.20f), new Vector2(0.98f, 0.33f), Vector2.zero, Vector2.zero);
            Image dashRImg = EnsureSingleComponent<Image>(crownDashR, null);
            dashRImg.sprite = rounded; dashRImg.type = Image.Type.Sliced; dashRImg.pixelsPerUnitMultiplier = 6f;
            dashRImg.color = emblemDark; dashRImg.raycastTarget = false;
            GameObject crownTopIcon = EnsureChild(crownEmblem, "CrownIcon", true, null);
            SetAnchors(crownTopIcon, new Vector2(0.30f, 0.00f), new Vector2(0.70f, 1.00f), Vector2.zero, Vector2.zero);
            Image crownTopImg = EnsureSingleComponent<Image>(crownTopIcon, null);
            crownTopImg.sprite = _iconCrownSprite;
            crownTopImg.preserveAspect = true;
            crownTopImg.color = emblemDark;
            crownTopImg.raycastTarget = false;

            GameObject weeklyPanel = EnsureChild(root, "WeeklyScorePanel", true, null);
            SetAnchors(weeklyPanel, new Vector2(0.523f, 0.624f), new Vector2(0.777f, 0.902f), Vector2.zero, Vector2.zero);
            Image weeklySurface = EnsureSingleComponent<Image>(weeklyPanel, null);
            weeklySurface.sprite = rounded;
            weeklySurface.type = Image.Type.Sliced;
            weeklySurface.pixelsPerUnitMultiplier = 2.8f;
            weeklySurface.color = new Color(0.059f, 0.063f, 0.071f, 0.99f);
            weeklySurface.raycastTarget = false;
            EnsureSingleComponent<RectMask2D>(weeklyPanel, null);
            Shadow oldWeeklyShadow = weeklyPanel.GetComponent<Shadow>();
            if (oldWeeklyShadow != null) UnityEngine.Object.DestroyImmediate(oldWeeklyShadow);
            RemoveDirectChild(weeklyPanel, "CrownWatermark", null);

            RemoveDirectChild(weeklyPanel, "WeeklyTitle", null);
            RemoveDirectChild(weeklyPanel, "WeeklyLabel", null);
            GameObject tickerRoot = EnsureChild(weeklyPanel, "TickerContent", true, null);
            StretchToParent(tickerRoot.GetComponent<RectTransform>());
            Color goldColor = new Color(1f, 0.773f, 0.004f, 1f); // #FFC501
            TMP_Text weeklyTitle = CreatePositionedText(tickerRoot, "WeeklyTitle", "HOY", 10.6f,
                TextAlignmentOptions.Center, new Vector2(0.03f, 0.56f), new Vector2(0.97f, 0.92f), goldColor);
            weeklyTitle.fontStyle = FontStyles.Normal;
            weeklyTitle.fontSizeMin = 8f;
            weeklyTitle.fontSizeMax = 10.6f;
            weeklyTitle.characterSpacing = 0f;
            TMP_Text weekly = CreatePositionedText(tickerRoot, "WeeklyLabel", "0", 19.5f, TextAlignmentOptions.Center,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.56f), goldColor);
            if (theme.PrimaryFont != null) weekly.font = theme.PrimaryFont;
            weekly.fontStyle = FontStyles.Normal;
            weekly.fontSizeMin = 12f;
            weekly.fontSizeMax = 19.5f;
            weekly.characterSpacing = -1.2f;

            settings = CreateIconButton(root, "SettingsButton", "", circle, theme,
                Color.clear, Color.clear,
                new Vector2(0.985f, 0.005f), new Vector2(0.995f, 0.025f), 8f);
            hud = EnsureSingleComponent<HudView>(root, null);
            hud.Configure(score, best, weekly, difficulty, null, null);
            hud.ConfigureTicker(weeklyTitle, tickerRoot.GetComponent<RectTransform>());
        }

        private static NextTileView BuildNextTile(GameObject root, Sprite rounded, Sprite tileSprite, TileVisualCatalog catalog)
        {
            VisualTheme theme = catalog.Theme;
            Image panel = EnsureSingleComponent<Image>(root, null);
            panel.sprite = null;
            panel.color = Color.clear;
            panel.raycastTarget = false;
            RemoveDirectChild(root, "DropTitle", null);
            GameObject tile = EnsureChild(root, "CurrentTile", true, null);
            SetAnchors(tile, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            tile.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 50f);
            Image image = EnsureSingleComponent<Image>(tile, null);
            image.sprite = tileSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2.6f;
            image.raycastTarget = false;
            Outline oldOutline = tile.GetComponent<Outline>();
            if (oldOutline != null) UnityEngine.Object.DestroyImmediate(oldOutline);
            Shadow oldShadow = tile.GetComponent<Shadow>();
            if (oldShadow != null) UnityEngine.Object.DestroyImmediate(oldShadow);
            RemoveDirectChild(tile, "Highlight", null);

            GameObject borderObj = EnsureChild(tile, "PrestigeBorder", true, null);
            StretchToParent(borderObj.GetComponent<RectTransform>());
            Image borderImage = EnsureSingleComponent<Image>(borderObj, null);
            borderImage.sprite = _tilePrestigeBorderSprite;
            borderImage.type = Image.Type.Sliced;
            borderImage.pixelsPerUnitMultiplier = 2.6f;
            borderImage.color = Color.white;
            borderImage.raycastTarget = false;
            borderObj.SetActive(false);

            TMP_Text label = CreatePositionedText(tile, "ValueLabel", "2", 30f, TextAlignmentOptions.Center,
                new Vector2(-0.08f, 0f), new Vector2(1.08f, 1f), Color.white);
            if (theme != null && theme.DigitFont != null) label.font = theme.DigitFont;
            label.rectTransform.localScale = new Vector3(0.84f, 1f, 1f);
            label.fontStyle = FontStyles.Normal;
            label.enableAutoSizing = true; label.fontSizeMin = 12f; label.fontSizeMax = 30f;
            label.characterSpacing = -2.0f;
            label.margin = new Vector4(3f, 1.5f, 3f, 1.5f);
            label.transform.SetAsLastSibling();
            RemoveDirectChild(root, "FollowingValue", null);
            NextTileView view = EnsureSingleComponent<NextTileView>(root, null);
            view.Configure(label, null, image, catalog, borderImage);
            return view;
        }

        private static void BuildDropStagingArea(GameObject root, Sprite rounded, VisualTheme theme)
        {
            Image surface = EnsureSingleComponent<Image>(root, null);
            surface.sprite = null;
            surface.color = Color.clear;
            surface.raycastTarget = false;
            Outline outline = root.GetComponent<Outline>();
            if (outline != null) UnityEngine.Object.DestroyImmediate(outline);
            for (int column = 0; column < GameRules.DefaultColumns; column++)
            {
                GameObject guide = EnsureChild(root, "StagingGuide_" + column, true, null);
                RectTransform rect = guide.GetComponent<RectTransform>();
                float x = (column + 0.5f) / GameRules.DefaultColumns;
                rect.anchorMin = rect.anchorMax = new Vector2(x, 0.5f);
                rect.sizeDelta = new Vector2(1.5f, 34f);
                rect.anchoredPosition = Vector2.zero;
                Image image = EnsureSingleComponent<Image>(guide, null);
                image.sprite = null;
                image.color = Color.clear;
                image.raycastTarget = false;
            }
        }

        private static void BuildBoard(
            GameObject root, GameObject stagingRoot, Sprite rounded, Sprite tileSprite, TileView tilePrefab, GameConfig gameConfig, TileVisualCatalog catalog,
            List<string> report, out BoardView boardView, out TileViewPool pool, out DropPreviewView preview,
            out TouchInputController touch, out RectTransform visualRect, out MergeFeedbackPool mergeEffects,
            out Image dropTrailImage)
        {
            GameObject visual = EnsureChild(root, "BoardVisualRoot", true, report);
            StretchToParent(visual.GetComponent<RectTransform>()); visualRect = visual.GetComponent<RectTransform>();
            GameObject boardBackground = EnsureChild(visual, "BoardBackground", true, report);
            StretchToParent(boardBackground.GetComponent<RectTransform>());
            Image background = EnsureSingleComponent<Image>(boardBackground, report);
            background.sprite = rounded;
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 2.2f;
            background.color = gameConfig.VisualTheme.BoardBorder;
            background.raycastTarget = false;
            Outline boardOutline = boardBackground.GetComponent<Outline>();
            if (boardOutline != null) UnityEngine.Object.DestroyImmediate(boardOutline);
            Shadow oldBoardShadow = boardBackground.GetComponent<Shadow>();
            if (oldBoardShadow != null) UnityEngine.Object.DestroyImmediate(oldBoardShadow);
            GameObject boardInterior = EnsureChild(boardBackground, "BoardInterior", true, report);
            RectTransform interiorRect = boardInterior.GetComponent<RectTransform>();
            interiorRect.anchorMin = Vector2.zero;
            interiorRect.anchorMax = Vector2.one;
            interiorRect.offsetMin = new Vector2(4.6f, 4.6f);
            interiorRect.offsetMax = new Vector2(-4.6f, -4.6f);
            Image interiorImage = EnsureSingleComponent<Image>(boardInterior, report);
            interiorImage.sprite = rounded;
            interiorImage.type = Image.Type.Sliced;
            interiorImage.pixelsPerUnitMultiplier = 2.4f;
            interiorImage.color = gameConfig.VisualTheme.BoardFill;
            interiorImage.raycastTarget = false;
            RectTransform grid = CreateLayer(visual, "GridLayer", report);
            RectTransform staticTiles = CreateLayer(visual, "StaticTileLayer", report);
            RectTransform animatedTiles = CreateLayer(visual, "AnimatedTileLayer", report);
            RectTransform previewLayer = CreateLayer(visual, "PreviewLayer", report);
            RectTransform effects = CreateLayer(visual, "EffectsLayer", report);
            RemoveDirectChild(previewLayer.gameObject, "DropPreview", report);
            for (int i = grid.childCount - 1; i >= 0; i--)
            {
                Transform child = grid.GetChild(i);
                if (child.name.StartsWith("Cell_", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
            RectTransform[] columnShades = new RectTransform[GameRules.DefaultColumns];
            for (int column = 0; column < GameRules.DefaultColumns; column++)
            {
                GameObject shade = EnsureChild(grid.gameObject, "ColumnShade_" + column, true, report);
                RectTransform shadeRect = shade.GetComponent<RectTransform>();
                shadeRect.anchorMin = shadeRect.anchorMax = new Vector2(0.5f, 0.5f);
                shadeRect.sizeDelta = Vector2.zero;
                shadeRect.anchoredPosition = Vector2.zero;
                Image shadeImage = EnsureSingleComponent<Image>(shade, report);
                shadeImage.sprite = null;
                shadeImage.color = column % 2 == 0
                    ? Color.clear
                    : new Color(0.129f, 0.133f, 0.153f, 1f); // #212227 crisp subtle alternating stripe
                shadeImage.raycastTarget = false;
                columnShades[column] = shadeRect;
            }
            GameObject dangerGlow = EnsureChild(grid.gameObject, "TopDangerGlow", true, report);
            RectTransform dangerGlowRect = dangerGlow.GetComponent<RectTransform>();
            dangerGlowRect.anchorMin = dangerGlowRect.anchorMax = new Vector2(0.5f, 0.5f);
            dangerGlowRect.sizeDelta = Vector2.zero;
            dangerGlowRect.anchoredPosition = Vector2.zero;
            Image dangerGlowImage = EnsureSingleComponent<Image>(dangerGlow, report);
            dangerGlowImage.sprite = _dangerGradientSprite;
            dangerGlowImage.type = Image.Type.Simple;
            dangerGlowImage.color = Color.white;
            dangerGlowImage.raycastTarget = false;
            RectTransform[] columnDividers = new RectTransform[GameRules.DefaultColumns - 1];
            for (int column = 1; column < GameRules.DefaultColumns; column++)
            {
                GameObject divider = EnsureChild(grid.gameObject, "ColumnDivider_" + column, true, report);
                RectTransform dividerRect = divider.GetComponent<RectTransform>();
                dividerRect.anchorMin = dividerRect.anchorMax = new Vector2(0.5f, 0.5f);
                dividerRect.sizeDelta = Vector2.zero;
                dividerRect.anchoredPosition = Vector2.zero;
                Image dividerImage = EnsureSingleComponent<Image>(divider, report);
                dividerImage.sprite = null;
                dividerImage.color = Color.clear;
                dividerImage.raycastTarget = false;
                divider.transform.SetAsLastSibling();
                columnDividers[column - 1] = dividerRect;
            }
            RectTransform[] cells = new RectTransform[0];
            GameObject poolRoot = EnsureChild(root, "TilePoolRoot", true, report);
            StretchToParent(poolRoot.GetComponent<RectTransform>());
            pool = EnsureSingleComponent<TileViewPool>(poolRoot, report);
            pool.Configure(tilePrefab, poolRoot.GetComponent<RectTransform>(), 40);
            boardView = EnsureSingleComponent<BoardView>(root, report);
            boardView.Configure(visualRect, visualRect, grid, staticTiles, animatedTiles, previewLayer, effects,
                pool, catalog, gameConfig.Board, cells);
            boardView.ConfigureGridDecorations(columnShades, columnDividers, dangerGlowRect, background);

            GameObject trailObject = EnsureChild(animatedTiles.gameObject, "DropTrail", true, report);
            RectTransform trailRect = trailObject.GetComponent<RectTransform>();
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0.5f);
            trailRect.pivot = new Vector2(0.5f, 0f);
            trailRect.sizeDelta = new Vector2(72f, 180f);
            trailRect.anchoredPosition = Vector2.zero;
            dropTrailImage = EnsureSingleComponent<Image>(trailObject, report);
            dropTrailImage.sprite = _dropTrailSprite;
            dropTrailImage.type = Image.Type.Simple;
            dropTrailImage.color = new Color(1f, 1f, 1f, 0.60f);
            dropTrailImage.raycastTarget = false;
            trailObject.SetActive(false);

            GameObject glowObject = EnsureChild(previewLayer.gameObject, "ColumnGlow", true, report);
            RectTransform glowRect = glowObject.GetComponent<RectTransform>();
            glowRect.anchorMin = glowRect.anchorMax = new Vector2(0.5f, 0.5f);
            Image glowImage = EnsureSingleComponent<Image>(glowObject, report);
            glowImage.sprite = rounded; glowImage.type = Image.Type.Sliced;
            glowImage.color = Color.clear;
            glowImage.raycastTarget = false;

            GameObject ghostObject = EnsureChild(previewLayer.gameObject, "LandingGhost", true, report);
            RectTransform ghostRect = ghostObject.GetComponent<RectTransform>();
            ghostRect.anchorMin = ghostRect.anchorMax = new Vector2(0.5f, 0.5f);
            ghostRect.sizeDelta = Vector2.zero;
            ghostRect.anchoredPosition = Vector2.zero;
            Image ghostImage = EnsureSingleComponent<Image>(ghostObject, report);
            ghostImage.sprite = tileSprite;
            ghostImage.type = Image.Type.Sliced;
            ghostImage.pixelsPerUnitMultiplier = 2.0f;
            ghostImage.raycastTarget = false;
            Outline oldGhostOutline = ghostObject.GetComponent<Outline>();
            if (oldGhostOutline != null) UnityEngine.Object.DestroyImmediate(oldGhostOutline);
            RemoveDirectChild(ghostObject, "Highlight", report);
            TMP_Text ghostLabel = CreatePositionedText(
                ghostObject,
                "ValueLabel",
                "2",
                44f,
                TextAlignmentOptions.Center,
                new Vector2(-0.08f, 0f),
                new Vector2(1.08f, 1f),
                new Color(1f, 1f, 1f, 0.94f));
            if (gameConfig.VisualTheme.DigitFont != null) ghostLabel.font = gameConfig.VisualTheme.DigitFont;
            ghostLabel.rectTransform.localScale = new Vector3(0.84f, 1f, 1f);
            ghostLabel.fontStyle = FontStyles.Normal;
            ghostLabel.enableAutoSizing = true;
            ghostLabel.fontSizeMin = 15f;
            ghostLabel.fontSizeMax = 44f;
            ghostLabel.characterSpacing = -2.0f;
            ghostLabel.margin = new Vector4(4.5f, 2f, 4.5f, 2f);

            GameObject previewObject = EnsureChild(stagingRoot, "DropPreview", true, report);
            Image previewImage = EnsureSingleComponent<Image>(previewObject, report);
            previewImage.sprite = tileSprite;
            previewImage.type = Image.Type.Sliced;
            previewImage.pixelsPerUnitMultiplier = 2.0f;
            previewImage.raycastTarget = false;
            Outline oldPreviewOutline = previewObject.GetComponent<Outline>();
            if (oldPreviewOutline != null) UnityEngine.Object.DestroyImmediate(oldPreviewOutline);
            Shadow oldPreviewShadow = previewObject.GetComponent<Shadow>();
            if (oldPreviewShadow != null) UnityEngine.Object.DestroyImmediate(oldPreviewShadow);
            preview = EnsureSingleComponent<DropPreviewView>(previewObject, report);
            RemoveDirectChild(previewObject, "Highlight", report);
            GameObject previewBorderObj = EnsureChild(previewObject, "PrestigeBorder", true, report);
            StretchToParent(previewBorderObj.GetComponent<RectTransform>());
            Image previewBorder = EnsureSingleComponent<Image>(previewBorderObj, report);
            previewBorder.sprite = _tilePrestigeBorderSprite;
            previewBorder.type = Image.Type.Sliced;
            previewBorder.pixelsPerUnitMultiplier = 2.0f;
            previewBorder.color = Color.white;
            previewBorder.raycastTarget = false;
            previewBorderObj.SetActive(false);

            TMP_Text previewLabel = CreatePositionedText(previewObject, "ValueLabel", "2", 44f,
                TextAlignmentOptions.Center, new Vector2(-0.08f, 0f), new Vector2(1.08f, 1f), Color.white);
            if (gameConfig.VisualTheme.DigitFont != null) previewLabel.font = gameConfig.VisualTheme.DigitFont;
            previewLabel.rectTransform.localScale = new Vector3(0.84f, 1f, 1f);
            previewLabel.fontStyle = FontStyles.Normal;
            previewLabel.enableAutoSizing = true; previewLabel.fontSizeMin = 15f; previewLabel.fontSizeMax = 44f;
            previewLabel.characterSpacing = -2.0f;
            previewLabel.margin = new Vector4(4.5f, 2f, 4.5f, 2f);
            previewLabel.transform.SetAsLastSibling();
            preview.Configure(previewObject.GetComponent<RectTransform>(), previewImage, previewLabel, catalog, previewBorder);
            preview.ConfigureSelection(glowRect, glowImage);
            preview.ConfigureLandingGhost(ghostRect, ghostImage, ghostLabel);
            previewObject.transform.SetAsLastSibling();

            GameObject feedbackRoot = EnsureChild(effects.gameObject, "MergeFeedbackPool", true, report);
            StretchToParent(feedbackRoot.GetComponent<RectTransform>());
            GameObject bloomObject = EnsureChild(feedbackRoot, "MergeBloom", true, report);
            RectTransform bloomRect = bloomObject.GetComponent<RectTransform>();
            bloomRect.anchorMin = bloomRect.anchorMax = new Vector2(0.5f, 0.5f);
            bloomRect.sizeDelta = new Vector2(118f, 118f);
            bloomRect.anchoredPosition = Vector2.zero;
            Image bloomImage = EnsureSingleComponent<Image>(bloomObject, report);
            bloomImage.sprite = _softGlowSprite;
            bloomImage.type = Image.Type.Simple;
            bloomImage.color = Color.white;
            bloomImage.raycastTarget = false;
            bloomObject.SetActive(false);

            Image[] particles = new Image[24];
            for (int i = 0; i < particles.Length; i++)
            {
                GameObject particle = EnsureChild(feedbackRoot, "Particle_" + i.ToString("00"), true, report);
                RectTransform rect = particle.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(14f, 14f);
                Image particleImage = EnsureSingleComponent<Image>(particle, report);
                particleImage.sprite = tileSprite;
                particleImage.type = Image.Type.Simple;
                particleImage.color = gameConfig.VisualTheme.Accent;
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

            GameObject comboRoot = EnsureChild(feedbackRoot, "ComboBanner", true, report);
            RectTransform comboRect = comboRoot.GetComponent<RectTransform>();
            comboRect.anchorMin = comboRect.anchorMax = new Vector2(0.5f, 0.62f);
            comboRect.sizeDelta = new Vector2(320f, 84f);
            comboRect.anchoredPosition = Vector2.zero;
            CanvasGroup comboGroup = EnsureSingleComponent<CanvasGroup>(comboRoot, report);
            comboGroup.blocksRaycasts = false;
            comboGroup.interactable = false;

            GameObject comboRingObj = EnsureChild(comboRoot, "ComboRing", true, report);
            RectTransform comboRingRect = comboRingObj.GetComponent<RectTransform>();
            comboRingRect.anchorMin = comboRingRect.anchorMax = new Vector2(0.73f, 0.5f);
            comboRingRect.sizeDelta = new Vector2(108f, 108f);
            comboRingRect.anchoredPosition = Vector2.zero;
            Image comboRingImage = EnsureSingleComponent<Image>(comboRingObj, report);
            comboRingImage.sprite = _shockwaveRingSprite;
            comboRingImage.type = Image.Type.Simple;
            comboRingImage.color = new Color(1f, 0.80f, 0.25f, 0.95f);
            comboRingImage.raycastTarget = false;

            TMP_Text comboPrefix = CreatePositionedText(comboRoot, "ComboPrefix", "COMBO", 34f,
                TextAlignmentOptions.Right, new Vector2(0.02f, 0.08f), new Vector2(0.55f, 0.92f), Color.white);
            comboPrefix.fontStyle = FontStyles.Bold;
            Shadow cpShadow = EnsureSingleComponent<Shadow>(comboPrefix.gameObject, null);
            cpShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            cpShadow.effectDistance = new Vector2(0f, -3f);

            TMP_Text comboMult = CreatePositionedText(comboRoot, "ComboMultiplier", "x2!", 40f,
                TextAlignmentOptions.Left, new Vector2(0.61f, 0.04f), new Vector2(0.98f, 0.96f), new Color(1f, 0.72f, 0.20f, 1f));
            comboMult.fontStyle = FontStyles.Bold;
            Shadow cmShadow = EnsureSingleComponent<Shadow>(comboMult.gameObject, null);
            cmShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            cmShadow.effectDistance = new Vector2(0f, -3f);
            comboRoot.SetActive(false);

            mergeEffects = EnsureSingleComponent<MergeFeedbackPool>(feedbackRoot, report);
            mergeEffects.Configure(feedbackRoot.GetComponent<RectTransform>(), particles, texts, 12);
            mergeEffects.ConfigureReferenceEffects(bloomImage, comboRect, comboPrefix, comboMult, comboRingImage);

            GameObject inputSurface = EnsureChild(visual, "InputSurface", true, report);
            StretchToParent(inputSurface.GetComponent<RectTransform>());
            Image inputImage = EnsureSingleComponent<Image>(inputSurface, report);
            inputImage.color = new Color(1f, 1f, 1f, 0.001f); inputImage.raycastTarget = true;
            touch = EnsureSingleComponent<TouchInputController>(inputSurface, report);
            inputSurface.transform.SetAsLastSibling();
        }

        private static void BuildAudio(
            GameObject gameRoot,
            AudioConfig config,
            List<string> report,
            out AudioService service,
            out GameplaySfxController gameplay,
            out UiSfxController ui)
        {
            GameObject audioRoot = EnsureChild(gameRoot, "AudioService", false, report);
            int voiceCount = config == null ? 8 : config.VoicePoolSize;
            for (int i = audioRoot.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = audioRoot.transform.GetChild(i);
                if (!child.name.StartsWith("Voice_", StringComparison.Ordinal)) continue;
                int index;
                if (!int.TryParse(child.name.Substring("Voice_".Length), out index) ||
                    index < 0 || index >= voiceCount)
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            AudioSource[] voices = new AudioSource[voiceCount];
            for (int i = 0; i < voiceCount; i++)
            {
                GameObject voiceObject = EnsureChild(
                    audioRoot,
                    "Voice_" + i.ToString("00"),
                    false,
                    report);
                AudioSource source = EnsureSingleComponent<AudioSource>(voiceObject, report);
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                voices[i] = source;
            }

            service = EnsureSingleComponent<AudioService>(audioRoot, report);
            service.Configure(config, voices, null);
            gameplay = EnsureSingleComponent<GameplaySfxController>(audioRoot, report);
            gameplay.Configure(service, config);
            ui = EnsureSingleComponent<UiSfxController>(audioRoot, report);
            ui.Configure(service);
        }

        private static void BuildControls(
            GameObject root, Sprite rounded, Sprite circle, VisualTheme theme,
            out Button undo, out Button restart, out Button pause, out GameplayHintView hint)
        {
            string[] migrated = { "UndoButton", "RestartButton", "PauseButton" };
            for (int i = 0; i < migrated.Length; i++)
            {
                GameObject legacy = FindDirectChild(root, migrated[i]);
                if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy);
            }
            GameObject header = root.transform.parent.Find("HeaderRoot").gameObject;
            undo = CreateIconButton(header, "UndoButton", "", _undoCircleSprite != null ? _undoCircleSprite : circle, theme,
                new Color(0.996f, 0.749f, 0.204f, 1f), Color.white,
                new Vector2(0.066f, 0.163f), new Vector2(0.199f, 0.489f), 28f);
            ColorBlock undoColors = undo.colors;
            undoColors.disabledColor = Color.white;
            undo.colors = undoColors;
            ConfigureSpriteIcon(undo.gameObject, _iconUndoSprite, Color.white, 0.68f);

            restart = CreateIconButton(header, "RestartButton", "", circle, theme,
                new Color(0.059f, 0.063f, 0.071f, 0.99f), theme.PrimaryText,
                new Vector2(0.865f, 0.607f), new Vector2(1.000f, 0.944f), 28f);
            ConfigureSpriteIcon(restart.gameObject, _iconRestartSprite, theme.PrimaryText, 0.64f);

            pause = CreateIconButton(header, "PauseButton", "", circle, theme,
                new Color(0.059f, 0.063f, 0.071f, 0.99f), theme.PrimaryText,
                new Vector2(0.000f, 0.607f), new Vector2(0.135f, 0.944f), 28f);
            ConfigureSpriteIcon(pause.gameObject, _iconBackSprite, theme.PrimaryText, 0.50f);

            GameObject badge = EnsureChild(undo.gameObject, "UndoBadge", true, null);
            RectTransform badgeRect = badge.GetComponent<RectTransform>();
            badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(0.82f, 0.16f);
            badgeRect.sizeDelta = new Vector2(26f, 26f);
            badgeRect.anchoredPosition = Vector2.zero;
            Image badgeRing = EnsureSingleComponent<Image>(badge, null);
            badgeRing.sprite = circle;
            badgeRing.type = Image.Type.Simple;
            badgeRing.color = new Color(0.090f, 0.094f, 0.110f, 1f);
            badgeRing.raycastTarget = false;
            GameObject badgeInner = EnsureChild(badge, "BadgeInner", true, null);
            RectTransform innerRect = badgeInner.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero; innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(2.2f, 2.2f); innerRect.offsetMax = new Vector2(-2.2f, -2.2f);
            Image innerImg = EnsureSingleComponent<Image>(badgeInner, null);
            innerImg.sprite = circle;
            innerImg.type = Image.Type.Simple;
            innerImg.color = new Color(0.161f, 0.643f, 0.263f, 1f); // #29A443 crisp badge matching reference position
            innerImg.raycastTarget = false;
            RemoveDirectChild(badgeInner, "CountLabel", null);
            TMP_Text badgeLabel = CreatePositionedText(badge, "CountLabel", "10", 14.5f,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Color.white);
            if (theme.DigitFont != null) badgeLabel.font = theme.DigitFont;
            badgeLabel.fontStyle = FontStyles.Normal;
            badgeLabel.enableAutoSizing = true;
            badgeLabel.fontSizeMin = 9f;
            badgeLabel.fontSizeMax = 14.5f;
            badgeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            badgeLabel.margin = new Vector4(2f, 1f, 2f, 1f);
            badgeLabel.transform.SetAsLastSibling();
            badge.transform.SetAsLastSibling();

            Image rootImage = root.GetComponent<Image>();
            if (rootImage != null) UnityEngine.Object.DestroyImmediate(rootImage);
            TMP_Text instruction = CreatePositionedText(root, "InstructionLabel", "", 12f,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, theme.SecondaryText);
            instruction.characterSpacing = 1.1f;
            CanvasGroup hintGroup = EnsureSingleComponent<CanvasGroup>(root, null);
            hintGroup.blocksRaycasts = false;
            hintGroup.interactable = false;
            hint = EnsureSingleComponent<GameplayHintView>(root, null);
            hint.Configure(hintGroup, instruction, 8f);

            HudView hud = header.GetComponent<HudView>();
            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("undoLabel").objectReferenceValue = badgeLabel;
            so.FindProperty("undoButton").objectReferenceValue = undo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildOverlays(
            GameObject root, Sprite rounded, Sprite tileSprite, Sprite circle, VisualTheme theme,
            out StartMenuView startMenu, out Button menuPlay, out Button menuHelp, out Button menuSettings,
            out ContinueGameView continueView, out Button continueRestart, out Button continueResume,
            out QuickHelpView quickHelp, out Button quickHelpClose,
            out PauseView pause, out Button resume, out Button pauseSettings, out Button pauseRestart,
            out RestartConfirmationView restart, out Button restartConfirm, out Button restartCancel,
            out GameOverView gameOver, out Button gameOverUndo, out Button newGame, out Button gameOverSettings,
            out SettingsView settings, out Dictionary<string, Button> settingsButtons)
        {
            BuildStartMenuOverlay(root, rounded, tileSprite, circle, theme, out startMenu, out menuPlay, out menuHelp, out menuSettings);
            BuildContinueOverlay(root, rounded, tileSprite, theme, out continueView, out continueRestart, out continueResume);
            BuildQuickHelpOverlay(root, rounded, tileSprite, circle, theme, out quickHelp, out quickHelpClose);

            GameObject pauseObject = BuildOverlay(root, "PauseOverlay", "PAUSA", rounded, theme, out GameObject pausePanel);
            pause = EnsureSingleComponent<PauseView>(pauseObject, null);
            pause.ConfigureOverlay(pauseObject.GetComponent<CanvasGroup>(), pausePanel.GetComponent<RectTransform>(), theme.ModalEnterDuration);
            CreatePositionedText(pausePanel, "Subtitle", "TÓMATE UN RESPIRO", theme.LabelFontSize, TextAlignmentOptions.Center,
                new Vector2(0.10f, 0.70f), new Vector2(0.90f, 0.78f), theme.SecondaryText);
            resume = CreateButton(pausePanel, "ResumeButton", "CONTINUAR", rounded, theme, ButtonStyle.Primary, new Vector2(0.12f, 0.48f), new Vector2(0.88f, 0.64f));
            pauseSettings = CreateButton(pausePanel, "SettingsButton", "AJUSTES", rounded, theme, ButtonStyle.Secondary, new Vector2(0.12f, 0.29f), new Vector2(0.88f, 0.45f));
            RemoveDirectChild(pausePanel, "RestartButton", null);
            pauseRestart = CreateButton(pausePanel, "PauseRestartButton", "REINICIAR", rounded, theme, ButtonStyle.Danger, new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.26f));

            // Restart confirmation: reference-style open modal (warm yellow title + side-by-side coral REINICIAR & green CONTINUAR)
            GameObject restartObject = BuildOverlay(root, "RestartConfirmationOverlay", "¿Reiniciar tu\njuego actual?", rounded, theme, out GameObject restartPanel, new Vector2(370f, 360f));
            Image restartShade = restartObject.GetComponent<Image>();
            if (restartShade != null) restartShade.color = new Color(0.145f, 0.122f, 0.180f, 0.91f);
            StyleTransparentOverlayPanel(restartPanel);
            TMP_Text restartTitle = restartPanel.transform.Find("Title").GetComponent<TMP_Text>();
            restartTitle.color = new Color(1f, 0.737f, 0.165f, 1f); // #FFBC2A
            restartTitle.fontSize = 31f;
            restartTitle.fontSizeMax = 31f;
            restartTitle.characterSpacing = 0f;
            restartTitle.textWrappingMode = TextWrappingModes.Normal;
            SetAnchors(restartTitle.gameObject, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);
            RemoveDirectChild(restartPanel, "Subtitle", null);
            restart = EnsureSingleComponent<RestartConfirmationView>(restartObject, null);
            restart.ConfigureOverlay(restartObject.GetComponent<CanvasGroup>(), restartPanel.GetComponent<RectTransform>(), theme.ModalEnterDuration);
            restartConfirm = CreateButton(restartPanel, "ConfirmButton", "REINICIAR", tileSprite, theme, ButtonStyle.Danger, new Vector2(0.05f, 0.18f), new Vector2(0.475f, 0.36f));
            StyleArcadeRectButton(restartConfirm, StartMenuView.HardColor, 18.5f);
            restartCancel = CreateButton(restartPanel, "CancelButton", "CONTINUAR", tileSprite, theme, ButtonStyle.Primary, new Vector2(0.525f, 0.18f), new Vector2(0.95f, 0.36f));
            StyleArcadeRectButton(restartCancel, StartMenuView.EasyColor, 18.5f);

            // Game Over: 3-phase reference sequence (hollow/solid grey square rain over desaturated board -> warm rose-mauve card + cream card + mini mascot + popping crown + 3 trophy pills)
            GameObject gameOverObject = EnsureChild(root, "GameOverOverlay", true, null);
            StretchToParent(gameOverObject.GetComponent<RectTransform>());
            Image goRootHit = EnsureSingleComponent<Image>(gameOverObject, null);
            goRootHit.sprite = null;
            goRootHit.color = Color.clear;
            goRootHit.raycastTarget = true;
            CanvasGroup goRootGroup = EnsureSingleComponent<CanvasGroup>(gameOverObject, null);
            RemoveDirectChild(gameOverObject, "Panel", null);

            // Phase 1 rain layer positioned cleanly over the 5x6 board
            GameObject rainRootObj = EnsureChild(gameOverObject, "GameOverSquareRain", true, null);
            SetAnchors(rainRootObj, new Vector2(0.0524f, 0.1490f), new Vector2(0.9476f, 0.6440f), Vector2.zero, Vector2.zero);
            Image[] rainPool = new Image[22];
            for (int i = 0; i < rainPool.Length; i++)
            {
                GameObject sq = EnsureChild(rainRootObj, "RainSq_" + i.ToString("00"), true, null);
                RectTransform sqRect = sq.GetComponent<RectTransform>();
                sqRect.anchorMin = sqRect.anchorMax = new Vector2(0.5f, 0.5f);
                sqRect.sizeDelta = new Vector2(18f, 18f);
                sqRect.anchoredPosition = Vector2.zero;
                Image sqImg = EnsureSingleComponent<Image>(sq, null);
                sqImg.sprite = (i & 1) == 0 ? _hollowSquareSprite : tileSprite;
                sqImg.type = Image.Type.Simple;
                sqImg.color = new Color(0.84f, 0.86f, 0.90f, 0.7f);
                sqImg.raycastTarget = false;
                sq.SetActive(false);
                rainPool[i] = sqImg;
            }
            rainRootObj.SetActive(false);

            // Phase 2+ modal backdrop & warm mauve card
            GameObject modalBackdrop = EnsureChild(gameOverObject, "ModalBackdrop", true, null);
            StretchToParent(modalBackdrop.GetComponent<RectTransform>());
            Image goShade = EnsureSingleComponent<Image>(modalBackdrop, null);
            goShade.sprite = null;
            goShade.color = new Color(0.145f, 0.115f, 0.155f, 0.90f);
            goShade.raycastTarget = true;
            CanvasGroup modalContentGroup = EnsureSingleComponent<CanvasGroup>(modalBackdrop, null);

            GameObject gameOverPanel = EnsureChild(modalBackdrop, "Panel", true, null);
            RectTransform goPanelRect = gameOverPanel.GetComponent<RectTransform>();
            goPanelRect.anchorMin = goPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
            goPanelRect.sizeDelta = new Vector2(382f, 650f);
            goPanelRect.anchoredPosition = new Vector2(0f, -12f);

            // Outer rounded warm rose-mauve card matching 13_gameover_card_complete.png
            GameObject mauveCard = EnsureChild(gameOverPanel, "OuterMauveCard", true, null);
            SetAnchors(mauveCard, new Vector2(0.02f, 0.245f), new Vector2(0.98f, 0.960f), Vector2.zero, Vector2.zero);
            Image mauveImg = EnsureSingleComponent<Image>(mauveCard, null);
            mauveImg.sprite = rounded;
            mauveImg.type = Image.Type.Sliced;
            mauveImg.color = new Color(0.415f, 0.305f, 0.338f, 0.94f); // warm rose-mauve card
            mauveImg.raycastTarget = false;

            TMP_Text goTitle = CreatePositionedText(mauveCard, "Title", "JUEGO TERMINADO", 28f, TextAlignmentOptions.Center,
                new Vector2(0.04f, 0.845f), new Vector2(0.96f, 0.955f), new Color(1f, 0.945f, 0.91f, 1f));
            goTitle.fontStyle = FontStyles.Bold;
            goTitle.characterSpacing = 0.6f;

            TMP_Text scoreHeading = CreatePositionedText(mauveCard, "ScoreHeading", "Puntuación", 20f, TextAlignmentOptions.Center,
                new Vector2(0.10f, 0.725f), new Vector2(0.90f, 0.815f), new Color(1f, 0.686f, 0.482f, 1f));
            scoreHeading.fontStyle = FontStyles.Bold;

            TMP_Text finalScore = CreatePositionedText(mauveCard, "FinalScore", "0", 44f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.585f), new Vector2(0.94f, 0.725f), new Color(1f, 0.686f, 0.482f, 1f));
            if (theme.PrimaryFont != null) finalScore.font = theme.PrimaryFont;
            finalScore.fontStyle = FontStyles.Normal;

            TMP_Text records = CreatePositionedText(mauveCard, "Records", "", 11f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.55f), new Vector2(0.94f, 0.58f), Color.clear);
            TMP_Text highest = CreatePositionedText(mauveCard, "Highest", "", 11f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.53f), new Vector2(0.94f, 0.55f), Color.clear);
            TMP_Text record = CreatePositionedText(mauveCard, "RecordIndicator", "", 13.5f, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.535f), new Vector2(0.94f, 0.585f), new Color(1f, 0.788f, 0.110f, 1f));
            record.fontStyle = FontStyles.Bold;

            GameObject summaryCard = EnsureChild(mauveCard, "SummaryCard", true, null);
            SetAnchors(summaryCard, new Vector2(0.045f, 0.040f), new Vector2(0.955f, 0.455f), Vector2.zero, Vector2.zero);
            Image cardImage = EnsureSingleComponent<Image>(summaryCard, null);
            cardImage.sprite = rounded;
            cardImage.type = Image.Type.Sliced;
            cardImage.color = new Color(1f, 0.906f, 0.839f, 1f); // #FFE7D6 warm cream
            cardImage.raycastTarget = false;

            Color coralLabel = StartMenuView.HardColor;
            TMP_Text modeLeft = CreatePositionedText(summaryCard, "ModeLeft", "MODO", 15f, TextAlignmentOptions.Right,
                new Vector2(0.06f, 0.77f), new Vector2(0.37f, 0.93f), coralLabel);
            modeLeft.fontStyle = FontStyles.Bold;
            TMP_Text modeRight = CreatePositionedText(summaryCard, "ModeRight", "DIFÍCIL", 15f, TextAlignmentOptions.Left,
                new Vector2(0.63f, 0.77f), new Vector2(0.94f, 0.93f), coralLabel);
            modeRight.fontStyle = FontStyles.Bold;

            // Mini difficulty mascot emblem with white outline + popping crown above its head (matches 13_gameover_card_complete.png)
            GameObject emblemOuter = EnsureChild(summaryCard, "ModeEmblem", true, null);
            RectTransform emblemRect = emblemOuter.GetComponent<RectTransform>();
            emblemRect.anchorMin = emblemRect.anchorMax = new Vector2(0.5f, 0.97f);
            emblemRect.sizeDelta = new Vector2(62f, 62f);
            emblemRect.anchoredPosition = Vector2.zero;

            // Popping white crown right above the mascot head
            GameObject crownHolder = EnsureChild(emblemOuter, "CrownPop", true, null);
            RectTransform crownPopRect = crownHolder.GetComponent<RectTransform>();
            crownPopRect.anchorMin = crownPopRect.anchorMax = new Vector2(0.5f, 0.5f);
            crownPopRect.sizeDelta = new Vector2(36f, 24f);
            crownPopRect.anchoredPosition = new Vector2(0f, 36f);
            Image crownPopImg = EnsureSingleComponent<Image>(crownHolder, null);
            crownPopImg.sprite = _iconCrownSprite;
            crownPopImg.preserveAspect = true;
            crownPopImg.color = new Color(1f, 0.93f, 0.89f, 1f);
            crownPopImg.raycastTarget = false;
            CanvasGroup crownPopGroup = EnsureSingleComponent<CanvasGroup>(crownHolder, null);

            RectTransform goLeftEar = BuildGameOverMiniEar(emblemOuter, "LeftEar", circle, new Vector2(-21f, 20f), 42f);
            RectTransform goRightEar = BuildGameOverMiniEar(emblemOuter, "RightEar", circle, new Vector2(21f, 20f), -42f);

            GameObject goWhiteRing = EnsureChild(emblemOuter, "WhiteRing", true, null);
            RectTransform goWhiteRect = goWhiteRing.GetComponent<RectTransform>();
            goWhiteRect.anchorMin = goWhiteRect.anchorMax = new Vector2(0.5f, 0.5f);
            goWhiteRect.sizeDelta = new Vector2(60f, 60f);
            goWhiteRect.anchoredPosition = Vector2.zero;
            Image goWhiteImg = EnsureSingleComponent<Image>(goWhiteRing, null);
            goWhiteImg.sprite = circle;
            goWhiteImg.color = Color.white;
            goWhiteImg.raycastTarget = false;

            GameObject goBlackRing = EnsureChild(emblemOuter, "BlackRing", true, null);
            RectTransform goBlackRect = goBlackRing.GetComponent<RectTransform>();
            goBlackRect.anchorMin = goBlackRect.anchorMax = new Vector2(0.5f, 0.5f);
            goBlackRect.sizeDelta = new Vector2(50f, 50f);
            goBlackRect.anchoredPosition = Vector2.zero;
            Image goBlackImg = EnsureSingleComponent<Image>(goBlackRing, null);
            goBlackImg.sprite = circle;
            goBlackImg.color = new Color(0.03f, 0.035f, 0.045f, 1f);
            goBlackImg.raycastTarget = false;

            GameObject goFaceObj = EnsureChild(emblemOuter, "Face", true, null);
            RectTransform goFaceRect = goFaceObj.GetComponent<RectTransform>();
            goFaceRect.anchorMin = goFaceRect.anchorMax = new Vector2(0.5f, 0.5f);
            goFaceRect.sizeDelta = new Vector2(40f, 40f);
            goFaceRect.anchoredPosition = Vector2.zero;
            Image goFaceImg = EnsureSingleComponent<Image>(goFaceObj, null);
            goFaceImg.sprite = circle;
            goFaceImg.color = StartMenuView.HardColor;
            goFaceImg.raycastTarget = false;

            BuildMiniMascotEye(goFaceObj, "LeftEye", circle, new Vector2(-8.2f, 0.5f));
            BuildMiniMascotEye(goFaceObj, "RightEye", circle, new Vector2(8.2f, 0.5f));
            RectTransform goLeftBrow = BuildMiniMascotBrow(goFaceObj, "LeftBrow", new Vector2(-8.2f, 6f), -20f);
            RectTransform goRightBrow = BuildMiniMascotBrow(goFaceObj, "RightBrow", new Vector2(8.2f, 6f), 20f);

            GameObject goMouthObj = EnsureChild(goFaceObj, "Mouth", true, null);
            RectTransform goMouthRect = goMouthObj.GetComponent<RectTransform>();
            goMouthRect.anchorMin = goMouthRect.anchorMax = new Vector2(0.5f, 0.5f);
            goMouthRect.sizeDelta = new Vector2(17f, 8.5f);
            goMouthRect.anchoredPosition = new Vector2(2f, -8.5f);
            Image goMouthImg = EnsureSingleComponent<Image>(goMouthObj, null);
            goMouthImg.sprite = _iconSmileSprite;
            goMouthImg.preserveAspect = true;
            goMouthImg.color = new Color(0.03f, 0.035f, 0.045f, 1f);
            goMouthImg.raycastTarget = false;

            CanvasGroup[] pills = new CanvasGroup[3];
            TMP_Text dayValue = CreateRecordPill(summaryCard, "Pill_Day", rounded, "Mejor del día",
                new Color(0.47f, 0.35f, 0.35f, 1f), new Color(1f, 0.788f, 0.110f, 1f),
                new Vector2(0.055f, 0.54f), new Vector2(0.945f, 0.73f), out pills[0]);
            TMP_Text weekValue = CreateRecordPill(summaryCard, "Pill_Week", rounded, "Mejor de la semana",
                new Color(0.49f, 0.35f, 0.38f, 1f), new Color(1f, 0.573f, 0.635f, 1f),
                new Vector2(0.055f, 0.31f), new Vector2(0.945f, 0.50f), out pills[1]);
            TMP_Text allTimeValue = CreateRecordPill(summaryCard, "Pill_AllTime", rounded, "Mejor histórico",
                new Color(0.46f, 0.34f, 0.38f, 1f), new Color(0.212f, 0.863f, 0.761f, 1f),
                new Vector2(0.055f, 0.08f), new Vector2(0.945f, 0.27f), out pills[2]);

            gameOver = EnsureSingleComponent<GameOverView>(gameOverObject, null);
            gameOver.ConfigureOverlay(goRootGroup, null, 0f);
            gameOver.ConfigureScore(finalScore, records, highest, record);
            gameOver.ConfigureReferenceCard(modeRight, dayValue, weekValue, allTimeValue, pills, modeLeft);
            gameOver.ConfigureSequenceElements(
                modalContentGroup,
                goPanelRect,
                goFaceImg,
                goLeftEar,
                goRightEar,
                goLeftBrow,
                goRightBrow,
                goMouthRect,
                crownPopRect,
                crownPopGroup,
                rainRootObj.GetComponent<RectTransform>(),
                rainPool);

            RemoveDirectChild(gameOverPanel, "UndoButton", null);
            gameOverSettings = CreateButton(gameOverPanel, "SettingsButton", "", rounded, theme, ButtonStyle.Danger,
                new Vector2(0.08f, 0.108f), new Vector2(0.28f, 0.208f));
            ConfigureSpriteIcon(gameOverSettings.gameObject, _iconHomeSprite, Color.white, 0.54f);
            newGame = CreateButton(gameOverPanel, "NewGameButton", "JUGAR DE\nNUEVO", rounded, theme, ButtonStyle.Primary,
                new Vector2(0.32f, 0.108f), new Vector2(0.92f, 0.208f));
            TMP_Text newGameLabel = newGame.GetComponentInChildren<TMP_Text>();
            if (newGameLabel != null)
            {
                newGameLabel.textWrappingMode = TextWrappingModes.Normal;
                newGameLabel.fontSize = 19f;
                newGameLabel.fontSizeMax = 19f;
                newGameLabel.color = Color.white;
            }
            gameOverUndo = CreateButton(gameOverPanel, "GameOverUndoButton", "DESHACER", rounded, theme, ButtonStyle.Secondary,
                new Vector2(0.22f, 0.01f), new Vector2(0.78f, 0.085f));
            Image undoGoImg = gameOverUndo.GetComponent<Image>();
            if (undoGoImg != null) undoGoImg.color = new Color(1f, 0.741f, 0.161f, 1f);
            TMP_Text undoGoLabel = gameOverUndo.GetComponentInChildren<TMP_Text>();
            if (undoGoLabel != null) undoGoLabel.color = new Color(0.11f, 0.09f, 0.07f, 1f);
            gameOver.ConfigureUndo(gameOverUndo);

            GameObject settingsObject = BuildOverlay(root, "SettingsOverlay", "AJUSTES", rounded, theme, out GameObject settingsPanel, new Vector2(360f, 610f));
            settings = EnsureSingleComponent<SettingsView>(settingsObject, null);
            settings.ConfigureOverlay(settingsObject.GetComponent<CanvasGroup>(), settingsPanel.GetComponent<RectTransform>(), theme.ModalEnterDuration);
            RemoveDirectChild(settingsPanel, "MusicButton", null);
            RemoveDirectChild(settingsPanel, "MusicMinus", null);
            RemoveDirectChild(settingsPanel, "MusicPlus", null);
            settingsButtons = new Dictionary<string, Button>(StringComparer.Ordinal);
            float y = 0.680f;
            const float step = 0.088f;
            const float rowHeight = 0.074f;
            settingsButtons["FPS"] = CreateButton(settingsPanel, "FpsButton", "60 FPS", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + rowHeight));
            TMP_Text fps = settingsButtons["FPS"].GetComponentInChildren<TMP_Text>(); y -= step;
            settingsButtons["Difficulty"] = CreateButton(settingsPanel, "DifficultyButton", "PRÓXIMA: MEDIO", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + rowHeight));
            TMP_Text difficulty = settingsButtons["Difficulty"].GetComponentInChildren<TMP_Text>(); y -= step;
            settingsButtons["Shake"] = CreateButton(settingsPanel, "ShakeButton", "VIBRACIÓN: SÍ", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + rowHeight));
            TMP_Text shakeLabel = settingsButtons["Shake"].GetComponentInChildren<TMP_Text>(); y -= step;
            settingsButtons["Haptics"] = CreateButton(settingsPanel, "HapticsButton", "HÁPTICA: SÍ", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + rowHeight));
            TMP_Text hapticsLabel = settingsButtons["Haptics"].GetComponentInChildren<TMP_Text>(); y -= step;
            settingsButtons["Effects"] = CreateButton(settingsPanel, "EffectsButton", "EFECTOS: SÍ", rounded, theme, ButtonStyle.Secondary, new Vector2(0.08f, y), new Vector2(0.92f, y + rowHeight));
            TMP_Text effectsLabel = settingsButtons["Effects"].GetComponentInChildren<TMP_Text>(); y -= step;
            settingsButtons["EffectsMinus"] = CreateButton(settingsPanel, "EffectsMinus", "FX -", rounded, theme, ButtonStyle.Ghost, new Vector2(0.08f, y), new Vector2(0.48f, y + rowHeight));
            settingsButtons["EffectsPlus"] = CreateButton(settingsPanel, "EffectsPlus", "FX +", rounded, theme, ButtonStyle.Ghost, new Vector2(0.52f, y), new Vector2(0.92f, y + rowHeight));
            settingsButtons["Close"] = CreateButton(settingsPanel, "CloseButton", "CERRAR", rounded, theme, ButtonStyle.Primary, new Vector2(0.20f, 0.032f), new Vector2(0.80f, 0.114f));
            TMP_Text status = CreatePositionedText(settingsPanel, "StatusLabel", "VIBRACIÓN SÍ  HÁPTICA SÍ\nEFECTOS SÍ 100%", 10.5f,
                TextAlignmentOptions.Center, new Vector2(0.05f, 0.135f), new Vector2(0.95f, 0.220f), theme.SecondaryText);
            settings.ConfigureLabels(fps, difficulty, status, effectsLabel, null, shakeLabel, hapticsLabel);
            settingsObject.transform.SetAsLastSibling();
            quickHelp.transform.SetAsLastSibling();
        }

        private static void BuildStartMenuOverlay(
            GameObject root,
            Sprite rounded,
            Sprite tileSprite,
            Sprite circle,
            VisualTheme theme,
            out StartMenuView startMenu,
            out Button playButton,
            out Button helpButton,
            out Button settingsButton)
        {
            GameObject overlay = EnsureChild(root, "StartMenuOverlay", true, null);
            StretchToParent(overlay.GetComponent<RectTransform>());
            Image scrim = EnsureSingleComponent<Image>(overlay, null);
            scrim.sprite = null;
            scrim.color = new Color(0.129f, 0.125f, 0.137f, 1f); // #212023 exact reference lower charcoal
            scrim.raycastTarget = true;
            CanvasGroup group = EnsureSingleComponent<CanvasGroup>(overlay, null);

            // Top blurred tile-mosaic header banner (MUST stay behind title, description & mascot!)
            GameObject topBanner = EnsureChild(overlay, "TopHeaderBackdrop", true, null);
            SetAnchors(topBanner, new Vector2(0f, 0.642f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            Image topBannerImg = EnsureSingleComponent<Image>(topBanner, null);
            topBannerImg.sprite = _menuHeaderBackdropSprite;
            topBannerImg.type = Image.Type.Simple;
            topBannerImg.color = Color.white;
            topBannerImg.raycastTarget = false;
            topBanner.transform.SetAsFirstSibling();

            // Lower solid matte charcoal sheet dividing cleanly right through the mascot center
            GameObject sheet = EnsureChild(overlay, "LowerSheet", true, null);
            SetAnchors(sheet, new Vector2(0f, 0f), new Vector2(1f, 0.644f), Vector2.zero, Vector2.zero);
            Image sheetImage = EnsureSingleComponent<Image>(sheet, null);
            sheetImage.sprite = null;
            sheetImage.color = new Color(0.129f, 0.125f, 0.137f, 1f); // #212023 exact reference charcoal
            sheetImage.raycastTarget = false;
            sheet.transform.SetSiblingIndex(1);

            // Header bar: crisp condensed NUMBER DROP title + bold 6-tooth Settings gear
            TMP_Text title = CreatePositionedText(overlay, "MenuTitle", "NUMBER DROP", 33f, TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.888f), new Vector2(0.84f, 0.954f), Color.white);
            if (theme.DigitFont != null) title.font = theme.DigitFont;
            title.fontStyle = FontStyles.Normal; // No synthetic double-bold on Black font!
            title.rectTransform.localScale = new Vector3(0.88f, 1f, 1f);
            title.characterSpacing = 1.2f;
            title.transform.SetSiblingIndex(2);

            settingsButton = CreateIconButton(overlay, "MenuSettingsButton", "", circle, theme,
                new Color(0.06f, 0.08f, 0.10f, 0.45f), Color.white,
                new Vector2(0.842f, 0.892f), new Vector2(0.968f, 0.952f), 22f);
            ConfigureSpriteIcon(settingsButton.gameObject, _iconGearSprite, Color.white, 0.78f);
            settingsButton.transform.SetSiblingIndex(3);

            // Clean readable sans-serif description (LiberationSans Bold — airy & crisp, NEVER bloated!)
            TMP_Text description = CreatePositionedText(
                overlay,
                "MenuDescription",
                "Gana puntos dejando caer bloques sobre otros bloques con el mismo número para combinarlos en números más grandes. ¡El juego termina cuando los bloques llegan a la cima!",
                18.5f,
                TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.735f),
                new Vector2(0.95f, 0.880f),
                new Color(0.97f, 0.98f, 0.99f, 0.98f));
            if (_cleanBodyFont != null) description.font = _cleanBodyFont;
            description.fontStyle = FontStyles.Bold;
            description.textWrappingMode = TextWrappingModes.Normal;
            description.enableAutoSizing = true;
            description.fontSizeMin = 14f;
            description.fontSizeMax = 18.5f;
            description.lineSpacing = 5f;
            description.characterSpacing = -0.2f;
            description.transform.SetSiblingIndex(4);

            // Real-time procedural SDF vector mascot centered right on the sheet divide (live continuous morph on drag!)
            GameObject mascotObj = EnsureChild(overlay, "MascotRoot", true, null);
            RectTransform mascotRect = mascotObj.GetComponent<RectTransform>();
            mascotRect.anchorMin = mascotRect.anchorMax = new Vector2(0.5f, 0.6385f);
            mascotRect.sizeDelta = new Vector2(182f, 182f);
            mascotRect.anchoredPosition = Vector2.zero;
            mascotObj.transform.SetAsLastSibling();
            string[] legacyMascotParts =
            {
                "LeftEar", "RightEar", "OuterHalo", "BlackRing", "Face",
                "MascotEasySprite", "MascotMediumSprite", "MascotHardSprite"
            };
            for (int i = 0; i < legacyMascotParts.Length; i++)
                RemoveDirectChild(mascotObj, legacyMascotParts[i], null);

            GameObject mascotVecObj = EnsureChild(mascotObj, "MascotVector", true, null);
            StretchToParent(mascotVecObj.GetComponent<RectTransform>());
            ProceduralMascotGraphic mascotGraphic = EnsureSingleComponent<ProceduralMascotGraphic>(mascotVecObj, null);
            mascotGraphic.material = _mascotMaterial;
            mascotGraphic.raycastTarget = false;
            mascotGraphic.SetMorphState(0.5f, StartMenuView.MediumColor);

            // Rolling Difficulty Label inside RectMask2D (crisp tall condensed style — no double-bold bloat!)
            GameObject labelViewport = EnsureChild(overlay, "DifficultyLabelViewport", true, null);
            SetAnchors(labelViewport, new Vector2(0.10f, 0.450f), new Vector2(0.90f, 0.540f), Vector2.zero, Vector2.zero);
            EnsureSingleComponent<RectMask2D>(labelViewport, null);
            GameObject labelTrackObj = EnsureChild(labelViewport, "LabelTrack", true, null);
            RectTransform labelTrackRect = labelTrackObj.GetComponent<RectTransform>();
            labelTrackRect.anchorMin = labelTrackRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelTrackRect.sizeDelta = new Vector2(300f, 190f);
            labelTrackRect.anchoredPosition = Vector2.zero;

            const float labelStep = 60f;
            TMP_Text easyLbl = CreateMenuRollingLabel(labelTrackObj, "LabelEasy", "FÁCIL", StartMenuView.EasyColor, labelStep, theme);
            TMP_Text mediumLbl = CreateMenuRollingLabel(labelTrackObj, "LabelMedium", "MEDIO", StartMenuView.MediumColor, 0f, theme);
            TMP_Text hardLbl = CreateMenuRollingLabel(labelTrackObj, "LabelHard", "DIFÍCIL", StartMenuView.HardColor, -labelStep, theme);

            // Chunky Reference Difficulty Slider: thick #3A3B40 capsule + #1F1D1E well + BIG white ring knob with deeper accent dot
            GameObject sliderObj = EnsureChild(overlay, "DifficultySlider", true, null);
            SetAnchors(sliderObj, new Vector2(0.205f, 0.346f), new Vector2(0.795f, 0.418f), Vector2.zero, Vector2.zero);
            Slider slider = EnsureSingleComponent<Slider>(sliderObj, null);
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.None;

            GameObject trackOuter = EnsureChild(sliderObj, "TrackOuter", true, null);
            SetAnchors(trackOuter, new Vector2(0f, 0.12f), new Vector2(1f, 0.88f), Vector2.zero, Vector2.zero);
            Image trackOuterImg = EnsureSingleComponent<Image>(trackOuter, null);
            trackOuterImg.sprite = rounded;
            trackOuterImg.type = Image.Type.Sliced;
            trackOuterImg.color = new Color(0.227f, 0.231f, 0.251f, 1f); // #3A3B40 exact reference border
            trackOuterImg.raycastTarget = true;

            GameObject trackInner = EnsureChild(trackOuter, "TrackInner", true, null);
            RectTransform trackInnerRect = trackInner.GetComponent<RectTransform>();
            trackInnerRect.anchorMin = Vector2.zero; trackInnerRect.anchorMax = Vector2.one;
            trackInnerRect.offsetMin = new Vector2(6.5f, 6.5f); trackInnerRect.offsetMax = new Vector2(-6.5f, -6.5f);
            Image trackInnerImg = EnsureSingleComponent<Image>(trackInner, null);
            trackInnerImg.sprite = rounded;
            trackInnerImg.type = Image.Type.Sliced;
            trackInnerImg.color = new Color(0.122f, 0.114f, 0.118f, 1f); // #1F1D1E exact reference track inner
            trackInnerImg.raycastTarget = false;

            GameObject fillObj = EnsureChild(trackInner, "Fill", true, null);
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = new Vector2(0.5f, 1f);
            fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
            Image fillImg = EnsureSingleComponent<Image>(fillObj, null);
            fillImg.sprite = rounded;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = StartMenuView.MediumColor;
            fillImg.raycastTarget = false;

            GameObject handleArea = EnsureChild(sliderObj, "HandleSlideArea", true, null);
            RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero; handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(32f, 0f); handleAreaRect.offsetMax = new Vector2(-32f, 0f);

            GameObject handleObj = EnsureChild(handleArea, "Handle", true, null);
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0f);
            handleRect.anchorMax = new Vector2(0.5f, 1f);
            handleRect.sizeDelta = new Vector2(72f, 0f);
            handleRect.anchoredPosition = Vector2.zero;
            Image handleImg = EnsureSingleComponent<Image>(handleObj, null);
            handleImg.sprite = circle;
            handleImg.type = Image.Type.Simple;
            handleImg.preserveAspect = true;
            handleImg.color = Color.white;
            handleImg.raycastTarget = true;
            Shadow handleShadow = EnsureSingleComponent<Shadow>(handleObj, null);
            handleShadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            handleShadow.effectDistance = new Vector2(0f, -3f);

            GameObject handleDot = EnsureChild(handleObj, "InnerDot", true, null);
            RectTransform handleDotRect = handleDot.GetComponent<RectTransform>();
            handleDotRect.anchorMin = handleDotRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleDotRect.sizeDelta = new Vector2(39f, 39f);
            handleDotRect.anchoredPosition = Vector2.zero;
            Image handleDotImg = EnsureSingleComponent<Image>(handleDot, null);
            handleDotImg.sprite = circle;
            handleDotImg.type = Image.Type.Simple;
            handleDotImg.color = StartMenuView.MediumDotColor;
            handleDotImg.raycastTarget = false;

            slider.fillRect = null;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            slider.value = 0.5f;

            // Action row: crisp arcade rounded-RECTANGLE JUGAR button + crisp rounded-SQUARE purple ? button (exact match to m_001/m_005/m_009!)
            playButton = CreateButton(overlay, "MenuPlayButton", "JUGAR", tileSprite, theme, ButtonStyle.Primary,
                new Vector2(0.248f, 0.148f), new Vector2(0.752f, 0.236f));
            StyleArcadeRectButton(playButton, StartMenuView.MediumColor, 36f);
            Image playImg = playButton.GetComponent<Image>();

            helpButton = CreateButton(overlay, "MenuHelpButton", "?", tileSprite, theme, ButtonStyle.Secondary,
                new Vector2(0.816f, 0.160f), new Vector2(0.958f, 0.224f));
            RectTransform helpRect = helpButton.GetComponent<RectTransform>();
            helpRect.anchorMin = helpRect.anchorMax = new Vector2(0.885f, 0.192f);
            helpRect.sizeDelta = new Vector2(60f, 60f);
            helpRect.anchoredPosition = Vector2.zero;
            StyleArcadeRectButton(helpButton, new Color(0.580f, 0.349f, 0.600f, 1f), 32f); // #945999 crisp square!
            TMP_Text helpLbl = helpButton.GetComponentInChildren<TMP_Text>();
            if (helpLbl != null && _cleanBodyFont != null)
            {
                helpLbl.font = _cleanBodyFont;
                helpLbl.fontStyle = FontStyles.Bold;
                helpLbl.rectTransform.localScale = Vector3.one;
            }

            startMenu = EnsureSingleComponent<StartMenuView>(overlay, null);
            startMenu.ConfigureOverlay(group, null, 0f);
            startMenu.ConfigureControls(slider, fillRect, fillImg, handleDotImg, playImg);
            startMenu.ConfigureRollingLabel(labelTrackRect, easyLbl, mediumLbl, hardLbl, labelStep);
            startMenu.ConfigureProceduralMascot(mascotRect, mascotGraphic);
            startMenu.SetDifficultyImmediate(GameDifficulty.Normal);
        }

        private static Material EnsureMascotMaterial(List<string> report)
        {
            Shader shader = Shader.Find(MascotShaderName);
            if (shader == null)
            {
                Debug.LogError("Mascot vector shader not found: " + MascotShaderName);
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MascotMaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MascotMaterialPath);
                report.Add("Created procedural mascot SDF material at " + MascotMaterialPath + ".");
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_Color", Color.white);
            mat.SetColor("_HaloColor", new Color(0.227f, 0.224f, 0.220f, 1f)); // #3A3938 exact reference halo
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Image CreateMascotSpriteLayer(GameObject parent, string name, Sprite sprite)
        {
            GameObject child = EnsureChild(parent, name, true, null);
            StretchToParent(child.GetComponent<RectTransform>());
            Image img = EnsureSingleComponent<Image>(child, null);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
            return img;
        }

        private static void StyleArcadeRectButton(Button button, Color fillColor, float fontSize)
        {
            if (button == null) return;
            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.25f; // Crisp ~11px arcade corners matching reference m_001/m_026!
                img.color = fillColor;
            }
            Shadow shadow = button.GetComponent<Shadow>();
            if (shadow != null)
            {
                shadow.effectColor = new Color(0f, 0f, 0f, 0.28f);
                shadow.effectDistance = new Vector2(0f, -3f);
            }
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.color = Color.white;
                label.fontStyle = FontStyles.Normal; // Never double-bold Montserrat-Black!
                label.fontSize = fontSize;
                label.fontSizeMax = fontSize;
                label.fontSizeMin = Mathf.Max(11f, fontSize * 0.65f);
                label.characterSpacing = 1.0f;
                label.rectTransform.localScale = new Vector3(0.88f, 1f, 1f);
            }
        }

        private static RectTransform BuildGameOverMiniEar(GameObject parent, string name, Sprite circle, Vector2 position, float angle)
        {
            GameObject ear = EnsureChild(parent, name, true, null);
            RectTransform rect = ear.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(22f, 28f);
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image outer = EnsureSingleComponent<Image>(ear, null);
            outer.sprite = circle;
            outer.color = Color.white;
            outer.raycastTarget = false;

            GameObject inner = EnsureChild(ear, "Inner", true, null);
            RectTransform innerRect = inner.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero; innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(4f, 4f); innerRect.offsetMax = new Vector2(-4f, -4f);
            Image innerImg = EnsureSingleComponent<Image>(inner, null);
            innerImg.sprite = circle;
            innerImg.color = new Color(0.03f, 0.035f, 0.045f, 1f);
            innerImg.raycastTarget = false;
            return rect;
        }

        private static void BuildMiniMascotEye(GameObject parent, string name, Sprite circle, Vector2 position)
        {
            GameObject eye = EnsureChild(parent, name, true, null);
            RectTransform eyeRect = eye.GetComponent<RectTransform>();
            eyeRect.anchorMin = eyeRect.anchorMax = new Vector2(0.5f, 0.5f);
            eyeRect.sizeDelta = new Vector2(11.5f, 11.5f);
            eyeRect.anchoredPosition = position;
            Image eyeImg = EnsureSingleComponent<Image>(eye, null);
            eyeImg.sprite = circle;
            eyeImg.color = new Color(0.03f, 0.035f, 0.045f, 1f);
            eyeImg.raycastTarget = false;

            GameObject glint = EnsureChild(eye, "Glint", true, null);
            RectTransform glintRect = glint.GetComponent<RectTransform>();
            glintRect.anchorMin = glintRect.anchorMax = new Vector2(0.5f, 0.5f);
            glintRect.sizeDelta = new Vector2(3.6f, 3.6f);
            glintRect.anchoredPosition = new Vector2(-1.8f, 1.8f);
            Image glintImg = EnsureSingleComponent<Image>(glint, null);
            glintImg.sprite = circle;
            glintImg.color = Color.white;
            glintImg.raycastTarget = false;
        }

        private static RectTransform BuildMiniMascotBrow(GameObject parent, string name, Vector2 position, float angle)
        {
            GameObject brow = EnsureChild(parent, name, true, null);
            RectTransform rect = brow.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(15f, 6.5f);
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image img = EnsureSingleComponent<Image>(brow, null);
            img.sprite = null;
            img.color = StartMenuView.HardColor;
            img.raycastTarget = false;
            return rect;
        }

        private static RectTransform BuildMascotEar(GameObject parent, string name, Sprite circle, Vector2 position, float angle)
        {
            GameObject ear = EnsureChild(parent, name, true, null);
            RectTransform rect = ear.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(40f, 48f);
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image outer = EnsureSingleComponent<Image>(ear, null);
            outer.sprite = circle;
            outer.color = new Color(0.215f, 0.222f, 0.242f, 1f);
            outer.raycastTarget = false;

            GameObject inner = EnsureChild(ear, "Inner", true, null);
            RectTransform innerRect = inner.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero; innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(5f, 5f); innerRect.offsetMax = new Vector2(-5f, -5f);
            Image innerImg = EnsureSingleComponent<Image>(inner, null);
            innerImg.sprite = circle;
            innerImg.color = new Color(0.03f, 0.035f, 0.045f, 1f);
            innerImg.raycastTarget = false;
            return rect;
        }

        private static RectTransform BuildMascotEye(GameObject parent, string name, Sprite circle, Vector2 position)
        {
            GameObject eye = EnsureChild(parent, name, true, null);
            RectTransform eyeRect = eye.GetComponent<RectTransform>();
            eyeRect.anchorMin = eyeRect.anchorMax = new Vector2(0.5f, 0.5f);
            eyeRect.sizeDelta = new Vector2(21f, 21f);
            eyeRect.anchoredPosition = position;
            Image eyeImg = EnsureSingleComponent<Image>(eye, null);
            eyeImg.sprite = circle;
            eyeImg.color = new Color(0.03f, 0.035f, 0.045f, 1f);
            eyeImg.raycastTarget = false;

            GameObject glint = EnsureChild(eye, "Glint", true, null);
            RectTransform glintRect = glint.GetComponent<RectTransform>();
            glintRect.anchorMin = glintRect.anchorMax = new Vector2(0.5f, 0.5f);
            glintRect.sizeDelta = new Vector2(6.5f, 6.5f);
            glintRect.anchoredPosition = new Vector2(-3.5f, 3.5f);
            Image glintImg = EnsureSingleComponent<Image>(glint, null);
            glintImg.sprite = circle;
            glintImg.color = Color.white;
            glintImg.raycastTarget = false;
            return glintRect;
        }

        private static RectTransform BuildMascotBrow(GameObject parent, string name, Vector2 position, float angle)
        {
            GameObject brow = EnsureChild(parent, name, true, null);
            RectTransform rect = brow.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(26f, 11f);
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image img = EnsureSingleComponent<Image>(brow, null);
            img.sprite = null;
            img.color = Color.white; // tinted dynamically? Wait: brows cut eyes using face color!
            img.raycastTarget = false;
            return rect;
        }

        private static TMP_Text CreateMenuRollingLabel(GameObject parent, string name, string text, Color color, float yOffset, VisualTheme theme)
        {
            GameObject obj = EnsureChild(parent, name, true, null);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(300f, 64f);
            rect.anchoredPosition = new Vector2(0f, yOffset);
            TMP_Text label = EnsureText(obj, text, 48f, TextAlignmentOptions.Center, color);
            if (theme != null && theme.DigitFont != null) label.font = theme.DigitFont;
            label.fontStyle = FontStyles.Normal; // Crisp tall condensed look — no double-bold bloat!
            label.rectTransform.localScale = new Vector3(0.90f, 1f, 1f);
            label.characterSpacing = 1.2f;
            return label;
        }

        private static void BuildContinueOverlay(
            GameObject root,
            Sprite rounded,
            Sprite tileSprite,
            VisualTheme theme,
            out ContinueGameView continueView,
            out Button restartButton,
            out Button resumeButton)
        {
            // Reference 05_continue_modal.png: open warm-yellow title over dimmed saved board + crisp arcade REINICIAR (coral) / CONTINUAR (green)
            GameObject overlay = BuildOverlay(root, "ContinueGameOverlay", "¿Continuar tu\njuego anterior?", rounded, theme, out GameObject panel, new Vector2(376f, 520f));
            Image shade = overlay.GetComponent<Image>();
            if (shade != null) shade.color = new Color(0.115f, 0.115f, 0.155f, 0.86f);
            StyleTransparentOverlayPanel(panel);
            TMP_Text title = panel.transform.Find("Title").GetComponent<TMP_Text>();
            title.color = new Color(1f, 0.737f, 0.165f, 1f); // #FFBC2A
            title.fontStyle = FontStyles.Normal;
            title.rectTransform.localScale = new Vector3(0.90f, 1f, 1f);
            title.fontSize = 34f;
            title.fontSizeMax = 34f;
            title.characterSpacing = 0f;
            title.textWrappingMode = TextWrappingModes.Normal;
            SetAnchors(title.gameObject, new Vector2(0.02f, 0.68f), new Vector2(0.98f, 0.96f), Vector2.zero, Vector2.zero);

            continueView = EnsureSingleComponent<ContinueGameView>(overlay, null);
            continueView.ConfigureOverlay(overlay.GetComponent<CanvasGroup>(), panel.GetComponent<RectTransform>(), theme.ModalEnterDuration);

            restartButton = CreateButton(panel, "ContinueRestartButton", "REINICIAR", tileSprite, theme, ButtonStyle.Danger,
                new Vector2(0.03f, 0.16f), new Vector2(0.475f, 0.300f));
            StyleArcadeRectButton(restartButton, StartMenuView.HardColor, 19.5f);

            resumeButton = CreateButton(panel, "ContinueResumeButton", "CONTINUAR", tileSprite, theme, ButtonStyle.Primary,
                new Vector2(0.525f, 0.16f), new Vector2(0.97f, 0.300f));
            StyleArcadeRectButton(resumeButton, StartMenuView.EasyColor, 19.5f);
        }

        private static void BuildQuickHelpOverlay(
            GameObject root,
            Sprite rounded,
            Sprite tileSprite,
            Sprite circle,
            VisualTheme theme,
            out QuickHelpView quickHelp,
            out Button closeButton)
        {
            // Reference m_026.png: dark #1F1C20 rounded modal + bright white inner card with mini-board visuals + dots + crisp < OK > buttons
            GameObject overlay = BuildOverlay(root, "QuickHelpOverlay", "CÓMO JUGAR", rounded, theme, out GameObject panel, new Vector2(398f, 740f));
            Image shade = overlay.GetComponent<Image>();
            if (shade != null) shade.color = new Color(0.04f, 0.04f, 0.06f, 0.80f);
            Image panelImg = panel.GetComponent<Image>();
            if (panelImg != null) panelImg.color = new Color(0.122f, 0.110f, 0.125f, 1f); // #1F1C20
            Outline panelOutline = panel.GetComponent<Outline>();
            if (panelOutline != null) panelOutline.effectColor = new Color(1f, 1f, 1f, 0.05f);
            RemoveDirectChild(panel, "AccentBar", null);
            RemoveDirectChild(panel, "HelpBody", null);

            TMP_Text title = panel.transform.Find("Title").GetComponent<TMP_Text>();
            if (title != null)
            {
                if (theme.DigitFont != null) title.font = theme.DigitFont;
                title.fontStyle = FontStyles.Normal;
                title.rectTransform.localScale = new Vector3(0.88f, 1f, 1f);
                title.fontSize = 31f;
                title.fontSizeMax = 31f;
                title.color = Color.white;
                SetAnchors(title.gameObject, new Vector2(0.06f, 0.905f), new Vector2(0.94f, 0.975f), Vector2.zero, Vector2.zero);
            }

            // Bright white inner card (exact match to m_026)
            GameObject whiteCard = EnsureChild(panel, "HelpWhiteCard", true, null);
            SetAnchors(whiteCard, new Vector2(0.045f, 0.195f), new Vector2(0.955f, 0.892f), Vector2.zero, Vector2.zero);
            Image cardImg = EnsureSingleComponent<Image>(whiteCard, null);
            cardImg.sprite = rounded;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;
            cardImg.raycastTarget = false;

            // Dark mini-board illustration container inside top 62% of white card
            GameObject visualFrame = EnsureChild(whiteCard, "VisualFrame", true, null);
            SetAnchors(visualFrame, new Vector2(0.045f, 0.345f), new Vector2(0.955f, 0.965f), Vector2.zero, Vector2.zero);
            Image visualBg = EnsureSingleComponent<Image>(visualFrame, null);
            visualBg.sprite = tileSprite;
            visualBg.type = Image.Type.Sliced;
            visualBg.pixelsPerUnitMultiplier = 1.6f;
            visualBg.color = new Color(0.173f, 0.184f, 0.220f, 1f); // #2C2F38 exact reference diagram bg
            visualBg.raycastTarget = false;

            // Build 5 clean step diagrams inside visualFrame
            GameObject[] visuals = new GameObject[5];
            for (int p = 0; p < visuals.Length; p++)
            {
                GameObject page = EnsureChild(visualFrame, "HelpStep_" + p, true, null);
                StretchToParent(page.GetComponent<RectTransform>());
                BuildHelpStepDiagram(page, p, tileSprite, circle, theme);
                visuals[p] = page;
            }

            // Crisp readable dark-charcoal step caption in bottom 33% of white card
            TMP_Text body = CreatePositionedText(
                whiteCard,
                "HelpCaption",
                "Pulsa y arrastra para seleccionar la columna en la que deseas colocar el bloque.",
                20.5f,
                TextAlignmentOptions.Center,
                new Vector2(0.07f, 0.04f),
                new Vector2(0.93f, 0.32f),
                new Color(0.18f, 0.18f, 0.21f, 1f));
            if (_cleanBodyFont != null) body.font = _cleanBodyFont;
            body.fontStyle = FontStyles.Bold;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 15f;
            body.fontSizeMax = 21.0f;
            body.lineSpacing = 4f;

            // 5 Carousel indicator dots
            GameObject dotsRow = EnsureChild(panel, "HelpDotsRow", true, null);
            SetAnchors(dotsRow, new Vector2(0.24f, 0.132f), new Vector2(0.76f, 0.176f), Vector2.zero, Vector2.zero);
            Image[] dots = new Image[5];
            for (int i = 0; i < dots.Length; i++)
            {
                GameObject dotObj = EnsureChild(dotsRow, "Dot_" + i, true, null);
                RectTransform dr = dotObj.GetComponent<RectTransform>();
                dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f);
                dr.sizeDelta = new Vector2(13f, 13f);
                dr.anchoredPosition = new Vector2((i - 2f) * 24f, 0f);
                Image di = EnsureSingleComponent<Image>(dotObj, null);
                di.sprite = circle;
                di.color = new Color(0.941f, 0.827f, 0.604f, 1f);
                di.raycastTarget = false;
                dots[i] = di;
            }

            // Bottom navigation row: < (prev), OK (purple crisp rect), > (next)
            Color purpleBtn = new Color(0.580f, 0.349f, 0.600f, 1f); // #945999
            Button prevBtn = CreateButton(panel, "QuickHelpPrevButton", "<", tileSprite, theme, ButtonStyle.Secondary,
                new Vector2(0.06f, 0.030f), new Vector2(0.21f, 0.115f));
            StyleArcadeRectButton(prevBtn, new Color(0.420f, 0.490f, 0.505f, 1f), 26f);
            ColorBlock prevColors = prevBtn.colors;
            prevColors.disabledColor = new Color(0.85f, 0.88f, 0.90f, 0.92f);
            prevBtn.colors = prevColors;

            closeButton = CreateButton(panel, "QuickHelpCloseButton", "OK", tileSprite, theme, ButtonStyle.Primary,
                new Vector2(0.25f, 0.030f), new Vector2(0.75f, 0.115f));
            StyleArcadeRectButton(closeButton, purpleBtn, 27f);

            Button nextBtn = CreateButton(panel, "QuickHelpNextButton", ">", tileSprite, theme, ButtonStyle.Secondary,
                new Vector2(0.79f, 0.030f), new Vector2(0.94f, 0.115f));
            StyleArcadeRectButton(nextBtn, purpleBtn, 26f);

            quickHelp = EnsureSingleComponent<QuickHelpView>(overlay, null);
            quickHelp.ConfigureOverlay(overlay.GetComponent<CanvasGroup>(), panel.GetComponent<RectTransform>(), theme.ModalEnterDuration);
            quickHelp.ConfigureCarousel(body, visuals, dots, prevBtn, nextBtn);
        }

        private static void BuildHelpStepDiagram(GameObject page, int stepIndex, Sprite tileSprite, Sprite circle, VisualTheme theme)
        {
            for (int i = page.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(page.transform.GetChild(i).gameObject);

            // Mini 5x6 board silhouette inside each help diagram
            GameObject miniBoard = EnsureChild(page, "MiniBoard", true, null);
            SetAnchors(miniBoard, new Vector2(0.18f, 0.08f), new Vector2(0.82f, 0.80f), Vector2.zero, Vector2.zero);
            Image mbImg = EnsureSingleComponent<Image>(miniBoard, null);
            mbImg.sprite = tileSprite;
            mbImg.type = Image.Type.Sliced;
            mbImg.pixelsPerUnitMultiplier = 2.0f;
            mbImg.color = new Color(0.115f, 0.122f, 0.145f, 1f);
            mbImg.raycastTarget = false;

            Color c2 = new Color(0.988f, 0.451f, 0.431f, 1f);
            Color c8 = new Color(1.000f, 0.741f, 0.000f, 1f);
            Color c16 = new Color(0.451f, 0.788f, 0.349f, 1f);
            Color c32 = new Color(0.329f, 0.741f, 0.988f, 1f);
            Color c64 = new Color(0.996f, 0.659f, 0.431f, 1f);

            if (stepIndex == 0)
            {
                // Step 1: Dragging tile 2 over middle column (subtle dark stripe, matching m_026)
                GameObject colHi = EnsureChild(miniBoard, "ColHighlight", true, null);
                SetAnchors(colHi, new Vector2(0.40f, 0.02f), new Vector2(0.60f, 0.98f), Vector2.zero, Vector2.zero);
                Image hi = EnsureSingleComponent<Image>(colHi, null);
                hi.color = new Color(1f, 1f, 1f, 0.035f);
                hi.raycastTarget = false;
                CreateMiniHelpTile(page, "Staged2", "2", c2, new Vector2(0.50f, 0.84f), 40f, tileSprite, theme);
            }
            else if (stepIndex == 1)
            {
                // Step 2: Dropping tile 2 down with subtle trail
                GameObject trail = EnsureChild(miniBoard, "Trail", true, null);
                SetAnchors(trail, new Vector2(0.41f, 0.24f), new Vector2(0.59f, 0.94f), Vector2.zero, Vector2.zero);
                Image trImg = EnsureSingleComponent<Image>(trail, null);
                trImg.sprite = _dropTrailSprite;
                trImg.color = new Color(c2.r, c2.g, c2.b, 0.55f);
                trImg.raycastTarget = false;
                CreateMiniHelpTile(miniBoard, "Fall2", "2", c2, new Vector2(0.50f, 0.20f), 38f, tileSprite, theme);
            }
            else if (stepIndex == 2)
            {
                // Step 3: Cascade merge 8 + 8 -> 16 -> 32
                CreateMiniHelpTile(miniBoard, "M8a", "8", c8, new Vector2(0.26f, 0.52f), 34f, tileSprite, theme);
                CreateMiniHelpTile(miniBoard, "M8b", "8", c8, new Vector2(0.26f, 0.24f), 34f, tileSprite, theme);
                CreateMiniHelpTile(miniBoard, "M16", "16", c16, new Vector2(0.53f, 0.38f), 38f, tileSprite, theme);
                CreateMiniHelpTile(miniBoard, "M32", "32", c32, new Vector2(0.80f, 0.38f), 42f, tileSprite, theme);
            }
            else if (stepIndex == 3)
            {
                // Step 4: Overflow merge on a full column topped with 64
                CreateMiniHelpTile(miniBoard, "F1", "2", c2, new Vector2(0.50f, 0.14f), 28f, tileSprite, theme);
                CreateMiniHelpTile(miniBoard, "F2", "8", c8, new Vector2(0.50f, 0.33f), 28f, tileSprite, theme);
                CreateMiniHelpTile(miniBoard, "F3", "16", c16, new Vector2(0.50f, 0.52f), 28f, tileSprite, theme);
                CreateMiniHelpTile(miniBoard, "F4", "32", c32, new Vector2(0.50f, 0.71f), 28f, tileSprite, theme);
                CreateMiniHelpTile(miniBoard, "F5", "64", c64, new Vector2(0.50f, 0.90f), 28f, tileSprite, theme);
                CreateMiniHelpTile(page, "Incoming64", "64", c64, new Vector2(0.50f, 0.87f), 34f, tileSprite, theme);
            }
            else
            {
                // Step 5: 10 Undos + 3 Difficulty badges
                GameObject undoIcon = EnsureChild(miniBoard, "UndoIcon", true, null);
                RectTransform ur = undoIcon.GetComponent<RectTransform>();
                ur.anchorMin = ur.anchorMax = new Vector2(0.50f, 0.62f);
                ur.sizeDelta = new Vector2(58f, 58f);
                ur.anchoredPosition = Vector2.zero;
                Image uImg = EnsureSingleComponent<Image>(undoIcon, null);
                uImg.sprite = _undoCircleSprite != null ? _undoCircleSprite : circle;
                uImg.color = new Color(1f, 0.741f, 0.161f, 1f);
                uImg.raycastTarget = false;
                ConfigureSpriteIcon(undoIcon, _iconUndoSprite, Color.white, 0.58f);
                CreateMiniHelpTile(miniBoard, "Badge10", "10", StartMenuView.EasyColor, new Vector2(0.64f, 0.48f), 26f, circle, theme);
                CreateMiniHelpTile(miniBoard, "DiffE", "F", StartMenuView.EasyColor, new Vector2(0.28f, 0.22f), 28f, circle, theme);
                CreateMiniHelpTile(miniBoard, "DiffM", "M", StartMenuView.MediumColor, new Vector2(0.50f, 0.22f), 28f, circle, theme);
                CreateMiniHelpTile(miniBoard, "DiffH", "D", StartMenuView.HardColor, new Vector2(0.72f, 0.22f), 28f, circle, theme);
            }
        }

        private static void CreateMiniHelpTile(GameObject parent, string name, string text, Color fill, Vector2 anchor, float size, Sprite sprite, VisualTheme theme)
        {
            GameObject tile = EnsureChild(parent, name, true, null);
            RectTransform rt = tile.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = Vector2.zero;
            Image img = EnsureSingleComponent<Image>(tile, null);
            img.sprite = sprite;
            img.type = sprite == _undoCircleSprite || sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 2.0f;
            img.color = fill;
            img.raycastTarget = false;
            TMP_Text lbl = CreatePositionedText(tile, "Lbl", text, size * 0.48f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Color.white);
            if (theme != null && theme.DigitFont != null) lbl.font = theme.DigitFont;
            lbl.fontStyle = FontStyles.Normal;
            lbl.rectTransform.localScale = new Vector3(0.86f, 1f, 1f);
        }

        private static void StyleTransparentOverlayPanel(GameObject panel)
        {
            Image panelImg = panel.GetComponent<Image>();
            if (panelImg != null) panelImg.color = Color.clear;
            Outline outline = panel.GetComponent<Outline>();
            if (outline != null) UnityEngine.Object.DestroyImmediate(outline);
            Shadow shadow = panel.GetComponent<Shadow>();
            if (shadow != null) UnityEngine.Object.DestroyImmediate(shadow);
            RemoveDirectChild(panel, "AccentLine", null);
        }

        private static TMP_Text CreateRecordPill(
            GameObject parent,
            string name,
            Sprite rounded,
            string title,
            Color pillColor,
            Color textColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            out CanvasGroup group)
        {
            GameObject pill = EnsureChild(parent, name, true, null);
            SetAnchors(pill, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image bg = EnsureSingleComponent<Image>(pill, null);
            bg.sprite = rounded;
            bg.type = Image.Type.Sliced;
            bg.color = pillColor;
            bg.raycastTarget = false;
            group = EnsureSingleComponent<CanvasGroup>(pill, null);
            group.alpha = 1f;

            GameObject iconObj = EnsureChild(pill, "TrophyIcon", true, null);
            SetAnchors(iconObj, new Vector2(0.03f, 0.18f), new Vector2(0.13f, 0.82f), Vector2.zero, Vector2.zero);
            Image iconImg = EnsureSingleComponent<Image>(iconObj, null);
            iconImg.sprite = _iconTrophySprite;
            iconImg.preserveAspect = true;
            iconImg.color = textColor;
            iconImg.raycastTarget = false;

            TMP_Text left = CreatePositionedText(pill, "Label", title, 13.5f, TextAlignmentOptions.Left,
                new Vector2(0.15f, 0.08f), new Vector2(0.68f, 0.92f), textColor);
            left.fontStyle = FontStyles.Bold;
            TMP_Text right = CreatePositionedText(pill, "Value", "0", 14.5f, TextAlignmentOptions.Right,
                new Vector2(0.66f, 0.08f), new Vector2(0.95f, 0.92f), textColor);
            right.fontStyle = FontStyles.Bold;
            return right;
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
            modalOutline.effectColor = new Color(theme.SurfaceOutline.r, theme.SurfaceOutline.g, theme.SurfaceOutline.b, 0.45f);
            modalOutline.effectDistance = new Vector2(1.25f, -1.25f);
            modalOutline.useGraphicAlpha = true;
            Shadow modalShadow = EnsureSingleComponent<Shadow>(panel, null); modalShadow.effectColor = theme.Shadow; modalShadow.effectDistance = new Vector2(0f, -5f); modalShadow.useGraphicAlpha = true;
            GameObject accentLine = EnsureChild(panel, "AccentLine", true, null);
            SetAnchors(accentLine, new Vector2(0.38f, 0.785f), new Vector2(0.62f, 0.793f), Vector2.zero, Vector2.zero);
            Image accentImage = EnsureSingleComponent<Image>(accentLine, null);
            accentImage.sprite = null; accentImage.color = theme.AccentSecondary; accentImage.raycastTarget = false;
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

        private static Button CreateIconButton(
            GameObject parent,
            string name,
            string text,
            Sprite circle,
            VisualTheme theme,
            Color fill,
            Color textColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            float fontSize)
        {
            GameObject buttonObject = EnsureChild(parent, name, true, null);
            SetAnchors(buttonObject, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image image = EnsureSingleComponent<Image>(buttonObject, null);
            image.sprite = circle;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = fill;
            Shadow shadow = EnsureSingleComponent<Shadow>(buttonObject, null);
            shadow.effectColor = theme.Shadow;
            shadow.effectDistance = new Vector2(0f, -2.5f);
            shadow.useGraphicAlpha = true;
            Button button = EnsureSingleComponent<Button>(buttonObject, null);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = theme.ButtonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            MobileButtonFeedback feedback = EnsureSingleComponent<MobileButtonFeedback>(buttonObject, null);
            feedback.Configure(buttonObject.GetComponent<RectTransform>(), theme.PressedScale);
            GameObject labelObject = EnsureChild(buttonObject, "Label", true, null);
            StretchToParent(labelObject.GetComponent<RectTransform>());
            TMP_Text label = EnsureText(labelObject, text, fontSize, TextAlignmentOptions.Center, textColor);
            label.fontStyle = FontStyles.Bold;
            label.overflowMode = TextOverflowModes.Overflow;
            return button;
        }

        private static void ConfigureSpriteIcon(GameObject button, Sprite iconSprite, Color color, float fillFraction)
        {
            for (int i = button.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = button.transform.GetChild(i);
                if (child.name.StartsWith("IconSegment_", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
            GameObject iconObj = EnsureChild(button, "IconImage", true, null);
            float pad = Mathf.Clamp((1f - fillFraction) * 0.5f, 0.08f, 0.38f);
            SetAnchors(iconObj, new Vector2(pad, pad), new Vector2(1f - pad, 1f - pad), Vector2.zero, Vector2.zero);
            Image iconImage = EnsureSingleComponent<Image>(iconObj, null);
            iconImage.sprite = iconSprite;
            iconImage.type = Image.Type.Simple;
            iconImage.preserveAspect = true;
            iconImage.color = color;
            iconImage.raycastTarget = false;
            iconObj.transform.SetAsLastSibling();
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
            PlayerSettings.bundleVersion = "0.1.6";
            PlayerSettings.Android.bundleVersionCode = 7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            ConfigureAppIcons(report);
            report.Add("Configured Android Portrait, IL2CPP, ARM64, API 26, version 0.1.6 (7).");
        }

        private static void ConfigureAppIcons(List<string> report)
        {
            Texture2D legacyIcon = EnsureAppIconTexture(AppIconPath, false, report);
            Texture2D adaptiveBg = EnsureAppIconTexture(AppIconAdaptiveBgPath, false, report);
            Texture2D adaptiveFg = EnsureAppIconTexture(AppIconAdaptiveFgPath, true, report);
            if (legacyIcon == null)
            {
                Debug.LogWarning("App icon texture not found at " + AppIconPath);
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacyIcon }, IconKind.Any);

            PlatformIconKind[] kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
            int configuredKinds = 0;
            int configuredSlots = 0;
            if (kinds != null)
            {
                for (int k = 0; k < kinds.Length; k++)
                {
                    PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kinds[k]);
                    if (icons == null || icons.Length == 0) continue;

                    for (int i = 0; i < icons.Length; i++)
                    {
                        if (icons[i].maxLayerCount >= 2 && adaptiveBg != null && adaptiveFg != null)
                        {
                            icons[i].SetTexture(adaptiveBg, 0);
                            icons[i].SetTexture(adaptiveFg, 1);
                        }
                        else
                        {
                            icons[i].SetTexture(legacyIcon, 0);
                        }
                        configuredSlots++;
                    }

                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kinds[k], icons);
                    configuredKinds++;
                }
            }

            report.Add("Configured Default and Android app icons (" + configuredKinds + " kinds, " + configuredSlots + " slots).");
        }

        private static Texture2D EnsureAppIconTexture(string assetPath, bool hasAlpha, List<string> report)
        {
            if (!File.Exists(Path.GetFullPath(assetPath))) return null;

            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (existing == null)
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.alphaIsTransparency != hasAlpha) { importer.alphaIsTransparency = hasAlpha; changed = true; }
                if (!importer.sRGBTexture) { importer.sRGBTexture = true; changed = true; }
                if (!importer.isReadable) { importer.isReadable = true; changed = true; }
                if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
                if (changed)
                {
                    importer.SaveAndReimport();
                    report.Add("Imported app icon texture " + assetPath + ".");
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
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

        private static void RemoveDirectChild(GameObject parent, string name, List<string> report)
        {
            GameObject child = FindDirectChild(parent, name);
            if (child == null) return;
            UnityEngine.Object.DestroyImmediate(child);
            if (report != null) report.Add("Removed obsolete child " + name + " from " + parent.name + ".");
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
