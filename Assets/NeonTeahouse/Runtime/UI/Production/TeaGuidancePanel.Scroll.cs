using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    public sealed partial class TeaGuidancePanel
    {
        public Scrollbar scrollbar;
        public Text scrollHint;

        /// <summary>Adds only missing affordances; the original text and ScrollRect remain their owners.</summary>
        public void EnsureScrollAffordance()
        {
            if (scroll?.viewport == null || theme?.font == null) return;
            var viewport = scroll.viewport;
            if (scrollHint == null)
            {
                // Reserve a footer inside the existing surface instead of covering its last line.
                var position = viewport.anchoredPosition;
                var size = viewport.rect.size;
                var height = Mathf.Max(32, Mathf.Round(size.y) - 18);
                viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                var rect = ScrollPart("ScrollHint", viewport.parent);
                Place(rect, position.x, -position.y + height + 4, size.x - 12, 14);
                scrollHint = rect.gameObject.AddComponent<Text>();
                scrollHint.font = theme.font; scrollHint.fontSize = theme.bodySize;
                scrollHint.color = theme.secondary; scrollHint.alignment = TextAnchor.MiddleLeft;
                scrollHint.lineSpacing = theme.lineSpacing; scrollHint.supportRichText = false;
                scrollHint.raycastTarget = false;
            }
            if (scrollbar == null)
            {
                var rect = ScrollPart("GuidanceScrollbar", viewport.parent);
                Place(rect, viewport.anchoredPosition.x + viewport.rect.width - 6,
                    -viewport.anchoredPosition.y, 6, viewport.rect.height);
                var track = rect.gameObject.AddComponent<Image>(); track.color = theme.button;
                scrollbar = rect.gameObject.AddComponent<Scrollbar>();
                var sliding = ScrollPart("SlidingArea", rect); FormalUtilityPage.Fill(sliding);
                var handle = ScrollPart("Handle", sliding); FormalUtilityPage.Fill(handle);
                var thumb = handle.gameObject.AddComponent<Image>(); thumb.color = theme.gold;
                scrollbar.direction = Scrollbar.Direction.BottomToTop; scrollbar.handleRect = handle;
                scrollbar.targetGraphic = thumb; scrollbar.transition = Selectable.Transition.None;
            }
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.inertia = false;
            scroll.onValueChanged.RemoveListener(RefreshScrollAffordance);
            scroll.onValueChanged.AddListener(RefreshScrollAffordance);
            RefreshScrollAffordance(Vector2.zero);
        }

        private void RefreshScrollAffordance(Vector2 unused)
        {
            if (scroll?.content == null || scrollHint == null) return;
            var overflow = scroll.content.rect.height > scroll.viewport.rect.height + .5f;
            scrollHint.gameObject.SetActive(overflow);
            if (overflow) scrollHint.text = scroll.verticalNormalizedPosition > .01f
                ? "向下滚动查看更多" : "已到末尾，可向上回看";
        }

        private static RectTransform ScrollPart(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform)); node.transform.SetParent(parent, false);
            return (RectTransform)node.transform;
        }
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            rect.sizeDelta = new Vector2(Mathf.Round(width), Mathf.Round(height));
        }
    }
}
