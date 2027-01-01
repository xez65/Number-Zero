using System;
using NeonTeahouse.UI.Production;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>Reusable, editable presentation controls. No story state or clock lives here.</summary>
    public sealed class DialogueReadingControlsBar : MonoBehaviour
    {
        public const string ResourcePath = "UI/Production/DialogueReadingControls";
        public UnityEngine.UI.Button automatic, readSkip;
        public UnityEngine.UI.Text automaticLabel, readSkipLabel;
        public FormalPixelBorder automaticBorder, readSkipBorder;
        private UnityEngine.UI.Image autoProgressFill;
        private RectTransform autoProgressRect;
        private bool bound;

        public float AutoProgress01 => autoProgressRect != null && autoProgressRect.gameObject.activeSelf
            ? autoProgressRect.anchorMax.x
            : 0f;

        public void Bind(Action automaticClicked, Action skipClicked)
        {
            if (bound) return;
            if (automatic == null || readSkip == null || automaticLabel == null || readSkipLabel == null)
                throw new InvalidOperationException("阅读控制组件缺少按钮或文字引用。");
            bound = true;
            automatic.onClick.AddListener(() => automaticClicked?.Invoke());
            readSkip.onClick.AddListener(() => skipClicked?.Invoke());
            ApplyDistinctDisabledColors(automatic);
            ApplyDistinctDisabledColors(readSkip);
            EnsureProgressBar();
        }

        public void Render(DialogueReadingMode mode, bool canRead, bool canSkip,
            bool skipUnreadEnabled = true, float autoProgress01 = 0f, bool holdingCtrl = false)
        {
            var isAuto = mode == DialogueReadingMode.Automatic;
            var isSkip = mode == DialogueReadingMode.ReadSkip || holdingCtrl;
            automatic.interactable = canRead;
            readSkip.interactable = canRead && canSkip;
            automaticLabel.text = isAuto ? "停止自动" : "自动阅读";
            readSkipLabel.text = isSkip ? "停止快进" : (skipUnreadEnabled ? "快进" : "已读快进");
            SetLabelAlpha(automaticLabel, automatic.interactable ? 1f : 0.45f);
            SetLabelAlpha(readSkipLabel, readSkip.interactable ? 1f : 0.45f);
            ApplyDistinctDisabledColors(automatic);
            ApplyDistinctDisabledColors(readSkip);
            if (automaticBorder != null) automaticBorder.marked = isAuto;
            if (readSkipBorder != null) readSkipBorder.marked = isSkip;
            EnsureProgressBar();
            if (autoProgressRect != null)
            {
                var showBar = isAuto && canRead;
                autoProgressRect.gameObject.SetActive(showBar);
                if (showBar)
                {
                    var p = Mathf.Clamp01(autoProgress01);
                    autoProgressRect.anchorMax = new Vector2(p, 0f);
                }
            }
        }

        private void EnsureProgressBar()
        {
            if (autoProgressFill != null || automatic == null) return;
            var existing = automatic.transform.Find("AutoProgressFill");
            if (existing != null)
            {
                autoProgressFill = existing.GetComponent<UnityEngine.UI.Image>();
                autoProgressRect = existing as RectTransform;
                return;
            }
            var node = new GameObject("AutoProgressFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            node.transform.SetParent(automatic.transform, false);
            autoProgressRect = (RectTransform)node.transform;
            autoProgressRect.anchorMin = new Vector2(0f, 0f);
            autoProgressRect.anchorMax = new Vector2(0f, 0f);
            autoProgressRect.pivot = new Vector2(0f, 0f);
            autoProgressRect.anchoredPosition = new Vector2(1f, 1f);
            autoProgressRect.sizeDelta = new Vector2(-2f, 2f);
            autoProgressFill = node.GetComponent<UnityEngine.UI.Image>();
            autoProgressFill.color = new Color32(230, 168, 86, 255);
            autoProgressFill.raycastTarget = false;
            node.SetActive(false);
        }

        private static void ApplyDistinctDisabledColors(UnityEngine.UI.Button button)
        {
            if (button == null) return;
            var colors = button.colors;
            colors.disabledColor = new Color(colors.normalColor.r * 0.65f, colors.normalColor.g * 0.65f, colors.normalColor.b * 0.65f, 0.55f);
            button.colors = colors;
        }

        private static void SetLabelAlpha(UnityEngine.UI.Text label, float alpha)
        {
            if (label == null) return;
            var color = label.color;
            color.a = alpha;
            label.color = color;
        }
    }
}
