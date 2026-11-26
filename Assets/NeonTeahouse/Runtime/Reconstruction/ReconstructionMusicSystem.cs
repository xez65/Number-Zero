using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.Reconstruction
{
    [Serializable]
    public sealed class ReconstructionMusicCue
    {
        public string id;
        public AudioClip clip;
        public bool loop = true;
        public float fadeInSeconds = 0.35f;
        public float fadeOutSeconds = 0.35f;
    }

    public static class ReconstructionMusicSelection
    {
        public static ReconstructionMusicCue Find(IList<ReconstructionMusicCue> cues, string id)
        {
            if (cues == null || string.IsNullOrEmpty(id)) return null;
            for (var i = 0; i < cues.Count; i++)
                if (cues[i] != null && string.Equals(cues[i].id, id, StringComparison.Ordinal)) return cues[i];
            return null;
        }
    }

    public sealed class ReconstructionMusicSystem : MonoBehaviour
    {
        [SerializeField] private List<ReconstructionMusicCue> cues = new List<ReconstructionMusicCue>();
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        private AudioSource first;
        private AudioSource second;
        private AudioSource active;
        private Coroutine transition;

        public string ActiveCueId { get; private set; }
        public float Volume => volume;

        private void Awake()
        {
            first = gameObject.AddComponent<AudioSource>();
            second = gameObject.AddComponent<AudioSource>();
            first.playOnAwake = false; second.playOnAwake = false;
            first.loop = true; second.loop = true;
            first.spatialBlend = 0f; second.spatialBlend = 0f;
            ApplyVolume();
        }

        public void SetVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            ApplyVolume();
        }

        public bool Play(string cueId)
        {
            var cue = ReconstructionMusicSelection.Find(cues, cueId);
            if (cue == null || cue.clip == null) return false;
            if (transition != null) StopCoroutine(transition);
            var incoming = active == first ? second : first;
            if (active == null) incoming = first;
            transition = StartCoroutine(CrossFade(incoming, active, cue));
            ActiveCueId = cue.id;
            active = incoming;
            return true;
        }

        public void Pause() { if (active != null) active.Pause(); }
        public void Resume() { if (active != null) active.UnPause(); }

        public void Stop()
        {
            if (transition != null) StopCoroutine(transition);
            if (first != null) first.Stop();
            if (second != null) second.Stop();
            ActiveCueId = null;
            active = null;
        }

        private IEnumerator CrossFade(AudioSource incoming, AudioSource outgoing, ReconstructionMusicCue cue)
        {
            incoming.clip = cue.clip;
            incoming.loop = cue.loop;
            incoming.volume = 0f;
            incoming.Play();
            var duration = Mathf.Max(0.01f, Mathf.Max(cue.fadeInSeconds, cue.fadeOutSeconds));
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                var t = Mathf.Clamp01(elapsed / duration);
                incoming.volume = volume * t;
                if (outgoing != null) outgoing.volume = volume * (1f - t);
                yield return null;
            }
            incoming.volume = volume;
            if (outgoing != null) { outgoing.Stop(); outgoing.volume = 0f; }
            transition = null;
        }

        private void ApplyVolume()
        {
            if (first != null && first != active) first.volume = 0f;
            if (second != null && second != active) second.volume = 0f;
            if (active != null) active.volume = volume;
        }
    }
}
