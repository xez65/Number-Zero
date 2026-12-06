using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Renders silky 60fps+ exterior drizzle rain streaks, drifting pale blue-jade mist layers,
    /// and subtle damp threshold raindrop ripples behind the pixel-exact teahouse doorway &amp; lattice window occluder.
    /// </summary>
    public sealed class TeahouseRainMistGraphic : MaskableGraphic
    {
        private struct MistBandSpec
        {
            public float y, height, width, speed, phase, alpha;
            public bool warmHorizon;
        }

        private struct RainDropSpec
        {
            public float baseX, speed, length, phase, alpha;
            public bool nearLayer;
        }

        private struct SplashSpec
        {
            public float x, y, period, phase;
        }

        // 8 drifting layered mist sheets gliding peacefully outside the doorway & lattice windows
        private static readonly MistBandSpec[] MistBands =
        {
            new MistBandSpec { y = 122f, height = 18f, width = 220f, speed = 5.5f,  phase = 0.08f, alpha = 0.09f, warmHorizon = false },
            new MistBandSpec { y = 138f, height = 22f, width = 260f, speed = 7.2f,  phase = 0.42f, alpha = 0.11f, warmHorizon = false },
            new MistBandSpec { y = 154f, height = 20f, width = 240f, speed = 9.0f,  phase = 0.74f, alpha = 0.12f, warmHorizon = false },
            new MistBandSpec { y = 166f, height = 18f, width = 280f, speed = 6.4f,  phase = 0.25f, alpha = 0.13f, warmHorizon = false },
            new MistBandSpec { y = 174f, height = 14f, width = 210f, speed = 10.8f, phase = 0.61f, alpha = 0.12f, warmHorizon = false },
            new MistBandSpec { y = 146f, height = 16f, width = 180f, speed = -4.8f, phase = 0.31f, alpha = 0.08f, warmHorizon = false },
            new MistBandSpec { y = 160f, height = 15f, width = 190f, speed = 8.4f,  phase = 0.88f, alpha = 0.10f, warmHorizon = true  },
            new MistBandSpec { y = 44f,  height = 24f, width = 230f, speed = 4.6f,  phase = 0.50f, alpha = 0.07f, warmHorizon = false },
        };

        // Subtle wet threshold raindrop ripples right at the open doorway step (x=282..358, y=185..189)
        private static readonly SplashSpec[] Splashes =
        {
            new SplashSpec { x = 288f, y = 186.5f, period = 1.85f, phase = 0.10f },
            new SplashSpec { x = 302f, y = 187.5f, period = 2.10f, phase = 0.42f },
            new SplashSpec { x = 317f, y = 186.8f, period = 1.65f, phase = 0.78f },
            new SplashSpec { x = 332f, y = 187.8f, period = 2.30f, phase = 0.23f },
            new SplashSpec { x = 348f, y = 186.6f, period = 1.95f, phase = 0.64f },
            new SplashSpec { x = 310f, y = 185.5f, period = 2.45f, phase = 0.91f },
        };

        private static readonly RainDropSpec[] RainDrops = BuildRainDrops();

        private float phaseTime;
        private bool reducedMotion;
        public int LastVertexCount { get; private set; }

        private static RainDropSpec[] BuildRainDrops()
        {
            const int count = 56;
            var drops = new RainDropSpec[count];
            for (var i = 0; i < count; i++)
            {
                // Deterministic golden-ratio distribution across all windows & center doorway (0..640)
                var frac = Mathf.Repeat(i * 0.61803399f + 0.07f, 1f);
                var near = (i % 3) != 0;
                drops[i] = new RainDropSpec
                {
                    baseX = frac * 640f,
                    speed = near ? (145f + (i % 5) * 16f) : (92f + (i % 4) * 12f),
                    length = near ? (9.5f + (i % 4) * 2.2f) : (6.0f + (i % 3) * 1.5f),
                    phase = Mathf.Repeat(i * 0.3719f + 0.13f, 1f),
                    alpha = near ? (0.30f + (i % 4) * 0.06f) : (0.16f + (i % 3) * 0.04f),
                    nearLayer = near,
                };
            }
            return drops;
        }

        public void SetPhase(float seconds, bool reduced, bool force)
        {
            if (!force && reduced && reducedMotion && Mathf.Approximately(phaseTime, seconds))
                return;
            phaseTime = seconds;
            reducedMotion = reduced;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            DrawDriftingMist(vh, phaseTime);
            DrawFineRain(vh, phaseTime);
            if (!reducedMotion)
                DrawThresholdSplashes(vh, phaseTime);

            LastVertexCount = vh.currentVertCount;
        }

        private void DrawDriftingMist(VertexHelper vh, float t)
        {
            for (var i = 0; i < MistBands.Length; i++)
            {
                var m = MistBands[i];
                var span = FormalTeahouseAmbientLoop.ExteriorWidth + m.width;
                var rawX = m.speed >= 0f
                    ? Mathf.Repeat(t * m.speed + m.phase * span, span) - m.width
                    : FormalTeahouseAmbientLoop.ExteriorWidth - Mathf.Repeat(t * (-m.speed) + m.phase * span, span);
                var bobY = Mathf.Sin(t * 0.45f + i * 1.3f) * 2.2f;
                var y = m.y + bobY;
                var breath = 0.78f + 0.22f * Mathf.Sin(t * 0.65f + i * 1.9f);
                var a = m.alpha * breath;

                var baseCol = m.warmHorizon
                    ? new Color(0.56f, 0.74f, 0.80f, a)
                    : new Color(0.46f, 0.74f, 0.82f, a);

                // Feathered 3-layer horizontal mist ribbon (soft outer feather + denser core)
                AddSmoothRect(vh, rawX, y, m.width, m.height, new Color(baseCol.r, baseCol.g, baseCol.b, a * 0.40f));
                AddSmoothRect(vh, rawX + m.width * 0.14f, y + m.height * 0.18f, m.width * 0.72f, m.height * 0.64f, new Color(baseCol.r, baseCol.g, baseCol.b, a * 0.55f));
                AddSmoothRect(vh, rawX + m.width * 0.30f, y + m.height * 0.34f, m.width * 0.40f, m.height * 0.32f, new Color(0.68f, 0.88f, 0.92f, a * 0.48f));
            }
        }

        private void DrawFineRain(VertexHelper vh, float t)
        {
            const float travelH = FormalTeahouseAmbientLoop.ExteriorHeight + 28f;
            const float slantSlope = -0.17f; // Subtle gentle rightward-to-leftward wind slant

            for (var i = 0; i < RainDrops.Length; i++)
            {
                var d = RainDrops[i];
                var u = Mathf.Repeat((t * d.speed) / travelH + d.phase, 1f);
                var headY = -14f + u * travelH;
                var headX = Mathf.Repeat(d.baseX + headY * slantSlope, FormalTeahouseAmbientLoop.ExteriorWidth);

                // Fade softly at very top & bottom of exterior aperture
                var edgeFade = Mathf.Clamp01(Mathf.Min((headY + 8f) / 16f, (FormalTeahouseAmbientLoop.ExteriorHeight - headY + 10f) / 22f));
                var alpha = d.alpha * edgeFade;
                if (alpha < 0.03f) continue;

                // Crisp slanted multi-segment fine drizzle streak (smooth 60fps float precision)
                var steps = d.nearLayer ? 4 : 3;
                var segLen = d.length / steps;
                var width = d.nearLayer ? 0.68f : 0.52f;
                for (var s = 0; s < steps; s++)
                {
                    var frac = 1f - (float)s / steps;
                    var sy = headY - s * segLen;
                    var sx = headX - s * segLen * slantSlope;
                    var sa = alpha * (0.35f + 0.65f * frac);
                    var col = d.nearLayer
                        ? new Color(0.72f, 0.90f, 0.96f, sa)
                        : new Color(0.56f, 0.78f, 0.88f, sa);
                    AddSmoothRect(vh, sx, sy, width, segLen + 0.35f, col);
                }
            }
        }

        private void DrawThresholdSplashes(VertexHelper vh, float t)
        {
            for (var i = 0; i < Splashes.Length; i++)
            {
                var sp = Splashes[i];
                var u = Mathf.Repeat(t / sp.period + sp.phase, 1f);
                if (u > 0.38f) continue;
                var p = u / 0.38f;
                var ringW = Mathf.Lerp(1.2f, 5.2f, p);
                var alpha = (1f - p) * 0.42f;
                var col = new Color(0.68f, 0.90f, 0.96f, alpha);
                AddSmoothRect(vh, sp.x - ringW * 0.5f, sp.y, ringW, 0.65f, col);
                if (p < 0.35f)
                    AddSmoothRect(vh, sp.x - 0.4f, sp.y - Mathf.Lerp(0.4f, 1.8f, p / 0.35f), 0.8f, 0.8f, new Color(0.84f, 0.96f, 1f, alpha * 0.9f));
            }
        }

        private static void AddSmoothRect(VertexHelper vh, float x, float y, float width, float height, Color col)
        {
            if (width <= 0.01f || height <= 0.01f || col.a <= 0.005f) return;
            var cx0 = Mathf.Max(0f, x);
            var cy0 = Mathf.Max(0f, y);
            var cx1 = Mathf.Min(FormalTeahouseAmbientLoop.ExteriorWidth, x + width);
            var cy1 = Mathf.Min(FormalTeahouseAmbientLoop.ExteriorHeight, y + height);
            if (cx1 <= cx0 || cy1 <= cy0) return;

            var y0 = -cy1;
            var y1 = -cy0;
            var idx = vh.currentVertCount;
            var c32 = (Color32)col;
            vh.AddVert(new Vector3(cx0, y0, 0f), c32, Vector2.zero);
            vh.AddVert(new Vector3(cx0, y1, 0f), c32, Vector2.up);
            vh.AddVert(new Vector3(cx1, y1, 0f), c32, Vector2.one);
            vh.AddVert(new Vector3(cx1, y0, 0f), c32, Vector2.right);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx + 2, idx + 3, idx);
        }
    }
}
