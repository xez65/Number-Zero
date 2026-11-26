#if UNITY_EDITOR
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonTeahouse.PixelGuiJournal
{
    public static class JournalUnityVerification
    {
        private const string Key = "NeonTeahouse.JournalVerification.";
        private static string Absolute(string path) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));

        public static void Run()
        {
            if (!Application.isBatchMode)
            {
                Debug.LogError("Journal verification is restricted to an explicitly configured batch editor.");
                return;
            }
            try
            {
                if (SessionState.GetBool(Key + "active", false) || EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("Journal verification requires an idle editor.");
                var args = Environment.GetCommandLineArgs();
                var index = Array.IndexOf(args, "--journal-verification-round");
                if (index < 0 || index + 1 >= args.Length || !Regex.IsMatch(args[index + 1], @"\Aplaymode-r[1-9][0-9]*\z"))
                    throw new InvalidOperationException("Specify --journal-verification-round playmode-rN for a new capture.");
                var config = JObject.Parse(File.ReadAllText(Absolute(JournalUnityBuilder.Root + "/Data/current-page.json")));
                if ((string)config["pageId"] != "journal" || (string)config["htmlApproval"] != "approved" ||
                    (int?)config["generatedPageCount"] != 1 || (int?)config["generatedNodeCount"] != 22)
                    throw new InvalidOperationException("Journal page configuration is not approved.");
                var buildEvidence = Absolute((string)config["evidenceDirectory"] ?? string.Empty);
                var prefix = Absolute("Design/PixelGuiNext/review/journal") + Path.DirectorySeparatorChar;
                if (!buildEvidence.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Journal evidence directory escapes its review root.");
                if (!File.Exists(Path.Combine(buildEvidence, "unity-build.json")))
                    throw new FileNotFoundException("Journal build evidence is missing.");
                var evidence = Path.Combine(buildEvidence, args[index + 1]);
                if (Directory.Exists(evidence) || File.Exists(evidence))
                    throw new IOException("Refusing to overwrite journal verification evidence: " + evidence);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JournalUnityBuilder.PrefabPath);
                if (!prefab || prefab.GetComponentsInChildren<MonoBehaviour>(true).Any(c => c == null))
                    throw new InvalidOperationException("Journal prefab is missing or contains missing components.");
                var scene = EditorSceneManager.OpenScene(JournalUnityBuilder.ScenePath, OpenSceneMode.Single);
                if (!scene.GetRootGameObjects().Any(o => o.name == "JournalPreviewCanvas"))
                    throw new InvalidOperationException("Journal scene root is missing.");
                Directory.CreateDirectory(evidence);
                WriteReport(Path.Combine(evidence, "verification-started.json"), new { startedAt = DateTime.UtcNow.ToString("O"), scene = JournalUnityBuilder.ScenePath, prefab = JournalUnityBuilder.PrefabPath });
                SessionState.SetString(Key + "evidence", evidence);
                SessionState.SetString(Key + "screenshot", Path.Combine(evidence, "journal-playmode-1920x1080.png"));
                SessionState.SetString(Key + "deadline", DateTime.UtcNow.AddSeconds(60).ToString("O"));
                SessionState.SetString(Key + "phase", "waiting-play");
                SessionState.SetBool(Key + "enteredPlay", false);
                SessionState.SetBool(Key + "active", true);
                Resume();
                EditorApplication.isPlaying = true;
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            if (!SessionState.GetBool(Key + "active", false)) return;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            try
            {
                var phase = SessionState.GetString(Key + "phase", string.Empty);
                if (phase == "stopping")
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    EditorApplication.update -= Tick;
                    SessionState.SetBool(Key + "active", false);
                    EditorApplication.Exit(SessionState.GetInt(Key + "exitCode", 1));
                    return;
                }
                var deadline = DateTime.Parse(SessionState.GetString(Key + "deadline", string.Empty), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                if (DateTime.UtcNow > deadline) throw new TimeoutException("Journal PlayMode capture did not complete within 60 seconds.");
                if (!EditorApplication.isPlaying)
                {
                    if (SessionState.GetBool(Key + "enteredPlay", false) && !EditorApplication.isPlayingOrWillChangePlaymode)
                        throw new InvalidOperationException("PlayMode stopped before journal capture completed.");
                    return;
                }
                SessionState.SetBool(Key + "enteredPlay", true);
                if (phase == "waiting-play")
                {
                    if (Time.timeSinceLevelLoad < 1f) return;
                    if (Screen.width != 1920 || Screen.height != 1080)
                        throw new InvalidOperationException("Unexpected PlayMode resolution: " + Screen.width + "x" + Screen.height);
                    if (!GameObject.Find("JournalPreviewCanvas"))
                        throw new InvalidOperationException("JournalPreviewCanvas is missing in PlayMode.");
                    var target = SessionState.GetString(Key + "screenshot", string.Empty);
                    if (File.Exists(target)) throw new IOException("Refusing to overwrite journal screenshot.");
                    SessionState.SetString(Key + "phase", "capturing");
                    ScreenCapture.CaptureScreenshot(target, 1);
                    return;
                }
                if (phase != "capturing") throw new InvalidOperationException("Unknown journal verification phase: " + phase);
                var screenshot = SessionState.GetString(Key + "screenshot", string.Empty);
                if (!File.Exists(screenshot)) return;
                byte[] bytes;
                try { bytes = File.ReadAllBytes(screenshot); }
                catch (IOException) { return; }
                if (bytes.Length == 0) return;
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (!ImageConversion.LoadImage(texture, bytes)) return;
                    if (texture.width != 1920 || texture.height != 1080)
                        throw new InvalidOperationException("Decoded screenshot dimensions do not match 1920x1080.");
                }
                finally { UnityEngine.Object.DestroyImmediate(texture); }
                Stop(0, null);
            }
            catch (Exception e) { Debug.LogException(e); Stop(1, e.Message); }
        }

        private static void WriteReport(string file, object report)
        {
            using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream)) writer.Write(JsonConvert.SerializeObject(report, Formatting.Indented));
        }

        private static void Stop(int code, string error)
        {
            SessionState.SetInt(Key + "exitCode", code);
            SessionState.SetString(Key + "phase", "stopping");
            try
            {
                WriteReport(Path.Combine(SessionState.GetString(Key + "evidence", string.Empty), "playmode-verification.json"), new
                {
                    generatedAt = DateTime.UtcNow.ToString("O"), unity = Application.unityVersion,
                    passed = code == 0, error, playModeEntered = SessionState.GetBool(Key + "enteredPlay", false),
                    screenshot = SessionState.GetString(Key + "screenshot", string.Empty), screenshotDecoded = code == 0,
                    interactionsTested = false, appearanceReview = "pending-user-review"
                });
            }
            catch (Exception e) { Debug.LogException(e); SessionState.SetInt(Key + "exitCode", 1); }
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
