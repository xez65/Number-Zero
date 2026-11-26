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
            EnsureScrollAffordance();
            title.text = "调茶手记";
            body.text = text;
            for (var i = 0; i < tabs.Length; i++)
            {
                var border = tabs[i].GetComponentInChildren<FormalPixelBorder>();
                if (border != null) border.marked = i == (int)page;
                tabs[i].GetComponentInChildren<Text>().color = i == (int)page ? theme.gold : theme.body;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            if (resetScroll) scroll.verticalNormalizedPosition = 1;
            RefreshScrollAffordance(Vector2.zero);
        }
    }
}
