using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FengChuanXiangFrames.Editor
{
    /// <summary>
    /// Play-mode proof for the baked frame route: builds a throw-away scene, lets
    /// the real FengChuanXiangFramePlayer drive itself from Update, then captures
    /// the composited canvas at four moments (motion, expression ramp settled,
    /// motion resumed after the expression, switch to a different gesture).
    ///
    /// Batch usage (no -nographics; the capture renders into a RenderTexture):
    ///   Unity.exe -batchmode -quit -projectPath . -logFile x.log
    ///     -executeMethod FengChuanXiangFrames.Editor.FengFramePlayCapture.Run
    /// Nothing in Assets/ is modified: the scene is created unsaved and the
    /// screenshots land in tmp/feng-frame-captures-&lt;timestamp&gt;.
    ///
    /// Inside an open editor the same run is available from
    /// "Feng Chuan Xiang/Capture Play Shots"; it leaves the editor running.
    /// </summary>
    public static class FengFramePlayCapture
    {
        private const double InitTimeoutSeconds = 40.0;
        private const int CaptureWidth = 1280;

        // The camera is orthographic with size CaptureHeight/2 and the canvas uses
        // ConstantPixelSize, so a 1024-pixel presentation layer needs at least 1024
        // device pixels of height. 960 used to clip 32 px off the top and bottom of
        // every shot; 1080 frames the whole canvas with margin.
        private const int CaptureHeight = 1080;

        private static bool _running;
        private static bool _interactive;
        private static FengFrameLibrary _sourceLibrary;
        private static FengChuanXiangFramePlayer _player;
        private static Canvas _canvas;
        private static Camera _camera;
        private static float _timer;
        private static int _step;
        private static double _deadline;
        private static string _shotDir;
        private static readonly List<string> _shots = new List<string>();
        private static readonly StringBuilder _log = new StringBuilder();

        // The previous enter-play-mode options have to survive a domain reload, so
        // they live in SessionState rather than in a static field: batchmode runs
        // can recompile between Run() and Finish(), and a static would come back as
        // the C# default, leaving the project permanently in fast play mode.
        private const string PrevSettingsKey = "FengChuanXiangFrames.prevEnterPlayModeOptions";

        private static void SavePrevSettings()
        {
            if (!string.IsNullOrEmpty(SessionState.GetString(PrevSettingsKey, "")))
            {
                return;
            }

            SessionState.SetString(
                PrevSettingsKey,
                (EditorSettings.enterPlayModeOptionsEnabled ? "1" : "0") + "|" +
                (int)EditorSettings.enterPlayModeOptions);
        }

        private static void RestorePrevSettings()
        {
            string saved = SessionState.GetString(PrevSettingsKey, "");
            if (string.IsNullOrEmpty(saved))
            {
                return;
            }

            string[] parts = saved.Split('|');
            EditorSettings.enterPlayModeOptionsEnabled = parts[0] == "1";
            int options;
            if (int.TryParse(parts[1], out options))
            {
                EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)options;
            }

            SessionState.EraseString(PrevSettingsKey);
        }

        [MenuItem("Feng Chuan Xiang/Capture Play Shots")]
        public static void RunFromMenu()
        {
            _interactive = true;
            Run();
        }

        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("FengFramePlayCapture: already in play mode.");
                return;
            }

            if (_running)
            {
                Debug.LogError("FengFramePlayCapture: a capture run is already in progress.");
                return;
            }

            // Every field below is static so EditorApplication.update can reach it,
            // which also means a previous run leaves residue behind.
            _shots.Clear();
            _log.Length = 0;
            _step = 0;
            _timer = 0f;
            _deadline = 0.0;
            _player = null;
            _canvas = null;
            _camera = null;

            if (_interactive &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("FengFramePlayCapture: cancelled by the user, scene untouched.");
                return;
            }

            FengFrameLibrary library;
            string error;
            if (!FengFrameLibrary.TryLoad(out library, out error))
            {
                Debug.LogError("FengFramePlayCapture: " + error);
                Quit(1);
                return;
            }

            _shotDir = Path.Combine(
                library.ProjectRoot, "tmp",
                "feng-frame-captures-" + DateTime.Now.ToString("yyyyMMdd-HHmm"));
            Directory.CreateDirectory(_shotDir);
            _log.AppendLine(library.BuildReport());

            SavePrevSettings();
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions =
                EnterPlayModeOptions.DisableDomainReload |
                EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _sourceLibrary = library;
            BuildStage();

            _running = true;
            _step = 0;
            _timer = 1.0f;
            _deadline = EditorApplication.timeSinceStartup + InitTimeoutSeconds;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
            Debug.Log("FengFramePlayCapture: capturing to " + _shotDir);
        }

        private static void BuildStage()
        {
            var cameraObject = new GameObject("FengFrameCaptureCamera");
            _camera = cameraObject.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.045f, 0.055f, 0.078f, 1f);
            _camera.orthographic = true;
            _camera.orthographicSize = CaptureHeight * 0.5f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 100f;
            cameraObject.tag = "MainCamera";

            var canvasObject = new GameObject("FengFrameCaptureCanvas");
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            canvasObject.AddComponent<GraphicRaycaster>();

            var playerObject = new GameObject("FengChuanXiangFramePlayer");
            playerObject.SetActive(false);
            _player = playerObject.AddComponent<FengChuanXiangFramePlayer>();
            _player.AssignCanvas(_canvas);
            _player.SetPresentationSize(ExpectedCanvasSide());
            playerObject.SetActive(true);
        }

        private static int ExpectedCanvasSide()
        {
            if (_sourceLibrary != null && _sourceLibrary.Index != null &&
                _sourceLibrary.Index.canvas != null && _sourceLibrary.Index.canvas.Length > 0)
            {
                return _sourceLibrary.Index.canvas[0];
            }

            return 1024;
        }

        private static void Tick()
        {
            if (!_running)
            {
                EditorApplication.update -= Tick;
                return;
            }

            try
            {
                TickCore();
            }
            catch (Exception exception)
            {
                // Fail() is the only path that puts EditorSettings back, so an
                // escaping exception must not bypass it.
                Fail("unexpected error: " + exception);
            }
        }

        private static void TickCore()
        {
            if (!_running)
            {
                EditorApplication.update -= Tick;
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.timeSinceStartup > _deadline)
                {
                    Fail("play mode never started.");
                }

                return;
            }

            if (_player == null || !_player.IsInitialized)
            {
                if (EditorApplication.timeSinceStartup > _deadline)
                {
                    Fail("player did not initialise.");
                }

                return;
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            switch (_step)
            {
                case 0:
                    Capture("01-motion-start");
                    PlayFirstMatchingExpression();
                    break;
                case 1:
                    Capture("02-expression-hold");
                    _player.ClearExpression(0.2f);
                    break;
                case 2:
                    Capture("03-motion-resumed");
                    PlayAnotherMotion();
                    break;
                case 3:
                    Capture("04-motion-switched");
                    break;
                default:
                    Finish();
                    return;
            }

            _step++;
            _timer = 1.0f;
        }

        private static void PlayFirstMatchingExpression()
        {
            string motionName = _player.CurrentGroupName;
            if (!string.IsNullOrEmpty(motionName) && _player.PlayExpression(motionName, 0.2f))
            {
                _log.AppendLine("expression selected by same name as motion: " + motionName);
                return;
            }

            FengFrameLibrary library = _player.Library;
            foreach (FengFrameGroup group in library.Groups)
            {
                if (group.IsExpression && group.Data.rampFrames > 0)
                {
                    _player.PlayExpression(group.Name, 0.2f);
                    _log.AppendLine("expression selected by scan: " + group.Name);
                    return;
                }
            }

            Fail("no ramped expression available.");
        }

        private static void PlayAnotherMotion()
        {
            FengFrameLibrary library = _player.Library;
            string current = _player.CurrentGroupName;
            foreach (FengFrameGroup group in library.Groups)
            {
                if (!group.IsExpression && group.FrameCount >= 30 && group.Name != current)
                {
                    _player.PlayMotion(group.Name, false, 0.2f);
                    _log.AppendLine("switched to a different motion: " + group.Name);
                    return;
                }
            }

            Fail("no alternative motion available.");
        }

        private static void Capture(string name)
        {
            RenderMode previousMode = _canvas.renderMode;
            Camera previousCamera = _canvas.worldCamera;
            float previousPlane = _canvas.planeDistance;
            int previousOrder = _canvas.sortingOrder;

            // ScreenCapture.CaptureScreenshot is a no-op under batchmode, so render
            // the canvas through a camera into a RenderTexture instead.
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _camera;
            _canvas.planeDistance = 5f;
            _canvas.sortingOrder = short.MaxValue;
            Canvas.ForceUpdateCanvases();

            var texture = new RenderTexture(CaptureWidth, CaptureHeight, 24);
            RenderTexture previousActive = RenderTexture.active;
            _camera.targetTexture = texture;
            _camera.Render();
            RenderTexture.active = texture;

            var read = new Texture2D(
                CaptureWidth, CaptureHeight, TextureFormat.RGB24, false);
            read.ReadPixels(new Rect(0, 0, CaptureWidth, CaptureHeight), 0, 0);
            read.Apply();

            _camera.targetTexture = null;
            RenderTexture.active = previousActive;

            _canvas.renderMode = previousMode;
            _canvas.worldCamera = previousCamera;
            _canvas.planeDistance = previousPlane;
            _canvas.sortingOrder = previousOrder;
            Canvas.ForceUpdateCanvases();

            byte[] png = read.EncodeToPNG();
            UnityEngine.Object.Destroy(read);
            UnityEngine.Object.Destroy(texture);

            string path = Path.Combine(_shotDir, name + ".png");
            File.WriteAllBytes(path, png);
            _shots.Add(path + " md5=" + Md5(png) + " bytes=" + png.Length);
            _log.AppendLine("shot " + name + " :: " +
                            (_player.Sequencer == null
                                ? "state=<none>"
                                : _player.Sequencer.DescribeState()));
            Debug.Log("FengFramePlayCapture: " + _player.BuildReport());
            Debug.Log("FengFramePlayCapture: captured " + path);
        }

        private static string Md5(byte[] bytes)
        {
            using (MD5 md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] hash = md5.ComputeHash(bytes);
                var builder = new StringBuilder();
                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("x2"));
                }

                return builder.ToString();
            }
        }

        private static void Finish()
        {
            _running = false;
            EditorApplication.update -= Tick;

            _log.AppendLine("shots=" + _shots.Count);
            foreach (string shot in _shots)
            {
                _log.AppendLine("  " + shot);
            }

            _log.AppendLine("final " + _player.BuildReport());
            bool ok = _shots.Count == 4 &&
                      _player.Library.LoadFailures == 0 &&
                      _player.Library.CacheHits > 0;
            _log.AppendLine("RESULT " + (ok ? "passed" : "failed"));

            string reportPath = Path.Combine(_shotDir, "capture-report.txt");
            File.WriteAllText(reportPath, _log.ToString(), new UTF8Encoding(false));
            Debug.Log("FENG_FRAME_CAPTURE_REPORT " + reportPath);
            Debug.Log("FENG_FRAME_CAPTURE_RESULT " + (ok ? "passed" : "failed"));

            RestorePrevSettings();
            EditorApplication.isPlaying = false;
            Quit(ok ? 0 : 1, reportPath, ok ? "4 shots captured" : "see capture-report.txt");
        }

        private static void Fail(string message)
        {
            _running = false;
            EditorApplication.update -= Tick;
            _log.AppendLine("FAIL " + message);

            try
            {
                Directory.CreateDirectory(_shotDir);
                File.WriteAllText(
                    Path.Combine(_shotDir, "capture-report.txt"),
                    _log.ToString(),
                    new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                Debug.LogError("FengFramePlayCapture: report write failed: " + exception.Message);
            }

            Debug.LogError("FENG_FRAME_CAPTURE_RESULT failed :: " + message);
            RestorePrevSettings();
            Quit(1, null, message);
        }

        private static void Quit(
            int code, string reportPath = null, string detail = null)
        {
            Debug.Log("FENG_FRAME_CAPTURE_EXIT " + code);

            if (!_interactive)
            {
                EditorApplication.Exit(code);
                return;
            }

            EditorUtility.DisplayDialog(
                "FengChuanXiang play capture",
                (code == 0 ? "CAPTURE PASSED" : "CAPTURE FAILED (exit " + code + ")")
                + "\n\n" + (string.IsNullOrEmpty(detail) ? "no detail" : detail)
                + "\n\nEvidence:\n" + (reportPath ?? _shotDir ?? "not written"),
                "OK");
        }
    }
}
