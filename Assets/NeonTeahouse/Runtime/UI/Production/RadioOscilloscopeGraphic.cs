using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// 60fps dual-trace pixel CRT oscilloscope rendering an encrypted Chang'an target signal
    /// wave (amber) and the player's tuned receiver wave (celadon cyan) with lock feedback.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class RadioOscilloscopeGraphic : MaskableGraphic
    {
        private float targetFreqNorm = 0.6f;
        private float targetPhaseNorm = 0.35f;
        private float currentFreqNorm = 0.25f;
        private float currentPhaseNorm = 0.7f;
        private float match01;
        private float lock01;
        private float introOpen01 = 1f;
        private float timeSec;

        private static readonly Color32 GridColor = new Color32(34, 72, 68, 120);
        private static readonly Color32 CenterAxis = new Color32(58, 124, 114, 165);
        private static readonly Color32 TargetAmber = new Color32(230, 168, 86, 200);
        private static readonly Color32 PlayerCyan = new Color32(99, 199, 193, 255);
        private static readonly Color32 LockedGold = new Color32(255, 232, 132, 255);
        private static readonly Color32 ScanBeam = new Color32(140, 240, 224, 52);

        public int LastVertexCount { get; private set; }

        public void SetSignalState(float targetF, float targetP, float currentF, float currentP,
            float match, float lockProgress, float t, float openProgress01 = 1f)
        {
            targetFreqNorm = Mathf.Clamp01(targetF);
            targetPhaseNorm = Mathf.Clamp01(targetP);
            currentFreqNorm = Mathf.Clamp01(currentF);
            currentPhaseNorm = Mathf.Clamp01(currentP);
            match01 = Mathf.Clamp01(match);
            lock01 = Mathf.Clamp01(lockProgress);
            introOpen01 = Mathf.Clamp01(openProgress01);
            timeSec = t;
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width < 16f || r.height < 16f) return;
            var reduced = GuiMotionPreferences.ReducedMotion;
            var t = reduced ? 0.6f : timeSec;
            var open01 = reduced ? 1f : introOpen01;
            if (open01 < 0.45f)
            {
                // CRT phosphor horizontal power-on beam expanding from center
                var span = Mathf.Lerp(0.04f, 1f, Mathf.Clamp01(open01 / 0.45f));
                var cx = r.center.x;
                var hw = r.width * 0.5f * span;
                AddQuad(vh, Mathf.Round(cx - hw), Mathf.Round(r.center.y - 1f),
                    Mathf.Round(cx + hw), Mathf.Round(r.center.y + 1f), PlayerCyan);
                LastVertexCount = vh.currentVertCount;
                return;
            }
            var ampScale = Mathf.Clamp01((open01 - 0.45f) / 0.55f);

            // Graticule grid
            for (var gx = 1; gx < 8; gx++)
            {
                var x = Mathf.Round(Mathf.Lerp(r.xMin, r.xMax, gx / 8f));
                AddQuad(vh, x, r.yMin, x + 1f, r.yMax, GridColor);
            }
            for (var gy = 1; gy < 4; gy++)
            {
                var y = Mathf.Round(Mathf.Lerp(r.yMin, r.yMax, gy / 4f));
                AddQuad(vh, r.xMin, y, r.xMax, y + 1f, gy == 2 ? CenterAxis : GridColor);
            }

            // Moving vertical CRT scan beam
            if (!reduced)
            {
                var bx = Mathf.Round(Mathf.Lerp(r.xMin, r.xMax - 6f, Mathf.Repeat(t * 0.42f, 1f)));
                AddQuad(vh, bx, r.yMin, bx + 6f, r.yMax, ScanBeam);
            }

            var amp = r.height * 0.34f * ampScale;
            var cy = r.center.y;
            const int segments = 72;
            var freqT = 1.6f + targetFreqNorm * 5.2f;
            var phaseT = targetPhaseNorm * Mathf.PI * 2f;
            var freqP = 1.6f + currentFreqNorm * 5.2f;
            var phaseP = currentPhaseNorm * Mathf.PI * 2f;
            var noiseAmp = reduced ? 0f : (1f - match01) * r.height * 0.14f;

            // Encrypted target trace (amber)
            var prevTx = 0f;
            var prevTy = 0f;
            for (var i = 0; i <= segments; i++)
            {
                var u = i / (float)segments;
                var x = Mathf.Round(Mathf.Lerp(r.xMin + 2f, r.xMax - 2f, u));
                var y = Mathf.Round(cy + Mathf.Sin(u * freqT * Mathf.PI * 2f + phaseT + t * 2.1f) * amp * 0.88f);
                if (i > 0) AddPixelSegment(vh, prevTx, prevTy, x, y, 1.5f, TargetAmber);
                prevTx = x; prevTy = y;
            }

            // Player receiver trace (cyan -> locked gold)
            var waveColor = lock01 > 0.25f || match01 >= 0.92f
                ? Color32.Lerp(PlayerCyan, LockedGold, Mathf.Max(lock01, match01 >= 0.92f ? 0.5f : 0f))
                : PlayerCyan;
            var prevPx = 0f;
            var prevPy = 0f;
            for (var i = 0; i <= segments; i++)
            {
                var u = i / (float)segments;
                var x = Mathf.Round(Mathf.Lerp(r.xMin + 2f, r.xMax - 2f, u));
                var staticHash = Mathf.Sin(i * 19.7f + t * 37.3f) * Mathf.Cos(i * 7.3f - t * 21.1f);
                var y = cy + Mathf.Sin(u * freqP * Mathf.PI * 2f + phaseP + t * 2.1f) * amp * 0.88f + staticHash * noiseAmp;
                y = Mathf.Round(Mathf.Clamp(y, r.yMin + 3f, r.yMax - 3f));
                if (i > 0) AddPixelSegment(vh, prevPx, prevPy, x, y, 2f, waveColor);
                prevPx = x; prevPy = y;
            }

            LastVertexCount = vh.currentVertCount;
        }

        private static void AddPixelSegment(VertexHelper vh, float x0, float y0, float x1, float y1, float thickness, Color32 c)
        {
            var dx = x1 - x0;
            var dy = y1 - y0;
            var len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f) return;
            var nx = -dy / len * (thickness * 0.5f);
            var ny = dx / len * (thickness * 0.5f);
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(x0 + nx, y0 + ny, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x0 - nx, y0 - ny, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x1 - nx, y1 - ny, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x1 + nx, y1 + ny, 0f), c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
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
