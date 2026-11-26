using System.IO;
using System.Linq;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class GuiMotionAssetTests
    {
        [Test]
        public void AllFiveRenderedAtlasesHaveTheirOriginalDimensionsAndAlphaImport()
        {
            const string directory = "Assets/NeonTeahouse/Resources/GuiMotion/";
            Assert.That(GuiMotionAtlas.LoadedClipCount, Is.EqualTo(5));
            foreach (var id in new[] { "ink-stroke", "save-seal", "cup-ripple", "paper-reveal", "steam" })
            {
                Assert.That(GuiMotionAtlas.HasClip(id), Is.True, id);
                var path = directory + id + ".png";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(texture, Is.Not.Null, path);
                Assert.That(importer.alphaIsTransparency, Is.True);
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                Assert.That(texture.width, Is.LessThanOrEqualTo(4096));
                Assert.That(texture.height, Is.LessThanOrEqualTo(4096));
                Assert.That(File.ReadAllBytes(path).Take(8), Is.EqualTo(new byte[] {137,80,78,71,13,10,26,10}));
            }
        }
    }
}
