using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NumberDrop.Editor
{
    public static class NumberDropAndroidBuild
    {
        public const string DevelopmentApkPath =
            "Builds/Android/NumberDrop-0.1.2-flat-staging-audio-undo-development.apk";
        public const string ReleaseApkPath =
            "Builds/Android/NumberDrop-v0.1.4.apk";

        [MenuItem("Tools/Number Drop/Build Android Release APK")]
        public static void BuildReleaseApk()
        {
            BuildApkInternal(ReleaseApkPath, BuildOptions.None, "Release");
        }

        public static void BuildReleaseApkBatch()
        {
            BuildReleaseApk();
        }

        [MenuItem("Tools/Number Drop/Build Android Development APK")]
        public static void BuildDevelopment()
        {
            BuildApkInternal(
                DevelopmentApkPath,
                BuildOptions.Development | BuildOptions.AllowDebugging,
                "Development");
        }

        private static void BuildApkInternal(string outputRelativePath, BuildOptions buildOptions, string label)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length != 2 ||
                scenes[0] != NumberDropProjectSetup.BootScenePath ||
                scenes[1] != NumberDropProjectSetup.GameScenePath)
            {
                throw new InvalidOperationException(
                    "Android build requires Boot first and Game second in Build Settings.");
            }

            string absolutePath = Path.GetFullPath(outputRelativePath);
            string directory = Path.GetDirectoryName(absolutePath);
            if (string.IsNullOrEmpty(directory))
                throw new InvalidOperationException("Could not resolve the Android output directory.");
            Directory.CreateDirectory(directory);

            EditorUserBuildSettings.buildAppBundle = false;
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = absolutePath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = buildOptions
            };

            Action restoreJdk = ApplyTemporaryJdkOverride();
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                restoreJdk();
            }
            BuildSummary summary = report.summary;
            Debug.Log(
                "Number Drop Android " + label + " build result: " + summary.result +
                ", output=" + absolutePath +
                ", size=" + summary.totalSize +
                ", duration=" + summary.totalTime + ".");

            if (summary.result != BuildResult.Succeeded || !File.Exists(absolutePath))
                throw new InvalidOperationException(
                    "Android " + label + " build failed: " + summary.result + ".");
        }

        public static void BuildDevelopmentBatch()
        {
            BuildDevelopment();
        }

        private static Action ApplyTemporaryJdkOverride()
        {
            string overridePath = Environment.GetEnvironmentVariable("NUMBERDROP_ANDROID_JDK_ROOT");
            if (string.IsNullOrWhiteSpace(overridePath)) return delegate { };

            overridePath = Path.GetFullPath(overridePath);
            if (!File.Exists(Path.Combine(overridePath, "bin", "java.exe")) ||
                !File.Exists(Path.Combine(overridePath, "bin", "javac.exe")))
            {
                throw new InvalidOperationException(
                    "NUMBERDROP_ANDROID_JDK_ROOT does not point to a complete JDK: " + overridePath);
            }

            Type settingsType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("UnityEditor.Android.AndroidExternalToolsSettings", false))
                .FirstOrDefault(type => type != null);
            if (settingsType == null)
                throw new InvalidOperationException("Unity Android external tools settings are unavailable.");

            PropertyInfo property = settingsType.GetProperty(
                "jdkRootPath",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (property == null || !property.CanRead || !property.CanWrite)
                throw new InvalidOperationException("Unity Android JDK path setting is unavailable.");

            object previous = property.GetValue(null);
            property.SetValue(null, overridePath);
            Debug.Log("Number Drop Android build temporarily using JDK: " + overridePath);
            return delegate
            {
                property.SetValue(null, previous);
                Debug.Log("Number Drop Android build restored the previous Unity JDK preference.");
            };
        }
    }
}
