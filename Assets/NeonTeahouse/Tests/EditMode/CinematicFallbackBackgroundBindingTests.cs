using System;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CinematicFallbackBackgroundBindingTests
    {
        private CinematicCatalog media;
        private FourDayNarrativeContent narrative;
        [SetUp] public void SetUp()
        {
            media = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath));
            narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
        }
        [TearDown] public void TearDown() => Object.DestroyImmediate(media);

        [Test] public void FourPrologueImagesExistAndProductionBindingKeepsTheAuthoredSequence()
        {
            var cue = media.cues.Single(x => x.id == "film-01");
            var expected = new[] { "bg-zhongnan-old-road", "bg-teahouse-entrance-night", "bg-teahouse-current", "bg-teahouse-dawn-shared" };
            CollectionAssert.AreEqual(expected, cue.fallbackBackgroundIds);
            Assert.That(cue.fallbackCaptions.Length, Is.EqualTo(expected.Length));
            Assert.That(CinematicCatalogInstaller.MissingFallbackBackgrounds(media), Is.Empty);
            CinematicCatalogInstaller.ApplyCurrentStoryIllustrations(media);
            CollectionAssert.AreEqual(expected, cue.fallbackBackgroundIds);
            Assert.That(media.Validate(narrative), Is.Empty);
            Assert.That(cue.startNodeId, Is.EqualTo("day1.opening.3bfd5318e4ce.1"));
            Assert.That(cue.endNodeId, Is.EqualTo("day1.opening.72ffd79da804.1"));
            Assert.That(cue.boundaryMode, Is.EqualTo("replace"));
        }

        [Test] public void OptionalNullEmptyAndBlankMappingsPreserveLegacyValidation()
        {
            var cue = media.cues.Single(x => x.id == "film-01");
            cue.fallbackBackgroundIds = null; Assert.That(media.Validate(narrative), Is.Empty);
            cue.fallbackBackgroundIds = Array.Empty<string>(); Assert.That(media.Validate(narrative), Is.Empty);
            cue.fallbackBackgroundIds = new[] { "", "", "", "" }; Assert.That(media.Validate(narrative), Is.Empty);
            Assert.That(CinematicCatalogInstaller.MissingFallbackBackgrounds(media), Is.Empty);
        }

        [Test] public void MismatchedPageCountIsReportedWhileMissingImageKeepsTheValidBoundary()
        {
            var cue = media.cues.Single(x => x.id == "film-01");
            cue.fallbackBackgroundIds = new[] { "bg-zhongnan-old-road" };
            Assert.That(media.Validate(narrative).Any(x => x.Contains("fallback background IDs")), Is.True);
            cue.fallbackBackgroundIds = new[] { "bg-zhongnan-old-road", "qa-missing-fallback-background", "", "bg-teahouse-dawn-shared" };
            Assert.That(media.Validate(narrative), Is.Empty);
            var warnings = CinematicCatalogInstaller.MissingFallbackBackgrounds(media);
            Assert.That(warnings, Has.Length.EqualTo(1));
            Assert.That(warnings[0], Does.Contain("film-01").And.Contain("page 2").And.Contain("original cue illustration"));
            var playable = media.CreatePlayableCopy(narrative, out var rejected);
            try { Assert.That(rejected, Is.Empty); Assert.That(playable.cues.Any(x => x.id == "film-01"), Is.True); }
            finally { Object.DestroyImmediate(playable); }
        }
    }
}
