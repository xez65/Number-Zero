using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Procedural pixel embers, 3-layer looping hearth flames, pulsing charcoal bed,
    /// copper kettle steam plumes, lantern inner flame flicker, floating dust motes,
    /// and bellows wind streaks rendered over the opening interactive ritual (640x360).
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class OpeningRitualSparksGraphic : MaskableGraphic
    {
        private float timeSec;
        private float lanternLit01;
        private float hearthGlow01;
        private float windPulse01;
        private Vector2 lanternPos = new Vector2(40f, -48f);
        private Vector2 hearthPos = new Vector2(60f, -283f);
        private Vector2 kettleLidPos = new Vector2(59f, -236f);
        private Vector2 kettleSpoutPos = new Vector2(85f, -244f);

        private static readonly Color32 SparkHot = new Color32(255, 224, 128, 255);
        private static readonly Color32 SparkEmber = new Color32(246, 128, 52, 230);
        private static readonly Color32 FlameCrimson = new Color32(216, 62, 34, 210);
        private static readonly Color32 FlameTangerine = new Color32(252, 146, 46, 235);
        private static readonly Color32 FlameGold = new Color32(255, 236, 148, 245);
        private static readonly Color32 CoalDeep = new Color32(158, 38, 22, 230);
        private static readonly Color32 CoalBright = new Color32(255, 138, 42, 255);
        private static readonly Color32 LanternCore = new Color32(255, 242, 186, 215);
        private static readonly Color32 DustMote = new Color32(255, 222, 148, 120);
        private static readonly Color32 WindStreak = new Color32(148, 212, 224, 165);
        private static readonly Color32 SteamMist = new Color32(236, 232, 224, 130);

        public int LastVertexCount { get; private set; }

        public void SetState(float time, float lanternLit, float hearthGlow, float windPulse,
            Vector2 lanternLocal, Vector2 hearthLocal,
            Vector2 kettleLidLocal = default, Vector2 kettleSpoutLocal = default)
        {
            timeSec = time;
            lanternLit01 = Mathf.Clamp01(lanternLit);
            hearthGlow01 = Mathf.Clamp01(hearthGlow);
            windPulse01 = Mathf.Clamp01(windPulse);
            lanternPos = lanternLocal;
            hearthPos = hearthLocal;
            kettleLidPos = kettleLidLocal == default ? new Vector2(59f, -236f) : kettleLidLocal;
            kettleSpoutPos = kettleSpoutLocal == default ? new Vector2(85f, -244f) : kettleSpoutLocal;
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
            var reduced = GuiMotionPreferences.ReducedMotion;
            var t = reduced ? 1.2f : timeSec;
            var swayX = lanternLit01 > 0.05f ? Mathf.Sin(t * 1.9f) * 1.6f * lanternLit01 : 0f;
            var lx = lanternPos.x + swayX;
            var ly = lanternPos.y;

            // 1. Anchored paper lantern beacon (unlit) or gentle inner glint + local dust motes (lit)
            if (lanternLit01 > 0.05f)
            {
                var lPulse = 0.78f + 0.22f * Mathf.Sin(t * 7.8f);
                var coreSize = 1.5f;
                var cCore = LanternCore;
                cCore.a = (byte)Mathf.RoundToInt(95f * lPulse * lanternLit01);
                AddPixelSquare(vh, lx, ly + 2f, coreSize + 2f, new Color32(255, 198, 92, (byte)Mathf.RoundToInt(38f * lanternLit01 * lPulse)));
                AddPixelSquare(vh, lx, ly + 2f, coreSize, cCore);

                // Floating warm dust motes drifting tightly around the lantern perimeter
                for (var m = 0; m < 6; m++)
                {
                    var ms = m * 2.13f;
                    var mx = Mathf.Round(Mathf.Lerp(16f, 78f, Mathf.Repeat(0.18f * m + Mathf.Sin(t * 0.35f + ms) * 0.14f, 1f)));
                    var my = Mathf.Round(Mathf.Lerp(-92f, -18f, Mathf.Repeat(t * (0.045f + (m % 3) * 0.015f) + ms * 0.37f, 1f)));
                    var mp = 0.45f + 0.55f * Mathf.Sin(t * 2.8f + ms * 3f);
                    var mc = DustMote;
                    mc.a = (byte)Mathf.RoundToInt(115f * mp * lanternLit01);
                    AddPixelSquare(vh, mx, my, 1f, mc);
                }
            }
            else
            {
                // Crisp pulsing amber corner brackets inviting click directly around the real lantern globe
                var beacon = 0.45f + 0.55f * Mathf.Sin(t * 4.2f);
                var bc = new Color32(236, 178, 86, (byte)Mathf.RoundToInt(185f * beacon));
                var x0 = lx - 23f; var x1 = lx + 23f;
                var y0 = ly - 26f; var y1 = ly + 26f;
                const float arm = 6f; const float th = 1.5f;
                AddQuad(vh, x0, y1 - th, x0 + arm, y1, bc); AddQuad(vh, x0, y1 - arm, x0 + th, y1, bc);
                AddQuad(vh, x1 - arm, y1 - th, x1, y1, bc); AddQuad(vh, x1 - th, y1 - arm, x1, y1, bc);
                AddQuad(vh, x0, y0, x0 + arm, y0 + th, bc); AddQuad(vh, x0, y0, x0 + th, y0 + arm, bc);
                AddQuad(vh, x1 - arm, y0, x1, y0 + th, bc); AddQuad(vh, x1 - th, y0, x1, y0 + arm, bc);
            }

            // 2. Pulsing charcoal bed inside real painted stove grate (x=46..74, y=-286..-281)
            for (var c = 0; c < 7; c++)
            {
                var cx = Mathf.Round(hearthPos.x - 14f + c * 4.6f);
                var cy = Mathf.Round(hearthPos.y - 2f + ((c % 2 == 0) ? 0f : 1.5f));
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * (3.8f + (c % 3) * 1.3f) + c * 1.7f);
                var glow = Mathf.Clamp01(hearthGlow01 * (0.65f + 0.35f * pulse) + windPulse01 * 0.35f);
                var col = Color32.Lerp(CoalDeep, CoalBright, glow);
                col.a = (byte)Mathf.RoundToInt(125f + 125f * glow);
                AddQuad(vh, cx - 2f, cy - 2f, cx + 2f, cy + 1f, col);
            }

            // 3. 3-layer looping pixel flame tongues rising from stove firebox grate
            var baseH = 4f + hearthGlow01 * 10f + windPulse01 * 6f;
            for (var f = 0; f < 5; f++)
            {
                var fx = hearthPos.x - 10f + f * 5f;
                var phase = t * (6.2f + (f % 3) * 2.1f) + f * 1.4f;
                var wave = 0.72f + 0.28f * Mathf.Sin(phase);
                var lean = Mathf.Round(Mathf.Sin(t * 4.8f + f * 1.9f) * (1.2f + hearthGlow01 * 1.4f) - windPulse01 * 3.0f);
                var h = Mathf.Round(baseH * wave * (f == 2 ? 1.2f : (f == 0 || f == 4 ? 0.78f : 1.0f)));
                var yBase = hearthPos.y - 2f;

                // Outer crimson tongue
                var oc = FlameCrimson;
                oc.a = (byte)Mathf.RoundToInt(120f + 120f * hearthGlow01);
                AddQuad(vh, Mathf.Round(fx - 3f), yBase, Mathf.Round(fx + 3f), yBase + Mathf.Round(h * 0.6f), oc);
                AddQuad(vh, Mathf.Round(fx - 2f + lean * 0.5f), yBase + Mathf.Round(h * 0.45f), Mathf.Round(fx + 2f + lean * 0.5f), yBase + h, oc);

                // Mid tangerine tongue
                if (hearthGlow01 > 0.14f)
                {
                    var mc = FlameTangerine;
                    mc.a = (byte)Mathf.RoundToInt(140f + 105f * hearthGlow01);
                    AddQuad(vh, Mathf.Round(fx - 2f), yBase + 1f, Mathf.Round(fx + 2f), yBase + Mathf.Round(h * 0.72f), mc);
                    AddQuad(vh, Mathf.Round(fx - 1f + lean), yBase + Mathf.Round(h * 0.65f), Mathf.Round(fx + 1f + lean), yBase + h + 1f, mc);
                }

                // Inner bright gold core (strong at medium/high heat)
                if (hearthGlow01 > 0.40f)
                {
                    var gc = FlameGold;
                    gc.a = (byte)Mathf.RoundToInt(175f + 75f * Mathf.InverseLerp(0.4f, 1f, hearthGlow01));
                    AddQuad(vh, Mathf.Round(fx - 1f), yBase + 1f, Mathf.Round(fx + 1f), yBase + Mathf.Round(h * 0.45f), gc);
                }
            }

            // 4. Rising looping ember sparks curling upward past kettle
            var sparkCount = Mathf.RoundToInt(6 + hearthGlow01 * 20 + windPulse01 * 6);
            for (var i = 0; i < sparkCount; i++)
            {
                var seed = i * 1.618034f;
                var speed = 0.28f + (i % 4) * 0.11f + hearthGlow01 * 0.36f + windPulse01 * 0.25f;
                var cycle = Mathf.Repeat(t * speed + seed, 1f);
                var driftX = Mathf.Sin(t * 3.1f + seed * 5.2f) * (5f + cycle * 11f) + ((i % 7) - 3) * 4f - windPulse01 * cycle * 9f;
                var riseY = cycle * (24f + hearthGlow01 * 72f);
                var px = Mathf.Round(hearthPos.x + driftX);
                var py = Mathf.Round(hearthPos.y + riseY);
                var sz = cycle < 0.30f && (i % 2 == 0) ? 1.5f : 1f;
                var alpha = (byte)Mathf.RoundToInt((1f - cycle) * (150f + 105f * hearthGlow01));
                var c = (i % 3 == 0) ? SparkHot : SparkEmber;
                c.a = alpha;
                AddPixelSquare(vh, px, py, sz, c);
            }

            // 5. Directional bellows gust sweeping right-to-left INTO the stove grate
            if (windPulse01 > 0.04f)
            {
                for (var i = 0; i < 5; i++)
                {
                    var yOff = -4f + i * 3.0f;
                    var len = 10f + (i % 3) * 6f;
                    var xHead = Mathf.Lerp(112f, 74f, 1f - windPulse01);
                    var c = WindStreak;
                    c.a = (byte)Mathf.RoundToInt(195f * windPulse01);
                    AddQuad(vh, Mathf.Round(xHead), Mathf.Round(hearthPos.y + yOff),
                        Mathf.Round(xHead + len), Mathf.Round(hearthPos.y + yOff + 1f), c);
                }
            }

            // 6. Copper kettle looping steam plumes from spout & lid (>= ~54C)
            if (hearthGlow01 > 0.22f)
            {
                var steamStrength = Mathf.InverseLerp(0.22f, 1.0f, hearthGlow01);
                var puffCount = Mathf.RoundToInt(8 + steamStrength * 8);
                for (var s = 0; s < puffCount; s++)
                {
                    var fromSpout = (s % 2 == 0);
                    var origin = fromSpout ? kettleSpoutPos : kettleLidPos;
                    var seed = s * 1.37f;
                    var cycle = Mathf.Repeat(t * (0.34f + steamStrength * 0.24f + (s % 3) * 0.05f) + seed, 1f);
                    var rise = cycle * (14f + steamStrength * 34f);
                    var driftX = (fromSpout ? cycle * 9f : 0f) + Mathf.Sin(t * 2.1f + seed * 4.0f) * (2.5f + cycle * 6.5f);
                    var px = Mathf.Round(origin.x + driftX);
                    var py = Mathf.Round(origin.y + rise);
                    var halfW = cycle < 0.35f ? 1.5f : (cycle < 0.72f ? 2.5f : 3.5f);
                    var halfH = cycle < 0.45f ? 1.5f : 2.0f;
                    var fade = Mathf.Sin(cycle * Mathf.PI);
                    var sc = SteamMist;
                    sc.a = (byte)Mathf.RoundToInt((72f + 108f * steamStrength) * fade);
                    AddQuad(vh, px - halfW, py - halfH, px + halfW, py + halfH, sc);
                }
            }

            LastVertexCount = vh.currentVertCount;
        }

        private static void AddPixelSquare(VertexHelper vh, float cx, float cy, float halfSize, Color32 c)
        {
            AddQuad(vh, Mathf.Round(cx - halfSize), Mathf.Round(cy - halfSize),
                Mathf.Round(cx + halfSize), Mathf.Round(cy + halfSize), c);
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
