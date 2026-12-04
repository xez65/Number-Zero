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

        private sealed class VideoCase
        {
            public readonly string CueId;
            public readonly int Day;
            public readonly string Grade;
            public readonly double SeekSeconds;
            public readonly int FinaleFlowVersion;

            public VideoCase(string cueId, int day, string grade, double seekSeconds, int finaleFlowVersion = 1)
            {
                CueId = cueId;
                Day = day;
                Grade = grade;
                SeekSeconds = seekSeconds;
                FinaleFlowVersion = finaleFlowVersion;
            }
        }

        private static readonly VideoCase[] Cases =
        {
            new VideoCase("film-02-A", 3, "A", 13.5),
            new VideoCase("film-02-B", 3, "B", 5.2),
            new VideoCase("film-02-C", 3, "C", 5.0),
            new VideoCase("film-03-A", 4, "A", 11.5),
            new VideoCase("film-03-B", 4, "B", 6.5),
            new VideoCase("film-03-C", 4, "C", 2.0),
            new VideoCase("film-04", 4, "A", 4.5, 1),
            new VideoCase("film-epilogue-fire", 4, "A", 19.5, 3),
        };

        [UnityTest, Timeout(360000)]
        public IEnumerator AllSevenVideosDecodeWithFormalControlsAndPreserveDialogue()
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
                    tomoriOutcome = "partner",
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
                Assert.That(player.CurrentCueId, Is.EqualTo(testCase.CueId));
                Assert.That(player.LastPlaybackError, Is.Null, testCase.CueId);

                var prepareDeadline = Time.realtimeSinceStartup + 12f;
                while (!vp.isPrepared && player.IsPlayingVideo && Time.realtimeSinceStartup < prepareDeadline)
                    yield return null;
                Assert.That(player.LastPlaybackError, Is.Null, testCase.CueId + ": " + player.LastPlaybackError);
                Assert.That(vp.isPrepared, Is.True, testCase.CueId + " failed to prepare.");

                var seekDone = false;
                VideoPlayer.EventHandler onSeek = _ => seekDone = true;
                vp.seekCompleted += onSeek;
                try
                {
                    var clampedSeek = Math.Min(testCase.SeekSeconds, Math.Max(0.5, vp.length - 0.8));
                    vp.time = clampedSeek;
                    var seekDeadline = Time.realtimeSinceStartup + 5f;
                    while ((!seekDone && Math.Abs(vp.time - clampedSeek) > 1.5) && Time.realtimeSinceStartup < seekDeadline)
                        yield return null;
                }
                finally
                {
                    vp.seekCompleted -= onSeek;
                }

                // Wait until fade-in curtain has completely cleared (>= 0.6s) and frames have presented.
                while (Time.realtimeSinceStartup - syncStartTime < 0.7f)
                    yield return null;
                for (var f = 0; f < 4; f++)
                    yield return null;

                Assert.That(vp.isPlaying, Is.True, testCase.CueId + " should be actively playing before capture.");
                Assert.That(vp.frame, Is.GreaterThanOrEqualTo(0), testCase.CueId);

                yield return CaptureAndCheckPixels(testCase.CueId);
                Assert.That(lastMeanLuma, Is.GreaterThan(0.08f), testCase.CueId + " decoded frame too dark: " + lastMeanLuma);
                Assert.That(lastStdLuma, Is.GreaterThan(0.04f), testCase.CueId + " decoded frame too flat: " + lastStdLuma);
                Assert.That(lastGreenFraction, Is.LessThan(0.70f), testCase.CueId + " decoded frame looks green-corrupted.");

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

        private IEnumerator CaptureAndCheckPixels(string name)
        {
            yield return null;
            var camera = Camera.main;
            var canvases = boot.View.GetComponentsInChildren<Canvas>(true)
                .Concat(new[] { boot.View.GetComponentInParent<Canvas>() }).Distinct().ToArray();
            var modes = canvases.Select(x => x.renderMode).ToArray();
            var cameras = canvases.Select(x => x.worldCamera).ToArray();
            var distances = canvases.Select(x => x.planeDistance).ToArray();
            var target = new RenderTexture(1920, 1080, 24);
            var texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                foreach (var canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 5;
                }
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(evidence, name + ".png"), texture.EncodeToPNG());

                var lumas = new List<float>();
                var greenCount = 0;
                for (var y = 108; y < 972; y += 36)
                {
                    for (var x = 192; x < 1728; x += 38)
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
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                for (var i = 0; i < canvases.Length; i++)
                {
                    canvases[i].renderMode = modes[i];
                    canvases[i].worldCamera = cameras[i];
                    canvases[i].planeDistance = distances[i];
                }
                target.Release();
                Object.Destroy(target);
                Object.Destroy(texture);
            }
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
