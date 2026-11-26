using System.IO;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Play-mode-only driver that walks the Day 1 flow through the real UI
    /// callbacks and captures game-view screenshots at every phase. It is
    /// started by the editor menu item "Neon Teahouse/Capture Day 1
    /// Screenshots" and never runs during normal gameplay. Driven from
    /// EditorApplication.update because an Editor-assembly MonoBehaviour
    /// cannot be attached with AddComponent.
    /// </summary>
    public static class Day1ScreenshotDriver
    {
        public static string OutputDirectory;
        public static bool RestorePlayModeOptionsOnExit;
        public static bool PrevEnterPlayModeOptionsEnabled;
        public static EnterPlayModeOptions PrevEnterPlayModeOptions;

        private const double InitTimeoutSeconds = 30.0;

        private static Day1Bootstrap bootstrap;
        private static Day1View view;
        private static string shotDir;
        private static int step;
        private static float timer;
        private static int clicks;
        private static bool running;
        private static double deadline;

        public static void Begin()
        {
            running = true;
            step = 0;
            clicks = 0;
            timer = 0.6f;
            bootstrap = null;
            view = null;
            shotDir = OutputDirectory;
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

            if (bootstrap == null || view == null)
            {
                bootstrap = Object.FindAnyObjectByType<Day1Bootstrap>();
                view = bootstrap == null ? null : bootstrap.View;
                if (bootstrap == null || view == null)
                {
                    if (EditorApplication.timeSinceStartup > deadline)
                    {
                        Fail("Day1Bootstrap or Day1View missing.");
                    }
                    return;
                }

                if (string.IsNullOrEmpty(shotDir))
                {
                    Fail("OutputDirectory not set.");
                    return;
                }

                Directory.CreateDirectory(shotDir);
                Debug.Log("Day1ScreenshotDriver: starting capture at " + shotDir);
            }

            timer -= Time.deltaTime;
            if (timer > 0f)
            {
                return;
            }

            timer = 0.55f;
            RunStep();
        }

        private static void RunStep()
        {
            switch (step)
            {
                case 0:
                    Capture("01-intro");
                    break;
                case 1:
                    if (clicks < 9)
                    {
                        view.AdvanceButton.onClick.Invoke();
                        clicks++;
                        return;
                    }

                    Capture("02-ready-actions");
                    break;
                case 2:
                    view.ObserveButton.onClick.Invoke();
                    break;
                case 3:
                    Capture("03-observation");
                    view.AdvanceButton.onClick.Invoke();
                    break;
                case 4:
                    view.ConversationButton.onClick.Invoke();
                    break;
                case 5:
                    if (clicks < 3)
                    {
                        view.AdvanceButton.onClick.Invoke();
                        clicks++;
                        return;
                    }

                    Capture("04-conversation-choices");
                    break;
                case 6:
                    view.ChoiceButtons[0].onClick.Invoke();
                    break;
                case 7:
                    view.BrewButton.onClick.Invoke();
                    break;
                case 8:
                    Capture("05-brewing-panel");
                    break;
                case 9:
                    var brewConfirm = GameObject.Find("BrewConfirm")
                        .GetComponent<UnityEngine.UI.Button>();
                    brewConfirm.onClick.Invoke();
                    break;
                case 10:
                    Capture("06-feedback");
                    break;
                case 11:
                    GameObject.Find("ContinueButton")
                        .GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    break;
                case 12:
                    if (clicks < 2)
                    {
                        view.AdvanceButton.onClick.Invoke();
                        clicks++;
                        return;
                    }

                    Capture("07-departure-complete");
                    break;
                case 13:
                    view.AdvanceButton.onClick.Invoke();
                    break;
                case 14:
                    Capture("08-backroom");
                    view.JournalInput.text = "今天选择保留差异。";
                    break;
                case 15:
                    view.SaveJournalButton.onClick.Invoke();
                    break;
                case 16:
                    Capture("09-slice-complete");
                    break;
                default:
                    StopAndExit();
                    return;
            }

            step++;
            clicks = 0;
        }

        private static void Capture(string name)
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
            // render into a RenderTexture instead. The canvas temporarily
            // switches to ScreenSpaceCamera with a sortingOrder above every
            // Cubism drawable (which use runtime sortingOrder 0..N) so the UI
            // draws over the model exactly like the Overlay canvas does in
            // the real game view.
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
            Debug.Log("Day1ScreenshotDriver: captured " + path);
        }

        private static void StopAndExit()
        {
            running = false;
            OutputDirectory = null;
            if (RestorePlayModeOptionsOnExit)
            {
                EditorSettings.enterPlayModeOptionsEnabled =
                    PrevEnterPlayModeOptionsEnabled;
                EditorSettings.enterPlayModeOptions =
                    PrevEnterPlayModeOptions;
                RestorePlayModeOptionsOnExit = false;
            }

            EditorApplication.isPlaying = false;
            EditorApplication.update -= Tick;
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        private static void Fail(string message)
        {
            Debug.LogError("Day1ScreenshotDriver: " + message);
            running = false;
            if (RestorePlayModeOptionsOnExit)
            {
                EditorSettings.enterPlayModeOptionsEnabled =
                    PrevEnterPlayModeOptionsEnabled;
                EditorSettings.enterPlayModeOptions =
                    PrevEnterPlayModeOptions;
                RestorePlayModeOptionsOnExit = false;
            }

            EditorApplication.isPlaying = false;
            EditorApplication.update -= Tick;
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(2);
            }
        }
    }
}
