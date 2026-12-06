using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Visual hierarchy tier for interactive controls within the pixelated Cyber-Tang theme.</summary>
    public enum FormalButtonTier
    {
        Secondary = 0,
        PrimaryCta = 1,
        UtilityChip = 2
    }

    /// <summary>A handcrafted 16-bit Tang lacquer-and-bronze stepped pixel border; animated states never mutate layout or semantic color.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FormalPixelBorder : MaskableGraphic
    {
        private const float SheenDuration = 0.28f;

        public GameUITheme theme;
        public bool marked;
        public bool viewfinder;
        public bool plaque;
        public FormalButtonTier tier = FormalButtonTier.Secondary;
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
        private FormalButtonTier lastTier;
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
            {
                if (disabled)
                {
                    cachedLabel.color = new Color(theme.secondary.r, theme.secondary.g, theme.secondary.b, 0.72f);
                }
                else if (tier == FormalButtonTier.PrimaryCta)
                {
                    cachedLabel.color = theme.IvoryColor;
                }
                else if (tier == FormalButtonTier.UtilityChip && !selected && hoverAmount < 0.25f)
                {
                    cachedLabel.color = theme.secondary;
                }
                else
                {
                    cachedLabel.color = theme.body;
                }
            }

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
                tier != lastTier ||
                !Mathf.Approximately(hoverAmount, lastHover) ||
                !Mathf.Approximately(pressAmount, lastPress) ||
                !Mathf.Approximately(pressFlash, lastFlash);

            lastMarked = marked;
            lastAdvancePrompt = advancePrompt;
            lastTier = tier;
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
            var outerInk = (Color)new Color32(10, 8, 12, 255);
            var bronzeLit = (Color)theme.woodBronze; // #9A7752
            var bronzeDark = (Color)new Color32(108, 82, 59, 255); // #6C523B
            var innerGroove = (Color)new Color32(12, 10, 16, 225);
            var amber = (Color)theme.gold; // #E6A856
            var amberSoft = new Color(amber.r, amber.g, amber.b, 0.24f);
            var jade = (Color)theme.neonCyan; // #63C7C1

            // 1. 1px stepped-notch pixel ink outline (16-bit chamfered corners)
            AddSteppedFrame(helper, r.xMin, r.yMin, r.xMax, r.yMax, outerInk);
            if (r.width < 8 || r.height < 8) return;

            // 2. Sculpted Tang burnished-bronze pixel molding (lit top/left, shadowed bottom/right)
            var frameLit = color == theme.border ? bronzeLit : color;
            var frameShade = color == theme.border ? bronzeDark : Color.Lerp(color, outerInk, 0.35f);
            AddRect(helper, r.xMin + 2f, r.yMax - 2f, r.xMax - 2f, r.yMax - 1f, frameLit);
            AddRect(helper, r.xMin + 1f, r.yMin + 2f, r.xMin + 2f, r.yMax - 2f, frameLit);
            AddRect(helper, r.xMin + 2f, r.yMin + 1f, r.xMax - 2f, r.yMin + 2f, frameShade);
            AddRect(helper, r.xMax - 2f, r.yMin + 2f, r.xMax - 1f, r.yMax - 2f, frameShade);

            // 3. Inner recessed dark lacquer groove + delicate warm top rim
            if (r.width >= 16 && r.height >= 14)
            {
                AddRect(helper, r.xMin + 2f, r.yMax - 3f, r.xMax - 2f, r.yMax - 2f, amberSoft);
                AddRect(helper, r.xMin + 2f, r.yMin + 2f, r.xMax - 2f, r.yMin + 3f, innerGroove);
                AddRect(helper, r.xMin + 2f, r.yMin + 3f, r.xMin + 3f, r.yMax - 3f, innerGroove);
                AddRect(helper, r.xMax - 3f, r.yMin + 3f, r.xMax - 2f, r.yMax - 3f, innerGroove);
            }

            // 4. Pixelated Tang fretwork L-corner ornaments & copper studs (回纹铜角)
            if (r.width >= 48 && r.height >= 26)
            {
                AddTangCornerFret(helper, r, bronzeLit, amber, outerInk);

                // Centered pixelated bronze clasp with a subtle 1px celadon-jade jewel on large panels
                if (r.width >= 160 && r.height >= 40)
                {
                    var mid = Mathf.Round((r.xMin + r.xMax) * 0.5f);
                    // Top clasp
                    AddRect(helper, mid - 9f, r.yMax - 2f, mid + 9f, r.yMax - 1f, bronzeLit);
                    AddRect(helper, mid - 5f, r.yMax - 2f, mid + 5f, r.yMax - 1f, amber);
                    AddRect(helper, mid - 1f, r.yMax - 2f, mid + 1f, r.yMax - 1f, jade);
                    AddRect(helper, mid - 3f, r.yMax - 3f, mid + 3f, r.yMax - 2f, outerInk);
                    // Bottom clasp
                    AddRect(helper, mid - 9f, r.yMin + 1f, mid + 9f, r.yMin + 2f, bronzeLit);
                    AddRect(helper, mid - 5f, r.yMin + 1f, mid + 5f, r.yMin + 2f, amber);
                    AddRect(helper, mid - 1f, r.yMin + 1f, mid + 1f, r.yMin + 2f, jade);
                }
            }
            else if (r.width >= 20 && r.height >= 14)
            {
                AddCornerBrackets(helper, r, 1f, 3f, amber);
            }

            // 5. Optional Tang plaque inlay detail
            if (plaque && r.width >= 120 && r.height >= 48)
            {
                var pulse = reduced ? 1f : 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 2.0f);
                var cinnabar = theme.CinnabarColor;
                cinnabar.a *= pulse;
                var insetRect = new Rect(r.xMin + 4f, r.yMin + 4f, r.width - 8f, r.height - 8f);
                AddFrame(helper, insetRect.xMin, insetRect.yMin, insetRect.xMax, insetRect.yMax, 1f,
                    new Color(amber.r, amber.g, amber.b, 0.30f));
                AddRect(helper, r.xMin + 5f, r.yMin + 8f, r.xMin + 6f, r.yMax - 8f, cinnabar);
                AddRect(helper, r.xMax - 6f, r.yMin + 8f, r.xMax - 5f, r.yMax - 8f, cinnabar);
            }

            // 6. Observation bay optical Tang-lattice viewfinder reticle
            if (viewfinder && r.width >= 120 && r.height >= 120)
            {
                var bay = Rect.MinMaxRect(r.xMin + 10f, r.yMin + 14f, r.xMax - 10f, r.yMax - 54f);
                if (bay.width >= 40f && bay.height >= 40f)
                {
                    var optic = reduced ? 0.55f : 0.44f + 0.24f * Mathf.Sin(Time.unscaledTime * 2.2f);
                    var reticleJade = new Color(jade.r, jade.g, jade.b, optic);
                    var reticleGold = new Color(amber.r, amber.g, amber.b, optic + 0.14f);
                    AddCornerBrackets(helper, bay, 0f, 8f, reticleJade);
                    AddCornerBrackets(helper, bay, 2f, 3f, reticleGold);
                    var midX = Mathf.Round((bay.xMin + bay.xMax) * 0.5f);
                    var midY = Mathf.Round((bay.yMin + bay.yMax) * 0.5f);
                    AddRect(helper, midX - 4f, bay.yMax - 1f, midX + 4f, bay.yMax, reticleJade);
                    AddRect(helper, midX - 4f, bay.yMin, midX + 4f, bay.yMin + 1f, reticleJade);
                    AddRect(helper, bay.xMin, midY - 3f, bay.xMin + 1f, midY + 3f, reticleJade);
                    AddRect(helper, bay.xMax - 1f, midY - 3f, bay.xMax, midY + 3f, reticleJade);
                }
            }

            // 7. Crisp warm-gold boot sheen along top/bottom frame edges when revealed
            if (!reduced && sheenElapsed >= 0f && r.width >= 24 && r.height >= 12)
            {
                var t = Mathf.Clamp01(sheenElapsed / SheenDuration);
                var glintWidth = Mathf.Clamp(Mathf.Round(r.width * 0.20f), 8f, 28f);
                var span = Mathf.Max(1f, r.width - 8f - glintWidth);
                var glintAlpha = Mathf.Sin(t * Mathf.PI) * 0.80f;
                var glintColor = Color.Lerp(amber, theme.IvoryColor, 0.35f);
                glintColor.a = glintAlpha;
                var topStart = Mathf.Round(r.xMin + 4f + span * t);
                AddRect(helper, topStart, r.yMax - 2f, topStart + glintWidth, r.yMax - 1f, glintColor);
                var botStart = Mathf.Round(r.xMax - 4f - glintWidth - span * t);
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
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f)
                : 0.5f;

            var outerInk = (Color)new Color32(10, 8, 12, 255);
            var bronzeLit = (Color)theme.woodBronze;
            var bronzeDark = (Color)theme.border;
            var amber = (Color)theme.gold;
            var amberBright = (Color)new Color32(252, 222, 152, 255);
            var jade = (Color)theme.neonCyan;

            // Compute tier-specific stepped pixel outline color
            Color frameTint;
            if (isDanger)
            {
                frameTint = color;
                if (interactable && hoverAmount > 0.01f && !dangerSelected)
                    frameTint = Color.Lerp(frameTint, theme.neonCrimson, hoverAmount * (reduced ? 0.9f : 0.75f + 0.25f * breath));
            }
            else if (tier == FormalButtonTier.PrimaryCta)
            {
                frameTint = interactable
                    ? Color.Lerp(new Color32(126, 44, 38, 255), amber, focusFactor * 0.85f)
                    : bronzeDark;
                if (!reduced && interactable && (activeSelected || focusFactor > 0.2f))
                    frameTint = Color.Lerp(frameTint, amberBright, 0.22f * breath);
            }
            else if (tier == FormalButtonTier.UtilityChip)
            {
                var idleChip = new Color(bronzeDark.r, bronzeDark.g, bronzeDark.b, 0.76f);
                frameTint = interactable
                    ? Color.Lerp(idleChip, amber, focusFactor)
                    : new Color(bronzeDark.r, bronzeDark.g, bronzeDark.b, 0.42f);
            }
            else
            {
                frameTint = interactable
                    ? Color.Lerp(bronzeDark, amber, focusFactor)
                    : new Color(bronzeDark.r, bronzeDark.g, bronzeDark.b, 0.50f);
                if (!reduced && interactable && activeSelected)
                    frameTint = Color.Lerp(amber, amberBright, 0.18f * breath);
            }

            if (!reduced && interactable && pressFlash > 0.01f)
            {
                var flashTarget = isDanger ? new Color(1f, 0.72f, 0.68f, 1f) : new Color(1f, 0.95f, 0.80f, 1f);
                frameTint = Color.Lerp(frameTint, flashTarget, pressFlash * 0.65f);
            }

            // 1. Stepped-notch pixel outline
            AddSteppedFrame(helper, r.xMin, r.yMin, r.xMax, r.yMax, frameTint);
            if (r.width < 12 || r.height < 10) return;

            // 2. Sculpted 16-bit bevel inside the stepped pixel border
            var pressedDown = !reduced && interactable && pressAmount > 0.25f;
            Color baseTopBevel;
            Color baseBottomBevel;
            if (isDanger)
            {
                baseTopBevel = new Color32(238, 120, 114, 165);
                baseBottomBevel = new Color32(36, 10, 12, 210);
            }
            else if (tier == FormalButtonTier.PrimaryCta)
            {
                baseTopBevel = interactable
                    ? Color.Lerp(new Color32(236, 152, 114, 195), new Color(amberBright.r, amberBright.g, amberBright.b, 0.92f), focusFactor)
                    : new Color32(80, 68, 64, 120);
                baseBottomBevel = new Color32(72, 20, 18, 225);
            }
            else if (tier == FormalButtonTier.UtilityChip)
            {
                baseTopBevel = Color.Lerp(new Color(bronzeLit.r, bronzeLit.g, bronzeLit.b, 0.18f), new Color(amber.r, amber.g, amber.b, 0.45f), focusFactor);
                baseBottomBevel = new Color32(10, 8, 14, 180);
            }
            else
            {
                baseTopBevel = Color.Lerp(new Color(bronzeLit.r, bronzeLit.g, bronzeLit.b, 0.34f), new Color(amberBright.r, amberBright.g, amberBright.b, 0.68f), focusFactor);
                baseBottomBevel = new Color32(10, 8, 14, 210);
            }

            var topBevel = pressedDown ? outerInk : baseTopBevel;
            var bottomBevel = pressedDown ? new Color(amberBright.r, amberBright.g, amberBright.b, 0.38f * pressAmount) : baseBottomBevel;
            if (!reduced && interactable && pressFlash > 0.01f && !pressedDown)
                topBevel = Color.Lerp(topBevel, new Color(1f, 0.95f, 0.82f, 0.88f), pressFlash * 0.55f);

            AddRect(helper, r.xMin + 2f, r.yMax - 2f, r.xMax - 2f, r.yMax - 1f, topBevel);
            AddRect(helper, r.xMin + 1f, r.yMin + 2f, r.xMin + 2f, r.yMax - 2f, topBevel);
            AddRect(helper, r.xMin + 2f, r.yMin + 1f, r.xMax - 2f, r.yMin + 2f, bottomBevel);
            AddRect(helper, r.xMax - 2f, r.yMin + 2f, r.xMax - 1f, r.yMax - 2f, bottomBevel);

            var midY = Mathf.Round((r.yMin + r.yMax) * 0.5f);

            // 3. Tier-specific pixel craft accents & unmistakable focus bar
            if (isDanger && r.width >= 22 && r.height >= 14)
            {
                var crimson = (Color)theme.neonCrimson;
                AddCornerBrackets(helper, r, 1f, 3f, crimson);
                AddRect(helper, r.xMin + 2f, r.yMin + 3f, r.xMin + 4f, r.yMax - 3f, crimson);
            }
            else if (tier == FormalButtonTier.PrimaryCta && r.width >= 24 && r.height >= 14)
            {
                // Carved cinnabar seal rivets at all 4 inner corners; expand to stepped amber brackets on focus
                var rivetColor = interactable ? Color.Lerp(amber, amberBright, focusFactor) : bronzeDark;
                var arm = focusFactor > 0.12f ? Mathf.Round(Mathf.Lerp(2f, 4f, focusFactor)) : 2f;
                AddCornerBrackets(helper, r, 1f, arm, rivetColor);
                // Delicate symmetric amber seal diamonds on left & right inner edges
                if (r.width >= 60 && interactable)
                {
                    var pipA = Mathf.Lerp(0.65f, 1f, focusFactor);
                    var pip = new Color(amberBright.r, amberBright.g, amberBright.b, pipA);
                    AddRect(helper, r.xMin + 4f, midY - 1f, r.xMin + 6f, midY + 1f, pip);
                    AddRect(helper, r.xMax - 6f, midY - 1f, r.xMax - 4f, midY + 1f, pip);
                }
            }
            else if (tier == FormalButtonTier.UtilityChip)
            {
                if (focusFactor > 0.10f && r.width >= 20 && r.height >= 12)
                {
                    AddCornerBrackets(helper, r, 1f, 2f, amber);
                }
            }
            else
            {
                // Secondary Tile: crisp 2px Lantern Amber vertical focus rail on left edge + stepped corner dots
                if (focusFactor > 0.08f && r.width >= 22 && r.height >= 14)
                {
                    var railColor = new Color(amber.r, amber.g, amber.b, Mathf.Lerp(0.55f, 1f, focusFactor));
                    AddRect(helper, r.xMin + 2f, r.yMin + 3f, r.xMin + 4f, r.yMax - 3f, railColor);
                    AddRect(helper, r.xMin + 2f, r.yMax - 4f, r.xMin + 4f, r.yMax - 3f, amberBright);

                    var arm = Mathf.Round(Mathf.Lerp(2f, 3f, focusFactor));
                    var cornerTint = new Color(amberBright.r, amberBright.g, amberBright.b, Mathf.Lerp(0.50f, 1f, focusFactor));
                    AddCornerBrackets(helper, r, 1f, arm, cornerTint);

                    // Compact ingredient/selection tile diamond seal in top-right corner when marked
                    if (marked && r.width <= 90 && r.height >= 24)
                    {
                        AddRect(helper, r.xMax - 5f, r.yMax - 5f, r.xMax - 3f, r.yMax - 3f, amberBright);
                    }
                }
                else if (r.width >= 24 && r.height >= 14)
                {
                    // Subtle resting antique bronze corner rivets (zero noisy cyan pips)
                    var rivet = new Color(bronzeLit.r, bronzeLit.g, bronzeLit.b, 0.60f);
                    AddRect(helper, r.xMin + 2f, r.yMax - 3f, r.xMin + 3f, r.yMax - 2f, rivet);
                    AddRect(helper, r.xMax - 3f, r.yMax - 3f, r.xMax - 2f, r.yMax - 2f, rivet);
                    AddRect(helper, r.xMin + 2f, r.yMin + 2f, r.xMin + 3f, r.yMin + 3f, rivet);
                    AddRect(helper, r.xMax - 3f, r.yMin + 2f, r.xMax - 2f, r.yMin + 3f, rivet);
                }
            }

            // 4. Dialogue advance breathing pixel pip when line reveal completes
            if (advancePrompt && interactable && r.width >= 24 && r.height >= 14)
            {
                var bob = reduced ? 0f : Mathf.Round(Mathf.Sin(Time.unscaledTime * 5f));
                var pipColor = Color.Lerp(amberBright, jade, reduced ? 0.2f : 0.15f + 0.25f * breath);
                pipColor.a = reduced ? 0.90f : 0.60f + 0.40f * breath;
                AddRect(helper, r.xMax - 7f, midY - 1f + bob, r.xMax - 5f, midY + 1f + bob, pipColor);
            }

            // 5. Crisp warm-gold top-edge shimmer on hovered/booted interactive buttons
            if (!reduced && interactable && r.width >= 24 && r.height >= 12)
            {
                if (sheenElapsed >= 0f)
                {
                    var t = Mathf.Clamp01(sheenElapsed / SheenDuration);
                    var width = Mathf.Clamp(Mathf.Round(r.width * 0.26f), 6f, 20f);
                    var span = Mathf.Max(1f, r.width - 6f - width);
                    var sx = Mathf.Round(r.xMin + 3f + span * t);
                    var glint = new Color(1f, 0.95f, 0.78f, Mathf.Sin(t * Mathf.PI) * 0.85f);
                    AddRect(helper, sx, r.yMax - 1f, sx + width, r.yMax, glint);
                }
                else if (hoverAmount > 0.15f)
                {
                    var sweep = Mathf.Repeat(Time.unscaledTime * 0.78f, 1f);
                    var width = Mathf.Clamp(Mathf.Round(r.width * 0.16f), 4f, 14f);
                    var span = Mathf.Max(1f, r.width - 6f - width);
                    var sx = Mathf.Round(r.xMin + 3f + span * sweep);
                    var glint = new Color(amberBright.r, amberBright.g, amberBright.b, 0.48f * hoverAmount);
                    AddRect(helper, sx, r.yMax - 1f, sx + width, r.yMax, glint);
                }
            }
        }

        private static void AddTangCornerFret(VertexHelper helper, Rect r, Color bronze, Color amber, Color ink)
        {
            const float arm = 6f;
            var l = r.xMin + 1f;
            var rt = r.xMax - 1f;
            var b = r.yMin + 1f;
            var t = r.yMax - 1f;

            // Top-left Tang stepped fretwork + 2x2 amber stud
            AddRect(helper, l + 1f, t - 1f, l + arm, t, bronze);
            AddRect(helper, l, t - arm, l + 1f, t - 1f, bronze);
            AddRect(helper, l + 1f, t - 3f, l + 3f, t - 1f, amber);
            AddRect(helper, l + 3f, t - 4f, l + 4f, t - 3f, bronze);
            AddRect(helper, l + 2f, t - 2f, l + 3f, t - 1f, ink);

            // Top-right
            AddRect(helper, rt - arm, t - 1f, rt - 1f, t, bronze);
            AddRect(helper, rt - 1f, t - arm, rt, t - 1f, bronze);
            AddRect(helper, rt - 3f, t - 3f, rt - 1f, t - 1f, amber);
            AddRect(helper, rt - 4f, t - 4f, rt - 3f, t - 3f, bronze);
            AddRect(helper, rt - 3f, t - 2f, rt - 2f, t - 1f, ink);

            // Bottom-left
            AddRect(helper, l + 1f, b, l + arm, b + 1f, bronze);
            AddRect(helper, l, b + 1f, l + 1f, b + arm, bronze);
            AddRect(helper, l + 1f, b + 1f, l + 3f, b + 3f, amber);
            AddRect(helper, l + 3f, b + 3f, l + 4f, b + 4f, bronze);
            AddRect(helper, l + 2f, b + 1f, l + 3f, b + 2f, ink);

            // Bottom-right
            AddRect(helper, rt - arm, b, rt - 1f, b + 1f, bronze);
            AddRect(helper, rt - 1f, b + 1f, rt, b + arm, bronze);
            AddRect(helper, rt - 3f, b + 1f, rt - 1f, b + 3f, amber);
            AddRect(helper, rt - 4f, b + 3f, rt - 3f, b + 4f, bronze);
            AddRect(helper, rt - 3f, b + 1f, rt - 2f, b + 2f, ink);
        }

        private static void AddSteppedFrame(VertexHelper helper, float left, float bottom, float right, float top, Color tint)
        {
            if (right - left < 6f || top - bottom < 6f)
            {
                AddFrame(helper, left, bottom, right, top, 1f, tint);
                return;
            }
            // Chamfered 1px pixel-notched outer frame
            AddRect(helper, left + 1f, top - 1f, right - 1f, top, tint);
            AddRect(helper, left + 1f, bottom, right - 1f, bottom + 1f, tint);
            AddRect(helper, left, bottom + 1f, left + 1f, top - 1f, tint);
            AddRect(helper, right - 1f, bottom + 1f, right, top - 1f, tint);
            // 4 inner corner step pixels sealing the diagonal pixel notch
            AddRect(helper, left + 1f, top - 2f, left + 2f, top - 1f, tint);
            AddRect(helper, right - 2f, top - 2f, right - 1f, top - 1f, tint);
            AddRect(helper, left + 1f, bottom + 1f, left + 2f, bottom + 2f, tint);
            AddRect(helper, right - 2f, bottom + 1f, right - 1f, bottom + 2f, tint);
        }

        private static void AddCornerBrackets(VertexHelper helper, Rect r, float inset, float arm, Color tint)
        {
            var left = r.xMin + inset;
            var right = r.xMax - inset;
            var bottom = r.yMin + inset;
            var top = r.yMax - inset;
            AddRect(helper, left, top - 1f, left + arm, top, tint);
            AddRect(helper, left, top - arm, left + 1f, top, tint);
            AddRect(helper, right - arm, top - 1f, right, top, tint);
            AddRect(helper, right - 1f, top - arm, right, top, tint);
            AddRect(helper, left, bottom, left + arm, bottom + 1f, tint);
            AddRect(helper, left, bottom, left + 1f, bottom + arm, tint);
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
