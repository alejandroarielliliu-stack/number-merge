using System;
using System.IO;
using System.Security.Cryptography;
using NumberDrop.AI.Showcase;
using NumberDrop.Presentation;
using TMPro;
using Unity.InferenceEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NumberDrop.Editor
{
    public static class NumberDropAIShowcaseSetup
    {
        public const string ShowcaseScenePath =
            "Assets/Scenes/NumberDropAIShowcase.unity";
        public const string Ppo10ModelPath =
            "Assets/Models/NumberDrop/PPO-10M.onnx";
        public const string Ppo8ModelPath =
            "Assets/Models/NumberDrop/PPO-8M.onnx";
        public const string ExpectedGameSceneSha256 =
            "63A5C44F05182C615EE114743E40F47C87A0CEAD65543B41F12F668D01EBF163";

        [MenuItem("Number Drop/AI/Create or Refresh AI Showcase Scene")]
        public static void CreateOrRefreshShowcaseScene()
        {
            string gameHashBefore = ComputeSha256(
                NumberDropProjectSetup.GameScenePath);
            if (!string.Equals(
                gameHashBefore,
                ExpectedGameSceneSha256,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Game.unity no longer matches the protected Phase 1 hash. " +
                    "Showcase creation stopped before modifying any scene.");
            }

            RequireAsset<ModelAsset>(Ppo10ModelPath);
            RequireAsset<ModelAsset>(Ppo8ModelPath);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(
                NumberDropProjectSetup.GameScenePath) == null)
            {
                throw new FileNotFoundException(
                    "Game.unity was not found.",
                    NumberDropProjectSetup.GameScenePath);
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ShowcaseScenePath) != null)
            {
                File.Copy(
                    NumberDropProjectSetup.GameScenePath,
                    ShowcaseScenePath,
                    true);
            }
            else if (!AssetDatabase.CopyAsset(
                NumberDropProjectSetup.GameScenePath,
                ShowcaseScenePath))
            {
                throw new IOException(
                    "Unity could not copy Game.unity to the showcase path.");
            }

            AssetDatabase.ImportAsset(
                ShowcaseScenePath,
                ImportAssetOptions.ForceSynchronousImport);
            Scene scene = EditorSceneManager.OpenScene(
                ShowcaseScenePath,
                OpenSceneMode.Single);
            DisableHumanGameControllers();

            BoardView board = RequireSingle<BoardView>();
            AnimationCoordinator animations = RequireSingle<AnimationCoordinator>();
            NextTileView next = RequireSingle<NextTileView>();
            DropPreviewView preview = RequireSingle<DropPreviewView>();
            HudView hud = RequireSingle<HudView>();
            FeedbackController feedback = RequireSingle<FeedbackController>();
            GameplaySfxController sfx = FindOptionalSingle<GameplaySfxController>();
            GameOverView gameOver = FindOptionalSingle<GameOverView>();
            Canvas canvas = RequireSingle<Canvas>();
            ModelAsset model10 = RequireAsset<ModelAsset>(Ppo10ModelPath);
            ModelAsset model8 = RequireAsset<ModelAsset>(Ppo8ModelPath);
            Sprite rounded = AssetDatabase.LoadAssetAtPath<Sprite>(
                NumberDropProjectSetup.RoundedSpritePath);
            TMP_FontAsset font = FindFont();

            GameObject controllerObject = new GameObject(
                "NumberDropAIShowcase",
                typeof(NumberDropAIShowcaseController));
            SceneManager.MoveGameObjectToScene(controllerObject, scene);
            NumberDropAIShowcaseController controller =
                controllerObject.GetComponent<NumberDropAIShowcaseController>();
            controller.Configure(
                board,
                animations,
                next,
                preview,
                hud,
                feedback,
                sfx,
                gameOver,
                model10,
                model8);

            GameObject boardRoot = FindByName(scene, "BoardRoot");
            if (boardRoot != null)
            {
                RectTransform boardRect =
                    boardRoot.GetComponent<RectTransform>();
                if (boardRect != null)
                {
                    GameObject boardArea = new GameObject(
                        "AIShowcaseBoardArea",
                        typeof(RectTransform));
                    RectTransform areaRect =
                        boardArea.GetComponent<RectTransform>();
                    areaRect.SetParent(canvas.transform, false);
                    areaRect.anchorMin = new Vector2(0.015f, 0.03f);
                    areaRect.anchorMax = new Vector2(0.625f, 0.65f);
                    areaRect.offsetMin = Vector2.zero;
                    areaRect.offsetMax = Vector2.zero;

                    boardRect.SetParent(areaRect, false);
                    boardRect.anchorMin = new Vector2(0.5f, 0f);
                    boardRect.anchorMax = new Vector2(0.5f, 1f);
                    boardRect.anchoredPosition = Vector2.zero;
                    boardRect.sizeDelta = Vector2.zero;
                    boardRect.pivot = new Vector2(0.5f, 0.5f);

                    AspectRatioFitter aspect =
                        boardRoot.AddComponent<AspectRatioFitter>();
                    aspect.aspectMode =
                        AspectRatioFitter.AspectMode.HeightControlsWidth;
                    aspect.aspectRatio = 5f / 8f;
                }
            }

            BuildShowcaseUi(
                canvas.transform,
                controller,
                rounded,
                font);
            if (!EditorSceneManager.SaveScene(scene, ShowcaseScenePath))
            {
                throw new IOException(
                    "Unity could not save NumberDropAIShowcase.unity.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string gameHashAfter = ComputeSha256(
                NumberDropProjectSetup.GameScenePath);
            if (!string.Equals(
                gameHashBefore,
                gameHashAfter,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Protected Game.unity changed while creating the showcase.");
            }

            Debug.Log(
                "Number Drop AI Showcase created at " + ShowcaseScenePath +
                ". Game.unity SHA-256 remains " + gameHashAfter + ".");
        }

        [MenuItem("Number Drop/AI/Validate AI Showcase Scene")]
        public static void ValidateShowcaseScene()
        {
            ValidateShowcaseSceneInternal();
            Debug.Log(
                "Number Drop AI Showcase validation passed: isolated scene, " +
                "two imported PPO models, one controller, one camera, one board, " +
                "human controllers disabled, Game.unity unchanged.");
        }

        public static void ValidateShowcaseSceneBatch()
        {
            ValidateShowcaseScene();
        }

        [MenuItem("Number Drop/AI/Build AI Showcase Player")]
        public static void BuildShowcasePlayer()
        {
            ValidateShowcaseSceneInternal();
            string output = GetCommandLineValue("-numberDropShowcaseOutput");
            if (string.IsNullOrWhiteSpace(output))
            {
                output = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "Builds",
                    "AIShowcase",
                    "NumberDropAIShowcase.exe");
            }

            output = Path.GetFullPath(output);
            string directory = Path.GetDirectoryName(output);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ShowcaseScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Number Drop AI Showcase build failed: " +
                    report.summary.result);
            }

            Debug.Log(
                "Number Drop AI Showcase player built at " + output +
                " (" + report.summary.totalSize + " bytes).");
        }

        public static void BuildShowcasePlayerBatch()
        {
            BuildShowcasePlayer();
        }

        private static void ValidateShowcaseSceneInternal()
        {
            string gameHash = ComputeSha256(NumberDropProjectSetup.GameScenePath);
            if (!string.Equals(
                gameHash,
                ExpectedGameSceneSha256,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Game.unity differs from the protected Phase 1 hash.");
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ShowcaseScenePath) == null)
                throw new FileNotFoundException(
                    "The showcase scene does not exist.",
                    ShowcaseScenePath);
            RequireAsset<ModelAsset>(Ppo10ModelPath);
            RequireAsset<ModelAsset>(Ppo8ModelPath);
            Scene scene = EditorSceneManager.OpenScene(
                ShowcaseScenePath,
                OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException("The showcase scene is invalid.");

            RequireExactlyOne<NumberDropAIShowcaseController>();
            RequireExactlyOne<BoardView>();
            RequireExactlyOne<AnimationCoordinator>();
            RequireExactlyOne<Canvas>();
            RequireExactlyOne<Camera>();
            RequireExactlyOne<UnityEngine.EventSystems.EventSystem>();
            RequireExactlyOne<AudioListener>();

            GamePresentationController presentation =
                RequireSingle<GamePresentationController>();
            TouchInputController touch = RequireSingle<TouchInputController>();
            KeyboardInputController keyboard =
                RequireSingle<KeyboardInputController>();
            if (presentation.enabled || touch.enabled || keyboard.enabled)
            {
                throw new InvalidOperationException(
                    "Human gameplay controllers must be disabled in the showcase.");
            }

            if (FindByName(scene, "AIShowcaseControls") == null ||
                FindByName(scene, "AIShowcaseDiagnostics") == null)
            {
                throw new InvalidOperationException(
                    "Showcase controls or diagnostics panel are missing.");
            }

            GameObject boardArea = FindByName(scene, "AIShowcaseBoardArea");
            GameObject boardRoot = FindByName(scene, "BoardRoot");
            AspectRatioFitter boardAspect = boardRoot == null
                ? null
                : boardRoot.GetComponent<AspectRatioFitter>();
            if (boardArea == null ||
                boardRoot == null ||
                boardRoot.transform.parent != boardArea.transform ||
                boardAspect == null ||
                boardAspect.aspectMode !=
                    AspectRatioFitter.AspectMode.HeightControlsWidth ||
                !Mathf.Approximately(boardAspect.aspectRatio, 5f / 8f))
            {
                throw new InvalidOperationException(
                    "The showcase board must use one aligned 5:8 frame for " +
                    "its five columns and eight rows.");
            }
        }

        private static void DisableHumanGameControllers()
        {
            SetEnabled(RequireSingle<GamePresentationController>(), false);
            SetEnabled(RequireSingle<TouchInputController>(), false);
            SetEnabled(RequireSingle<KeyboardInputController>(), false);
            ApplicationLifecycleController lifecycle =
                FindOptionalSingle<ApplicationLifecycleController>();
            if (lifecycle != null) SetEnabled(lifecycle, false);
            PresentationValidator validator =
                FindOptionalSingle<PresentationValidator>();
            if (validator != null) SetEnabled(validator, false);

            Scene scene = SceneManager.GetActiveScene();
            string[] names =
            {
                "ControlsRoot",
                "BackButton",
                "SettingsButton",
                "UndoButton",
                "RestartButton",
                "PauseRestartButton",
                "GameOverUndoButton"
            };
            for (int i = 0; i < names.Length; i++)
            {
                SetAllNamedActive(scene, names[i], false);
            }
        }

        private static void BuildShowcaseUi(
            Transform canvas,
            NumberDropAIShowcaseController controller,
            Sprite rounded,
            TMP_FontAsset font)
        {
            GameObject overlay = CreateUiObject(
                "AIShowcaseOverlay",
                canvas,
                Vector2.zero,
                Vector2.one);
            overlay.transform.SetAsLastSibling();

            GameObject controls = CreatePanel(
                "AIShowcaseControls",
                overlay.transform,
                new Vector2(0.015f, 0.735f),
                new Vector2(0.985f, 0.985f),
                rounded,
                new Color(0.025f, 0.035f, 0.065f, 1f));
            TMP_Text title = CreateText(
                "Title",
                controls.transform,
                new Vector2(0.02f, 0.82f),
                new Vector2(0.98f, 0.98f),
                "NUMBER DROP · AI SHOWCASE",
                22f,
                font,
                TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            TMP_InputField seed = CreateInput(
                "SeedInput",
                controls.transform,
                new Vector2(0.02f, 0.54f),
                new Vector2(0.19f, 0.78f),
                "100000",
                rounded,
                font);
            Button start = CreateButton(
                "StartButton", controls.transform,
                new Vector2(0.20f, 0.54f), new Vector2(0.32f, 0.78f),
                "INICIAR", rounded, font, new Color(0.20f, 0.78f, 0.48f, 1f));
            Button restart = CreateButton(
                "RestartButton", controls.transform,
                new Vector2(0.33f, 0.54f), new Vector2(0.45f, 0.78f),
                "REINICIAR", rounded, font, new Color(0.22f, 0.42f, 0.72f, 1f));
            Button policy = CreateButton(
                "PolicyButton", controls.transform,
                new Vector2(0.46f, 0.54f), new Vector2(0.68f, 0.78f),
                "POLÍTICA: PPO-10M", rounded, font, new Color(0.50f, 0.26f, 0.72f, 1f));
            Button instant = CreateButton(
                "InstantButton", controls.transform,
                new Vector2(0.69f, 0.54f), new Vector2(0.83f, 0.78f),
                "INSTANTÁNEO: NO", rounded, font, new Color(0.72f, 0.39f, 0.18f, 1f));
            Button diagnosticsToggle = CreateButton(
                "DiagnosticButton", controls.transform,
                new Vector2(0.84f, 0.54f), new Vector2(0.98f, 0.78f),
                "DIAGNÓSTICO: SÍ", rounded, font, new Color(0.15f, 0.55f, 0.63f, 1f));

            Button pause = CreateButton(
                "PauseButton", controls.transform,
                new Vector2(0.02f, 0.28f), new Vector2(0.14f, 0.50f),
                "PAUSAR", rounded, font, new Color(0.20f, 0.24f, 0.38f, 1f));
            Button resume = CreateButton(
                "ResumeButton", controls.transform,
                new Vector2(0.15f, 0.28f), new Vector2(0.27f, 0.50f),
                "REANUDAR", rounded, font, new Color(0.20f, 0.24f, 0.38f, 1f));
            Button step = CreateButton(
                "SingleStepButton", controls.transform,
                new Vector2(0.28f, 0.28f), new Vector2(0.43f, 0.50f),
                "1 TURNO", rounded, font, new Color(0.20f, 0.24f, 0.38f, 1f));
            Button speed1 = CreateButton(
                "Speed1Button", controls.transform,
                new Vector2(0.45f, 0.28f), new Vector2(0.54f, 0.50f),
                "X1 ACTIVA", rounded, font, new Color(0.24f, 0.28f, 0.44f, 1f));
            Button speed2 = CreateButton(
                "Speed2Button", controls.transform,
                new Vector2(0.55f, 0.28f), new Vector2(0.64f, 0.50f),
                "X2", rounded, font, new Color(0.24f, 0.28f, 0.44f, 1f));
            Button speed5 = CreateButton(
                "Speed5Button", controls.transform,
                new Vector2(0.65f, 0.28f), new Vector2(0.74f, 0.50f),
                "X5", rounded, font, new Color(0.24f, 0.28f, 0.44f, 1f));
            TMP_Text status = CreateText(
                "Status",
                controls.transform,
                new Vector2(0.02f, 0.02f),
                new Vector2(0.98f, 0.24f),
                "Preparando escena…",
                15f,
                font,
                TextAlignmentOptions.MidlineLeft);
            status.enableAutoSizing = true;
            status.fontSizeMin = 10f;
            status.fontSizeMax = 15f;

            GameObject diagnostics = CreatePanel(
                "AIShowcaseDiagnostics",
                overlay.transform,
                new Vector2(0.64f, 0.02f),
                new Vector2(0.985f, 0.72f),
                rounded,
                new Color(0.015f, 0.022f, 0.045f, 0.86f));
            CanvasGroup diagnosticGroup =
                diagnostics.AddComponent<CanvasGroup>();
            TMP_Text diagnosticText = CreateText(
                "DiagnosticText",
                diagnostics.transform,
                new Vector2(0.04f, 0.035f),
                new Vector2(0.96f, 0.965f),
                "Esperando datos…",
                16f,
                font,
                TextAlignmentOptions.TopLeft);
            diagnosticText.enableAutoSizing = true;
            diagnosticText.fontSizeMin = 10f;
            diagnosticText.fontSizeMax = 16f;
            diagnosticText.enableWordWrapping = true;
            diagnosticText.overflowMode = TextOverflowModes.Ellipsis;

            controller.ConfigureUi(
                seed,
                start,
                restart,
                pause,
                resume,
                step,
                speed1,
                speed2,
                speed5,
                instant,
                policy,
                diagnosticsToggle,
                policy.GetComponentInChildren<TMP_Text>(true),
                status,
                diagnosticText,
                diagnosticGroup);
        }

        private static GameObject CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite sprite,
            Color color)
        {
            GameObject panel = CreateUiObject(
                name,
                parent,
                anchorMin,
                anchorMax);
            Image image = panel.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite == null ? Image.Type.Simple : Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = true;
            Shadow shadow = panel.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.62f);
            shadow.effectDistance = new Vector2(0f, -4f);
            return panel;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string text,
            Sprite sprite,
            TMP_FontAsset font,
            Color color)
        {
            GameObject value = CreateUiObject(
                name,
                parent,
                anchorMin,
                anchorMax);
            Image image = value.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite == null ? Image.Type.Simple : Image.Type.Sliced;
            image.color = color;
            Button button = value.AddComponent<Button>();
            button.targetGraphic = image;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            TMP_Text label = CreateText(
                "Label",
                value.transform,
                Vector2.zero,
                Vector2.one,
                text,
                15f,
                font,
                TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = 9f;
            label.fontSizeMax = 15f;
            return button;
        }

        private static TMP_InputField CreateInput(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string initial,
            Sprite sprite,
            TMP_FontAsset font)
        {
            GameObject value = CreateUiObject(
                name,
                parent,
                anchorMin,
                anchorMax);
            Image background = value.AddComponent<Image>();
            background.sprite = sprite;
            background.type = sprite == null
                ? Image.Type.Simple
                : Image.Type.Sliced;
            background.color = new Color(0.07f, 0.09f, 0.15f, 1f);

            GameObject viewport = CreateUiObject(
                "TextArea",
                value.transform,
                new Vector2(0.06f, 0.08f),
                new Vector2(0.94f, 0.92f));
            viewport.AddComponent<RectMask2D>();
            TMP_Text placeholder = CreateText(
                "Placeholder",
                viewport.transform,
                Vector2.zero,
                Vector2.one,
                "SEMILLA",
                15f,
                font,
                TextAlignmentOptions.Center);
            placeholder.color = new Color(1f, 1f, 1f, 0.38f);
            TMP_Text text = CreateText(
                "Text",
                viewport.transform,
                Vector2.zero,
                Vector2.one,
                initial,
                16f,
                font,
                TextAlignmentOptions.Center);
            TMP_InputField input = value.AddComponent<TMP_InputField>();
            input.textViewport = viewport.GetComponent<RectTransform>();
            input.textComponent = text;
            input.placeholder = placeholder;
            input.text = initial;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.characterValidation = TMP_InputField.CharacterValidation.Digit;
            return input;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string text,
            float size,
            TMP_FontAsset font,
            TextAlignmentOptions alignment)
        {
            GameObject value = CreateUiObject(
                name,
                parent,
                anchorMin,
                anchorMax);
            TextMeshProUGUI label = value.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = new Color(0.94f, 0.97f, 1f, 1f);
            label.raycastTarget = false;
            return label;
        }

        private static GameObject CreateUiObject(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject value = new GameObject(
                name,
                typeof(RectTransform));
            value.transform.SetParent(parent, false);
            RectTransform rect = value.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            return value;
        }

        private static TMP_FontAsset FindFont()
        {
            TMP_Text[] labels = UnityEngine.Object.FindObjectsByType<TMP_Text>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < labels.Length; i++)
                if (labels[i] != null && labels[i].font != null)
                    return labels[i].font;
            return null;
        }

        private static void SetEnabled(Behaviour behaviour, bool value)
        {
            if (behaviour != null) behaviour.enabled = value;
        }

        private static T RequireAsset<T>(string path) where T : UnityEngine.Object
        {
            T value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (value == null)
                throw new FileNotFoundException(
                    "Required Unity asset is missing or has the wrong type.",
                    path);
            return value;
        }

        private static T RequireSingle<T>() where T : UnityEngine.Object
        {
            T[] values = UnityEngine.Object.FindObjectsByType<T>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            if (values.Length != 1)
                throw new InvalidOperationException(
                    "Expected exactly one " + typeof(T).Name +
                    ", found " + values.Length + ".");
            return values[0];
        }

        private static T FindOptionalSingle<T>() where T : UnityEngine.Object
        {
            T[] values = UnityEngine.Object.FindObjectsByType<T>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            return values.Length == 1 ? values[0] : null;
        }

        private static void RequireExactlyOne<T>() where T : UnityEngine.Object
        {
            RequireSingle<T>();
        }

        private static GameObject FindByName(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(
                    true);
                for (int j = 0; j < transforms.Length; j++)
                {
                    if (string.Equals(
                        transforms[j].name,
                        name,
                        StringComparison.Ordinal))
                    {
                        return transforms[j].gameObject;
                    }
                }
            }

            return null;
        }

        private static void SetAllNamedActive(
            Scene scene,
            string name,
            bool active)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms =
                    roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < transforms.Length; j++)
                {
                    if (string.Equals(
                        transforms[j].name,
                        name,
                        StringComparison.Ordinal))
                    {
                        transforms[j].gameObject.SetActive(active);
                    }
                }
            }
        }

        private static string ComputeSha256(string assetPath)
        {
            string path = Path.GetFullPath(assetPath);
            if (!File.Exists(path))
                throw new FileNotFoundException(
                    "Protected file was not found.",
                    path);
            using (SHA256 algorithm = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] hash = algorithm.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", string.Empty);
            }
        }

        private static string GetCommandLineValue(string key)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(arguments[i], key, StringComparison.Ordinal))
                    return arguments[i + 1];
            }

            return null;
        }
    }
}
