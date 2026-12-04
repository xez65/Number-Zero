using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>A one-logical-pixel border; animated hover/focus/press states never mutate layout or semantic color.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FormalPixelBorder : MaskableGraphic
    {
        private const float SheenDuration = 0.28f;

        public GameUITheme theme;
        public bool marked;
        public bool viewfinder;
        public bool plaque;
        [System.NonSerialized] public bool isDanger;
        [System.NonSerialized] public float hoverAmount;
        [System.NonSerialized] public float pressAmount;
        [System.NonSerialized] public float pressFlash;
        [System.NonSerialized] public bool advancePrompt;

        private Color lastColor;
        private Selectable cachedControl;
        private Text cachedLabel;
        private Transform cachedParent;
        private float sheenElapsed = -1f;
        private bool lastMarked;
        private bool lastAdvancePrompt;
        private float lastHover;
        private float lastPress;
        private float lastFlash;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            RefreshControlCache();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            RefreshControlCache();
            SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            RefreshControlCache();
            GuiMotionPreferences.Changed += OnMotionPreferenceChanged;
        }

        protected override void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnMotionPreferenceChanged;
            sheenElapsed = -1f;
            hoverAmount = 0f;
            pressAmount = 0f;
            pressFlash = 0f;
            base.OnDisable();
        }

        public void SetMotionState(float hover, float press, float flash)
        {
            var clampedHover = Mathf.Clamp01(hover);
            var clampedPress = Mathf.Clamp01(press);
            var clampedFlash = Mathf.Clamp01(flash);
            if (Mathf.Approximately(hoverAmount, clampedHover) &&
                Mathf.Approximately(pressAmount, clampedPress) &&
                Mathf.Approximately(pressFlash, clampedFlash))
                return;
            hoverAmount = clampedHover;
            pressAmount = clampedPress;
            pressFlash = clampedFlash;
            SetVerticesDirty();
        }

        public void TriggerSheen()
        {
            if (GuiMotionPreferences.ReducedMotion)
            {
                sheenElapsed = -1f;
                return;
            }
            sheenElapsed = 0f;
            SetVerticesDirty();
        }

        // RectMask2D can issue a final clipping callback while a destroyed row tears down.
        public override void SetClipRect(Rect clipRect, bool validRect)
        {
            var cr = GetComponent<CanvasRenderer>();
            if (cr == null) return;
            if (validRect) cr.EnableRectClipping(clipRect);
            else cr.DisableRectClipping();
        }

        public override void SetClipSoftness(Vector2 clipSoftness)
        {
            var cr = GetComponent<CanvasRenderer>();
            if (cr != null) cr.clippingSoftness = clipSoftness;
        }

        public override void Cull(Rect clipRect, bool validRect)
        {
            if (GetComponent<CanvasRenderer>() != null) base.Cull(clipRect, validRect);
        }

        private void OnMotionPreferenceChanged()
        {
            if (GuiMotionPreferences.ReducedMotion) sheenElapsed = -1f;
            SetVerticesDirty();
        }

        private void RefreshControlCache()
        {
            var parent = transform.parent;
            if (cachedParent == parent && (cachedControl != null || parent == null)) return;
            cachedParent = parent;
            cachedControl = GetComponentInParent<Selectable>();
            cachedLabel = cachedControl != null ? cachedControl.GetComponentInChildren<Text>(true) : null;
        }

        private void LateUpdate()
        {
            if (theme == null) return;
            RefreshControlCache();
            var eventSystem = EventSystem.current;
            var selected = marked || (cachedControl != null && eventSystem != null &&
                eventSystem.currentSelectedGameObject == cachedControl.gameObject);
            var disabled = cachedControl != null && !cachedControl.IsInteractable();
            var next = isDanger
                ? (Color)(selected ? theme.neonCrimson : new Color32(168, 68, 64, 255))
                : (selected ? theme.gold : disabled ? theme.button : theme.border);
            if (cachedControl != null && cachedLabel != null)
                cachedLabel.color = disabled ? theme.secondary : theme.body;

            var colorChanged = next != lastColor;
            if (colorChanged)
                lastColor = color = next;

            var sheenActive = false;
            if (sheenElapsed >= 0f)
            {
                if (GuiMotionPreferences.ReducedMotion)
                {
                    sheenElapsed = -1f;
                }
                else
                {
                    sheenElapsed += Time.unscaledDeltaTime;
                    if (sheenElapsed >= SheenDuration) sheenElapsed = -1f;
                    else sheenActive = true;
                }
            }

            var stateChanged = colorChanged ||
                marked != lastMarked ||
                advancePrompt != lastAdvancePrompt ||
                !Mathf.Approximately(hoverAmount, lastHover) ||
                !Mathf.Approximately(pressAmount, lastPress) ||
                !Mathf.Approximately(pressFlash, lastFlash);

            lastMarked = marked;
            lastAdvancePrompt = advancePrompt;
            lastHover = hoverAmount;
            lastPress = pressAmount;
            lastFlash = pressFlash;

            var continuousMotion = !GuiMotionPreferences.ReducedMotion &&
                (sheenActive ||
                 (!disabled && (hoverAmount > 0.02f || (cachedControl != null && selected) || advancePrompt)) ||
                 (cachedControl == null && (viewfinder || plaque)));

            if (stateChanged || continuousMotion)
                SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            var r = rectTransform.rect;
            if (r.width < 2 || r.height < 2) return;
            if (theme == null)
            {
                AddFrame(helper, r.xMin, r.yMin, r.xMax, r.yMax, 1f, color);
                return;
            }
            RefreshControlCache();
            if (cachedControl != null)
            {
                PopulateControlFrame(helper, r);
                return;
            }
            PopulatePanelFrame(helper, r);
        }

        private void PopulatePanelFrame(VertexHelper helper, Rect r)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            var outerOutline = new Color32(10, 12, 18, 255);
            var woodMain = color == theme.border ? (Color)theme.woodBronze : color;
            var cyan = (Color)theme.neonCyan;
            var cyanHairline = new Color(cyan.r, cyan.g, cyan.b, 0.27f);
            var bevelDark = new Color32(10, 12, 20, 235);
            var goldAccent = (Color)theme.gold;

            // 1px charcoal outer outline for crisp contrast against pixel backgrounds
            AddFrame(helper, r.xMin, r.yMin, r.xMax, r.yMax, 1f, outerOutline);
            if (r.width < 8 || r.height < 8) return;

            // 1px Chang'an bronze-wood primary frame
            AddFrame(helper, r.xMin + 1f, r.yMin + 1f, r.xMax - 1f, r.yMax - 1f, 1f, woodMain);

            // 1px inner cyber-cyan top/left circuit hairline & dark lacquer bottom/right bevel
            if (r.width >= 16 && r.height >= 16)
            {
                AddRect(helper, r.xMin + 2f, r.yMax - 3f, r.xMax - 2f, r.yMax - 2f, cyanHairline);
                AddRect(helper, r.xMin + 2f, r.yMin + 2f, r.xMin + 3f, r.yMax - 3f, cyanHairline);
                AddRect(helper, r.xMin + 2f, r.yMin + 2f, r.xMax - 2f, r.yMin + 3f, bevelDark);
                AddRect(helper, r.xMax - 3f, r.yMin + 3f, r.xMax - 2f, r.yMax - 2f, bevelDark);
            }

            // Stepped antique-gold Tang corner brackets + inner cyber-cyan pin
            if (r.width >= 44 && r.height >= 26)
            {
                AddCornerBrackets(helper, r, 1f, 5f, goldAccent);
                var pin = new Color(cyan.r, cyan.g, cyan.b, 0.9f);
                AddRect(helper, r.xMin + 3f, r.yMax - 4f, r.xMin + 4f, r.yMax - 3f, pin);
                AddRect(helper, r.xMax - 4f, r.yMax - 4f, r.xMax - 3f, r.yMax - 3f, pin);
                AddRect(helper, r.xMin + 3f, r.yMin + 3f, r.xMin + 4f, r.yMin + 4f, pin);
                AddRect(helper, r.xMax - 4f, r.yMin + 3f, r.xMax - 3f, r.yMin + 4f, pin);
                if (r.width >= 160 && r.height >= 40)
                {
                    var mid = Mathf.Round((r.xMin + r.xMax) * 0.5f);
                    AddRect(helper, mid - 11f, r.yMax - 2f, mid + 11f, r.yMax - 1f, goldAccent);
                    AddRect(helper, mid - 6f, r.yMax - 2f, mid + 6f, r.yMax - 1f, cyan);
                    AddRect(helper, mid - 11f, r.yMin + 1f, mid + 11f, r.yMin + 2f, goldAccent);
                    AddRect(helper, mid - 6f, r.yMin + 1f, mid + 6f, r.yMin + 2f, cyan);
                }
            }
            else if (r.width >= 20 && r.height >= 14)
            {
                AddCornerBrackets(helper, r, 1f, 3f, goldAccent);
            }

            // Main-menu Tang neon signboard plaque detail with subtle neon pulse
            if (plaque && r.width >= 120 && r.height >= 48)
            {
                var pulse = reduced ? 1f : 0.80f + 0.20f * Mathf.Sin(Time.unscaledTime * 2.1f);
                var crimson = (Color)theme.neonCrimson;
                crimson.a *= pulse;
                var plaqueCyan = new Color(cyan.r, cyan.g, cyan.b, 0.72f + 0.28f * pulse);
                var insetRect = new Rect(r.xMin + 4f, r.yMin + 4f, r.width - 8f, r.height - 8f);
                AddFrame(helper, insetRect.xMin, insetRect.yMin, insetRect.xMax, insetRect.yMax, 1f,
                    new Color(goldAccent.r, goldAccent.g, goldAccent.b, 0.35f));
                AddRect(helper, r.xMin + 5f, r.yMin + 8f, r.xMin + 6f, r.yMax - 8f, crimson);
                AddRect(helper, r.xMax - 6f, r.yMin + 8f, r.xMax - 5f, r.yMax - 8f, crimson);
                AddRect(helper, r.xMin + 7f, r.yMax - 10f, r.xMin + 8f, r.yMax - 8f, plaqueCyan);
                AddRect(helper, r.xMax - 8f, r.yMax - 10f, r.xMax - 7f, r.yMax - 8f, plaqueCyan);
                AddRect(helper, r.xMin + 7f, r.yMin + 8f, r.xMin + 8f, r.yMin + 10f, plaqueCyan);
                AddRect(helper, r.xMax - 8f, r.yMin + 8f, r.xMax - 7f, r.yMin + 10f, plaqueCyan);
            }

            // Observation bay optical Tang-lattice viewfinder reticle with calm optical pulse
            if (viewfinder && r.width >= 120 && r.height >= 120)
            {
                var bay = Rect.MinMaxRect(r.xMin + 10f, r.yMin + 14f, r.xMax - 10f, r.yMax - 54f);
                if (bay.width >= 40f && bay.height >= 40f)
                {
                    var optic = reduced ? 0.55f : 0.44f + 0.26f * Mathf.Sin(Time.unscaledTime * 2.4f);
                    var reticleCyan = new Color(cyan.r, cyan.g, cyan.b, optic);
                    var reticleGold = new Color(goldAccent.r, goldAccent.g, goldAccent.b, optic + 0.14f);
                    AddCornerBrackets(helper, bay, 0f, 8f, reticleCyan);
                    AddCornerBrackets(helper, bay, 2f, 3f, reticleGold);
                    var midX = Mathf.Round((bay.xMin + bay.xMax) * 0.5f);
                    var midY = Mathf.Round((bay.yMin + bay.yMax) * 0.5f);
                    AddRect(helper, midX - 4f, bay.yMax - 1f, midX + 4f, bay.yMax, reticleCyan);
                    AddRect(helper, midX - 4f, bay.yMin, midX + 4f, bay.yMin + 1f, reticleCyan);
                    AddRect(helper, bay.xMin, midY - 3f, bay.xMin + 1f, midY + 3f, reticleCyan);
                    AddRect(helper, bay.xMax - 1f, midY - 3f, bay.xMax, midY + 3f, reticleCyan);
                }
            }

            // Crisp boot-sheen sweep along top/bottom frame edges when revealed
            if (!reduced && sheenElapsed >= 0f && r.width >= 24 && r.height >= 12)
            {
                var t = Mathf.Clamp01(sheenElapsed / SheenDuration);
                var glintWidth = Mathf.Clamp(Mathf.Round(r.width * 0.22f), 8f, 32f);
                var span = Mathf.Max(1f, r.width - 6f - glintWidth);
                var glintAlpha = Mathf.Sin(t * Mathf.PI) * 0.85f;
                var glintColor = Color.Lerp(cyan, goldAccent, 0.35f);
                glintColor.a = glintAlpha;
                var topStart = Mathf.Round(r.xMin + 3f + span * t);
                AddRect(helper, topStart, r.yMax - 2f, topStart + glintWidth, r.yMax - 1f, glintColor);
                var botStart = Mathf.Round(r.xMax - 3f - glintWidth - span * t);
                AddRect(helper, botStart, r.yMin + 1f, botStart + glintWidth, r.yMin + 2f, glintColor);
            }
        }

        private void PopulateControlFrame(VertexHelper helper, Rect r)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            var interactable = cachedControl == null || cachedControl.IsInteractable();
            var activeSelected = !isDanger && (marked || color == theme.gold);
            var dangerSelected = isDanger && color == theme.neonCrimson;
            var focusFactor = interactable
                ? Mathf.Clamp01(Mathf.Max(activeSelected || dangerSelected ? 1f : 0f, hoverAmount))
                : 0f;
            var breath = (!reduced && interactable && (focusFactor > 0.05f || advancePrompt))
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f)
                : 0.5f;

            var frameTint = color;
            if (interactable)
            {
                if (!isDanger && hoverAmount > 0.01f && !activeSelected)
                    frameTint = Color.Lerp(frameTint, theme.gold, hoverAmount * (reduced ? 0.9f : 0.72f + 0.28f * breath));
                else if (isDanger && hoverAmount > 0.01f && !dangerSelected)
                    frameTint = Color.Lerp(frameTint, theme.neonCrimson, hoverAmount * (reduced ? 0.9f : 0.72f + 0.28f * breath));
                else if (advancePrompt && !activeSelected)
                    frameTint = Color.Lerp(frameTint, theme.gold, reduced ? 0.55f : 0.30f + 0.45f * breath);
                else if (!reduced && activeSelected)
                    frameTint = Color.Lerp(theme.gold, new Color(1f, 0.88f, 0.62f, 1f), 0.16f * breath);

                if (!reduced && pressFlash > 0.01f)
                {
                    var flashTarget = isDanger ? new Color(1f, 0.72f, 0.68f, 1f) : new Color(1f, 0.94f, 0.76f, 1f);
                    frameTint = Color.Lerp(frameTint, flashTarget, pressFlash * 0.65f);
                }
            }

            AddFrame(helper, r.xMin, r.yMin, r.xMax, r.yMax, 1f, frameTint);
            if (r.width < 12 || r.height < 10) return;

            var cyan = (Color)theme.neonCyan;
            var goldBright = (Color)new Color32(250, 217, 140, 255);
            var baseTopBevel = isDanger
                ? (Color)new Color32(232, 110, 108, 150)
                : focusFactor > 0.05f
                    ? Color.Lerp(new Color(cyan.r, cyan.g, cyan.b, 0.36f), new Color(goldBright.r, goldBright.g, goldBright.b, 0.68f), focusFactor)
                    : new Color(cyan.r, cyan.g, cyan.b, 0.36f);
            var bottomBevel = (Color)new Color32(10, 12, 18, 200);

            // Tactile bevel swap during button depression
            var pressedDown = !reduced && interactable && pressAmount > 0.25f;
            var topBevel = pressedDown ? bottomBevel : baseTopBevel;
            var finalBottomBevel = pressedDown ? new Color(goldBright.r, goldBright.g, goldBright.b, 0.42f * pressAmount) : bottomBevel;
            if (!reduced && interactable && pressFlash > 0.01f && !pressedDown)
                topBevel = Color.Lerp(topBevel, new Color(1f, 0.95f, 0.82f, 0.85f), pressFlash * 0.55f);

            AddRect(helper, r.xMin + 1f, r.yMax - 2f, r.xMax - 1f, r.yMax - 1f, topBevel);
            AddRect(helper, r.xMin + 1f, r.yMin + 1f, r.xMin + 2f, r.yMax - 2f, topBevel);
            AddRect(helper, r.xMin + 1f, r.yMin + 1f, r.xMax - 1f, r.yMin + 2f, finalBottomBevel);
            AddRect(helper, r.xMax - 2f, r.yMin + 2f, r.xMax - 1f, r.yMax - 1f, finalBottomBevel);

            var midY = Mathf.Round((r.yMin + r.yMax) * 0.5f);
            if (isDanger && r.width >= 22 && r.height >= 14)
            {
                var crimson = (Color)theme.neonCrimson;
                var arm = dangerSelected || focusFactor > 0.2f ? Mathf.Round(Mathf.Lerp(2f, 3f, focusFactor)) : 3f;
                AddCornerBrackets(helper, r, 1f, arm, crimson);
                AddRect(helper, r.xMin + 2f, midY - 2f, r.xMin + 3f, midY + 3f, crimson);
                AddRect(helper, r.xMax - 3f, midY - 2f, r.xMax - 2f, midY + 3f, crimson);
            }
            else if (focusFactor > 0.08f && r.width >= 22 && r.height >= 14)
            {
                var arm = Mathf.Round(Mathf.Lerp(1f, 3f, focusFactor));
                var cornerTint = new Color(goldBright.r, goldBright.g, goldBright.b, Mathf.Lerp(0.45f, 1f, focusFactor));
                AddCornerBrackets(helper, r, 1f, arm, cornerTint);
                var pipAlpha = Mathf.Lerp(0.49f, 0.92f + 0.08f * breath, focusFactor);
                var pipTint = new Color(cyan.r, cyan.g, cyan.b, pipAlpha);
                var pipHalf = focusFactor > 0.55f ? 2f : 1f;
                AddRect(helper, r.xMin + 2f, midY - pipHalf, r.xMin + 3f, midY + pipHalf + 1f, pipTint);
                AddRect(helper, r.xMax - 3f, midY - pipHalf, r.xMax - 2f, midY + pipHalf + 1f, pipTint);
            }
            else if (r.width >= 28 && r.height >= 16)
            {
                var idlePip = new Color(cyan.r, cyan.g, cyan.b, 0.49f);
                AddRect(helper, r.xMin + 2f, midY - 1f, r.xMin + 3f, midY + 2f, idlePip);
                AddRect(helper, r.xMax - 3f, midY - 1f, r.xMax - 2f, midY + 2f, idlePip);
            }

            // Dialogue advance breathing indicator pip when line reveal finishes
            if (advancePrompt && interactable && r.width >= 24 && r.height >= 14)
            {
                var bob = reduced ? 0f : Mathf.Round(Mathf.Sin(Time.unscaledTime * 5f));
                var pipColor = Color.Lerp(goldBright, cyan, reduced ? 0.25f : 0.2f + 0.3f * breath);
                pipColor.a = reduced ? 0.85f : 0.55f + 0.45f * breath;
                AddRect(helper, r.xMax - 6f, midY - 1f + bob, r.xMax - 4f, midY + 1f + bob, pipColor);
            }

            // Crisp top-edge shimmer on hovered/booted interactive buttons
            if (!reduced && interactable && r.width >= 24 && r.height >= 12)
            {
                if (sheenElapsed >= 0f)
                {
                    var t = Mathf.Clamp01(sheenElapsed / SheenDuration);
                    var width = Mathf.Clamp(Mathf.Round(r.width * 0.28f), 6f, 20f);
                    var span = Mathf.Max(1f, r.width - 4f - width);
                    var sx = Mathf.Round(r.xMin + 2f + span * t);
                    var glint = new Color(1f, 0.94f, 0.76f, Mathf.Sin(t * Mathf.PI) * 0.85f);
                    AddRect(helper, sx, r.yMax - 1f, sx + width, r.yMax, glint);
                }
                else if (hoverAmount > 0.15f)
                {
                    var sweep = Mathf.Repeat(Time.unscaledTime * 0.85f, 1f);
                    var width = Mathf.Clamp(Mathf.Round(r.width * 0.18f), 4f, 14f);
                    var span = Mathf.Max(1f, r.width - 4f - width);
                    var sx = Mathf.Round(r.xMin + 2f + span * sweep);
                    var glint = Color.Lerp(cyan, goldBright, 0.5f);
                    glint.a = 0.45f * hoverAmount;
                    AddRect(helper, sx, r.yMax - 1f, sx + width, r.yMax, glint);
                }
            }
        }

        private static void AddCornerBrackets(VertexHelper helper, Rect r, float inset, float arm, Color tint)
        {
            var left = r.xMin + inset;
            var right = r.xMax - inset;
            var bottom = r.yMin + inset;
            var top = r.yMax - inset;
            // Top-left
            AddRect(helper, left, top - 1f, left + arm, top, tint);
            AddRect(helper, left, top - arm, left + 1f, top, tint);
            // Top-right
            AddRect(helper, right - arm, top - 1f, right, top, tint);
            AddRect(helper, right - 1f, top - arm, right, top, tint);
            // Bottom-left
            AddRect(helper, left, bottom, left + arm, bottom + 1f, tint);
            AddRect(helper, left, bottom, left + 1f, bottom + arm, tint);
            // Bottom-right
            AddRect(helper, right - arm, bottom, right, bottom + 1f, tint);
            AddRect(helper, right - 1f, bottom, right, bottom + arm, tint);
        }

        private static void AddFrame(VertexHelper helper, float left, float bottom, float right, float top, float t, Color tint)
        {
            AddRect(helper, left, bottom, right, bottom + t, tint);
            AddRect(helper, left, top - t, right, top, tint);
            AddRect(helper, left, bottom + t, left + t, top - t, tint);
            AddRect(helper, right - t, bottom + t, right, top - t, tint);
        }

        private static void AddRect(VertexHelper helper, float left, float bottom, float right, float top, Color tint)
        {
            if (right <= left || top <= bottom) return;
            var i = helper.currentVertCount;
            helper.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
            helper.AddVert(new Vector3(left, top), tint, Vector2.up);
            helper.AddVert(new Vector3(right, top), tint, Vector2.one);
            helper.AddVert(new Vector3(right, bottom), tint, Vector2.right);
            helper.AddTriangle(i, i + 1, i + 2);
            helper.AddTriangle(i + 2, i + 3, i);
        }
    }
}
