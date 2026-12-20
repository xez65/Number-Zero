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
    public sealed class FourOutcomeCinematicTests
    {
        [TestCase("partner", 80, 50, false)] [TestCase("partner", 80, 50, true)]
        [TestCase("sheltered", 79, 50, false)] [TestCase("sheltered", 79, 50, true)]
        [TestCase("fox", 80, 49, false)] [TestCase("fox", 80, 49, true)]
        [TestCase("ashes", 79, 49, false)] [TestCase("ashes", 79, 49, true)]
        public void FourBranchMoviesRemainIsolatedAndRestoreSkipWithoutRewards(string outcome, int memory, int empathy, bool skip)
        {
            var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 4);
            var media = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath);
            var tea = Day1Fixtures.CreateCatalog();
            var state = new Day1Snapshot { schema = content.saveSchemaVersion, day = 4, phase = Day1Phase.SliceComplete,
                observed = true, conversationResolved = true, brewed = true, grade = "A", journalSaved = true,
                journalText = "四日记录", completedNights = Day1Fixtures.CompletedNightsBefore(4),
                narrativeRevision = content.narrative.revision, memoryProgress = memory, finaleFlowVersion = 3 };
            ProtagonistDisposition.Initialize(state); state.empathy = empathy; state.obsession = 40;
            var flow = new Day1Flow(content, tea, state);
            Assert.That(flow.Dispatch(Day1Command.BeginFinale()).Accepted, Is.True);
            var fire = media.Find(content, flow.Snapshot);
            Assert.That(fire?.id, Is.EqualTo("film-epilogue-fire"));
            CompleteAndRestore(ref flow, content, media, fire, skip);
            var limit = 500;
            while (flow.Snapshot.narrativeCursor.sequenceId == "epilogue.fire" && limit-- > 0)
                Assert.That(flow.Dispatch(Day1Command.AdvanceNarrative()).Accepted, Is.True);
            Assert.That(limit, Is.GreaterThan(0));
            if (outcome == "partner")
            {
                Assert.That(media.Find(content, flow.Snapshot), Is.Null, "Partner backroom armor prep (001-005) has no placeholder boundary.");
                var prepLimit = 10;
                while (flow.Snapshot.narrativeCursor.nodeId != "epilogue.partner.006" && prepLimit-- > 0)
                    Assert.That(flow.Dispatch(Day1Command.AdvanceNarrative()).Accepted, Is.True);
                Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo("epilogue.partner.006"));
            }
            var cue = media.Find(content, flow.Snapshot);
            Assert.That(cue?.id, Is.EqualTo("film-epilogue-" + outcome));
            foreach (var other in media.cues.Where(x => x.id.StartsWith("film-epilogue-") && x.id != cue.id))
                Assert.That(other.Matches(content, flow.Snapshot), Is.False, other.id);
            if (outcome == "partner")
            {
                Assert.That(cue.video, Is.Not.Null, "Partner branch now plays the formal 82s fight CG at the underground fire entry.");
                Assert.That(cue.video.name, Is.EqualTo("film-epilogue-partner"));
                Assert.That(cue.illustration, Is.Not.Null);
                Assert.That(cue.illustration.name, Is.EqualTo("bg-qujiang-cooling-fire"));
            }
            else
            {
                Assert.That(cue.video, Is.Not.Null, "Every epilogue branch now plays a formal animated fade-in/fade-out transition video.");
                Assert.That(cue.video.name, Is.EqualTo("film-epilogue-" + outcome));
                Assert.That(cue.illustration, Is.Not.Null);
                Assert.That(cue.illustration.name, Is.EqualTo("film-epilogue-" + outcome), "Formal transition fallback card replaces the old static placeholder.");
            }
            CompleteAndRestore(ref flow, content, media, cue, skip);
        }

        private static void CompleteAndRestore(ref Day1Flow flow, Day1Content content, CinematicCatalog media, CinematicCue cue, bool skip)
        {
            var before = flow.Snapshot;
            flow.RecordCinematicStart(cue.id, true);
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(flow.Snapshot)));
            Assert.That(media.Find(content, flow.Snapshot)?.id, Is.EqualTo(cue.id));
            Assert.That(flow.Snapshot.pendingCinematic, Is.EqualTo(cue.id));
            Assert.That(flow.CompleteBoundaryCinematic(cue, skip), Is.True);
            var after = flow.Snapshot;
            Assert.That(after.narrativeCursor.nodeId, Is.EqualTo(before.narrativeCursor.nodeId));
            Assert.That(after.readNarrativeNodes, Is.EqualTo(before.readNarrativeNodes));
            Assert.That(after.memoryProgress, Is.EqualTo(before.memoryProgress));
            Assert.That(after.empathy, Is.EqualTo(before.empathy));
            Assert.That(after.obsession, Is.EqualTo(before.obsession));
            Assert.That(after.endingChoice, Is.Null.Or.Empty);
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(after)));
            Assert.That(media.Find(content, flow.Snapshot)?.id, Is.Not.EqualTo(cue.id));
            Assert.That(flow.CompleteBoundaryCinematic(cue, skip), Is.False);
            Assert.That(flow.Snapshot.skippedCinematics.Contains(cue.id), Is.EqualTo(skip));
        }
    }
}
