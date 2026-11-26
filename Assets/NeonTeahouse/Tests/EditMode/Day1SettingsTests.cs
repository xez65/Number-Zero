// Matrix row D8, Stage 4 batch 3: the settings the web demo has, and the one it does not.
//
// The web prototype keeps exactly two switches: state.settings = { tips: true,
// autosave: true } (main_extended.js:110). They are persisted inside the same save
// object as the story state (recordFields includes 'settings', :222), they are
// backfilled from the defaults when an older save carries no block (:283), and a
// non-boolean value retires the whole save (:225). Autosave off suppresses every
// milestone write and says so in the topbar instead (:163-166); a toggle change
// forces exactly one write even while autosave is off (:1249-1250).
//
// Volume has no web counterpart - the demo has no audio at all - so everything
// below that concerns Day1Settings.volume is registered as Unity-only, and the
// audibility of the resulting gain is NOT claimed by these tests: they measure the
// AudioSource value, not the player's ears.
using System;
using System.IO;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class Day1SettingsTests
    {
        private static readonly int SaveSchema = Day1Fixtures.CanonicalSaveSchemaVersion;

        private string tempDirectory;
        private string savePath;

        [SetUp]
        public void SetUp()
        {
            tempDirectory = Path.Combine(
                Path.GetTempPath(),
                "neon-teahouse-settings-" + Guid.NewGuid().ToString("N"));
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

        // ---------------------------------------------------------------- the model

        [Test]
        public void Settings_DefaultsMatchTheWebPrototype()
        {
            var settings = new Day1Settings();

            Assert.That(settings.AutoSave, Is.True, "main_extended.js:110");
            Assert.That(settings.Tips, Is.True, "main_extended.js:110");
            Assert.That(
                settings.VolumeForAudio,
                Is.EqualTo(Day1Settings.DefaultVolume),
                "Unity-only: a build that suddenly got audio must not ship it muted.");
        }

        [Test]
        public void SnapshotClone_GivesTheSettingsTheirOwnInstance()
        {
            var flow = Day1Fixtures.CreateFlow();
            var published = flow.Snapshot;

            Assert.That(
                flow.Snapshot.Settings,
                Is.Not.SameAs(published.Settings),
                "Day1Flow.Snapshot hands out a Clone(), so the settings block has to be " +
                "deep-copied like facts is - otherwise two reads share one object.");

            published.Settings.autosave = false;
            Assert.That(
                flow.Snapshot.Settings.AutoSave,
                Is.True,
                "mutating a published copy must not reach the live session.");
        }

        // ---------------------------------------------------------------- the command

        [Test]
        public void UpdateSettings_IsAcceptedFromAnyPhaseAndNormalisesTheVolume()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            var phaseBefore = flow.Snapshot.Phase;

            Assert.That(
                flow.Dispatch(Day1Command.UpdateSettings(false, false, 0.4f)).Accepted,
                Is.True,
                "the web opens its settings page from any state, so no phase may refuse it.");

            var applied = flow.Snapshot.Settings;
            Assert.That(applied.AutoSave, Is.False);
            Assert.That(applied.Tips, Is.False);
            Assert.That(applied.VolumeForAudio, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(
                flow.Snapshot.Phase,
                Is.EqualTo(phaseBefore),
                "a settings change must not move the story.");

            Assert.That(
                flow.Dispatch(Day1Command.UpdateSettings(true, true, 3f)).Accepted,
                Is.True);
            Assert.That(
                flow.Snapshot.Settings.volume,
                Is.EqualTo(Day1Settings.MaximumVolume),
                "the stored value itself is normalised, so a slider that ever reported out " +
                "of range cannot be persisted and retired by the loader on the next boot.");

            flow.Dispatch(Day1Command.UpdateSettings(true, true, -2f));
            Assert.That(
                flow.Snapshot.Settings.VolumeForAudio,
                Is.EqualTo(Day1Settings.MinimumVolume));
        }

        // ---------------------------------------------------------------- the store

        [Test]
        public void Save_RoundTripsTheSettingsBlock()
        {
            var store = new JsonDay1SaveStore(savePath, SaveSchema);
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();
            Assert.That(snapshot.Settings, Is.Not.Null);
            snapshot.Settings.autosave = false;
            snapshot.Settings.volume = 0.35f;

            store.Save(snapshot);

            Assert.That(store.TryLoad(out var loaded, out var error), Is.True, error);
            Assert.That(loaded.Settings.AutoSave, Is.False);
            Assert.That(loaded.Settings.Tips, Is.True);
            Assert.That(loaded.Settings.VolumeForAudio, Is.EqualTo(0.35f).Within(0.0001f));
        }

        /// <summary>
        /// The compatibility decision for this stage: the settings block is optional,
        /// so a save written by the previous build still loads and simply gets the
        /// defaults - exactly what the web does at main_extended.js:283. Bumping the
        /// declared version instead would have thrown away every player's progress for
        /// a field that has a sensible default.
        /// </summary>
        [Test]
        public void TryLoad_AcceptsASaveThatCarriesNoSettingsAndBackfillsTheDefaults()
        {
            Assert.That(
                SaveSchema,
                Is.EqualTo(2),
                "this stage must not bump the declaration: the pinned fact below is that a " +
                "version 2 save without a settings block still loads.");

            var legacy = SaveJsonWithoutSettings();
            StringAssert.DoesNotContain("settings", legacy);
            File.WriteAllText(savePath, legacy);

            Assert.That(
                new JsonDay1SaveStore(savePath, SaveSchema)
                    .TryLoad(out var loaded, out var error),
                Is.True,
                error);
            Assert.That(loaded.Settings, Is.Not.Null);
            Assert.That(loaded.Settings.AutoSave, Is.True);
            Assert.That(loaded.Settings.Tips, Is.True);
            Assert.That(loaded.Settings.VolumeForAudio, Is.EqualTo(Day1Settings.DefaultVolume));
            Assert.That(
                loaded.Phase,
                Is.EqualTo(Day1Phase.Feedback),
                "the story state of the old save must survive untouched.");
        }

        /// <summary>
        /// A partial block keeps the values it declares and backfills the rest, the way
        /// { tips: true, autosave: true, ...saved.settings } does on the web.
        /// </summary>
        [Test]
        public void TryLoad_BackfillsTheSettingsAnOlderBlockDidNotDeclare()
        {
            WriteSaveWithSettings("{\"autosave\":false}");

            Assert.That(
                new JsonDay1SaveStore(savePath, SaveSchema)
                    .TryLoad(out var loaded, out var error),
                Is.True,
                error);
            Assert.That(loaded.Settings.AutoSave, Is.False);
            Assert.That(loaded.Settings.Tips, Is.True);
            Assert.That(loaded.Settings.VolumeForAudio, Is.EqualTo(Day1Settings.DefaultVolume));
        }

        [Test]
        public void TryLoad_RejectsANonBooleanAutoSaveAndNamesTheField()
        {
            WriteSaveWithSettings("{\"autosave\":\"yes\",\"tips\":true,\"volume\":1}");

            Assert.That(
                new JsonDay1SaveStore(savePath, SaveSchema)
                    .TryLoad(out _, out var error),
                Is.False,
                "main_extended.js:225 retires the save for a non-boolean switch, and since " +
                "Stage 4 batch 2 the refused bytes are kept as a .bad copy.");
            StringAssert.Contains("settings.autosave", error);
        }

        [Test]
        public void TryLoad_RejectsASettingsBlockThatIsNotAnObject()
        {
            WriteSaveWithSettings("true");

            Assert.That(
                new JsonDay1SaveStore(savePath, SaveSchema)
                    .TryLoad(out _, out var error),
                Is.False,
                "recordFields includes settings and isPlainRecord rejects it (:224).");
            StringAssert.Contains("settings", error);
        }

        [Test]
        public void TryLoad_RejectsAnOutOfRangeVolumeAndNamesTheField()
        {
            WriteSaveWithSettings("{\"autosave\":true,\"tips\":true,\"volume\":3}");

            Assert.That(
                new JsonDay1SaveStore(savePath, SaveSchema)
                    .TryLoad(out _, out var error),
                Is.False,
                "Unity-only: no web save has ever carried a volume, so this rule protects " +
                "only the AudioSource gain.");
            StringAssert.Contains("settings.volume", error);
        }

        // ---------------------------------------------------------------- the policy

        [Test]
        public void MilestoneWrites_AreSuppressedWhileAutoSaveIsOff()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            var before = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            var after = flow.Snapshot;

            Assert.That(
                Day1SavePolicy.ShouldPersist(before, after),
                Is.True,
                "the two-argument milestone rule itself must stay as the earlier batches " +
                "left it.");
            Assert.That(
                Day1SavePolicy.ShouldPersist(before, after, new Day1Settings()),
                Is.True);
            Assert.That(
                Day1SavePolicy.ShouldPersist(before, after, new Day1Settings { autosave = false }),
                Is.False,
                "the web returns out of saveGame() before writing and leaves the topbar " +
                "reading 自动保存关闭 (main_extended.js:163-166).");
        }

        [Test]
        public void ASettingsChangeWritesOnlyWhenItIsForced_AndForcingIgnoresAutoSave()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            var before = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.UpdateSettings(false, true, 0.5f)).Accepted);
            var after = flow.Snapshot;

            Assert.That(
                Day1SavePolicy.ShouldPersist(before, after, after.Settings),
                Is.False,
                "a settings change is not a story milestone, so nothing may write unless " +
                "the caller forces it.");
            Assert.That(
                Day1SavePolicy.ShouldPersist(before, after, after.Settings, forced: true),
                Is.True,
                "tips/autosave changes call saveGame({ force: true }) on the web " +
                "(main_extended.js:1249-1250): the switch the player just moved has to " +
                "survive even though autosave is off.");
        }

        [Test]
        public void ShouldAutoPersist_TreatsMissingSettingsAsEnabled()
        {
            Assert.That(
                Day1SavePolicy.ShouldAutoPersist(null),
                Is.True,
                "the boot write has no settings block to consult yet and the web defaults " +
                "autosave to on.");
            Assert.That(
                Day1SavePolicy.ShouldAutoPersist(new Day1Settings { autosave = false }),
                Is.False);
        }

        // ---------------------------------------------------------------- the fixture

        private string CanonicalSaveJson()
        {
            return JsonUtility.ToJson(Day1Fixtures.CreateFeedbackSnapshot());
        }

        private static string WithoutSettings(string json)
        {
            var start = json.IndexOf(",\"settings\"", StringComparison.Ordinal);
            Assert.That(
                start,
                Is.GreaterThan(0),
                "precondition: the snapshot serializes its settings block last, so cutting " +
                "it off reproduces exactly what the previous build wrote.");
            return json.Substring(0, start) + "}";
        }

        private string SaveJsonWithoutSettings()
        {
            return WithoutSettings(CanonicalSaveJson());
        }

        private void WriteSaveWithSettings(string settingsBody)
        {
            var json = CanonicalSaveJson();
            var start = json.IndexOf(",\"settings\"", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThan(0));
            File.WriteAllText(
                savePath,
                json.Substring(0, start) + ",\"settings\":" + settingsBody + "}");
        }
    }
}
