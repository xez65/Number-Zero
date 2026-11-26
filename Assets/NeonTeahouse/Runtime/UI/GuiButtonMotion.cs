using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    /// <summary>Interruptible pointer feedback which never changes a button's layout or click handlers.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class GuiButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        private Button button;
        private GuiMotionBorder frame;
        private readonly List<GuiGraphicOffset> graphics = new List<GuiGraphicOffset>();
        private Tween hoverTween, pressTween;
        private float hover, press;
        private bool hovered, selected, pressed, wasInteractable;
        private static readonly Color Gold = new Color32(212, 180, 119, 255);

        public float FrameAlpha => frame == null ? 0 : frame.color.a;
        public float VisualOffset => -2f * press;
        public bool IsAnimating => hoverTween.isAlive || pressTween.isAlive;

        public static GuiButtonMotion Attach(Button target)
        {
            if (target == null) return null;
            var motion = target.GetComponent<GuiButtonMotion>();
            if (motion == null) motion = target.gameObject.AddComponent<GuiButtonMotion>();
            motion.Initialize();
            return motion;
        }

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (button == null) button = GetComponent<Button>();
            if (frame == null)
            {
                var existing = transform.Find("GuiMotionBorder");
                if (existing != null) frame = existing.GetComponent<GuiMotionBorder>();
                if (frame == null)
                {
                    // Create the renderer before the graphic. Graphic's lazy renderer creation
                    // reverses their teardown order when forum rows use DestroyImmediate.
                    var node = new GameObject("GuiMotionBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(LayoutElement));
                    node.transform.SetParent(transform, false);
                    node.GetComponent<LayoutElement>().ignoreLayout = true;
                    frame = node.AddComponent<GuiMotionBorder>();
                    var rect = node.GetComponent<RectTransform>();
                    rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
                    frame.raycastTarget = false;
                    frame.color = new Color(Gold.r, Gold.g, Gold.b, 0);
                }
            }
            graphics.Clear();
            foreach (var graphic in GetComponentsInChildren<Graphic>(true))
            {
                if (graphic.gameObject == gameObject || graphic == frame ||
                    graphic.GetComponentInParent<Selectable>() != button) continue;
                var offset = graphic.GetComponent<GuiGraphicOffset>();
                if (offset == null) offset = graphic.gameObject.AddComponent<GuiGraphicOffset>();
                offset.IsIcon = graphic.name == "ArtIcon" || graphic.name == "Ingredient" || graphic.name.EndsWith("Icon");
                graphics.Add(offset);
            }
            wasInteractable = CanRespond;
        }

        private bool CanRespond => button != null && button.IsActive() && button.IsInteractable();

        private void OnEnable()
        {
            Initialize();
            GuiMotionPreferences.Changed += RefreshPreference;
            selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            RefreshPreference();
        }

        private void OnDisable()
        {
            GuiMotionPreferences.Changed -= RefreshPreference;
            hovered = selected = pressed = false;
            StopTweens(); hover = press = 0; ApplyVisuals();
        }

        private void Update()
        {
            // Interactability can change without an event, e.g. when water locks the tea controls.
            if (wasInteractable == CanRespond) return;
            wasInteractable = CanRespond;
            if (!wasInteractable) { hovered = pressed = false; }
            Retarget(true);
        }

        public void OnPointerEnter(PointerEventData eventData) { hovered = CanRespond; Retarget(); }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; Retarget(); }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !CanRespond) return;
            pressed = true; Retarget();
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            pressed = false; Retarget();
        }
        public void OnSelect(BaseEventData eventData) { selected = true; ApplyVisuals(); }
        public void OnDeselect(BaseEventData eventData) { selected = false; ApplyVisuals(); }

        private void RefreshPreference() => Retarget(true);
        private void StopTweens()
        {
            if (hoverTween.isAlive) hoverTween.Stop();
            if (pressTween.isAlive) pressTween.Stop();
        }

        private void Retarget(bool instant = false)
        {
            StopTweens();
            var hoverTarget = CanRespond && hovered ? 1f : 0f;
            var pressTarget = CanRespond && pressed && !GuiMotionPreferences.ReducedMotion ? 1f : 0f;
            if (instant || GuiMotionPreferences.ReducedMotion || !Application.isPlaying)
            {
                hover = hoverTarget; press = pressTarget; ApplyVisuals(); return;
            }
            hoverTween = Tween.Custom(this, hover, hoverTarget, .12f,
                (target, value) => { target.hover = value; target.ApplyVisuals(); }, Ease.OutCubic, useUnscaledTime: true);
            pressTween = Tween.Custom(this, press, pressTarget, .1f,
                (target, value) => { target.press = value; target.ApplyVisuals(); }, Ease.OutCubic, useUnscaledTime: true);
        }

        private void ApplyVisuals()
        {
            if (frame != null)
            {
                var opacity = CanRespond ? Mathf.Max(hover * .72f, selected ? .82f : 0f) : 0f;
                frame.color = new Color(Gold.r, Gold.g, Gold.b, opacity);
            }
            var displacement = CanRespond && !GuiMotionPreferences.ReducedMotion ? -2f * press : 0;
            foreach (var graphic in graphics)
                if (graphic != null) graphic.SetOffset(displacement +
                    (graphic.IsIcon && !GuiMotionPreferences.ReducedMotion && CanRespond ? hover * 1.5f * (1f - press) : 0));
        }
    }

    /// <summary>Offsets rendered vertices, so authored layout and hit rectangles remain unchanged.</summary>
    [DisallowMultipleComponent]
    public sealed class GuiGraphicOffset : BaseMeshEffect
    {
        private float y;
        public bool IsIcon { get; set; }
        public float Offset => y;
        public void SetOffset(float value)
        {
            if (Mathf.Approximately(y, value)) return;
            y = value;
            if (graphic != null) graphic.SetVerticesDirty();
        }
        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || y == 0) return;
            var vertex = default(UIVertex);
            for (var i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i); vertex.position.y += y;
                vertices.SetUIVertex(vertex, i);
            }
        }
    }

    /// <summary>A non-interactive warm frame, independent of the existing keyboard focus ring.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GuiMotionBorder : MaskableGraphic
    {
        // RectMask2D may issue a final clipping callback during a destroyed row's teardown.
        // Use Unity's lifetime check here; Graphic.canvasRenderer caches the managed wrapper
        // and its ReferenceEquals check does not recognise a destroyed native renderer.
        public override void SetClipRect(Rect clipRect, bool validRect)
        {
            var renderer = GetComponent<CanvasRenderer>();
            if (renderer == null) return;
            if (validRect) renderer.EnableRectClipping(clipRect);
            else renderer.DisableRectClipping();
        }

        public override void SetClipSoftness(Vector2 clipSoftness)
        {
            var renderer = GetComponent<CanvasRenderer>();
            if (renderer != null) renderer.clippingSoftness = clipSoftness;
        }

        public override void Cull(Rect clipRect, bool validRect)
        {
            if (GetComponent<CanvasRenderer>() != null) base.Cull(clipRect, validRect);
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            var rect = rectTransform.rect;
            var thickness = Mathf.Min(2f, Mathf.Min(rect.width, rect.height) * .5f);
            Quad(vertices, rect.xMin, rect.yMin, rect.width, thickness);
            Quad(vertices, rect.xMin, rect.yMax - thickness, rect.width, thickness);
            Quad(vertices, rect.xMin, rect.yMin + thickness, thickness, Mathf.Max(0, rect.height - thickness * 2));
            Quad(vertices, rect.xMax - thickness, rect.yMin + thickness, thickness, Mathf.Max(0, rect.height - thickness * 2));
        }
        private void Quad(VertexHelper vertices, float x, float y, float width, float height)
        {
            var index = vertices.currentVertCount;
            vertices.AddVert(new Vector3(x, y), color, Vector2.zero);
            vertices.AddVert(new Vector3(x, y + height), color, Vector2.zero);
            vertices.AddVert(new Vector3(x + width, y + height), color, Vector2.zero);
            vertices.AddVert(new Vector3(x + width, y), color, Vector2.zero);
            vertices.AddTriangle(index, index + 1, index + 2); vertices.AddTriangle(index + 2, index + 3, index);
        }
    }
}
