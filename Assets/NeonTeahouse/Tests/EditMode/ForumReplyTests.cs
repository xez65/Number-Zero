using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class ForumReplyTests
    {
        private StreetForumContent forum;
        private string directory;
        [SetUp] public void Setup()
        {
            forum = StreetForumContent.Parse(File.ReadAllText("Assets/NeonTeahouse/Data/street-forum.json"));
            directory = Path.Combine(Path.GetTempPath(), "neon-forum-replies-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }
        [TearDown] public void Cleanup() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        private Day1Content Content => Day1ContentLoader.Load(TestFiles.Read(Day1Fixtures.CanonicalContentPath));

        [Test]
        public void PostingChangesOnlyForumRepliesAndPreservesPlainChineseAndNewlines()
        {
            var flow = Day1Fixtures.CreateBackroomFlow();
            var before = JsonUtility.ToJson(flow.Snapshot);
            Assert.That(flow.PostForumReply(forum, "gate-shift", "  希望你今晚能回家。\r\n<b>这是原文</b>  ").Accepted, Is.True);
            var after = flow.Snapshot;
            Assert.That(after.forumReplies.Single().body, Is.EqualTo("希望你今晚能回家。\n<b>这是原文</b>"));
            Assert.That(after.forumReplies.Single().day, Is.EqualTo(1));
            after.forumReplies.Clear();
            Assert.That(JsonUtility.ToJson(after), Is.EqualTo(before));
        }

        [TestCase(null)] [TestCase("")] [TestCase(" \n\t ")]
        public void EmptyReplyDoesNotChangeState(string body)
        {
            var flow = Day1Fixtures.CreateBackroomFlow();
            var before = JsonUtility.ToJson(flow.Snapshot);
            Assert.That(flow.PostForumReply(forum, "gate-shift", body).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }

        [Test]
        public void LongUnknownFutureAndWrongPhaseRepliesAreRejected()
        {
            var flow = Day1Fixtures.CreateBackroomFlow();
            Assert.That(flow.PostForumReply(forum, "gate-shift", new string('茶', 301)).Accepted, Is.False);
            Assert.That(flow.PostForumReply(forum, "missing", "你好").Accepted, Is.False);
            Assert.That(flow.PostForumReply(forum, "clinic-consent", "你好").Accepted, Is.False);
            Assert.That(Day1Fixtures.CreateReadyFlow().PostForumReply(forum, "gate-shift", "你好").Accepted, Is.False);
            Assert.That(flow.Snapshot.forumReplies, Is.Empty);
        }

        [Test]
        public void RepeatedSendDoesNotCreateADuplicateFloor()
        {
            var flow = Day1Fixtures.CreateBackroomFlow();
            Assert.That(flow.PostForumReply(forum, "gate-shift", "晚上好").Accepted, Is.True);
            Assert.That(flow.PostForumReply(forum, "gate-shift", " 晚上好 ").Accepted, Is.False);
            Assert.That(flow.Snapshot.forumReplies.Count, Is.EqualTo(1));
        }

        [Test]
        public void SnapshotAndRestoredFlowOwnTheirReplyRecords()
        {
            var flow = Day1Fixtures.CreateBackroomFlow();
            flow.PostForumReply(forum, "gate-shift", "一条留言");
            var snapshot = flow.Snapshot;
            var restored = new Day1Flow(Content, Day1Fixtures.CreateCatalog(), snapshot);
            snapshot.forumReplies[0].body = "被外部修改";
            Assert.That(flow.Snapshot.forumReplies[0].body, Is.EqualTo("一条留言"));
            Assert.That(restored.Snapshot.forumReplies[0].body, Is.EqualTo("一条留言"));
        }

        [Test]
        public void ExplicitSendPersistsWithAutosaveDisabledAndSurvivesARealStoreReload()
        {
            var flow = Day1Fixtures.CreateBackroomFlow();
            flow.Dispatch(Day1Command.UpdateSettings(false, true, .5f));
            var store = new JsonDay1SaveStore(Path.Combine(directory, "save.json"), Content.saveSchemaVersion);
            var result = ForumReplySubmission.Submit(flow, Content, Day1Fixtures.CreateCatalog(), forum, store, "gate-shift", "这是要保存的中文留言。", out var committed);
            Assert.That(result.Accepted, Is.True);
            Assert.That(flow.Snapshot.forumReplies, Is.Empty, "Publishing the candidate is the caller's responsibility.");
            Assert.That(committed.Snapshot.Settings.AutoSave, Is.False);
            Assert.That(store.TryLoad(out var loaded, out var error), Is.True, error);
            var reopened = new Day1Flow(Content, Day1Fixtures.CreateCatalog(), loaded);
            Assert.That(reopened.Snapshot.forumReplies.Single().body, Is.EqualTo("这是要保存的中文留言。"));
        }

        [Test]
        public void SaveFailureLeavesCurrentStateIntactAndRetryCreatesExactlyOneReply()
        {
            var flow = Day1Fixtures.CreateBackroomFlow();
            var before = JsonUtility.ToJson(flow.Snapshot);
            var badStore = new JsonDay1SaveStore(Path.Combine(directory, "absent-directory/save.json"), Content.saveSchemaVersion);
            var result = ForumReplySubmission.Submit(flow, Content, Day1Fixtures.CreateCatalog(), forum, badStore, "gate-shift", "失败后重试", out var failed);
            Assert.That(result.Accepted, Is.False);
            Assert.That(failed, Is.Null);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
            var store = new JsonDay1SaveStore(Path.Combine(directory, "save.json"), Content.saveSchemaVersion);
            Assert.That(ForumReplySubmission.Submit(flow, Content, Day1Fixtures.CreateCatalog(), forum, store, "gate-shift", "失败后重试", out var success).Accepted, Is.True);
            Assert.That(success.Snapshot.forumReplies.Count, Is.EqualTo(1));
        }

        [Test]
        public void OlderSaveWithoutForumBlockStillRestoresAndFreshGameHasNoReplies()
        {
            var state = Day1Fixtures.CreateBackroomFlow().Snapshot;
            var json = JsonUtility.ToJson(state);
            json = json.Substring(0, json.IndexOf(",\"forumReplies\"", StringComparison.Ordinal)) + "}";
            var restored = new Day1Flow(Content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(json));
            Assert.That(restored.Snapshot.forumReplies, Is.Empty);
            Assert.That(new Day1Flow(Content, Day1Fixtures.CreateCatalog()).Snapshot.forumReplies, Is.Empty);
        }

        [Test]
        public void EarlierReplySurvivesTheFollowingNightWithoutChangingItsDay()
        {
            var flow = Day1Fixtures.CreateBackroomFlow(); flow.PostForumReply(forum, "gate-shift", "第一夜的留言");
            var next = new Day1Snapshot { schema = Content.saveSchemaVersion, day = 2,
                completedNights = Day1Fixtures.CompletedNightsBefore(2), forumReplies = flow.Snapshot.forumReplies };
            var day2 = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
            var restored = new Day1Flow(day2, Day1Fixtures.CreateCatalog(), next);
            Assert.That(restored.Snapshot.forumReplies.Single().day, Is.EqualTo(1));
        }

        [Test]
        public void CorruptFutureOrDuplicateReplyRecordsAreRefusedAtRestore()
        {
            var state = Day1Fixtures.CreateBackroomFlow().Snapshot;
            state.forumReplies.Add(new PlayerForumReply { id = "one", threadId = "gate-shift", body = "未来", day = 2 });
            Assert.Throws<ContentValidationException>(() => new Day1Flow(Content, Day1Fixtures.CreateCatalog(), state));
            state.forumReplies[0].day = 1;
            state.forumReplies.Add(state.forumReplies[0].Clone());
            Assert.Throws<ContentValidationException>(() => new Day1Flow(Content, Day1Fixtures.CreateCatalog(), state));
        }

        [Test]
        public void RealNarrativeBackroomSaveReloadsAnEmptySerializedCursorAndTheReply()
        {
            var content = Content;
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
            var state = Day1Fixtures.CreateBackroomFlow().Snapshot;
            state.narrativeRevision = content.narrative.revision;
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), state);
            Assert.That(flow.PostForumReply(forum, "gate-shift", "重新打开以后还在。").Accepted, Is.True);
            var store = new JsonDay1SaveStore(Path.Combine(directory, "narrative-save.json"), content.saveSchemaVersion);
            store.Save(flow.Snapshot);
            Assert.That(store.TryLoad(out var loaded, out var error), Is.True, error);
            var restored = new Day1Flow(content, Day1Fixtures.CreateCatalog(), loaded);
            Assert.That(restored.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
            Assert.That(restored.Snapshot.narrativeCursor, Is.Null);
            Assert.That(restored.Snapshot.forumReplies.Single().body, Is.EqualTo("重新打开以后还在。"));
        }

        [Test]
        public void MeaningfulStaleNarrativeCursorStillFailsOutsidePlayback()
        {
            var content = Content;
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
            var state = Day1Fixtures.CreateBackroomFlow().Snapshot;
            state.narrativeRevision = content.narrative.revision;
            state.narrativeCursor = new NarrativeCursor { sequenceId = "day1.before-journal", nodeId = "stale", returnPhase = Day1Phase.Backroom };
            Assert.Throws<ContentValidationException>(() => new Day1Flow(content, Day1Fixtures.CreateCatalog(), state));
        }

        [Test]
        public void OneThreadHasABoundedNumberOfSavedReplies()
        {
            var flow = Day1Fixtures.CreateBackroomFlow();
            for (var i = 0; i < PlayerForumReply.MaximumPerThread; i++)
                Assert.That(flow.PostForumReply(forum, "gate-shift", "第" + i + "条").Accepted, Is.True);
            Assert.That(flow.PostForumReply(forum, "gate-shift", "超过上限").Accepted, Is.False);
        }
    }
}
