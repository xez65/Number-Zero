using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    public enum QujiangAmbientMode
    {
        None = 0,
        CoolingFire = 1,
        CoolingAftermath = 2,
        CoolingCorridor = 3,
        EvacuationRain = 4,
    }

    /// <summary>
    /// Seamless 60fps pixel-proportioned ambient overlay for the five Qujiang underground cooling-layer
    /// and evacuation/rain narrative backgrounds on the 640x360 logical canvas.
    /// Renders purely decorative non-raycast quads behind portraits and dialogue UI, and respects ReducedMotion.
    /// </summary>
    public sealed class QujiangCoolingAmbientGraphic : MaskableGraphic
    {
        private struct EmberSpec
        {
            public float originX, originY, riseHeight, driftX, speed, phase, size;
        }

        private struct MistBandSpec
        {
            public float minX, maxX, y, width, height, speed, phase, alpha;
        }

        private struct RainSpec
        {
            public float baseX, speed, length, phase, alpha;
            public bool nearLayer;
        }

        // Exact coordinates measured on the 640x360 Qujiang pixel backgrounds (top-left origin):
        // - Fire doorway opening: x=502..546, y=172..294
        // - Far Qujiang bridge & pagoda overlook: x=260..396, y=184..252
        // - Ceiling beam fluorescent strips: centered x=316, y=106 / 147 / 172 / 186
        // - Right vertical coolant pipe sight-glasses: x=606..613, y=126 / 171 / 233
        private static readonly EmberSpec[] FireEmbers = BuildFireEmbers();
        private static readonly MistBandSpec[] CorridorMist =
        {
            new MistBandSpec { minX = 258f, maxX = 398f, y = 216f, width = 76f, height = 13f, speed = 6.2f,  phase = 0.12f, alpha = 0.11f },
            new MistBandSpec { minX = 258f, maxX = 398f, y = 230f, width = 92f, height = 15f, speed = -4.8f, phase = 0.56f, alpha = 0.12f },
            new MistBandSpec { minX = 258f, maxX = 398f, y = 202f, width = 64f, height = 11f, speed = 4.4f,  phase = 0.81f, alpha = 0.08f },
        };
        private static readonly RainSpec[] NightRain = BuildNightRain();

        private QujiangAmbientMode mode = QujiangAmbientMode.None;
        private float phaseTime;
        private bool reducedMotion;

        public QujiangAmbientMode Mode => mode;
        public int LastVertexCount { get; private set; }

        private static EmberSpec[] BuildFireEmbers()
        {
            const int count = 22;
            var list = new EmberSpec[count];
            for (var i = 0; i < count; i++)
            {
                var frac = Mathf.Repeat(i * 0.61803399f + 0.11f, 1f);
                var fromDoor = i < 15;
                list[i] = new EmberSpec
                {
                    originX = fromDoor ? (504f + frac * 40f) : (420f + frac * 170f),
                    originY = fromDoor ? (264f + (i % 4) * 7f) : (270f + (i % 5) * 8f),
                    riseHeight = fromDoor ? (88f + (i % 5) * 24f) : (105f + (i % 4) * 28f),
                    driftX = fromDoor ? (-22f - (i % 5) * 14f) : (-16f - (i % 4) * 10f),
                    speed = 0.24f + (i % 5) * 0.065f,
                    phase = Mathf.Repeat(i * 0.317f + 0.09f, 1f),
                    size = (i % 4 == 0) ? 1.8f : 1.15f,
                };
            }
            return list;
        }

        private static RainSpec[] BuildNightRain()
        {
            const int count = 48;
            var drops = new RainSpec[count];
            for (var i = 0; i < count; i++)
            {
                var frac = Mathf.Repeat(i * 0.61803399f + 0.05f, 1f);
                var near = (i % 3) != 0;
                drops[i] = new RainSpec
                {
                    baseX = frac * 640f,
                    speed = near ? (158f + (i % 5) * 18f) : (104f + (i % 4) * 14f),
                    length = near ? (10.5f + (i % 4) * 2.2f) : (6.5f + (i % 3) * 1.6f),
                    phase = Mathf.Repeat(i * 0.419f + 0.17f, 1f),
                    alpha = near ? (0.26f + (i % 4) * 0.05f) : (0.14f + (i % 3) * 0.04f),
                    nearLayer = near,
                };
            }
            return drops;
        }

        public void SetState(QujiangAmbientMode nextMode, float seconds, bool reduced, bool force)
        {
            if (!force && nextMode == mode && (nextMode == QujiangAmbientMode.None || (reduced && reducedMotion && Mathf.Approximately(phaseTime, seconds))))
                return;
            mode = nextMode;
            phaseTime = seconds;
            reducedMotion = reduced;
            if (nextMode == QujiangAmbientMode.None)
                LastVertexCount = 0;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            switch (mode)
            {
                case QujiangAmbientMode.CoolingFire:
                    DrawCoolingFire(vh, phaseTime);
                    break;
                case QujiangAmbientMode.CoolingAftermath:
                    DrawCoolingAftermath(vh, phaseTime);
                    break;
                case QujiangAmbientMode.CoolingCorridor:
                    DrawCoolingCorridor(vh, phaseTime);
                    break;
                case QujiangAmbientMode.EvacuationRain:
                    DrawEvacuationRain(vh, phaseTime);
                    break;
                default:
                    break;
            }
            LastVertexCount = vh.currentVertCount;
        }

        private void DrawCoolingFire(VertexHelper vh, float t)
        {
            var flickerA = 0.5f + 0.5f * Mathf.Sin(t * 7.8f + Mathf.Sin(t * 3.1f) * 1.4f);
            var flickerB = 0.5f + 0.5f * Mathf.Sin(t * 12.6f + 1.4f);
            var flickerC = 0.5f + 0.5f * Mathf.Sin(t * 4.3f + 0.6f);
            var intensity = Mathf.Clamp01(0.45f + 0.34f * flickerA + 0.14f * flickerB + 0.07f * flickerC);

            // 1. Right doorway fire core & pulsing heat glow (x=503..544, y=176..292)
            AddSmoothRect(vh, 503f, 176f, 41f, 114f,
                new Color(1.00f, 0.36f, 0.10f, Mathf.Lerp(0.11f, 0.26f, intensity)));
            AddSmoothRect(vh, 507f, 212f, 33f, 76f,
                new Color(1.00f, 0.60f, 0.16f, Mathf.Lerp(0.16f, 0.34f, intensity)));

            // 2. Dancing flame tongues licking upward inside the doorway
            for (var i = 0; i < 6; i++)
            {
                var wave = 0.5f + 0.5f * Mathf.Sin(t * (6.4f + i * 1.55f) + i * 1.37f);
                var fx = 508f + i * 6.2f + Mathf.Sin(t * 5.2f + i * 1.1f) * 1.6f;
                var fh = Mathf.Lerp(26f, 64f, wave);
                var fw = Mathf.Lerp(5.5f, 9.5f, 1f - wave * 0.35f);
                var fy = 289f - fh;
                AddSmoothRect(vh, fx - fw * 0.5f, fy, fw, fh,
                    new Color(1.00f, 0.72f, 0.24f, Mathf.Lerp(0.15f, 0.36f, wave)));
                AddSmoothRect(vh, fx - fw * 0.28f, fy + fh * 0.35f, fw * 0.56f, fh * 0.55f,
                    new Color(1.00f, 0.92f, 0.58f, Mathf.Lerp(0.14f, 0.34f, wave)));
            }

            // 3. Warm orange firelight reflection spilling across the wet tiled floor
            var spillA = Mathf.Lerp(0.06f, 0.17f, intensity);
            AddSmoothRect(vh, 454f, 286f, 112f, 22f, new Color(1.00f, 0.48f, 0.14f, spillA));
            AddSmoothRect(vh, 424f, 304f, 142f, 24f, new Color(0.96f, 0.40f, 0.12f, spillA * 0.65f));
            AddSmoothRect(vh, 488f, 166f, 66f, 134f, new Color(1.00f, 0.44f, 0.12f, spillA * 0.48f));

            // 4. Overhead ceiling strip light subtle emergency voltage flicker
            DrawCeilingStrips(vh, t, warmAlert: true);

            // 5. Distant Qujiang night mist over the far open overlook
            DrawCorridorMist(vh, t, 0.85f);

            // 6. Rising drifting fire embers & swirling heat smoke
            if (!reducedMotion)
            {
                for (var i = 0; i < FireEmbers.Length; i++)
                {
                    var e = FireEmbers[i];
                    var u = Mathf.Repeat(t * e.speed + e.phase, 1f);
                    var sway = Mathf.Sin(u * Mathf.PI * 3f + i * 1.4f) * 4.5f;
                    var ex = e.originX + e.driftX * u + sway;
                    var ey = e.originY - e.riseHeight * u;
                    var fade = Mathf.Sin(u * Mathf.PI);
                    var col = (i % 3 == 0)
                        ? new Color(1.00f, 0.90f, 0.52f, fade * 0.78f)
                        : new Color(1.00f, 0.56f, 0.18f, fade * 0.68f);
                    AddSmoothRect(vh, ex, ey, e.size, e.size, col);
                }

                // Rising translucent heat smoke puffs above the doorway
                DrawSmokePlume(vh, 520f, 208f, 4, 9, 86f, 3.8f, -18f, new Color(0.32f, 0.24f, 0.20f, 1f), 0.22f, t, 0.0f);
            }
        }

        private void DrawCoolingAftermath(VertexHelper vh, float t)
        {
            // 1. Slow curling cold grey smoke rising from the burnt fallen door & rubble
            DrawSmokePlume(vh, 468f, 276f, 4, 10, 96f, 4.6f, -12f, new Color(0.54f, 0.62f, 0.68f, 1f), 0.24f, t, 0.4f);
            DrawSmokePlume(vh, 514f, 280f, 3, 9, 82f, 5.2f, -8f, new Color(0.46f, 0.54f, 0.60f, 1f), 0.18f, t, 2.3f);

            // 2. Faint dying orange embers glowing sporadically in the doorway rubble
            for (var i = 0; i < 6; i++)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * (2.2f + i * 0.65f) + i * 1.9f);
                var ex = 488f + i * 9.5f;
                var ey = 286f + (i % 3) * 4.5f;
                AddSmoothRect(vh, ex, ey, 2.4f, 1.4f, new Color(0.95f, 0.36f, 0.12f, Mathf.Lerp(0.08f, 0.42f, pulse)));
            }

            // 3. Dim cool overhead strips + drifting distant night mist
            DrawCeilingStrips(vh, t, warmAlert: false);
            DrawCorridorMist(vh, t, 1.0f);
        }

        private void DrawCoolingCorridor(VertexHelper vh, float t)
        {
            // 1. Pulsing cyan coolant level glow inside the right pipe sight-glasses (x=606..613)
            var sightY = new[] { 125f, 169f, 232f };
            for (var i = 0; i < sightY.Length; i++)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.1f + i * 1.15f);
                var a = Mathf.Lerp(0.16f, 0.42f, pulse);
                AddSmoothRect(vh, 606f, sightY[i], 7f, 15f, new Color(0.42f, 0.88f, 0.90f, a));
                AddSmoothRect(vh, 603f, sightY[i] - 2f, 13f, 19f, new Color(0.32f, 0.78f, 0.84f, a * 0.36f));
            }

            // 2. Soft pressurized cold vapor venting gently near the overhead pipes
            DrawSmokePlume(vh, 252f, 84f, 2, 7, 36f, 4.4f, 14f, new Color(0.66f, 0.86f, 0.92f, 1f), 0.16f, t, 0.7f);
            DrawSmokePlume(vh, 520f, 118f, 2, 7, 32f, 4.8f, -12f, new Color(0.66f, 0.86f, 0.92f, 1f), 0.14f, t, 2.9f);

            // 3. Steady cool overhead strip shimmer + distant Qujiang bridge mist
            DrawCeilingStrips(vh, t, warmAlert: false);
            DrawCorridorMist(vh, t, 1.0f);
        }

        private void DrawEvacuationRain(VertexHelper vh, float t)
        {
            // 1. Slanted fine cold night rain across the upper/mid Qujiang sky & canal
            const float travelH = 290f;
            const float slantSlope = -0.18f;
            for (var i = 0; i < NightRain.Length; i++)
            {
                var d = NightRain[i];
                var u = Mathf.Repeat((t * d.speed) / travelH + d.phase, 1f);
                var headY = -12f + u * travelH;
                var headX = Mathf.Repeat(d.baseX + headY * slantSlope, 640f);
                var edgeFade = Mathf.Clamp01(Mathf.Min((headY + 8f) / 18f, (travelH - headY) / 36f));
                var alpha = d.alpha * edgeFade;
                if (alpha < 0.03f) continue;

                var steps = d.nearLayer ? 4 : 3;
                var segLen = d.length / steps;
                var width = d.nearLayer ? 0.72f : 0.54f;
                for (var s = 0; s < steps; s++)
                {
                    var frac = 1f - (float)s / steps;
                    var sy = headY - s * segLen;
                    var sx = headX - s * segLen * slantSlope;
                    var col = d.nearLayer
                        ? new Color(0.70f, 0.88f, 0.96f, alpha * (0.35f + 0.65f * frac))
                        : new Color(0.54f, 0.76f, 0.88f, alpha * (0.35f + 0.65f * frac));
                    AddSmoothRect(vh, sx, sy, width, segLen + 0.35f, col);
                }
            }

            // 2. Drifting cold river mist across the mid horizon (y=120..210)
            for (var i = 0; i < 4; i++)
            {
                var w = 180f + i * 32f;
                var span = 640f + w;
                var spd = 7.5f + i * 2.4f;
                var x = Mathf.Repeat(t * spd + i * 0.27f * span, span) - w;
                var y = 132f + i * 20f + Mathf.Sin(t * 0.55f + i * 1.4f) * 2.5f;
                var a = (0.07f + (i % 2) * 0.03f) * (0.8f + 0.2f * Mathf.Sin(t * 0.7f + i));
                AddSmoothRect(vh, x, y, w, 16f, new Color(0.50f, 0.74f, 0.84f, a));
                AddSmoothRect(vh, x + w * 0.2f, y + 3f, w * 0.6f, 10f, new Color(0.64f, 0.84f, 0.92f, a * 0.65f));
            }

            // 3. Soft shimmering warm reflection ripples on wet floor / canal water
            for (var i = 0; i < 5; i++)
            {
                var rx = 110f + i * 104f + Mathf.Sin(t * (1.8f + i * 0.35f) + i) * 3.5f;
                var ry = 264f + (i % 3) * 14f;
                var rw = 26f + Mathf.Sin(t * 2.4f + i * 1.7f) * 6f;
                var ra = 0.08f + 0.06f * (0.5f + 0.5f * Mathf.Sin(t * 3.1f + i * 2.1f));
                AddSmoothRect(vh, rx, ry, rw, 2.0f, new Color(0.96f, 0.72f, 0.38f, ra));
            }
        }

        private void DrawCeilingStrips(VertexHelper vh, float t, bool warmAlert)
        {
            var strips = new[]
            {
                new Vector4(288f, 107f, 58f, 8f),
                new Vector4(295f, 148f, 44f, 5f),
                new Vector4(301f, 173f, 32f, 4f),
            };
            for (var i = 0; i < strips.Length; i++)
            {
                var s = strips[i];
                var hum = 0.5f + 0.5f * Mathf.Sin(t * (warmAlert ? 13.5f : 3.2f) + i * 2.1f);
                var dip = warmAlert && Mathf.Sin(t * 23.0f + i * 4.7f) > 0.86f ? 0.35f : 1.0f;
                var a = Mathf.Lerp(0.08f, warmAlert ? 0.24f : 0.16f, hum) * dip;
                var col = warmAlert
                    ? new Color(1.00f, 0.82f, 0.46f, a)
                    : new Color(0.68f, 0.94f, 0.96f, a);
                AddSmoothRect(vh, s.x, s.y, s.z, s.w, col);
                AddSmoothRect(vh, s.x - 4f, s.y - 2f, s.z + 8f, s.w + 4f, new Color(col.r, col.g, col.b, a * 0.40f));
            }
        }

        private void DrawCorridorMist(VertexHelper vh, float t, float alphaScale)
        {
            for (var i = 0; i < CorridorMist.Length; i++)
            {
                var m = CorridorMist[i];
                var aperture = m.maxX - m.minX;
                var span = aperture + m.width;
                var rawX = m.speed >= 0f
                    ? m.minX + Mathf.Repeat(t * m.speed + m.phase * span, span) - m.width
                    : m.maxX - Mathf.Repeat(t * (-m.speed) + m.phase * span, span);
                var x0 = Mathf.Max(m.minX, rawX);
                var x1 = Mathf.Min(m.maxX, rawX + m.width);
                if (x1 <= x0 + 1f) continue;

                var y = m.y + Mathf.Sin(t * 0.6f + i * 1.7f) * 1.8f;
                var a = m.alpha * alphaScale * (0.78f + 0.22f * Mathf.Sin(t * 0.85f + i * 2.0f));
                AddSmoothRect(vh, x0, y, x1 - x0, m.height, new Color(0.46f, 0.72f, 0.82f, a * 0.55f));
                AddSmoothRect(vh, x0 + (x1 - x0) * 0.18f, y + m.height * 0.22f, (x1 - x0) * 0.64f, m.height * 0.56f,
                    new Color(0.64f, 0.86f, 0.92f, a * 0.45f));
            }
        }

        private void DrawSmokePlume(
            VertexHelper vh,
            float originX,
            float originY,
            int wispCount,
            int segmentsPerWisp,
            float riseHeight,
            float basePeriod,
            float driftX,
            Color tint,
            float peakAlpha,
            float t,
            float seedOffset)
        {
            for (var w = 0; w < wispCount; w++)
            {
                var phase = (float)w / wispCount + seedOffset * 0.19f;
                var period = basePeriod + w * 0.45f;
                var baseCycle = Mathf.Repeat(t / period + phase, 1f);

                for (var s = 0; s < segmentsPerWisp; s++)
                {
                    var u = Mathf.Repeat(baseCycle + (float)s / segmentsPerWisp, 1f);
                    var fadeIn = Mathf.Clamp01(u / 0.20f);
                    var fadeOut = Mathf.Clamp01((1f - u) / 0.35f);
                    var a = peakAlpha * fadeIn * fadeOut;
                    if (a < 0.015f) continue;

                    var curl = Mathf.Sin(u * Mathf.PI * 2.5f + w * 1.9f + t * 0.7f) * (3.2f + u * 6.5f);
                    var cx = originX + driftX * u + curl;
                    var cy = originY - riseHeight * u;
                    var sz = Mathf.Lerp(5.5f, 16.5f, u);
                    AddSmoothRect(vh, cx - sz * 0.5f, cy - sz * 0.5f, sz, sz * 0.72f,
                        new Color(tint.r, tint.g, tint.b, a));
                }
            }
        }

        private void AddSmoothRect(VertexHelper vh, float x, float y, float w, float h, Color col)
        {
            if (w <= 0.05f || h <= 0.05f || col.a <= 0.005f) return;
            var rect = rectTransform.rect;
            var left = rect.xMin + x;
            var right = left + w;
            var top = rect.yMax - y;
            var bottom = top - h;

            if (right <= rect.xMin || left >= rect.xMax || top <= rect.yMin || bottom >= rect.yMax)
                return;

            left = Mathf.Max(left, rect.xMin);
            right = Mathf.Min(right, rect.xMax);
            top = Mathf.Min(top, rect.yMax);
            bottom = Mathf.Max(bottom, rect.yMin);

            var c32 = (Color32)(col * color);
            var start = vh.currentVertCount;
            vh.AddVert(new Vector3(left, bottom, 0f), c32, Vector2.zero);
            vh.AddVert(new Vector3(left, top, 0f), c32, Vector2.up);
            vh.AddVert(new Vector3(right, top, 0f), c32, Vector2.one);
            vh.AddVert(new Vector3(right, bottom, 0f), c32, Vector2.right);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
