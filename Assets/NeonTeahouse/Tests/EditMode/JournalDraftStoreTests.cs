using System;
using System.IO;
using NeonTeahouse.Save;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class JournalDraftStoreTests
    {
        private string directory;
        [SetUp] public void CreateOwnedDirectory()
        {
            directory = Path.Combine(Path.GetTempPath(), "NeonJournalStore-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }
        [TearDown] public void DeleteOwnedDirectory()
        {
            if (directory != null && Directory.Exists(directory)) Directory.Delete(directory, true);
        }
        private sealed class FailingStore : JsonJournalDraftStore
        {
            public FailingStore(string root) : base(root) { }
            protected override void ReplaceExistingFile(string temporary, string destination) =>
                throw new IOException("Injected replacement failure");
        }

        [Test]
        public void SavedUnicodeAndWhitespaceReloadExactlyAndEmptyDraftCanReplaceIt()
        {
            var key = new JournalDraftKey("main", "campaign-1", 1); var store = new JsonJournalDraftStore(directory);
            const string text = "  立希：还记得。\n第二行\n";
            store.Save(key, text);
            Assert.That(new JsonJournalDraftStore(directory).TryLoad(key, out var record, out var error), Is.True, error);
            Assert.That(record.text, Is.EqualTo(text));
            store.Save(key, ""); Assert.That(store.TryLoad(key, out record, out error), Is.True, error);
            Assert.That(record.text, Is.Empty);
            Assert.That(Directory.GetFiles(directory, "*.tmp-*", SearchOption.AllDirectories), Is.Empty);
        }

        [Test]
        public void FailedAtomicReplacementPreservesPreviousFileAndRemovesTemporary()
        {
            var key = new JournalDraftKey("main", "campaign-1", 1); var store = new JsonJournalDraftStore(directory);
            store.Save(key, "原始草稿"); var original = File.ReadAllBytes(store.PathFor(key));
            Assert.Throws<IOException>(() => new FailingStore(directory).Save(key, "不能丢掉的新稿"));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.PathFor(key)));
            Assert.That(store.TryLoad(key, out var record, out _), Is.True);
            Assert.That(record.text, Is.EqualTo("原始草稿"));
            Assert.That(Directory.GetFiles(directory, "*.tmp-*", SearchOption.AllDirectories), Is.Empty);
        }

        [Test]
        public void MissingAndDamagedDraftsAreDifferentAndNeverModifyTheirFileOnLoad()
        {
            var key = new JournalDraftKey("main", "campaign-1", 1); var store = new JsonJournalDraftStore(directory);
            Assert.That(store.TryLoad(key, out _, out var error), Is.False); Assert.That(error, Is.Null);
            var path = store.PathFor(key); Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "{broken"); var bytes = File.ReadAllBytes(path);
            Assert.That(store.TryLoad(key, out _, out error), Is.False); Assert.That(error, Is.Not.Empty);
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(path));
        }

        [TestCase("../other", "campaign")]
        [TestCase("main", "../campaign")]
        [TestCase("main", "C:/other")]
        public void PathsCannotEscapeTheExplicitSaveDirectory(string slot, string campaign)
        {
            Assert.Throws<ArgumentException>(() => new JournalDraftKey(slot, campaign, 1));
            Assert.That(Directory.GetFileSystemEntries(directory), Is.Empty);
        }

        [Test]
        public void WrongCampaignRecordIsRefusedWithoutBleedingIntoAnotherRun()
        {
            var store = new JsonJournalDraftStore(directory);
            var a = new JournalDraftKey("main", "campaign-a", 1); var b = new JournalDraftKey("main", "campaign-b", 1);
            store.Save(a, "只属于 A"); var target = store.PathFor(b); Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(store.PathFor(a), target);
            Assert.That(store.TryLoad(b, out var record, out var error), Is.False);
            Assert.That(record, Is.Null); Assert.That(error, Is.Not.Empty);
        }
    }
}
