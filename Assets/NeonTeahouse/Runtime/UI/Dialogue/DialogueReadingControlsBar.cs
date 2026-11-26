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
        private bool bound;

        public void Bind(Action automaticClicked, Action skipClicked)
        {
            if (bound) return;
            if (automatic == null || readSkip == null || automaticLabel == null || readSkipLabel == null)
                throw new InvalidOperationException("阅读控制组件缺少按钮或文字引用。");
            bound = true;
            automatic.onClick.AddListener(() => automaticClicked?.Invoke());
            readSkip.onClick.AddListener(() => skipClicked?.Invoke());
        }

        public void Render(DialogueReadingMode mode, bool canRead, bool canSkip)
        {
            automatic.interactable = canRead;
            readSkip.interactable = canRead && canSkip;
            automaticLabel.text = mode == DialogueReadingMode.Automatic ? "停止自动" : "自动阅读";
            readSkipLabel.text = mode == DialogueReadingMode.ReadSkip ? "停止快进" : canSkip ? "已读快进" : "未读，不快进";
            if (automaticBorder != null) automaticBorder.marked = mode == DialogueReadingMode.Automatic;
            if (readSkipBorder != null) readSkipBorder.marked = mode == DialogueReadingMode.ReadSkip;
        }
    }
}
