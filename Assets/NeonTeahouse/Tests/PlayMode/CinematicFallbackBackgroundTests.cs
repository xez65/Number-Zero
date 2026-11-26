#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CinematicFallbackBackgroundTests
    {
        private GameObject owner;
        private Day1View view;
        private CinematicPlayer player;
        private CinematicCatalog media;
        private Day1Content content;
        private Day1Flow flow;
        private CinematicCue cue;
        private int finished;
        private static readonly string[] Expected = { "bg-zhongnan-old-road", "bg-teahouse-entrance-night",
            "bg-teahouse-current", "bg-teahouse-dawn-shared" };

        [UnitySetUp] public IEnumerator SetUp()
        {
            finished = 0;
            owner = new GameObject("Fallback background test", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            view = Day1View.Create(owner.transform); view.CloseMenu();
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
            flow = new Day1Flow(content, NeonTeahouse.Tea.TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json")));
            view.Render(flow.Snapshot, content);
            var limit = Time.realtimeSinceStartup + 2;
            while (view.CinematicSuppressed && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(view.CinematicSuppressed, Is.False);
            media = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CinematicCatalog>("Assets/NeonTeahouse/Cinematics/CinematicCatalog.asset"));
            cue = media.cues.Single(x => x.id == "film-01"); cue.video = null;
            media.cues = new[] { cue }; media.voices = Array.Empty<CinematicVoiceCue>();
            var playback = new GameObject("Fallback playback"); playback.transform.SetParent(owner.transform, false);
            player = playback.AddComponent<CinematicPlayer>(); player.Configure(view, media);
            player.Started += (id, blocking) => flow.RecordCinematicStart(id, blocking);
            player.BoundaryFinished += (value, skipped) => { finished++; flow.CompleteBoundaryCinematic(value, skipped); };
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (owner != null) Object.Destroy(owner);
            if (media != null) Object.Destroy(media);
            yield return null;
        }

        [UnityTest] public IEnumerator ProloguePagesUseTheirPlacesWithoutChangingStoryUntilCompletion()
        {
            CollectionAssert.AreEqual(Expected, cue.fallbackBackgroundIds);
            player.Sync(content, flow.Snapshot); yield return null;
            FindButton("CinematicPause").onClick.Invoke();
            var before = JsonUtility.ToJson(flow.Snapshot);
            for (var page = 0; page < Expected.Length; page++)
            {
                Assert.That(Backdrop.sprite.name, Is.EqualTo(Expected[page]), "page " + (page + 1));
                Assert.That(Caption.text, Is.EqualTo("（" + cue.fallbackCaptions[page] + "）"));
                Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before), "Showing a page is not a narrative command.");
                Assert.That(finished, Is.Zero);
                FindButton("CinematicContinue").onClick.Invoke();
                yield return null;
            }
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo("day1.opening.e66e7114c27a.1"));
            Assert.That(flow.Snapshot.narrativeChoices, Is.Empty);
            Assert.That(flow.Snapshot.completedCinematics, Does.Contain("film-01"));
        }

        [UnityTest] public IEnumerator MissingAndBlankPagesUseOriginalCueImageAndDoNotRetainThePreviousPage()
        {
            cue.fallbackBackgroundIds = new[] { Expected[0], "qa-missing-fallback-background", "", Expected[3] };
            var original = cue.illustration;
            Assert.That(original, Is.Not.Null);
            player.Sync(content, flow.Snapshot); yield return null;
            FindButton("CinematicPause").onClick.Invoke();
            Assert.That(Backdrop.sprite.name, Is.EqualTo(Expected[0]));
            FindButton("CinematicContinue").onClick.Invoke(); yield return null;
            Assert.That(Backdrop.sprite, Is.SameAs(original));
            var cache = (IDictionary)typeof(CinematicPlayer).GetField("fallbackBackgroundCache", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player);
            Assert.That(cache.Contains("qa-missing-fallback-background"), Is.True);
            var count = cache.Count;
            for (var i = 0; i < 3; i++) { player.Sync(content, flow.Snapshot); yield return null; }
            Assert.That(cache.Count, Is.EqualTo(count));
            Assert.That(Backdrop.sprite, Is.SameAs(original));
            FindButton("CinematicContinue").onClick.Invoke(); yield return null;
            Assert.That(Backdrop.sprite, Is.SameAs(original));
            FindButton("CinematicContinue").onClick.Invoke(); yield return null;
            Assert.That(Backdrop.sprite.name, Is.EqualTo(Expected[3]));
        }

        [UnityTest] public IEnumerator LegacyMissingFieldKeepsTheSingleImageAndSkipBoundary()
        {
            cue.fallbackBackgroundIds = null;
            player.Sync(content, flow.Snapshot); yield return null;
            Assert.That(Backdrop.sprite, Is.SameAs(cue.illustration));
            FindButton("CinematicContinue").onClick.Invoke(); yield return null;
            Assert.That(Backdrop.sprite, Is.SameAs(cue.illustration));
            FindButton("CinematicSkip").onClick.Invoke(); yield return null;
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(flow.Snapshot.skippedCinematics, Does.Contain(cue.id));
            Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo("day1.opening.e66e7114c27a.1"));
        }

        [UnityTest] public IEnumerator NoPageAndNoOriginalImageStillUsesTheDeliveredDefault()
        {
            cue.fallbackBackgroundIds = Array.Empty<string>(); cue.illustration = null;
            player.Sync(content, flow.Snapshot); yield return null;
            Assert.That(Backdrop.enabled, Is.True);
            Assert.That(Backdrop.sprite.name, Is.EqualTo("bg-teahouse-current"));
        }

        [UnityTest] public IEnumerator MovieUsesNoPageImagesUntilDecoderFailureEntersFirstFallbackPage()
        {
            cue.video = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/NeonTeahouse/Tests/Fixtures/cinematic-playback-test.mp4");
            Assert.That(cue.video, Is.Not.Null);
            player.Sync(content, flow.Snapshot);
            Assert.That(player.IsPlayingVideo, Is.True);
            var cache = (IDictionary)typeof(CinematicPlayer).GetField("fallbackBackgroundCache", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player);
            Assert.That(cache.Count, Is.Zero);
            player.FinishVideo(false, "Injected page fallback test decoder error");
            Assert.That(player.IsPlayingVideo, Is.False);
            Assert.That(Backdrop.sprite.name, Is.EqualTo(Expected[0]));
            Assert.That(Caption.text, Is.EqualTo("（" + cue.fallbackCaptions[0] + "）"));
            Assert.That(finished, Is.Zero);
            yield return null;
        }

        [UnityTest] public IEnumerator SettingsOverlayKeepsTheCurrentBackgroundCaptionAndUserPause()
        {
            player.Sync(content, flow.Snapshot); yield return null;
            FindButton("CinematicPause").onClick.Invoke();
            FindButton("CinematicContinue").onClick.Invoke(); yield return null;
            var caption = Caption.text;
            Assert.That(Backdrop.sprite.name, Is.EqualTo(Expected[1]));
            view.OpenSettings(); player.Sync(content, flow.Snapshot); yield return null;
            view.CloseSettings();
            var limit = Time.realtimeSinceStartup + 2;
            while (view.CinematicSuppressed && Time.realtimeSinceStartup < limit) yield return null;
            player.Sync(content, flow.Snapshot); yield return null;
            Assert.That(Backdrop.sprite.name, Is.EqualTo(Expected[1]));
            Assert.That(Caption.text, Is.EqualTo(caption));
            Assert.That(FindButton("CinematicPause").GetComponentInChildren<Text>().text, Is.EqualTo("继续播放"));
            Assert.That(finished, Is.Zero);
        }

        private Image Backdrop => view.GetComponentsInChildren<Image>(true).Single(x => x.name == "CinematicIllustration");
        private Text Caption => view.GetComponentsInChildren<Text>(true).Single(x => x.name == "CinematicText");
        private Button FindButton(string name) => view.GetComponentsInChildren<Button>(true).Single(x => x.name == name);
    }
}
#endif
