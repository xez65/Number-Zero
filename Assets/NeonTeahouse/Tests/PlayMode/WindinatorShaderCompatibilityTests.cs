#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace NeonTeahouse.Tests
{
    public sealed class WindinatorShaderCompatibilityTests
    {
        [UnityTest]
        public IEnumerator SharedPragmasProduceUsableVertexAndFragmentPrograms()
        {
            Assert.That(SystemInfo.graphicsDeviceType,
                Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null), "Requires an actual graphics device.");
            var paths = AssetDatabase.FindAssets("t:Shader", new[] {
                "Assets/AIToUGUI/Plugins/WindinatorLite/Runtime/UIExtension/Resources/Windinator.SDF" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(paths.Length, Is.EqualTo(12));
            var previousAsync = ShaderUtil.allowAsyncCompilation;
            var previousTarget = RenderTexture.active;
            var target = new RenderTexture(32, 32, 0);
            var pixels = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                foreach (var path in paths)
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                    Assert.That(shader.isSupported, Is.True, path);
                    var material = new Material(shader);
                    try
                    {
                        Assert.That(material.passCount, Is.GreaterThan(0), path);
                        Graphics.Blit(Texture2D.whiteTexture, target, material);
                        yield return null;
                        RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, 32, 32), 0, 0); pixels.Apply();
                        Assert.That(pixels.GetPixels32().Any(c => c.r > 240 && c.b > 240 && c.g < 20),
                            Is.False, "A valid pass must not render the missing-shader magenta color: " + path);
                        Assert.That(ShaderUtil.ShaderHasError(shader), Is.False, path);
                    }
                    finally { Object.Destroy(material); }
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = previousAsync;
                RenderTexture.active = previousTarget;
                target.Release(); Object.Destroy(target); Object.Destroy(pixels);
            }
        }
    }
}
#endif
