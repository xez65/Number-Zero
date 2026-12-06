using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Authored read-only notebook, hosted by the existing information modal.</summary>
    public sealed partial class TeaGuidancePanel : MonoBehaviour
    {
        public GameUITheme theme;
        public Text title, body;
        public Button[] tabs;
        public ScrollRect scroll;
        public RectTransform closeSlot;
        public bool Validate(out string reason)
        {
            var valid = theme != null && theme.font != null && title != null && body != null &&
                tabs != null && tabs.Length == 3 && tabs[0] != null && tabs[1] != null && tabs[2] != null &&
                scroll != null && scroll.viewport != null && scroll.content != null && closeSlot != null;
            reason = valid ? "" : "调茶手记缺少字体、正文、标签页、滚动区域或返回位置。";
            return valid;
        }

        public void Present(TeaGuidancePage page, string text, bool resetScroll)
        {
            EnsureModalBackdrop();
            EnsureScrollAffordance();
            title.text = "调茶手记";
            title.fontSize = 13;
            title.alignment = TextAnchor.MiddleLeft;
            if (theme != null) title.color = theme.gold;
            body.text = text;
            for (var i = 0; i < tabs.Length; i++)
            {
                var border = tabs[i].GetComponentInChildren<FormalPixelBorder>();
                if (border != null) border.marked = i == (int)page;
                tabs[i].GetComponentInChildren<Text>().color = i == (int)page ? theme.gold : theme.body;
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.viewport);
            if (resetScroll) scroll.verticalNormalizedPosition = 1;
            RefreshScrollAffordance(Vector2.zero);
        }

        private void EnsureModalBackdrop()
        {
            var scrim = transform.Find("Scrim") as RectTransform;
            if (scrim == null)
            {
                var node = new GameObject("Scrim", typeof(RectTransform), typeof(Image));
                node.transform.SetParent(transform, false);
                node.transform.SetAsFirstSibling();
                scrim = (RectTransform)node.transform;
                FormalUtilityPage.Fill(scrim);
            }
            var scrimImg = scrim.GetComponent<Image>();
            if (scrimImg != null)
            {
                scrimImg.sprite = null;
                scrimImg.overrideSprite = null;
                scrimImg.color = new Color(0.02f, 0.03f, 0.055f, 0.78f);
                scrimImg.raycastTarget = false;
            }
            var surfaceImg = transform.Find("Surface")?.GetComponent<Image>();
            if (surfaceImg != null && theme != null) surfaceImg.color = theme.panel;
            var viewportImg = scroll?.viewport?.GetComponent<Image>();
            if (viewportImg != null) { viewportImg.color = Color.clear; viewportImg.raycastTarget = true; }
        }
    }
}
