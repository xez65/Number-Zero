using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    /// <summary>A pointer drag preview; the campaign accepts or rejects the final drop.</summary>
    public sealed class TeaWorkspaceDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Func<bool> allowed;
        private Func<PointerEventData, bool> dropped;
        private Image icon;
        private GameObject ghost;
        private Vector2 origin;
        private Coroutine returning;
        public void Configure(Func<bool> canDrag, Func<PointerEventData, bool> onDrop, Image source)
        { allowed = canDrag; dropped = onDrop; icon = source; }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || allowed?.Invoke() != true) return;
            eventData.eligibleForClick = false;
            Clear();
            var canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null) return;
            ghost = new GameObject("TeaDragPreview", typeof(RectTransform), typeof(Image));
            ghost.transform.SetParent(canvas.transform, false);
            var image = ghost.GetComponent<Image>();
            image.sprite = icon?.sprite; image.preserveAspect = true;
            image.color = new Color(1, 1, 1, .8f); image.raycastTarget = false;
            ghost.GetComponent<RectTransform>().sizeDelta = new Vector2(90, 90);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,
                eventData.position, eventData.pressEventCamera, out origin);
            OnDrag(eventData);
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (ghost == null) return;
            if (allowed?.Invoke() != true) { Clear(); return; }
            var parent = (RectTransform)ghost.transform.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position,
                eventData.pressEventCamera, out var local)) ghost.GetComponent<RectTransform>().anchoredPosition = local;
        }
        public void OnEndDrag(PointerEventData eventData)
        {
            if (ghost == null) return;
            var accepted = allowed?.Invoke() == true && dropped?.Invoke(eventData) == true;
            if (accepted || GuiMotionPreferences.ReducedMotion || !isActiveAndEnabled) Clear();
            else returning = StartCoroutine(ReturnPreview());
        }
        private IEnumerator ReturnPreview()
        {
            if (ghost == null) yield break;
            var rect = ghost.GetComponent<RectTransform>();
            var start = rect.anchoredPosition;
            for (var elapsed = 0f; elapsed < .18f; elapsed += Time.unscaledDeltaTime)
            {
                if (rect == null) yield break;
                var t = 1 - Mathf.Pow(1 - Mathf.Clamp01(elapsed / .18f), 3);
                rect.anchoredPosition = Vector2.LerpUnclamped(start, origin, t);
                yield return null;
            }
            returning = null; Clear();
        }
        private void OnDisable() => Clear();
        private void Clear()
        {
            if (returning != null) StopCoroutine(returning);
            returning = null;
            if (ghost != null) Destroy(ghost); ghost = null;
        }
    }
}
