using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Crisp 5-bar pixel audio waveform with celadon-gold floating peak-hold caps and
    /// warm-bronze baseline ticks rendered beside the active speaker nameplate during voice playback.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class VoiceWaveformGraphic : MaskableGraphic
    {
        private const float PeakHoldSeconds = 0.04f;
        private const float PeakFallSpeed = 1f / 0.45f;

        private readonly float[] peakLevels = new float[VoiceLipSyncEnvelope.BarCount];
        private readonly float[] peakHoldTimers = new float[VoiceLipSyncEnvelope.BarCount];
        private VoiceLipSyncEnvelope envelope;
        private int lastSignature = -1;

        private static readonly Color32 BarAmber = new Color32(230, 168, 86, 255);
        private static readonly Color32 BarPeakCyan = new Color32(99, 199, 193, 255);
        private static readonly Color32 PeakCapCeladonGold = new Color32(222, 238, 188, 255);
        private static readonly Color32 BaselineBronze = new Color32(154, 119, 82, 168);

        public int LastVertexCount { get; private set; }

        public float GetPeakLevel(int index)
        {
            if (index < 0 || index >= peakLevels.Length) return 0f;
            return peakLevels[index];
        }

        public void Bind(VoiceLipSyncEnvelope source)
        {
            envelope = source;
            ResetPeaks();
            lastSignature = -1;
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GuiMotionPreferences.Changed += OnMotionPreferenceChanged;
        }

        protected override void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnMotionPreferenceChanged;
            base.OnDisable();
        }

        private void OnMotionPreferenceChanged()
        {
            if (!GuiMotionPreferences.ReducedMotion) ResetPeaks();
            lastSignature = -1;
            SetVerticesDirty();
        }

        private void ResetPeaks()
        {
            for (var i = 0; i < peakLevels.Length; i++)
            {
                peakLevels[i] = 0f;
                peakHoldTimers[i] = 0f;
            }
        }

        private static float StaticBarLevel(int index)
        {
            return index % 2 == 0 ? 0.45f : 0.72f;
        }

        private void Update()
        {
            if (envelope == null || !envelope.IsVoiceActive)
            {
                if (lastSignature != 0)
                {
                    ResetPeaks();
                    lastSignature = 0;
                    SetVerticesDirty();
                }
                return;
            }

            var reduced = GuiMotionPreferences.ReducedMotion;
            if (reduced)
            {
                for (var i = 0; i < VoiceLipSyncEnvelope.BarCount; i++)
                {
                    peakLevels[i] = StaticBarLevel(i);
                    peakHoldTimers[i] = 0f;
                }
                if (lastSignature != 2)
                {
                    lastSignature = 2;
                    SetVerticesDirty();
                }
                return;
            }

            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            var sig = 17;
            for (var i = 0; i < VoiceLipSyncEnvelope.BarCount; i++)
            {
                var level = Mathf.Clamp01(envelope.GetBar(i));
                if (level >= peakLevels[i])
                {
                    peakLevels[i] = level;
                    peakHoldTimers[i] = PeakHoldSeconds;
                }
                else if (peakHoldTimers[i] > 0f)
                {
                    peakHoldTimers[i] = Mathf.Max(0f, peakHoldTimers[i] - dt);
                }
                else
                {
                    peakLevels[i] = Mathf.Max(level, peakLevels[i] - dt * PeakFallSpeed);
                }

                var qBar = Mathf.RoundToInt(level * 64f);
                var qPeak = Mathf.RoundToInt(peakLevels[i] * 256f);
                sig = unchecked(sig * 31 + qBar);
                sig = unchecked(sig * 31 + qPeak);
            }

            // Ensure non-zero active signature distinct from 0 (inactive) and 2 (reduced static)
            if (sig == 0 || sig == 2) sig = 3;
            if (sig != lastSignature)
            {
                lastSignature = sig;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (envelope == null || !envelope.IsVoiceActive)
            {
                LastVertexCount = 0;
                return;
            }

            var rect = rectTransform.rect;
            if (rect.width < 8f || rect.height < 6f)
            {
                LastVertexCount = 0;
                return;
            }

            const float barWidth = 2f;
            const float gap = 2f;
            var totalWidth = VoiceLipSyncEnvelope.BarCount * barWidth + (VoiceLipSyncEnvelope.BarCount - 1) * gap;
            var startX = rect.xMax - totalWidth - 4f;
            var reduced = GuiMotionPreferences.ReducedMotion;

            // Vertical budget: 1px baseline tick + 1px gap + active bar + 1px gap + 1px floating peak cap
            var padY = rect.height >= 16f ? 2f : 1f;
            var usableHeight = Mathf.Max(6f, Mathf.Min(15f, rect.height - padY * 2f));
            var tickY = Mathf.Round(rect.center.y - usableHeight * 0.5f);
            var barBottom = tickY + 2f;
            var maxBarHeight = Mathf.Max(2f, usableHeight - 4f);

            for (var i = 0; i < VoiceLipSyncEnvelope.BarCount; i++)
            {
                var level = reduced ? StaticBarLevel(i) : Mathf.Clamp01(envelope.GetBar(i));
                var peak = reduced ? level : Mathf.Clamp01(Mathf.Max(level, peakLevels[i]));
                var barHeight = Mathf.Max(2f, Mathf.Round(level * maxBarHeight));
                var peakHeight = Mathf.Max(barHeight, peak * maxBarHeight);
                var x0 = Mathf.Round(startX + i * (barWidth + gap));

                // Subtle warm-bronze 2x1 baseline tick beneath each active bar
                AddQuad(vh, x0, tickY, x0 + barWidth, tickY + 1f, BaselineBronze);

                // Active equalizer bar
                var barColor = level >= 0.72f ? BarPeakCyan : BarAmber;
                AddQuad(vh, x0, barBottom, x0 + barWidth, barBottom + barHeight, barColor);

                // Crisp 2x1 bright celadon-gold floating peak-hold cap (continuous float drift at 60fps)
                var capY = reduced ? Mathf.Round(barBottom + barHeight + 1f) : (barBottom + peakHeight + 1f);
                AddQuad(vh, x0, capY, x0 + barWidth, capY + 1f, PeakCapCeladonGold);
            }

            LastVertexCount = vh.currentVertCount;
        }

        private static void AddQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 c)
        {
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x0, y1, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y1, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y0, 0f), c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
