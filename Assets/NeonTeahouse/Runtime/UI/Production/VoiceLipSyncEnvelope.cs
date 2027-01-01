using System;
using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Samples the active dialogue voice AudioSource every frame to produce smoothed RMS
    /// lip-sync mouth states (0 closed / 1 small / 2 open) and 5 pixel waveform bar levels.
    /// Zero per-frame GC allocation.
    /// </summary>
    public sealed class VoiceLipSyncEnvelope : MonoBehaviour
    {
        public const int BarCount = 5;
        private const int SampleWindow = 256;

        private readonly float[] samples = new float[SampleWindow];
        private readonly float[] bars = new float[BarCount];
        private AudioSource boundSource;
        private Func<string> speakerProvider;

        private bool testOverrideActive;
        private string testOverrideSpeaker;
        private float testOverrideRms;

        public bool IsVoiceActive { get; private set; }
        public string ActiveSpeakerId { get; private set; }
        public float Rms01 { get; private set; }
        public int MouthState { get; private set; }

        public void Bind(AudioSource voiceSource, Func<string> activeSpeakerProvider)
        {
            boundSource = voiceSource;
            speakerProvider = activeSpeakerProvider;
        }

        public float GetBar(int index)
        {
            if (index < 0 || index >= BarCount) return 0f;
            return bars[index];
        }

        public void SetTestOverride(bool active, string speakerId, float rms)
        {
            testOverrideActive = active;
            testOverrideSpeaker = speakerId;
            testOverrideRms = Mathf.Clamp01(rms);
            SampleNow(0.05f);
        }

        public void ClearTestOverride()
        {
            testOverrideActive = false;
            testOverrideSpeaker = null;
            testOverrideRms = 0f;
            SampleNow(1f);
        }

        private void Update()
        {
            SampleNow(Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f));
        }

        public void SampleNow(float dt)
        {
            if (testOverrideActive)
            {
                IsVoiceActive = true;
                ActiveSpeakerId = testOverrideSpeaker;
                Rms01 = testOverrideRms;
                MouthState = ClassifyMouth(Rms01);
                for (var i = 0; i < BarCount; i++)
                {
                    var wave = 0.55f + 0.45f * Mathf.Sin(i * 1.35f + testOverrideRms * 12f);
                    bars[i] = Mathf.Clamp01(testOverrideRms * 1.4f * wave);
                }
                return;
            }

            if (boundSource == null || !boundSource.isPlaying)
            {
                IsVoiceActive = false;
                ActiveSpeakerId = null;
                Rms01 = Mathf.MoveTowards(Rms01, 0f, dt * 10f);
                MouthState = 0;
                for (var i = 0; i < BarCount; i++)
                    bars[i] = Mathf.MoveTowards(bars[i], 0f, dt * 9f);
                return;
            }

            boundSource.GetOutputData(samples, 0);
            var sumSq = 0f;
            var sliceLen = SampleWindow / BarCount;
            for (var b = 0; b < BarCount; b++)
            {
                var start = b * sliceLen;
                var end = b == BarCount - 1 ? SampleWindow : start + sliceLen;
                var sliceSq = 0f;
                for (var i = start; i < end; i++)
                {
                    var s = samples[i];
                    sliceSq += s * s;
                }
                sumSq += sliceSq;
                var sliceRms = Mathf.Sqrt(sliceSq / Mathf.Max(1, end - start));
                var targetBar = Mathf.Clamp01(sliceRms * 4.6f);
                bars[b] = targetBar > bars[b]
                    ? Mathf.Lerp(bars[b], targetBar, Mathf.Clamp01(dt * 28f))
                    : Mathf.MoveTowards(bars[b], targetBar, dt * 7f);
            }

            var rawRms = Mathf.Sqrt(sumSq / SampleWindow);
            var clampedRms = Mathf.Clamp01(rawRms * 3.8f);
            Rms01 = clampedRms > Rms01
                ? Mathf.Lerp(Rms01, clampedRms, Mathf.Clamp01(dt * 30f))
                : Mathf.MoveTowards(Rms01, clampedRms, dt * 9f);

            IsVoiceActive = true;
            ActiveSpeakerId = speakerProvider != null ? speakerProvider() : null;
            MouthState = ClassifyMouth(rawRms);
        }

        private static int ClassifyMouth(float rawRms)
        {
            if (rawRms >= 0.055f) return 2;
            if (rawRms >= 0.015f) return 1;
            return 0;
        }
    }
}
