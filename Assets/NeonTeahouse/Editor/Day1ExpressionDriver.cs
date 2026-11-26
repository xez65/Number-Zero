using System.IO;
using NeonTeahouse.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Play-mode-only driver that captures the Day 1 scene with neutral,
    /// concerned, and relieved expressions applied. Batch entry point:
    /// NeonTeahouse.Editor.Day1ExpressionDriver.Capture. Driven from
    /// EditorApplication.update because an Editor-assembly MonoBehaviour
    /// cannot be attached with AddComponent.
    /// </summary>
    public static class Day1ExpressionDriver
    {
        public static bool PrevEnterPlayModeOptionsEnabled;
        public static EnterPlayModeOptions PrevEnterPlayModeOptions;

        private const double InitTimeoutSeconds = 30.0;
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        private static CubismCharacterPresenter presenter;
        private static string shotDir;
        private static float timer;
        private static int step;
        private static bool running;
        private static double deadline;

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

            // Application.dataPath is <worktree>/Assets in a git worktree, so a
            // single ".." lands on the worktree root; the old nested-project
            // layout needed two levels and overshoots into .worktrees/.
            var projectRoot = Path.GetFullPath(Path.Combine(
                Application.dataPath, ".."));
            shotDir = Path.Combine(
                projectRoot, "tmp", "day1-expression-captures-route3s1-20260917");
            Directory.CreateDirectory(shotDir);

            // Day1Bootstrap.Awake restores a save from persistentDataPath when
            // one exists; remove it so the scene starts from the Intro phase.
            var savePath = Path.Combine(
                Application.persistentDataPath,
                "neon-teahouse-day1-save.json");
            if (File.Exists(savePath))
            {
                File.Delete(savePath);
                Debug.Log(
                    "Day1ExpressionDriver: removed stale save before capture.");
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            running = true;
            step = 0;
            // The Day1Bootstrap visibility-inversion workaround settles at
            // ~2.5s into play; wait past it so the first shot captures the
            // corrected renderer states.
            timer = 3.5f;
            presenter = null;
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
                Debug.Log("Day1ExpressionDriver: capturing to " + shotDir);
            }

            timer -= Time.deltaTime;
            if (timer > 0f)
            {
                return;
            }

            switch (step)
            {
                case 0:
                    CaptureShot("expression-0-neutral");
                    presenter.SetExpression(CharacterExpression.Concerned);
                    break;
                case 1:
                    CaptureShot("expression-1-concerned");
                    presenter.SetExpression(CharacterExpression.Relieved);
                    break;
                case 2:
                    CaptureShot("expression-2-relieved");
                    presenter.StopAndReset();
                    break;
                default:
                    StopAndExit();
                    return;
            }

            step++;
            timer = 1.2f;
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

            // ScreenCapture.CaptureScreenshot is a no-op under batchmode, so
            // render into a RenderTexture instead; the temporary
            // ScreenSpaceCamera switch keeps the UI above the Cubism
            // drawables, matching the real Overlay canvas order.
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
            Debug.Log("Day1ExpressionDriver: captured " + path);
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
            Debug.LogError("Day1ExpressionDriver: " + message);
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
