using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class RescueCinematicPlacementTests
    {
        private CinematicCatalog media;
        private Day1Content content;
        [SetUp] public void SetUp()
        {
            media = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath));
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 4);
        }
        [TearDown] public void TearDown() { Object.DestroyImmediate(media); }

        [TestCase("fire", "bg-qujiang-rain-missing", "film-04")]
        [TestCase("partner", "bg-qujiang-cooling-fire", "film-epilogue-partner")]
        [TestCase("sheltered", "film-epilogue-sheltered", "film-epilogue-sheltered")]
        [TestCase("fox", "film-epilogue-fox", "film-epilogue-fox")]
        [TestCase("ashes", "film-epilogue-ashes", "film-epilogue-ashes")]
        public void BranchEntryArtworkMatchesTheCurrentPlaceBeforeRescueOrFire(string branch, string background, string expectedVideo)
        {
            var cue = media.cues.Single(x => x.id == "film-epilogue-" + branch);
            var expectedNode = branch == "partner" ? "epilogue.partner.006" : "epilogue." + branch + ".001";
            Assert.That(cue.startNodeId, Is.EqualTo(expectedNode));
            Assert.That(cue.illustration.name, Is.EqualTo(background));
            Assert.That(cue.video, Is.Not.Null);
            Assert.That(cue.video.name, Is.EqualTo(expectedVideo));
            Assert.That(cue.illustration.name, Is.Not.EqualTo("cg-05-rescued"));
            // Both catalog and production-CG reinstall call this; neither may resurrect old art.
            CinematicCatalogInstaller.ApplyCurrentStoryIllustrations(media);
            Assert.That(cue.illustration.name, Is.EqualTo(background));
            Assert.That(cue.video.name, Is.EqualTo(expectedVideo));
        }

        [Test] public void NoNewOutcomeReusesTheOldUnconsciousRescuePictureAtAnyNode()
        {
            foreach (var outcome in new[] { "partner", "sheltered", "fox", "ashes" })
            foreach (var node in content.narrative.Find("epilogue." + outcome).nodes)
            {
                var state = State(outcome, node.id);
                var visible = media.Find(content, state)?.ResolveIllustration(state);
                Assert.That(visible == null || visible.name != "cg-05-rescued", Is.True, node.id);
            }
            var replacement = media.cues.Single(x => x.id == "cg-epilogue-partner-return");
            Assert.That(replacement.illustration, Is.Not.Null, "The reviewed replacement now has an imported asset.");
            Assert.That(replacement.startNodeId, Is.EqualTo("epilogue.partner.026"));
            Assert.That(replacement.illustration.name, Is.EqualTo("cg-epilogue-partner-return"));
        }

        [Test] public void ApprovedLegacyRescueTransitionKeepsItsOriginalNodeAndIndependentDismissal()
        {
            var cue = media.cues.Single(x => x.id == "cg-05-rescued");
            Assert.That(cue.sequenceId, Is.EqualTo("epilogue.rescued"));
            Assert.That(cue.startNodeId, Is.EqualTo("epilogue.rescued.7568b0d30a28.1"));
            Assert.That(cue.endNodeId, Is.EqualTo(cue.startNodeId)); Assert.That(cue.outcome, Is.EqualTo("rescued"));
            Assert.That(cue.transitionBeforeDialogue, Is.True); Assert.That(cue.presentationContext, Is.EqualTo("营救之后 · 茶馆门前"));
            Assert.That(cue.illustration.name, Is.EqualTo("cg-05-rescued"));
            Assert.That(content.narrative.Find(cue.sequenceId).nodes.Single(x => x.id == cue.startNodeId).text, Does.StartWith("到接应处"));
        }

        private static Day1Snapshot State(string branch, string node) => new Day1Snapshot { day = 4, phase = Day1Phase.Narrative,
            tomoriOutcome = branch, narrativeCursor = new NarrativeCursor { sequenceId = "epilogue." + branch, nodeId = node } };
    }
}
