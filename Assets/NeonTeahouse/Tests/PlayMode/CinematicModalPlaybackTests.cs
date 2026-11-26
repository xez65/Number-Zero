#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Audio;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CinematicModalPlaybackTests
    {
        private GameObject owner, events;
        private EventSystem previousEvents;
        private GameObject previousSelection;
        private Day1View view;
        private CinematicPlayer player;
        private VideoPlayer video;
        private CinematicCatalog media;
        private Day1Content content;
        private Day1Snapshot state;
        private AudioDirector audio;
        private AudioCueCatalog audioCatalog;
        private AudioClip bed;
        private AudioSource music;
        private AudioMixer mixer;
        private readonly Dictionary<string, float> mixerBefore = new Dictionary<string, float>();
        private DraftStore drafts;
        private int starts, endings, advances, departureConfirmations;
        private float previousTimeScale;

        private sealed class DraftStore : IJournalDraftStore
        {
            public bool Fail;
            public int Writes;
            public bool TryLoad(JournalDraftKey key, out JournalDraftRecord record, out string error)
            { record = null; error = null; return false; }
            public void Save(JournalDraftKey key, string text)
            { if (Fail) throw new IOException("Injected draft write failure"); Writes++; }
        }
        private sealed class AudioStore : IAudioPreferencesStore
        {
            public AudioPreferencesLoadStatus Load(out AudioPreferences prefs, out string error)
            { prefs = null; error = null; return AudioPreferencesLoadStatus.Missing; }
            public void Save(AudioPreferences prefs) { }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            starts = endings = advances = departureConfirmations = 0;
            previousTimeScale = Time.timeScale; Time.timeScale = 1;
            previousEvents = EventSystem.current;
            previousSelection = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            events = new GameObject("Cinematic modal test events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();
            owner = new GameObject("Cinematic modal test", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = owner.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 2000;
            var scaler = owner.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(owner.transform); view.CloseMenu();
            content = Day1ContentLoader.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/day2.json")), DayContentShape.ForDay(2));
            var story = FourDayNarrativeContent.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/four-day-narrative.json")));
            story.Attach(content, 2);
            drafts = new DraftStore(); view.BindJournalDraftSession(new JournalDraftSession(drafts));
            view.SetJournalDraftContext(new Day1Snapshot { campaignId = "cinematicmodaltests", day = 1,
                phase = Day1Phase.Backroom, settings = new Day1Settings { autosave = false } });
            view.JournalInput.text = "第一夜还没有保存的手账。";
            var node = story.Find("day2.opening").nodes.First(n => n.kind == "line");
            state = new Day1Snapshot { campaignId = "cinematicmodaltests", day = 2, phase = Day1Phase.Narrative,
                settings = new Day1Settings { autosave = false },
                narrativeCursor = new NarrativeCursor { sequenceId = "day2.opening", nodeId = node.id } };
            view.Render(state, content);
            Assert.That(view.HasUnsavedJournalDrafts, Is.True, "The dirty draft belongs to the previous day, not the current input.");
            Assert.That(view.CurrentJournalDraftText, Is.Empty);
            media = ScriptableObject.CreateInstance<CinematicCatalog>(); media.narrativeRevision = story.revision;
            media.cues = new[] { new CinematicCue { id = "test-only-day2-transition", title = "换日测试素材",
                sequenceId = "day2.opening", startNodeId = node.id, endNodeId = node.id, boundaryMode = "transition",
                fallbackCaptions = new[] { "门外的雨还没有停。", "茶馆的灯照着门槛。" } } };
            var mediaOwner = new GameObject("Test media owner"); mediaOwner.transform.SetParent(owner.transform, false);
            player = mediaOwner.AddComponent<CinematicPlayer>(); player.Configure(view, media);
            player.Started += (id, isMovie) => starts++;
            player.BoundaryFinished += (cue, skipped) => endings++;
            player.AdvanceRequested += id => advances++;
            video = mediaOwner.GetComponent<VideoPlayer>();
            ConfigureAudio(mediaOwner);
            yield return new WaitForSecondsRealtime(.2f);
            music = audio.MusicA.isPlaying ? audio.MusicA : audio.MusicB;
            Assert.That(music.isPlaying, Is.True);
        }

        private void ConfigureAudio(GameObject mediaOwner)
        {
            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/NeonTeahouse/Audio/Production/NeonTeahouse.mixer");
            Assert.That(mixer, Is.Not.Null);
            foreach (var name in new[] { "Music", "LobbyMusic", "Sfx", "Voice" })
            { Assert.That(mixer.GetFloat(name, out var gain), Is.True); mixerBefore[name] = gain; }
            audioCatalog = ScriptableObject.CreateInstance<AudioCueCatalog>(); audioCatalog.mixer = mixer;
            foreach (var group in mixer.FindMatchingGroups(""))
            {
                if (group.name == "Music") audioCatalog.musicGroup = group;
                if (group.name == "LobbyMusic") audioCatalog.ambienceGroup = group;
                if (group.name == "Sfx") audioCatalog.sfxGroup = group;
                if (group.name == "Voice") audioCatalog.voiceGroup = group;
            }
            bed = AudioClip.Create("test-only-quiet-loop", 48000 * 6, 1, 48000, false);
            audioCatalog.clips = new[] {
                new AudioClipCue { id = "music.warm", clip = bed, loop = true },
                new AudioClipCue { id = "ambience.room", clip = bed, loop = true } };
            audioCatalog.musicCrossfadeSeconds = .05f;
            if (Object.FindObjectsByType<AudioListener>().Length == 0) mediaOwner.AddComponent<AudioListener>();
            var source = mediaOwner.AddComponent<AudioSource>(); source.clip = bed; source.loop = true; source.playOnAwake = false; source.Play();
            var prefs = new AudioPreferencesService(new AudioStore()); prefs.Initialize(0); // Timing test, not a listening test.
            audio = mediaOwner.AddComponent<AudioDirector>(); Assert.That(audio.Configure(audioCatalog, prefs, source), Is.True);
            audio.SetScene(new AudioSceneCue("music.warm", "ambience.room")); player.BindAudioDirector(audio);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (owner != null) Object.Destroy(owner);
            if (events != null) Object.Destroy(events);
            yield return null;
            if (previousEvents != null) { EventSystem.current = previousEvents; previousEvents.SetSelectedGameObject(previousSelection); }
            foreach (var pair in mixerBefore) if (mixer != null) mixer.SetFloat(pair.Key, pair.Value);
            mixerBefore.Clear();
            if (media != null) Object.Destroy(media);
            if (audioCatalog != null) Object.Destroy(audioCatalog);
            if (bed != null) Object.Destroy(bed);
            Time.timeScale = previousTimeScale;
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator SilentMovieQuitPromptResumesOriginalTimeAndCompletesOnce()
        {
            yield return StartMovie(false);
            yield return OpenDraftPrompt();
            var heldTime = video.time; var heldMusic = music.timeSamples; var cursor = state.narrativeCursor.nodeId;
            player.Sync(content, state); // A render while the prompt is open must not Hide/reset the cue.
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(video.time, Is.EqualTo(heldTime).Within(.15));
            Assert.That(music.timeSamples, Is.EqualTo(heldMusic));
            Assert.That(starts, Is.EqualTo(1));
            Press(Find("Stay")); yield return WaitTransition();
            AssertCinematicInputRestored();
            Assert.That(view.HasUnsavedJournalDrafts, Is.True);
            Assert.That(video.isPlaying, Is.True);
            Assert.That(video.time, Is.GreaterThanOrEqualTo(heldTime - .05));
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(video.time, Is.GreaterThan(heldTime)); Assert.That(music.isPlaying, Is.True);
            Assert.That(state.narrativeCursor.nodeId, Is.EqualTo(cursor)); Assert.That(advances, Is.Zero);
            var timeout = Time.realtimeSinceStartup + 6;
            while (endings == 0 && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.That(endings, Is.EqualTo(1)); Assert.That(starts, Is.EqualTo(1));
            player.FinishVideo(false, null); player.FinishVideo(true, null);
            Assert.That(endings, Is.EqualTo(1));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator SoundtrackMovieRestoresItsAudioOwnershipUntilSkip()
        {
            yield return StartMovie(true);
            Assert.That(music.isPlaying, Is.False, "A movie with its own soundtrack owns the audio until it ends.");
            yield return OpenDraftPrompt();
            var held = video.time;
            Press(Find("Stay")); yield return WaitTransition();
            AssertCinematicInputRestored();
            Assert.That(video.isPlaying, Is.True); Assert.That(video.time, Is.GreaterThanOrEqualTo(held - .15));
            Assert.That(music.isPlaying, Is.False, "Closing the modal must not release an ongoing movie's audio state.");
            Press(Find("CinematicSkip")); yield return new WaitForSecondsRealtime(.1f);
            Assert.That(endings, Is.EqualTo(1)); Assert.That(music.isPlaying, Is.True);
            player.FinishVideo(true, null); Assert.That(endings, Is.EqualTo(1));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator UserPausedMovieRemainsPausedAfterCancellingQuit()
        {
            yield return StartMovie(false);
            Press(Find("CinematicPause")); yield return null;
            Assert.That(video.isPlaying, Is.False);
            yield return OpenDraftPrompt();
            var held = video.time;
            Assert.That(view.CancelJournalDeparturePrompt(), Is.True); yield return WaitTransition();
            AssertCinematicInputRestored();
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(video.isPlaying, Is.False); Assert.That(video.time, Is.EqualTo(held).Within(.15));
            Assert.That(Find("CinematicPause").GetComponentInChildren<Text>().text, Is.EqualTo("继续播放"));
            Assert.That(music.isPlaying, Is.False);
            Press(Find("CinematicPause")); yield return new WaitForSecondsRealtime(.1f);
            Assert.That(video.isPlaying, Is.True); Assert.That(video.time, Is.GreaterThanOrEqualTo(held));
            Assert.That(starts, Is.EqualTo(1)); Assert.That(advances, Is.Zero);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator MissingMovieFallbackKeepsCaptionAndOffersClickableSaveRetryAndCancel()
        {
            player.Sync(content, state); yield return null;
            var caption = FindText("CinematicText").text;
            var cursor = state.narrativeCursor.nodeId;
            yield return OpenDraftPrompt();
            drafts.Fail = true; Press(Find("SaveAndLeave")); yield return null;
            Assert.That(departureConfirmations, Is.Zero); Assert.That(view.HasUnsavedJournalDrafts, Is.True);
            Assert.That(FindText("CinematicText").text, Is.EqualTo(caption));
            Press(Find("Stay")); yield return WaitTransition();
            AssertCinematicInputRestored();
            Assert.That(FindText("CinematicText").text, Is.EqualTo(caption));
            Assert.That(state.narrativeCursor.nodeId, Is.EqualTo(cursor));
            yield return OpenDraftPrompt();
            drafts.Fail = false; Press(Find("SaveAndLeave")); yield return WaitTransition();
            Assert.That(departureConfirmations, Is.EqualTo(1)); Assert.That(drafts.Writes, Is.EqualTo(1));
            Assert.That(view.HasUnsavedJournalDrafts, Is.False);
            Find("SaveAndLeave").onClick.Invoke(); Assert.That(departureConfirmations, Is.EqualTo(1));
            Assert.That(FindText("CinematicText").text, Is.EqualTo(caption));
            Assert.That(starts, Is.EqualTo(1)); Assert.That(endings, Is.Zero); Assert.That(advances, Is.Zero);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator DeferredDecoderFailureAndDuplicateCallbacksDoNotAdvanceTwice()
        {
            yield return StartMovie(false);
            yield return OpenDraftPrompt();
            player.FinishVideo(false, "Injected decoder failure");
            player.FinishVideo(false, "Repeated decoder failure");
            Assert.That(endings, Is.Zero); Assert.That(starts, Is.EqualTo(1));
            Press(Find("Stay")); yield return WaitTransition();
            AssertCinematicInputRestored();
            Assert.That(player.IsPlayingVideo, Is.False); Assert.That(player.IsBlocking, Is.True);
            Assert.That(player.LastPlaybackError, Is.EqualTo("Injected decoder failure"));
            var caption = FindText("CinematicText").text;
            player.FinishVideo(false, "Late duplicate decoder failure");
            Assert.That(FindText("CinematicText").text, Is.EqualTo(caption));
            Press(Find("CinematicSkip")); yield return null;
            player.FinishVideo(true, null); player.FinishVideo(false, null);
            Assert.That(endings, Is.EqualTo(1)); Assert.That(advances, Is.Zero);
        }

        private IEnumerator StartMovie(bool withSoundtrack)
        {
            var path = withSoundtrack ? "Assets/NeonTeahouse/Tests/Fixtures/cinematic-modal-audio-test.mp4" :
                "Assets/NeonTeahouse/Tests/Fixtures/cinematic-playback-test.mp4";
            media.cues[0].video = AssetDatabase.LoadAssetAtPath<VideoClip>(path);
            Assert.That(media.cues[0].video, Is.Not.Null, path);
            Assert.That(media.cues[0].video.audioTrackCount > 0, Is.EqualTo(withSoundtrack));
            player.Sync(content, state);
            var timeout = Time.realtimeSinceStartup + 12;
            while ((!video.isPrepared || video.time < .45) && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.That(video.isPrepared && video.isPlaying, Is.True, player.LastPlaybackError);
            Assert.That(video.time, Is.GreaterThanOrEqualTo(.4));
            Assert.That(starts, Is.EqualTo(1));
            AssertRaycast(Find("CinematicSkip"));
        }

        private IEnumerator WaitTransition()
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
        }

        private IEnumerator OpenDraftPrompt()
        {
            // This is the same public gate used by Bootstrap's Application.wantsToQuit handler.
            // The continuation is counted rather than quitting the editor running this test.
            Assert.That(view.CanLeaveJournalNow(() => departureConfirmations++), Is.False);
            yield return WaitTransition();
            Assert.That(view.CinematicSuppressed, Is.True);
            Assert.That(view.CinematicInputBlocked, Is.True, "The hidden game controls stay blocked.");
            foreach (var name in new[] { "SaveAndLeave", "DiscardAndLeave", "Stay" }) AssertRaycast(Find(name));
            Find("CinematicSkip").onClick.Invoke(); Find("CinematicContinue").onClick.Invoke();
            Assert.That(endings, Is.Zero); Assert.That(advances, Is.Zero);
        }

        private Button Find(string name) => view.GetComponentsInChildren<Button>(true).Single(x => x.name == name);
        private Text FindText(string name) => view.GetComponentsInChildren<Text>(true).Single(x => x.name == name);
        private void AssertCinematicInputRestored()
        {
            var canvas = Find("CinematicSkip").GetComponentInParent<Canvas>();
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            var gameCanvas = owner.GetComponent<Canvas>();
            TestContext.WriteLine("Restored cinematic input: override=" + canvas.overrideSorting +
                ", layer=" + canvas.sortingLayerID + ", order=" + canvas.sortingOrder +
                ", mode=" + canvas.renderMode + ", raycaster=" + raycaster.enabled +
                ", event priority=" + raycaster.sortOrderPriority + ", game order=" + gameCanvas.sortingOrder);
            Assert.That(canvas.overrideSorting, Is.True);
            Assert.That(canvas.sortingLayerID, Is.EqualTo(gameCanvas.sortingLayerID));
            Assert.That(canvas.sortingOrder, Is.EqualTo(gameCanvas.sortingOrder + 1000));
            Assert.That(raycaster.enabled, Is.True);
            Assert.That(raycaster.sortOrderPriority, Is.GreaterThan(owner.GetComponent<GraphicRaycaster>().sortOrderPriority));
            Assert.That(Find("CinematicSkip").GetComponent<Image>().depth, Is.GreaterThanOrEqualTo(0),
                "Resuming a modal must preserve a rendered Graphic, not a depth=-1 graphic filtered from raycasts.");
            AssertRaycast(Find("CinematicSkip"));
        }
        private static void Press(Button button) { AssertRaycast(button); button.onClick.Invoke(); }
        private static void AssertRaycast(Button button)
        {
            Assert.That(button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, button.name);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
            var diagnostic = RaycastDiagnostic(button, position);
            Assert.That(hits, Is.Not.Empty, button.name + "; " + diagnostic);
            Assert.That(hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform),
                Is.True, button.name + " is covered by " + hits[0].gameObject.name + "; hits: " +
                string.Join(" | ", hits.Take(5).Select(hit => hit.gameObject.name + " order=" + hit.sortingOrder +
                    " module=" + hit.module.sortOrderPriority + " depth=" + hit.depth)) + "; " + diagnostic);
        }

        private static string RaycastDiagnostic(Button button, Vector2 position)
        {
            var graphic = button.GetComponent<Image>();
            var canvas = button.GetComponentInParent<Canvas>();
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            var direct = new List<RaycastResult>();
            raycaster.Raycast(new PointerEventData(EventSystem.current) { position = position }, direct);
            var registry = GraphicRegistry.GetRaycastableGraphicsForCanvas(canvas);
            var groups = string.Join(" | ", button.GetComponentsInParent<CanvasGroup>(true).Select(group =>
                group.name + "[active=" + group.isActiveAndEnabled + ",alpha=" + group.alpha +
                ",input=" + group.interactable + ",blocks=" + group.blocksRaycasts + ",ignore=" + group.ignoreParentGroups + "]"));
            return "target=" + button.name + ",screen=" + position + ",depth=" + graphic.depth +
                ",cull=" + graphic.canvasRenderer.cull + ",raycastTarget=" + graphic.raycastTarget +
                ",filter=" + graphic.Raycast(position, raycaster.eventCamera) + ",graphicCanvas=" + graphic.canvas.name +
                ",canvas=" + canvas.name + ",canvasRect=" + canvas.pixelRect + ",root=" + canvas.rootCanvas.name +
                ",order=" + canvas.sortingOrder + ",alpha=" + graphic.canvasRenderer.GetAlpha() +
                ",registry=" + registry.Count + ",registered=" + registry.Contains(graphic) +
                ",raycasterActive=" + raycaster.isActiveAndEnabled + ",direct=" +
                string.Join(",", direct.Select(hit => hit.gameObject.name)) + ",groups=" + groups;
        }
    }
}
#endif
