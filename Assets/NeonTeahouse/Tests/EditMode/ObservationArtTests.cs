using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class ObservationArtTests
    {
        [Test]
        public void EveryBoundObservationHasACompletePointSampledSpriteAndMedicalPageHasItsOwnArt()
        {
            var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var bound = story.sequences.SelectMany(sequence => sequence.nodes)
                .Where(node => Day1View.TryObservationObject(node, out _, out _)).ToArray();
            Assert.That(bound.Length, Is.EqualTo(18));
            foreach (var node in bound)
            {
                Day1View.TryObservationObject(node, out var title, out _);
                var resource = Day1View.ObservationResource(title);
                var sprite = Resources.Load<Sprite>(resource);
                Assert.That(sprite, Is.Not.Null, node.id);
                Assert.That(sprite.rect, Is.EqualTo(new Rect(0, 0, 180, 106)), node.id);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            }
            var medical = bound.Single(node => node.id == "day3.observation.07684b6eacb9.1");
            Day1View.TryObservationObject(medical, out var medicalTitle, out _);
            Assert.That(Day1View.ObservationResource(medicalTitle), Is.EqualTo("ObservationArt/day3-medical-consent"));
            Assert.That(Day1View.TryObservationObject(new NarrativeNode { id = "unknown" }, out _, out _), Is.False);
        }
    }
}
