using System;
using System.IO;
using Live2D.Cubism.Core;
using Live2D.Cubism.Rendering;
using Live2D.Cubism.Rendering.Util;
using NeonTeahouse.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Temporary diagnostic driver: captures the Day 1 scene once per
    /// blend category (all / Normal / Multiply / Add) so torso artifacts
    /// can be attributed to a renderer class. Batch entry:
    /// NeonTeahouse.Editor.BlendIsolationDriver.Capture. Delete this file
    /// after the investigation; do not commit.
    /// </summary>
    public static class BlendIsolationDriver
    {
        public static bool PrevEnterPlayModeOptionsEnabled;
        public static EnterPlayModeOptions PrevEnterPlayModeOptions;

        private const double InitTimeoutSeconds = 30.0;
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        private static CubismCharacterPresenter presenter;
        private static CubismRenderer[] renderers;
        private static int countNormal;
        private static int countMultiply;
        private static int countAdd;
        private static string shotDir;
        private static float timer;
        private static int step;
        private static bool running;
        private static double deadline;

        [Serializable]
        private class Result
        {
            public bool passed;
            public int total;
            public int normal;
            public int multiply;
            public int add;
            public string[] shots;
        }

        public static void Capture()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }

            PrevEnterPlayModeOptionsEnabled =
                EditorSettings.enterPlayModeOptionsEnabled;
            PrevEnterPlayModeOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions =
                EnterPlayModeOptions.DisableDomainReload |
                EnterPlayModeOptions.DisableSceneReload;

            // Application.dataPath is <worktree>/Assets in a git worktree,
            // so a single ".." lands on the worktree root.
            var projectRoot = Path.GetFullPath(Path.Combine(
                Application.dataPath, ".."));
            shotDir = Path.Combine(projectRoot, "tmp", "blend-isolation");
            Directory.CreateDirectory(shotDir);

            // Day1Bootstrap.Awake restores a save from persistentDataPath
            // when one exists; remove it so the scene starts from Intro.
            var savePath = Path.Combine(
                Application.persistentDataPath,
                "neon-teahouse-day1-save.json");
            if (File.Exists(savePath))
            {
                File.Delete(savePath);
                Debug.Log(
                    "BlendIsolationDriver: removed stale save before run.");
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            running = true;
            step = 0;
            timer = 1f;
            presenter = null;
            renderers = null;
            deadline = EditorApplication.timeSinceStartup + InitTimeoutSeconds;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            if (!running)
            {
                EditorApplication.update -= Tick;
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    Fail("play mode did not start within timeout.");
                }
                return;
            }

            if (presenter == null)
            {
                var candidate =
                    Object.FindAnyObjectByType<CubismCharacterPresenter>();
                if (candidate == null || !candidate.IsReady)
                {
                    if (EditorApplication.timeSinceStartup > deadline)
                    {
                        Fail("presenter not ready.");
                    }
                    return;
                }

                presenter = candidate;
                CollectRenderers();
                Debug.Log("BlendIsolationDriver: capturing to " + shotDir +
                    " (normal=" + countNormal + ", multiply=" + countMultiply +
                    ", add=" + countAdd + ")");
            }

            timer -= Time.deltaTime;
            if (timer > 0f)
            {
                return;
            }

            switch (step)
            {
                case 0:
                    ApplyFilter(null);
                    CaptureShot("blend-0-all");
                    break;
                case 1:
                    ApplyFilter(BlendTypes.ColorBlend.Normal);
                    CaptureShot("blend-1-normal");
                    break;
                case 2:
                    ApplyFilter(BlendTypes.ColorBlend.Multiply);
                    CaptureShot("blend-2-multiply");
                    break;
                case 3:
                    ApplyFilter(BlendTypes.ColorBlend.Add);
                    CaptureShot("blend-3-add");
                    break;
                default:
                    WriteResult();
                    StopAndExit();
                    return;
            }

            step++;
            timer = 1.2f;
        }

        private static void CollectRenderers()
        {
            var model = Object.FindAnyObjectByType<CubismModel>();
            if (model == null)
            {
                Fail("CubismModel not found in scene.");
                return;
            }

            renderers =
                model.GetComponentsInChildren<CubismRenderer>(
                    true);
            countNormal = 0;
            countMultiply = 0;
            countAdd = 0;
            foreach (var r in renderers)
            {
                switch (r.ColorBlendType)
                {
                    case BlendTypes.ColorBlend.Normal:
                        countNormal++;
                        break;
                    case BlendTypes.ColorBlend.Multiply:
                        countMultiply++;
                        break;
                    case BlendTypes.ColorBlend.Add:
                        countAdd++;
                        break;
                }
            }

            Debug.Log("BlendIsolationDriver: renderers=" + renderers.Length +
                " normal=" + countNormal + " multiply=" + countMultiply +
                " add=" + countAdd);
        }

        private static void ApplyFilter(BlendTypes.ColorBlend? target)
        {
            if (renderers == null)
            {
                return;
            }

            var enabledCount = 0;
            foreach (var r in renderers)
            {
                var on = target == null || r.ColorBlendType == target.Value;
                r.enabled = on;
                if (on)
                {
                    enabledCount++;
                }
            }

            Debug.Log("BlendIsolationDriver: filter=" +
                (target == null ? "all" : target.Value.ToString()) +
                " enabled=" + enabledCount);
        }

        private static void CaptureShot(string name)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Fail("MainCamera missing for capture " + name);
                return;
            }

            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Fail("Canvas missing for capture " + name);
                return;
            }

            // ScreenCapture.CaptureScreenshot is a no-op under batchmode;
            // render into a RenderTexture instead (same method as
            // Day1ExpressionDriver so the shots stay comparable).
            var prevMode = canvas.renderMode;
            var prevCamera = canvas.worldCamera;
            var prevPlane = canvas.planeDistance;
            var prevOrder = canvas.sortingOrder;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = short.MaxValue;
            Canvas.ForceUpdateCanvases();

            var rt = new RenderTexture(1920, 1080, 24);
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prevActive;

            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCamera;
            canvas.planeDistance = prevPlane;
            canvas.sortingOrder = prevOrder;
            Canvas.ForceUpdateCanvases();

            var png = tex.EncodeToPNG();
            Object.Destroy(tex);
            Object.Destroy(rt);

            var path = Path.Combine(shotDir, name + ".png");
            File.WriteAllBytes(path, png);
            Debug.Log("BlendIsolationDriver: captured " + path);
        }

        private static void WriteResult()
        {
            var result = new Result
            {
                passed = renderers != null && renderers.Length > 0,
                total = renderers != null ? renderers.Length : 0,
                normal = countNormal,
                multiply = countMultiply,
                add = countAdd,
                shots = new[]
                {
                    Path.Combine(shotDir, "blend-0-all.png"),
                    Path.Combine(shotDir, "blend-1-normal.png"),
                    Path.Combine(shotDir, "blend-2-multiply.png"),
                    Path.Combine(shotDir, "blend-3-add.png"),
                },
            };
            File.WriteAllText(
                Path.Combine(shotDir, "blend-isolation.json"),
                JsonUtility.ToJson(result, true));
            Debug.Log("BlendIsolationDriver: result written.");
        }

        private static void StopAndExit()
        {
            running = false;
            Restore();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        private static void Fail(string message)
        {
            Debug.LogError("BlendIsolationDriver: " + message);
            running = false;
            Restore();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(2);
            }
        }

        private static void Restore()
        {
            EditorSettings.enterPlayModeOptionsEnabled =
                PrevEnterPlayModeOptionsEnabled;
            EditorSettings.enterPlayModeOptions = PrevEnterPlayModeOptions;
            EditorApplication.isPlaying = false;
            EditorApplication.update -= Tick;
        }
    }
}
