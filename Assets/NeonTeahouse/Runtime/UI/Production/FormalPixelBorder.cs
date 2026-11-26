using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTeahouse.UI.Production
{
    /// <summary>A one-logical-pixel border; selection feedback never moves or scales text.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FormalPixelBorder : UnityEngine.UI.MaskableGraphic
    {
        public GameUITheme theme;
        public bool marked;
        private Color lastColor;
        protected override void Awake() { base.Awake(); raycastTarget = false; }
        private void LateUpdate()
        {
            if (theme == null) return;
            var button = GetComponentInParent<UnityEngine.UI.Selectable>();
            var eventSystem = EventSystem.current;
            var selected = marked || button != null && eventSystem != null && eventSystem.currentSelectedGameObject == button.gameObject;
            var disabled = button != null && !button.IsInteractable();
            var next = selected ? theme.gold : disabled ? theme.button : theme.border;
            if (button != null)
            {
                var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (label != null) label.color = disabled ? theme.secondary : theme.body;
            }
            if (next == lastColor) return;
            lastColor = color = next; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper helper)
        {
            helper.Clear(); var r = rectTransform.rect;
            AddRect(helper, r.xMin, r.yMin, r.xMax, r.yMin + 1);
            AddRect(helper, r.xMin, r.yMax - 1, r.xMax, r.yMax);
            AddRect(helper, r.xMin, r.yMin + 1, r.xMin + 1, r.yMax - 1);
            AddRect(helper, r.xMax - 1, r.yMin + 1, r.xMax, r.yMax - 1);
        }
        private void AddRect(UnityEngine.UI.VertexHelper helper, float left, float bottom, float right, float top)
        {
            var i = helper.currentVertCount;
            helper.AddVert(new Vector3(left, bottom), color, Vector2.zero);
            helper.AddVert(new Vector3(left, top), color, Vector2.up);
            helper.AddVert(new Vector3(right, top), color, Vector2.one);
            helper.AddVert(new Vector3(right, bottom), color, Vector2.right);
            helper.AddTriangle(i, i + 1, i + 2); helper.AddTriangle(i + 2, i + 3, i);
        }
    }
}
