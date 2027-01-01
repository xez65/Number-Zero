using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Crisp 5-bar pixel audio waveform rendered beside the active speaker nameplate during voice playback.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class VoiceWaveformGraphic : MaskableGraphic
    {
        private VoiceLipSyncEnvelope envelope;
        private int lastSignature = -1;

        private static readonly Color32 BarAmber = new Color32(230, 168, 86, 255);
        private static readonly Color32 BarPeakCyan = new Color32(99, 199, 193, 255);

        public void Bind(VoiceLipSyncEnvelope source)
        {
            envelope = source;
            lastSignature = -1;
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        private void Update()
        {
            if (envelope == null || !envelope.IsVoiceActive)
            {
                if (lastSignature != 0)
                {
                    lastSignature = 0;
                    SetVerticesDirty();
                }
                return;
            }
            var sig = 1;
            for (var i = 0; i < VoiceLipSyncEnvelope.BarCount; i++)
            {
                var h = Mathf.RoundToInt(Mathf.Clamp01(envelope.GetBar(i)) * 10f);
                sig = sig * 31 + h;
            }
            if (sig != lastSignature)
            {
                lastSignature = sig;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (envelope == null || !envelope.IsVoiceActive) return;
            var rect = rectTransform.rect;
            var barWidth = 2f;
            var gap = 2f;
            var maxBarHeight = Mathf.Max(4f, Mathf.Min(12f, rect.height - 2f));
            var totalWidth = VoiceLipSyncEnvelope.BarCount * barWidth + (VoiceLipSyncEnvelope.BarCount - 1) * gap;
            var startX = rect.xMax - totalWidth - 4f;
            var reduced = GuiMotionPreferences.ReducedMotion;

            for (var i = 0; i < VoiceLipSyncEnvelope.BarCount; i++)
            {
                var level = reduced ? (i % 2 == 0 ? 0.45f : 0.72f) : Mathf.Clamp01(envelope.GetBar(i));
                var h = Mathf.Max(2f, Mathf.Round(level * maxBarHeight));
                var x0 = Mathf.Round(startX + i * (barWidth + gap));
                var y0 = Mathf.Round(rect.center.y - h * 0.5f);
                var c = level >= 0.72f ? BarPeakCyan : BarAmber;
                AddQuad(vh, x0, y0, x0 + barWidth, y0 + h, c);
            }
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
