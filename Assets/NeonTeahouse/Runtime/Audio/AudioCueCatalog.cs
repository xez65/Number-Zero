using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace NeonTeahouse.Audio
{
    [Serializable]
    public sealed class AudioClipCue
    {
        public string id;
        public AudioClip clip;
        [Range(0, 1)] public float gain = 1f;
        public bool loop;
        [Range(1, 4)] public int maximumVoices = 2;
        public float minimumInterval = .09f;
    }

    [CreateAssetMenu(menuName = "Neon Teahouse/Audio Cue Catalog")]
    public sealed class AudioCueCatalog : ScriptableObject
    {
        public AudioMixer mixer;
        public AudioMixerGroup musicGroup, ambienceGroup, sfxGroup, voiceGroup;
        // The existing licensed mixer has four exposed child parameters. An optional
        // Master parameter can be supplied by an editor-authored mixer later.
        public string masterParameter = "";
        public string musicParameter = "Music", ambienceParameter = "LobbyMusic", sfxParameter = "Sfx", voiceParameter = "Voice";
        public float musicCrossfadeSeconds = 1.6f;
        public bool pauseBackgroundForMovies = true;
        public AudioClipCue[] clips = Array.Empty<AudioClipCue>();
        public AudioClipCue Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var cue in clips ?? Array.Empty<AudioClipCue>()) if (cue != null && cue.id == id) return cue;
            return null;
        }
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (mixer == null) errors.Add("AudioMixer is missing.");
            foreach (var group in new[] { musicGroup, ambienceGroup, sfxGroup, voiceGroup })
                if (group == null || group.audioMixer != mixer) errors.Add("A required audio group is missing or belongs to another mixer.");
            if (musicCrossfadeSeconds <= 0 || float.IsNaN(musicCrossfadeSeconds) || float.IsInfinity(musicCrossfadeSeconds))
                errors.Add("Music crossfade duration is invalid.");
            if (clips == null || clips.Length == 0) errors.Add("Audio cue list is empty.");
            var distinctGroups = new HashSet<AudioMixerGroup> { musicGroup, ambienceGroup, sfxGroup, voiceGroup };
            if (distinctGroups.Count != 4) errors.Add("Music, ambience, SFX and voice need distinct mixer groups.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cue in clips ?? Array.Empty<AudioClipCue>())
            {
                if (cue == null || string.IsNullOrWhiteSpace(cue.id) || !names.Add(cue.id) || cue.clip == null)
                { errors.Add("An audio cue is missing, duplicated or has no clip."); continue; }
                if (cue.gain < 0 || cue.gain > 1 || float.IsNaN(cue.gain) || cue.maximumVoices < 1 || cue.maximumVoices > 4 ||
                    cue.minimumInterval < 0 || float.IsNaN(cue.minimumInterval) || float.IsInfinity(cue.minimumInterval)) errors.Add("Invalid cue settings: " + cue.id);
            }
            return errors;
        }
    }
}
