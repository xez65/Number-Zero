using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Pixel border differentiating Chang'an wood backroom surfaces from the cyber-cyan phone terminal.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FormalBackroomBorder : MaskableGraphic
    {
        private const float SheenDuration = 0.28f;

        public GameUITheme theme;
        public bool phone;
        [System.NonSerialized] public float hoverAmount;
        [System.NonSerialized] public float pressAmount;
        [System.NonSerialized] public float pressFlash;

        private Selectable control;
        private Text[] labels;
        private Transform cachedParent;
        private float sheenElapsed = -1f;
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
                var labelColor = control.IsInteractable() ? theme.body : theme.secondary;
                foreach (var text in labels)
                    if (text != null) text.color = labelColor;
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
                !Mathf.Approximately(hoverAmount, lastHover) ||
                !Mathf.Approximately(pressAmount, lastPress) ||
                !Mathf.Approximately(pressFlash, lastFlash);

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
            var cyan = (Color)theme.neonCyan;
            if (control == null)
            {
                Frame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, 1f, new Color32(10, 12, 18, 255));
                if (rect.width < 12 || rect.height < 12) return;
                Frame(helper, rect.xMin + 1f, rect.yMin + 1f, rect.xMax - 1f, rect.yMax - 1f, 1f, new Color(cyan.r, cyan.g, cyan.b, 0.74f));
                Corners(helper, rect, 1f, 6f, cyan);

                // Top-right pixel signal & battery HUD glyph ONLY inside the outer PhoneShell bezel
                if (transform.parent != null && transform.parent.name == "PhoneShell" && rect.width >= 160 && rect.height >= 48)
                {
                    var right = rect.xMax - 10f;
                    var top = rect.yMax - 6f;
                    var sigWave = reduced ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.0f);
                    var sigWave2 = reduced ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.0f - 0.9f);
                    var sigWave3 = reduced ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.0f - 1.8f);
                    Quad(helper, right - 18f, top - 2f, right - 17f, top, new Color(cyan.r, cyan.g, cyan.b, sigWave));
                    Quad(helper, right - 15f, top - 3f, right - 14f, top, new Color(cyan.r, cyan.g, cyan.b, sigWave2));
                    Quad(helper, right - 12f, top - 4f, right - 11f, top, new Color(cyan.r, cyan.g, cyan.b, sigWave3));
                    Frame(helper, right - 8f, top - 4f, right, top, 1f, cyan);
                    Quad(helper, right - 7f, top - 3f, right - 3f, top - 1f, new Color32(250, 217, 140, 230));
                    Quad(helper, right, top - 3f, right + 1f, top - 1f, cyan);
                }

                DrawPanelSheen(helper, rect, cyan, reduced);
                return;
            }

            var interactable = control.IsInteractable();
            var focused = color == theme.neonCyan;
            var focusFactor = interactable ? Mathf.Clamp01(Mathf.Max(focused ? 1f : 0f, hoverAmount)) : 0f;
            var breath = (!reduced && interactable && focusFactor > 0.05f)
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.4f)
                : 0.5f;

            var frameTint = color;
            if (interactable)
            {
                if (hoverAmount > 0.01f && !focused)
                    frameTint = Color.Lerp(frameTint, cyan, hoverAmount * (reduced ? 0.9f : 0.72f + 0.28f * breath));
                else if (!reduced && focused)
                    frameTint = Color.Lerp(cyan, new Color(0.75f, 1f, 0.96f, 1f), 0.20f * breath);

                if (!reduced && pressFlash > 0.01f)
                    frameTint = Color.Lerp(frameTint, new Color(0.85f, 1f, 0.98f, 1f), pressFlash * 0.65f);
            }

            Frame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, 1f, frameTint);
            if (rect.width >= 16 && rect.height >= 10)
            {
                var barTint = focusFactor > 0.08f
                    ? Color.Lerp(new Color(cyan.r, cyan.g, cyan.b, 0.42f), cyan, focusFactor)
                    : new Color(cyan.r, cyan.g, cyan.b, 0.42f);
                var barWidth = Mathf.Round(Mathf.Lerp(1f, 2f, focusFactor));
                Quad(helper, rect.xMin + 2f, rect.yMin + 3f, rect.xMin + 2f + barWidth, rect.yMax - 3f, barTint);
                if (focusFactor > 0.08f)
                {
                    var cornerTint = new Color(cyan.r, cyan.g, cyan.b, Mathf.Lerp(0.45f, 1f, focusFactor));
                    Corners(helper, rect, 1f, Mathf.Round(Mathf.Lerp(1f, 3f, focusFactor)), cornerTint);
                }
            }

            if (!reduced && interactable && hoverAmount > 0.15f && rect.width >= 24 && rect.height >= 12)
            {
                var sweep = Mathf.Repeat(Time.unscaledTime * 0.95f, 1f);
                var width = Mathf.Clamp(Mathf.Round(rect.width * 0.20f), 4f, 14f);
                var span = Mathf.Max(1f, rect.width - 4f - width);
                var sx = Mathf.Round(rect.xMin + 2f + span * sweep);
                Quad(helper, sx, rect.yMax - 1f, sx + width, rect.yMax, new Color(cyan.r, cyan.g, cyan.b, 0.55f * hoverAmount));
            }
        }

        private void PopulateWoodRoom(VertexHelper helper, Rect rect)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            var cyan = (Color)theme.neonCyan;
            var gold = (Color)theme.gold;
            if (control == null)
            {
                if (!reduced && rect.width >= 80 && rect.height >= 40)
                {
                    var scan = new Color(cyan.r, cyan.g, cyan.b, 0.035f);
                    for (var y = Mathf.Ceil(rect.yMin + 4f); y < Mathf.Floor(rect.yMax - 4f); y += 2f)
                        Quad(helper, rect.xMin + 3f, y, rect.xMax - 3f, y + 1f, scan);
                }
                Frame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, 1f, new Color32(10, 12, 18, 255));
                if (rect.width < 12 || rect.height < 12) return;
                Frame(helper, rect.xMin + 1f, rect.yMin + 1f, rect.xMax - 1f, rect.yMax - 1f, 1f, theme.woodBronze);
                var cyanLine = new Color(cyan.r, cyan.g, cyan.b, 0.25f);
                Quad(helper, rect.xMin + 2f, rect.yMax - 3f, rect.xMax - 2f, rect.yMax - 2f, cyanLine);
                Quad(helper, rect.xMin + 2f, rect.yMin + 2f, rect.xMin + 3f, rect.yMax - 3f, cyanLine);
                if (rect.width >= 44 && rect.height >= 26)
                {
                    Corners(helper, rect, 1f, 5f, gold);
                    if (rect.width >= 160 && rect.height >= 40)
                    {
                        var mid = Mathf.Round((rect.xMin + rect.xMax) * 0.5f);
                        Quad(helper, mid - 10f, rect.yMax - 2f, mid + 10f, rect.yMax - 1f, gold);
                        Quad(helper, mid - 5f, rect.yMax - 2f, mid + 5f, rect.yMax - 1f, cyan);
                    }
                }
                DrawPanelSheen(helper, rect, Color.Lerp(cyan, gold, 0.4f), reduced);
                return;
            }

            var interactable = control.IsInteractable();
            var focused = color == theme.gold;
            var focusFactor = interactable ? Mathf.Clamp01(Mathf.Max(focused ? 1f : 0f, hoverAmount)) : 0f;
            var breath = (!reduced && interactable && focusFactor > 0.05f)
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f)
                : 0.5f;

            var frameTint = color;
            if (interactable)
            {
                if (hoverAmount > 0.01f && !focused)
                    frameTint = Color.Lerp(frameTint, gold, hoverAmount * (reduced ? 0.9f : 0.72f + 0.28f * breath));
                else if (!reduced && focused)
                    frameTint = Color.Lerp(gold, new Color(1f, 0.88f, 0.62f, 1f), 0.16f * breath);

                if (!reduced && pressFlash > 0.01f)
                    frameTint = Color.Lerp(frameTint, new Color(1f, 0.94f, 0.76f, 1f), pressFlash * 0.65f);
            }

            Frame(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMax, 1f, frameTint);
            if (rect.width >= 14 && rect.height >= 10)
            {
                var pressedDown = !reduced && interactable && pressAmount > 0.25f;
                var goldSoft = new Color(0.98f, 0.85f, 0.55f, 0.65f);
                var baseTopBevel = focusFactor > 0.05f
                    ? Color.Lerp(new Color(cyan.r, cyan.g, cyan.b, 0.35f), goldSoft, focusFactor)
                    : new Color(cyan.r, cyan.g, cyan.b, 0.35f);
                var topBevel = pressedDown ? new Color(0.04f, 0.05f, 0.07f, 0.8f) : baseTopBevel;

                Quad(helper, rect.xMin + 1f, rect.yMax - 2f, rect.xMax - 1f, rect.yMax - 1f, topBevel);
                Quad(helper, rect.xMin + 1f, rect.yMin + 1f, rect.xMin + 2f, rect.yMax - 2f, topBevel);

                if (focusFactor > 0.08f && rect.width >= 22 && rect.height >= 14)
                {
                    var cornerTint = new Color(0.98f, 0.85f, 0.55f, Mathf.Lerp(0.45f, 1f, focusFactor));
                    Corners(helper, rect, 1f, Mathf.Round(Mathf.Lerp(1f, 3f, focusFactor)), cornerTint);
                    var midY = Mathf.Round((rect.yMin + rect.yMax) * 0.5f);
                    var pip = new Color(cyan.r, cyan.g, cyan.b, Mathf.Lerp(0.45f, 0.95f, focusFactor));
                    Quad(helper, rect.xMin + 2f, midY - 2f, rect.xMin + 3f, midY + 3f, pip);
                    Quad(helper, rect.xMax - 3f, midY - 2f, rect.xMax - 2f, midY + 3f, pip);
                }
            }
        }

        private void DrawPanelSheen(VertexHelper helper, Rect rect, Color glintBase, bool reduced)
        {
            if (reduced || sheenElapsed < 0f || rect.width < 24 || rect.height < 12) return;
            var t = Mathf.Clamp01(sheenElapsed / SheenDuration);
            var glintWidth = Mathf.Clamp(Mathf.Round(rect.width * 0.22f), 8f, 32f);
            var span = Mathf.Max(1f, rect.width - 6f - glintWidth);
            var sx = Mathf.Round(rect.xMin + 3f + span * t);
            var glint = new Color(glintBase.r, glintBase.g, glintBase.b, Mathf.Sin(t * Mathf.PI) * 0.85f);
            Quad(helper, sx, rect.yMax - 2f, sx + glintWidth, rect.yMax - 1f, glint);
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
