using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Draws gently swaying 16-bit pixel-stepped quadratic Bezier red/gold yarn threads,
    /// traveling clue-pulse beads, twinkling brass pinheads, expanding selection beacon,
    /// marching dashed preview yarn, and subtle ambient corkboard dust motes on the
    /// Backroom Deduction Pinboard.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeductionWireGraphic : MaskableGraphic
    {
        public struct WireEdge
        {
            public Vector2 A;
            public Vector2 B;
            public bool Solved;
        }

        private struct DustSpec
        {
            public float nx, ny, ampX, ampY, speed, phase;
            public bool celadon;
        }

        private static readonly DustSpec[] DustMotes =
        {
            new DustSpec { nx = 0.08f, ny = 0.94f, ampX = 7.0f, ampY = 2.5f, speed = 0.42f, phase = 0.3f, celadon = false },
            new DustSpec { nx = 0.33f, ny = 0.50f, ampX = 6.5f, ampY = 4.0f, speed = 0.36f, phase = 1.4f, celadon = false },
            new DustSpec { nx = 0.67f, ny = 0.52f, ampX = 6.0f, ampY = 4.2f, speed = 0.45f, phase = 2.6f, celadon = true  },
            new DustSpec { nx = 0.92f, ny = 0.93f, ampX = 7.5f, ampY = 2.6f, speed = 0.38f, phase = 3.8f, celadon = false },
            new DustSpec { nx = 0.50f, ny = 0.94f, ampX = 9.0f, ampY = 2.4f, speed = 0.33f, phase = 4.9f, celadon = false },
            new DustSpec { nx = 0.16f, ny = 0.49f, ampX = 8.0f, ampY = 3.2f, speed = 0.40f, phase = 0.9f, celadon = false },
            new DustSpec { nx = 0.84f, ny = 0.48f, ampX = 7.5f, ampY = 3.6f, speed = 0.48f, phase = 2.1f, celadon = false },
            new DustSpec { nx = 0.78f, ny = 0.24f, ampX = 9.5f, ampY = 5.0f, speed = 0.34f, phase = 5.3f, celadon = true  },
            new DustSpec { nx = 0.88f, ny = 0.16f, ampX = 8.5f, ampY = 4.5f, speed = 0.44f, phase = 3.2f, celadon = false },
        };

        private readonly List<WireEdge> edges = new List<WireEdge>();
        private readonly List<Vector2> pins = new List<Vector2>(8);
        private readonly List<Vector2> drawnPinsScratch = new List<Vector2>(16);

        private bool hasPreview;
        private Vector2 previewA, previewB;

        private bool hasAnimationState;
        private bool lastReducedMotion;
        private float animTimeSec;
        private bool hasSelectedPin;
        private Vector2 selectedPinPos;
        private bool boardSolved;

        private static readonly Color32 RedYarn = new Color32(198, 68, 62, 240);
        private static readonly Color32 RedYarnShadow = new Color32(22, 13, 16, 135);
        private static readonly Color32 SolvedGold = new Color32(238, 186, 92, 255);
        private static readonly Color32 SolvedGoldWarm = new Color32(255, 224, 132, 255);
        private static readonly Color32 SolvedGoldShadow = new Color32(54, 34, 16, 150);
        private static readonly Color32 PreviewRed = new Color32(218, 84, 70, 218);
        private static readonly Color32 PreviewTip = new Color32(246, 194, 108, 240);
        private static readonly Color32 RedBeadCore = new Color32(255, 206, 114, 252);
        private static readonly Color32 RedBeadGlow = new Color32(232, 106, 62, 112);
        private static readonly Color32 RedTrailSpark = new Color32(242, 134, 72, 196);
        private static readonly Color32 GoldBeadCore = new Color32(255, 246, 206, 255);
        private static readonly Color32 GoldBeadGlow = new Color32(238, 186, 92, 128);
        private static readonly Color32 GoldCounterCore = new Color32(255, 226, 144, 246);
        private static readonly Color32 GoldStarGlint = new Color32(255, 244, 204, 240);
        private static readonly Color32 PinShadow = new Color32(16, 12, 14, 165);
        private static readonly Color32 PinRim = new Color32(126, 92, 54, 255);
        private static readonly Color32 PinHead = new Color32(246, 224, 152, 255);
        private static readonly Color32 PinGlint = new Color32(255, 250, 224, 255);
        private static readonly Color32 BeaconGold = new Color32(246, 192, 94, 255);
        private static readonly Color32 BeaconCrimson = new Color32(220, 86, 72, 230);
        private static readonly Color32 DustWarm = new Color32(244, 212, 152, 255);
        private static readonly Color32 DustCeladon = new Color32(99, 199, 193, 255);
        private static readonly Color32 CornerPipGold = new Color32(252, 216, 126, 255);

        public int EdgeCount => edges.Count;
        public int LastVertexCount { get; private set; }
        public float LastTimeSec => animTimeSec;

        public void SetEdges(IReadOnlyList<WireEdge> list, bool showPreview = false, Vector2 pA = default, Vector2 pB = default)
        {
            edges.Clear();
            if (list != null)
            {
                for (var i = 0; i < list.Count; i++) edges.Add(list[i]);
            }
            hasPreview = showPreview;
            previewA = pA;
            previewB = pB;
            SetVerticesDirty();
        }

        public void SetPreview(bool showPreview, Vector2 pA = default, Vector2 pB = default)
        {
            if (hasPreview == showPreview &&
                (!showPreview || ((previewA - pA).sqrMagnitude < 0.0001f && (previewB - pB).sqrMagnitude < 0.0001f)))
                return;
            hasPreview = showPreview;
            previewA = pA;
            previewB = pB;
            SetVerticesDirty();
        }

        public void SetAnimationState(float timeSec, IReadOnlyList<Vector2> pinPositions,
            bool hasSelectedPin, Vector2 selectedPin, bool isSolved)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            var changed = !hasAnimationState ||
                          lastReducedMotion != reduced ||
                          this.hasSelectedPin != hasSelectedPin ||
                          boardSolved != isSolved ||
                          (hasSelectedPin && (selectedPinPos - selectedPin).sqrMagnitude > 0.0001f) ||
                          PinsChanged(pinPositions);

            hasAnimationState = true;
            lastReducedMotion = reduced;
            animTimeSec = timeSec;
            this.hasSelectedPin = hasSelectedPin;
            selectedPinPos = selectedPin;
            boardSolved = isSolved;

            pins.Clear();
            if (pinPositions != null)
            {
                for (var i = 0; i < pinPositions.Count; i++) pins.Add(pinPositions[i]);
            }

            if (!reduced || changed)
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
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var reduced = GuiMotionPreferences.ReducedMotion;
            var t = reduced ? 0f : animTimeSec;
            var boardRect = GetBoardRect();

            // 1. Subtle ambient corkboard pixel dust motes + solved golden corner pips
            DrawDustMotes(vh, boardRect, t, reduced);
            if (boardSolved)
                DrawSolvedCornerPips(vh, boardRect, t, reduced);

            // 2. Gently swaying pixel-stepped Bezier red/gold yarns + traveling clue-pulse beads
            for (var i = 0; i < edges.Count; i++)
            {
                var e = edges[i];
                var seed = i * 1.73f + 0.4f;
                var mid = ComputeControlPoint(e.A, e.B, t, seed, reduced, boardRect);
                if (e.Solved)
                {
                    var pulse = reduced ? 0.2f : (0.18f + 0.18f * Mathf.Sin(t * 2.2f + i * 1.1f));
                    var col = Color32.Lerp(SolvedGold, SolvedGoldWarm, pulse);
                    DrawPixelBezierYarn(vh, e.A, mid, e.B, 1.10f, col, SolvedGoldShadow);
                    DrawSolvedWireBeadsAndGlints(vh, e.A, mid, e.B, t, i, reduced);
                }
                else
                {
                    DrawPixelBezierYarn(vh, e.A, mid, e.B, 1.00f, RedYarn, RedYarnShadow);
                    DrawTentativeWireBead(vh, e.A, mid, e.B, t, i, reduced);
                }
            }

            // 3. Live marching dashed pixel preview yarn while stretching from selected pin
            if (hasPreview)
            {
                var pMid = ComputeControlPoint(previewA, previewB, t, 4.7f, reduced, boardRect);
                DrawMarchingPreviewYarn(vh, previewA, pMid, previewB, t, reduced);
            }

            // 4. Twinkling brass pinheads (all unlocked cards + any standalone edge pins)
            drawnPinsScratch.Clear();
            for (var i = 0; i < pins.Count; i++)
            {
                var p = pins[i];
                var selected = hasSelectedPin && !boardSolved && (p - selectedPinPos).sqrMagnitude < 1.0f;
                DrawBrassPin(vh, p, t, i, selected, reduced);
                drawnPinsScratch.Add(p);
            }
            for (var i = 0; i < edges.Count; i++)
            {
                TryDrawFallbackPin(vh, edges[i].A, t, reduced);
                TryDrawFallbackPin(vh, edges[i].B, t, reduced);
            }
            if (hasPreview)
                TryDrawFallbackPin(vh, previewA, t, reduced);

            // 5. Looping expanding pixel diamond beacon on currently selected card pin
            if (hasSelectedPin && !boardSolved)
                DrawSelectedDiamondBeacon(vh, selectedPinPos, t, reduced);

            LastVertexCount = vh.currentVertCount;
        }

        private bool PinsChanged(IReadOnlyList<Vector2> nextPins)
        {
            var nextCount = nextPins != null ? nextPins.Count : 0;
            if (pins.Count != nextCount) return true;
            for (var i = 0; i < nextCount; i++)
            {
                if ((pins[i] - nextPins[i]).sqrMagnitude > 0.0001f) return true;
            }
            return false;
        }

        private Rect GetBoardRect()
        {
            var rt = rectTransform;
            var r = rt != null ? rt.rect : default;
            if (r.width < 1f || r.height < 1f)
                return new Rect(-250f, -97f, 500f, 194f);
            return r;
        }

        private void TryDrawFallbackPin(VertexHelper vh, Vector2 p, float t, bool reduced)
        {
            for (var i = 0; i < drawnPinsScratch.Count; i++)
            {
                if ((drawnPinsScratch[i] - p).sqrMagnitude < 1.0f) return;
            }
            var idx = drawnPinsScratch.Count;
            var selected = hasSelectedPin && !boardSolved && (p - selectedPinPos).sqrMagnitude < 1.0f;
            DrawBrassPin(vh, p, t, idx, selected, reduced);
            drawnPinsScratch.Add(p);
        }

        private static Vector2 ComputeControlPoint(Vector2 a, Vector2 b, float t, float seed, bool reduced, Rect boardRect)
        {
            var mid = (a + b) * 0.5f;
            var dist = Vector2.Distance(a, b);
            var arch = Mathf.Min(14f, dist * 0.10f);
            var swayY = 0f;
            var swayX = 0f;
            if (!reduced)
            {
                // Control-point delta scales by 0.5 at curve midpoint (u = 0.5) => ±1.2 logical px sway, 0 at endpoints.
                var wave = Mathf.Sin(t * 1.90f + seed) * 0.80f + Mathf.Sin(t * 3.10f + seed * 1.7f) * 0.20f;
                swayY = wave * 2.40f;
                swayX = Mathf.Cos(t * 1.45f + seed * 0.8f) * 0.55f;
            }
            mid.x = Mathf.Clamp(mid.x + swayX, boardRect.xMin + 2.5f, boardRect.xMax - 2.5f);
            mid.y = Mathf.Clamp(mid.y + arch + swayY, boardRect.yMin + 2.5f, boardRect.yMax - 2.5f);
            return mid;
        }

        private static Vector2 EvalBezier(Vector2 a, Vector2 mid, Vector2 b, float u)
        {
            var inv = 1f - u;
            return inv * inv * a + 2f * inv * u * mid + u * u * b;
        }

        private static float ApproxBezierLength(Vector2 a, Vector2 mid, Vector2 b)
        {
            var chord = Vector2.Distance(a, b);
            var poly = Vector2.Distance(a, mid) + Vector2.Distance(mid, b);
            return (chord + poly) * 0.5f;
        }

        private static void DrawPixelBezierYarn(VertexHelper vh, Vector2 a, Vector2 mid, Vector2 b,
            float halfSize, Color32 bodyCol, Color32 shadowCol)
        {
            var len = ApproxBezierLength(a, mid, b);
            if (len < 0.5f) return;
            var stepDist = Mathf.Max(1.35f, halfSize * 1.55f);
            var steps = Mathf.Clamp(Mathf.CeilToInt(len / stepDist), 10, 140);

            for (var i = 0; i <= steps; i++)
            {
                var pt = EvalBezier(a, mid, b, i / (float)steps);
                AddSmoothSquare(vh, pt.x, pt.y - 1.0f, halfSize, shadowCol);
            }
            for (var i = 0; i <= steps; i++)
            {
                var pt = EvalBezier(a, mid, b, i / (float)steps);
                AddSmoothSquare(vh, pt.x, pt.y, halfSize, bodyCol);
            }
        }

        private static void DrawTentativeWireBead(VertexHelper vh, Vector2 a, Vector2 mid, Vector2 b,
            float t, int edgeIndex, bool reduced)
        {
            var u = Mathf.Repeat((reduced ? 0f : t * 0.46f) + 0.36f + edgeIndex * 0.31f, 1f);
            DrawPulseBead(vh, a, mid, b, u, +1f, RedBeadCore, RedBeadGlow, RedTrailSpark, 1.05f);
        }

        private static void DrawSolvedWireBeadsAndGlints(VertexHelper vh, Vector2 a, Vector2 mid, Vector2 b,
            float t, int edgeIndex, bool reduced)
        {
            // Dual-stream counter-flowing golden sparks
            var u1 = Mathf.Repeat((reduced ? 0f : t * 0.52f) + 0.30f + edgeIndex * 0.23f, 1f);
            DrawPulseBead(vh, a, mid, b, u1, +1f, GoldBeadCore, GoldBeadGlow, SolvedGoldWarm, 1.15f);

            var u2 = 1f - Mathf.Repeat((reduced ? 0f : t * 0.48f) + 0.32f + edgeIndex * 0.29f, 1f);
            DrawPulseBead(vh, a, mid, b, u2, -1f, GoldCounterCore, GoldBeadGlow, SolvedGold, 1.00f);

            // Subtle alternating 4-pixel star glints along the solved golden yarn
            for (var k = 0; k < 3; k++)
            {
                var su = 0.24f + k * 0.26f;
                var twinkle = reduced
                    ? (k == 1 ? 0.80f : 0.42f)
                    : Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 3.40f + k * 2.15f + edgeIndex * 1.30f), 2.1f);
                if (twinkle < 0.18f) continue;
                var sp = EvalBezier(a, mid, b, su);
                DrawFourPixelStar(vh, sp.x, sp.y, twinkle, GoldStarGlint);
            }
        }

        private static void DrawPulseBead(VertexHelper vh, Vector2 a, Vector2 mid, Vector2 b,
            float u, float dir, Color32 coreCol, Color32 glowCol, Color32 trailCol, float halfSize)
        {
            var env = Mathf.Clamp01(u / 0.08f) * Mathf.Clamp01((1f - u) / 0.08f);
            if (env < 0.02f) return;

            // Trailing 1x1 sparks behind the traveling bead
            var uTrail2 = u - dir * 0.088f;
            if (uTrail2 > 0.03f && uTrail2 < 0.97f)
            {
                var pt2 = EvalBezier(a, mid, b, uTrail2);
                AddSmoothSquare(vh, pt2.x, pt2.y, 0.48f, ScaleAlpha(trailCol, env * 0.50f));
            }
            var uTrail1 = u - dir * 0.046f;
            if (uTrail1 > 0.02f && uTrail1 < 0.98f)
            {
                var pt1 = EvalBezier(a, mid, b, uTrail1);
                AddSmoothSquare(vh, pt1.x, pt1.y, 0.55f, ScaleAlpha(trailCol, env * 0.92f));
            }

            // Glowing 2x2 pixel clue bead
            var pt = EvalBezier(a, mid, b, u);
            AddSmoothSquare(vh, pt.x, pt.y, halfSize + 0.85f, ScaleAlpha(glowCol, env));
            AddSmoothSquare(vh, pt.x, pt.y, halfSize, ScaleAlpha(coreCol, env));
        }

        private static void DrawMarchingPreviewYarn(VertexHelper vh, Vector2 a, Vector2 mid, Vector2 b,
            float t, bool reduced)
        {
            var len = ApproxBezierLength(a, mid, b);
            if (len < 3f) return;

            const float cycle = 8.5f;
            const float dashLen = 4.8f;
            const float stepPx = 1.6f;
            var march = reduced ? 0f : Mathf.Repeat(t * 26f, cycle);
            var steps = Mathf.Clamp(Mathf.CeilToInt(len / stepPx), 6, 160);

            for (var i = 1; i <= steps; i++)
            {
                var u = i / (float)steps;
                var phase = Mathf.Repeat(u * len - march, cycle);
                if (phase > dashLen) continue;
                var pt = EvalBezier(a, mid, b, u);
                AddSmoothSquare(vh, pt.x, pt.y - 0.8f, 0.85f, RedYarnShadow);
            }
            for (var i = 1; i <= steps; i++)
            {
                var u = i / (float)steps;
                var phase = Mathf.Repeat(u * len - march, cycle);
                if (phase > dashLen) continue;
                var pt = EvalBezier(a, mid, b, u);
                var lead = Mathf.SmoothStep(0.65f, 1f, u);
                var col = Color32.Lerp(PreviewRed, PreviewTip, lead * 0.55f);
                AddSmoothSquare(vh, pt.x, pt.y, 0.90f, col);
            }

            // Tactile loose-yarn knot pip at cursor/stub end
            var tipPulse = reduced ? 0.82f : (0.65f + 0.35f * Mathf.Sin(t * 5.2f));
            AddSmoothSquare(vh, b.x, b.y, 1.05f, ScaleAlpha(PreviewTip, tipPulse));
        }

        private static void DrawBrassPin(VertexHelper vh, Vector2 p, float t, int pinIndex, bool isSelected, bool reduced)
        {
            // Subtle drop shadow
            AddSmoothRect(vh, p.x - 1.5f, p.y - 2.6f, 4.0f, 4.0f, PinShadow);

            // Staggered gentle highlight glint
            var glint = 0f;
            if (!reduced)
            {
                var cycle = Mathf.Repeat(t * 0.42f + pinIndex * 0.27f, 1f);
                if (cycle < 0.24f)
                    glint = Mathf.Sin((cycle / 0.24f) * Mathf.PI);
            }
            if (isSelected)
                glint = Mathf.Max(glint, reduced ? 0.65f : (0.55f + 0.45f * Mathf.Sin(t * 4.8f)));

            // Crisp 4x4 brass thumbtack rim + 2x2 bright brass dome + 1x1 top-left highlight
            var rimCol = Color32.Lerp(PinRim, SolvedGold, glint * 0.45f);
            AddSmoothRect(vh, p.x - 2.0f, p.y - 2.0f, 4.0f, 4.0f, rimCol);

            var headCol = Color32.Lerp(PinHead, PinGlint, glint * 0.65f);
            AddSmoothRect(vh, p.x - 1.0f, p.y - 1.0f, 2.0f, 2.0f, headCol);

            var specCol = PinGlint;
            specCol.a = (byte)Mathf.RoundToInt(Mathf.Lerp(155f, 255f, glint));
            AddSmoothRect(vh, p.x - 1.2f, p.y + 0.2f, 1.0f, 1.0f, specCol);

            if (glint > 0.62f)
            {
                var flare = Mathf.InverseLerp(0.62f, 1f, glint);
                var fc = ScaleAlpha(PinGlint, flare * 0.85f);
                var off = 2.4f + flare * 0.5f;
                AddSmoothSquare(vh, p.x - off, p.y, 0.5f, fc);
                AddSmoothSquare(vh, p.x + off, p.y, 0.5f, fc);
                AddSmoothSquare(vh, p.x, p.y - off, 0.5f, fc);
                AddSmoothSquare(vh, p.x, p.y + off, 0.5f, fc);
            }
        }

        private static void DrawSelectedDiamondBeacon(VertexHelper vh, Vector2 p, float t, bool reduced)
        {
            if (reduced)
            {
                DrawPixelDiamondRing(vh, p, 5.5f, ScaleAlpha(BeaconGold, 0.85f));
                return;
            }

            // Two staggered expanding pixel diamond rings (stays safely above card title text)
            for (var w = 0; w < 2; w++)
            {
                var cycle = Mathf.Repeat(t * 0.82f + w * 0.50f, 1f);
                var rad = Mathf.Lerp(3.2f, 9.0f, cycle);
                var fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cycle / 0.16f));
                var fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - cycle) / 0.58f));
                var alpha = fadeIn * fadeOut * 0.92f;
                if (alpha < 0.03f) continue;

                var col = Color32.Lerp(BeaconGold, BeaconCrimson, cycle * 0.55f);
                DrawPixelDiamondRing(vh, p, rad, ScaleAlpha(col, alpha));
            }
        }

        private static void DrawPixelDiamondRing(VertexHelper vh, Vector2 center, float rad, Color32 col)
        {
            AddSmoothSquare(vh, center.x, center.y + rad, 0.70f, col);
            AddSmoothSquare(vh, center.x, center.y - rad, 0.70f, col);
            AddSmoothSquare(vh, center.x + rad, center.y, 0.70f, col);
            AddSmoothSquare(vh, center.x - rad, center.y, 0.70f, col);

            var midCol = ScaleAlpha(col, 0.82f);
            if (rad < 6.0f)
            {
                var h = rad * 0.5f;
                AddSmoothSquare(vh, center.x + h, center.y + h, 0.55f, midCol);
                AddSmoothSquare(vh, center.x - h, center.y + h, 0.55f, midCol);
                AddSmoothSquare(vh, center.x + h, center.y - h, 0.55f, midCol);
                AddSmoothSquare(vh, center.x - h, center.y - h, 0.55f, midCol);
            }
            else
            {
                var a = rad * 0.34f;
                var b = rad * 0.66f;
                AddSmoothSquare(vh, center.x + a, center.y + b, 0.55f, midCol);
                AddSmoothSquare(vh, center.x + b, center.y + a, 0.55f, midCol);
                AddSmoothSquare(vh, center.x - a, center.y + b, 0.55f, midCol);
                AddSmoothSquare(vh, center.x - b, center.y + a, 0.55f, midCol);
                AddSmoothSquare(vh, center.x + a, center.y - b, 0.55f, midCol);
                AddSmoothSquare(vh, center.x + b, center.y - a, 0.55f, midCol);
                AddSmoothSquare(vh, center.x - a, center.y - b, 0.55f, midCol);
                AddSmoothSquare(vh, center.x - b, center.y - a, 0.55f, midCol);
            }
        }

        private static void DrawDustMotes(VertexHelper vh, Rect r, float t, bool reduced)
        {
            var minX = r.xMin + 4f;
            var maxX = r.xMax - 4f;
            var minY = r.yMin + 4f;
            var maxY = r.yMax - 4f;
            if (maxX <= minX || maxY <= minY) return;

            for (var i = 0; i < DustMotes.Length; i++)
            {
                var m = DustMotes[i];
                var bx = Mathf.Lerp(r.xMin, r.xMax, m.nx);
                var by = Mathf.Lerp(r.yMin, r.yMax, m.ny);
                var dx = reduced ? 0f : Mathf.Sin(t * m.speed + m.phase) * m.ampX;
                var dy = reduced ? 0f : Mathf.Cos(t * (m.speed * 0.78f) + m.phase) * m.ampY;
                var px = Mathf.Clamp(bx + dx, minX, maxX);
                var py = Mathf.Clamp(by + dy, minY, maxY);

                var alpha01 = reduced
                    ? 0.14f
                    : (0.09f + 0.16f * (0.5f + 0.5f * Mathf.Sin(t * 1.45f + m.phase * 1.3f)));
                var baseCol = m.celadon ? DustCeladon : DustWarm;
                AddSmoothSquare(vh, px, py, 0.55f, ScaleAlpha(baseCol, alpha01));
            }
        }

        private static void DrawSolvedCornerPips(VertexHelper vh, Rect r, float t, bool reduced)
        {
            const float insetX = 6f;
            const float insetY = 6f;
            DrawCornerPip(vh, r.xMin + insetX, r.yMax - insetY, t, 0, reduced);
            DrawCornerPip(vh, r.xMax - insetX, r.yMax - insetY, t, 1, reduced);
            DrawCornerPip(vh, r.xMin + insetX, r.yMin + insetY, t, 2, reduced);
            DrawCornerPip(vh, r.xMax - insetX, r.yMin + insetY, t, 3, reduced);
        }

        private static void DrawCornerPip(VertexHelper vh, float cx, float cy, float t, int idx, bool reduced)
        {
            var pulse = reduced
                ? 0.65f
                : (0.28f + 0.72f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.40f + idx * 1.57f), 1.8f));
            DrawFourPixelStar(vh, cx, cy, pulse, CornerPipGold);
        }

        private static void DrawFourPixelStar(VertexHelper vh, float cx, float cy, float intensity, Color32 baseCol)
        {
            var core = ScaleAlpha(baseCol, Mathf.Clamp01(0.35f + 0.65f * intensity));
            AddSmoothSquare(vh, cx, cy, 0.55f, core);

            var armAlpha = intensity * 0.85f;
            if (armAlpha < 0.08f) return;
            var arm = ScaleAlpha(baseCol, armAlpha);
            var dist = Mathf.Lerp(1.05f, 1.75f, intensity);
            AddSmoothSquare(vh, cx - dist, cy, 0.50f, arm);
            AddSmoothSquare(vh, cx + dist, cy, 0.50f, arm);
            AddSmoothSquare(vh, cx, cy - dist, 0.50f, arm);
            AddSmoothSquare(vh, cx, cy + dist, 0.50f, arm);
        }

        private static Color32 ScaleAlpha(Color32 c, float factor)
        {
            c.a = (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * Mathf.Clamp01(factor)), 0, 255);
            return c;
        }

        private static void AddSmoothSquare(VertexHelper vh, float cx, float cy, float halfSize, Color32 c)
        {
            if (c.a == 0 || halfSize <= 0.01f) return;
            AddQuad(vh, cx - halfSize, cy - halfSize, cx + halfSize, cy + halfSize, c);
        }

        private static void AddSmoothRect(VertexHelper vh, float x, float y, float width, float height, Color32 c)
        {
            if (c.a == 0 || width <= 0.01f || height <= 0.01f) return;
            AddQuad(vh, x, y, x + width, y + height, c);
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
