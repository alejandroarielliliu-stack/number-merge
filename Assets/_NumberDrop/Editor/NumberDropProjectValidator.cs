using System;
using System.Collections.Generic;
using NumberDrop.Config;
using NumberDrop.Presentation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NumberDrop.Editor
{
    public static class NumberDropProjectValidator
    {
        [MenuItem("Tools/Number Drop/Validate Project")]
        public static void ValidateProject()
        {
            List<string> errors = ValidateAll();
            if (errors.Count == 0)
            {
                Debug.Log("Number Drop project validation passed.");
                if (!UnityEngine.Application.isBatchMode) EditorUtility.DisplayDialog("Number Drop", "Project validation passed.", "OK");
                return;
            }

            string message = "Number Drop project validation failed:\n" + string.Join("\n", errors.ToArray());
            Debug.LogError(message);
            if (!UnityEngine.Application.isBatchMode) EditorUtility.DisplayDialog("Number Drop", message, "OK");
        }

        public static void ValidateAllBatch()
        {
            List<string> errors = ValidateAll();
            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    "Number Drop project validation failed:\n" + string.Join("\n", errors.ToArray()));
            }

            Debug.Log("Number Drop project validation passed in batch mode.");
        }

        public static List<string> ValidateAll()
        {
            List<string> errors = new List<string>();
            ValidateConfig(errors);
            ValidatePresentationAssets(errors);
            ValidateBuildSettings(errors);
            ValidatePlayerSettings(errors);
            ValidateScene(NumberDropProjectSetup.BootScenePath, true, errors);
            ValidateScene(NumberDropProjectSetup.GameScenePath, false, errors);
            return errors;
        }

        private static void ValidatePresentationAssets(List<string> errors)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NumberDropProjectSetup.TilePrefabPath);
            if (prefab == null) { errors.Add("TileView prefab is missing."); return; }
            TileView tile = prefab.GetComponent<TileView>();
            if (tile == null || tile.RectTransform == null || tile.Fill == null)
                errors.Add("TileView prefab is incomplete.");
            else
            {
                if (!tile.IsSquare) errors.Add("TileView prefab must be exactly square (1:1).");
                if (tile.HasCircularMask) errors.Add("TileView prefab must not use a Mask.");
                if (tile.UsesCustomMaterial) errors.Add("TileView prefab must use the shared default UI material.");
                if (prefab.transform.Find("Highlight") != null || prefab.transform.Find("TopEdge") != null)
                    errors.Add("TileView prefab must not contain white highlight decoration.");
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(NumberDropProjectSetup.TileSpritePath);
                if (sprite == null || !Mathf.Approximately(sprite.rect.width, sprite.rect.height))
                    errors.Add("Arcade block sprite must be square.");
                TextureImporter importer = AssetImporter.GetAtPath(NumberDropProjectSetup.TileSpritePath) as TextureImporter;
                if (importer == null ||
                    importer.spriteBorder.x / Mathf.Max(1f, sprite == null ? 1f : sprite.rect.width) > 0.18f)
                    errors.Add("Arcade block sprite corner radius exceeds 18%.");
            }
        }

        private static void ValidateConfig(List<string> errors)
        {
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(NumberDropProjectSetup.GameConfigPath);
            if (config == null)
            {
                errors.Add("GameConfig asset is missing.");
                return;
            }

            string[] configErrors;
            if (!config.TryValidate(out configErrors))
            {
                for (int i = 0; i < configErrors.Length; i++) errors.Add("GameConfig: " + configErrors[i]);
            }
            if (config.Animation != null)
            {
                if (config.Animation.DropDuration < 0.20f || config.Animation.DropDuration > 0.50f)
                    errors.Add("Default drop duration must stay within crisp arcade linear bounds (0.20s..0.50s).");
                if (config.Animation.TotalMergeWaveDuration < 0.22f || config.Animation.TotalMergeWaveDuration > 0.45f)
                    errors.Add("Default merge wave duration must stay within crisp parallel pop+gravity bounds (0.22s..0.45s).");
            }
        }

        private static void ValidateBuildSettings(List<string> errors)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Length != 2 ||
                !scenes[0].enabled || !scenes[1].enabled ||
                scenes[0].path != NumberDropProjectSetup.BootScenePath ||
                scenes[1].path != NumberDropProjectSetup.GameScenePath)
            {
                errors.Add("Build Settings must contain only enabled Boot and Game scenes, in that order.");
            }
        }

        private static void ValidatePlayerSettings(List<string> errors)
        {
            if (PlayerSettings.companyName != "Alejandro Li") errors.Add("Company Name is not Alejandro Li.");
            if (PlayerSettings.productName != "Number Drop") errors.Add("Product Name is not Number Drop.");
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait) errors.Add("Orientation is not Portrait.");
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != "com.alejandroli.numberdrop")
                errors.Add("Android application identifier is incorrect.");
            if (PlayerSettings.bundleVersion != "0.1.6" || PlayerSettings.Android.bundleVersionCode != 7)
                errors.Add("Android version must be 0.1.6 (7).");
            if (AssetDatabase.LoadAssetAtPath<Material>(NumberDropProjectSetup.MascotMaterialPath) == null)
                errors.Add("Procedural mascot SDF material is missing at " + NumberDropProjectSetup.MascotMaterialPath);
            if (PlayerSettings.Android.minSdkVersion != AndroidSdkVersions.AndroidApiLevel26)
                errors.Add("Android minimum API must be 26.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
                errors.Add("Android scripting backend must be IL2CPP.");
            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                errors.Add("Android architecture must be ARM64 only.");

            if (AssetDatabase.LoadAssetAtPath<Texture2D>(NumberDropProjectSetup.AppIconPath) == null)
                errors.Add("Legacy app icon asset is missing at " + NumberDropProjectSetup.AppIconPath);
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(NumberDropProjectSetup.AppIconAdaptiveBgPath) == null)
                errors.Add("Adaptive background icon asset is missing at " + NumberDropProjectSetup.AppIconAdaptiveBgPath);
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(NumberDropProjectSetup.AppIconAdaptiveFgPath) == null)
                errors.Add("Adaptive foreground icon asset is missing at " + NumberDropProjectSetup.AppIconAdaptiveFgPath);

            Texture2D[] defaultIcons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (defaultIcons == null || defaultIcons.Length == 0 || defaultIcons[0] == null)
                errors.Add("Default app icon is not assigned in PlayerSettings.");

            PlatformIconKind[] kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
            bool hasAdaptive = false;
            if (kinds != null)
            {
                for (int k = 0; k < kinds.Length; k++)
                {
                    PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kinds[k]);
                    if (icons == null || icons.Length == 0) continue;
                    for (int i = 0; i < icons.Length; i++)
                    {
                        Texture2D[] texs = icons[i].GetTextures();
                        if (icons[i].maxLayerCount >= 2)
                        {
                            hasAdaptive = true;
                            if (texs == null || texs.Length < 2 || texs[0] == null || texs[1] == null)
                                errors.Add("Android adaptive icon slot " + i + " (" + icons[i].width + "x" + icons[i].height + ") is missing background or foreground texture.");
                        }
                        else if (texs == null || texs.Length < 1 || texs[0] == null)
                        {
                            errors.Add("Android icon slot " + i + " (" + icons[i].width + "x" + icons[i].height + ") is missing texture.");
                        }
                    }
                }
            }
            if (!hasAdaptive)
                errors.Add("Android Adaptive icon slots were not detected or configured.");
        }

        private static void ValidateScene(string path, bool boot, List<string> errors)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                errors.Add(path + " could not be opened.");
                return;
            }

            int bootstrappers = CountComponents<GameBootstrapper>(scene);
            int eventSystems = CountComponents<EventSystem>(scene);
            int listeners = CountComponents<AudioListener>(scene);
            if (boot)
            {
                if (bootstrappers != 1) errors.Add("Boot scene must contain exactly one GameBootstrapper.");
            }
            else
            {
                if (bootstrappers != 0) errors.Add("Game scene must not contain a GameBootstrapper.");
                if (eventSystems != 1) errors.Add("Game scene must contain exactly one EventSystem.");
                if (listeners != 1) errors.Add("Game scene must contain exactly one AudioListener.");
                RequireNamedObject(scene, "SafeAreaRoot", errors);
                RequireNamedObject(scene, "GameRoot", errors);
                RequireNamedObject(scene, "HeaderRoot", errors);
                RequireNamedObject(scene, "ScorePanel", errors);
                RequireNamedObject(scene, "BestScorePanel", errors);
                RequireNamedObject(scene, "WeeklyScorePanel", errors);
                RequireNamedObject(scene, "NextTileRoot", errors);
                RequireNamedObject(scene, "DropStagingArea", errors);
                RequireNamedObject(scene, "BoardRoot", errors);
                RequireNamedObject(scene, "BoardVisualRoot", errors);
                RequireNamedObject(scene, "BoardBackground", errors);
                RequireNamedObject(scene, "GridLayer", errors);
                RequireNamedObject(scene, "StaticTileLayer", errors);
                RequireNamedObject(scene, "AnimatedTileLayer", errors);
                RequireNamedObject(scene, "PreviewLayer", errors);
                RequireNamedObject(scene, "LandingGhost", errors);
                RequireNamedObject(scene, "EffectsLayer", errors);
                RequireNamedObject(scene, "ControlsRoot", errors);
                RequireNamedObject(scene, "OverlayRoot", errors);
                RequireNamedObject(scene, "StartMenuOverlay", errors);
                RequireNamedObject(scene, "ContinueGameOverlay", errors);
                RequireNamedObject(scene, "QuickHelpOverlay", errors);
                RequireNamedObject(scene, "PauseOverlay", errors);
                RequireNamedObject(scene, "RestartConfirmationOverlay", errors);
                RequireNamedObject(scene, "GameOverOverlay", errors);
                RequireNamedObject(scene, "SettingsOverlay", errors);
                if (CountComponents<SafeAreaController>(scene) != 1)
                    errors.Add("Game scene must contain exactly one SafeAreaController.");
                if (CountComponents<ApplicationLifecycleController>(scene) != 1)
                    errors.Add("Game scene must contain exactly one ApplicationLifecycleController.");
                RequireOne<BoardView>(scene, errors);
                RequireOne<TileViewPool>(scene, errors);
                RequireOne<GamePresentationController>(scene, errors);
                RequireOne<TouchInputController>(scene, errors);
                RequireOne<KeyboardInputController>(scene, errors);
                RequireOne<AnimationCoordinator>(scene, errors);
                RequireOne<HudView>(scene, errors);
                RequireOne<NextTileView>(scene, errors);
                RequireOne<StartMenuView>(scene, errors);
                RequireOne<ContinueGameView>(scene, errors);
                RequireOne<QuickHelpView>(scene, errors);
                RequireOne<PauseView>(scene, errors);
                RequireOne<RestartConfirmationView>(scene, errors);
                RequireOne<GameOverView>(scene, errors);
                RequireOne<SettingsView>(scene, errors);
                RequireOne<PresentationValidator>(scene, errors);
                RequireOne<MergeFeedbackPool>(scene, errors);
                RequireOne<GameplayHintView>(scene, errors);
                RequireOne<AudioService>(scene, errors);
                RequireOne<GameplaySfxController>(scene, errors);
                RequireOne<UiSfxController>(scene, errors);
                AudioSource[] audioSources = GetComponents<AudioSource>(scene);
                AudioService[] audioServices = GetComponents<AudioService>(scene);
                if (audioServices.Length == 1 &&
                    audioSources.Length != audioServices[0].VoiceCount)
                    errors.Add("AudioSource count must match the fixed AudioService voice pool.");
                Transform staging = FindNamedTransform(scene, "DropStagingArea");
                Transform boardRoot = FindNamedTransform(scene, "BoardRoot");
                if (staging is RectTransform stagingRect &&
                    boardRoot is RectTransform boardRect &&
                    stagingRect.anchorMin.y < boardRect.anchorMax.y)
                    errors.Add("DropStagingArea must remain directly above BoardRoot.");
                if (CountNamedObjects(scene, "Highlight") > 0 ||
                    CountNamedObjects(scene, "TopEdge") > 0)
                    errors.Add("Generated scene must not contain tile highlight decoration.");
                if (CountComponents<TileView>(scene) != 0)
                    errors.Add("Game scene must not contain authoritative loose TileView instances.");
                CanvasScaler[] scalers = GetComponents<CanvasScaler>(scene);
                if (scalers.Length != 1 || scalers[0].uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                    scalers[0].referenceResolution != new Vector2(432f, 960f))
                    errors.Add("CanvasScaler must use Scale With Screen Size at 432x960.");
                PresentationValidator validator = GetComponents<PresentationValidator>(scene).Length == 1
                    ? GetComponents<PresentationValidator>(scene)[0] : null;
                if (validator != null)
                {
                    List<string> presentationErrors = new List<string>();
                    validator.CollectErrors(presentationErrors);
                    for (int i = 0; i < presentationErrors.Count; i++) errors.Add("Presentation: " + presentationErrors[i]);
                }
            }
        }

        private static void RequireOne<T>(Scene scene, List<string> errors) where T : Component
        {
            int count = CountComponents<T>(scene);
            if (count != 1) errors.Add("Game scene must contain exactly one " + typeof(T).Name + ".");
        }

        private static T[] GetComponents<T>(Scene scene) where T : Component
        {
            List<T> result = new List<T>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++) result.AddRange(roots[i].GetComponentsInChildren<T>(true));
            return result.ToArray();
        }

        private static int CountComponents<T>(Scene scene) where T : Component
        {
            int total = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++) total += roots[i].GetComponentsInChildren<T>(true).Length;
            return total;
        }

        private static void RequireNamedObject(Scene scene, string name, List<string> errors)
        {
            int total = CountNamedObjects(scene, name);
            if (total != 1) errors.Add("Game scene must contain exactly one " + name + ".");
        }

        private static int CountNamedObjects(Scene scene, string name)
        {
            int total = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < transforms.Length; j++)
                {
                    if (transforms[j].name == name) total++;
                }
            }
            return total;
        }

        private static Transform FindNamedTransform(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < transforms.Length; j++)
                    if (transforms[j].name == name) return transforms[j];
            }
            return null;
        }
    }
}
