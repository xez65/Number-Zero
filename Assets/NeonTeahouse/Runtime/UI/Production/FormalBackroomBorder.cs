using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>One logical pixel. Phone focus uses the guide's grey-blue instead of warm gold.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FormalBackroomBorder : MaskableGraphic
    {
        public GameUITheme theme;
        public bool phone;
        private Selectable control;
        private Text[] labels;
        protected override void Awake()
        {
            base.Awake(); raycastTarget = false;
            control = GetComponentInParent<Selectable>();
            labels = control != null ? control.GetComponentsInChildren<Text>(true) : System.Array.Empty<Text>();
        }
        private void LateUpdate()
        {
            if (theme == null) return;
            var selected = control != null && EventSystem.current?.currentSelectedGameObject == control.gameObject;
            var next = selected ? phone ? theme.secondary : theme.gold : phone ? theme.button : theme.border;
            if (color != next) { color = next; SetVerticesDirty(); }
            if (control == null) return;
            foreach (var text in labels) if (text != null) text.color = control.IsInteractable() ? theme.body : theme.secondary;
        }
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear(); var rect = rectTransform.rect;
            Quad(helper, rect.xMin, rect.yMin, rect.xMax, rect.yMin + 1);
            Quad(helper, rect.xMin, rect.yMax - 1, rect.xMax, rect.yMax);
            Quad(helper, rect.xMin, rect.yMin + 1, rect.xMin + 1, rect.yMax - 1);
            Quad(helper, rect.xMax - 1, rect.yMin + 1, rect.xMax, rect.yMax - 1);
        }
        private void Quad(VertexHelper helper, float left, float bottom, float right, float top)
        {
            var first = helper.currentVertCount;
            helper.AddVert(new Vector3(left, bottom), color, Vector2.zero); helper.AddVert(new Vector3(left, top), color, Vector2.up);
            helper.AddVert(new Vector3(right, top), color, Vector2.one); helper.AddVert(new Vector3(right, bottom), color, Vector2.right);
            helper.AddTriangle(first, first + 1, first + 2); helper.AddTriangle(first + 2, first + 3, first);
        }
    }
}
