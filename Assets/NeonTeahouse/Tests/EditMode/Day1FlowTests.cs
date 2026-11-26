using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class Day1FlowTests
    {
        [Test]
        public void ObservationCanOnlyApplyOnce()
        {
            var flow = Day1Fixtures.CreateReadyFlow();

            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Snapshot.Stress, Is.EqualTo(77));
            Assert.That(flow.Snapshot.Nostalgia, Is.EqualTo(66));
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.False);
        }

        [Test]
        public void CanonicalAPathEndsWithExpectedStats()
        {
            var flow = Day1Fixtures.CreateReadyFlow();

            flow.Dispatch(Day1Command.Observe());
            flow.Dispatch(Day1Command.ReturnToReady());
            flow.Dispatch(Day1Command.OpenConversation());
            Day1Fixtures.AdvanceConversationPreview(flow);
            flow.Dispatch(Day1Command.Choose("preserve_variants"));
            flow.Dispatch(Day1Command.OpenBrewing());
            flow.Dispatch(Day1Command.Brew(new TeaSelection("white", "osmanthus", 80, 45)));

            Assert.That(flow.Snapshot.Grade, Is.EqualTo("A"));
            Assert.That(flow.Snapshot.Trust, Is.EqualTo(44));
            Assert.That(flow.Snapshot.Stress, Is.EqualTo(54));
            Assert.That(flow.Snapshot.Nostalgia, Is.EqualTo(66));
            Assert.That(flow.Snapshot.MemoryProgress, Is.EqualTo(20));
            Assert.That(flow.Snapshot.Understanding, Is.EqualTo(4));
        }

        [Test]
        public void BrewingIsRejectedBeforeObservationOrConversation()
        {
            var beforeReady = Day1Fixtures.CreateReadyFlow();
            var readyJson = JsonUtility.ToJson(beforeReady.Snapshot);
            Assert.That(beforeReady.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(beforeReady.Snapshot), Is.EqualTo(readyJson));

            var afterConversation = Day1Fixtures.CreateReadyFlow();
            Assert.That(afterConversation.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(afterConversation);
            var conversationJson = JsonUtility.ToJson(afterConversation.Snapshot);
            Assert.That(afterConversation.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(afterConversation.Snapshot), Is.EqualTo(conversationJson));
        }

        [Test]
        public void EachChoiceWritesItsPreservationFlag()
        {
            var variants = BuildConversationFlow();
            Assert.That(
                variants.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            Assert.That(variants.Snapshot.PreservationFlag, Is.EqualTo("variants"));

            var witnesses = BuildConversationFlow();
            Assert.That(
                witnesses.Dispatch(Day1Command.Choose("ask_witnesses")).Accepted,
                Is.True);
            Assert.That(witnesses.Snapshot.PreservationFlag, Is.EqualTo("consent"));
        }

        [Test]
        public void ConversationCannotBeReopenedAfterTheResponseIsMade()
        {
            var flow = BuildConversationFlow();
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            var afterChoice = JsonUtility.ToJson(flow.Snapshot);

            var result = flow.Dispatch(Day1Command.OpenConversation());

            Assert.That(result.Accepted, Is.False);
            Assert.That(result.Message, Is.EqualTo("今天的回应已经作出。"));
            Assert.That(
                JsonUtility.ToJson(flow.Snapshot),
                Is.EqualTo(afterChoice),
                "the web talk() guard runs before anything else (main_extended.js:728-732), " +
                "so reopening must not reset the preview index or the phase");

            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
        }

        [Test]
        public void EmptyJournalIsRejectedAndSavedJournalBecomesReadOnly()
        {
            var flow = BuildBackroomFlow();

            var empty = flow.Dispatch(Day1Command.SaveJournal(""));
            Assert.That(empty.Accepted, Is.False);
            Assert.That(
                empty.Message,
                Is.EqualTo("手账内容不能为空。"),
                "Stage 3 shows this message on screen, so it must stay a real sentence");
            Assert.That(flow.Dispatch(Day1Command.SaveJournal("   ")).Accepted, Is.False);
            Assert.That(
                flow.Dispatch(Day1Command.SaveJournal("今天选择保留差异。")).Accepted,
                Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
            Assert.That(
                flow.Dispatch(Day1Command.SaveJournal("不能覆盖。")).Accepted,
                Is.False);
        }

        [Test]
        public void FullCanonicalPathEndsInSliceComplete()
        {
            var flow = Day1Fixtures.CreateCompleteDay();

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
            Assert.That(flow.Snapshot.JournalSaved, Is.True);
            Assert.That(flow.Snapshot.JournalText, Is.EqualTo("今天选择保留差异。"));
        }

        [Test]
        public void IllegalTransitionLeavesSnapshotUnchanged()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            var before = JsonUtility.ToJson(flow.Snapshot);

            Assert.That(flow.Dispatch(Day1Command.AdvanceDeparture()).Accepted, Is.False);

            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }

        [Test]
        public void RestoreConstructorAcceptsFeedbackSnapshotAndRejectsInvalidState()
        {
            var content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            var catalog = TeaCatalog.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/tea.json"));

            var restored = new Day1Flow(
                content,
                catalog,
                Day1Fixtures.CreateFeedbackSnapshot());
            Assert.That(restored.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(restored.Snapshot.Grade, Is.EqualTo("A"));

            var invalid = Day1Fixtures.CreateFeedbackSnapshot();
            invalid.observed = false;
            Assert.That(
                () => new Day1Flow(content, catalog, invalid),
                Throws.TypeOf<ContentValidationException>());
        }

        /// <summary>
        /// D3: the version a save carries is the number the content file declares,
        /// the same way state.saveSchemaVersion mirrors STORY.saveSchemaVersion on
        /// the web (main_extended.js:81, data/story.js:3). Until now the field was
        /// parsed and never read, so raising it in the content had no effect.
        /// </summary>
        [Test]
        public void ANewFlowStampsTheSaveSchemaTheContentDeclares()
        {
            var flow = Day1Fixtures.CreateFlow();

            Assert.That(
                flow.Snapshot.Schema,
                Is.EqualTo(Day1Fixtures.CanonicalSaveSchemaVersion));
        }

        [Test]
        public void RestoringAcceptsTheVersionTheContentDeclaresEvenAfterABump()
        {
            const int BumpedSchema = 7;
            var content = Day1Fixtures.CreateContentWithSaveSchemaVersion(BumpedSchema);
            var catalog = TeaCatalog.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/tea.json"));
            var saved = new Day1Flow(content, catalog).Snapshot;
            Assert.That(saved.Schema, Is.EqualTo(BumpedSchema));

            var restored = new Day1Flow(content, catalog, saved);
            Assert.That(restored.Snapshot.Schema, Is.EqualTo(BumpedSchema));

            var stale = saved.Clone();
            stale.schema = Day1Fixtures.CanonicalSaveSchemaVersion;
            Assert.That(
                () => new Day1Flow(content, catalog, stale),
                Throws.TypeOf<ContentValidationException>());
        }

        private static Day1Flow BuildConversationFlow()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            return flow;
        }

        private static Day1Flow BuildBackroomFlow()
        {
            var flow = BuildConversationFlow();
            Assert.That(flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.Brew(
                new TeaSelection("white", "osmanthus", 80, 45))).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.AdvanceDeparture()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.AdvanceDeparture()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenBackroom()).Accepted, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
            return flow;
        }
    }
}
