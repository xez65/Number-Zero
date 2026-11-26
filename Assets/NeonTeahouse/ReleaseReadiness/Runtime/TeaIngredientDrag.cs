using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTeahouse.ReleaseReadiness
{
    /// <summary>Drag and keyboard/click use the same accepted Flow command.</summary>
    public sealed class TeaIngredientDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public ServiceComparisonSample owner;
        public string ingredientId;
        public bool addon;
        private UnityEngine.UI.Image ghost;
        private Canvas canvas;

        public void OnBeginDrag(PointerEventData data)
        {
            if (owner == null || !owner.CanEditTea) return;
            canvas = GetComponentInParent<Canvas>();
            var source = transform.Find("Icon")?.GetComponent<UnityEngine.UI.Image>() ?? GetComponent<UnityEngine.UI.Image>();
            var go = new GameObject("DraggedTea", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(canvas.transform, false);
            ghost = go.GetComponent<UnityEngine.UI.Image>();
            ghost.sprite = source.sprite;
            ghost.color = new Color(1, 1, 1, .8f);
            ghost.raycastTarget = false;
            ghost.rectTransform.sizeDelta = new Vector2(24, 24);
            Move(data);
        }

        public void OnDrag(PointerEventData data) { Move(data); }
        private void Move(PointerEventData data)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,
                data.position, data.pressEventCamera, out var point);
            ghost.rectTransform.anchoredPosition = point;
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (ghost == null) return;
            if (RectTransformUtility.RectangleContainsScreenPoint(owner.cupDropTarget,
                data.position, data.pressEventCamera)) owner.SelectIngredient(ingredientId, addon);
            Destroy(ghost.gameObject);
            ghost = null;
        }

        private void OnDisable()
        {
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = null;
        }
    }
}
