using NeonTeahouse.Tea;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Overlay graphic drawn on top of the teacup (unlit UI shader) for the 70% golden target
    /// marker line, parabolic pouring water stream, and golden aroma sparkle wisps.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class GongfuTeaOverlayGraphic : MaskableGraphic
    {
        private bool showGoldenLine;
        private bool pouring;
        private float fillLevel;
        private float goldenGlow;
        private float timeSec;

        private static readonly Color32 GoldLine = new Color32(230, 168, 86, 220);
        private static readonly Color32 WaterArc = new Color32(188, 232, 244, 215);
        private static readonly Color32 AromaSpark = new Color32(255, 220, 126, 215);

        public void SetOverlayState(bool showLine, bool isPouring, float fill01, float goldGlow01, float t)
        {
            showGoldenLine = showLine;
            pouring = isPouring;
            fillLevel = Mathf.Clamp01(fill01);
            goldenGlow = Mathf.Clamp01(goldGlow01);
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
            if (r.width <= 1f || r.height <= 1f) return;
            var reduced = GuiMotionPreferences.ReducedMotion;
            var t = reduced ? 0.6f : timeSec;

            // 70% golden line dashed indicator ("七分满黄金线")
            if (showGoldenLine)
            {
                var gy = Mathf.Round(Mathf.Lerp(r.yMin + 2f, r.yMax - 2f, 0.70f));
                for (var x = r.xMin + 4f; x < r.xMax - 6f; x += 6f)
                {
                    var c = GoldLine;
                    if (Mathf.Abs(fillLevel - 0.70f) < 0.08f)
                        c = new Color32(255, 228, 122, 255);
                    AddQuad(vh, Mathf.Round(x), gy, Mathf.Round(Mathf.Min(r.xMax - 4f, x + 3f)), gy + 1f, c);
                }
            }

            // Parabolic pixel water pouring stream
            if (pouring)
            {
                var startX = r.xMax + 10f;
                var startY = r.yMax + 14f;
                var endX = r.center.x + 1f;
                var endY = Mathf.Lerp(r.yMin + 2f, r.yMax - 2f, Mathf.Max(0.15f, fillLevel));
                const int steps = 12;
                for (var i = 0; i < steps; i++)
                {
                    var u = (i + (reduced ? 0f : Mathf.Repeat(t * 7f, 1f) * 0.5f)) / steps;
                    u = Mathf.Clamp01(u);
                    var px = Mathf.Round(Mathf.Lerp(startX, endX, u));
                    var py = Mathf.Round(Mathf.Lerp(startY, endY, u * u));
                    var w = (i % 3 == 0) ? 2f : 1f;
                    AddQuad(vh, px, py, px + w, py + 2f, WaterArc);
                }
                // Splash droplets near meniscus
                for (var d = 0; d < 4; d++)
                {
                    var phase = Mathf.Repeat(t * 5.2f + d * 0.25f, 1f);
                    var dx = Mathf.Round(endX + (d - 1.5f) * 5f * phase);
                    var dy = Mathf.Round(endY + Mathf.Sin(phase * Mathf.PI) * 5f);
                    AddQuad(vh, dx, dy, dx + 1f, dy + 1f, WaterArc);
                }
            }

            // Golden aroma sparkle wisps rising during optimal steep window
            if (goldenGlow > 0.1f)
            {
                var count = reduced ? 3 : 6;
                for (var i = 0; i < count; i++)
                {
                    var cycle = Mathf.Repeat(t * (0.45f + i * 0.08f) + i * 0.37f, 1f);
                    var sx = Mathf.Round(r.center.x + Mathf.Sin(t * 3.0f + i * 1.9f) * 10f + (i - count * 0.5f) * 2.5f);
                    var sy = Mathf.Round(r.yMax - 2f + cycle * 16f);
                    var c = AromaSpark;
                    c.a = (byte)Mathf.RoundToInt((1f - cycle) * 220f * goldenGlow);
                    AddQuad(vh, sx, sy, sx + 2f, sy + 2f, c);
                }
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
