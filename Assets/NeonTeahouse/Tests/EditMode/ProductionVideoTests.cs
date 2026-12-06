using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionVideoTests
    {
        [Serializable] private sealed class Manifest
        {
            public string narrativeRevision;
            public Item[] items;
        }

        [Serializable] private sealed class Item
        {
            public string id, sourceFile, assetPath, sha256;
            public int width, height;
            public string[] cueIds;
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
        public void ProductionVideoManifestAndChecksumsMatchDiskAssets()
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ProductionVideoInstaller.ManifestPath));
            Assert.That(manifest, Is.Not.Null);
            Assert.That(manifest.narrativeRevision, Is.EqualTo(narrative.revision));
            Assert.That(manifest.items.Length, Is.EqualTo(8));
            Assert.That(manifest.items.Select(x => x.id).Distinct().Count(), Is.EqualTo(8));
            var allCueIds = manifest.items.SelectMany(x => x.cueIds).ToArray();
            Assert.That(allCueIds.Distinct().Count(), Is.EqualTo(9));
            foreach (var item in manifest.items)
            {
                Assert.That(File.Exists(item.assetPath), Is.True, item.assetPath);
                using (var sha = SHA256.Create())
                {
                    var actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(item.assetPath)))
                        .Replace("-", "").ToLowerInvariant();
                    Assert.That(actual, Is.EqualTo(item.sha256), item.id);
                }
            }
        }

        [Test]
        public void NineCuesHaveValidatedProductionVideosAndUnprovidedCuesKeepFallbacks()
        {
            Assert.That(media.Validate(narrative), Is.Empty);
            Assert.That(media.cues.Length, Is.EqualTo(38));
            Assert.That(media.voices.Length, Is.EqualTo(36));

            var bound = media.cues.Where(x => x.video != null).Select(x => x.id).ToArray();
            var expectedBound = new[]
            {
                "film-01",
                "film-02-A", "film-02-B", "film-02-C",
                "film-03-A", "film-03-B", "film-03-C",
                "film-04", "film-epilogue-fire"
            };
            Assert.That(bound, Is.EquivalentTo(expectedBound));

            foreach (var cueId in expectedBound)
            {
                var cue = media.cues.Single(x => x.id == cueId);
                Assert.That(cue.video.width, Is.EqualTo(1920), cueId);
                Assert.That(cue.video.height, Is.EqualTo(1080), cueId);
                Assert.That(cue.video.audioTrackCount, Is.GreaterThanOrEqualTo(1), cueId);
                Assert.That(cue.video.length, Is.GreaterThan(3.0), cueId);
            }

            // Prologue film-01 binds its video while preserving all 4 fallback captions and backgrounds.
            var film01 = media.cues.Single(x => x.id == "film-01");
            Assert.That(film01.fallbackCaptions.Length, Is.EqualTo(4));
            Assert.That(film01.fallbackBackgroundIds.Length, Is.EqualTo(4));

            // Epilogue common legacy cue and new-game epilogue.fire share film-04.mp4 while preserving fallback art.
            var film04 = media.cues.Single(x => x.id == "film-04");
            var fire = media.cues.Single(x => x.id == "film-epilogue-fire");
            Assert.That(fire.video, Is.SameAs(film04.video));
            Assert.That(fire.illustration.name, Is.EqualTo("bg-qujiang-rain-missing"));

            var unprovided = new[]
            {
                "film-day2-transition", "film-day3-transition", "film-day4-transition",
                "film-epilogue-transition", "film-epilogue-rescued", "film-epilogue-missing",
                "film-epilogue-partner", "film-epilogue-sheltered", "film-epilogue-fox", "film-epilogue-ashes"
            };
            foreach (var cueId in unprovided)
            {
                Assert.That(media.cues.Single(x => x.id == cueId).video, Is.Null, cueId);
            }
        }

        [TestCase("day3.post-tea", "film-02-")]
        [TestCase("day4.post-tea", "film-03-")]
        public void GradeSpecificVideosAreDistinctAndMatchedByGradeOnly(string seqId, string prefix)
        {
            var day = int.Parse(seqId.Substring(3, 1));
            var content = Day1ContentLoader.Load(
                File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
            narrative.Attach(content, day);

            var clips = new[] { "A", "B", "C" }
                .Select(grade => media.cues.Single(x => x.id == prefix + grade).video)
                .ToArray();
            Assert.That(clips.Distinct().Count(), Is.EqualTo(3), prefix + " A/B/C clips must be distinct.");

            foreach (var grade in new[] { "A", "B", "C" })
            {
                var cue = media.cues.Single(x => x.id == prefix + grade);
                var state = new Day1Snapshot
                {
                    day = day,
                    phase = Day1Phase.Narrative,
                    grade = grade,
                    narrativeCursor = new NarrativeCursor { sequenceId = seqId, nodeId = cue.startNodeId }
                };
                Assert.That(media.Find(content, state)?.video, Is.SameAs(cue.video), cue.id);
                state.grade = grade == "A" ? "B" : "A";
                Assert.That(cue.Matches(content, state), Is.False, cue.id);
            }
        }

        [Test]
        public void CatalogValidationAndPlayableCopyPreserveAllNineBoundVideos()
        {
            var copy = media.CreatePlayableCopy(narrative, out var rejected);
            try
            {
                Assert.That(rejected, Is.Empty);
                Assert.That(copy.cues.Count(x => x.video != null), Is.EqualTo(9));
                CinematicCatalogInstaller.ValidateBindings();
                var catalog = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath);
                Assert.That(catalog.cues.Count(x => x.video != null), Is.EqualTo(9));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }
    }
}
