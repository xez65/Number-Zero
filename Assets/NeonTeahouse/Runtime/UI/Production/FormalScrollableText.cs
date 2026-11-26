using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Only the scroll content height is driven. Authored viewport geometry is never changed.</summary>
    [RequireComponent(typeof(UnityEngine.UI.ScrollRect))]
    public sealed class FormalScrollableText : MonoBehaviour
    {
        public UnityEngine.UI.Text text;
        public UnityEngine.UI.ScrollRect scroll;
        private string previousText, previousKey;
        private int previousWidth = -1;

        public void Refresh(string key = null)
        {
            if (text == null || scroll == null || scroll.viewport == null) return;
            var layoutWidth = text.rectTransform.rect.width > 1f ? text.rectTransform.rect.width : scroll.viewport.rect.width;
            var width = Mathf.Max(1, Mathf.FloorToInt(layoutWidth));
            var changedKey = key != previousKey;
            if (!changedKey && text.text == previousText && width == previousWidth) return;
            previousKey = key; previousText = text.text; previousWidth = width;
            var settings = text.GetGenerationSettings(new Vector2(width, 0));
            var height = Mathf.Ceil(text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text ?? "", settings) / text.pixelsPerUnit);
            if (text.rectTransform.rect.width > 1f) height = Mathf.Max(height, Mathf.Ceil(text.preferredHeight));
            var size = scroll.content.sizeDelta;
            size.y = Mathf.Max(Mathf.Ceil(scroll.viewport.rect.height), height + 2);
            scroll.content.sizeDelta = size;
            if (changedKey) { scroll.StopMovement(); scroll.verticalNormalizedPosition = 1; }
        }

        private void LateUpdate()
        {
            Refresh(previousKey);
            if (scroll == null || scroll.content == null) return;
            var position = scroll.content.anchoredPosition;
            position.x = Mathf.Round(position.x); position.y = Mathf.Round(position.y);
            scroll.content.anchoredPosition = position;
        }
    }
}
