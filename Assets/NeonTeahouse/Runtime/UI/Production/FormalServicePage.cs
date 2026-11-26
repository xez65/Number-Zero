using System;
using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Serialized presentation bindings. The prefab owns all page geometry; Day1Flow owns the game.</summary>
    public sealed class FormalServicePage : MonoBehaviour
    {
        public const string ResourcePath = "UI/Production/FormalServicePage";
        public GameUITheme theme;
        public RectTransform characterViewport;
        public RectTransform toolbarBounds, saveStatusBounds;
        [Min(0)] public int toolbarGap = 4;
        public GameObject header, dialoguePanel, choicesPanel, actionPanel, teaPanel, feedbackPanel;
        public UnityEngine.UI.Text title, subtitle, meta, description, body, speaker, progress;
        public UnityEngine.UI.Image nameplate;
        public UnityEngine.UI.Button advance, observe, converse, brew, information;
        public UnityEngine.UI.Button[] choices = new UnityEngine.UI.Button[4];
        public UnityEngine.UI.Text[] choiceLabels = new UnityEngine.UI.Text[4];
        public FormalScrollableText dialogueScroll, feedbackScroll, choicePromptScroll;
        public UnityEngine.UI.Text choicePrompt;
        public UnityEngine.UI.ScrollRect choiceScroll;
        public RectTransform choiceContent;
        public UnityEngine.UI.Text feedbackTitle, feedbackBody, feedbackDetails;
        public UnityEngine.UI.Button feedbackContinue, feedbackDetailsButton;
        public UnityEngine.UI.Text preparationTitle, preparationStatus, preparationSelection, preparationTemperature, infusionTime;
        public UnityEngine.UI.Slider temperatureSlider, infusionProgress;
        public RectTransform cup;
        public UnityEngine.UI.Image cupArt, leavesInCup, lid;
        public UnityEngine.UI.Button preparationAction, preparationReset;
        public UnityEngine.UI.Button[] leaves = new UnityEngine.UI.Button[4], addons = new UnityEngine.UI.Button[4];
        public UnityEngine.UI.Image[] leafIcons = new UnityEngine.UI.Image[4];
        public CanvasGroup teaControls;
        public GameObject observationPanel;
        public UnityEngine.UI.Text observationTitle;
        public UnityEngine.UI.Image observationArt;
        public UnityEngine.UI.Text task;
        private string choicesSignature;

        private void LateUpdate()
        {
            if (choiceContent != null)
            {
                var position = choiceContent.anchoredPosition;
                choiceContent.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            }
            SnapSliderPixels(temperatureSlider);
            SnapSliderPixels(infusionProgress);
        }

        private static void SnapSliderPixels(UnityEngine.UI.Slider slider)
        {
            if (slider == null) return;
            if (slider.fillRect != null && slider.fillRect.parent is RectTransform track)
            {
                var width = track.rect.width * slider.normalizedValue;
                var size = slider.fillRect.sizeDelta; size.x = Mathf.Round(width) - width;
                slider.fillRect.sizeDelta = size;
            }
            if (slider.handleRect != null && slider.handleRect.parent is RectTransform area)
            {
                var x = area.rect.xMin + area.rect.width * slider.normalizedValue;
                var position = slider.handleRect.anchoredPosition; position.x = Mathf.Round(x) - x;
                slider.handleRect.anchoredPosition = position;
            }
        }

        public bool ValidateBindings(out string reason)
        {
            UnityEngine.Object[] required = { theme, characterViewport, header, dialoguePanel, choicesPanel, actionPanel,
                teaPanel, feedbackPanel, title, subtitle, meta, description, body, speaker, progress, nameplate,
                advance, observe, converse, brew, information, dialogueScroll, feedbackScroll, choicePromptScroll,
                choicePrompt, choiceScroll, choiceContent, feedbackTitle, feedbackBody, feedbackDetails,
                feedbackContinue, feedbackDetailsButton, preparationTitle, preparationStatus, preparationSelection,
                preparationTemperature, infusionTime, temperatureSlider, infusionProgress, cup, cupArt, leavesInCup,
                lid, preparationAction, preparationReset, teaControls, observationPanel, observationTitle, observationArt, task };
            foreach (var reference in required)
                if (reference == null) { reason = "正式营业页缺少序列化引用。请检查 Prefab 的 FormalServicePage 组件。"; return false; }
            if (choices.Length != 4 || choiceLabels.Length != 4 || leaves.Length != 4 || addons.Length != 4 || leafIcons.Length != 4)
            { reason = "正式营业页的选项或材料引用数量不正确。"; return false; }
            for (var i = 0; i < 4; i++)
                if (choices[i] == null || choiceLabels[i] == null || leaves[i] == null || addons[i] == null || leafIcons[i] == null)
                { reason = "正式营业页的选项或材料引用未填写完整。"; return false; }
            reason = null; return true;
        }

        public void ApplyTheme()
        {
            if (theme == null) return;
            foreach (var text in GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                text.font = theme.font;
                text.color = theme.body;
                text.resizeTextForBestFit = false;
                text.supportRichText = false;
                text.lineSpacing = theme.lineSpacing;
            }
            speaker.color = theme.gold;
            title.color = theme.gold;
            foreach (var button in GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                // ColorTint multiplies the graphic's base color. Keep that base white so
                // the shared ink palette is not multiplied into an almost black rectangle.
                if (button.targetGraphic != null) button.targetGraphic.color = Color.white;
                button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.normalColor = theme.ink; colors.highlightedColor = theme.button;
                colors.pressedColor = theme.button; colors.selectedColor = theme.button;
                colors.disabledColor = theme.ink; colors.colorMultiplier = 1; colors.fadeDuration = .1f;
                button.colors = colors;
                var border = button.GetComponentInChildren<FormalPixelBorder>(true);
                if (border != null) border.theme = theme;
            }
        }

        public void RefreshReading(bool hasChoices, string lineKey)
        {
            dialogueScroll.gameObject.SetActive(!hasChoices);
            choicesPanel.SetActive(hasChoices);
            nameplate.gameObject.SetActive(!hasChoices);
            if (hasChoices) choicePrompt.text = body.text;
            dialogueScroll.Refresh(lineKey);
            choicePromptScroll.Refresh(lineKey);
            feedbackScroll.Refresh(lineKey);
            var signature = "";
            foreach (var label in choiceLabels) signature += label.gameObject.activeInHierarchy + ":" + label.text + "\n";
            var width = Mathf.FloorToInt(choiceContent.rect.width);
            signature += width;
            if (signature == choicesSignature) return;
            choicesSignature = signature;
            foreach (var button in choices)
            {
                if (!button.gameObject.activeSelf) continue;
                var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
                var available = Mathf.Max(1, width - 16);
                var settings = label.GetGenerationSettings(new Vector2(available, 0));
                var height = Mathf.Ceil(label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings) / label.pixelsPerUnit);
                var element = button.GetComponent<UnityEngine.UI.LayoutElement>();
                element.minHeight = element.preferredHeight = Mathf.Max(24, height + 8);
            }
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(choiceContent);
            choiceScroll.StopMovement();
            choiceScroll.verticalNormalizedPosition = 1;
        }
    }
}
