using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>The lid and bowl share the same authored pixel canvas, so they share one transform.</summary>
    public static class FormalTeaLidArt
    {
        public const string ResourcePath = "UI/Production/TeaArt/cup-lid";
        public static bool Bind(FormalServicePage page, Sprite sprite)
        {
            if (page?.lid == null || page.cupArt == null) return false;
            if (sprite == null) { page.lid.enabled = false; return false; }
            var source = page.cupArt.rectTransform;
            var target = page.lid.rectTransform;
            if (target.parent != source.parent) target.SetParent(source.parent, false);
            target.anchorMin = source.anchorMin; target.anchorMax = source.anchorMax; target.pivot = source.pivot;
            target.anchoredPosition3D = source.anchoredPosition3D; target.sizeDelta = source.sizeDelta;
            target.localRotation = source.localRotation; target.localScale = source.localScale;
            target.SetAsLastSibling();
            page.lid.sprite = sprite; page.lid.overrideSprite = null;
            page.lid.preserveAspect = true; page.lid.color = Color.white;
            page.lid.raycastTarget = false; page.lid.enabled = true;
            return true;
        }
    }
}
