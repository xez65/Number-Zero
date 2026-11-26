using System;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class JournalMigrationTests
    {
        private static Day1Snapshot Legacy(Day1Snapshot state)
        {
            var json = JObject.Parse(JsonUtility.ToJson(state));
            foreach (var field in new[] { "journalFlowVersion", "campaignId", "nightClosure", "nightSummary" }) json.Remove(field);
            return JsonUtility.FromJson<Day1Snapshot>(json.ToString());
        }

        [TestCase("before")]
        [TestCase("backroom")]
        [TestCase("after")]
        [TestCase("complete")]
        public void LegacyMigrationRetainsCursorAndDoesNotSkipRequiredClosure(string position)
        {
            var content = JournalFlowPath.Content(1); var catalog = Day1Fixtures.CreateCatalog();
            var flow = new Day1Flow(content, catalog);
            JournalFlowPath.ServeToBackroom(flow, content, position != "before");
            if (position == "after" || position == "complete")
                JournalFlowPath.Accept(flow, Day1Command.SaveJournal("旧版记下的文字。"));
            if (position == "complete") JournalFlowPath.Read(flow, content);
            var legacy = Legacy(flow.Snapshot);
            var migrated = new Day1Flow(content, catalog, legacy);
            var state = migrated.Snapshot;
            Assert.That(state.Phase, Is.EqualTo(legacy.Phase));
            if (legacy.Phase == Day1Phase.Narrative)
            {
                Assert.That(state.narrativeCursor?.sequenceId, Is.EqualTo(legacy.narrativeCursor?.sequenceId));
                Assert.That(state.narrativeCursor?.nodeId, Is.EqualTo(legacy.narrativeCursor?.nodeId));
            }
            else
            {
                // JsonUtility materializes a null inline cursor as empty fields. Restore
                // normalizes that inactive cursor; it must not introduce a story position.
                Assert.That(string.IsNullOrEmpty(state.narrativeCursor?.nodeId), Is.True);
                Assert.That(string.IsNullOrEmpty(state.narrativeCursor?.sequenceId), Is.True);
            }
            Assert.That(state.JournalText, Is.EqualTo(legacy.JournalText));
            Assert.That(state.NightClosed, Is.EqualTo(position == "complete"));
            CollectionAssert.AreEqual(JournalFlowPath.Scores(legacy), JournalFlowPath.Scores(state));
            var repeated = new Day1Flow(content, catalog, state).Snapshot;
            Assert.That(JsonUtility.ToJson(repeated), Is.EqualTo(JsonUtility.ToJson(state)), "Migration must be idempotent.");
            if (position == "after")
            {
                Assert.That(state.JournalSaved, Is.True);
                Assert.That(migrated.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted, Is.False);
                JournalFlowPath.Read(migrated, content);
                Assert.That(migrated.Snapshot.NightClosed, Is.True);
                CollectionAssert.AreEqual(JournalFlowPath.Scores(legacy), JournalFlowPath.Scores(migrated.Snapshot));
            }
        }

        [Test]
        public void StartedLegacyFinaleRetainsItsSequenceChoiceAndVersion()
        {
            var content = JournalFlowPath.Content(1); var catalog = Day1Fixtures.CreateCatalog();
            var flow = new Day1Flow(content, catalog);
            for (var day = 1; day <= 4; day++)
            {
                JournalFlowPath.ServeToBackroom(flow, content);
                JournalFlowPath.Accept(flow, Day1Command.SaveJournal("旧手账")); JournalFlowPath.Read(flow, content);
                if (day == 4) break;
                JournalFlowPath.Accept(flow, Day1Command.CommitDayAndAdvance());
                content = JournalFlowPath.Content(day + 1);
                flow = new Day1Flow(content, catalog, flow.Snapshot);
            }
            var oldChoice = Legacy(flow.Snapshot); oldChoice.finaleFlowVersion = 0; oldChoice.phase = Day1Phase.FinalChoice;
            flow = new Day1Flow(content, catalog, oldChoice);
            JournalFlowPath.Accept(flow, Day1Command.ChooseEnding("keep-light"));
            var started = Legacy(flow.Snapshot);
            var restored = new Day1Flow(content, catalog, started).Snapshot;
            Assert.That(restored.finaleFlowVersion, Is.EqualTo(0));
            Assert.That(restored.narrativeCursor.sequenceId, Is.EqualTo(started.narrativeCursor.sequenceId));
            Assert.That(restored.narrativeCursor.nodeId, Is.EqualTo(started.narrativeCursor.nodeId));
            Assert.That(restored.endingChoice, Is.EqualTo(started.endingChoice));
            Assert.That(restored.tomoriOutcome, Is.EqualTo(started.tomoriOutcome));
            Assert.That(restored.NightClosed, Is.True);
            CollectionAssert.AreEqual(JournalFlowPath.Scores(started), JournalFlowPath.Scores(restored));
        }

        [Test]
        public void InvalidOldCompleteSnapshotIsStillRejected()
        {
            var content = JournalFlowPath.Content(1); var catalog = Day1Fixtures.CreateCatalog();
            var flow = new Day1Flow(content, catalog); JournalFlowPath.ServeToBackroom(flow, content);
            JournalFlowPath.Accept(flow, Day1Command.SaveJournal("旧稿")); JournalFlowPath.Read(flow, content);
            var legacy = Legacy(flow.Snapshot); legacy.journalText = "";
            Assert.Throws<ContentValidationException>(() => new Day1Flow(content, catalog, legacy));
        }

        [Test]
        public void ClaimedCompletionCannotReplaceAnActiveAfterJournalCursor()
        {
            var content = JournalFlowPath.Content(1); var catalog = Day1Fixtures.CreateCatalog();
            var flow = new Day1Flow(content, catalog); JournalFlowPath.ServeToBackroom(flow, content);
            JournalFlowPath.Accept(flow, Day1Command.EndNight());
            var corrupt = flow.Snapshot; corrupt.nightClosure = NightClosureState.Complete;
            Assert.Throws<ContentValidationException>(() => new Day1Flow(content, catalog, corrupt));
        }

        [Test]
        public void OldAutosaveOffDraftSurvivesRestartWithoutRewritingProgress()
        {
            var directory = Path.Combine(Path.GetTempPath(), "NeonJournalMigration-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var content = JournalFlowPath.Content(1); var catalog = Day1Fixtures.CreateCatalog();
                var flow = new Day1Flow(content, catalog); JournalFlowPath.ServeToBackroom(flow, content);
                var legacy = Legacy(flow.Snapshot); legacy.settings.autosave = false;
                var path = Path.Combine(directory, "progress.json"); File.WriteAllText(path, JsonUtility.ToJson(legacy));
                var original = File.ReadAllBytes(path); var progress = new JsonDay1SaveStore(path, content.saveSchemaVersion);
                Assert.That(progress.TryLoad(out var raw, out var error), Is.True, error);
                var first = new Day1Flow(content, catalog, raw);
                var drafts = new JournalDraftSession(new JsonJournalDraftStore(directory)); drafts.SetAutoSave(false);
                drafts.Bind(new JournalDraftKey("main", first.Snapshot.CampaignId, first.Snapshot.Day));
                drafts.Edit("还没想完，先把这句留下。 \n");
                Assert.That(drafts.TrySaveCurrent(out error), Is.True, error);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
                Assert.That(progress.TryLoad(out raw, out error), Is.True, error);
                var restarted = new Day1Flow(content, catalog, raw);
                Assert.That(restarted.Snapshot.CampaignId, Is.EqualTo(first.Snapshot.CampaignId));
                var reopened = new JournalDraftSession(new JsonJournalDraftStore(directory)); reopened.SetAutoSave(false);
                reopened.Bind(new JournalDraftKey("main", restarted.Snapshot.CampaignId, restarted.Snapshot.Day));
                Assert.That(reopened.Text, Is.EqualTo(drafts.Text));
                Assert.That(reopened.HasSavedCopy, Is.True);
                Assert.That(reopened.HasUnsavedChanges, Is.False);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
                progress.Save(restarted.Snapshot);
                Assert.That(progress.TryLoad(out raw, out error), Is.True, error);
                Assert.That(new Day1Flow(content, catalog, raw).Snapshot.CampaignId, Is.EqualTo(first.Snapshot.CampaignId));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }
    }
}
