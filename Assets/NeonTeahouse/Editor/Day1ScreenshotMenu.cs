using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    public static class Day1ScreenshotMenu
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        [MenuItem("Neon Teahouse/Capture Day 1 Screenshots")]
        public static void CaptureScreenshots()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }

            Day1ScreenshotDriver.RestorePlayModeOptionsOnExit = true;
            Day1ScreenshotDriver.PrevEnterPlayModeOptionsEnabled =
                EditorSettings.enterPlayModeOptionsEnabled;
            Day1ScreenshotDriver.PrevEnterPlayModeOptions =
                EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions =
                EnterPlayModeOptions.DisableDomainReload |
                EnterPlayModeOptions.DisableSceneReload;

            var root = PathUtil.WorkspaceTmp();
            Day1ScreenshotDriver.OutputDirectory = System.IO.Path.Combine(
                root,
                "day1-screenshots");

            // Day1Bootstrap.Awake restores a save from persistentDataPath when
            // one exists; a late-phase save (e.g. SliceComplete left by a test
            // run) makes every driver command be rejected, so start fresh.
            var savePath = System.IO.Path.Combine(
                Application.persistentDataPath,
                "neon-teahouse-day1-save.json");
            if (System.IO.File.Exists(savePath))
            {
                System.IO.File.Delete(savePath);
                Debug.Log(
                    "Day1ScreenshotMenu: removed stale save before capture.");
            }

            EditorSceneManager.OpenScene(
                ScenePath,
                OpenSceneMode.Single);
            Day1ScreenshotDriver.Begin();
        }

        private static class PathUtil
        {
            public static string WorkspaceTmp()
            {
                var projectRoot = System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(
                        Application.dataPath,
                        "..",
                        ".."));
                return System.IO.Path.Combine(projectRoot, "tmp");
            }
        }
    }
}
