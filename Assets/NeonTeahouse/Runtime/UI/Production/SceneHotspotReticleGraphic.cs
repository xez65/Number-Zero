using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Crisp 16-bit pixel corner viewfinder brackets, looping star glint, orbiting cyan motes,
    /// gentle discovered sage twinkle, and click-confirmation diamond ripple for Front Hall
    /// scene hotspots.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class SceneHotspotReticleGraphic : MaskableGraphic
    {
        private bool hovered;
        private bool discovered;
        private float pulse;
        private float timeSec;
        private float clickRipple01;
        private float phaseOffset;
        private bool hasVisualState;
        private bool lastReducedState;

        private static readonly Color32 AmberFocus = new Color32(230, 168, 86, 255);
        private static readonly Color32 WarmGoldScan = new Color32(252, 224, 152, 255);
        private static readonly Color32 CyanIdle = new Color32(99, 199, 193, 224);
        private static readonly Color32 CyanBright = new Color32(188, 244, 238, 255);
        private static readonly Color32 DiscoveredSage = new Color32(146, 182, 160, 160);
        private static readonly Color32 DiscoveredSageGold = new Color32(204, 196, 150, 178);

        public int LastVertexCount { get; private set; }
        public float LastTimeSec => timeSec;
        public float LastClickRipple01 => clickRipple01;

        public void SetVisual(
            bool isHovered,
            bool isDiscovered,
            float phase01,
            float timeSec = 0f,
            float clickRipple01 = 0f,
            float phaseOffset = 0f)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            var clampedPulse = Mathf.Clamp01(phase01);
            var clampedRipple = Mathf.Clamp01(clickRipple01);

            if (hasVisualState &&
                reduced &&
                lastReducedState &&
                hovered == isHovered &&
                discovered == isDiscovered)
            {
                pulse = clampedPulse;
                this.timeSec = timeSec;
                this.clickRipple01 = clampedRipple;
                this.phaseOffset = phaseOffset;
                return;
            }

            hovered = isHovered;
            discovered = isDiscovered;
            pulse = clampedPulse;
            this.timeSec = timeSec;
            this.clickRipple01 = clampedRipple;
            this.phaseOffset = phaseOffset;
            hasVisualState = true;
            lastReducedState = reduced;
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
            lastReducedState = GuiMotionPreferences.ReducedMotion;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width < 8f || r.height < 8f)
            {
                LastVertexCount = 0;
                return;
            }

            var reduced = GuiMotionPreferences.ReducedMotion;
            var t = reduced ? 0f : (timeSec + phaseOffset);
            var cx = r.center.x;
            var cy = r.yMax - 5f;

            if (hovered)
            {
                DrawHoveredViewfinder(vh, r, cx, cy, t, reduced);
            }
            else if (discovered)
            {
                DrawDiscoveredGlint(vh, cx, cy, t, reduced);
            }
            else
            {
                DrawUndiscoveredStarGlint(vh, cx, cy, t, reduced);
            }

            if (!reduced && clickRipple01 > 0.01f)
            {
                DrawClickDiamondRipple(vh, cx, cy, clickRipple01);
            }

            LastVertexCount = vh.currentVertCount;
        }

        private void DrawHoveredViewfinder(VertexHelper vh, Rect r, float cx, float cy, float t, bool reduced)
        {
            // Subtle inward/outward corner breathing (~1.2 logical px total excursion)
            var inset = reduced ? 0f : (0.5f - 0.5f * Mathf.Cos(t * 3.8f)) * 1.2f;
            var x0 = r.xMin + inset;
            var x1 = r.xMax - inset;
            var y0 = r.yMin + inset;
            var y1 = r.yMax - inset;
            var arm = Mathf.Min(7f, Mathf.Min((x1 - x0) * 0.35f, (y1 - y0) * 0.35f));
            const float thickness = 1f;
            var vertStub = Mathf.Max(0f, arm - thickness);

            var bracketCol = AmberFocus;
            // Top-left bracket
            AddPixelRect(vh, x0, y1 - thickness, arm, thickness, bracketCol);
            AddPixelRect(vh, x0, y1 - arm, thickness, vertStub, bracketCol);
            // Top-right bracket
            AddPixelRect(vh, x1 - arm, y1 - thickness, arm, thickness, bracketCol);
            AddPixelRect(vh, x1 - thickness, y1 - arm, thickness, vertStub, bracketCol);
            // Bottom-left bracket
            AddPixelRect(vh, x0, y0, arm, thickness, bracketCol);
            AddPixelRect(vh, x0, y0 + thickness, thickness, vertStub, bracketCol);
            // Bottom-right bracket
            AddPixelRect(vh, x1 - arm, y0, arm, thickness, bracketCol);
            AddPixelRect(vh, x1 - thickness, y0 + thickness, thickness, vertStub, bracketCol);

            // Crisp amber center-top focus pip
            AddPixelRect(vh, cx - 1.5f, cy - 1.5f, 3f, 3f, ScaleAlpha(AmberFocus, 0.92f));
            AddPixelRect(vh, cx - 0.5f, cy - 0.5f, 1f, 1f, WarmGoldScan);

            if (reduced) return;

            // Single bright warm-gold 2x2 pixel scan-dot gliding cleanly along the top/side bracket path
            var widthSpan = Mathf.Max(4f, x1 - x0);
            var sideSpan = Mathf.Min(arm + 5f, Mathf.Max(4f, (y1 - y0) * 0.40f));
            var totalLen = sideSpan + widthSpan + sideSpan;
            var dist = Mathf.PingPong(t * 0.62f, 1f) * totalLen;

            float sx;
            float sy;
            if (dist < sideSpan)
            {
                sx = x0;
                sy = (y1 - sideSpan) + dist;
            }
            else if (dist < sideSpan + widthSpan)
            {
                sx = x0 + (dist - sideSpan);
                sy = y1;
            }
            else
            {
                sx = x1;
                sy = y1 - (dist - sideSpan - widthSpan);
            }

            // Soft warm amber micro-halo behind the crisp 2x2 warm-gold scan-dot
            AddPixelRect(vh, sx - 1.5f, sy - 1.5f, 3f, 3f, ScaleAlpha(AmberFocus, 0.36f));
            AddPixelRect(vh, sx - 1f, sy - 1f, 2f, 2f, WarmGoldScan);
        }

        private void DrawUndiscoveredStarGlint(VertexHelper vh, float cx, float cy, float t, bool reduced)
        {
            var breath = reduced
                ? 0.68f
                : Mathf.Clamp01(0.45f * pulse + 0.55f * (0.5f + 0.5f * Mathf.Sin(t * 2.5f)));
            var twinkle = reduced
                ? 0.65f
                : (0.5f + 0.5f * Mathf.Sin(t * 4.2f + 0.85f));

            // Alternating 1px..3px horizontal & vertical sparkle arms
            var armH = reduced ? 2.0f : Mathf.Lerp(1.0f, 3.0f, 0.5f + 0.5f * Mathf.Sin(t * 3.1f));
            var armV = reduced ? 2.0f : Mathf.Lerp(1.0f, 3.0f, 0.5f + 0.5f * Mathf.Sin(t * 3.1f + 2.05f));

            var armCol = ScaleAlpha(CyanIdle, 0.52f + 0.44f * breath);
            var tipCol = ScaleAlpha(CyanIdle, 0.28f + 0.40f * twinkle);
            var diagCol = ScaleAlpha(CyanIdle, 0.16f + 0.32f * breath);
            var coreCol = ScaleAlpha(CyanBright, 0.72f + 0.28f * twinkle);

            // Soft 4-corner diamond bevel ticks (1x1)
            AddPixelRect(vh, cx - 1.5f, cy + 0.5f, 1f, 1f, diagCol);
            AddPixelRect(vh, cx + 0.5f, cy + 0.5f, 1f, 1f, diagCol);
            AddPixelRect(vh, cx - 1.5f, cy - 1.5f, 1f, 1f, diagCol);
            AddPixelRect(vh, cx + 0.5f, cy - 1.5f, 1f, 1f, diagCol);

            // Crisp 4-point star arms: inner 1px core arm + non-overlapping tapered outer reach (1px..3px total)
            var innerH = Mathf.Min(1f, armH);
            var outerH = Mathf.Max(0f, armH - 1f);
            AddPixelRect(vh, cx - 0.5f - innerH, cy - 0.5f, innerH, 1f, armCol);
            AddPixelRect(vh, cx + 0.5f, cy - 0.5f, innerH, 1f, armCol);
            if (outerH > 0.01f)
            {
                AddPixelRect(vh, cx - 0.5f - armH, cy - 0.5f, outerH, 1f, tipCol);
                AddPixelRect(vh, cx + 1.5f, cy - 0.5f, outerH, 1f, tipCol);
            }

            var innerV = Mathf.Min(1f, armV);
            var outerV = Mathf.Max(0f, armV - 1f);
            AddPixelRect(vh, cx - 0.5f, cy - 0.5f - innerV, 1f, innerV, armCol);
            AddPixelRect(vh, cx - 0.5f, cy + 0.5f, 1f, innerV, armCol);
            if (outerV > 0.01f)
            {
                AddPixelRect(vh, cx - 0.5f, cy - 0.5f - armV, 1f, outerV, tipCol);
                AddPixelRect(vh, cx - 0.5f, cy + 1.5f, 1f, outerV, tipCol);
            }

            // Bright central 1x1 celadon sparkle core
            AddPixelRect(vh, cx - 0.5f, cy - 0.5f, 1f, 1f, coreCol);

            if (reduced) return;

            // Two tiny 1x1 orbiting/floating cyan pixel motes in continuous float coordinates
            var angle0 = t * 1.15f;
            var m0x = cx + Mathf.Cos(angle0) * 7.2f;
            var m0y = cy + Mathf.Sin(angle0) * 3.8f + Mathf.Sin(t * 1.9f) * 0.9f;
            var m0a = 0.28f + 0.48f * (0.5f + 0.5f * Mathf.Sin(t * 2.4f + 0.4f));
            AddPixelRect(vh, m0x - 0.5f, m0y - 0.5f, 1f, 1f, ScaleAlpha(CyanBright, m0a));

            var angle1 = -t * 0.88f + 2.35f;
            var m1x = cx + Mathf.Cos(angle1) * 9.0f;
            var m1y = cy + Mathf.Sin(angle1) * 4.6f + Mathf.Cos(t * 1.6f) * 1.0f;
            var m1a = 0.22f + 0.42f * (0.5f + 0.5f * Mathf.Sin(t * 2.0f + 2.6f));
            AddPixelRect(vh, m1x - 0.5f, m1y - 0.5f, 1f, 1f, ScaleAlpha(CyanIdle, m1a));
        }

        private void DrawDiscoveredGlint(VertexHelper vh, float cx, float cy, float t, bool reduced)
        {
            // Gentle slow low-alpha sage-gold cross glint (clearly lower priority than unexplored cyan)
            var breath = reduced ? 0.5f : (0.5f + 0.5f * Mathf.Sin(t * 1.45f));
            var tickOffset = reduced ? 1.25f : Mathf.Lerp(1.05f, 1.55f, breath);

            var coreCol = ScaleAlpha(DiscoveredSageGold, 0.36f + 0.26f * breath);
            var tickCol = ScaleAlpha(DiscoveredSage, 0.16f + 0.24f * breath);

            // 1x1 sage-gold core
            AddPixelRect(vh, cx - 0.5f, cy - 0.5f, 1f, 1f, coreCol);

            // 4 soft breathing 1x1 cross ticks
            AddPixelRect(vh, cx - 0.5f - tickOffset, cy - 0.5f, 1f, 1f, tickCol);
            AddPixelRect(vh, cx - 0.5f + tickOffset, cy - 0.5f, 1f, 1f, tickCol);
            AddPixelRect(vh, cx - 0.5f, cy - 0.5f - tickOffset, 1f, 1f, tickCol);
            AddPixelRect(vh, cx - 0.5f, cy - 0.5f + tickOffset, 1f, 1f, tickCol);
        }

        private void DrawClickDiamondRipple(VertexHelper vh, float cx, float cy, float ripple01)
        {
            var life = Mathf.Clamp01(ripple01);
            var progress = 1f - life;
            var easeOut = 1f - (1f - progress) * (1f - progress);
            var radius = Mathf.Lerp(2.5f, 13.5f, easeOut);
            var fade = life * life;

            var tint = Color32.Lerp(WarmGoldScan, hovered ? AmberFocus : CyanBright, progress);
            var cardinalCol = ScaleAlpha(tint, fade * 0.94f);
            var diagCol = ScaleAlpha(tint, fade * 0.72f);

            // 4 cardinal diamond vertices expanding outward from the pip
            AddPixelRect(vh, cx - 1f, cy + radius - 0.5f, 2f, 1f, cardinalCol);
            AddPixelRect(vh, cx - 1f, cy - radius - 0.5f, 2f, 1f, cardinalCol);
            AddPixelRect(vh, cx + radius - 0.5f, cy - 1f, 1f, 2f, cardinalCol);
            AddPixelRect(vh, cx - radius - 0.5f, cy - 1f, 1f, 2f, cardinalCol);

            // 4 mid-edge diagonal pixels forming the crisp 16-bit diamond ring
            var mid = radius * 0.5f;
            AddPixelRect(vh, cx - mid - 0.5f, cy + mid - 0.5f, 1f, 1f, diagCol);
            AddPixelRect(vh, cx + mid - 0.5f, cy + mid - 0.5f, 1f, 1f, diagCol);
            AddPixelRect(vh, cx - mid - 0.5f, cy - mid - 0.5f, 1f, 1f, diagCol);
            AddPixelRect(vh, cx + mid - 0.5f, cy - mid - 0.5f, 1f, 1f, diagCol);

            // Delicate inner trailing echo once the outer ring clears the pip
            if (progress > 0.14f)
            {
                var innerR = radius * 0.62f;
                var echoCol = ScaleAlpha(WarmGoldScan, fade * 0.42f);
                AddPixelRect(vh, cx - 0.5f, cy + innerR - 0.5f, 1f, 1f, echoCol);
                AddPixelRect(vh, cx - 0.5f, cy - innerR - 0.5f, 1f, 1f, echoCol);
                AddPixelRect(vh, cx + innerR - 0.5f, cy - 0.5f, 1f, 1f, echoCol);
                AddPixelRect(vh, cx - innerR - 0.5f, cy - 0.5f, 1f, 1f, echoCol);
            }
        }

        private static Color32 ScaleAlpha(Color32 c, float alphaScale)
        {
            c.a = (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * Mathf.Clamp01(alphaScale)), 0, 255);
            return c;
        }

        private static void AddPixelRect(VertexHelper vh, float x, float y, float w, float h, Color32 c)
        {
            if (w <= 0.01f || h <= 0.01f || c.a == 0) return;
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(x, y, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x, y + h, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x + w, y + h, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x + w, y, 0f), c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
