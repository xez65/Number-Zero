// Task / matrix row D6: what happens to a save file that exists but is refused.
//
// The web prototype throws such a save away - loadGame() calls removeStoredSave()
// both when the stored JSON fails isCompatibleSave() and when JSON.parse throws
// (main_extended.js:304 and :308). Since Stage 4 batch 1 this Unity build writes a
// clean opening snapshot during boot, so "throw away" became "overwrite with no
// trace at all", which is strictly worse for the player than the web behaviour.
//
// The approved repair keeps the rejected bytes instead of deleting them, and makes
// the fallback visible through the Stage 3 notice bar. Both are deliberately
// stronger than the web and are registered as Unity-only in the parity matrix.
using System;
using System.IO;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class Day1BadSaveTests
    {
        private static readonly int SaveSchema = Day1Fixtures.CanonicalSaveSchemaVersion;

        private string tempDirectory;
        private string savePath;

        [SetUp]
        public void SetUp()
        {
            tempDirectory = Path.Combine(
                Path.GetTempPath(),
                "neon-teahouse-badsave-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            savePath = Path.Combine(tempDirectory, "neon-teahouse-day1-save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, true);
            }
        }

        /// <summary>
        /// A save the loader refused must leave the slot carrying a copy of its own
        /// exact bytes, so the failure stays checkable after the new day begins.
        /// </summary>
        [Test]
        public void QuarantineRejectedSave_KeepsTheRejectedBytesVerbatim()
        {
            var store = new JsonDay1SaveStore(savePath, SaveSchema);
            var rejected = RejectedByVersion(store);
            var originalBytes = File.ReadAllBytes(savePath);

            var disposition = store.QuarantineRejectedSave(out var badCopyPath, out var error);

            Assert.That(disposition, Is.EqualTo(BadSaveDisposition.Preserved), error);
            Assert.That(error, Is.Null.Or.Empty);
            Assert.That(badCopyPath, Is.EqualTo(savePath.Replace(
                "neon-teahouse-day1-save.json", "neon-teahouse-day1-save.bad.json")));
            Assert.That(badCopyPath, Is.EqualTo(store.BadCopyPath));
            Assert.That(File.ReadAllBytes(badCopyPath), Is.EqualTo(originalBytes),
                "the copy has to hold the rejected bytes, not a re-serialisation.");
            Assert.That(File.Exists(savePath), Is.False,
                "the slot must be free again, or the opening write would land " +
                "on top of the file that was just promised to the player.");
        }

        /// <summary>
        /// One bad copy, always the newest. Keeping every failed boot would turn the
        /// save directory into an unbounded log; the web has no equivalent because it
        /// deletes. Overwriting the previous copy is what keeps "可复核" bounded.
        /// </summary>
        [Test]
        public void QuarantineRejectedSave_ReplacesThePreviousCopyWithoutAccumulating()
        {
            var store = new JsonDay1SaveStore(savePath, SaveSchema);
            File.WriteAllText(store.BadCopyPath, "an earlier bad copy");
            RejectedByVersion(store);
            var newestBytes = File.ReadAllBytes(savePath);

            var disposition = store.QuarantineRejectedSave(out var badCopyPath, out _);

            Assert.That(disposition, Is.EqualTo(BadSaveDisposition.Preserved));
            Assert.That(File.ReadAllBytes(badCopyPath), Is.EqualTo(newestBytes));
            Assert.That(Directory.GetFiles(tempDirectory), Has.Length.EqualTo(1),
                "exactly one file may remain: the bad copy.");
        }

        /// <summary>
        /// The first boot has nothing to preserve. It must not announce a lost save
        /// and must not strand a ".bad" file the player would read as corruption.
        /// </summary>
        [Test]
        public void QuarantineRejectedSave_DoesNothingWhenNoSaveExists()
        {
            var store = new JsonDay1SaveStore(savePath, SaveSchema);

            var disposition = store.QuarantineRejectedSave(out var badCopyPath, out var error);

            Assert.That(disposition, Is.EqualTo(BadSaveDisposition.NothingToQuarantine));
            Assert.That(badCopyPath, Is.Null.Or.Empty);
            Assert.That(error, Is.Null.Or.Empty);
            Assert.That(Directory.GetFiles(tempDirectory), Has.Length.EqualTo(0));
        }

        /// <summary>
        /// Every way Day1SaveStoreTests can make TryLoad say no has to reach the same
        /// quarantine branch, not only the version mismatch this stage happened to
        /// expose. File-not-found is deliberately absent from the list.
        /// </summary>
        [Test]
        public void EveryRejectedSaveIsQuarantined_NotOnlyTheVersionMismatch()
        {
            var store = new JsonDay1SaveStore(savePath, SaveSchema);

            Assert.That(
                RejectsThenQuarantines(store, "{ this is not valid json"),
                Is.EqualTo(BadSaveDisposition.Preserved),
                "unparseable JSON");
            Assert.That(
                RejectsThenQuarantines(store, snapshot => snapshot.schema = SaveSchema + 900),
                Is.EqualTo(BadSaveDisposition.Preserved),
                "version the content does not declare");
            Assert.That(
                RejectsThenQuarantines(store, snapshot => snapshot.phase = (Day1Phase)999),
                Is.EqualTo(BadSaveDisposition.Preserved),
                "phase outside the enum");
            Assert.That(
                RejectsThenQuarantines(store, snapshot => snapshot.trust = 101),
                Is.EqualTo(BadSaveDisposition.Preserved),
                "stat outside 0..100");
            Assert.That(
                RejectsThenQuarantines(store, snapshot =>
                {
                    snapshot.brewed = true;
                    snapshot.conversationResolved = false;
                }),
                Is.EqualTo(BadSaveDisposition.Preserved),
                "one-shot flags that contradict each other");

            Assert.That(Directory.GetFiles(tempDirectory), Has.Length.EqualTo(1),
                "five rejections, one bad copy: each rewrite replaces the last.");
        }

        /// <summary>
        /// If the rename itself fails, the rejected bytes are still sitting in the
        /// slot. Reporting that as "preserved" would be a lie, so the disposition has
        /// to say the copy was not made and leave the file where it is.
        /// </summary>
        [Test]
        public void QuarantineRejectedSave_ReportsFailureAndLeavesTheRejectedBytesInPlace()
        {
            var store = new FailingMoveStore(savePath);
            RejectedByVersion(new JsonDay1SaveStore(savePath, SaveSchema));
            var originalBytes = File.ReadAllBytes(savePath);

            var disposition = store.QuarantineRejectedSave(out var badCopyPath, out var error);

            Assert.That(disposition, Is.EqualTo(BadSaveDisposition.PreservationFailed));
            Assert.That(badCopyPath, Is.Null.Or.Empty);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
            Assert.That(File.ReadAllBytes(savePath), Is.EqualTo(originalBytes),
                "a failed quarantine must not touch the bytes it could not move.");
            Assert.That(File.Exists(store.BadCopyPath), Is.False,
                "a failed rename must not leave a half-written copy either.");
        }

        [Test]
        public void BadCopyPath_SitsBesideTheSlotWithBadInsertedBeforeTheExtension()
        {
            var store = new JsonDay1SaveStore(savePath, SaveSchema);

            Assert.That(
                Path.GetFileName(store.BadCopyPath),
                Is.EqualTo("neon-teahouse-day1-save.bad.json"));
            Assert.That(Path.GetDirectoryName(store.BadCopyPath), Is.EqualTo(tempDirectory));
        }

        /// <summary>
        /// The opening write is what would overwrite the slot. It may only run when
        /// the rejected bytes are safely out of the way - on a first boot (nothing to
        /// lose) and after a successful quarantine, never after a failed one.
        /// </summary>
        [Test]
        public void TheOpeningWriteRunsExceptWhenTheCopyFailed()
        {
            Assert.That(
                Day1BadSavePolicy.ShouldWriteOpeningSave(
                    BadSaveDisposition.NothingToQuarantine),
                Is.True,
                "a first boot still has to leave a trace on disk (D4).");
            Assert.That(
                Day1BadSavePolicy.ShouldWriteOpeningSave(BadSaveDisposition.Preserved),
                Is.True,
                "the bad bytes are kept elsewhere, so the slot is free to reuse.");
            Assert.That(
                Day1BadSavePolicy.ShouldWriteOpeningSave(
                    BadSaveDisposition.PreservationFailed),
                Is.False,
                "writing now would destroy the save the player was promised.");
        }

        /// <summary>
        /// Only a save that really was kept gets announced; the text is the one the
        /// player sees, so it is pinned here and re-pinned in PlayMode.
        /// </summary>
        [Test]
        public void OnlyAKeptCopyIsAnnouncedToThePlayer()
        {
            Assert.That(
                Day1BadSavePolicy.NoticeFor(BadSaveDisposition.Preserved),
                Is.EqualTo("本地存档无法读取，已保留副本并开始新的一天。"));
            Assert.That(
                Day1BadSavePolicy.NoticeFor(BadSaveDisposition.NothingToQuarantine),
                Is.Null,
                "a first boot must not show a corruption notice.");
            Assert.That(
                Day1BadSavePolicy.NoticeFor(BadSaveDisposition.PreservationFailed),
                Is.Null,
                "the copy was not made, so the notice must not claim it was.");
        }

        private Day1Snapshot RejectedByVersion(JsonDay1SaveStore store)
        {
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();
            snapshot.schema = SaveSchema + 900;
            store.Save(snapshot);
            Assert.That(store.TryLoad(out _, out _), Is.False,
                "precondition: the file must be one the loader refuses.");
            return snapshot;
        }

        private BadSaveDisposition RejectsThenQuarantines(
            JsonDay1SaveStore store,
            Action<Day1Snapshot> corrupt)
        {
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();
            corrupt(snapshot);
            store.Save(snapshot);
            Assert.That(store.TryLoad(out _, out _), Is.False,
                "precondition: this snapshot must be refused by the loader.");
            return store.QuarantineRejectedSave(out _, out _);
        }

        private BadSaveDisposition RejectsThenQuarantines(
            JsonDay1SaveStore store,
            string rawText)
        {
            File.WriteAllText(savePath, rawText);
            Assert.That(store.TryLoad(out _, out _), Is.False);
            return store.QuarantineRejectedSave(out _, out _);
        }

        private sealed class FailingMoveStore : JsonDay1SaveStore
        {
            public FailingMoveStore(string path)
                : base(path, SaveSchema)
            {
            }

            protected override void MoveToBadCopy(string sourcePath, string badCopyPath)
            {
                throw new IOException("simulated quarantine failure");
            }
        }
    }
}
