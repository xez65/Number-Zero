using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    [InitializeOnLoad]
    internal static class CharacterModelTestDriver
    {
        private const string SessionKey = "NeonTeahouse.CharacterTestOutput";
        private static readonly string RequestPath = Path.GetFullPath(
            Path.Combine(Application.dataPath, "../tmp/moc3-character-20261012/request.json"));
        private static readonly Callbacks Listener = new Callbacks();
        private static TestRunnerApi api;

        [Serializable]
        private sealed class Request
        {
            public string outputDirectory;
            public string mode;
            public string[] testNames;
        }

        static CharacterModelTestDriver()
        {
            var evidenceRoot = Path.GetDirectoryName(RequestPath);
            if (Directory.Exists(evidenceRoot))
            {
                File.WriteAllText(Path.Combine(evidenceRoot, "scripts-loaded.txt"), DateTime.UtcNow.ToString("O"));
            }
            TestRunnerApi.RegisterTestCallback(Listener);
            EditorApplication.update += CheckRequest;
        }

        private static void CheckRequest()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode ||
                !string.IsNullOrEmpty(SessionState.GetString(SessionKey, "")) ||
                !File.Exists(RequestPath))
            {
                return;
            }

            var request = JsonUtility.FromJson<Request>(File.ReadAllText(RequestPath));
            var root = Path.GetDirectoryName(RequestPath);
            var output = Path.GetFullPath(request.outputDirectory);
            if (!output.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                request.testNames == null || request.testNames.Length == 0)
            {
                throw new InvalidOperationException("Character test request requires a local output and explicit filter.");
            }
            Directory.CreateDirectory(output);
            File.Move(RequestPath, Path.Combine(output, "request.json"));
            Environment.SetEnvironmentVariable("DAY1_EVIDENCE_DIR", output);
            SessionState.SetString(SessionKey, output);
            api = ScriptableObject.CreateInstance<TestRunnerApi>();
            var filter = new Filter
            {
                testMode = request.mode == "PlayMode" ? TestMode.PlayMode : TestMode.EditMode,
                testNames = request.testNames
            };
            File.WriteAllText(Path.Combine(output, "started.txt"), DateTime.UtcNow.ToString("O"));
            api.Execute(new ExecutionSettings(filter));
        }

        private sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
                var output = SessionState.GetString(SessionKey, "");
                if (!string.IsNullOrEmpty(output))
                {
                    File.WriteAllText(Path.Combine(output, "RunStarted.txt"), DateTime.UtcNow.ToString("O"));
                }
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                var output = SessionState.GetString(SessionKey, "");
                if (string.IsNullOrEmpty(output))
                {
                    return;
                }
                TestRunnerApi.SaveResultToFile(result, Path.Combine(output, "results.xml"));
                File.WriteAllText(Path.Combine(output, "RunFinished.txt"), DateTime.UtcNow.ToString("O"));
                SessionState.EraseString(SessionKey);
                if (api != null)
                {
                    UnityEngine.Object.DestroyImmediate(api);
                    api = null;
                }
            }

            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
