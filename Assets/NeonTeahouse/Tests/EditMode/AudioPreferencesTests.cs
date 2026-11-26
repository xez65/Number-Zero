using System;
using System.IO;
using NeonTeahouse.Audio;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    internal sealed class MemoryAudioPreferencesStore : IAudioPreferencesStore
    {
        public AudioPreferences Saved;
        public bool FailWrites, FailReads;
        public int Writes;
        public AudioPreferencesLoadStatus Load(out AudioPreferences value, out string error)
        {
            value = Saved?.Clone(); error = FailReads ? "Injected read failure" : null;
            return FailReads ? AudioPreferencesLoadStatus.Failed : value == null ? AudioPreferencesLoadStatus.Missing : AudioPreferencesLoadStatus.Loaded;
        }
        public void Save(AudioPreferences value)
        {
            Writes++; if (FailWrites) throw new IOException("Injected preferences write failure"); Saved = value.Clone();
        }
    }

    public sealed class AudioPreferencesTests
    {
        [Test]
        public void LegacyVolumeMigratesOnceAndNewGamesOrOldSavesDoNotOverwriteDeviceChoice()
        {
            var store = new MemoryAudioPreferencesStore(); var service = new AudioPreferencesService(store);
            service.Initialize(.25f);
            Assert.That(service.Current.master, Is.EqualTo(.25f)); Assert.That(service.Current.music, Is.EqualTo(.65f));
            Assert.That(service.Current.migratedLegacyVolume, Is.True); Assert.That(store.Writes, Is.EqualTo(1));
            var changed = service.Current; changed.master = .6f; changed.voice = .4f; changed.muted = true;
            Assert.That(service.TryApply(changed, out _), Is.True);
            service.Initialize(1f); // Another campaign in the same running game.
            Assert.That(service.Current.master, Is.EqualTo(.6f)); Assert.That(service.Current.muted, Is.True);
            var restarted = new AudioPreferencesService(store); restarted.Initialize(.05f); // An older campaign after restart.
            Assert.That(restarted.Current.master, Is.EqualTo(.6f)); Assert.That(restarted.Current.voice, Is.EqualTo(.4f));
            Assert.That(restarted.Current.muted, Is.True); Assert.That(store.Writes, Is.EqualTo(2));
        }

        [Test]
        public void FailedWriteRetainsLastDiskVersionAndCurrentAudibleChoiceForRetry()
        {
            var store = new MemoryAudioPreferencesStore(); var service = new AudioPreferencesService(store); service.Initialize(.7f);
            var changed = service.Current; changed.master = 0; changed.muted = true; store.FailWrites = true;
            Assert.That(service.TryApply(changed, out var error), Is.False); Assert.That(error, Is.Not.Empty);
            Assert.That(service.Current.master, Is.Zero); Assert.That(service.HasUnsavedChanges, Is.True);
            Assert.That(store.Saved.master, Is.EqualTo(.7f));
            service.Initialize(1f); Assert.That(service.Current.master, Is.Zero);
            store.FailWrites = false; Assert.That(service.TryPersist(out error), Is.True, error);
            Assert.That(store.Saved.master, Is.Zero); Assert.That(service.HasUnsavedChanges, Is.False);
        }

        [Test]
        public void BrokenPreferencesAreNotOverwrittenByLegacyVolume()
        {
            var store = new MemoryAudioPreferencesStore { FailReads = true };
            var service = new AudioPreferencesService(store); service.Initialize(.2f);
            Assert.That(store.Writes, Is.Zero); Assert.That(service.LastError, Is.Not.Empty);
            Assert.That(service.Current.master, Is.EqualTo(1f));
        }

        [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)] [TestCase(-.1f)] [TestCase(1.1f)]
        public void InvalidGainIsRejectedWithoutChangingState(float value)
        {
            var store = new MemoryAudioPreferencesStore(); var service = new AudioPreferencesService(store); service.Initialize(.4f);
            var changed = service.Current; changed.sfx = value;
            Assert.That(service.TryApply(changed, out _), Is.False);
            Assert.That(service.Current.sfx, Is.EqualTo(.75f)); Assert.That(store.Writes, Is.EqualTo(1));
        }

        [Test]
        public void PreferenceSnapshotsAreIsolatedAndMasterCompositionUsesDecibels()
        {
            var service = new AudioPreferencesService(new MemoryAudioPreferencesStore()); service.Initialize(.5f);
            var copy = service.Current; copy.master = .1f;
            Assert.That(service.Current.master, Is.EqualTo(.5f));
            Assert.That(AudioGain.CombinedDb(.5f, .5f), Is.EqualTo(-12.0412f).Within(.001f));
            Assert.That(AudioGain.CombinedDb(.5f, .5f, -10), Is.EqualTo(-22.0412f).Within(.001f));
            Assert.That(AudioGain.CombinedDb(0, 1), Is.EqualTo(AudioGain.SilenceDb));
        }
    }

    public sealed class AudioPreferencesStoreTests
    {
        private string directory;
        [SetUp] public void SetUp() { directory = Path.Combine(Path.GetTempPath(), "NeonAudioPrefs-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory); }
        [TearDown] public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        private sealed class FailingStore : JsonAudioPreferencesStore
        {
            public FailingStore(string root) : base(root) { }
            protected override void ReplaceExistingFile(string temporary, string path, string backup) => throw new IOException("Injected replacement failure");
        }
        [Test]
        public void AtomicFailureKeepsPreviousPreferencesAndRemovesTemporaryFiles()
        {
            var store = new JsonAudioPreferencesStore(directory); store.Save(new AudioPreferences { master = .3f });
            var before = File.ReadAllBytes(store.PathOnDisk);
            Assert.Throws<IOException>(() => new FailingStore(directory).Save(new AudioPreferences { master = .9f }));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(store.PathOnDisk));
            Assert.That(Directory.GetFiles(directory, "*.tmp-*"), Is.Empty);
        }
        [Test]
        public void RestartReloadsAllChannelsAndBackupRecoversMissingPrimary()
        {
            var store = new JsonAudioPreferencesStore(directory);
            var original = new AudioPreferences { master = .3f, music = .4f, ambience = .2f, sfx = .1f, voice = .8f, muted = true };
            store.Save(original); store.Save(new AudioPreferences { master = .7f });
            Assert.That(new JsonAudioPreferencesStore(directory).Load(out var loaded, out _), Is.EqualTo(AudioPreferencesLoadStatus.Loaded));
            Assert.That(loaded.master, Is.EqualTo(.7f));
            File.Delete(store.PathOnDisk);
            var service = new AudioPreferencesService(new JsonAudioPreferencesStore(directory)); service.Initialize(.99f);
            Assert.That(service.Current.master, Is.EqualTo(.3f)); Assert.That(service.Current.music, Is.EqualTo(.4f));
            Assert.That(service.Current.ambience, Is.EqualTo(.2f)); Assert.That(service.Current.sfx, Is.EqualTo(.1f));
            Assert.That(service.Current.voice, Is.EqualTo(.8f)); Assert.That(service.Current.muted, Is.True);
            Assert.That(File.Exists(store.PathOnDisk), Is.False, "Loading a backup must not silently overwrite files.");
        }
    }
}
