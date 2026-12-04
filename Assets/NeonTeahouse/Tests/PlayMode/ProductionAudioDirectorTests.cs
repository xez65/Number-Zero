#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NeonTeahouse.Audio;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionAudioDirectorTests
    {
        private GameObject owner;
        private AudioDirector director;
        private AudioCueCatalog catalog;
        private AudioMixer mixer;
        private AudioPreferencesService preferences;
        private AudioSource original;
        private AudioClip originalClip;
        private readonly List<AudioClip> clips = new List<AudioClip>();
        private readonly Dictionary<string, float> oldGains = new Dictionary<string, float>();
        private sealed class MemoryStore : IAudioPreferencesStore
        {
            private AudioPreferences saved;
            public AudioPreferencesLoadStatus Load(out AudioPreferences value, out string error)
            { value = saved?.Clone(); error = null; return value == null ? AudioPreferencesLoadStatus.Missing : AudioPreferencesLoadStatus.Loaded; }
            public void Save(AudioPreferences value) { saved = value.Clone(); }
        }
        private AudioClip Clip(string name, float seconds)
        {
            const int rate = 48000;
            var samples = new float[Mathf.RoundToInt(seconds * rate)];
            for (var i = 0; i < samples.Length; i++) samples[i] = .01f * Mathf.Sin(2 * Mathf.PI * 220 * i / rate);
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false); clip.SetData(samples, 0); clips.Add(clip); return clip;
        }
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/NeonTeahouse/Audio/Production/NeonTeahouse.mixer");
            Assert.That(mixer, Is.Not.Null, "Copy the reviewed licensed mixer before this integration test.");
            foreach (var parameter in new[] { "Music", "LobbyMusic", "Sfx", "Voice" })
            { Assert.That(mixer.GetFloat(parameter, out var value), Is.True); oldGains[parameter] = value; }
            catalog = ScriptableObject.CreateInstance<AudioCueCatalog>(); catalog.mixer = mixer;
            foreach (var group in mixer.FindMatchingGroups(""))
            {
                if (group.name == "Music") catalog.musicGroup = group;
                if (group.name == "LobbyMusic") catalog.ambienceGroup = group;
                if (group.name == "Sfx") catalog.sfxGroup = group;
                if (group.name == "Voice") catalog.voiceGroup = group;
            }
            var cues = new List<AudioClipCue>();
            foreach (var id in new[] { "music.warm", "music.memory", "music.fire", "ambience.room" })
                cues.Add(new AudioClipCue { id = id, clip = Clip(id, 2), loop = true, gain = .5f });
            foreach (var id in new[] { "sfx.pour-water", "sfx.tea-leaf", "sfx.paper", "sfx.phone", "sfx.confirm" })
                cues.Add(new AudioClipCue { id = id, clip = Clip(id, .5f), loop = false, maximumVoices = 1, minimumInterval = .09f });
            catalog.clips = cues.ToArray(); catalog.musicCrossfadeSeconds = .1f;
            owner = new GameObject("Owned production audio test");
            if (Object.FindObjectsByType<AudioListener>().Length == 0) owner.AddComponent<AudioListener>();
            original = owner.AddComponent<AudioSource>(); original.playOnAwake = false;
            originalClip = Clip("legacy loop", 2); original.clip = originalClip;
            original.volume = .3f; original.spatialBlend = .2f; original.loop = true; original.Play();
            preferences = new AudioPreferencesService(new MemoryStore()); preferences.Initialize(.5f);
            director = owner.AddComponent<AudioDirector>();
            Assert.That(director.Configure(catalog, preferences, original), Is.True);
            director.SetScene(new AudioSceneCue("music.warm", "ambience.room"));
            yield return new WaitForSecondsRealtime(.2f);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (owner != null) Object.Destroy(owner);
            yield return null;
            foreach (var entry in oldGains) if (mixer != null) mixer.SetFloat(entry.Key, entry.Value);
            oldGains.Clear();
            foreach (var clip in clips) Object.Destroy(clip); clips.Clear();
            if (catalog != null) Object.Destroy(catalog);
        }

        [UnityTest]
        public IEnumerator AdoptsLegacySourceAndRepeatedSameContextDoesNotRestartMusic()
        {
            Assert.That(director.MusicA, Is.SameAs(original));
            Assert.That(owner.GetComponentsInChildren<AudioSource>(), Has.Length.EqualTo(7));
            var starts = director.MusicStartCount;
            var playing = director.MusicA.isPlaying ? director.MusicA : director.MusicB;
            var position = playing.timeSamples;
            for (var i = 0; i < 10; i++) director.SetScene(new AudioSceneCue("music.warm", "ambience.room"));
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(director.MusicStartCount, Is.EqualTo(starts));
            Assert.That(playing.timeSamples, Is.GreaterThan(position));
            Assert.That(director.EffectSourceCount, Is.EqualTo(AudioDirector.EffectVoiceLimit));
        }

        [UnityTest]
        public IEnumerator InterruptingMusicEndsOnLatestContextWithoutAddingSources()
        {
            director.SetScene(new AudioSceneCue("music.memory", "ambience.room"));
            yield return new WaitForSecondsRealtime(.025f);
            director.SetScene(new AudioSceneCue("music.fire", "ambience.room"));
            var deadline = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var settled = !(director.MusicA.isPlaying && director.MusicB.isPlaying) &&
                    ((director.MusicA.isPlaying && director.MusicA.clip != null && director.MusicA.clip.name == "music.fire") ||
                     (director.MusicB.isPlaying && director.MusicB.clip != null && director.MusicB.clip.name == "music.fire"));
                if (settled) break;
                yield return null;
            }
            Assert.That(director.RequestedMusicId, Is.EqualTo("music.fire"));
            var playing = director.MusicA.isPlaying ? director.MusicA : director.MusicB;
            Assert.That(playing.clip.name, Is.EqualTo("music.fire"));
            Assert.That(director.MusicA.isPlaying && director.MusicB.isPlaying, Is.False);
            Assert.That(owner.GetComponentsInChildren<AudioSource>(), Has.Length.EqualTo(7));
        }

        [UnityTest]
        public IEnumerator MediaRoutesToVoiceAndDuckingRecoversAfterSkipOrFailureReset()
        {
            var voice = owner.AddComponent<AudioSource>(); voice.clip = Clip("voice", 2); voice.playOnAwake = false;
            var movie = owner.AddComponent<AudioSource>(); movie.playOnAwake = false;
            director.BindMediaSources(voice, movie); voice.Play();
            director.SetMoviePlayback(true);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(voice.outputAudioMixerGroup, Is.SameAs(catalog.voiceGroup));
            Assert.That(movie.outputAudioMixerGroup, Is.SameAs(catalog.voiceGroup));
            Assert.That(mixer.GetFloat("Music", out var ducked), Is.True);
            Assert.That(ducked, Is.EqualTo(AudioGain.CombinedDb(.5f, .65f, -18)).Within(.1f));
            voice.Stop(); director.ResetMediaState();
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(mixer.GetFloat("Music", out var recovered), Is.True);
            Assert.That(recovered, Is.EqualTo(AudioGain.CombinedDb(.5f, .65f)).Within(.1f));
        }

        [UnityTest]
        public IEnumerator MutingAndBackgroundRecoveryDoNotRestartPlaybackOrReadOldVolume()
        {
            var starts = director.MusicStartCount;
            var settings = preferences.Current; settings.muted = true;
            Assert.That(preferences.TryApply(settings, out _), Is.True);
            yield return null;
            Assert.That(director.MusicA.mute && director.MusicB.mute && director.Ambience.mute, Is.True);
            settings.muted = false; Assert.That(preferences.TryApply(settings, out _), Is.True);
            director.SetApplicationFocused(false); yield return null;
            Assert.That(director.MusicA.mute && director.Ambience.mute, Is.True);
            director.SetApplicationFocused(true); preferences.Initialize(.01f); yield return null;
            Assert.That(director.MusicA.mute || director.Ambience.mute, Is.False);
            Assert.That(preferences.Current.master, Is.EqualTo(.5f));
            Assert.That(director.MusicStartCount, Is.EqualTo(starts));
        }

        [UnityTest]
        public IEnumerator SilentMovieKeepsBackgroundMusicButMoviePauseStillFreezesIt()
        {
            var source = director.MusicA.isPlaying ? director.MusicA : director.MusicB;
            var starts = director.MusicStartCount;
            director.SetMoviePlayback(true, false, false);
            yield return new WaitForSecondsRealtime(.05f);
            Assert.That(source.isPlaying, Is.True);
            director.SetMoviePlayback(true, true, false);
            var position = source.timeSamples;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(source.timeSamples, Is.EqualTo(position));
            director.SetMoviePlayback(false);
            yield return new WaitForSecondsRealtime(.05f);
            Assert.That(source.isPlaying, Is.True);
            Assert.That(director.MusicStartCount, Is.EqualTo(starts));
        }

        [UnityTest]
        public IEnumerator RejectedCommandsAndRepeatedEffectsCannotExceedFixedVoicePool()
        {
            Assert.That(director.NotifyAcceptedCommand(Day1Command.PrepareTea("pour"), Day1TransitionResult.Reject("拒绝")), Is.False);
            Assert.That(director.NotifyAcceptedCommand(Day1Command.PrepareTea("pour"), Day1TransitionResult.Accept("接受")), Is.True);
            Assert.That(director.NotifyAcceptedCommand(Day1Command.PrepareTea("pour"), Day1TransitionResult.Accept("接受")), Is.False);
            Assert.That(director.PlayEffect("sfx.paper"), Is.True);
            Assert.That(director.PlayEffect("sfx.phone"), Is.True);
            Assert.That(director.PlayEffect("sfx.confirm"), Is.True);
            Assert.That(director.PlayEffect("sfx.tea-leaf"), Is.False);
            Assert.That(owner.GetComponentsInChildren<AudioSource>(), Has.Length.EqualTo(7));
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(director.PlayEffect("sfx.tea-leaf"), Is.True);
        }

        [UnityTest]
        public IEnumerator UnscoredLocationFadesAmbientBedOutAndLaterRestoresItWithoutRestartingMusic()
        {
            var starts = director.MusicStartCount;
            director.SetScene(new AudioSceneCue("music.warm", null));
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(director.Ambience.isPlaying, Is.False);
            Assert.That(director.Ambience.clip, Is.Null);
            Assert.That(director.LastDiagnostic, Is.Null);
            Assert.That(director.MusicStartCount, Is.EqualTo(starts));
            director.SetScene(new AudioSceneCue("music.warm", "ambience.room"));
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(director.Ambience.isPlaying, Is.True);
            Assert.That(director.Ambience.clip, Is.SameAs(catalog.Find("ambience.room").clip));
            Assert.That(director.MusicStartCount, Is.EqualTo(starts));
        }

        [UnityTest]
        public IEnumerator DestroyingAndRecreatingDirectorReleasesOwnedSourcesAndRestoresBorrowedSource()
        {
            Object.Destroy(director);
            yield return null;
            yield return null;
            Assert.That(owner.GetComponentsInChildren<AudioSource>(), Has.Length.EqualTo(1));
            Assert.That(original.clip, Is.SameAs(originalClip));
            Assert.That(original.outputAudioMixerGroup, Is.Null);
            Assert.That(original.volume, Is.EqualTo(.3f).Within(.001));
            Assert.That(original.spatialBlend, Is.EqualTo(.2f).Within(.001));
            Assert.That(original.mute, Is.False);
            Assert.That(original.playOnAwake, Is.False);
            Assert.That(original.loop, Is.True);
            Assert.That(original.isPlaying, Is.True);
            director = owner.AddComponent<AudioDirector>();
            Assert.That(director.Configure(catalog, preferences, original), Is.True);
            director.SetScene(new AudioSceneCue("music.warm", "ambience.room"));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(owner.GetComponentsInChildren<AudioSource>(), Has.Length.EqualTo(7));
        }
    }
}
#endif
