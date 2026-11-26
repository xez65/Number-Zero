using System;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class FourOutcomeFinaleTests
    {
        [Test]
        public void VersionBoundParagraphsKeepLegacyIdsAndSelectOnlyTheMatchingNewOutcome()
        {
            var original = new NarrativeNode { id = "old", kind = "line", text = "old", maxFinaleFlowVersion = 2 };
            var replacement = new NarrativeNode { id = "new", kind = "line", text = "new",
                minFinaleFlowVersion = 3, outcome = "fox" };
            var ordinary = new NarrativeNode { id = "day", kind = "line", text = "day" };
            var state = new Day1Snapshot { finaleFlowVersion = 2, tomoriOutcome = "fox" };
            Assert.That(NarrativeSequencePlayer.IsVisible(original, state), Is.True);
            Assert.That(NarrativeSequencePlayer.IsVisible(replacement, state), Is.False);
            Assert.That(NarrativeSequencePlayer.IsVisible(ordinary, state), Is.True);
            state.finaleFlowVersion = 3;
            Assert.That(NarrativeSequencePlayer.IsVisible(original, state), Is.False);
            Assert.That(NarrativeSequencePlayer.IsVisible(replacement, state), Is.True);
            Assert.That(NarrativeSequencePlayer.IsVisible(ordinary, state), Is.True);
            state.tomoriOutcome = "partner";
            Assert.That(NarrativeSequencePlayer.IsVisible(replacement, state), Is.False);
        }

        private static Day1Content Content()
        {
            var content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            FourDayNarrativeContent.Load(TestFiles.Read("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 4);
            return content;
        }

        private static Day1Snapshot CompleteFourDays(Day1Content content, int version, int memory, int empathy, int obsession)
        {
            var state = new Day1Snapshot { schema = content.saveSchemaVersion, day = 4, phase = Day1Phase.SliceComplete,
                observed = true, conversationResolved = true, brewed = true, grade = "A", journalSaved = true,
                journalText = "完整四日记录", completedNights = Day1Fixtures.CompletedNightsBefore(4),
                narrativeRevision = content.narrative.revision, memoryProgress = memory, finaleFlowVersion = version };
            ProtagonistDisposition.Initialize(state); state.empathy = empathy; state.obsession = obsession;
            return state;
        }

        [TestCase("partner",80,50,0,"quiet-light")]
        [TestCase("partner",80,50,40,"keep-light")]
        [TestCase("partner",80,50,80,"old-aroma")]
        [TestCase("sheltered",79,50,0,"quiet-light")]
        [TestCase("sheltered",79,50,40,"keep-light")]
        [TestCase("sheltered",79,50,80,"old-aroma")]
        [TestCase("fox",80,49,0,"quiet-light")]
        [TestCase("fox",80,49,40,"keep-light")]
        [TestCase("fox",80,49,80,"old-aroma")]
        [TestCase("ashes",79,49,0,"quiet-light")]
        [TestCase("ashes",79,49,40,"keep-light")]
        [TestCase("ashes",79,49,80,"old-aroma")]
        public void AllTwelveCombinationsStayIsolatedAndRestoreEachParagraph(string outcome, int memory, int empathy, int obsession, string ending)
        {
            var content = Content(); var catalog = Day1Fixtures.CreateCatalog();
            var flow = new Day1Flow(content, catalog, CompleteFourDays(content, 3, memory, empathy, obsession));
            Assert.That(flow.Dispatch(Day1Command.BeginFinale()).Accepted, Is.True);
            Assert.That(flow.Snapshot.narrativeCursor.sequenceId, Is.EqualTo("epilogue.fire"));
            Assert.That(flow.Snapshot.tomoriOutcome, Is.EqualTo(outcome));
            Assert.That(flow.Snapshot.endingChoice, Is.Null.Or.Empty);
            var entered = new System.Collections.Generic.List<string>(); var limit = 2000;
            while (flow.Snapshot.Phase == Day1Phase.Narrative && limit-- > 0)
            {
                var before = flow.Snapshot;
                var stage = before.narrativeCursor.sequenceId;
                if (entered.Count == 0 || entered[entered.Count - 1] != stage) entered.Add(stage);
                Assert.That(before.CanRevealDisposition, Is.False);
                flow = new Day1Flow(content, catalog, JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(before)));
                Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(before.narrativeCursor.nodeId));
                Assert.That(flow.Dispatch(Day1Command.ChooseEnding(ending)).Accepted, Is.False);
                Assert.That(flow.Dispatch(Day1Command.AdvanceNarrative()).Accepted, Is.True);
            }
            Assert.That(limit, Is.GreaterThan(0));
            Assert.That(entered, Is.EqualTo(new[] { "epilogue.fire", "epilogue." + outcome, "decision." + ending, "ending." + ending }));
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.CampaignComplete));
            Assert.That(flow.Snapshot.epilogueCompleted, Is.True);
            Assert.That(flow.Snapshot.endingChoice, Is.EqualTo(ending));
            Assert.That(flow.Snapshot.CanRevealDisposition, Is.True);
            var excluded = content.narrative.sequences.Where(x => x.id.StartsWith("epilogue.", StringComparison.Ordinal) &&
                x.id != "epilogue.fire" && x.id != "epilogue." + outcome).SelectMany(x => x.nodes).Select(x => x.id);
            Assert.That(flow.Snapshot.readNarrativeNodes.Intersect(excluded), Is.Empty);
            var wrongEndingVariants = content.narrative.sequences.Where(x => x.id == "ending." + ending)
                .SelectMany(x => x.nodes).Where(x => x.minFinaleFlowVersion >= 3 && x.outcome != outcome)
                .Select(x => x.id);
            Assert.That(flow.Snapshot.readNarrativeNodes.Intersect(wrongEndingVariants), Is.Empty);
            Assert.That(new Day1Flow(content, catalog, flow.Snapshot).Snapshot.endingChoice, Is.EqualTo(ending));
        }

        [TestCase(80,50,"rescued")]
        [TestCase(80,49,"missing")]
        public void AlreadyStartedVersionTwoEpilogueRetainsItsTwoOutcomeOrder(int memory, int empathy, string outcome)
        {
            var content = Content(); var catalog = Day1Fixtures.CreateCatalog();
            var state = CompleteFourDays(content, 2, memory, empathy, 40);
            state.phase = Day1Phase.Narrative; state.tomoriOutcome = outcome;
            state.finaleMissingRequirements = CampaignFinale.MissingRequirements(state);
            state.narrativeCursor = new NarrativeCursor { sequenceId = "epilogue.common", returnPhase = Day1Phase.CampaignComplete,
                nodeId = content.narrative.Find("epilogue.common").nodes.First(x => x.kind == "line" && NarrativeSequencePlayer.IsVisible(x, state)).id };
            var flow = new Day1Flow(content, catalog, state); var limit = 2000;
            while (flow.Snapshot.Phase == Day1Phase.Narrative && limit-- > 0)
            {
                flow = new Day1Flow(content, catalog, JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(flow.Snapshot)));
                Assert.That(flow.Snapshot.finaleFlowVersion, Is.EqualTo(2));
                Assert.That(flow.Dispatch(Day1Command.AdvanceNarrative()).Accepted, Is.True);
            }
            Assert.That(limit, Is.GreaterThan(0));
            Assert.That(flow.Snapshot.tomoriOutcome, Is.EqualTo(outcome));
            Assert.That(flow.Snapshot.epilogueCompleted, Is.True);
            Assert.That(flow.Snapshot.endingChoice, Is.EqualTo("keep-light"));
            Assert.That(flow.Snapshot.readNarrativeNodes.Any(x => x.StartsWith("epilogue.fire.", StringComparison.Ordinal)), Is.False);
            Assert.That(new Day1Flow(content, catalog, flow.Snapshot).Snapshot.finaleFlowVersion, Is.EqualTo(2));
        }

        [TestCase(0)] [TestCase(2)]
        public void OldSaveBeforeFinaleMigratesToFourOutcomes(int oldVersion)
        {
            var content = Content(); var catalog = Day1Fixtures.CreateCatalog();
            var state = CompleteFourDays(content, oldVersion, 80, 49, 40);
            var flow = new Day1Flow(content, catalog, state);
            Assert.That(flow.Snapshot.finaleFlowVersion, Is.EqualTo(3));
            Assert.That(flow.Dispatch(Day1Command.BeginFinale()).Accepted, Is.True);
            Assert.That(flow.Snapshot.tomoriOutcome, Is.EqualTo("fox"));
            Assert.That(flow.Snapshot.narrativeCursor.sequenceId, Is.EqualTo("epilogue.fire"));
        }
    }
}
