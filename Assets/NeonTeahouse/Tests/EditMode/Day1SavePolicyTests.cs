// D4: which player actions the Day 1 prototype persists.
//
// The web prototype writes a save at every milestone - reading the opening
// sequence out, recording the observation, opening and resolving the
// conversation, entering the workshop, brewing, sending the customer off,
// entering the backroom and signing the journal - while clicking "继续" inside a
// dialogue sequence deliberately does not write (main_extended.js:431, 560, 587,
// 640, 647, 725, 740, 923, 960, 979, 1103). Unity only wrote on Feedback,
// Backroom and SliceComplete, so anything that happened before the tea was
// brewed was lost on quit. These tests pin the milestone rule the bootstrap
// now applies.
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class Day1SavePolicyTests
    {
        [Test]
        public void ReadingTheOpeningSequenceOutIsSaved()
        {
            var flow = Day1Fixtures.CreateFlow();

            var before = flow.Snapshot;
            Day1Fixtures.AdvanceOpening(flow);

            Assert.That(Day1SavePolicy.ShouldPersist(before, flow.Snapshot), Is.True);
        }

        [Test]
        public void RecordingTheObservationIsSaved()
        {
            var flow = Day1Fixtures.CreateReadyFlow();

            var before = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);

            Assert.That(Day1SavePolicy.ShouldPersist(before, flow.Snapshot), Is.True);
        }

        [Test]
        public void OpeningTheConversationIsSaved()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            flow.Dispatch(Day1Command.Observe());
            flow.Dispatch(Day1Command.ReturnToReady());

            var before = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);

            Assert.That(Day1SavePolicy.ShouldPersist(before, flow.Snapshot), Is.True);
        }

        [Test]
        public void ResolvingTheConversationIsSavedEvenThoughItReturnsToReady()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            flow.Dispatch(Day1Command.Observe());
            flow.Dispatch(Day1Command.ReturnToReady());
            flow.Dispatch(Day1Command.OpenConversation());
            Day1Fixtures.AdvanceConversationPreview(flow);

            var before = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted, Is.True);
            Assert.That(before.Phase, Is.EqualTo(Day1Phase.Conversation));
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));

            Assert.That(Day1SavePolicy.ShouldPersist(before, flow.Snapshot), Is.True);
        }

        [Test]
        public void EnteringTheWorkshopAndBrewingAreSaved()
        {
            var flow = BuildReadyToBrewFlow();

            var beforeEntering = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            Assert.That(
                Day1SavePolicy.ShouldPersist(beforeEntering, flow.Snapshot),
                Is.True,
                "entering the workshop is a milestone on the web too.");

            var beforeBrewing = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.Brew(
                new TeaSelection("white", "osmanthus", 80, 45))).Accepted, Is.True);

            Assert.That(Day1SavePolicy.ShouldPersist(beforeBrewing, flow.Snapshot), Is.True);
        }

        [Test]
        public void SigningTheJournalIsSaved()
        {
            var flow = Day1Fixtures.CreateCompleteDay();
            var freshBackroom = flow.Snapshot.Clone();
            freshBackroom.phase = Day1Phase.Backroom;
            freshBackroom.journalSaved = false;
            freshBackroom.journalText = null;

            Assert.That(
                Day1SavePolicy.ShouldPersist(freshBackroom, flow.Snapshot),
                Is.True);
        }

        [Test]
        public void AFlippedOneShotFlagIsSavedEvenWithNoPhaseChange()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            var before = flow.Snapshot;
            var after = before.Clone();
            after.conversationResolved = true;

            Assert.That(after.Phase, Is.EqualTo(before.Phase));
            Assert.That(Day1SavePolicy.ShouldPersist(before, after), Is.True);
        }

        [Test]
        public void AdvancingOneOpeningLineIsNotSaved()
        {
            var flow = Day1Fixtures.CreateFlow();

            var before = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.AdvanceOpening()).Accepted, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));

            Assert.That(
                Day1SavePolicy.ShouldPersist(before, flow.Snapshot),
                Is.False,
                "the web does not write while a dialogue sequence is still running.");
        }

        [Test]
        public void AdvancingTheConversationPreviewIsNotSaved()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            flow.Dispatch(Day1Command.OpenConversation());

            var before = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.AdvanceConversation()).Accepted, Is.True);

            Assert.That(Day1SavePolicy.ShouldPersist(before, flow.Snapshot), Is.False);
        }

        [Test]
        public void AdvancingTheDepartureLinesInsideTheSequenceIsNotSaved()
        {
            var flow = Day1Fixtures.CreateCompleteDay();
            var midDeparture = flow.Snapshot.Clone();
            midDeparture.phase = Day1Phase.Departure;
            midDeparture.departureLineIndex = 0;
            var oneLineLater = midDeparture.Clone();
            oneLineLater.departureLineIndex = 1;

            Assert.That(
                Day1SavePolicy.ShouldPersist(midDeparture, oneLineLater),
                Is.False);
        }

        [Test]
        public void AnUnchangedSnapshotIsNotSaved()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            var before = flow.Snapshot;

            Assert.That(
                Day1SavePolicy.ShouldPersist(before, flow.Snapshot),
                Is.False,
                "a rejected command must not touch the disk.");
        }

        private static Day1Flow BuildReadyToBrewFlow()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            flow.Dispatch(Day1Command.Observe());
            flow.Dispatch(Day1Command.ReturnToReady());
            flow.Dispatch(Day1Command.OpenConversation());
            Day1Fixtures.AdvanceConversationPreview(flow);
            flow.Dispatch(Day1Command.Choose("preserve_variants"));
            return flow;
        }
    }
}
