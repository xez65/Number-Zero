using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.Audio;

namespace NeonTeahouse.Audio
{
    /// <summary>One owner for game audio; adopts the bootstrap loop instead of leaving a duplicate bed.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public const int EffectVoiceLimit = 4;
        private AudioCueCatalog catalog;
        private AudioPreferencesService preferences;
        private AudioPreferences currentPreferences;
        private uint preferencesRevision = uint.MaxValue;
        private readonly AudioSource[] music = new AudioSource[2];
        private AudioSource ambience, voice, movie;
        private AudioSource[] effects;
        private MusicCrossfadeState crossfade;
        private readonly AudioDuckingState duck = new AudioDuckingState();
        private readonly SfxVoiceBudget budget = new SfxVoiceBudget(EffectVoiceLimit);
        private readonly Dictionary<string, float> applied = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly HashSet<string> warnings = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<GameObject> ownedSourceObjects = new List<GameObject>();
        private AdoptedSourceState adoptedSource;
        private AudioClipCue pendingMusic, pendingAmbience;
        private string requestedMusic, requestedAmbience;
        private bool movieActive, moviePaused, gamePaused, sourcesPaused, background;
        private bool movieHasSoundtrack = true;
        private bool stoppingAmbience;
        private bool[] pausedSources;
        private AudioSource[] backgroundSources;
        private double effectClock;
        private int pitchVariation;
        public bool IsConfigured { get; private set; }
        public string LastDiagnostic { get; private set; }
        public int MusicStartCount { get; private set; }
        public AudioSource MusicA => music[0];
        public AudioSource MusicB => music[1];
        public AudioSource Ambience => ambience;
        public int EffectSourceCount => effects?.Length ?? 0;
        public string RequestedMusicId => requestedMusic;
        public AudioPreferences DevicePreferences => preferences?.Current;

        public bool Configure(AudioCueCatalog configuredCatalog, AudioPreferencesService devicePreferences, AudioSource existingLoop)
        {
            if (IsConfigured) return catalog == configuredCatalog && preferences == devicePreferences && music[0] == existingLoop;
            if (configuredCatalog == null || devicePreferences == null || !devicePreferences.Initialized || existingLoop == null)
                return Diagnostic("Audio catalog, initialized preferences and the existing loop source are required.");
            var errors = configuredCatalog.Validate();
            if (errors.Count != 0) return Diagnostic(string.Join(" ", errors));
            foreach (var parameter in new[] { configuredCatalog.musicParameter, configuredCatalog.ambienceParameter,
                configuredCatalog.sfxParameter, configuredCatalog.voiceParameter })
                if (string.IsNullOrWhiteSpace(parameter) || !configuredCatalog.mixer.GetFloat(parameter, out _))
                    return Diagnostic("Missing exposed mixer parameter: " + parameter);
            if (!string.IsNullOrEmpty(configuredCatalog.masterParameter) && !configuredCatalog.mixer.GetFloat(configuredCatalog.masterParameter, out _))
                return Diagnostic("Missing exposed master parameter: " + configuredCatalog.masterParameter);
            catalog = configuredCatalog; preferences = devicePreferences;
            // This is the existing Bootstrap source. Its old per-source user gain moves
            // to the shared mixer; there is no second legacy ambience/music loop.
            adoptedSource = new AdoptedSourceState(existingLoop);
            music[0] = existingLoop; music[0].outputAudioMixerGroup = catalog.musicGroup;
            music[0].loop = true; music[0].playOnAwake = false; music[0].spatialBlend = 0; music[0].volume = 1; music[0].mute = true;
            music[1] = CreateSource("MusicCrossfade", catalog.musicGroup, true);
            ambience = CreateSource("RoomAmbience", catalog.ambienceGroup, true);
            effects = new AudioSource[EffectVoiceLimit];
            for (var index = 0; index < effects.Length; index++) effects[index] = CreateSource("EffectVoice" + index, catalog.sfxGroup, false);
            backgroundSources = new AudioSource[3 + effects.Length];
            backgroundSources[0] = music[0]; backgroundSources[1] = music[1]; backgroundSources[2] = ambience;
            Array.Copy(effects, 0, backgroundSources, 3, effects.Length); pausedSources = new bool[backgroundSources.Length];
            crossfade = new MusicCrossfadeState(StartMusicSlot, StopMusicSlot);
            crossfade.Seed(existingLoop.clip == null ? null : "__legacy_loop__", existingLoop.isPlaying);
            IsConfigured = true; preferencesRevision = uint.MaxValue;
            BindMediaSources(voice, movie);
            ApplyPause();
            return true;
        }

        private AudioSource CreateSource(string label, AudioMixerGroup group, bool loop)
        {
            var child = new GameObject(label); child.transform.SetParent(transform, false);
            ownedSourceObjects.Add(child);
            var source = child.AddComponent<AudioSource>(); source.playOnAwake = false; source.loop = loop;
            source.spatialBlend = 0; source.outputAudioMixerGroup = group; source.mute = true; source.volume = 0;
            return source;
        }

        public void Observe(Day1Content content, Day1Snapshot state, bool menuVisible = false)
        {
            if (!IsConfigured) return;
            var context = AudioContextPolicy.Select(content, state, menuVisible);
            SetScene(context);
        }

        public void SetScene(AudioSceneCue context)
        {
            if (!IsConfigured) return;
            if (context.Music != requestedMusic)
            {
                var cue = catalog.Find(context.Music);
                if (cue == null || !cue.loop) Diagnostic("Missing looping music cue: " + context.Music);
                else { requestedMusic = context.Music; pendingMusic = cue; Prepare(cue.clip); }
            }
            if (context.Ambience != requestedAmbience)
            {
                if (string.IsNullOrEmpty(context.Ambience))
                {
                    requestedAmbience = null; pendingAmbience = null; stoppingAmbience = true;
                }
                else
                {
                    var cue = catalog.Find(context.Ambience);
                    if (cue == null || !cue.loop) Diagnostic("Missing looping ambience cue: " + context.Ambience);
                    else { requestedAmbience = context.Ambience; pendingAmbience = cue; stoppingAmbience = false; Prepare(cue.clip); }
                }
            }
        }

        private static void Prepare(AudioClip clip)
        {
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }
        private bool Ready(AudioClipCue cue)
        {
            if (cue.clip.loadState == AudioDataLoadState.Failed) { Diagnostic("Audio data could not be loaded: " + cue.id); return false; }
            return cue.clip.loadState == AudioDataLoadState.Loaded;
        }
        private void StartMusicSlot(int index, string id)
        {
            var cue = catalog.Find(id); if (cue?.clip == null) return;
            var source = music[index]; source.Stop(); source.clip = cue.clip; source.loop = true; source.volume = 0; source.Play();
            MusicStartCount++;
        }
        private void StopMusicSlot(int index) { music[index].Stop(); music[index].clip = null; music[index].volume = 0; }

        public bool NotifyAcceptedCommand(Day1Command command, Day1TransitionResult result)
        {
            var id = AudioContextPolicy.AcceptedCommandCue(command, result != null && result.Accepted);
            return id != null && PlayEffect(id);
        }

        /// <summary>Call only after a UI action was accepted, or for an explicitly displayed error.</summary>
        public bool PlayEffect(string id)
        {
            if (!IsConfigured || sourcesPaused) return false;
            var cue = catalog.Find(id);
            if (cue?.clip == null || cue.loop || !id.StartsWith("sfx.", StringComparison.Ordinal)) return false;
            Prepare(cue.clip); if (!Ready(cue)) return false;
            var pitch = new[] { .99f, 1f, 1.01f }[pitchVariation++ % 3];
            if (!budget.TryReserve(id, effectClock, cue.clip.length / pitch, cue.maximumVoices, cue.minimumInterval, out var index)) return false;
            var source = effects[index]; source.Stop(); source.clip = cue.clip; source.pitch = pitch; source.volume = cue.gain; source.Play();
            return true;
        }

        public void BindMediaSources(AudioSource voiceSource, AudioSource movieSource)
        {
            voice = voiceSource; movie = movieSource;
            if (!IsConfigured) return;
            foreach (var source in new[] { voice, movie })
                if (source != null) { source.outputAudioMixerGroup = catalog.voiceGroup; source.volume = 1; source.spatialBlend = 0; }
            applied.Clear();
        }
        public void SetMoviePlayback(bool active, bool paused = false, bool hasSoundtrack = true)
        {
            movieActive = active; moviePaused = active && paused; movieHasSoundtrack = hasSoundtrack;
            duck.SetMovie(active && hasSoundtrack); ApplyPause();
        }
        public void SetGamePaused(bool paused) { gamePaused = paused; ApplyPause(); }
        public void ResetMediaState()
        {
            movieActive = moviePaused = false; duck.Reset(); ApplyPause();
        }
        public void ResetSession()
        {
            ResetMediaState(); budget.Reset();
            if (effects != null) foreach (var source in effects) source.Stop();
            // Music is context-owned. A campaign restart requests its new context, while
            // menu opens, save loads and preferences changes never blindly call Play().
        }
        private void ApplyPause()
        {
            if (!IsConfigured) return;
            var pause = gamePaused || moviePaused || movieActive && movieHasSoundtrack && catalog.pauseBackgroundForMovies;
            if (pause == sourcesPaused) return;
            sourcesPaused = pause;
            for (var index = 0; index < backgroundSources.Length; index++)
            {
                var source = backgroundSources[index];
                if (pause) { pausedSources[index] = source.isPlaying; if (pausedSources[index]) source.Pause(); }
                else { if (pausedSources[index]) source.UnPause(); pausedSources[index] = false; }
            }
        }

        private void Update() { Tick(Time.unscaledDeltaTime); }
        public void Tick(float unscaledSeconds)
        {
            if (!IsConfigured) return;
            if (float.IsNaN(unscaledSeconds) || float.IsInfinity(unscaledSeconds) || unscaledSeconds < 0) return;
            if (preferencesRevision != preferences.Revision)
            { preferencesRevision = preferences.Revision; currentPreferences = preferences.Current; applied.Clear(); }
            duck.SetVoice(voice != null && voice.isPlaying);
            duck.SetMovie(movieActive && movieHasSoundtrack);
            duck.Tick(unscaledSeconds);
            if (!sourcesPaused)
            {
                effectClock += unscaledSeconds;
                if (pendingMusic != null)
                {
                    if (Ready(pendingMusic)) { crossfade.Request(pendingMusic.id, catalog.musicCrossfadeSeconds); pendingMusic = null; }
                    else if (pendingMusic.clip.loadState == AudioDataLoadState.Failed) pendingMusic = null;
                }
                crossfade.Tick(unscaledSeconds);
                for (var index = 0; index < music.Length; index++)
                {
                    var cue = catalog.Find(crossfade.IdAt(index));
                    music[index].volume = crossfade.GainAt(index) * (cue == null ? 1 : cue.gain);
                }
                if (stoppingAmbience)
                {
                    ambience.volume = Mathf.MoveTowards(ambience.volume, 0, unscaledSeconds * 4);
                    if (ambience.volume <= .0001f)
                    { ambience.Stop(); ambience.clip = null; stoppingAmbience = false; }
                }
                else if (pendingAmbience != null)
                {
                    if (Ready(pendingAmbience))
                    {
                        ambience.volume = Mathf.MoveTowards(ambience.volume, 0, unscaledSeconds * 4);
                        if (ambience.volume <= .0001f)
                        { ambience.Stop(); ambience.clip = pendingAmbience.clip; ambience.Play(); pendingAmbience = null; }
                    }
                    else if (pendingAmbience.clip.loadState == AudioDataLoadState.Failed) pendingAmbience = null;
                }
                else if (ambience.clip != null)
                    ambience.volume = Mathf.MoveTowards(ambience.volume, catalog.Find(requestedAmbience)?.gain ?? 0, unscaledSeconds * 4);
            }
            ApplyMixer();
        }

        private void ApplyMixer(bool updateSourceMute = true)
        {
            if (currentPreferences == null || catalog == null || catalog.mixer == null) return;
            var silent = currentPreferences.muted || currentPreferences.master <= 0 || background && currentPreferences.muteInBackground;
            var master = silent ? 0 : currentPreferences.master;
            var hasMaster = !string.IsNullOrEmpty(catalog.masterParameter);
            if (hasMaster) SetMixer(catalog.masterParameter, AudioGain.ToDb(master));
            SetMixer(catalog.musicParameter, AudioGain.CombinedDb(hasMaster ? 1 : master, currentPreferences.music, duck.MusicDb));
            SetMixer(catalog.ambienceParameter, AudioGain.CombinedDb(hasMaster ? 1 : master, currentPreferences.ambience, duck.AmbienceDb));
            SetMixer(catalog.sfxParameter, AudioGain.CombinedDb(hasMaster ? 1 : master, currentPreferences.sfx));
            SetMixer(catalog.voiceParameter, AudioGain.CombinedDb(hasMaster ? 1 : master, currentPreferences.voice));
            if (!updateSourceMute) return;
            music[0].mute = music[1].mute = silent || currentPreferences.music <= 0;
            ambience.mute = silent || currentPreferences.ambience <= 0;
            foreach (var effect in effects) effect.mute = silent || currentPreferences.sfx <= 0;
            if (voice != null) voice.mute = silent || currentPreferences.voice <= 0;
            if (movie != null) movie.mute = silent || currentPreferences.voice <= 0;
        }
        private void SetMixer(string parameter, float value)
        {
            if (applied.TryGetValue(parameter, out var previous) && Mathf.Abs(previous - value) < .01f) return;
            if (catalog.mixer.SetFloat(parameter, value)) applied[parameter] = value;
            else Diagnostic("Mixer rejected an exposed volume parameter: " + parameter);
        }
        public void SetApplicationFocused(bool focused) { background = !focused; applied.Clear(); }
        private void OnApplicationFocus(bool focused) { SetApplicationFocused(focused); }
        private bool Diagnostic(string message)
        {
            LastDiagnostic = message;
            if (warnings.Add(message)) Debug.LogWarning("NeonTeahouse audio: " + message, this);
            return false;
        }
        private void OnDestroy()
        {
            if (IsConfigured)
            {
                foreach (var source in backgroundSources) if (source != null) source.Stop();
                duck.Reset(); duck.Tick(1); applied.Clear(); ApplyMixer(false);
                adoptedSource.Restore();
            }
            IsConfigured = false;
            foreach (var child in ownedSourceObjects)
            {
                if (child == null) continue;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            ownedSourceObjects.Clear();
        }

        private sealed class AdoptedSourceState
        {
            private readonly AudioSource source;
            private readonly AudioClip clip;
            private readonly AudioMixerGroup group;
            private readonly bool loop, playOnAwake, mute, wasPlaying;
            private readonly float volume, spatialBlend;
            private readonly int timeSamples;

            public AdoptedSourceState(AudioSource source)
            {
                this.source = source; clip = source.clip; group = source.outputAudioMixerGroup;
                loop = source.loop; playOnAwake = source.playOnAwake; mute = source.mute;
                volume = source.volume; spatialBlend = source.spatialBlend;
                wasPlaying = source.isPlaying; timeSamples = clip != null ? source.timeSamples : 0;
            }

            public void Restore()
            {
                // The bootstrap owns this component; destroying the director alone must
                // neither destroy it nor leave the old loop bound to our mixer/mute state.
                if (source == null) return;
                source.Stop(); source.clip = clip; source.outputAudioMixerGroup = group;
                source.loop = loop; source.playOnAwake = playOnAwake; source.mute = mute;
                source.volume = volume; source.spatialBlend = spatialBlend;
                if (clip == null) return;
                source.timeSamples = Mathf.Clamp(timeSamples, 0, clip.samples - 1);
                if (wasPlaying && source.isActiveAndEnabled) source.Play();
            }
        }
    }
}
