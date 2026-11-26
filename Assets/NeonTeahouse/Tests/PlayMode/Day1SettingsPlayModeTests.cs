// Matrix row D8, end to end: the switches have to survive a real boot, and the
// autosave switch has to reach the disk write itself.
//
// EditMode (Day1SettingsTests / Day1SettingsViewTests) pins the model, the loader
// rules and the panel. These cover what only a scene boot can show: the restore
// branch reading the settings back into the view, the milestone write actually being
// skipped on disk, and the volume landing on a live AudioSource gain.
//
// What this batch added to the row: the ambience bed is inside the project, so
// AmbienceClip_CarriesEnergyThatTheGainScales reads the clip's decoded samples and
// measures the energy the live AudioSource gain multiplies. The same run also requires an
// AudioListener in the scene, because the batch's first round found the built camera had
// none - the clip was wired, playing and mixed into nothing, and Unity said so once per
// frame. What is still not claimed: a captured mixer buffer or a human ear. The figures
// are sample energy times gain, which is what the mixer applies before any device.
//
// Capture note (2026-09-22, Stage 4f): the soft text some of this suite's shots used to
// show was traced to the capture path, not the audio test or the product build - batchmode
// runs on a 640x480 screen, so the canvas scaler sits at 0.3849 and glyph bitmaps bake at
// a third of their design size before the 1920x1080 target magnifies them. Capture() now
// pins the canvas to 1:1 through Day1CaptureFidelity, which is test-side only; no runtime
// behaviour or product code is involved.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NeonTeahouse.Audio;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class Day1SettingsPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        /// <summary>
        /// Byte-level evidence for this stage, same convention as the D4 and D6 tests.
        /// </summary>
        private static readonly string SettingsEvidenceDir = Day1EvidencePaths.Dir(
            "saves",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4c-settings-audio-20260921/saves");

        /// <summary>
        /// "打开看一眼" for this row: the panel, the switches and the topbar readout are
        /// only claimed once they have actually been seen on a 1920x1080 frame.
        /// </summary>
        private static readonly string ShotDir = Day1EvidencePaths.Dir(
            "shots",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4c-settings-audio-20260921/shots");

        /// <summary>
        /// The measured sample energies, written beside the shots so the numbers quoted in
        /// the paper trace back to bytes from the same run.
        /// </summary>
        private static readonly string AudioEvidenceDir = Day1EvidencePaths.Dir(
            "audio",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4d-audio-integration-20260921/audio");

        /// <summary>
        /// File name without extension, which is what Unity names the imported clip. A
        /// different name on a live boot means a different asset got wired in.
        /// </summary>
        private const string AmbienceClipName = "ambience_zhujian";

        /// <summary>
        /// -60 dBFS: anything above this carries real movement in the waveform, anything at
        /// or below it is digital silence and could never be "audible" at any gain.
        /// </summary>
        private const float AudibleRmsFloor = 0.001f;

        /// <summary>
        /// One second at 44.1 kHz, which is the window the RMS is computed over - long
        /// enough to hold a phrase of the bed, short enough to keep GetData cheap.
        /// </summary>
        private const int SampleWindow = 44100;

        /// <summary>
        /// Day1Bootstrap.EnsureAmbienceSource logs this when it falls back to a silent
        /// gain. On a normal build the phrase must never appear.
        /// </summary>
        private const string SilentGainFallbackPhrase = "no ambience clip";

        /// <summary>
        /// Unity's own complaint about a playing source with no listener in the scene, which
        /// is what the first run of this batch produced by the thousand. Tracked per test
        /// because it is the engine, not this project, judging the output path.
        /// </summary>
        private const string MissingAudioListenerPhrase = "no audio listeners";

        private readonly List<LogType> unexpectedLogs = new List<LogType>();

        private readonly List<string> silentGainFallbackWarnings = new List<string>();

        private readonly List<string> missingAudioListenerWarnings = new List<string>();

        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Canvas rootCanvas;

        [SetUp]
        public void SetUp()
        {
            unexpectedLogs.Clear();
            silentGainFallbackWarnings.Clear();
            missingAudioListenerWarnings.Clear();
            Application.logMessageReceived += OnLogMessageReceived;
            DeleteSlotAndBadCopy();
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
            DeleteSlotAndBadCopy();
        }

        /// <summary>
        /// The switch's whole point: with autosave off the day keeps playing but the
        /// disk stops moving, and the topbar readout says why instead of staying
        /// silent. The toggle change itself still writes once, forced, exactly like
        /// saveGame({ force: true }) at main_extended.js:1250.
        /// </summary>
        [UnityTest]
        public IEnumerator TurningAutoSaveOff_StopsTheNextMilestoneWriteAndSaysSo()
        {
            yield return LoadSceneAndWait();
            yield return AdvanceToReady();

            var beforeToggle = ReadSaveFile();
            Assert.That(
                beforeToggle.Settings.AutoSave,
                Is.True,
                "precondition: a fresh boot leaves autosave on, and the Intro -> Ready " +
                "milestone wrote it.");

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(view.SettingsVisible, Is.True);
            Assert.That(view.AutoSaveToggle.isOn, Is.True);
            yield return Capture("00-settings-panel-open-defaults");
            view.AutoSaveToggle.isOn = false;

            var justAfterToggle = ReadSaveFile();
            Assert.That(
                justAfterToggle.Settings.AutoSave,
                Is.False,
                "moving the switch has to persist even though autosave is now off, or the " +
                "player's choice dies with the session.");
            Assert.That(
                view.SaveStateText.text,
                Is.EqualTo(Day1View.SaveStateLabel(Day1SaveState.Saved)));

            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.ObserveButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(
                bootstrap.Flow.Snapshot.Observed,
                Is.True,
                "precondition: the observation milestone executed.");
            Assert.That(
                bootstrap.Flow.Snapshot.Phase == Day1Phase.Observation ||
                bootstrap.Flow.Snapshot.Phase == Day1Phase.Narrative,
                Is.True,
                "precondition: the day itself keeps playing.");

            var afterMilestone = ReadSaveFile();
            Assert.That(
                afterMilestone.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "the web returns from saveGame() before writing when autosave is off " +
                "(main_extended.js:163-166); the observation must stay off disk.");
            Assert.That(
                afterMilestone.Observed,
                Is.False,
                "one half of the suppressed write: the disk still says the day is untouched.");
            Assert.That(
                view.SaveStateText.text,
                Is.EqualTo("自动保存关闭"),
                "the suppression has to be visible, not just a missing write.");
            Assert.That(bootstrap.AmbienceSource, Is.Not.Null);

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            // The panel is still open here, so one frame carries both halves of the
            // claim: the switch off, and the reason the disk stopped moving.
            yield return Capture("01-autosave-off-suppressed-write");

            ArchiveSaveSample("01-autosave-off-after-suppressed-write");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// Settings are stored with the day, so a reload has to read all three back -
        /// including the one the player cannot see, the volume.
        /// </summary>
        [UnityTest]
        public IEnumerator Settings_ComeBackOnTheNextBoot()
        {
            yield return LoadSceneAndWait();

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.AutoSaveToggle.isOn = false;
            view.TipsToggle.isOn = false;
            if (HasProductionAudio())
            {
                var master = MasterVolumeSlider();
                Assert.That(master, Is.Not.Null, "Formal AudioSettingsPanel master slider missing.");
                master.value = 0.25f;
            }
            else
            {
                view.VolumeSlider.value = 0.25f;
            }
            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(view.TipsVisible, Is.False, "precondition: tips went off live.");
            var stored = ReadSaveFile();
            Assert.That(stored.Settings.Tips, Is.False);
            if (HasProductionAudio())
            {
                Assert.That(
                    bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master),
                    Is.EqualTo(0.25f).Within(0.001f));
            }
            else
            {
                Assert.That(stored.Settings.VolumeForAudio, Is.EqualTo(0.25f).Within(0.001f));
            }

            yield return LoadSceneAndWait();

            var restored = bootstrap.Flow.Snapshot.Settings;
            Assert.That(restored.AutoSave, Is.False);
            Assert.That(restored.Tips, Is.False);
            Assert.That(view.AutoSaveToggle.isOn, Is.False);
            Assert.That(view.TipsToggle.isOn, Is.False);
            if (HasProductionAudio())
            {
                Assert.That(
                    bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master),
                    Is.EqualTo(0.25f).Within(0.001f));
            }
            else
            {
                Assert.That(restored.VolumeForAudio, Is.EqualTo(0.25f).Within(0.001f));
                Assert.That(view.VolumeSlider.value, Is.EqualTo(0.25f).Within(0.001f));
                Assert.That(
                    bootstrap.AmbienceSource.volume,
                    Is.EqualTo(0.25f).Within(0.001f),
                    "the gain the player set is the gain the audio graph carries.");
            }
            Assert.That(view.TipsVisible, Is.False, "the hidden labels stay hidden across " +
                "a boot; the restore path must not re-apply the defaults over the save.");
            Assert.That(
                view.NoticeVisible,
                Is.False,
                "a settings restore is not a bad save: nothing was lost, so the notice bar " +
                "stays out of the way.");

            // The tips switch is a visibility claim, so it is checked on a frame rather
            // than only through the property: the two labels have to be gone from the
            // context column while the rest of the HUD keeps its place.
            yield return Capture("02-boot-restored-tips-hidden");

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            if (HasProductionAudio())
            {
                var master = MasterVolumeSlider();
                Assert.That(master, Is.Not.Null);
                Assert.That(master.value, Is.EqualTo(0.25f).Within(0.001f));
            }
            else
            {
                Assert.That(
                    view.VolumeValueText.text,
                    Is.EqualTo(Day1View.VolumeLabel + " 25%"),
                    "the readout has to show the restored gain, not the default one.");
            }
            yield return Capture("03-settings-panel-restored-volume-25");
            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(view.SettingsVisible, Is.False);

            ArchiveSaveSample("02-settings-restored-after-reload");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The Unity-only half of the row. Volume reaches a real AudioSource gain over the
        /// whole 0..1 range, and the node it reaches has to be the one holding the bed -
        /// a gain attached to an empty source would pass every assertion below and still
        /// be decoration.
        /// </summary>
        [UnityTest]
        public IEnumerator Volume_DrivesTheAmbienceSourceGainAcrossItsWholeRange()
        {
            yield return LoadSceneAndWait();

            if (HasProductionAudio())
            {
                yield return WaitForProductionAmbienceClip();
                var ambSource = bootstrap.ProductionAudio.Ambience;
                Assert.That(
                    ambSource,
                    Is.Not.Null,
                    "the gain needs a live node or the slider would be decoration.");
                Assert.That(ambSource.loop, Is.True, "a rain bed that ends is not ambience.");
                Assert.That(
                    ambSource.clip,
                    Is.Not.Null,
                    "production ambience source should load the ambience clip.");

                Assert.That(
                    bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master),
                    Is.EqualTo(Day1Settings.DefaultVolume).Within(0.001f));

                yield return ApplyVolumeRoutine(0.7f);
                Assert.That(bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master), Is.EqualTo(0.7f).Within(0.001f));

                yield return ApplyVolumeRoutine(0f);
                Assert.That(bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master), Is.EqualTo(0f).Within(0.0001f));

                yield return ApplyVolumeRoutine(1f);
                Assert.That(bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master), Is.EqualTo(1f).Within(0.0001f));
            }
            else
            {
                var source = bootstrap.AmbienceSource;
                Assert.That(
                    source,
                    Is.Not.Null,
                    "the gain needs a live node or the slider would be decoration.");
                Assert.That(source.loop, Is.True, "a rain bed that ends is not ambience.");
                Assert.That(
                    source.clip,
                    Is.Not.Null,
                    "the gain is only on the sound path if the node carrying it has the " +
                    "ambience clip; a null here means the scene rebuild lost the reference.");
                Assert.That(source.volume, Is.EqualTo(Day1Settings.DefaultVolume).Within(0.001f));

                yield return ApplyVolumeRoutine(0.7f);
                Assert.That(source.volume, Is.EqualTo(0.7f).Within(0.001f));

                yield return ApplyVolumeRoutine(0f);
                Assert.That(
                    source.volume,
                    Is.EqualTo(0f).Within(0.0001f),
                    "the bottom of the slider has to silence the bed, which is why the default " +
                    "1 is a gain and not a raw sample value.");

                yield return ApplyVolumeRoutine(1f);
                Assert.That(source.volume, Is.EqualTo(1f).Within(0.0001f));
            }

            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The half of D8 that stage 4 batch 3 had to leave open: the bed is in the project,
        /// so the gain applies to content that measures as movement in the waveform rather
        /// than to a silent stub, and the booted scene has a listener for it to reach.
        ///
        /// Why the energy is measured at sample level: it keeps the claim independent of this
        /// machine's audio hardware. RMS of the clip's decoded PCM times the gain the live
        /// node carries is exactly the product the mixer applies before any device, so
        /// nothing here turns on which speaker the test host happens to own. What the run
        /// also records, without asserting, is what Unity itself reports about that device.
        /// </summary>
        [UnityTest]
        public IEnumerator AmbienceClip_CarriesEnergyThatTheGainScales()
        {
            yield return LoadSceneAndWait();

            AudioSource source;
            if (HasProductionAudio())
            {
                yield return WaitForProductionAmbienceClip();
                source = bootstrap.ProductionAudio.Ambience;
            }
            else
            {
                source = bootstrap.AmbienceSource;
            }

            Assert.That(source, Is.Not.Null);
            var clip = source.clip;
            Assert.That(
                clip,
                Is.Not.Null,
                "precondition: the gain test above already requires the clip, and this row " +
                "is about the clip's content.");
            if (!HasProductionAudio())
            {
                Assert.That(
                    clip.name,
                    Is.EqualTo(AmbienceClipName),
                    "the boot has to be playing the bed this batch imported, not whatever " +
                    "reference the scene happened to keep.");
                Assert.That(
                    silentGainFallbackWarnings,
                    Is.Empty,
                    "the bootstrap logs a fallback warning whenever the gain drives a silent " +
                    "source; the clip being present is what retires that branch.");
            }
            Assert.That(clip.channels, Is.GreaterThan(0));
            Assert.That(clip.length, Is.GreaterThan(1f));

            // The other half of the sound path, which this batch had to discover: a source
            // can carry a perfect clip and still mix into nothing if the booted scene has no
            // listener to hear it.
            var listeners = UnityEngine.Object.FindObjectsByType<AudioListener>();
            Assert.That(
                listeners.Length,
                Is.EqualTo(1),
                "zero listeners means there is no output at all and every sample figure " +
                "below would describe a mute graph; two would double it.");

            if (!HasProductionAudio() || clip.loadType == AudioClipLoadType.DecompressOnLoad)
            {
                Assert.That(
                    clip.loadType,
                    Is.EqualTo(AudioClipLoadType.DecompressOnLoad),
                    "GetData can only read samples that are decompressed in memory, and the " +
                    "scene builder is what asks the importer for that setting.");

                // AudioClip has no public sample count in this Unity version, so the frame count
                // comes from length x rate and is rounded down: the buffer can then only ever be
                // short of the clip, never past its end. GetData itself starts at sample 0, so
                // the whole first channel is read once and the window sliced out of it a quarter
                // of the way in, where a fade-in at the head of the file cannot be mistaken for
                // the bed being quiet.
                var perChannel = Mathf.FloorToInt(clip.length * clip.frequency);
                var samples = new float[perChannel];
                clip.GetData(samples, 0);
                var offset = perChannel / 4;
                var window = Math.Min(SampleWindow, perChannel - offset);
                Assert.That(
                    window,
                    Is.GreaterThanOrEqualTo(SampleWindow / 2),
                    "precondition: the clip has to be long enough to measure a second of it.");
                var rmsFullScale = RootMeanSquare(samples, offset, window);
                var peakFullScale = PeakAbsolute(samples, offset, window);
                Assert.That(
                    rmsFullScale,
                    Is.GreaterThan(AudibleRmsFloor),
                    "the bed measures as digital silence, so no gain setting could make it " +
                    "audible and this row has to go back to 缺失.");

                // Read the multiplier off the live node rather than writing the literals again:
                // the claim is that the slider's value is the value the audio graph carries.
                yield return ApplyVolumeRoutine(1f);
                var gainAtFull = HasProductionAudio()
                    ? bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master)
                    : source.volume;
                yield return ApplyVolumeRoutine(0.25f);
                var gainAtQuarter = HasProductionAudio()
                    ? bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master)
                    : source.volume;
                yield return ApplyVolumeRoutine(0f);
                var gainAtMute = HasProductionAudio()
                    ? bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master)
                    : source.volume;

                var energyAtFull = rmsFullScale * gainAtFull;
                var energyAtQuarter = rmsFullScale * gainAtQuarter;
                var energyAtMute = rmsFullScale * gainAtMute;

                Assert.That(
                    energyAtFull,
                    Is.GreaterThan(AudibleRmsFloor),
                    "at the top of the slider the same non-silent window is what plays.");
                Assert.That(
                    energyAtQuarter,
                    Is.EqualTo(energyAtFull * 0.25f).Within(0.000001f),
                    "the gain is linear, which is why the readout can say a percentage.");
                Assert.That(
                    energyAtQuarter,
                    Is.LessThan(energyAtFull).And.GreaterThan(0f),
                    "halfway down the slider the bed is quieter, not switched off.");
                Assert.That(
                    energyAtMute,
                    Is.EqualTo(0f).Within(0.000001f),
                    "the bottom of the slider has to remove the energy entirely.");

                var evidence = string.Join(
                    Environment.NewLine,
                    new[]
                    {
                        "Day 1 ambience - sample-level audible evidence, run " +
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                        "clip: " + clip.name +
                        " (Assets/NeonTeahouse/Audio/" + clip.name + ".mp3)",
                        "clip channels: " + clip.channels,
                        "clip sample rate: " + clip.frequency,
                        "clip frames read (length x rate, floored): " + perChannel,
                        "clip seconds: " + (perChannel / (double)clip.frequency)
                            .ToString("0.00", CultureInfo.InvariantCulture),
                        "loadType: " + clip.loadType,
                        "live AudioListeners in the booted scene: " + listeners.Length,
                        "measured window: " + window + " samples from offset " + offset +
                        " on channel 0",
                        "rms at full scale (gain 1.0): " + Rms(rmsFullScale),
                        "peak |sample| in that window: " + Rms(peakFullScale),
                        "rms x live gain 1.00: " + Rms(energyAtFull),
                        "rms x live gain 0.25: " + Rms(energyAtQuarter),
                        "rms x live gain 0.00: " + Rms(energyAtMute),
                        "audible floor used: " + Rms(AudibleRmsFloor) + " (-60 dBFS)",
                        "silence-fallback warnings this test: " + silentGainFallbackWarnings.Count,
                        "source.isPlaying as Unity reports it: " + source.isPlaying,
                        "output sample rate / speaker mode: " + AudioSettings.outputSampleRate +
                        " / " + AudioSettings.speakerMode,
                        "engine 'no audio listeners' warnings this test: " +
                        missingAudioListenerWarnings.Count,
                        "not claimed: a captured mixer buffer or a human ear; the figures above " +
                        "are decoded samples times the gain the live node carries."
                    });
                Debug.Log("D8 audible evidence:" + Environment.NewLine + evidence);
                WriteAudioEvidence("ambience-rms-" + clip.name, evidence);
            }
            else
            {
                yield return ApplyVolumeRoutine(1f);
                var gainAtFull = bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master);
                yield return ApplyVolumeRoutine(0.25f);
                var gainAtQuarter = bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master);
                yield return ApplyVolumeRoutine(0f);
                var gainAtMute = bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master);
                Assert.That(gainAtFull, Is.EqualTo(1f).Within(0.001f));
                Assert.That(gainAtQuarter, Is.EqualTo(0.25f).Within(0.001f));
                Assert.That(gainAtMute, Is.EqualTo(0f).Within(0.0001f));
            }

            // One frame of the panel with the readout at the top of its range, so the same
            // run leaves a picture next to the numbers it was judged on.
            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            if (HasProductionAudio())
            {
                var master = MasterVolumeSlider();
                Assert.That(master, Is.Not.Null);
                Assert.That(master.value, Is.EqualTo(0f).Within(0.001f));
                yield return Capture("04-settings-panel-volume-at-mute-after-rms-run");
                master.value = 1f;
                Assert.That(
                    bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master),
                    Is.EqualTo(1f).Within(0.001f));
                yield return Capture("05-settings-panel-volume-at-full-after-rms-run");
            }
            else
            {
                Assert.That(
                    view.VolumeValueText.text,
                    Is.EqualTo(Day1View.VolumeLabel + " 0%"));
                yield return Capture("04-settings-panel-volume-at-mute-after-rms-run");
                view.VolumeSlider.value = 1f;
                Assert.That(
                    view.VolumeValueText.text,
                    Is.EqualTo(Day1View.VolumeLabel + " 100%"));
                yield return Capture("05-settings-panel-volume-at-full-after-rms-run");
            }
            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The compatibility decision, checked against the real boot rather than a
        /// store call: a save the previous build wrote has no settings block at all,
        /// and it must still resume the day.
        /// </summary>
        [UnityTest]
        public IEnumerator ASaveFromThePreviousBuildStillResumesWithDefaultSettings()
        {
            yield return LoadSceneAndWait();
            yield return AdvanceToReady();

            var written = File.ReadAllText(SlotPath());
            var legacy = WithoutSettingsBlock(written);
            StringAssert.DoesNotContain("settings", legacy);
            Assert.That(
                legacy,
                Does.Contain("\"phase\":1"),
                "precondition: the file this build wrote carries the Ready phase, so " +
                "resuming it is distinguishable from starting a new day.");
            File.WriteAllText(SlotPath(), legacy);

            yield return LoadSceneAndWait();

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "the old save must resume, not fall back to a new day.");
            var settings = bootstrap.Flow.Snapshot.Settings;
            Assert.That(settings.AutoSave, Is.True);
            Assert.That(settings.Tips, Is.True);
            Assert.That(settings.VolumeForAudio, Is.EqualTo(Day1Settings.DefaultVolume));
            Assert.That(view.AutoSaveToggle.isOn, Is.True);
            Assert.That(view.TipsVisible, Is.False, "Old-save defaults must not restore removed diagnostic text.");
            Assert.That(
                view.NoticeVisible,
                Is.False,
                "loading a save that simply predates the block is not a failure to report.");

            ArchiveSaveFile("03-legacy-save-without-settings", SlotPath());
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// D6 and D8 meet here: the quarantined save carried autosave off, and that
        /// value must not be inherited by the day that replaces it. The refusal is by
        /// version, so the bytes go to the .bad copy and the fresh session starts from
        /// the defaults with its opening write intact.
        /// </summary>
        [UnityTest]
        public IEnumerator ARejectedSaveDoesNotBringItsAutoSaveSettingAlong()
        {
            yield return LoadSceneAndWait();
            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.AutoSaveToggle.isOn = false;
            Assert.That(ReadSaveFile().Settings.AutoSave, Is.False);

            var rejected = File.ReadAllText(SlotPath());
            File.WriteAllText(SlotPath(), "{ this is not valid json");

            yield return LoadSceneAndWait(stepThroughMenu: false);

            var badCopyPath = new JsonDay1SaveStore(
                SlotPath(), bootstrap.Flow.Snapshot.Schema).BadCopyPath;
            Assert.That(File.Exists(badCopyPath), Is.True,
                "precondition: the D6 quarantine still fires with the settings in place.");
            Assert.That(File.ReadAllText(badCopyPath), Is.EqualTo("{ this is not valid json"));

            var opening = ReadSaveFile();
            Assert.That(opening.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(
                opening.Settings.AutoSave,
                Is.True,
                "a refused save cannot vote on the new day's settings: it could not be " +
                "read, and the web falls back to the same defaults (:283).");
            Assert.That(view.AutoSaveToggle.isOn, Is.True);
            Assert.That(view.NoticeVisible, Is.True);
            Assert.That(
                view.NoticeText.text,
                Is.EqualTo(Day1BadSavePolicy.NoticeText));

            ArchiveSaveFile("04-after-quarantine-settings-default", SlotPath());
            AssertNoUnexpectedErrors();
        }

        private IEnumerator LoadSceneAndWait(bool stepThroughMenu = true)
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            bootstrap = UnityEngine.Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);

            // Resolved on every boot, before any capture: the frame presenter adds a
            // nested Canvas of its own, and stage 4b learned the hard way that a shot
            // taken with rootCanvas still null fails as "Canvas missing".
            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null, "Day1View is not under a Canvas");

            if (stepThroughMenu)
            {
                yield return StepThroughTheMenu();
            }
        }

        /// <summary>
        /// Stage 6 moved the boot: the day now starts behind the door (row G1, because the
        /// web's init() ends in showMainMenu()). This suite is about the settings and the
        /// writes, so it walks straight through - 继续游戏 when the door has something to
        /// continue (the seeded-save cases) and 开始新游戏 when it does not (the cases that
        /// boot on an empty slot). Those two presses are the only ways out of the web's
        /// menu, and each leaves the case in the state it had before the menu existed,
        /// which is what keeps this batch's screenshots comparable pixel for pixel with the
        /// last three batches'. The door itself is tested by Day1MenuPlayModeTests.
        /// </summary>
        private bool HasProductionAudio()
        {
            return bootstrap != null && bootstrap.ProductionAudio != null && bootstrap.ProductionAudio.IsConfigured;
        }

        private IEnumerator WaitForProductionAmbienceClip(float timeoutSeconds = 5f)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (bootstrap != null && bootstrap.ProductionAudio != null &&
                    bootstrap.ProductionAudio.Ambience != null &&
                    bootstrap.ProductionAudio.Ambience.clip != null)
                {
                    yield break;
                }

                yield return null;
            }
        }

        private Slider MasterVolumeSlider()
        {
            var audio = view.SettingsPanel.GetComponentInChildren<AudioSettingsPanel>(true);
            return audio == null ? null : audio.transform.Find("AudioSlider0")?.GetComponent<Slider>();
        }

        private IEnumerator StepThroughTheMenu()
        {
            if (!view.MenuVisible)
            {
                yield break;
            }

            yield return Day1Walkthrough.WaitSettled(view);
            if (view.ContinueButton != null && view.ContinueButton.interactable)
            {
                view.ContinueButton.onClick.Invoke();
            }
            else
            {
                view.NewGameButton.onClick.Invoke();
            }

            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(
                view.MenuVisible,
                Is.False,
                "the day is still behind the door, so every capture in this suite would " +
                "photograph the menu instead of the settings.");

            yield return Day1Walkthrough.SkipBlockingCinematics(view, bootstrap);
        }

        private IEnumerator AdvanceToReady()
        {
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, new List<string>());

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "precondition: the opening was clicked through to Ready.");
        }

        /// <summary>
        /// Moves the slider and leaves the panel, which is where the view commits a
        /// dragged value: one forced write per deliberate change rather than one per
        /// tick of the handle.
        /// </summary>
        private IEnumerator ApplyVolumeRoutine(float volume)
        {
            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            if (HasProductionAudio())
            {
                var master = MasterVolumeSlider();
                Assert.That(master, Is.Not.Null, "Formal AudioSettingsPanel master slider missing.");
                master.value = volume;
            }
            else
            {
                view.VolumeSlider.value = volume;
            }

            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            if (HasProductionAudio())
            {
                Assert.That(
                    bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master),
                    Is.EqualTo(volume).Within(0.0001f),
                    "precondition: the committed volume reached the live device audio preferences.");
            }
            else
            {
                Assert.That(
                    bootstrap.Flow.Snapshot.Settings.VolumeForAudio,
                    Is.EqualTo(volume).Within(0.0001f),
                    "precondition: the committed volume reached the live session.");
            }
        }

        /// <summary>
        /// Root mean square of a decoded sample window, accumulated in double so a
        /// 44,100-sample sum cannot drift the third decimal the paper quotes.
        /// </summary>
        private static float RootMeanSquare(float[] samples, int offset, int length)
        {
            double sumOfSquares = 0d;
            for (var index = offset; index < offset + length; index++)
            {
                sumOfSquares += (double)samples[index] * samples[index];
            }

            return (float)Math.Sqrt(sumOfSquares / length);
        }

        /// <summary>
        /// The loudest single sample in the same window, kept beside the RMS so a bed that
        /// is quiet on average but has one loud transient cannot be mistaken for a steady
        /// signal, or the other way round.
        /// </summary>
        private static float PeakAbsolute(float[] samples, int offset, int length)
        {
            var peak = 0f;
            for (var index = offset; index < offset + length; index++)
            {
                var magnitude = Math.Abs(samples[index]);
                if (magnitude > peak)
                {
                    peak = magnitude;
                }
            }

            return peak;
        }

        private static string Rms(float value)
        {
            return value.ToString("0.00000000", CultureInfo.InvariantCulture);
        }

        private static void WriteAudioEvidence(string name, string content)
        {
            Directory.CreateDirectory(AudioEvidenceDir);
            var path = Path.Combine(AudioEvidenceDir, name + ".txt");
            File.WriteAllText(path, content);
            Debug.Log("Day1SettingsPlayModeTests wrote audio evidence " + path);
        }

        private void OnLogMessageReceived(
            string condition,
            string stackTrace,
            LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
            {
                unexpectedLogs.Add(type);
                return;
            }

            // Only these two sentences are tracked: each is a claim this row makes about the
            // sound path, one from the project and one from the engine.
            if (type == LogType.Warning && condition != null)
            {
                if (condition.IndexOf(
                        SilentGainFallbackPhrase,
                        StringComparison.Ordinal) >= 0)
                {
                    silentGainFallbackWarnings.Add(condition);
                }

                if (condition.IndexOf(
                        MissingAudioListenerPhrase,
                        StringComparison.Ordinal) >= 0)
                {
                    missingAudioListenerWarnings.Add(condition);
                }
            }
        }

        private void AssertNoUnexpectedErrors()
        {
            Assert.That(
                unexpectedLogs,
                Is.Empty,
                "unexpected Unity error or exception was logged during the test.");
        }

        private static string SaveDir()
        {
            return Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath,
                Environment.GetCommandLineArgs());
        }

        private static string SlotPath()
        {
            return Path.Combine(
                SaveDir(),
                "neon-teahouse-day1-save.json");
        }

        private static Day1Snapshot ReadSaveFile()
        {
            return JsonUtility.FromJson<Day1Snapshot>(File.ReadAllText(SlotPath()));
        }

        /// <summary>
        /// Cuts the settings block off a snapshot this build serialized, leaving the
        /// exact bytes the previous build wrote. Same helper as the EditMode fixture,
        /// duplicated because the two test assemblies cannot see each other's internals.
        /// </summary>
        private static string WithoutSettingsBlock(string json)
        {
            var start = json.IndexOf(",\"settings\"", StringComparison.Ordinal);
            Assert.That(
                start,
                Is.GreaterThan(0),
                "precondition: the settings block is the last member of the snapshot.");
            return json.Substring(0, start) + "}";
        }

        private static void DeleteSlotAndBadCopy()
        {
            // Two slot names, both swept: since the campaign slot landed HasSave answers for
            // either file and Day1SaveSlots.Resolve reads whichever one is on disk, so a
            // leftover campaign save would keep the resume guard awake behind this suite's back.
            var saveDir = SaveDir();
            var slotFiles = new List<string>();
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-day1-save*.json"));
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-changan-save*.json"));
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-audio-preferences*"));

            foreach (var path in slotFiles)
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Same seam as Day1VisualVerificationTests.Capture: ScreenCapture is unavailable
        /// under batchmode -runTests, so the Game View is replaced by an explicit camera
        /// render into a RenderTexture. The 1:1 scale treatment is shared through
        /// Day1CaptureFidelity rather than repeated here.
        /// </summary>
        private IEnumerator Capture(string name)
        {
            yield return null;

            var cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "MainCamera missing");
            Assert.That(rootCanvas, Is.Not.Null, "Canvas missing");
            var canvas = rootCanvas;

            var prevMode = canvas.renderMode;
            var prevCamera = canvas.worldCamera;
            var prevPlane = canvas.planeDistance;
            var prevOrder = canvas.sortingOrder;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            // The character is drawn by a renderer whose runtime sortingOrder starts at
            // 0, which would cover the panel inside a camera render. The real UI canvas is
            // Overlay and therefore always on top, so mirror that for the shot only.
            canvas.sortingOrder = short.MaxValue;

            // Batchmode's screen is 640x480, so this canvas' CanvasScaler leaves
            // scaleFactor at 0.3849 and a 24px label bakes into a 9.24px bitmap that the
            // 1920x1080 target magnifies ~2.6x - 173 ink colours, no pure white, ~23.4px
            // advance. Pinning to 1:1 before the meshes are regenerated is what makes the
            // shot show the grid a 1920x1080 player gets; see Day1CaptureFidelity for the
            // measured pair (devPerDesign 0.866025 -> 1.000000).
            var pin = Day1CaptureFidelity.Pin(canvas);

            var texture = new RenderTexture(1920, 1080, 24);
            var prevActive = RenderTexture.active;
            cam.targetTexture = texture;
            cam.Render();
            RenderTexture.active = texture;
            var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            pixels.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prevActive;

            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCamera;
            canvas.planeDistance = prevPlane;
            canvas.sortingOrder = prevOrder;

            // Undo the pin and rebuild under the canvas' own scale, so nothing about the
            // capture leaks into the frames the other assertions still have to observe.
            pin.Dispose();

            var png = pixels.EncodeToPNG();
            UnityEngine.Object.Destroy(texture);
            UnityEngine.Object.Destroy(pixels);

            Directory.CreateDirectory(ShotDir);
            var path = Path.Combine(ShotDir, name + ".png");
            File.WriteAllBytes(path, png);
            Assert.That(File.Exists(path), Is.True, "Screenshot not written: " + path);
            Debug.Log("Day1SettingsPlayModeTests captured " + path);
        }

        private static void ArchiveSaveSample(string tag)
        {
            ArchiveSaveFile(tag, SlotPath());
        }

        private static void ArchiveSaveFile(string tag, string sourcePath)
        {
            Directory.CreateDirectory(SettingsEvidenceDir);
            File.Copy(
                sourcePath,
                Path.Combine(SettingsEvidenceDir, tag + Path.GetExtension(sourcePath)),
                true);
            Debug.Log("Day1SettingsPlayModeTests archived " + tag + " to " +
                SettingsEvidenceDir);
        }
    }
}
