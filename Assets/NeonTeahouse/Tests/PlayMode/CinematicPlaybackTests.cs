#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CinematicPlaybackTests
    {
        private Day1Bootstrap boot;
        private CinematicCatalog media;
        private Texture2D texture;
        private Sprite sprite;
        private string evidence;

        [UnityTest, Timeout(300000)]
        public IEnumerator RealVideoCgVoiceSkipFailureAndPendingRestorePreserveStory()
        {
            evidence = Path.Combine(Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR"), "cinematic-tests");
            Directory.CreateDirectory(evidence);
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity"); yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            // The shipped catalog has empty media slots and must leave the existing game alone.
            Assert.That(boot.Cinematics.IsBlocking, Is.False);
            yield return WaitSettled();
            Press(boot.View.NewGameButton); yield return WaitSettled();
            if (boot.View.OpeningRitualActive)
            {
                boot.View.OpeningRitual.Skip();
                yield return WaitSettled();
            }
            var before = boot.Flow.Snapshot;
            var sequence = boot.Content.narrative.Find(before.narrativeCursor.sequenceId);
            var node = NarrativeSequencePlayer.Current(boot.Content, before);
            media = ScriptableObject.CreateInstance<CinematicCatalog>(); media.narrativeRevision = boot.Content.narrative.revision;
            texture = new Texture2D(16, 9); texture.SetPixels(Enumerable.Repeat(new Color(.15f, .25f, .27f), 144).ToArray()); texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0, 0, 16, 9), Vector2.one * .5f);
            var movie = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/NeonTeahouse/Tests/Fixtures/cinematic-playback-test.mp4");
            Assert.That(movie, Is.Not.Null);
            media.cues = new[] { new CinematicCue { id = "qa-video", title = "测试素材 · 过场播放", sequenceId = sequence.id,
                startNodeId = node.id, endNodeId = node.id, video = movie, illustration = sprite } };
            var audio = AudioClip.Create("qa-voice", 4800, 1, 48000, false);
            media.voices = new[] { new CinematicVoiceCue { id = "qa-voice", nodeId = node.id, speakerId = node.speakerId, expectedText = node.text, audio = audio } };
            boot.ConfigureCinematics(media); yield return null;
            Assert.That(boot.Cinematics.IsPlayingVideo, Is.True);
            var title = boot.View.GetComponentsInChildren<Text>(true).Single(x => x.name == "CinematicTitle");
            Assert.That(title.text, Is.EqualTo(string.IsNullOrWhiteSpace(node.context)
                ? media.cues[0].title : node.context + " / " + media.cues[0].title));
            Assert.That(boot.Flow.Snapshot.pendingCinematic, Is.EqualTo("qa-video"));
            var cursor = boot.Flow.Snapshot.narrativeCursor.nodeId;
            boot.View.AdvanceButton.onClick.Invoke();
            Assert.That(boot.Flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(cursor), "Covered controls cannot bypass a movie.");
            var until = Time.realtimeSinceStartup + 12;
            while (!boot.Cinematics.GetComponent<VideoPlayer>().isPrepared && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(boot.Cinematics.GetComponent<VideoPlayer>().isPrepared, Is.True, boot.Cinematics.LastPlaybackError);
            Press(Find("CinematicPause")); yield return null;
            Assert.That(boot.Cinematics.GetComponent<VideoPlayer>().isPlaying, Is.False);
            yield return Capture("01-video-paused");
            Press(Find("CinematicSave"));
            // Reboot the real scene while a movie is pending, then bind the same test catalog.
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity"); yield return WaitSettled();
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot.Flow.Snapshot.pendingCinematic, Is.EqualTo("qa-video"));
            Press(boot.View.ContinueButton); yield return WaitSettled();
            boot.ConfigureCinematics(media); yield return null;
            Assert.That(boot.Cinematics.IsPlayingVideo, Is.True);
            Press(Find("CinematicSkip")); yield return null;
            Assert.That(boot.Flow.Snapshot.pendingCinematic, Is.Null);
            Assert.That(boot.Flow.Snapshot.completedCinematics, Does.Contain("qa-video"));
            Assert.That(boot.Flow.Snapshot.skippedCinematics, Does.Contain("qa-video"));
            Assert.That(boot.Flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(cursor), "Skip must retain original dialogue.");
            Assert.That(boot.Cinematics.IsBlocking, Is.True, "The bound CG remains after skipping the video.");
            var voiceSource = boot.Cinematics.GetComponents<AudioSource>().First(x => x.clip == audio);
            Assert.That(voiceSource, Is.Not.Null);
            yield return Capture("02-cg-after-skip");
            var after = boot.Flow.Snapshot;
            before.unlockedCinematics.Clear(); before.completedCinematics.Clear(); before.skippedCinematics.Clear(); before.pendingCinematic = null;
            after.unlockedCinematics.Clear(); after.completedCinematics.Clear(); after.skippedCinematics.Clear(); after.pendingCinematic = null;
            Assert.That(JsonUtility.ToJson(after), Is.EqualTo(JsonUtility.ToJson(before)), "Media completion must not change tea, choices, read paragraphs, journal, or rewards.");
            Press(Find("CinematicContinue")); yield return null;
            Assert.That(boot.Flow.Snapshot.narrativeCursor.nodeId, Is.Not.EqualTo(cursor));
            Assert.That(boot.Cinematics.IsBlocking, Is.False);
            // Test natural completion using a real VideoPlayer and then a decode-error callback.
            node = NarrativeSequencePlayer.Current(boot.Content, boot.Flow.Snapshot);
            media.cues[0].id = "qa-natural"; media.cues[0].startNodeId = media.cues[0].endNodeId = node.id;
            media.voices = Array.Empty<CinematicVoiceCue>();
            boot.ConfigureCinematics(media); yield return null;
            until = Time.realtimeSinceStartup + 15;
            while (boot.Cinematics.IsPlayingVideo && Time.realtimeSinceStartup < until) yield return null;
            yield return null; // Newly reactivated CG controls receive graphic depth on the next frame.
            Assert.That(boot.Flow.Snapshot.completedCinematics, Does.Contain("qa-natural"));
            Assert.That(boot.Flow.Snapshot.skippedCinematics, Does.Not.Contain("qa-natural"));
            Press(Find("CinematicContinue")); yield return null;
            node = NarrativeSequencePlayer.Current(boot.Content, boot.Flow.Snapshot);
            media.cues[0].id = "qa-failure"; media.cues[0].startNodeId = media.cues[0].endNodeId = node.id;
            boot.ConfigureCinematics(media); yield return null;
            boot.Cinematics.FinishVideo(false, "Simulated decoder failure"); yield return null;
            Assert.That(boot.Flow.Snapshot.pendingCinematic, Is.Null);
            Assert.That(boot.Flow.Snapshot.completedCinematics, Does.Not.Contain("qa-failure"));
            Assert.That(boot.Cinematics.IsBlocking, Is.True);
            yield return Capture("03-decoder-fallback");
            Press(Find("CinematicContinue")); yield return null;
            Assert.That(boot.Cinematics.IsBlocking, Is.False);
            var directory = Day1SaveSlots.ResolveDirectory(Application.persistentDataPath, Environment.GetCommandLineArgs());
            Assert.That(Path.GetFullPath(directory).StartsWith(Path.GetDirectoryName(evidence), StringComparison.OrdinalIgnoreCase), Is.True);
            File.WriteAllText(Path.Combine(evidence, "result.json"), "{\"testFixtureOnly\":true,\"realVideoDecode\":true,\"naturalCompletion\":true,\"skip\":true,\"pendingSceneRestore\":true,\"simulatedErrorFallback\":true}");
            Object.Destroy(audio);
        }

        private IEnumerator WaitSettled()
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (boot != null && boot.View != null && boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
        }

        private Button Find(string name) => boot.View.GetComponentsInChildren<Button>(true).Single(x => x.name == name);

        private static void Press(Button button)
        {
            Assert.That(button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, button.name);
            Canvas.ForceUpdateCanvases();
            var rect = button.GetComponent<RectTransform>();
            var position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), button.name);
            Assert.That(hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform), Is.True,
                button.name + " is covered by " + hits[0].gameObject.name);
            button.onClick.Invoke();
        }

        private IEnumerator Capture(string name)
        {
            yield return null;
            var camera = Camera.main;
            var canvases = boot.View.GetComponentsInChildren<Canvas>(true).Concat(new[] { boot.View.GetComponentInParent<Canvas>() }).Distinct().ToArray();
            var modes = canvases.Select(x => x.renderMode).ToArray(); var cameras = canvases.Select(x => x.worldCamera).ToArray(); var distances = canvases.Select(x => x.planeDistance).ToArray();
            var target = new RenderTexture(1920, 1080, 24); var result = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            try
            {
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5; }
                camera.targetTexture = target; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                result.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); result.Apply();
                File.WriteAllBytes(Path.Combine(evidence, name + ".png"), result.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                for (var i = 0; i < canvases.Length; i++) { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cameras[i]; canvases[i].planeDistance = distances[i]; }
                target.Release(); Object.Destroy(target); Object.Destroy(result);
            }
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (boot != null)
            {
                var scene = boot.gameObject.scene;
                SceneManager.SetActiveScene(SceneManager.CreateScene("CinematicCleanup")); yield return SceneManager.UnloadSceneAsync(scene);
            }
            if (media != null) Object.Destroy(media); if (sprite != null) Object.Destroy(sprite); if (texture != null) Object.Destroy(texture);
            boot = null;
        }
    }
}
#endif
