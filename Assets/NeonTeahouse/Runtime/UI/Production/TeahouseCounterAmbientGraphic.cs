using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Renders silky 60fps+ interior teahouse front-hall ambient effects on the 640x360 canvas:
    /// flickering charcoal firelight &amp; warm spill from the counter tea stove, continuous rising sinuous tea steam
    /// from the bronze kettle (lid + spouts) and gaiwan/teacup, warm breathing glow on the hanging paper lantern,
    /// and gentle floating warm dust motes.
    /// </summary>
    public sealed class TeahouseCounterAmbientGraphic : MaskableGraphic
    {
        private struct EmberSparkSpec
        {
            public float baseX, speed, phase, drift;
        }

        private struct DustMoteSpec
        {
            public float baseX, baseY, ampX, ampY, speed, phase;
            public bool warm;
        }

        // Exact coordinates measured directly from bg-teahouse-current.png (640x360 top-left logical pixels)
        private const float FireboxX = 45f;
        private const float FireboxY = 276f;
        private const float FireboxW = 28f;
        private const float FireboxH = 12f;

        private const float KettleLidX = 59f;
        private const float KettleLidY = 236f;
        private const float KettleRightSpoutX = 86f;
        private const float KettleRightSpoutY = 242f;
        private const float KettleLeftSpoutX = 33f;
        private const float KettleLeftSpoutY = 242f;
        private const float GaiwanRimX = 128f;
        private const float GaiwanRimY = 263f;
        private const float CupRimX = 211f;
        private const float CupRimY = 277f;

        private static readonly EmberSparkSpec[] Sparks =
        {
            new EmberSparkSpec { baseX = 51f, speed = 1.65f, phase = 0.05f, drift = 1.4f  },
            new EmberSparkSpec { baseX = 56f, speed = 2.05f, phase = 0.32f, drift = -1.2f },
            new EmberSparkSpec { baseX = 60f, speed = 1.80f, phase = 0.58f, drift = 1.1f  },
            new EmberSparkSpec { baseX = 64f, speed = 2.25f, phase = 0.79f, drift = -1.5f },
            new EmberSparkSpec { baseX = 68f, speed = 1.50f, phase = 0.19f, drift = 0.9f  },
        };

        private static readonly DustMoteSpec[] Motes =
        {
            new DustMoteSpec { baseX = 48f,  baseY = 96f,  ampX = 5.0f, ampY = 4.0f, speed = 0.58f, phase = 0.3f, warm = true  },
            new DustMoteSpec { baseX = 88f,  baseY = 74f,  ampX = 5.5f, ampY = 4.5f, speed = 0.50f, phase = 1.8f, warm = true  },
            new DustMoteSpec { baseX = 148f, baseY = 142f, ampX = 4.8f, ampY = 3.8f, speed = 0.62f, phase = 3.2f, warm = true  },
            new DustMoteSpec { baseX = 258f, baseY = 198f, ampX = 5.2f, ampY = 4.2f, speed = 0.54f, phase = 4.7f, warm = false },
            new DustMoteSpec { baseX = 382f, baseY = 208f, ampX = 5.0f, ampY = 3.6f, speed = 0.66f, phase = 2.5f, warm = false },
        };

        private float phaseTime;
        private bool reducedMotion;
        public int LastVertexCount { get; private set; }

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

            DrawStoveFirelight(vh, phaseTime);
            DrawKettleAndTeaSteam(vh, phaseTime);
            DrawLanternBreath(vh, phaseTime);
            if (!reducedMotion)
                DrawWarmDustMotes(vh, phaseTime);

            LastVertexCount = vh.currentVertCount;
        }

        private void DrawStoveFirelight(VertexHelper vh, float t)
        {
            // Organic multi-harmonic charcoal fire flicker (never mechanical sine)
            var flickerA = 0.5f + 0.5f * Mathf.Sin(t * 7.3f + Mathf.Sin(t * 2.9f) * 1.4f);
            var flickerB = 0.5f + 0.5f * Mathf.Sin(t * 11.7f + 1.6f);
            var flickerC = 0.5f + 0.5f * Mathf.Sin(t * 4.1f + 0.8f);
            var intensity = Mathf.Clamp01(0.45f + 0.35f * flickerA + 0.14f * flickerB + 0.06f * flickerC);

            // 1. Deep crimson-amber ember bed across the firebox lattice (x=45..73, y=276..288)
            AddSmoothRect(vh, FireboxX, FireboxY, FireboxW, FireboxH,
                new Color(0.96f, 0.38f, 0.14f, Mathf.Lerp(0.14f, 0.34f, intensity)));

            // 2. Dancing warm flame tongues inside the lattice openings
            for (var i = 0; i < 4; i++)
            {
                var wave = 0.5f + 0.5f * Mathf.Sin(t * (6.2f + i * 1.7f) + i * 1.85f);
                var fx = FireboxX + 3.5f + i * 6.2f + Mathf.Sin(t * 4.5f + i) * 0.9f;
                var fh = Mathf.Lerp(4.2f, 8.8f, wave);
                var fw = Mathf.Lerp(3.2f, 4.8f, 1f - wave * 0.4f);
                var fy = (FireboxY + FireboxH - 1.2f) - fh;
                AddSmoothRect(vh, fx - fw * 0.5f, fy, fw, fh,
                    new Color(1.00f, 0.66f, 0.22f, Mathf.Lerp(0.24f, 0.56f, wave)));
            }

            // 3. Hot bright golden-white central flame heart
            var heartH = Mathf.Lerp(4.0f, 7.6f, flickerA);
            var heartW = Mathf.Lerp(4.5f, 7.5f, flickerC);
            AddSmoothRect(vh, 59f - heartW * 0.5f, 286.5f - heartH, heartW, heartH,
                new Color(1.00f, 0.92f, 0.64f, Mathf.Lerp(0.32f, 0.64f, flickerA)));

            // 4. Tiny rising incandescent embers inside the grate
            if (!reducedMotion)
            {
                for (var i = 0; i < Sparks.Length; i++)
                {
                    var sp = Sparks[i];
                    var u = Mathf.Repeat(t * sp.speed * 0.42f + sp.phase, 1f);
                    var sx = sp.baseX + Mathf.Sin(u * Mathf.PI * 2f + i) * sp.drift;
                    var sy = (FireboxY + FireboxH - 1.5f) - u * (FireboxH - 2.5f);
                    var sa = Mathf.Sin(u * Mathf.PI) * 0.82f;
                    AddSmoothRect(vh, sx, sy, 1.0f, 1.0f, new Color(1.00f, 0.90f, 0.56f, sa));
                }
            }

            // 5. Soft warm firelight spill onto stove wood, kettle underside, counter planks & left tray edge
            var spillA = Mathf.Lerp(0.05f, 0.16f, intensity);
            AddSmoothRect(vh, 36f, 272f, 46f, 20f, new Color(1.00f, 0.54f, 0.18f, spillA));
            AddSmoothRect(vh, 41f, 256f, 36f, 10f, new Color(1.00f, 0.64f, 0.26f, spillA * 0.72f)); // kettle lower belly glow
            AddSmoothRect(vh, 26f, 290f, 70f, 11f, new Color(1.00f, 0.56f, 0.20f, spillA * 0.85f)); // counter wood spill
            AddSmoothRect(vh, 88f, 278f, 16f, 16f, new Color(1.00f, 0.60f, 0.24f, spillA * 0.55f)); // wooden tray warm edge
        }

        private void DrawKettleAndTeaSteam(VertexHelper vh, float t)
        {
            // 1. Primary kettle lid steam plume (4 staggered curling 60fps wisps rising from y=236 up to y~192, visible on BOTH MainMenu and Service!)
            DrawSteamCluster(vh, KettleLidX, KettleLidY, wispCount: 4, segmentsPerWisp: 11, riseHeight: 44f, basePeriod: 3.1f, driftX: 4.5f, peakAlpha: 0.48f, t: t, seedOffset: 0.0f);

            // 2. Right kettle spout steam curl (curves up-right gently above the spout tip)
            DrawSteamCluster(vh, KettleRightSpoutX, KettleRightSpoutY, wispCount: 2, segmentsPerWisp: 8, riseHeight: 28f, basePeriod: 2.6f, driftX: 5.5f, peakAlpha: 0.36f, t: t, seedOffset: 1.7f);

            // 3. Left kettle spout delicate steam curl
            DrawSteamCluster(vh, KettleLeftSpoutX, KettleLeftSpoutY, wispCount: 2, segmentsPerWisp: 7, riseHeight: 24f, basePeriod: 2.9f, driftX: -4.2f, peakAlpha: 0.30f, t: t, seedOffset: 3.1f);

            // 4. Delicate warm vapor wisps rising from the counter gaiwan & teacup
            DrawSteamCluster(vh, GaiwanRimX, GaiwanRimY, wispCount: 2, segmentsPerWisp: 7, riseHeight: 22f, basePeriod: 3.4f, driftX: 2.6f, peakAlpha: 0.32f, t: t, seedOffset: 4.4f);
            DrawSteamCluster(vh, CupRimX, CupRimY, wispCount: 2, segmentsPerWisp: 6, riseHeight: 18f, basePeriod: 3.0f, driftX: 2.2f, peakAlpha: 0.26f, t: t, seedOffset: 5.8f);
        }

        private void DrawSteamCluster(
            VertexHelper vh,
            float originX,
            float originY,
            int wispCount,
            int segmentsPerWisp,
            float riseHeight,
            float basePeriod,
            float driftX,
            float peakAlpha,
            float t,
            float seedOffset)
        {
            for (var w = 0; w < wispCount; w++)
            {
                var period = basePeriod + w * 0.45f;
                var phaseOffset = (float)w / wispCount + seedOffset * 0.13f;
                var cycle = Mathf.Repeat(t / period + phaseOffset, 1f);
                var startX = originX + (w - (wispCount - 1) * 0.5f) * 2.1f;

                for (var seg = 0; seg < segmentsPerWisp; seg++)
                {
                    var u = Mathf.Repeat(cycle + seg * (1f / segmentsPerWisp), 1f);
                    var fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.18f));
                    var fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.46f));
                    var alpha = fadeIn * fadeOut * peakAlpha * (w % 2 == 0 ? 1.0f : 0.80f);
                    if (alpha < 0.025f) continue;

                    var py = originY - 0.6f - u * riseHeight;
                    var sway = Mathf.Sin(u * Mathf.PI * 2.3f + w * 1.7f + seedOffset + t * 0.92f) * (1.5f + u * 3.2f) + u * driftX;
                    var px = startX + sway;

                    var col = Color.Lerp(
                        new Color(0.99f, 0.95f, 0.87f, alpha),
                        new Color(0.84f, 0.93f, 0.96f, alpha * 0.82f),
                        u);

                    var pw = Mathf.Lerp(1.25f, 2.85f, Mathf.Sin(u * Mathf.PI));
                    var ph = Mathf.Lerp(1.25f, 2.75f, u);
                    AddSmoothRect(vh, px - pw * 0.5f, py - ph * 0.5f, pw, ph, col);
                }
            }
        }

        private void DrawLanternBreath(VertexHelper vh, float t)
        {
            // Warm organic candle breathing inside the hanging upper-left paper lantern (x=19..60, y=18..79)
            var breath = 0.5f + 0.5f * Mathf.Sin(t * 1.9f + Mathf.Sin(t * 0.7f) * 0.6f);
            var coreA = Mathf.Lerp(0.05f, 0.15f, breath);
            AddSmoothRect(vh, 23f, 23f, 33f, 52f, new Color(1.00f, 0.86f, 0.52f, coreA));
            AddSmoothRect(vh, 14f, 14f, 51f, 70f, new Color(1.00f, 0.74f, 0.36f, coreA * 0.36f));
        }

        private void DrawWarmDustMotes(VertexHelper vh, float t)
        {
            for (var i = 0; i < Motes.Length; i++)
            {
                var m = Motes[i];
                var px = m.baseX + Mathf.Sin(t * m.speed + m.phase) * m.ampX;
                var py = m.baseY + Mathf.Cos(t * (m.speed * 0.84f) + m.phase) * m.ampY;
                var a = 0.10f + 0.20f * (0.5f + 0.5f * Mathf.Sin(t * 1.45f + m.phase));
                var col = m.warm
                    ? new Color(0.98f, 0.86f, 0.60f, a)
                    : new Color(0.60f, 0.88f, 0.94f, a);
                AddSmoothRect(vh, px, py, 0.95f, 0.95f, col);
            }
        }

        private static void AddSmoothRect(VertexHelper vh, float x, float y, float width, float height, Color col)
        {
            if (width <= 0.01f || height <= 0.01f || col.a <= 0.005f) return;
            var cx0 = Mathf.Max(0f, x);
            var cy0 = Mathf.Max(0f, y);
            var cx1 = Mathf.Min(640f, x + width);
            var cy1 = Mathf.Min(360f, y + height);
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
