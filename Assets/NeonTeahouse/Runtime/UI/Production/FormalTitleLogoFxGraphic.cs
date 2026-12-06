using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Procedural 1-logical-pixel animated FX overlay for the Main Menu dual-theme title logo
    /// ("代号零  长安茶忆录"): cyberpunk cyan sweep + local RGB micro-glitch slices &amp; data motes
    /// on "代号零", Tang gilded sweep + rising warm tea-aroma embers &amp; pixel hairline divider on "长安茶忆录".
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FormalTitleLogoFxGraphic : MaskableGraphic
    {
        private float phaseTime;
        private bool reducedMotion;
        private int lastVertexCount;

        public int LastVertexCount => lastVertexCount;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetPhase(float time, bool reduced, bool force)
        {
            if (!force && Mathf.Approximately(phaseTime, time) && reducedMotion == reduced)
                return;
            phaseTime = time;
            reducedMotion = reduced;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width < 40f || r.height < 40f)
            {
                lastVertexCount = 0;
                return;
            }

            // Coordinate helper: top-left (lx, ly) inside TitleArtRoot (pos=(50,78), w=296, h=146)
            // CodenameZero spans lx=[8..131], ly=[8..53]
            // ChanganTea spans lx=[8..225], ly=[58..105]
            // Hairline divider sits at ly=111 (lx=[8..227]), Tagline sits at ly=[117..137] (lx=[8..232])

            var t = reducedMotion ? 0.85f : phaseTime;
            var cyberCyan = new Color32(77, 240, 232, 255);
            var cyberIce = new Color32(236, 255, 255, 255);
            var cyberMagenta = new Color32(242, 62, 118, 255);
            var tangGold = new Color32(246, 206, 116, 255);
            var tangAmber = new Color32(230, 168, 86, 255);
            var bronze = new Color32(154, 119, 82, 255);
            var jade = new Color32(99, 199, 193, 255);

            // 1. Subtle stepped dark obsidian pixel strip solely behind the tagline so 12px text pops cleanly over wood/rain
            AddTopLeftRect(vh, r, 6f, 116f, 224f, 22f, new Color32(18, 15, 22, 185));
            AddTopLeftRect(vh, r, 8f, 115f, 220f, 1f, new Color32(18, 15, 22, 115));
            AddTopLeftRect(vh, r, 8f, 138f, 220f, 1f, new Color32(18, 15, 22, 115));

            // 2. Pixel Hairline Divider between "长安茶忆录" and tagline: Amber diamond -> Bronze -> Celadon Jade pinpoint
            var divY = 111f;
            AddTopLeftRect(vh, r, 8f, divY, 3f, 3f, tangAmber);
            AddTopLeftRect(vh, r, 9f, divY - 1f, 1f, 5f, tangGold);
            AddTopLeftRect(vh, r, 15f, divY + 1f, 206f, 1f, new Color(bronze.r / 255f, bronze.g / 255f, bronze.b / 255f, 0.72f));
            AddTopLeftRect(vh, r, 224f, divY, 3f, 3f, jade);
            if (!reducedMotion)
            {
                var pulseT = Mathf.Repeat(t * 0.28f, 1f);
                var px = Mathf.Round(15f + pulseT * 194f);
                var pColor = Color.Lerp(tangGold, jade, pulseT);
                pColor.a = Mathf.Sin(pulseT * Mathf.PI) * 0.90f;
                AddTopLeftRect(vh, r, px, divY + 1f, 12f, 1f, pColor);
            }

            // 3. "代号零" Cyberpunk optical beam sweep (every 3.6s, crisp 0.62s angled pixel glint)
            if (!reducedMotion)
            {
                var cyc = Mathf.Repeat(t, 3.6f);
                if (cyc < 0.62f)
                {
                    var u = cyc / 0.62f;
                    var alpha = Mathf.Sin(u * Mathf.PI);
                    var sx = Mathf.Round(10f + u * 116f);
                    for (var step = 0; step < 5; step++)
                    {
                        var y0 = 12f + step * 7f;
                        var x0 = sx - step * 2f;
                        if (x0 < 8f || x0 > 126f) continue;
                        AddTopLeftRect(vh, r, x0, y0, 3f, 5f, new Color(cyberCyan.r / 255f, cyberCyan.g / 255f, cyberCyan.b / 255f, 0.42f * alpha));
                        AddTopLeftRect(vh, r, x0 + 1f, y0 + 1f, 1f, 3f, new Color(cyberIce.r / 255f, cyberIce.g / 255f, cyberIce.b / 255f, 0.72f * alpha));
                    }
                }

                // Restrained local cyberpunk RGB glitch micro-slices around "代号零" (~0.19s beat every 3.6s)
                if (cyc > 2.85f && cyc < 3.04f)
                {
                    var gt = (cyc - 2.85f) / 0.19f;
                    var ga = Mathf.Sin(gt * Mathf.PI);
                    var jx = Mathf.Round(Mathf.Sin(t * 95f) * 3f);
                    AddTopLeftRect(vh, r, 12f + jx, 21f, 34f, 1f, new Color(cyberMagenta.r / 255f, cyberMagenta.g / 255f, cyberMagenta.b / 255f, 0.85f * ga));
                    AddTopLeftRect(vh, r, 60f - jx, 32f, 44f, 1f, new Color(cyberCyan.r / 255f, cyberCyan.g / 255f, cyberCyan.b / 255f, 0.85f * ga));
                    AddTopLeftRect(vh, r, 32f + jx, 42f, 26f, 1f, new Color(cyberMagenta.r / 255f, cyberMagenta.g / 255f, cyberMagenta.b / 255f, 0.70f * ga));
                }
            }

            // 4. "代号零" orbiting cyber pixel data motes (subtle 1x1 and 2x1 cyan/magenta sparks)
            for (var i = 0; i < 6; i++)
            {
                var seed = i * 1.37f;
                var speed = 0.55f + (i % 3) * 0.22f;
                var bx = 4f + i * 23f;
                var by = 10f + ((i * 13) % 34);
                var dx = reducedMotion ? 0f : Mathf.Round(Mathf.Cos(t * speed + seed) * 3f);
                var dy = reducedMotion ? 0f : Mathf.Round(Mathf.Sin(t * (speed * 1.3f) + seed) * 2f);
                var blink = reducedMotion ? 0.55f : 0.30f + 0.65f * Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(t * (2.2f + i * 0.4f) + seed));
                var moteColor = (i == 1 || i == 4)
                    ? new Color(cyberMagenta.r / 255f, cyberMagenta.g / 255f, cyberMagenta.b / 255f, 0.72f * blink)
                    : new Color(cyberCyan.r / 255f, cyberCyan.g / 255f, cyberCyan.b / 255f, 0.78f * blink);
                AddTopLeftRect(vh, r, bx + dx, by + dy, (i % 2 == 0) ? 2f : 1f, 1f, moteColor);
            }

            // 5. "长安茶忆录" warm gilded light sweep (every 4.2s, phase-offset from "代号零")
            if (!reducedMotion)
            {
                var tangCyc = Mathf.Repeat(t + 1.8f, 4.2f);
                if (tangCyc < 0.78f)
                {
                    var u = tangCyc / 0.78f;
                    var alpha = Mathf.Sin(u * Mathf.PI);
                    var gx = Mathf.Round(12f + u * 206f);
                    for (var step = 0; step < 5; step++)
                    {
                        var y0 = 62f + step * 8f;
                        var x0 = gx - step * 2f;
                        if (x0 < 10f || x0 > 220f) continue;
                        AddTopLeftRect(vh, r, x0, y0, 4f, 6f, new Color(tangGold.r / 255f, tangGold.g / 255f, tangGold.b / 255f, 0.36f * alpha));
                        AddTopLeftRect(vh, r, x0 + 1f, y0 + 1f, 1f, 4f, new Color(1f, 0.97f, 0.88f, 0.74f * alpha));
                    }
                }
            }

            // 6. "长安茶忆录" rising warm tea-aroma / lantern-ember pixel dust motes
            for (var i = 0; i < 8; i++)
            {
                var seed = i * 0.91f;
                var period = 3.2f + (i % 4) * 0.75f;
                var p = reducedMotion ? (0.25f + (i % 4) * 0.16f) : Mathf.Repeat(t / period + seed, 1f);
                var ex = Mathf.Round(10f + i * 28f + Mathf.Sin(p * 6.28f + seed) * 3f);
                var ey = Mathf.Round(104f - p * 46f);
                var fade = Mathf.Sin(p * Mathf.PI);
                var c = (i % 3 == 0)
                    ? new Color(1f, 0.96f, 0.86f, 0.65f * fade)
                    : new Color(tangAmber.r / 255f, tangAmber.g / 255f, tangAmber.b / 255f, 0.72f * fade);
                AddTopLeftRect(vh, r, ex, ey, 1f, 1f, c);
            }

            lastVertexCount = vh.currentVertCount;
        }

        private static void AddTopLeftRect(VertexHelper vh, Rect r, float lx, float ly, float w, float h, Color tint)
        {
            if (w <= 0f || h <= 0f || tint.a <= 0.002f) return;
            var left = r.xMin + lx;
            var top = r.yMax - ly;
            var right = left + w;
            var bottom = top - h;
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
            vh.AddVert(new Vector3(left, top), tint, Vector2.up);
            vh.AddVert(new Vector3(right, top), tint, Vector2.one);
            vh.AddVert(new Vector3(right, bottom), tint, Vector2.right);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx + 2, idx + 3, idx);
        }
    }
}
