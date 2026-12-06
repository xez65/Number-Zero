using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Renders high-fluidity 60fps+ interior atmospheric motion on the 640x360 backroom canvas (strictly behind UI panels):
    /// silky continuously rising hot-tea steam wisps from Taki's ceramic teacup, warm cup glow, wall-sconce breathing,
    /// and gently drifting cool moonlight dust motes near the window bench.
    /// </summary>
    public sealed class BackroomInteriorAmbientGraphic : MaskableGraphic
    {
        private struct DustMoteSpec
        {
            public float baseX, baseY, ampX, ampY, speed, phase;
            public bool warm;
        }

        private static readonly DustMoteSpec[] Motes =
        {
            new DustMoteSpec { baseX = 516f, baseY = 204f, ampX = 5.5f, ampY = 4.2f, speed = 0.65f, phase = 0.4f, warm = false },
            new DustMoteSpec { baseX = 548f, baseY = 220f, ampX = 6.2f, ampY = 4.8f, speed = 0.55f, phase = 2.1f, warm = false },
            new DustMoteSpec { baseX = 582f, baseY = 202f, ampX = 4.5f, ampY = 4.0f, speed = 0.72f, phase = 4.0f, warm = false },
            new DustMoteSpec { baseX = 532f, baseY = 236f, ampX = 5.0f, ampY = 3.5f, speed = 0.60f, phase = 5.1f, warm = false },
            new DustMoteSpec { baseX = 338f, baseY = 176f, ampX = 4.2f, ampY = 5.0f, speed = 0.50f, phase = 1.3f, warm = true  },
            new DustMoteSpec { baseX = 368f, baseY = 148f, ampX = 3.8f, ampY = 4.2f, speed = 0.58f, phase = 3.4f, warm = true  },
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

            DrawTeaSteam(vh, phaseTime);
            DrawCozyRoomGlows(vh, phaseTime);
            if (!reducedMotion)
                DrawDustMotes(vh, phaseTime);

            LastVertexCount = vh.currentVertCount;
        }

        private void DrawTeaSteam(VertexHelper vh, float t)
        {
            // Subtle warm rim shimmer right above the hot tea surface (x=461..469, y=183)
            var cupGlow = 0.14f + 0.09f * (0.5f + 0.5f * Mathf.Sin(t * 2.2f));
            AddSmoothRect(vh, 461f, 182.8f, 8f, 1.1f, new Color(0.98f, 0.88f, 0.68f, cupGlow));

            // 4 staggered continuously rising sinuous steam wisps curling gracefully from Taki's teacup rim (465, 183)
            const int wispCount = 4;
            const int segmentsPerWisp = 10;
            const float riseHeight = 29f;
            for (var w = 0; w < wispCount; w++)
            {
                var period = 3.0f + w * 0.48f;
                var phaseOffset = w * 0.25f;
                var cycle = Mathf.Repeat(t / period + phaseOffset, 1f);
                var originX = FormalBackroomAmbientLoop.TeacupRimX + (w - 1.5f) * 1.8f;

                for (var seg = 0; seg < segmentsPerWisp; seg++)
                {
                    var u = Mathf.Repeat(cycle + seg * (1f / segmentsPerWisp), 1f);
                    // Smooth cubic envelope: soft birth at teacup rim, gentle fade near top
                    var fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.20f));
                    var fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.45f));
                    var peak = (w == 1 || w == 2) ? 0.44f : 0.34f;
                    var alpha = fadeIn * fadeOut * peak;
                    if (alpha < 0.025f) continue;

                    var py = FormalBackroomAmbientLoop.TeacupRimY - 0.8f - u * riseHeight;
                    var sway = Mathf.Sin(u * Mathf.PI * 2.2f + w * 1.65f + t * 0.95f) * (1.5f + u * 3.0f) - u * 2.6f;
                    var px = originX + sway;

                    var col = Color.Lerp(
                        new Color(0.99f, 0.95f, 0.87f, alpha),
                        new Color(0.84f, 0.94f, 0.97f, alpha * 0.86f),
                        u);

                    var pw = Mathf.Lerp(1.05f, 2.25f, Mathf.Sin(u * Mathf.PI));
                    var ph = Mathf.Lerp(1.10f, 2.35f, u);
                    AddSmoothRect(vh, px - pw * 0.5f, py - ph * 0.5f, pw, ph, col);
                }
            }
        }

        private void DrawCozyRoomGlows(VertexHelper vh, float t)
        {
            var breath = 0.5f + 0.5f * Mathf.Sin(t * 1.45f);
            var sconceA = Mathf.Lerp(0.06f, 0.16f, breath);
            AddSmoothRect(vh, 621f, 99f, 5f, 14f, new Color(0.98f, 0.78f, 0.46f, sconceA));
            AddSmoothRect(vh, 619f, 97f, 9f, 18f, new Color(0.96f, 0.68f, 0.36f, sconceA * 0.35f));

            var boxBreath = 0.5f + 0.5f * Mathf.Sin(t * 1.85f + 1.2f);
            AddSmoothRect(vh, 384f, 32f, 17f, 6f, new Color(0.98f, 0.76f, 0.44f, Mathf.Lerp(0.05f, 0.14f, boxBreath)));
        }

        private void DrawDustMotes(VertexHelper vh, float t)
        {
            for (var i = 0; i < Motes.Length; i++)
            {
                var m = Motes[i];
                var px = m.baseX + Mathf.Sin(t * m.speed + m.phase) * m.ampX;
                var py = m.baseY + Mathf.Cos(t * (m.speed * 0.82f) + m.phase) * m.ampY;
                var a = 0.10f + 0.20f * (0.5f + 0.5f * Mathf.Sin(t * 1.55f + m.phase));
                var col = m.warm
                    ? new Color(0.96f, 0.84f, 0.62f, a)
                    : new Color(0.56f, 0.90f, 0.94f, a);
                AddSmoothRect(vh, px, py, 0.9f, 0.9f, col);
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
