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
    public static class NumberDropPopulationEvaluationBuild
    {
        private const string ScenePath =
            "Assets/Scenes/NumberDropTraining.unity";

        private const string ImportedModelPath =
            "Assets/Scripts/AI/Models/NumberDrop.onnx";

        public static void Build()
        {
            string sourceModel = RequiredArgument(
                "-numberDropEvaluationModel");

            string buildOutput = RequiredArgument(
                "-numberDropEvaluationBuildOutput");

            int games = GetIntArgument(
                "-numberDropEvaluationGames",
                200);

            long seedStart = GetLongArgument(
                "-numberDropEvaluationSeedStart",
                100000L);

            sourceModel = Path.GetFullPath(sourceModel);
            buildOutput = Path.GetFullPath(buildOutput);

            if (!File.Exists(sourceModel))
            {
                throw new FileNotFoundException(
                    "Evaluation ONNX was not found.",
                    sourceModel);
            }

            string importedModelAbsolute =
                Path.GetFullPath(ImportedModelPath);

            string modelDirectory =
                Path.GetDirectoryName(importedModelAbsolute);

            if (!string.IsNullOrWhiteSpace(modelDirectory))
            {
                Directory.CreateDirectory(modelDirectory);
            }

            File.Copy(
                sourceModel,
                importedModelAbsolute,
                true);

            AssetDatabase.ImportAsset(
                ImportedModelPath,
                ImportAssetOptions.ForceUpdate |
                ImportAssetOptions.ForceSynchronousImport);

            UnityEngine.Object model =
                AssetDatabase.LoadMainAssetAtPath(
                    ImportedModelPath);

            if (model == null)
            {
                throw new InvalidOperationException(
                    "Unity could not import the ONNX model at " +
                    ImportedModelPath);
            }

            Scene scene = EditorSceneManager.OpenScene(
                ScenePath,
                OpenSceneMode.Single);

            NumberDropTrainingBootstrap[] bootstraps =
                UnityEngine.Object.FindObjectsByType
                    <NumberDropTrainingBootstrap>(
                        FindObjectsInactive.Include);

            if (bootstraps.Length != 1)
            {
                throw new InvalidOperationException(
                    "The training scene must contain exactly one " +
                    "NumberDropTrainingBootstrap.");
            }

            SerializedObject serialized =
                new SerializedObject(bootstraps[0]);

            RequireProperty(
                serialized,
                "inferenceModel").objectReferenceValue = model;

            RequireProperty(
                serialized,
                "evaluationMode").boolValue = true;

            RequireProperty(
                serialized,
                "evaluationGames").intValue = games;

            RequireProperty(
                serialized,
                "parallelEnvironments").intValue = 1;

            RequireProperty(
                serialized,
                "evaluationSeedStart").longValue = seedStart;

            RequireProperty(
                serialized,
                "evaluationOutputPath").stringValue = string.Empty;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(bootstraps[0]);
            EditorSceneManager.MarkSceneDirty(scene);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException(
                    "Unity could not save the configured training scene.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string outputDirectory =
                Path.GetDirectoryName(buildOutput);

            if (!string.IsNullOrWhiteSpace(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = buildOutput,
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                options = BuildOptions.None
            };

            BuildReport report =
                BuildPipeline.BuildPlayer(options);

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Evaluation build failed: " +
                    report.summary.result);
            }

            Debug.Log(
                "Population evaluation build created at " +
                buildOutput);
        }

        public static void RefreshAfterRestore()
        {
            AssetDatabase.ImportAsset(
                ImportedModelPath,
                ImportAssetOptions.ForceUpdate |
                ImportAssetOptions.ForceSynchronousImport);

            AssetDatabase.Refresh();
            Debug.Log("Original Number Drop evaluation assets restored.");
        }

        private static SerializedProperty RequireProperty(
            SerializedObject serialized,
            string name)
        {
            SerializedProperty property =
                serialized.FindProperty(name);

            if (property == null)
            {
                throw new InvalidOperationException(
                    "Serialized property was not found: " + name);
            }

            return property;
        }

        private static string RequiredArgument(string key)
        {
            string value = GetArgument(key);

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(
                    "Required command-line argument missing: " + key);
            }

            return value;
        }

        private static int GetIntArgument(
            string key,
            int defaultValue)
        {
            string value = GetArgument(key);

            if (string.IsNullOrWhiteSpace(value))
            {
                return defaultValue;
            }

            if (!int.TryParse(value, out int parsed))
            {
                throw new ArgumentException(
                    "Invalid integer for " + key + ": " + value);
            }

            return parsed;
        }

        private static long GetLongArgument(
            string key,
            long defaultValue)
        {
            string value = GetArgument(key);

            if (string.IsNullOrWhiteSpace(value))
            {
                return defaultValue;
            }

            if (!long.TryParse(value, out long parsed))
            {
                throw new ArgumentException(
                    "Invalid integer for " + key + ": " + value);
            }

            return parsed;
        }

        private static string GetArgument(string key)
        {
            string[] arguments =
                Environment.GetCommandLineArgs();

            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(
                    arguments[i],
                    key,
                    StringComparison.Ordinal))
                {
                    return arguments[i + 1];
                }
            }

            return null;
        }
    }
}