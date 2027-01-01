#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Audio;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionVideoPlaybackTests
    {
        private Day1Bootstrap boot;
        private GameObject playerHost;
        private FormalCinematicControls formalControls;
        private CinematicPlayer player;
        private Day1Content content;
        private Day1Snapshot state;
        private string evidence;
        private float lastMeanLuma, lastStdLuma, lastGreenFraction;
        private float lastEdgeMeanLuma;

        private sealed class VideoCase
        {
            public readonly string CueId;
            public readonly int Day;
            public readonly string Grade;
            public readonly double SeekSeconds;
            public readonly int FinaleFlowVersion;
            public readonly string Outcome;
            public readonly float MinMeanLuma;

            public VideoCase(string cueId, int day, string grade, double seekSeconds, int finaleFlowVersion = 1, string outcome = "partner", float minMeanLuma = 0.08f)
            {
                CueId = cueId;
                Day = day;
                Grade = grade;
                SeekSeconds = seekSeconds;
                FinaleFlowVersion = finaleFlowVersion;
                Outcome = outcome;
                MinMeanLuma = minMeanLuma;
            }
        }

        private static readonly VideoCase[] Cases =
        {
            new VideoCase("film-01", 1, "A", 15.5, 3),
            new VideoCase("film-day2-transition", 2, "A", 3.4, 3, "partner", 0.04f),
            new VideoCase("film-02-A", 3, "A", 13.5),
            new VideoCase("film-02-B", 3, "B", 5.2),
            new VideoCase("film-02-C", 3, "C", 5.0),
            new VideoCase("film-03-A", 4, "A", 11.5),
            new VideoCase("film-03-B", 4, "B", 6.5),
            new VideoCase("film-03-C", 4, "C", 2.0),
            new VideoCase("film-04", 4, "A", 4.5, 1),
            new VideoCase("film-epilogue-fire", 4, "A", 19.5, 3),
            new VideoCase("film-epilogue-partner", 4, "A", 61.0, 3),
            new VideoCase("film-epilogue-sheltered", 4, "A", 3.8, 3, "sheltered", 0.04f),
        };

        [UnityTest, Timeout(420000)]
        public IEnumerator AllNineVideosDecodeWithAutoHideControlsAndCasEnhancement()
        {
            var rootEvidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            if (string.IsNullOrWhiteSpace(rootEvidence))
                rootEvidence = Path.Combine(Path.GetTempPath(), "neon-teahouse-video-test");
            evidence = Path.Combine(rootEvidence, "production-videos");
            Directory.CreateDirectory(evidence);

            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;

            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            var audioDirector = Object.FindAnyObjectByType<AudioDirector>();

            if (boot.Cinematics != null)
            {
                boot.Cinematics.ResetSession();
                var emptyMedia = ScriptableObject.CreateInstance<CinematicCatalog>();
                boot.ConfigureCinematics(emptyMedia);
                Object.Destroy(emptyMedia);
                boot.Cinematics.enabled = false;
                var oldCanvas = boot.View.GetComponentsInChildren<Canvas>(true)
                    .FirstOrDefault(x => x.name == "CinematicCanvas");
                if (oldCanvas != null && oldCanvas.gameObject != boot.View.GetComponentInParent<Canvas>().gameObject)
                    Object.Destroy(oldCanvas.gameObject);
            }

            boot.View.CloseMenu();
            for (var deadline = Time.realtimeSinceStartup + 2f;
                 boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline;)
                yield return null;
            yield return null;

            if (boot.View.GetComponentsInChildren<FormalCinematicControls>(true).All(x => x.IsBound))
            {
                var prefab = Resources.Load<FormalCinematicControls>(FormalCinematicControls.ResourcePath);
                Assert.That(prefab, Is.Not.Null, "FormalCinematicControls prefab must exist.");
                formalControls = Object.Instantiate(prefab, boot.View.transform, false);
            }

            var catalog = boot.View.ImportedPageArt.cinematics;
            var narrative = FourDayNarrativeContent.Load(
                File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));

            playerHost = new GameObject("Production video verification");
            player = playerHost.AddComponent<CinematicPlayer>();
            player.Configure(boot.View, catalog);
            if (audioDirector != null) player.BindAudioDirector(audioDirector);
            player.RefreshRequested += () => player.Sync(content, state);

            var videoFinishedCount = 0;
            var boundaryFinishedCount = 0;
            string finishedId = null;
            bool finishedSkipped = false;
            bool finishedFailed = false;
            player.VideoFinished += (id, skipped, failed) =>
            {
                videoFinishedCount++;
                finishedId = id;
                finishedSkipped = skipped;
                finishedFailed = failed;
            };
            player.BoundaryFinished += (cue, skipped) =>
            {
                boundaryFinishedCount++;
                finishedId = cue.id;
                finishedSkipped = skipped;
                finishedFailed = false;
            };

            var vp = player.GetComponent<VideoPlayer>();
            Assert.That(vp, Is.Not.Null);
            var reportEntries = new List<string>();

            foreach (var testCase in Cases)
            {
                player.ResetSession();
                videoFinishedCount = 0;
                boundaryFinishedCount = 0;
                finishedId = null;

                var cue = catalog.cues.Single(x => x.id == testCase.CueId);
                Assert.That(cue.video, Is.Not.Null, testCase.CueId);

                content = Day1ContentLoader.Load(
                    File.ReadAllText("Assets/NeonTeahouse/Data/day" + testCase.Day + ".json"),
                    DayContentShape.ForDay(testCase.Day));
                narrative.Attach(content, testCase.Day);

                state = new Day1Snapshot
                {
                    campaignId = "productionvideotest",
                    day = testCase.Day,
                    phase = Day1Phase.Narrative,
                    grade = testCase.Grade,
                    finaleFlowVersion = testCase.FinaleFlowVersion,
                    tomoriOutcome = testCase.Outcome,
                    openingRitualCompleted = true,
                    seenModuleIntros = new List<string> { "hotspots" },
                    narrativeRevision = narrative.revision,
                    narrativeCursor = new NarrativeCursor
                    {
                        sequenceId = cue.sequenceId,
                        nodeId = cue.startNodeId
                    }
                };
                if (testCase.CueId == "film-04")
                    state.completedCinematics.Add("film-epilogue-transition");
                state = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(state));
                var beforeJson = JsonUtility.ToJson(state);

                boot.View.Render(state, content);
                for (var deadline = Time.realtimeSinceStartup + 3f;
                     boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline;)
                    yield return null;

                var syncStartTime = Time.realtimeSinceStartup;
                player.Sync(content, state);
                yield return null;

                Assert.That(player.IsBlocking, Is.True, testCase.CueId);
                Assert.That(player.IsPlayingVideo, Is.True, testCase.CueId);
                Assert.That(player.VideoEnhancementActive, Is.True, testCase.CueId + " GPU CAS sharpening material must be active.");
                Assert.That(player.CurrentCueId, Is.EqualTo(testCase.CueId));
                Assert.That(player.LastPlaybackError, Is.Null, testCase.CueId);

                var prepareDeadline = Time.realtimeSinceStartup + 12f;
                while (!vp.isPrepared && player.IsPlayingVideo && Time.realtimeSinceStartup < prepareDeadline)
                    yield return null;
                Assert.That(player.LastPlaybackError, Is.Null, testCase.CueId + ": " + player.LastPlaybackError);
                Assert.That(vp.isPrepared, Is.True, testCase.CueId + " failed to prepare.");

                if (testCase.CueId == "film-03-A")
                {
                    yield return SeekTo(vp, testCase.SeekSeconds);

                    // Wait until fade-in curtain has completely cleared (>= 0.7s) and frames have presented.
                    while (Time.realtimeSinceStartup - syncStartTime < 0.7f)
                        yield return null;
                    for (var f = 0; f < 4; f++)
                        yield return null;

                    var visibleDeadline = Time.realtimeSinceStartup + 1.0f;
                    while (player.HeadingAlpha <= 0.90f && Time.realtimeSinceStartup < visibleDeadline)
                        yield return null;
                    Assert.That(player.HeadingAlpha, Is.GreaterThan(0.90f),
                        testCase.CueId + " title bar should be visible during the 1-2s hold window.");
                    Assert.That(player.VideoControlsAlpha, Is.GreaterThan(0.90f),
                        testCase.CueId + " controls should be briefly visible during initial hold.");
                    Assert.That(vp.isPlaying, Is.True, testCase.CueId + " should be actively playing before title-visible capture.");
                    Assert.That(vp.frame, Is.GreaterThanOrEqualTo(0), testCase.CueId);
                    yield return CaptureAndCheckPixels("film-03-A-title-visible", expectHeadingHidden: false, expectControlsHidden: false);

                    var fadeDeadline = Time.realtimeSinceStartup + 4.5f;
                    while ((player.HeadingAlpha > 0.01f || player.VideoControlsAlpha > 0.01f) && Time.realtimeSinceStartup < fadeDeadline)
                        yield return null;
                    Assert.That(player.HeadingAlpha, Is.LessThanOrEqualTo(0.01f),
                        testCase.CueId + " title bar should fade out after hold.");
                    Assert.That(player.VideoControlsAlpha, Is.LessThanOrEqualTo(0.01f),
                        testCase.CueId + " bottom buttons should auto-hide during video playback.");

                    yield return SeekTo(vp, testCase.SeekSeconds);
                    for (var f = 0; f < 4; f++)
                        yield return null;
                }
                else
                {
                    while (Time.realtimeSinceStartup - syncStartTime < 0.7f)
                        yield return null;
                    var fadeDeadline = Time.realtimeSinceStartup + 4.5f;
                    while ((player.HeadingAlpha > 0.01f || player.VideoControlsAlpha > 0.01f) && Time.realtimeSinceStartup < fadeDeadline)
                        yield return null;
                    Assert.That(player.HeadingAlpha, Is.LessThanOrEqualTo(0.01f),
                        testCase.CueId + " title bar should fade out after hold.");
                    Assert.That(player.VideoControlsAlpha, Is.LessThanOrEqualTo(0.01f),
                        testCase.CueId + " bottom buttons should auto-hide during video playback.");

                    yield return SeekTo(vp, testCase.SeekSeconds);
                    for (var f = 0; f < 4; f++)
                        yield return null;
                }

                Assert.That(vp.isPlaying, Is.True, testCase.CueId + " should be actively playing before capture.");
                Assert.That(vp.frame, Is.GreaterThanOrEqualTo(0), testCase.CueId);

                yield return CaptureAndCheckPixels(testCase.CueId, expectHeadingHidden: true, expectControlsHidden: true);
                Assert.That(lastMeanLuma, Is.GreaterThan(testCase.MinMeanLuma), testCase.CueId + " decoded frame too dark: " + lastMeanLuma);
                Assert.That(lastStdLuma, Is.GreaterThan(0.03f), testCase.CueId + " decoded frame too flat: " + lastStdLuma);
                Assert.That(lastGreenFraction, Is.LessThan(0.70f), testCase.CueId + " decoded frame looks green-corrupted.");

                if (testCase.CueId == "film-epilogue-partner")
                {
                    // Capture a second high-action frame (two-headed boss at 48s) completely unobstructed.
                    yield return SeekTo(vp, 48.0);
                    for (var f = 0; f < 4; f++)
                        yield return null;
                    yield return CaptureAndCheckPixels("film-epilogue-partner-boss", expectHeadingHidden: true, expectControlsHidden: true);
                    Assert.That(lastMeanLuma, Is.GreaterThan(0.08f));

                    // Return to 61s (bilingual subtitle frame) and test Space pause -> auto-reveal controls -> Space resume -> auto-hide again.
                    yield return SeekTo(vp, 61.0);
                    for (var f = 0; f < 4; f++)
                        yield return null;
                }

                if (testCase.CueId == "film-03-A" || testCase.CueId == "film-epilogue-partner")
                {
                    // Verify Spacebar shortcut toggles pause/resume and auto-reveals/re-hides controls without skipping playback.
                    Assert.That(player.TryTogglePauseByShortcut(), Is.True, testCase.CueId + " Space shortcut should pause.");
                    yield return null;
                    yield return null;
                    Assert.That(vp.isPlaying, Is.False, testCase.CueId + " Space shortcut did not pause VideoPlayer.");
                    Assert.That(player.IsPlayingVideo, Is.True, testCase.CueId + " Space shortcut must not skip video.");
                    Assert.That(player.VideoControlsAlpha, Is.GreaterThan(0.90f), testCase.CueId + " pausing must auto-reveal controls.");
                    Assert.That(Find("CinematicPause").GetComponentInChildren<Text>().text, Is.EqualTo("继续播放"));
                    if (testCase.CueId == "film-epilogue-partner")
                        yield return CaptureAndCheckPixels("film-epilogue-partner-paused", expectHeadingHidden: true, expectControlsHidden: false);

                    Assert.That(player.TryTogglePauseByShortcut(), Is.True, testCase.CueId + " Space shortcut should resume.");
                    yield return null;
                    yield return null;
                    Assert.That(vp.isPlaying, Is.True, testCase.CueId + " Space shortcut did not resume VideoPlayer.");
                    Assert.That(player.IsPlayingVideo, Is.True, testCase.CueId + " Space shortcut resume must remain in video.");
                    Assert.That(Find("CinematicPause").GetComponentInChildren<Text>().text, Is.EqualTo("暂停"));

                    var rehideDeadline = Time.realtimeSinceStartup + 3.0f;
                    while (player.VideoControlsAlpha > 0.01f && Time.realtimeSinceStartup < rehideDeadline)
                        yield return null;
                    Assert.That(player.VideoControlsAlpha, Is.LessThanOrEqualTo(0.01f),
                        testCase.CueId + " controls must auto-hide again after resuming playback.");
                }

                // Wake hidden controls (same path as pointer move / tap) and verify Pause + Skip buttons work cleanly.
                player.RevealVideoControls(immediate: true);
                yield return null;
                Assert.That(player.VideoControlsAlpha, Is.GreaterThan(0.90f), testCase.CueId + " RevealVideoControls did not show controls.");

                // Verify Pause button works
                Press(Find("CinematicPause"));
                yield return null;
                yield return null;
                Assert.That(vp.isPlaying, Is.False, testCase.CueId + " pause did not pause VideoPlayer.");
                Assert.That(Find("CinematicPause").GetComponentInChildren<Text>().text, Is.EqualTo("继续播放"));

                // Verify Skip button works and restores original dialogue untouched
                Press(Find("CinematicSkip"));
                yield return null;
                yield return null;
                Assert.That(player.IsPlayingVideo, Is.False, testCase.CueId);
                Assert.That(player.IsBlocking, Is.False, testCase.CueId);
                Assert.That(player.LastPlaybackError, Is.Null, testCase.CueId);
                Assert.That(JsonUtility.ToJson(state), Is.EqualTo(beforeJson), testCase.CueId + " mutated state.");

                if (cue.IsBoundary)
                {
                    Assert.That(boundaryFinishedCount, Is.EqualTo(1), testCase.CueId);
                    Assert.That(videoFinishedCount, Is.Zero, testCase.CueId);
                }
                else
                {
                    Assert.That(videoFinishedCount, Is.EqualTo(1), testCase.CueId);
                    Assert.That(boundaryFinishedCount, Is.Zero, testCase.CueId);
                }
                Assert.That(finishedId, Is.EqualTo(testCase.CueId));
                Assert.That(finishedSkipped, Is.True);
                Assert.That(finishedFailed, Is.False);

                var expectedNode = NarrativeSequencePlayer.Current(content, state);
                Assert.That(expectedNode, Is.Not.Null);
                Assert.That(expectedNode.id, Is.EqualTo(cue.startNodeId));
                Assert.That(boot.View.DialogueText.text, Does.Contain(expectedNode.text));

                var greenStr = lastGreenFraction.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                reportEntries.Add(
                    "{\"cueId\":\"" + testCase.CueId + "\",\"clip\":\"" + cue.video.name +
                    "\",\"width\":" + cue.video.width + ",\"height\":" + cue.video.height +
                    ",\"audioTracks\":" + cue.video.audioTrackCount +
                    ",\"meanLuma\":" + lastMeanLuma.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) +
                    ",\"stdLuma\":" + lastStdLuma.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) +
                    ",\"greenFraction\":" + greenStr + "}");
            }

            File.WriteAllText(
                Path.Combine(evidence, "result.json"),
                "{\"verifiedCues\":" + Cases.Length + ",\"items\":[" + string.Join(",", reportEntries) + "]}");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CutsceneVideoFillsFullViewportEvenUnderIntegerLetterbox()
        {
            var rootEvidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            if (string.IsNullOrWhiteSpace(rootEvidence))
                rootEvidence = Path.Combine(Path.GetTempPath(), "neon-teahouse-video-test");
            evidence = Path.Combine(rootEvidence, "production-videos");
            Directory.CreateDirectory(evidence);

            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;

            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            var audioDirector = Object.FindAnyObjectByType<AudioDirector>();

            if (boot.Cinematics != null)
            {
                boot.Cinematics.ResetSession();
                var emptyMedia = ScriptableObject.CreateInstance<CinematicCatalog>();
                boot.ConfigureCinematics(emptyMedia);
                Object.Destroy(emptyMedia);
                boot.Cinematics.enabled = false;
                var oldCanvas = boot.View.GetComponentsInChildren<Canvas>(true)
                    .FirstOrDefault(x => x.name == "CinematicCanvas");
                if (oldCanvas != null && oldCanvas.gameObject != boot.View.GetComponentInParent<Canvas>().gameObject)
                    Object.Destroy(oldCanvas.gameObject);
            }

            boot.View.CloseMenu();
            for (var deadline = Time.realtimeSinceStartup + 2f;
                 boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline;)
                yield return null;
            yield return null;

            if (boot.View.GetComponentsInChildren<FormalCinematicControls>(true).All(x => x.IsBound))
            {
                var prefab = Resources.Load<FormalCinematicControls>(FormalCinematicControls.ResourcePath);
                Assert.That(prefab, Is.Not.Null);
                formalControls = Object.Instantiate(prefab, boot.View.transform, false);
            }

            var catalog = boot.View.ImportedPageArt.cinematics;
            var narrative = FourDayNarrativeContent.Load(
                File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var cue = catalog.cues.Single(x => x.id == "film-03-A");

            content = Day1ContentLoader.Load(
                File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"),
                DayContentShape.ForDay(4));
            narrative.Attach(content, 4);

            state = new Day1Snapshot
            {
                campaignId = "productionvideointegerfill",
                day = 4,
                phase = Day1Phase.Narrative,
                grade = "A",
                finaleFlowVersion = 1,
                tomoriOutcome = "partner",
                narrativeRevision = narrative.revision,
                narrativeCursor = new NarrativeCursor { sequenceId = cue.sequenceId, nodeId = cue.startNodeId }
            };
            state = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(state));

            boot.View.Render(state, content);
            for (var deadline = Time.realtimeSinceStartup + 3f;
                 boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline;)
                yield return null;

            playerHost = new GameObject("Production video integer-letterbox verification");
            player = playerHost.AddComponent<CinematicPlayer>();
            player.Configure(boot.View, catalog);
            if (audioDirector != null) player.BindAudioDirector(audioDirector);

            var vp = player.GetComponent<VideoPlayer>();
            var syncStartTime = Time.realtimeSinceStartup;
            player.Sync(content, state);
            yield return null;

            var prepareDeadline = Time.realtimeSinceStartup + 12f;
            while (!vp.isPrepared && player.IsPlayingVideo && Time.realtimeSinceStartup < prepareDeadline)
                yield return null;
            Assert.That(vp.isPrepared, Is.True, player.LastPlaybackError);

            while (Time.realtimeSinceStartup - syncStartTime < 0.7f)
                yield return null;
            var fadeDeadline = Time.realtimeSinceStartup + 4.5f;
            while ((player.HeadingAlpha > 0.01f || player.VideoControlsAlpha > 0.01f) && Time.realtimeSinceStartup < fadeDeadline)
                yield return null;
            Assert.That(player.HeadingAlpha, Is.LessThanOrEqualTo(0.01f),
                "film-03-A integer-mode title bar should fade out before capture.");
            Assert.That(player.VideoControlsAlpha, Is.LessThanOrEqualTo(0.01f),
                "film-03-A integer-mode controls should auto-hide before capture.");

            yield return SeekTo(vp, 11.5);
            for (var f = 0; f < 4; f++)
                yield return null;

            // Simulate a 1600x900 display in default integer-pixel mode (Scale = 2 -> Day1View is 1280x720).
            // The cutscene overlay, video, and controls must expand to fill the entire 1600x900 viewport.
            yield return CaptureAndCheckPixels("film-03-A-1600x900-integer-mode", 1600, 900, 2f, expectDay1ViewInset: true, expectHeadingHidden: true, expectControlsHidden: true);
            Assert.That(lastMeanLuma, Is.GreaterThan(0.08f));
            Assert.That(lastEdgeMeanLuma, Is.GreaterThan(0.03f), "Outer margin bands outside 1280x720 must display active video rather than black letterbox bars.");

            // Verify Spacebar shortcut toggles pause/resume and wakes controls under integer-letterbox viewport too.
            Assert.That(player.TryTogglePauseByShortcut(), Is.True, "1600x900 Space shortcut should pause.");
            yield return null;
            yield return null;
            Assert.That(vp.isPlaying, Is.False, "1600x900 Space shortcut did not pause VideoPlayer.");
            Assert.That(player.IsPlayingVideo, Is.True, "1600x900 Space shortcut must not skip video.");
            Assert.That(player.VideoControlsAlpha, Is.GreaterThan(0.90f), "1600x900 pause should reveal controls.");
            Assert.That(Find("CinematicPause").GetComponentInChildren<Text>().text, Is.EqualTo("继续播放"));

            Assert.That(player.TryTogglePauseByShortcut(), Is.True, "1600x900 Space shortcut should resume.");
            yield return null;
            yield return null;
            Assert.That(vp.isPlaying, Is.True, "1600x900 Space shortcut did not resume VideoPlayer.");
            Assert.That(player.IsPlayingVideo, Is.True, "1600x900 Space shortcut resume must remain in video.");
            Assert.That(Find("CinematicPause").GetComponentInChildren<Text>().text, Is.EqualTo("暂停"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BoundDialogueVoicesPlayAutomaticallyOnMatchingNarrativeNode()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;

            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            var audioDirector = Object.FindAnyObjectByType<AudioDirector>();
            if (boot.Cinematics != null)
            {
                boot.Cinematics.ResetSession();
                boot.Cinematics.enabled = false;
            }
            boot.View.CloseMenu();
            for (var deadline = Time.realtimeSinceStartup + 2f;
                 boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline;)
                yield return null;
            yield return null;

            var catalog = boot.View.ImportedPageArt.cinematics;
            Assert.That(catalog.voices.Count(x => x != null && x.audio != null), Is.EqualTo(225));

            var narrative = FourDayNarrativeContent.Load(
                File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            playerHost = new GameObject("Production voice verification");
            player = playerHost.AddComponent<CinematicPlayer>();
            player.Configure(boot.View, catalog);
            if (audioDirector != null) player.BindAudioDirector(audioDirector);

            foreach (var (day, seqId, nodeId, grade) in new[]
            {
                (1, "day1.post-tea", "day1.post-tea.27c9025b493a.1", "A"),
                (4, "day4.post-tea", "day4.post-tea.99fb494ac1e9.1", "A"),
            })
            {
                content = Day1ContentLoader.Load(
                    File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"),
                    DayContentShape.ForDay(day));
                narrative.Attach(content, day);
                state = new Day1Snapshot
                {
                    campaignId = "productionvoicetest",
                    day = day,
                    phase = Day1Phase.Narrative,
                    grade = grade,
                    finaleFlowVersion = 3,
                    tomoriOutcome = "partner",
                    openingRitualCompleted = true,
                    seenModuleIntros = new List<string> { "hotspots" },
                    narrativeRevision = narrative.revision,
                    narrativeCursor = new NarrativeCursor { sequenceId = seqId, nodeId = nodeId }
                };
                state.completedCinematics.Add("cg-01-A");
                state.completedCinematics.Add("film-03-A");
                state.completedCinematics.Add("cg-04-A");
                state = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(state));
                player.ResetSession();
                player.Sync(content, state);
                yield return null;
                yield return null;
                Assert.That(player.IsPlayingVoice, Is.True, "Expected dialogue voice playback at " + nodeId);
            }
        }

        private Button Find(string name) =>
            boot.View.GetComponentsInChildren<Button>(true).Single(x => x.name == name);

        private static void Press(Button button)
        {
            Assert.That(button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, button.name);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), button.name);
            Assert.That(hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform),
                Is.True, button.name + " covered by " + hits[0].gameObject.name);
            button.onClick.Invoke();
        }

        private static IEnumerator SeekTo(VideoPlayer vp, double targetSeconds)
        {
            var seekDone = false;
            VideoPlayer.EventHandler onSeek = _ => seekDone = true;
            vp.seekCompleted += onSeek;
            try
            {
                var clampedSeek = Math.Min(targetSeconds, Math.Max(0.5, vp.length - 0.8));
                vp.time = clampedSeek;
                var seekDeadline = Time.realtimeSinceStartup + 5f;
                while ((!seekDone && Math.Abs(vp.time - clampedSeek) > 1.5) && Time.realtimeSinceStartup < seekDeadline)
                    yield return null;
            }
            finally
            {
                vp.seekCompleted -= onSeek;
            }
        }

        private IEnumerator CaptureAndCheckPixels(string name, bool expectHeadingHidden, bool expectControlsHidden)
        {
            return CaptureAndCheckPixels(name, 1920, 1080, 3f, expectDay1ViewInset: false, expectHeadingHidden: expectHeadingHidden, expectControlsHidden: expectControlsHidden);
        }

        private IEnumerator CaptureAndCheckPixels(string name, int width, int height, float rootScaleFactor, bool expectDay1ViewInset, bool expectHeadingHidden, bool expectControlsHidden)
        {
            yield return null;
            var camera = Camera.main;
            var hostCanvas = boot.View.GetComponentInParent<Canvas>();
            var rootCanvas = hostCanvas != null ? hostCanvas.rootCanvas : null;
            Assert.That(rootCanvas, Is.Not.Null);
            var pixelCanvas = rootCanvas.GetComponent<IntegerPixelCanvas>();
            var scaler = rootCanvas.GetComponent<CanvasScaler>();
            var viewRect = (RectTransform)boot.View.transform;

            var oldPixelEnabled = pixelCanvas != null && pixelCanvas.enabled;
            var oldScalerEnabled = scaler != null && scaler.enabled;
            var oldMode = rootCanvas.renderMode;
            var oldWorldCamera = rootCanvas.worldCamera;
            var oldPlaneDistance = rootCanvas.planeDistance;
            var oldScaleFactor = rootCanvas.scaleFactor;
            var oldViewPos = viewRect.anchoredPosition;
            var oldTarget = camera.targetTexture;
            var oldRect = camera.rect;
            var oldAspect = camera.aspect;
            var oldActive = RenderTexture.active;

            var target = new RenderTexture(width, height, 24);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                if (pixelCanvas != null) pixelCanvas.enabled = false;
                if (scaler != null) scaler.enabled = false;
                camera.targetTexture = target;
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                camera.aspect = (float)width / height;

                rootCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                rootCanvas.worldCamera = camera;
                rootCanvas.planeDistance = 5f;
                rootCanvas.scaleFactor = rootScaleFactor;
                viewRect.anchoredPosition = Vector2.zero;

                DirtyAllTexts();
                Canvas.ForceUpdateCanvases();
                player.SyncViewportLayout();
                Canvas.ForceUpdateCanvases();

                var viewBounds = ScreenBounds(viewRect, camera);
                if (expectDay1ViewInset)
                {
                    Assert.That(viewBounds.width, Is.EqualTo(640f * rootScaleFactor).Within(2f), name + " Day1View should remain integer-scaled.");
                    Assert.That(viewBounds.height, Is.EqualTo(360f * rootScaleFactor).Within(2f), name + " Day1View should remain integer-scaled.");
                }

                var overlayRect = boot.View.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "CinematicOverlay");
                var videoRect = boot.View.GetComponentsInChildren<RawImage>(true).Single(x => x.name == "CinematicVideo").rectTransform;
                var overlayBounds = ScreenBounds(overlayRect, camera);
                var videoBounds = ScreenBounds(videoRect, camera);
                Assert.That(overlayBounds.xMin, Is.EqualTo(0f).Within(2f), name + " overlay xMin");
                Assert.That(overlayBounds.yMin, Is.EqualTo(0f).Within(2f), name + " overlay yMin");
                Assert.That(overlayBounds.width, Is.EqualTo(width).Within(2f), name + " overlay width");
                Assert.That(overlayBounds.height, Is.EqualTo(height).Within(2f), name + " overlay height");
                Assert.That(videoBounds.xMin, Is.EqualTo(0f).Within(2f), name + " video xMin");
                Assert.That(videoBounds.yMin, Is.EqualTo(0f).Within(2f), name + " video yMin");
                Assert.That(videoBounds.width, Is.EqualTo(width).Within(2f), name + " video width");
                Assert.That(videoBounds.height, Is.EqualTo(height).Within(2f), name + " video height");

                var controls = boot.View.GetComponentsInChildren<FormalCinematicControls>(true).FirstOrDefault(x => x.IsBound);
                Assert.That(controls, Is.Not.Null, name + " bound FormalCinematicControls missing");
                var controlsBounds = ScreenBounds((RectTransform)controls.transform, camera);
                Assert.That(controlsBounds.width, Is.EqualTo(width).Within(2f), name + " formal controls width");
                Assert.That(controlsBounds.height, Is.EqualTo(height).Within(2f), name + " formal controls height");

                var headingSurface = controls.transform.Find("HeadingSurface");
                Assert.That(headingSurface, Is.Not.Null, name + " HeadingSurface missing");
                Assert.That(headingSurface.gameObject.activeInHierarchy, Is.True, name + " HeadingSurface must remain active");
                var titleText = boot.View.GetComponentsInChildren<Text>(true).Single(x => x.name == "CinematicTitle");
                Assert.That(titleText.gameObject.activeInHierarchy, Is.True, name + " CinematicTitle must remain active");
                var headingGroup = headingSurface.GetComponent<CanvasGroup>();
                Assert.That(headingGroup, Is.Not.Null, name + " HeadingSurface CanvasGroup missing");
                if (expectHeadingHidden)
                    Assert.That(headingGroup.alpha, Is.LessThanOrEqualTo(0.01f), name + " HeadingSurface should be hidden");
                else
                    Assert.That(headingGroup.alpha, Is.GreaterThan(0.90f), name + " HeadingSurface should be visible");

                var expectedBtnWidth = 60f * width / 640f;
                var expectedBtnHeight = 16f * height / 360f;
                var saveButton = Find("CinematicSave");
                var pauseButton = Find("CinematicPause");
                var skipButton = Find("CinematicSkip");
                var saveBounds = ScreenBounds((RectTransform)saveButton.transform, camera);
                var pauseBounds = ScreenBounds((RectTransform)pauseButton.transform, camera);
                var skipBounds = ScreenBounds((RectTransform)skipButton.transform, camera);

                Assert.That(saveBounds.xMin, Is.EqualTo(0f).Within(2f), name + " CinematicSave xMin");
                Assert.That(saveBounds.yMin, Is.EqualTo(0f).Within(2f), name + " CinematicSave yMin");
                Assert.That(saveBounds.width, Is.EqualTo(expectedBtnWidth).Within(2f), name + " CinematicSave width");
                Assert.That(saveBounds.height, Is.EqualTo(expectedBtnHeight).Within(2f), name + " CinematicSave height");
                Assert.That(saveButton.GetComponentInChildren<Text>(true).fontSize, Is.EqualTo(8), name + " CinematicSave fontSize");

                Assert.That(pauseBounds.center.x, Is.EqualTo(width * 0.5f).Within(2f), name + " CinematicPause center.x");
                Assert.That(pauseBounds.yMin, Is.EqualTo(0f).Within(2f), name + " CinematicPause yMin");
                Assert.That(pauseBounds.width, Is.EqualTo(expectedBtnWidth).Within(2f), name + " CinematicPause width");
                Assert.That(pauseBounds.height, Is.EqualTo(expectedBtnHeight).Within(2f), name + " CinematicPause height");
                Assert.That(pauseButton.GetComponentInChildren<Text>(true).fontSize, Is.EqualTo(8), name + " CinematicPause fontSize");

                Assert.That(skipBounds.xMax, Is.EqualTo(width).Within(2f), name + " CinematicSkip xMax");
                Assert.That(skipBounds.yMin, Is.EqualTo(0f).Within(2f), name + " CinematicSkip yMin");
                Assert.That(skipBounds.width, Is.EqualTo(expectedBtnWidth).Within(2f), name + " CinematicSkip width");
                Assert.That(skipBounds.height, Is.EqualTo(expectedBtnHeight).Within(2f), name + " CinematicSkip height");
                Assert.That(skipButton.GetComponentInChildren<Text>(true).fontSize, Is.EqualTo(8), name + " CinematicSkip fontSize");

                Assert.That(saveBounds.Overlaps(pauseBounds), Is.False, name + " CinematicSave/CinematicPause overlap");
                Assert.That(pauseBounds.Overlaps(skipBounds), Is.False, name + " CinematicPause/CinematicSkip overlap");
                Assert.That(saveBounds.Overlaps(skipBounds), Is.False, name + " CinematicSave/CinematicSkip overlap");

                foreach (var slotName in new[] { "save", "pause", "skip" })
                {
                    var slot = controls.Find(slotName);
                    var slotGroup = slot != null && slot.rect != null ? slot.rect.GetComponent<CanvasGroup>() : null;
                    Assert.That(slotGroup, Is.Not.Null, name + " missing CanvasGroup on " + slotName);
                    if (expectControlsHidden)
                    {
                        Assert.That(slotGroup.alpha, Is.LessThanOrEqualTo(0.01f), name + " " + slotName + " should be auto-hidden");
                        Assert.That(slotGroup.blocksRaycasts, Is.False, name + " " + slotName + " should not block raycasts while hidden");
                    }
                    else
                    {
                        Assert.That(slotGroup.alpha, Is.GreaterThan(0.90f), name + " " + slotName + " should be visible");
                        Assert.That(slotGroup.blocksRaycasts, Is.True, name + " " + slotName + " should accept raycasts while visible");
                    }
                }

                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(evidence, name + ".png"), texture.EncodeToPNG());

                var lumas = new List<float>();
                var greenCount = 0;
                var yStart = height / 10;
                var yEnd = height - yStart;
                var xStart = width / 10;
                var xEnd = width - xStart;
                var yStep = Math.Max(1, height / 30);
                var xStep = Math.Max(1, width / 50);
                for (var y = yStart; y < yEnd; y += yStep)
                {
                    for (var x = xStart; x < xEnd; x += xStep)
                    {
                        var c = texture.GetPixel(x, y);
                        var l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                        lumas.Add(l);
                        if (c.g > c.r + 0.12f && c.g > c.b + 0.12f) greenCount++;
                    }
                }
                var mean = lumas.Average();
                var variance = lumas.Select(v => (v - mean) * (v - mean)).Average();
                lastMeanLuma = mean;
                lastStdLuma = Mathf.Sqrt(variance);
                lastGreenFraction = (float)greenCount / lumas.Count;

                var edgeLumas = new List<float>();
                for (var y = height / 6; y < height - height / 6; y += Math.Max(1, height / 24))
                {
                    foreach (var x in new[] { 32, 80, width - 81, width - 33 })
                    {
                        var c = texture.GetPixel(x, y);
                        edgeLumas.Add(0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b);
                    }
                }
                lastEdgeMeanLuma = edgeLumas.Average();
            }
            finally
            {
                camera.targetTexture = oldTarget;
                camera.rect = oldRect;
                camera.aspect = oldAspect;
                RenderTexture.active = oldActive;
                rootCanvas.renderMode = oldMode;
                rootCanvas.worldCamera = oldWorldCamera;
                rootCanvas.planeDistance = oldPlaneDistance;
                rootCanvas.scaleFactor = oldScaleFactor;
                viewRect.anchoredPosition = oldViewPos;
                if (scaler != null) scaler.enabled = oldScalerEnabled;
                if (pixelCanvas != null)
                {
                    pixelCanvas.enabled = oldPixelEnabled;
                    if (pixelCanvas.enabled) pixelCanvas.Refresh(true);
                }
                DirtyAllTexts();
                Canvas.ForceUpdateCanvases();
                player.SyncViewportLayout();
                Canvas.ForceUpdateCanvases();
                target.Release();
                Object.Destroy(target);
                Object.Destroy(texture);
            }
        }

        private static Rect ScreenBounds(RectTransform rect, Camera camera)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var pts = corners.Select(v => RectTransformUtility.WorldToScreenPoint(camera, v)).ToArray();
            return Rect.MinMaxRect(pts.Min(p => p.x), pts.Min(p => p.y), pts.Max(p => p.x), pts.Max(p => p.y));
        }

        private static void DirtyAllTexts()
        {
            foreach (var text in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
                text.SetAllDirty();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (playerHost != null) Object.Destroy(playerHost);
            if (formalControls != null) Object.Destroy(formalControls.gameObject);
            yield return null;
            if (boot != null)
            {
                var scene = boot.gameObject.scene;
                SceneManager.SetActiveScene(SceneManager.CreateScene("ProductionVideoCleanup"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            boot = null;
        }
    }
}
#endif
