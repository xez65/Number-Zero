using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Single unlocked/locked CG or Cutscene card inside FormalGalleryPage's 2-column grid.
    /// Locked cards stay non-interactive and conceal unseen artwork to prevent spoilers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalGalleryCard : MonoBehaviour
    {
        public Button button;
        public Image thumbnail;
        public Text lockBadge;
        public Text categoryLabel;
        public Text titleLabel;
        public Text statusLabel;
        public FormalPixelBorder border;

        private string cueId;
        private bool unlocked;

        public string CueId => cueId;
        public bool IsUnlocked => unlocked;

        public bool Validate()
        {
            return button != null && thumbnail != null && lockBadge != null &&
                categoryLabel != null && titleLabel != null && statusLabel != null;
        }

        public void Present(
            string id,
            string title,
            bool isVideo,
            bool isUnlocked,
            Sprite previewSprite,
            GameUITheme theme,
            Action<string> onSelect)
        {
            cueId = id;
            unlocked = isUnlocked;
            gameObject.name = "GalleryCard_" + id;

            if (categoryLabel != null)
            {
                categoryLabel.text = isVideo ? "过场动画" : "事件插画";
                if (theme != null)
                    categoryLabel.color = isUnlocked
                        ? (isVideo ? theme.gold : theme.neonCyan)
                        : theme.secondary;
            }

            if (titleLabel != null)
            {
                titleLabel.text = isUnlocked ? (string.IsNullOrWhiteSpace(title) ? id : title) : "尚未解锁";
                if (theme != null)
                    titleLabel.color = isUnlocked ? theme.body : theme.secondary;
            }

            if (statusLabel != null)
            {
                statusLabel.text = isUnlocked
                    ? (isVideo ? "点击全屏播放动画" : "点击全屏鉴赏插画")
                    : "尚未抵达此段剧情";
                if (theme != null)
                    statusLabel.color = theme.secondary;
            }

            if (thumbnail != null)
            {
                if (isUnlocked && previewSprite != null)
                {
                    thumbnail.sprite = previewSprite;
                    thumbnail.preserveAspect = true;
                    thumbnail.color = Color.white;
                }
                else
                {
                    thumbnail.sprite = null;
                    thumbnail.color = theme != null ? theme.ink : new Color(0.08f, 0.07f, 0.09f, 1f);
                }
            }

            if (lockBadge != null)
            {
                lockBadge.gameObject.SetActive(!isUnlocked || previewSprite == null);
                lockBadge.text = isUnlocked ? (isVideo ? "动画" : "插画") : "未解锁";
                if (theme != null) lockBadge.color = theme.secondary;
            }

            if (border != null && theme != null)
            {
                border.theme = theme;
                border.marked = false;
                border.tier = isUnlocked ? FormalButtonTier.Secondary : FormalButtonTier.UtilityChip;
            }

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.interactable = isUnlocked;
                if (isUnlocked && onSelect != null)
                {
                    var captured = id;
                    button.onClick.AddListener(() => onSelect(captured));
                }
            }
        }
    }
}
