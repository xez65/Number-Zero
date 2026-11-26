using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NeonTeahouse.Tests
{
    public sealed class NarrativeBackgroundRenderingTests
    {
        [UnityTest]
        public IEnumerator DeliveredBackgroundActuallyDrawsThroughTheProductionMaterial()
        {
            Assert.That(SystemInfo.graphicsDeviceType,
                Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null), "Requires a real graphics device.");
            var host = new GameObject("Background rendering regression");
            host.layer = 30;
            host.transform.position = new Vector3(10000, 10000, 0);
            var cameraHost = new GameObject("Background regression camera");
            cameraHost.transform.position = host.transform.position + new Vector3(0, 0, -10);
            var camera = cameraHost.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 1 << 30;
            var target = new RenderTexture(64, 64, 24);
            var pixels = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var previousTarget = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                var renderer = host.AddComponent<SpriteRenderer>();
                var presenter = host.AddComponent<NarrativeBackgroundPresenter>();
                presenter.Configure(renderer);
                var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
                FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
                presenter.Refresh(content, new Day1Snapshot());
                Assert.That(presenter.DisplayMaterial.shader.isSupported, Is.True);
                yield return null;
                yield return null;
                yield return null;
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); pixels.Apply();
                var shown = pixels.GetPixels32();
                Assert.That(shown.Count(c => c.r + c.g + c.b > 45), Is.GreaterThan(1000),
                    "The delivered artwork must render rather than leave the black camera clear.");
                Assert.That(shown.Any(c => c.r > 240 && c.g < 10 && c.b > 240), Is.False,
                    "The background shader must not render error magenta.");
                renderer.enabled = false;
                yield return null;
                yield return null;
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); pixels.Apply();
                var hidden = pixels.GetPixels32();
                Assert.That(hidden.Count(c => c.r + c.g + c.b < 5), Is.GreaterThan(4000),
                    "Hiding only the renderer must remove the image, proving it was real scene rendering.");
            }
            finally
            {
                RenderTexture.active = previousTarget;
                camera.targetTexture = null;
                target.Release();
                Object.Destroy(host); Object.Destroy(cameraHost);
                Object.Destroy(target); Object.Destroy(pixels);
            }
        }
    }
}
