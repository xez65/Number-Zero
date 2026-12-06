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
