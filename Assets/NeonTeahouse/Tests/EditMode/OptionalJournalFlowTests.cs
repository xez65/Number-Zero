using System;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    internal static class JournalFlowPath
    {
        public static Day1Content Content(int day)
        {
            var content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
            FourDayNarrativeContent.Load(TestFiles.Read("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, day);
            return content;
        }
        public static void Accept(Day1Flow flow, Day1Command command)
        {
            var result = flow.Dispatch(command);
            Assert.That(result.Accepted, Is.True, result.Message);
        }
        public static void Read(Day1Flow flow, Day1Content content)
        {
            var remaining = 2000;
            while (flow.Snapshot.Phase == Day1Phase.Narrative && remaining-- > 0)
            {
                var node = NarrativeSequencePlayer.Current(content, flow.Snapshot);
                Assert.That(node, Is.Not.Null);
                Accept(flow, node.kind == "choice" ? Day1Command.ChooseNarrative(node.options[0].id) : Day1Command.AdvanceNarrative());
            }
            Assert.That(remaining, Is.GreaterThan(0));
        }
        public static void ServeToBackroom(Day1Flow flow, Day1Content content, bool readBeforeJournal = true, TeaSelection? selection = null)
        {
            Read(flow, content);
            Accept(flow, Day1Command.Observe()); Read(flow, content);
            Accept(flow, Day1Command.OpenConversation()); Read(flow, content);
            Accept(flow, Day1Command.OpenBrewing()); Read(flow, content);
            var tea = content.teaProfile.ideal;
            Accept(flow, Day1Command.Brew(selection ?? new TeaSelection(tea.@base, tea.addon, tea.temperature[0], tea.steep[0])));
            Accept(flow, Day1Command.ContinueFeedback()); Read(flow, content);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));
            Accept(flow, Day1Command.OpenBackroom());
            if (readBeforeJournal) Read(flow, content);
        }
        public static int[] Scores(Day1Snapshot state) => new[] { state.MemoryProgress, state.Empathy,
            state.Obsession, state.Understanding, state.Trust, state.Stress, state.Nostalgia };
    }

    public sealed class OptionalJournalFlowTests
    {
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("今晚没有想好要写什么。")]
        public void EndNightAlwaysReadsRequiredClosureAndDoesNotScoreWriting(string writing)
        {
            var content = JournalFlowPath.Content(1); var catalog = Day1Fixtures.CreateCatalog();
            var flow = new Day1Flow(content, catalog);
            JournalFlowPath.ServeToBackroom(flow, content);
            var before = flow.Snapshot;
            JournalFlowPath.Accept(flow, Day1Command.EndNight(writing));
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(flow.Snapshot.narrativeCursor.sequenceId, Is.EqualTo("day1.after-journal"));
            Assert.That(flow.Snapshot.NightClosed, Is.False);
            Assert.That(flow.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted, Is.False);
            Assert.That(flow.Dispatch(Day1Command.EndNight(writing)).Accepted, Is.False);
            CollectionAssert.AreEqual(JournalFlowPath.Scores(before), JournalFlowPath.Scores(flow.Snapshot));
            var cursor = flow.Snapshot.narrativeCursor.nodeId;
            flow = new Day1Flow(content, catalog, flow.Snapshot);
            Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(cursor));
            JournalFlowPath.Read(flow, content);
            Assert.That(flow.Snapshot.NightClosed, Is.True);
            Assert.That(flow.Snapshot.JournalText, Is.EqualTo(writing.Trim()));
            Assert.That(flow.Snapshot.NightSummary, Is.Not.Empty);
            CollectionAssert.AreEqual(JournalFlowPath.Scores(before), JournalFlowPath.Scores(flow.Snapshot));
            var closed = flow.Snapshot;
            JournalFlowPath.Accept(flow, Day1Command.CommitDayAndAdvance());
            Assert.That(flow.Snapshot.Day, Is.EqualTo(2));
            Assert.That(flow.Snapshot.NightClosed, Is.False);
            Assert.That(flow.Snapshot.CampaignId, Is.EqualTo(closed.CampaignId));
            Assert.That(flow.Snapshot.CompletedNights[0].nightSummary, Is.EqualTo(closed.NightSummary));
            Assert.That(flow.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted, Is.False);
        }

        [Test]
        public void OptionalWritingAndWrittenRouteHaveSameFourDayResults()
        {
            var catalog = Day1Fixtures.CreateCatalog();
            var content = JournalFlowPath.Content(1);
            var blank = new Day1Flow(content, catalog); var written = new Day1Flow(content, catalog);
            for (var day = 1; day <= 4; day++)
            {
                JournalFlowPath.ServeToBackroom(blank, content);
                JournalFlowPath.ServeToBackroom(written, content);
                JournalFlowPath.Accept(blank, Day1Command.EndNight());
                JournalFlowPath.Accept(written, Day1Command.SaveJournal("今日来客的记录。"));
                JournalFlowPath.Read(blank, content); JournalFlowPath.Read(written, content);
                CollectionAssert.AreEqual(JournalFlowPath.Scores(blank.Snapshot), JournalFlowPath.Scores(written.Snapshot));
                CollectionAssert.AreEqual(blank.Snapshot.readNarrativeNodes, written.Snapshot.readNarrativeNodes);
                if (day == 4) break;
                JournalFlowPath.Accept(blank, Day1Command.CommitDayAndAdvance());
                JournalFlowPath.Accept(written, Day1Command.CommitDayAndAdvance());
                content = JournalFlowPath.Content(day + 1);
                blank = new Day1Flow(content, catalog, blank.Snapshot);
                written = new Day1Flow(content, catalog, written.Snapshot);
            }
            JournalFlowPath.Accept(blank, Day1Command.BeginFinale());
            JournalFlowPath.Accept(written, Day1Command.BeginFinale());
            JournalFlowPath.Read(blank, content); JournalFlowPath.Read(written, content);
            Assert.That(blank.Snapshot.Phase, Is.EqualTo(Day1Phase.CampaignComplete));
            Assert.That(blank.Snapshot.tomoriOutcome, Is.EqualTo(written.Snapshot.tomoriOutcome));
            Assert.That(blank.Snapshot.endingChoice, Is.EqualTo(written.Snapshot.endingChoice));
        }

        [Test]
        public void SummaryQuotesOnlyLinesActuallyReadAndLegacySaveStillRejectsEmpty()
        {
            var content = JournalFlowPath.Content(1); var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
            JournalFlowPath.ServeToBackroom(flow, content, selection: new TeaSelection("longjing", "mint", 80, 60));
            Assert.That(flow.Snapshot.Grade, Is.EqualTo("C"));
            Assert.That(flow.Dispatch(Day1Command.SaveJournal("")).Accepted, Is.False);
            var state = flow.Snapshot;
            var summary = Day1JournalState.BuildSummary(content, state);
            var readTexts = content.narrative.sequences.SelectMany(sequence => sequence.nodes)
                .Where(node => state.readNarrativeNodes.Contains(node.id)).Select(node => node.text).ToArray();
            foreach (var sequence in content.narrative.sequences)
            foreach (var node in sequence.nodes.Where(node => node.kind == "line" && node.text.Length > 30 &&
                !state.readNarrativeNodes.Contains(node.id) && !readTexts.Contains(node.text)))
                Assert.That(summary, Does.Not.Contain(node.text), node.id);
            JournalFlowPath.Accept(flow, Day1Command.EndNight());
            Assert.That(flow.Snapshot.JournalText, Is.Empty);
        }
    }
}
