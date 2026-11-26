using System.Text;
using Live2D.Cubism.Core;
using Live2D.Cubism.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Temporary verification: disables a target drawable, captures the frame,
    /// and dumps a lone render of that drawable. Batch entry:
    /// FengBlockFixVerifyDriver.Run. Not for commit.
    /// </summary>
    public static class FengBlockFixVerifyDriver
    {
        private const double InitTimeoutSeconds = 30.0;
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const int BlockIndex = 157; // ArtMesh203 (full-canvas blue-grey quad)

        private static double deadline;
        private static double settleAt;
        private static bool done;

        public static void Run()
        {
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions =
                EnterPlayModeOptions.DisableDomainReload |
                EnterPlayModeOptions.DisableSceneReload;

            var savePath = System.IO.Path.Combine(
                Application.persistentDataPath,
                "neon-teahouse-day1-save.json");
            if (System.IO.File.Exists(savePath))
            {
                System.IO.File.Delete(savePath);
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            deadline = EditorApplication.timeSinceStartup + InitTimeoutSeconds;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            if (done)
            {
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    Debug.LogError("FengBlockFixVerify: play did not start.");
                    EditorApplication.Exit(2);
                }
                return;
            }

            if (settleAt == 0.0)
            {
                settleAt = EditorApplication.timeSinceStartup + 3.5;
                return;
            }
            if (EditorApplication.timeSinceStartup < settleAt)
            {
                return;
            }
            done = true;

            var sb = new StringBuilder();
            var model = Object.FindAnyObjectByType<CubismModel>();
            if (model == null)
            {
                Debug.LogError("FengBlockFixVerify: model missing.");
                EditorApplication.Exit(2);
                return;
            }

            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var dir = System.IO.Path.Combine(Application.dataPath, "..",
                "tmp", "feng-offscreen-probe");
            System.IO.Directory.CreateDirectory(dir);

            // Baseline frame (after inversion + ArtMesh156 disabled by
            // Day1Bootstrap).
            CaptureFrame(dir, "fixverify-baseline.png", sb);

            var blockRenderer = renderers[BlockIndex];
            sb.AppendLine("[block] " + model.Drawables[BlockIndex].Id
                + " was enabled=" + blockRenderer.enabled);
            blockRenderer.enabled = false;
            CaptureFrame(dir, "fixverify-no203.png", sb);

            Debug.Log("FengBlockFixVerify RESULT BEGIN\n" + sb.ToString()
                + "FengBlockFixVerify RESULT END");
            EditorApplication.Exit(0);
        }

        private static void CaptureFrame(string dir, string name, StringBuilder sb)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                sb.AppendLine("[camera] MISSING for " + name);
                return;
            }
            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(
                System.IO.Path.Combine(dir, name), tex.EncodeToPNG());
            sb.AppendLine("[capture] " + name);
            Object.Destroy(tex);
            Object.Destroy(rt);
        }
    }
}
