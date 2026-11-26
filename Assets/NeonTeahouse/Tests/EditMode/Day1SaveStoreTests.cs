// Task 5: versioned atomic save and restore contract tests.
using System;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class Day1SaveStoreTests
    {
        // The store no longer invents its own version number: the content file
        // declares it (Data/day1.json saveSchemaVersion) exactly like the web
        // prototype does in data/story.js:3.
        private static readonly int SaveSchema = Day1Fixtures.CanonicalSaveSchemaVersion;

        private string tempDirectory;

        [SetUp]
        public void SetUp()
        {
            tempDirectory = Path.Combine(
                Path.GetTempPath(),
                "neon-teahouse-save-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, true);
            }
        }

        [Test]
        public void RoundTripsFeedbackSnapshot()
        {
            var path = Path.Combine(tempDirectory, "day1-save.json");
            var store = new JsonDay1SaveStore(path, SaveSchema);
            var expected = Day1Fixtures.CreateFeedbackSnapshot();

            store.Save(expected);

            Assert.That(store.TryLoad(out var actual, out var error), Is.True, error);
            Assert.That(JsonUtility.ToJson(actual), Is.EqualTo(JsonUtility.ToJson(expected)));
            Assert.That(
                Directory.GetFiles(tempDirectory),
                Has.Length.EqualTo(1),
                "Save must leave only the target file, never a temporary file.");
        }

        [Test]
        public void TryLoadRejectsCorruptJson()
        {
            var path = Path.Combine(tempDirectory, "corrupt.json");
            File.WriteAllText(path, "{ this is not valid json");
            var store = new JsonDay1SaveStore(path, SaveSchema);

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void TryLoadRejectsWrongSchema()
        {
            var path = Path.Combine(tempDirectory, "wrong-schema.json");
            var json = JsonUtility.ToJson(Day1Fixtures.CreateFeedbackSnapshot())
                .Replace("\"schema\":" + SaveSchema, "\"schema\":" + (SaveSchema + 900));
            StringAssert.Contains("\"schema\":" + (SaveSchema + 900), json);
            File.WriteAllText(path, json);
            var store = new JsonDay1SaveStore(path, SaveSchema);

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            StringAssert.Contains("schema", error);
        }

        /// <summary>
        /// D3: the number that decides whether a save loads has to come from the
        /// content file, not from a constant in the store. Bumping the content
        /// declaration is what makes old saves incompatible, exactly as
        /// saved.saveSchemaVersion !== STORY.saveSchemaVersion does on the web
        /// (main_extended.js:205).
        /// </summary>
        [Test]
        public void TryLoad_AcceptsOnlyTheVersionTheContentDeclares()
        {
            const int bumpedSchema = 7;
            var path = Path.Combine(tempDirectory, "declared-schema.json");
            var saved = Day1ContentBackedFlow(bumpedSchema).Snapshot;
            Assert.That(saved.Schema, Is.EqualTo(bumpedSchema));

            new JsonDay1SaveStore(path, bumpedSchema).Save(saved);

            Assert.That(
                new JsonDay1SaveStore(path, bumpedSchema).TryLoad(out _, out var acceptedError),
                Is.True,
                acceptedError);
            Assert.That(
                new JsonDay1SaveStore(path, SaveSchema).TryLoad(out _, out var staleError),
                Is.False,
                "a save stamped by a newer content declaration must not load under the old one");
            StringAssert.Contains("schema", staleError);
        }

        private static Day1Flow Day1ContentBackedFlow(int saveSchemaVersion)
        {
            return new Day1Flow(
                Day1Fixtures.CreateContentWithSaveSchemaVersion(saveSchemaVersion),
                TeaCatalog.Load(TestFiles.Read("Assets/NeonTeahouse/Data/tea.json")));
        }

        [Test]
        public void TryLoadRejectsUndefinedPhase()
        {
            var path = Path.Combine(tempDirectory, "undefined-phase.json");
            var store = new JsonDay1SaveStore(path, SaveSchema);
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();
            snapshot.phase = (Day1Phase)999;

            store.Save(snapshot);

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void TryLoadRejectsOutOfRangeStats()
        {
            var path = Path.Combine(tempDirectory, "out-of-range.json");
            var store = new JsonDay1SaveStore(path, SaveSchema);
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();
            snapshot.trust = 101;

            store.Save(snapshot);

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void TryLoadRejectsIncompatibleOneShots()
        {
            var path = Path.Combine(tempDirectory, "incompatible.json");
            var store = new JsonDay1SaveStore(path, SaveSchema);
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();
            snapshot.brewed = true;
            snapshot.conversationResolved = false;

            store.Save(snapshot);

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void SaveFailureLeavesNoPartialTargetAndRemovesTempFile()
        {
            var path = Path.Combine(tempDirectory, "atomic.json");
            var failing = new ThrowingCommitStore(path);

            Assert.That(
                () => failing.Save(Day1Fixtures.CreateFeedbackSnapshot()),
                Throws.TypeOf<IOException>());
            Assert.That(File.Exists(path), Is.False);
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }

        [Test]
        public void SaveFailurePreservesExistingTarget()
        {
            var path = Path.Combine(tempDirectory, "atomic-existing.json");
            var store = new JsonDay1SaveStore(path, SaveSchema);
            var original = Day1Fixtures.CreateFeedbackSnapshot();
            store.Save(original);

            var failing = new ThrowingCommitStore(path);
            Assert.That(
                () => failing.Save(Day1Fixtures.CreateCompleteDay().Snapshot),
                Throws.TypeOf<IOException>());

            Assert.That(store.TryLoad(out var actual, out var error), Is.True, error);
            Assert.That(JsonUtility.ToJson(actual), Is.EqualTo(JsonUtility.ToJson(original)));
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }

        [Test]
        public void ValidatedFeedbackRestoreThroughFlowKeepsState()
        {
            var path = Path.Combine(tempDirectory, "restore.json");
            var store = new JsonDay1SaveStore(path, SaveSchema);
            var expected = Day1Fixtures.CreateFeedbackSnapshot();
            store.Save(expected);

            Assert.That(store.TryLoad(out var loaded, out var error), Is.True, error);

            var content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            var catalog = TeaCatalog.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/tea.json"));
            var flow = new Day1Flow(content, catalog, loaded);

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(flow.Snapshot.Grade, Is.EqualTo("A"));
            Assert.That(flow.Snapshot.Trust, Is.EqualTo(expected.Trust));
            Assert.That(flow.Snapshot.Stress, Is.EqualTo(expected.Stress));
        }

        [Test]
        public void TryLoadMissingFileReturnsFalseWithError()
        {
            var store = new JsonDay1SaveStore(
                Path.Combine(tempDirectory, "missing.json"), SaveSchema);

            Assert.That(store.TryLoad(out _, out var error), Is.False);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void DeleteRemovesSaveFile()
        {
            var path = Path.Combine(tempDirectory, "delete-me.json");
            var store = new JsonDay1SaveStore(path, SaveSchema);
            store.Save(Day1Fixtures.CreateFeedbackSnapshot());

            store.Delete();

            Assert.That(File.Exists(path), Is.False);
        }

        /// <summary>
        /// D7 read through two slots: HasSave answers for either file, and Day1SaveSlots.Resolve
        /// reads whichever one is on disk at the next boot. So a clear that takes away only the
        /// slot this store was handed leaves a save standing behind the promise the menu just
        /// made - the campaign copy on the commit night, the byte-identical legacy file the
        /// night after it. This case pins the commit-night shape.
        /// </summary>
        [Test]
        public void Delete_WithACampaignSlotClearsBothSlots()
        {
            var path = Path.Combine(tempDirectory, Day1SaveSlots.LegacyFileName);
            var campaignPath = Path.Combine(tempDirectory, Day1SaveSlots.CampaignFileName);
            var store = new JsonDay1SaveStore(path, SaveSchema, campaignPath);
            var committed = Day1Fixtures.CreateCompleteDay();

            Assert.That(
                committed.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted,
                Is.True,
                "precondition: the night has to be committed for the copy leg to have anything "
                + "to copy.");
            Assert.That(
                store.HasSave,
                Is.False,
                "precondition: neither slot exists before this case writes one.");

            store.Save(committed.Snapshot);

            Assert.That(
                File.Exists(path),
                Is.True,
                "precondition: the primary write lands on the slot this store was handed.");
            Assert.That(
                File.Exists(campaignPath),
                Is.True,
                "precondition: the copy leg mirrors those bytes into the campaign slot.");

            store.Delete();

            Assert.That(
                File.Exists(path),
                Is.False,
                "the slot this store was handed must go, exactly as the one-file case clears it.");
            Assert.That(
                File.Exists(campaignPath),
                Is.False,
                "a campaign slot left standing after a clear is a save the menu has just said "
                + "is gone, and the next boot's Resolve would read it back.");
            Assert.That(
                store.HasSave,
                Is.False,
                "with both slots taken away there is nothing left to resume.");
        }

        /// <summary>
        /// Matrix row D7: the guard in front of 清除本地存档 asks the same question the
        /// web's menuHasSave() asks (main_extended.js:333-340) - is there a save in the
        /// slot right now - so the answer has to come off the disk on demand. The D6 bad
        /// copy is deliberately not part of it: those bytes never load as a day, so a
        /// quarantined save must not make the game offer to clear one.
        /// </summary>
        [Test]
        public void HasSave_FollowsTheSlotFileOnly()
        {
            var path = Path.Combine(tempDirectory, "has-save.json");
            var store = new JsonDay1SaveStore(path, SaveSchema);

            Assert.That(
                store.HasSave,
                Is.False,
                "a first boot has nothing to clear.");

            store.Save(Day1Fixtures.CreateFeedbackSnapshot());
            Assert.That(store.HasSave, Is.True);

            File.WriteAllText(store.BadCopyPath, "{ this is not valid json");
            Assert.That(
                store.HasSave,
                Is.True,
                "precondition: the quarantine copy is a second, unrelated file.");

            store.Delete();
            Assert.That(
                store.HasSave,
                Is.False,
                "the slot is empty again and only the .bad copy is left, which is exactly " +
                "the state in which 当前没有本地存档 is the true sentence.");
            Assert.That(File.Exists(store.BadCopyPath), Is.True);
        }

        private sealed class ThrowingCommitStore : JsonDay1SaveStore
        {
            public ThrowingCommitStore(string path)
                : base(path, SaveSchema)
            {
            }

            protected override void CommitTemporaryFile(
                string tempPath,
                string targetPath,
                bool targetExists)
            {
                throw new IOException("simulated replace failure");
            }
        }
    }
}
