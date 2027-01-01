using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionVoiceTests
    {
        [Serializable] private sealed class Manifest
        {
            public string narrativeRevision;
            public Item[] items;
        }

        [Serializable] private sealed class Item
        {
            public string id, nodeId, speakerId, expectedText, japaneseText, sourceKind, assetPath, sha256;
            public int sampleRate, channels;
            public double durationSeconds;
        }

        private CinematicCatalog media;
        private FourDayNarrativeContent narrative;

        [SetUp]
        public void SetUp()
        {
            media = UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath));
            narrative = FourDayNarrativeContent.Load(
                File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
        }

        [TearDown]
        public void TearDown()
        {
            if (media != null) UnityEngine.Object.DestroyImmediate(media);
        }

        [Test]
        public void VoiceManifestAndSha256ChecksumsMatchAllThirtySixWavFiles()
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ProductionVoiceInstaller.ManifestPath));
            Assert.That(manifest, Is.Not.Null);
            Assert.That(manifest.narrativeRevision, Is.EqualTo(narrative.revision));
            Assert.That(manifest.items.Length, Is.EqualTo(36));
            Assert.That(manifest.items.Select(x => x.id).Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(36));

            foreach (var item in manifest.items)
            {
                Assert.That(File.Exists(item.assetPath), Is.True, item.assetPath);
                Assert.That(item.sampleRate, Is.EqualTo(48000), item.id);
                Assert.That(item.channels, Is.EqualTo(1), item.id);
                Assert.That(item.durationSeconds, Is.GreaterThanOrEqualTo(0.45), item.id);
                using (var sha = SHA256.Create())
                {
                    var actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(item.assetPath)))
                        .Replace("-", "").ToLowerInvariant();
                    Assert.That(actual, Is.EqualTo(item.sha256), item.id);
                }
            }
        }

        [Test]
        public void AllThirtySixVoiceSlotsAreBoundWithExactTextAndValidClips()
        {
            Assert.That(media.Validate(narrative), Is.Empty);
            Assert.That(media.voices.Length, Is.EqualTo(225));

            var nodeMap = narrative.sequences.SelectMany(s => s.nodes).ToDictionary(n => n.id, n => n);
            foreach (var slot in media.voices)
            {
                Assert.That(slot.audio, Is.Not.Null, slot.id);
                Assert.That(slot.audio.channels, Is.EqualTo(1), slot.id);
                Assert.That(slot.audio.frequency, Is.EqualTo(slot.id.StartsWith("voice-v20-", StringComparison.Ordinal) ? 44100 : 48000), slot.id);
                Assert.That(slot.audio.length, Is.GreaterThanOrEqualTo(0.4f), slot.id);
                Assert.That(nodeMap.ContainsKey(slot.nodeId), Is.True, slot.id);
                Assert.That(slot.expectedText, Is.EqualTo(nodeMap[slot.nodeId].text), slot.id);
            }

            var copy = media.CreatePlayableCopy(narrative, out var rejected);
            try
            {
                Assert.That(rejected, Is.Empty);
                Assert.That(copy.voices.Count(x => x != null && x.audio != null), Is.EqualTo(225));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }
    }
}
