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
        public UnityEngine.UI.Image[] addonIcons = new UnityEngine.UI.Image[4];
        public UnityEngine.UI.Image cupSteamArt;
        public UnityEngine.UI.Button choiceInformation;
        public CanvasGroup teaControls;
        public GameObject observationPanel;
        public UnityEngine.UI.Text observationTitle;
        public UnityEngine.UI.Image observationArt;
        public UnityEngine.UI.Text task;
        private string choicesSignature;
        private UnityEngine.UI.Image dialogueTrack, feedbackTrack;
        private RectTransform dialogueThumb, feedbackThumb;

        private void LateUpdate()
        {
            if (choiceContent != null)
            {
                var position = choiceContent.anchoredPosition;
                choiceContent.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            }
            SnapSliderPixels(temperatureSlider);
            SnapSliderPixels(infusionProgress);
            UpdateScrollIndicator(dialogueScroll, "DialogueScrollIndicator", ref dialogueTrack, ref dialogueThumb);
            UpdateScrollIndicator(feedbackScroll, "FeedbackScrollIndicator", ref feedbackTrack, ref feedbackThumb);
            if (cupSteamArt != null && cupSteamArt.gameObject.activeInHierarchy)
            {
                var pulse = GuiMotionPreferences.ReducedMotion ? 0.65f : 0.45f + 0.40f * Mathf.Sin(Time.unscaledTime * 3.0f);
                cupSteamArt.color = new Color(0.86f, 0.94f, 0.95f, pulse);
            }
        }

        private void UpdateScrollIndicator(FormalScrollableText reading, string name, ref UnityEngine.UI.Image track, ref RectTransform thumb)
        {
            if (reading == null || reading.scroll == null || reading.scroll.viewport == null || reading.scroll.content == null) return;
            var viewport = reading.scroll.viewport;
            var contentHeight = reading.scroll.content.rect.height;
            var viewHeight = viewport.rect.height;
            var overflow = viewport.gameObject.activeInHierarchy && viewHeight > 4f && contentHeight > viewHeight + 1.5f;
            if (!overflow)
            {
                if (track != null && track.gameObject.activeSelf) track.gameObject.SetActive(false);
                return;
            }
            if (track == null)
            {
                var existing = viewport.Find(name);
                if (existing != null)
                {
                    track = existing.GetComponent<UnityEngine.UI.Image>();
                    thumb = existing.Find("Thumb") as RectTransform;
                }
                else
                {
                    var node = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                    node.transform.SetParent(viewport, false);
                    node.GetComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
                    var trackRect = (RectTransform)node.transform;
                    trackRect.anchorMin = new Vector2(1f, 0f);
                    trackRect.anchorMax = new Vector2(1f, 1f);
                    trackRect.pivot = new Vector2(1f, 0.5f);
                    trackRect.anchoredPosition = new Vector2(0f, 0f);
                    trackRect.sizeDelta = new Vector2(3f, 0f);
                    track = node.GetComponent<UnityEngine.UI.Image>();
                    track.raycastTarget = false;

                    var thumbNode = new GameObject("Thumb", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    thumbNode.transform.SetParent(trackRect, false);
                    thumb = (RectTransform)thumbNode.transform;
                    thumb.anchorMin = new Vector2(0f, 1f);
                    thumb.anchorMax = new Vector2(1f, 1f);
                    thumb.pivot = new Vector2(0.5f, 1f);
                    thumbNode.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                }
            }
            if (track == null || thumb == null) return;
            if (!track.gameObject.activeSelf) track.gameObject.SetActive(true);
            track.color = theme != null ? theme.button : new Color32(76, 58, 54, 255);
            var thumbImg = thumb.GetComponent<UnityEngine.UI.Image>();
            if (thumbImg != null) thumbImg.color = theme != null ? theme.gold : new Color32(229, 174, 88, 255);
            var thumbHeight = Mathf.Max(8f, Mathf.Round(viewHeight * Mathf.Clamp01(viewHeight / contentHeight)));
            var travel = Mathf.Max(0f, viewHeight - thumbHeight);
            var top = Mathf.Round((1f - Mathf.Clamp01(reading.scroll.verticalNormalizedPosition)) * travel);
            thumb.anchoredPosition = new Vector2(0f, -top);
            thumb.sizeDelta = new Vector2(0f, thumbHeight);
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
            speaker.alignment = TextAnchor.MiddleLeft;
            title.color = theme.gold;
            title.fontSize = 13;
            title.alignment = TextAnchor.MiddleLeft;
            subtitle.color = theme.neonCyan;
            subtitle.alignment = TextAnchor.MiddleRight;
            if (preparationTitle != null)
            {
                preparationTitle.fontSize = 13;
                preparationTitle.alignment = TextAnchor.MiddleLeft;
            }
            if (feedbackTitle != null) feedbackTitle.alignment = TextAnchor.MiddleLeft;
            preparationTemperature.color = theme.neonCyan;
            infusionTime.color = theme.neonCyan;
            observationTitle.color = theme.neonCyan;
            if (task != null) task.alignment = TextAnchor.MiddleLeft;
            foreach (var panel in new[] { header, dialoguePanel, choicesPanel, feedbackPanel, teaPanel, observationPanel })
            {
                if (panel == null) continue;
                var bg = panel.GetComponent<UnityEngine.UI.Image>();
                if (bg != null) bg.color = theme.panelTranslucent;
            }
            foreach (var scrimName in new[] { "SaveStatusScrim", "TaskScrim" })
            {
                foreach (var img in GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    if (img.name != scrimName) continue;
                    img.color = theme.panelTranslucent;
                    var border = img.GetComponentInChildren<FormalPixelBorder>(true);
                    if (border != null) border.theme = theme;
                }
            }
            var headerBorder = header != null ? header.GetComponentInChildren<FormalPixelBorder>(true) : null;
            if (headerBorder != null) headerBorder.theme = theme;
            if (actionPanel != null)
            {
                var actionBg = actionPanel.GetComponent<UnityEngine.UI.Image>();
                if (actionBg != null) actionBg.raycastTarget = false;
            }
            var observationBorder = observationPanel != null ? observationPanel.GetComponentInChildren<FormalPixelBorder>(true) : null;
            if (observationBorder != null) { observationBorder.theme = theme; observationBorder.viewfinder = true; }
            foreach (var button in GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (button.name.StartsWith("Hotspot_", System.StringComparison.Ordinal) ||
                    button.name == "HotspotBanterBubble" ||
                    button.name == "ThermalHeatUp" ||
                    button.name == "ThermalCoolDown")
                    continue;
                // ColorTint multiplies the graphic's base color. Keep that base white so
                // the shared button palette is not multiplied into an almost black rectangle.
                if (button.targetGraphic != null) button.targetGraphic.color = Color.white;
                button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
                var isPrimary = button == advance || button == feedbackContinue;
                var isUtility = button == information || button == choiceInformation ||
                    button == feedbackDetailsButton || button == preparationReset ||
                    button.name == "TeaGuidanceButton";
                var colors = button.colors;
                if (isPrimary)
                {
                    colors.normalColor = theme.CinnabarColor;
                    colors.highlightedColor = colors.pressedColor = colors.selectedColor = theme.CinnabarHoverColor;
                }
                else if (isUtility)
                {
                    colors.normalColor = theme.UtilityIdleColor;
                    colors.highlightedColor = colors.pressedColor = colors.selectedColor = theme.button;
                }
                else
                {
                    colors.normalColor = theme.ButtonIdleColor;
                    colors.highlightedColor = colors.pressedColor = colors.selectedColor = theme.button;
                }
                colors.disabledColor = theme.panel; colors.colorMultiplier = 1; colors.fadeDuration = .1f;
                button.colors = colors;
                var border = button.GetComponentInChildren<FormalPixelBorder>(true);
                if (border != null)
                {
                    border.theme = theme;
                    border.tier = isPrimary ? FormalButtonTier.PrimaryCta
                        : isUtility ? FormalButtonTier.UtilityChip
                        : FormalButtonTier.Secondary;
                }
            }
        }

        public void RefreshReading(bool hasChoices, string lineKey, string promptFallback = null)
        {
            dialogueScroll.gameObject.SetActive(!hasChoices);
            choicesPanel.SetActive(hasChoices);
            nameplate.gameObject.SetActive(!hasChoices);
            if (hasChoices)
            {
                var prompt = !string.IsNullOrEmpty(body.text) ? body.text : (promptFallback ?? string.Empty);
                choicePrompt.text = prompt;
                choicePrompt.color = theme != null ? theme.gold : choicePrompt.color;
            }
            if (choiceInformation != null) choiceInformation.gameObject.SetActive(hasChoices);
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
