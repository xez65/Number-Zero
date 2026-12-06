using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>16-bit Tang lacquer-and-bronze stepped pixel border for backroom surfaces and celadon-cyan pixel bezel for the phone terminal (zero CRT scanlines).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FormalBackroomBorder : MaskableGraphic
    {
        private const float SheenDuration = 0.28f;

        public GameUITheme theme;
        public bool phone;
        public FormalButtonTier tier = FormalButtonTier.Secondary;
        [System.NonSerialized] public float hoverAmount;
        [System.NonSerialized] public float pressAmount;
        [System.NonSerialized] public float pressFlash;

        private Selectable control;
        private Text[] labels;
        private Transform cachedParent;
        private float sheenElapsed = -1f;
        private FormalButtonTier lastTier;
        private float lastHover;
        private float lastPress;
        private float lastFlash;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            EnsureControl();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            EnsureControl();
            SetVerticesDirty();
        }

        private void EnsureControl()
        {
            var parent = transform.parent;
            if (cachedParent == parent && (control != null || parent == null)) return;
            cachedParent = parent;
            control = GetComponentInParent<Selectable>();
            labels = control != null ? control.GetComponentsInChildren<Text>(true) : System.Array.Empty<Text>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureControl();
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

        private void LateUpdate()
        {
            if (theme == null) return;
            EnsureControl();
            var eventSystem = EventSystem.current;
            var selected = control != null && eventSystem != null && eventSystem.currentSelectedGameObject == control.gameObject;
            var disabled = control != null && !control.IsInteractable();
            var next = selected
                ? (phone ? theme.neonCyan : theme.gold)
                : disabled ? theme.button : theme.border;

            var colorChanged = color != next;
            if (colorChanged) color = next;

            if (control != null)
            {
                Color labelColor;
                if (disabled)
                    labelColor = new Color(theme.secondary.r, theme.secondary.g, theme.secondary.b, 0.72f);
                else if (tier == FormalButtonTier.PrimaryCta)
                    labelColor = theme.IvoryColor;
                else if (tier == FormalButtonTier.UtilityChip && !selected && hoverAmount < 0.25f)
                    labelColor = theme.secondary;
                else
                    labelColor = theme.body;

                for (var i = 0; i < labels.Length; i++)
                    if (labels[i] != null) labels[i].color = labelColor;
            }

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
                tier != lastTier ||
                !Mathf.Approximately(hoverAmount, lastHover) ||
                !Mathf.Approximately(pressAmount, lastPress) ||
                !Mathf.Approximately(pressFlash, lastFlash);

            lastTier = tier;
            lastHover = hoverAmount;
            lastPress = pressAmount;
            lastFlash = pressFlash;

            var phoneShellIdlePulse = phone && control == null &&
                transform.parent != null && transform.parent.name == "PhoneShell";
            var continuousMotion = !GuiMotionPreferences.ReducedMotion &&
                (sheenActive ||
                 (!disabled && (hoverAmount > 0.02f || (control != null && selected))) ||
                 phoneShellIdlePulse);

            if (stateChanged || continuousMotion)
                SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            var rect = rectTransform.rect;
            if (rect.width < 2 || rect.height < 2) return;
            EnsureControl();
            if (theme == null)
            {
                Frame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, 1f, color);
                return;
            }
            if (phone)
            {
                PopulatePhone(helper, rect);
                return;
            }
            PopulateWoodRoom(helper, rect);
        }

        private void PopulatePhone(VertexHelper helper, Rect rect)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            var jade = (Color)theme.neonCyan;
            var outerInk = (Color)new Color32(10, 8, 12, 255);
            if (control == null)
            {
                SteppedFrame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, outerInk);
                if (rect.width < 12 || rect.height < 12) return;
                var jadeEdge = new Color(jade.r, jade.g, jade.b, 0.78f);
                Quad(helper, rect.xMin + 2f, rect.yMax - 2f, rect.xMax - 2f, rect.yMax - 1f, jadeEdge);
                Quad(helper, rect.xMin + 2f, rect.yMin + 1f, rect.xMax - 2f, rect.yMin + 2f, new Color(jade.r, jade.g, jade.b, 0.50f));
                Quad(helper, rect.xMin + 1f, rect.yMin + 2f, rect.xMin + 2f, rect.yMax - 2f, jadeEdge);
                Quad(helper, rect.xMax - 2f, rect.yMin + 2f, rect.xMax - 1f, rect.yMax - 2f, new Color(jade.r, jade.g, jade.b, 0.50f));
                Corners(helper, rect, 1f, 6f, jade);

                // Top-right pixel signal & battery HUD glyph ONLY inside the outer PhoneShell bezel
                if (transform.parent != null && transform.parent.name == "PhoneShell" && rect.width >= 160 && rect.height >= 48)
                {
                    var right = rect.xMax - 10f;
                    var top = rect.yMax - 6f;
                    var sigWave = reduced ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.0f);
                    var sigWave2 = reduced ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.0f - 0.9f);
                    var sigWave3 = reduced ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.0f - 1.8f);
                    Quad(helper, right - 18f, top - 2f, right - 17f, top, new Color(jade.r, jade.g, jade.b, sigWave));
                    Quad(helper, right - 15f, top - 3f, right - 14f, top, new Color(jade.r, jade.g, jade.b, sigWave2));
                    Quad(helper, right - 12f, top - 4f, right - 11f, top, new Color(jade.r, jade.g, jade.b, sigWave3));
                    Frame(helper, right - 8f, top - 4f, right, top, 1f, jade);
                    Quad(helper, right - 7f, top - 3f, right - 3f, top - 1f, theme.gold);
                    Quad(helper, right, top - 3f, right + 1f, top - 1f, jade);
                }

                DrawPanelSheen(helper, rect, jade, reduced);
                return;
            }

            var interactable = control.IsInteractable();
            var focused = color == theme.neonCyan;
            var focusFactor = interactable ? Mathf.Clamp01(Mathf.Max(focused ? 1f : 0f, hoverAmount)) : 0f;
            var breath = (!reduced && interactable && focusFactor > 0.05f)
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f)
                : 0.5f;

            var baseEdge = new Color(jade.r, jade.g, jade.b, 0.42f);
            var frameTint = interactable ? Color.Lerp(baseEdge, jade, focusFactor) : theme.button;
            if (!reduced && interactable && focused)
                frameTint = Color.Lerp(jade, new Color(0.80f, 1f, 0.96f, 1f), 0.18f * breath);
            if (!reduced && interactable && pressFlash > 0.01f)
                frameTint = Color.Lerp(frameTint, new Color(0.88f, 1f, 0.98f, 1f), pressFlash * 0.65f);

            SteppedFrame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, frameTint);
            if (rect.width >= 16 && rect.height >= 10)
            {
                var barTint = focusFactor > 0.08f
                    ? Color.Lerp(new Color(jade.r, jade.g, jade.b, 0.45f), jade, focusFactor)
                    : new Color(jade.r, jade.g, jade.b, 0.38f);
                var barWidth = focusFactor > 0.10f ? 2f : 1f;
                Quad(helper, rect.xMin + 2f, rect.yMin + 3f, rect.xMin + 2f + barWidth, rect.yMax - 3f, barTint);
                if (focusFactor > 0.08f)
                {
                    var cornerTint = new Color(jade.r, jade.g, jade.b, Mathf.Lerp(0.45f, 1f, focusFactor));
                    Corners(helper, rect, 1f, Mathf.Round(Mathf.Lerp(2f, 3f, focusFactor)), cornerTint);
                }
            }

            if (!reduced && interactable && hoverAmount > 0.15f && rect.width >= 24 && rect.height >= 12)
            {
                var sweep = Mathf.Repeat(Time.unscaledTime * 0.90f, 1f);
                var width = Mathf.Clamp(Mathf.Round(rect.width * 0.20f), 4f, 14f);
                var span = Mathf.Max(1f, rect.width - 6f - width);
                var sx = Mathf.Round(rect.xMin + 3f + span * sweep);
                Quad(helper, sx, rect.yMax - 1f, sx + width, rect.yMax, new Color(jade.r, jade.g, jade.b, 0.55f * hoverAmount));
            }
        }

        private void PopulateWoodRoom(VertexHelper helper, Rect rect)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            var outerInk = (Color)new Color32(10, 8, 12, 255);
            var bronzeLit = (Color)theme.woodBronze; // #9A7752
            var bronzeDark = (Color)theme.border;    // #6C523B
            var innerGroove = (Color)new Color32(12, 10, 16, 225);
            var amber = (Color)theme.gold;           // #E6A856
            var amberBright = (Color)new Color32(252, 222, 152, 255);
            var jade = (Color)theme.neonCyan;

            // Backroom panels: zero CRT scanlines; 16-bit Tang lacquer-and-bronze stepped woodwork frame
            if (control == null)
            {
                SteppedFrame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, outerInk);
                if (rect.width < 12 || rect.height < 12) return;

                Quad(helper, rect.xMin + 2f, rect.yMax - 2f, rect.xMax - 2f, rect.yMax - 1f, bronzeLit);
                Quad(helper, rect.xMin + 1f, rect.yMin + 2f, rect.xMin + 2f, rect.yMax - 2f, bronzeLit);
                Quad(helper, rect.xMin + 2f, rect.yMin + 1f, rect.xMax - 2f, rect.yMin + 2f, bronzeDark);
                Quad(helper, rect.xMax - 2f, rect.yMin + 2f, rect.xMax - 1f, rect.yMax - 2f, bronzeDark);

                if (rect.width >= 16 && rect.height >= 14)
                {
                    Quad(helper, rect.xMin + 2f, rect.yMax - 3f, rect.xMax - 2f, rect.yMax - 2f, new Color(amber.r, amber.g, amber.b, 0.24f));
                    Quad(helper, rect.xMin + 2f, rect.yMin + 2f, rect.xMax - 2f, rect.yMin + 3f, innerGroove);
                    Quad(helper, rect.xMin + 2f, rect.yMin + 3f, rect.xMin + 3f, rect.yMax - 3f, innerGroove);
                    Quad(helper, rect.xMax - 3f, rect.yMin + 3f, rect.xMax - 2f, rect.yMax - 3f, innerGroove);
                }

                if (rect.width >= 48 && rect.height >= 26)
                {
                    AddTangCornerFret(helper, rect, bronzeLit, amber, outerInk);
                    if (rect.width >= 160 && rect.height >= 40)
                    {
                        var mid = Mathf.Round((rect.xMin + rect.xMax) * 0.5f);
                        Quad(helper, mid - 9f, rect.yMax - 2f, mid + 9f, rect.yMax - 1f, bronzeLit);
                        Quad(helper, mid - 5f, rect.yMax - 2f, mid + 5f, rect.yMax - 1f, amber);
                        Quad(helper, mid - 1f, rect.yMax - 2f, mid + 1f, rect.yMax - 1f, jade);
                        Quad(helper, mid - 9f, rect.yMin + 1f, mid + 9f, rect.yMin + 2f, bronzeLit);
                        Quad(helper, mid - 5f, rect.yMin + 1f, mid + 5f, rect.yMin + 2f, amber);
                        Quad(helper, mid - 1f, rect.yMin + 1f, mid + 1f, rect.yMin + 2f, jade);
                    }
                }
                else if (rect.width >= 20 && rect.height >= 14)
                {
                    Corners(helper, rect, 1f, 3f, amber);
                }

                DrawPanelSheen(helper, rect, Color.Lerp(amber, theme.IvoryColor, 0.35f), reduced);
                return;
            }

            // Interactive backroom controls (3-tier hierarchy)
            var interactable = control.IsInteractable();
            var focused = color == theme.gold;
            var focusFactor = interactable ? Mathf.Clamp01(Mathf.Max(focused ? 1f : 0f, hoverAmount)) : 0f;
            var breath = (!reduced && interactable && focusFactor > 0.05f)
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f)
                : 0.5f;

            Color frameTint;
            if (tier == FormalButtonTier.PrimaryCta)
            {
                frameTint = interactable
                    ? Color.Lerp(new Color32(126, 44, 38, 255), amber, focusFactor * 0.85f)
                    : bronzeDark;
                if (!reduced && interactable && (focused || focusFactor > 0.2f))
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
                if (!reduced && interactable && focused)
                    frameTint = Color.Lerp(amber, amberBright, 0.18f * breath);
            }

            if (!reduced && interactable && pressFlash > 0.01f)
                frameTint = Color.Lerp(frameTint, new Color(1f, 0.95f, 0.80f, 1f), pressFlash * 0.65f);

            SteppedFrame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, frameTint);
            if (rect.width < 12 || rect.height < 10) return;

            var pressedDown = !reduced && interactable && pressAmount > 0.25f;
            Color baseTopBevel;
            Color baseBottomBevel;
            if (tier == FormalButtonTier.PrimaryCta)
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
            Quad(helper, rect.xMin + 2f, rect.yMax - 2f, rect.xMax - 2f, rect.yMax - 1f, topBevel);
            Quad(helper, rect.xMin + 1f, rect.yMin + 2f, rect.xMin + 2f, rect.yMax - 2f, topBevel);
            Quad(helper, rect.xMin + 2f, rect.yMin + 1f, rect.xMax - 2f, rect.yMin + 2f, bottomBevel);
            Quad(helper, rect.xMax - 2f, rect.yMin + 2f, rect.xMax - 1f, rect.yMax - 2f, bottomBevel);

            var midY = Mathf.Round((rect.yMin + rect.yMax) * 0.5f);
            if (tier == FormalButtonTier.PrimaryCta && rect.width >= 24 && rect.height >= 14)
            {
                var rivetColor = interactable ? Color.Lerp(amber, amberBright, focusFactor) : bronzeDark;
                var arm = focusFactor > 0.12f ? Mathf.Round(Mathf.Lerp(2f, 4f, focusFactor)) : 2f;
                Corners(helper, rect, 1f, arm, rivetColor);
                if (rect.width >= 60 && interactable)
                {
                    var pip = new Color(amberBright.r, amberBright.g, amberBright.b, Mathf.Lerp(0.65f, 1f, focusFactor));
                    Quad(helper, rect.xMin + 4f, midY - 1f, rect.xMin + 6f, midY + 1f, pip);
                    Quad(helper, rect.xMax - 6f, midY - 1f, rect.xMax - 4f, midY + 1f, pip);
                }
            }
            else if (tier == FormalButtonTier.UtilityChip)
            {
                if (focusFactor > 0.10f && rect.width >= 20 && rect.height >= 12)
                    Corners(helper, rect, 1f, 2f, amber);
            }
            else
            {
                if (focusFactor > 0.08f && rect.width >= 22 && rect.height >= 14)
                {
                    var railColor = new Color(amber.r, amber.g, amber.b, Mathf.Lerp(0.55f, 1f, focusFactor));
                    Quad(helper, rect.xMin + 2f, rect.yMin + 3f, rect.xMin + 4f, rect.yMax - 3f, railColor);
                    Quad(helper, rect.xMin + 2f, rect.yMax - 4f, rect.xMin + 4f, rect.yMax - 3f, amberBright);
                    var cornerTint = new Color(amberBright.r, amberBright.g, amberBright.b, Mathf.Lerp(0.50f, 1f, focusFactor));
                    Corners(helper, rect, 1f, Mathf.Round(Mathf.Lerp(2f, 3f, focusFactor)), cornerTint);
                }
                else if (rect.width >= 24 && rect.height >= 14)
                {
                    var rivet = new Color(bronzeLit.r, bronzeLit.g, bronzeLit.b, 0.60f);
                    Quad(helper, rect.xMin + 2f, rect.yMax - 3f, rect.xMin + 3f, rect.yMax - 2f, rivet);
                    Quad(helper, rect.xMax - 3f, rect.yMax - 3f, rect.xMax - 2f, rect.yMax - 2f, rivet);
                    Quad(helper, rect.xMin + 2f, rect.yMin + 2f, rect.xMin + 3f, rect.yMin + 3f, rivet);
                    Quad(helper, rect.xMax - 3f, rect.yMin + 2f, rect.xMax - 2f, rect.yMin + 3f, rivet);
                }
            }
        }

        private void DrawPanelSheen(VertexHelper helper, Rect rect, Color glintBase, bool reduced)
        {
            if (reduced || sheenElapsed < 0f || rect.width < 24 || rect.height < 12) return;
            var t = Mathf.Clamp01(sheenElapsed / SheenDuration);
            var glintWidth = Mathf.Clamp(Mathf.Round(rect.width * 0.20f), 8f, 28f);
            var span = Mathf.Max(1f, rect.width - 8f - glintWidth);
            var sx = Mathf.Round(rect.xMin + 4f + span * t);
            var glint = new Color(glintBase.r, glintBase.g, glintBase.b, Mathf.Sin(t * Mathf.PI) * 0.80f);
            Quad(helper, sx, rect.yMax - 2f, sx + glintWidth, rect.yMax - 1f, glint);
        }

        private static void AddTangCornerFret(VertexHelper helper, Rect r, Color bronze, Color amber, Color ink)
        {
            const float arm = 6f;
            var l = r.xMin + 1f;
            var rt = r.xMax - 1f;
            var b = r.yMin + 1f;
            var t = r.yMax - 1f;

            Quad(helper, l + 1f, t - 1f, l + arm, t, bronze);
            Quad(helper, l, t - arm, l + 1f, t - 1f, bronze);
            Quad(helper, l + 1f, t - 3f, l + 3f, t - 1f, amber);
            Quad(helper, l + 3f, t - 4f, l + 4f, t - 3f, bronze);
            Quad(helper, l + 2f, t - 2f, l + 3f, t - 1f, ink);

            Quad(helper, rt - arm, t - 1f, rt - 1f, t, bronze);
            Quad(helper, rt - 1f, t - arm, rt, t - 1f, bronze);
            Quad(helper, rt - 3f, t - 3f, rt - 1f, t - 1f, amber);
            Quad(helper, rt - 4f, t - 4f, rt - 3f, t - 3f, bronze);
            Quad(helper, rt - 3f, t - 2f, rt - 2f, t - 1f, ink);

            Quad(helper, l + 1f, b, l + arm, b + 1f, bronze);
            Quad(helper, l, b + 1f, l + 1f, b + arm, bronze);
            Quad(helper, l + 1f, b + 1f, l + 3f, b + 3f, amber);
            Quad(helper, l + 3f, b + 3f, l + 4f, b + 4f, bronze);
            Quad(helper, l + 2f, b + 1f, l + 3f, b + 2f, ink);

            Quad(helper, rt - arm, b, rt - 1f, b + 1f, bronze);
            Quad(helper, rt - 1f, b + 1f, rt, b + arm, bronze);
            Quad(helper, rt - 3f, b + 1f, rt - 1f, b + 3f, amber);
            Quad(helper, rt - 4f, b + 3f, rt - 3f, b + 4f, bronze);
            Quad(helper, rt - 3f, b + 1f, rt - 2f, b + 2f, ink);
        }

        private static void SteppedFrame(VertexHelper helper, float left, float bottom, float right, float top, Color tint)
        {
            if (right - left < 6f || top - bottom < 6f)
            {
                Frame(helper, left, bottom, right, top, 1f, tint);
                return;
            }
            Quad(helper, left + 1f, top - 1f, right - 1f, top, tint);
            Quad(helper, left + 1f, bottom, right - 1f, bottom + 1f, tint);
            Quad(helper, left, bottom + 1f, left + 1f, top - 1f, tint);
            Quad(helper, right - 1f, bottom + 1f, right, top - 1f, tint);
            Quad(helper, left + 1f, top - 2f, left + 2f, top - 1f, tint);
            Quad(helper, right - 2f, top - 2f, right - 1f, top - 1f, tint);
            Quad(helper, left + 1f, bottom + 1f, left + 2f, bottom + 2f, tint);
            Quad(helper, right - 2f, bottom + 1f, right - 1f, bottom + 2f, tint);
        }

        private static void Corners(VertexHelper helper, Rect r, float inset, float arm, Color tint)
        {
            var left = r.xMin + inset;
            var right = r.xMax - inset;
            var bottom = r.yMin + inset;
            var top = r.yMax - inset;
            Quad(helper, left, top - 1f, left + arm, top, tint);
            Quad(helper, left, top - arm, left + 1f, top, tint);
            Quad(helper, right - arm, top - 1f, right, top, tint);
            Quad(helper, right - 1f, top - arm, right, top, tint);
            Quad(helper, left, bottom, left + arm, bottom + 1f, tint);
            Quad(helper, left, bottom, left + 1f, bottom + arm, tint);
            Quad(helper, right - arm, bottom, right, bottom + 1f, tint);
            Quad(helper, right - 1f, bottom, right, bottom + arm, tint);
        }

        private static void Frame(VertexHelper helper, float left, float bottom, float right, float top, float t, Color tint)
        {
            Quad(helper, left, bottom, right, bottom + t, tint);
            Quad(helper, left, top - t, right, top, tint);
            Quad(helper, left, bottom + t, left + t, top - t, tint);
            Quad(helper, right - t, bottom + t, right, top - t, tint);
        }

        private static void Quad(VertexHelper helper, float left, float bottom, float right, float top, Color tint)
        {
            if (right <= left || top <= bottom) return;
            var first = helper.currentVertCount;
            helper.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
            helper.AddVert(new Vector3(left, top), tint, Vector2.up);
            helper.AddVert(new Vector3(right, top), tint, Vector2.one);
            helper.AddVert(new Vector3(right, bottom), tint, Vector2.right);
            helper.AddTriangle(first, first + 1, first + 2);
            helper.AddTriangle(first + 2, first + 3, first);
        }
    }
}
