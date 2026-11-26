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
    public sealed class CinematicBoundaryTests
    {
        private Day1Content content;
        private CinematicCatalog catalog;
        private Day1Flow flow;

        [SetUp] public void SetUp()
        {
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
            catalog = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath));
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(catalog);

        [TestCase(false)] [TestCase(true)]
        public void PrologueCompletionAndSkipReachFirstCustomerWithoutFabricatingChoicesOrRewards(bool skip)
        {
            var cue = catalog.cues.Single(x => x.id == "film-01");
            var before = flow.Snapshot;
            flow.RecordCinematicStart(cue.id, true);
            Assert.That(flow.CompleteBoundaryCinematic(cue, skip), Is.True);
            var state = flow.Snapshot;
            Assert.That(state.narrativeCursor.nodeId, Is.EqualTo("day1.opening.e66e7114c27a.1"));
            Assert.That(state.narrativeChoices, Is.Empty);
            Assert.That(state.memoryProgress, Is.EqualTo(before.memoryProgress));
            Assert.That(state.understanding, Is.EqualTo(before.understanding));
            Assert.That(state.flags.day1_preservation, Is.EqualTo(before.flags.day1_preservation));
            Assert.That(state.completedCinematics, Does.Contain(cue.id));
            Assert.That(state.pendingCinematic, Is.Null);
            Assert.That(flow.CompleteBoundaryCinematic(cue, skip), Is.False);
            Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(state.narrativeCursor.nodeId));
            var restored = new Day1Flow(content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(state)));
            Assert.That(catalog.Find(content, restored.Snapshot), Is.Null);
        }

        [Test] public void PendingBoundaryRestoresAtTheSameFilmThenCompletesOnce()
        {
            var cue = catalog.cues.Single(x => x.id == "film-01");
            flow.RecordCinematicStart(cue.id, true);
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(flow.Snapshot)));
            Assert.That(catalog.Find(content, flow.Snapshot)?.id, Is.EqualTo(cue.id));
            Assert.That(flow.CompleteBoundaryCinematic(cue, false), Is.True);
            Assert.That(flow.Snapshot.completedCinematics.Count(x => x == cue.id), Is.EqualTo(1));
        }

        [Test] public void TransitionCompletionKeepsItsFirstDialogueUnreadAndCannotReplay()
        {
            var node = content.narrative.Find("day1.opening").nodes[0];
            var cue = new CinematicCue { id = "qa-boundary", sequenceId = "day1.opening", startNodeId = node.id,
                endNodeId = node.id, boundaryMode = "transition", fallbackCaptions = new[] { "夜色过去。" } };
            flow.RecordCinematicStart(cue.id, true);
            Assert.That(flow.CompleteBoundaryCinematic(cue, false), Is.True);
            Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(node.id));
            Assert.That(flow.Snapshot.readNarrativeNodes, Does.Not.Contain(node.id));
            Assert.That(flow.CompleteBoundaryCinematic(cue, false), Is.False);
        }

        [Test] public void ShippedBoundariesCoverPrologueThreeDayChangesAndEpilogueAndAlwaysHaveFallbacks()
        {
            var boundaries = catalog.cues.Where(x => x.IsBoundary).ToArray();
            Assert.That(boundaries.Select(x => x.sequenceId), Is.EquivalentTo(new[] {
                "day1.opening", "day2.opening", "day3.opening", "day4.opening", "epilogue.common",
                "epilogue.rescued", "epilogue.missing", "epilogue.fire", "epilogue.partner",
                "epilogue.sheltered", "epilogue.fox", "epilogue.ashes" }));
            foreach (var cue in boundaries)
            {
                Assert.That(cue.fallbackCaptions, Is.Not.Empty, cue.id);
                Assert.That(cue.illustration, Is.Not.Null, cue.id);
            }
            Assert.That(catalog.Validate(content.narrative), Is.Empty);
        }

        [Test] public void ReplacementCannotSwallowConversationChoices()
        {
            var cue = catalog.cues.Single(x => x.id == "film-01");
            var sequence = content.narrative.Find("day1.conversation");
            cue.sequenceId = sequence.id; cue.startNodeId = sequence.nodes[0].id; cue.endNodeId = sequence.nodes.Last().id;
            Assert.That(catalog.Validate(content.narrative).Any(x => x.Contains("replacement is restricted")), Is.True);
        }

        [Test] public void StaleOptionalVoiceDoesNotDisableValidMandatoryBoundaries()
        {
            catalog.voices[0].expectedText = "stale optional voice";
            var playable = catalog.CreatePlayableCopy(content.narrative, out var rejected);
            try
            {
                Assert.That(rejected.Any(x => x.Contains("voice text")), Is.True);
                Assert.That(playable.cues.Count(x => x.IsBoundary), Is.EqualTo(12));
                Assert.That(playable.voices.Length, Is.EqualTo(35));
                Assert.That(playable.Validate(content.narrative), Is.Empty);
                Assert.That(playable.Find(content, flow.Snapshot)?.id, Is.EqualTo("film-01"));
            }
            finally { Object.DestroyImmediate(playable); }
        }

        [Test] public void StillTransitionCompletionPersistsWithoutConsumingItsDialogue()
        {
            var node = content.narrative.Find("day1.opening").nodes[0];
            var before = flow.Snapshot.narrativeCursor.nodeId;
            flow.RecordCinematicStart("qa-still", true);
            flow.RecordCinematicEnd("qa-still", false, false);
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(flow.Snapshot)));
            Assert.That(flow.Snapshot.completedCinematics, Does.Contain("qa-still"));
            Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(before));
            Assert.That(flow.Snapshot.readNarrativeNodes, Does.Not.Contain(node.id));
        }
    }
}
