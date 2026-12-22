using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace NumberDrop.Editor
{
    public static class NumberDropTestRunner
    {
        private static readonly string[] ProjectEditModeAssemblies =
        {
            "NumberDrop.Tests.EditMode",
            "NumberDrop.Tests.Infrastructure"
        };

        public static void RunEditModeTestsAndExit()
        {
            RunEditModeTestsSynchronous("Logs/EditModeTestResults.txt");
        }

        [MenuItem("Tools/Number Drop/Run All EditMode Tests")]
        public static void RunEditModeTestsMenu()
        {
            RunEditModeTestsSynchronous("Logs/EditModeTestResults.txt");
        }

        public static void RunEditModeTestsSynchronous(string relativeReportPath)
        {
            string fullReportPath = Path.GetFullPath(relativeReportPath);
            string directory = Path.GetDirectoryName(fullReportPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (File.Exists(fullReportPath))
            {
                File.Delete(fullReportPath);
            }

            TestRunnerApi api = ScriptableObject.CreateInstance<TestRunnerApi>();
            SyncCallbacks callbacks = new SyncCallbacks(fullReportPath);
            api.RegisterCallbacks(callbacks);

            try
            {
                Filter filter = new Filter
                {
                    testMode = TestMode.EditMode,
                    assemblyNames = ProjectEditModeAssemblies
                };
                ExecutionSettings settings = new ExecutionSettings(filter)
                {
                    runSynchronously = true
                };

                Debug.Log("[NumberDropTestRunner] Executing EditMode tests synchronously...");
                api.Execute(settings);
            }
            finally
            {
                api.UnregisterCallbacks(callbacks);
                UnityEngine.Object.DestroyImmediate(api);
            }

            if (!callbacks.Finished)
            {
                Debug.LogError("[NumberDropTestRunner] EditMode test run did not finish.");
                EditorApplication.Exit(1);
                return;
            }

            if (callbacks.FailCount > 0 || callbacks.PassCount == 0)
            {
                Debug.LogError(
                    "[NumberDropTestRunner] EditMode tests failed: " +
                    callbacks.FailCount + " failed, " +
                    callbacks.PassCount + " passed. See " + fullReportPath);
                EditorApplication.Exit(1);
                return;
            }

            EditorApplication.Exit(0);
        }

        private sealed class SyncCallbacks : ICallbacks
        {
            private readonly string _reportPath;
            private readonly List<string> _failures = new List<string>();
            private readonly List<string> _passed = new List<string>();

            public SyncCallbacks(string reportPath)
            {
                _reportPath = reportPath;
            }

            public bool Finished { get; private set; }
            public int PassCount { get; private set; }
            public int FailCount { get; private set; }

            public void RunStarted(ITestAdaptor testsToRun)
            {
                Debug.Log("[NumberDropTestRunner] RunStarted: " + testsToRun.TestCaseCount + " tests queued.");
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (result.HasChildren) return;
                if (result.TestStatus == TestStatus.Passed)
                {
                    _passed.Add(result.FullName);
                }
                else if (result.TestStatus == TestStatus.Failed)
                {
                    _failures.Add(result.FullName + " :: " + result.Message + "\n" + result.StackTrace);
                }
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                Finished = true;
                PassCount = result.PassCount;
                FailCount = result.FailCount;

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Mode: EditMode");
                sb.AppendLine("Status: " + result.TestStatus);
                sb.AppendLine("Passed: " + result.PassCount);
                sb.AppendLine("Failed: " + result.FailCount);
                sb.AppendLine("Skipped: " + result.SkipCount);
                sb.AppendLine("Inconclusive: " + result.InconclusiveCount);
                sb.AppendLine("DurationSeconds: " + result.Duration.ToString("F3"));

                if (_failures.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("FAILURES:");
                    for (int i = 0; i < _failures.Count; i++)
                    {
                        sb.AppendLine("---");
                        sb.AppendLine(_failures[i]);
                    }
                }

                sb.AppendLine();
                sb.AppendLine("PASSED TESTS (" + _passed.Count + "):");
                for (int i = 0; i < _passed.Count; i++)
                {
                    sb.AppendLine("  [PASS] " + _passed[i]);
                }

                File.WriteAllText(_reportPath, sb.ToString(), Encoding.UTF8);

                if (result.FailCount == 0 && result.PassCount > 0)
                {
                    Debug.Log("[NumberDropTestRunner] ALL EDITMODE TESTS PASSED (" + result.PassCount + " passed, " + result.SkipCount + " skipped). Report: " + _reportPath);
                }
                else
                {
                    Debug.LogError("[NumberDropTestRunner] EDITMODE TESTS FAILED (" + result.FailCount + " failed, " + result.PassCount + " passed). Report: " + _reportPath);
                }
            }
        }
    }
}
