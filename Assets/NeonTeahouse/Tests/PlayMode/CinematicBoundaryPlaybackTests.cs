#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEditor;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CinematicBoundaryPlaybackTests
    {
        [UnityTest, Timeout(180000)]
        public IEnumerator AssignedBoundaryMovieReplacesPrologueOnSkipAndDecodeFailureKeepsFallback()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity"); yield return null;
            var boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            yield return WaitSettled(boot);
            boot.View.NewGameButton.onClick.Invoke();
            yield return WaitSettled(boot);
            if (boot.View.OpeningRitualActive)
            {
                Assert.That(boot.Cinematics.IsPlayingVideo, Is.False, "film-01 must wait until the opening ritual finishes.");
                boot.View.OpeningRitual.Skip();
                yield return WaitSettled(boot);
            }
            Assert.That(boot.Cinematics.CurrentCueId, Is.EqualTo("film-01"));
            Assert.That(boot.Cinematics.IsPlayingVideo, Is.True);
            Assert.That(boot.Flow.Snapshot.pendingCinematic, Is.EqualTo("film-01"));
            boot.Cinematics.FinishVideo(false, "QA movie decode failure"); yield return null;
            Assert.That(boot.Cinematics.IsPlayingVideo, Is.False);
            Assert.That(boot.Cinematics.IsBlocking, Is.True);
            Assert.That(boot.Flow.Snapshot.pendingCinematic, Is.EqualTo("film-01"));
            Assert.That(boot.Flow.Snapshot.completedCinematics, Does.Not.Contain("film-01"));
            boot.Cinematics.FinishVideo(true, null); yield return null;
            Assert.That(boot.Flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo("day1.opening.e66e7114c27a.1"));
            Assert.That(boot.Flow.Snapshot.skippedCinematics, Does.Contain("film-01"));
            Assert.That(boot.Cinematics.IsBlocking, Is.False);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator NewGameBoundaryFallbackPauseFailureAndSkipReachTheCustomer()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            var boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            yield return WaitSettled(boot);
            var media = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CinematicCatalog>("Assets/NeonTeahouse/Cinematics/CinematicCatalog.asset"));
            try
            {
                media.cues.Single(x => x.id == "film-01").video = null;
                boot.ConfigureCinematics(media);
                boot.View.NewGameButton.onClick.Invoke();
                yield return WaitSettled(boot);
                if (boot.View.OpeningRitualActive)
                {
                    boot.View.OpeningRitual.Skip();
                    yield return WaitSettled(boot);
                }
                Assert.That(boot.Cinematics.CurrentCueId, Is.EqualTo("film-01"));
                Assert.That(boot.Cinematics.IsPlayingVideo, Is.False);
                Assert.That(boot.Cinematics.IsBlocking, Is.True);
                Assert.That(boot.Flow.Snapshot.pendingCinematic, Is.EqualTo("film-01"));
                var image = boot.View.GetComponentsInChildren<Image>(true).Single(x => x.name == "CinematicIllustration");
                Assert.That(image.enabled && image.sprite != null, Is.True, "Missing films must show delivered art rather than a black overlay.");
                var body = boot.View.GetComponentsInChildren<Text>(true).Single(x => x.name == "CinematicText");
                Assert.That(body.text, Does.StartWith("（"));
                Button Find(string name) => boot.View.GetComponentsInChildren<Button>(true).Single(x => x.name == name);
                AssertRaycastTarget(Find("CinematicContinue"));
                AssertRaycastTarget(Find("CinematicSkip"));
                AssertRaycastTarget(Find("CinematicPause"));
                Press(Find("CinematicPause")); yield return null;
                Assert.That(Find("CinematicPause").GetComponentInChildren<Text>().text, Is.EqualTo("继续播放"));
                var caption = body.text; yield return null;
                Assert.That(body.text, Is.EqualTo(caption));
                Press(Find("CinematicContinue")); yield return null;
                Assert.That(body.text, Is.Not.EqualTo(caption), "Continue must reach its own handler even while Skip is also visible.");
                boot.Cinematics.FinishVideo(false, "QA boundary decoder failure"); yield return null;
                Assert.That(boot.Cinematics.IsBlocking, Is.True);
                Assert.That(boot.Flow.Snapshot.completedCinematics, Does.Not.Contain("film-01"));
                var evidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
                if (!string.IsNullOrWhiteSpace(evidence))
                {
                    Directory.CreateDirectory(evidence);
                    ScreenCapture.CaptureScreenshot(Path.Combine(evidence, "prologue-boundary-fallback.png"));
                    yield return null;
                }
                Press(Find("CinematicSkip")); yield return null;
                Assert.That(boot.Cinematics.IsBlocking, Is.False);
                Assert.That(boot.Flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo("day1.opening.e66e7114c27a.1"));
                Assert.That(boot.Flow.Snapshot.skippedCinematics, Does.Contain("film-01"));
                Assert.That(boot.Flow.Snapshot.pendingCinematic, Is.Null);
                Assert.That(boot.Flow.Snapshot.narrativeChoices, Is.Empty);
            }
            finally { Object.DestroyImmediate(media); }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator DynamicComicCutscenesReplaceDialogueAndUnlockSupersededCg()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            var boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            yield return WaitSettled(boot);
            var catalog = boot.View.ImportedPageArt.cinematics;
            var teaCatalog = NeonTeahouse.Tea.TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json"));
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var cases = new[]
            {
                (day: 3, grade: "A", cueId: "film-02-A", expectedNext: "day3.post-tea.da3fe1329056.1", expectedGalleryUnlock: (string)null),
                (day: 4, grade: "A", cueId: "film-03-A", expectedNext: "day4.post-tea.6101e79edd47.1", expectedGalleryUnlock: "cg-04-A"),
            };
            foreach (var c in cases)
            {
                var dayContent = Day1ContentLoader.Load(
                    File.ReadAllText("Assets/NeonTeahouse/Data/day" + c.day + ".json"),
                    DayContentShape.ForDay(c.day));
                narrative.Attach(dayContent, c.day);
                var cue = catalog.cues.Single(x => x.id == c.cueId);
                var completed = new System.Collections.Generic.List<NeonTeahouse.Flow.Day1CompletedNight>();
                for (var prev = 1; prev < c.day; prev++)
                {
                    var prevContent = Day1ContentLoader.Load(
                        File.ReadAllText("Assets/NeonTeahouse/Data/day" + prev + ".json"),
                        DayContentShape.ForDay(prev));
                    completed.Add(new NeonTeahouse.Flow.Day1CompletedNight
                    {
                        day = prev,
                        title = prevContent.title,
                        grade = "B",
                        unlockedRecipe = prevContent.backroom?.unlockedRecipe
                    });
                }
                var snap = new NeonTeahouse.Flow.Day1Snapshot
                {
                    schema = dayContent.saveSchemaVersion,
                    day = c.day,
                    phase = NeonTeahouse.Flow.Day1Phase.Narrative,
                    observed = true,
                    conversationResolved = true,
                    brewed = true,
                    grade = c.grade,
                    completedNights = completed,
                    openingRitualCompleted = true,
                    narrativeRevision = narrative.revision,
                    narrativeCursor = new NeonTeahouse.Flow.NarrativeCursor
                    {
                        sequenceId = cue.sequenceId,
                        nodeId = cue.startNodeId,
                        returnPhase = NeonTeahouse.Flow.Day1Phase.Departure
                    }
                };
                var dayFlow = new NeonTeahouse.Flow.Day1Flow(dayContent, teaCatalog, snap);
                Assert.That(cue.video, Is.Not.Null, c.cueId);
                Assert.That(cue.boundaryMode, Is.EqualTo("replace"), c.cueId);
                var hostGo = new GameObject("ComicReplaceTest-" + c.cueId);
                var player = hostGo.AddComponent<CinematicPlayer>();
                var unlockedIds = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
                player.Configure(boot.View, catalog);
                player.Started += (id, hasVideo) => dayFlow.RecordCinematicStart(id, hasVideo);
                player.BoundaryFinished += (finishedCue, skipped) =>
                {
                    Assert.That(dayFlow.CompleteBoundaryCinematic(finishedCue, skipped), Is.True, c.cueId);
                    unlockedIds.Add(finishedCue.id);
                    var seq = dayContent.narrative.Find(finishedCue.sequenceId);
                    var first = Array.FindIndex(seq.nodes, x => x.id == finishedCue.startNodeId);
                    var last = Array.FindIndex(seq.nodes, x => x.id == finishedCue.endNodeId);
                    foreach (var other in catalog.cues)
                    {
                        if (other == null || !other.id.StartsWith("cg-", StringComparison.Ordinal)) continue;
                        if (other.sequenceId != finishedCue.sequenceId) continue;
                        if (!string.IsNullOrEmpty(other.grade) && other.grade != finishedCue.grade) continue;
                        var of = Array.FindIndex(seq.nodes, x => x.id == other.startNodeId);
                        var ol = Array.FindIndex(seq.nodes, x => x.id == other.endNodeId);
                        if (of >= first && ol <= last) unlockedIds.Add(other.id);
                    }
                };
                boot.View.CloseMenu();
                yield return WaitSettled(boot);
                player.Sync(dayContent, dayFlow.Snapshot);
                yield return null;
                Assert.That(player.CurrentCueId, Is.EqualTo(c.cueId));
                Assert.That(player.IsPlayingVideo, Is.True);
                player.FinishVideo(false, null);
                yield return null;
                Assert.That(player.IsBlocking, Is.False, c.cueId);
                Assert.That(dayFlow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(c.expectedNext), c.cueId);
                Assert.That(unlockedIds, Does.Contain(c.cueId));
                if (c.expectedGalleryUnlock != null)
                    Assert.That(unlockedIds, Does.Contain(c.expectedGalleryUnlock));
                Object.Destroy(hostGo);
            }
        }

        private static IEnumerator WaitSettled(Day1Bootstrap boot)
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (boot != null && boot.View != null && boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
        }

        private static void Press(Button button)
        {
            AssertRaycastTarget(button);
            button.onClick.Invoke();
        }

        private static void AssertRaycastTarget(Button button)
        {
            Assert.That(button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, button.name);
            Canvas.ForceUpdateCanvases();
            var rect = button.GetComponent<RectTransform>();
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.That(hits, Is.Not.Empty, button.name);
            Assert.That(hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform),
                Is.True, button.name + " is covered by " + hits[0].gameObject.name);
        }
    }
}
#endif
