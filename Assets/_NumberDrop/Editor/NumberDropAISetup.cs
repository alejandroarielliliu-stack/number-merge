using System;
using System.IO;
using NumberDrop.AI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NumberDrop.Editor
{
    public static class NumberDropAISetup
    {
        public const string TrainingScenePath = "Assets/Scenes/NumberDropTraining.unity";

        [MenuItem("Number Drop/AI/Create or Refresh Training Scene")]
        public static void CreateTrainingAssets()
        {
            string absoluteSceneDirectory = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Assets",
                "Scenes");
            Directory.CreateDirectory(absoluteSceneDirectory);
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single);
            scene.name = "NumberDropTraining";
            GameObject root = new GameObject("NumberDropTrainingRoot");
            root.AddComponent<NumberDropTrainingMetrics>();
            root.AddComponent<NumberDropTrainingBootstrap>();

            if (!EditorSceneManager.SaveScene(scene, TrainingScenePath))
            {
                throw new InvalidOperationException(
                    "Unity could not save the Number Drop training scene.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Number Drop training scene created at " + TrainingScenePath);
        }

        [MenuItem("Number Drop/AI/Validate Training Scene")]
        public static void ValidateTrainingScene()
        {
            if (!File.Exists(Path.GetFullPath(TrainingScenePath)))
            {
                throw new FileNotFoundException(
                    "The Number Drop training scene does not exist.",
                    TrainingScenePath);
            }

            Scene scene = EditorSceneManager.OpenScene(
                TrainingScenePath,
                OpenSceneMode.Single);
            NumberDropTrainingBootstrap[] bootstraps =
                UnityEngine.Object.FindObjectsByType<NumberDropTrainingBootstrap>(
                    FindObjectsInactive.Include);
            Camera[] cameras = UnityEngine.Object.FindObjectsByType<Camera>(
                FindObjectsInactive.Include);
            AudioListener[] listeners =
                UnityEngine.Object.FindObjectsByType<AudioListener>(
                    FindObjectsInactive.Include);

            if (!scene.IsValid() || bootstraps.Length != 1)
            {
                throw new InvalidOperationException(
                    "Training scene must contain exactly one NumberDropTrainingBootstrap.");
            }

            if (cameras.Length != 0 || listeners.Length != 0)
            {
                throw new InvalidOperationException(
                    "Training scene must not contain cameras or audio listeners.");
            }

            Debug.Log(
                "Number Drop training scene validation passed: one bootstrap, " +
                "no cameras and no audio listeners.");
        }

        [MenuItem("Number Drop/AI/Build Headless Training Player")]
        public static void BuildHeadlessTrainingPlayer()
        {
            string output = GetCommandLineValue("-numberDropTrainingOutput");
            if (string.IsNullOrWhiteSpace(output))
            {
                output = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "Builds",
                    "Training",
                    "NumberDropTraining.exe");
            }

            output = Path.GetFullPath(output);
            string directory = Path.GetDirectoryName(output);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { TrainingScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                // A normal standalone player supports -batchmode -nographics and
                // does not require Unity's optional Dedicated Server module.
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Number Drop headless training build failed: " +
                    report.summary.result);
            }

            Debug.Log(
                "Number Drop headless training player built at " + output +
                " (" + report.summary.totalSize + " bytes).");
        }

        private static string GetCommandLineValue(string key)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(arguments[i], key, StringComparison.Ordinal))
                {
                    return arguments[i + 1];
                }
            }

            return null;
        }
    }
}
