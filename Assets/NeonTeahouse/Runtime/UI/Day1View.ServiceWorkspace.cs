using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    // A layout over the existing controls. Story progression and tea submission stay in Day1Flow.
    public sealed partial class Day1View
    {
        private bool serviceWorkspaceVisible;
        private Day1Snapshot workspaceLayoutSnapshot;
        private string workspaceLayoutText;
        private int workspaceChoiceCount = -1;
        private string workspaceHeldDialogue;
        private string workspaceHeldSpeaker;

        public bool ServiceWorkspaceVisible => serviceWorkspaceVisible;

        private bool UsesServiceWorkspace(Day1Snapshot state, Day1Content content)
        {
            if (state == null || content == null) return false;
            switch (state.Phase)
            {
                case Day1Phase.Ready:
                case Day1Phase.Observation:
                case Day1Phase.Conversation:
                case Day1Phase.Brewing:
                case Day1Phase.Feedback:
                case Day1Phase.PostTeaChoice:
                case Day1Phase.IdentityReveal:
                case Day1Phase.Departure:
                    return true;
                case Day1Phase.Narrative:
                    return IsServiceWorkspaceNarrative(state, NarrativeSequencePlayer.Current(content, state));
                default:
                    return false;
            }
        }

        private bool IsServiceWorkspaceNarrative(Day1Snapshot state, NarrativeNode node)
        {
            if (state?.Phase != Day1Phase.Narrative || node == null) return false;
            var sequence = state.narrativeCursor?.sequenceId;
            if (string.IsNullOrEmpty(sequence) || !sequence.StartsWith("day", StringComparison.Ordinal) ||
                sequence.EndsWith("before-journal", StringComparison.Ordinal) ||
                sequence.EndsWith("after-journal", StringComparison.Ordinal)) return false;
            // Use authored scene context; a past teahouse scene or outdoor street/porch remains a full-screen narrative scene.
            var context = node.context ?? string.Empty;
            if (!context.StartsWith("当下", StringComparison.Ordinal)) return false;
            if (context.Contains("后室") || context.Contains("门前") || context.Contains("门口") ||
                context.Contains("外") || context.Contains("街") || context.Contains("巷") ||
                context.Contains("路") || context.Contains("院") || context.Contains("桥") ||
                context.Contains("河")) return false;
            return context.Contains("茶馆") || context.Contains("茶舍") || context.Contains("前堂") ||
                context.Contains("灶间") || context.Contains("桌边");
        }

        private void EnsureWorkspaceNameplate()
        {
            if (dialogueNameplate != null) return;
            dialogueNameplate = CreatePanel("DialogueNameplate", dialoguePanel.transform, Color.white).GetComponent<Image>();
            if (pageArt != null) Paint(dialogueNameplate, "operating", "panel-name");
            dialogueNameplate.raycastTarget = false;
            dialogueSpeakerText = CreateText("DialogueSpeaker", dialogueNameplate.transform, LoadFont(), "", 28,
                TextAnchor.MiddleLeft, DialogueGoldColor, Color.clear);
            dialogueSpeakerText.raycastTarget = false;
        }

        private void ApplyServiceWorkspaceDialogue(Day1Snapshot state, NarrativeNode node, bool hasChoices)
        {
            dialogueText.text = node.kind == "choice" ? node.text : NarrativePresentation.Body(node.speaker, node.text);
            dialogueSpeakerText.text = NarrativePresentation.Speaker(node.speaker, node.speakerId, node.id);
            dialogueNameplate.gameObject.SetActive(!hasChoices);
            if (!hasChoices)
            {
                workspaceHeldDialogue = dialogueText.text;
                workspaceHeldSpeaker = dialogueSpeakerText.text;
            }
            if (FormalServiceActive) return;
            // Other narrative scenes retain the already-approved full-width typography.
            SetDialogueTextStyle(dialogueText, 32, DialogueBodyColor);
            SetDialogueTextStyle(dialogueSpeakerText, 28, DialogueGoldColor);
            dialogueText.lineSpacing = 1.25f;
        }

        private void ApplyServiceWorkspaceLayout()
        {
            if (FormalNarrativeActive) { ApplyFormalNarrativePresentation(); return; }
            if (FormalServiceActive) { ApplyFormalServicePresentation(); return; }
            serviceWorkspaceVisible = UsesServiceWorkspace(backroomSnapshot, lastContent);
            if (!serviceWorkspaceVisible || characterViewport == null || dialoguePanel == null)
            {
                workspaceLayoutSnapshot = null;
                return;
            }

            // Legacy controls remain discoverable for compatibility, but their full-page surface
            // does not cover the simultaneous character/dialogue/tea composition.
            // Keep the legacy panel objects alive for serialized callers and old scene bindings;
            // the real controls are replaced by the tea workspace below. They are transparent
            // and do not intercept input, so this compatibility surface cannot cover the new page.
            teaPanel.SetActive(true);
            var legacyTeaGroup = teaPanel.GetComponent<CanvasGroup>();
            if (legacyTeaGroup == null) legacyTeaGroup = teaPanel.AddComponent<CanvasGroup>();
            legacyTeaGroup.alpha = 0f; legacyTeaGroup.interactable = false; legacyTeaGroup.blocksRaycasts = false;
            contextPanel?.SetActive(false);
            servicePanel?.SetActive(true);
            if (servicePanel != null)
            {
                var legacyServiceGroup = servicePanel.GetComponent<CanvasGroup>();
                if (legacyServiceGroup == null) legacyServiceGroup = servicePanel.AddComponent<CanvasGroup>();
            // Keep the information button callable for the existing evidence overlay; the
            // transparent group does not receive pointer hits, while its child listener remains
            // available to keyboard and programmatic callers.
            legacyServiceGroup.alpha = 0f; legacyServiceGroup.interactable = true; legacyServiceGroup.blocksRaycasts = false;
            legacyServiceGroup.ignoreParentGroups = true;
                SetTopLeft(servicePanel.GetComponent<RectTransform>(), 0, 0, 0, 0);
                var infoButton = servicePanel.transform.Find("InfoButton")?.GetComponent<Button>();
                if (infoButton != null) infoButton.interactable = true;
            }
            if (noticePanel != null && !HasFormalNotice)
                SetTopLeft(noticePanel.GetComponent<RectTransform>(), 48, 118, 780, 64);
            dialoguePanel.SetActive(lastPhase != Day1Phase.Feedback);
            if (lastPhase == Day1Phase.Brewing)
            {
                EnsureWorkspaceNameplate();
                dialogueText.text = string.IsNullOrEmpty(workspaceHeldDialogue) ? "（先把这一盏茶泡好。）" : workspaceHeldDialogue;
                dialogueSpeakerText.text = string.IsNullOrEmpty(workspaceHeldSpeaker) ? "椎名立希" : workspaceHeldSpeaker;
                dialogueNameplate.gameObject.SetActive(true);
                dialogueProgressText.text = "";
                advanceButton.gameObject.SetActive(false);
                actionPanel.SetActive(false);
            }

            var choiceCount = 0;
            if (choicesPanel.activeSelf)
                foreach (var button in choiceButtons)
                    if (button.gameObject.activeSelf) choiceCount++;

            var geometryOverwritten = characterViewport.anchorMin != new Vector2(0, 1) ||
                characterViewport.anchoredPosition.x != 48 || characterViewport.sizeDelta.x != 980;
            if (workspaceLayoutSnapshot == backroomSnapshot && workspaceLayoutText == dialogueText.text &&
                workspaceChoiceCount == choiceCount && !geometryOverwritten) return;
            workspaceLayoutSnapshot = backroomSnapshot;
            workspaceLayoutText = dialogueText.text;
            workspaceChoiceCount = choiceCount;

            SetTopLeft(sceneHeaderPanel.GetComponent<RectTransform>(), 48, 76, 980, 110);
            var headerImage = sceneHeaderPanel.GetComponent<Image>();
            if (headerImage != null) headerImage.enabled = false;
            SetTopLeft(sceneTitleText.rectTransform, 0, 0, 980, 48);
            SetTopLeft(sceneSubtitleText.rectTransform, 0, 54, 980, 36);
            SetTopLeft(sceneMetaText.rectTransform, 0, 92, 980, 30);
            WorkspaceText(sceneTitleText, 34, DialogueBodyColor);
            WorkspaceText(sceneSubtitleText, 24, DialogueGoldColor);
            WorkspaceText(sceneMetaText, 24, DialogueGoldColor);
            if (sceneDescriptionText != null) sceneDescriptionText.gameObject.SetActive(false);

            SetTopLeft(characterViewport, 48, 206, 980, 564);
            if (teaWorkspacePanel != null)
                SetTopLeft(teaWorkspacePanel.GetComponent<RectTransform>(), 1060, 160, 800, 650);
            LayoutTeaPreparationWorkspace();

            WorkspaceText(dialogueText, 32, DialogueBodyColor);
            dialogueText.lineSpacing = 1.25f;
            var hasChoices = choiceCount > 0;
            var choiceHeight = 0f;
            if (hasChoices)
            {
                var choiceLayout = choicesPanel.GetComponent<VerticalLayoutGroup>();
                if (choiceLayout != null)
                {
                    choiceLayout.padding = new RectOffset(18, 18, 12, 12);
                    choiceLayout.spacing = 10;
                    choiceLayout.childForceExpandHeight = false;
                    choiceLayout.childControlHeight = true;
                }
                foreach (var button in choiceButtons)
                {
                    if (!button.gameObject.activeSelf) continue;
                    var label = button.GetComponentInChildren<Text>(true);
                    WorkspaceText(label, 30, DialogueBodyColor);
                    label.alignment = TextAnchor.MiddleLeft;
                    Stretch(label.rectTransform, 24, 8, 24, 8);
                    // The assigned width is the final available width, independent of a stale rect.
                    var settings = label.GetGenerationSettings(new Vector2(1146, 0));
                    var height = Mathf.Max(76, label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings) / label.pixelsPerUnit + 20);
                    var element = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
                    element.minHeight = element.preferredHeight = height;
                    choiceHeight += height + 10;
                }
                choiceHeight += 14;
                SetTopLeft(choicesPanel.GetComponent<RectTransform>(), 48, 1044 - choiceHeight, 1230, choiceHeight);
            }

            var bodyWidth = 1158f;
            var bodySettings = dialogueText.GetGenerationSettings(new Vector2(bodyWidth, 0));
            var bodyHeight = dialogueText.cachedTextGeneratorForLayout.GetPreferredHeight(dialogueText.text ?? "", bodySettings) / dialogueText.pixelsPerUnit;
            // Reserve a separate final row for Continue; it must not share the last text line.
            var panelHeight = Mathf.Max(hasChoices ? 110 : 240, bodyHeight + (hasChoices ? 70 : 146));
            var panelTop = 1044 - panelHeight - (hasChoices ? choiceHeight + 14 : 0);
            SetTopLeft(dialoguePanel.GetComponent<RectTransform>(), 48, panelTop, 1230, panelHeight);
            SetTopLeft(dialogueText.rectTransform, 36, 48, bodyWidth, Mathf.Max(56, bodyHeight + 8));
            SetTopLeft(dialogueProgressText.rectTransform, 856, 10, 340, 32);
            WorkspaceText(dialogueProgressText, 24, DialogueGoldColor);
            dialogueProgressText.alignment = TextAnchor.MiddleRight;
            dialogueProgressText.gameObject.SetActive(!hasChoices);
            if (dialogueNameplate != null && dialogueNameplate.gameObject.activeSelf)
            {
                SetTopLeft(dialogueNameplate.rectTransform, 24, -42, 350, 72);
                SetTopLeft(dialogueSpeakerText.rectTransform, 24, 12, 302, 46);
                WorkspaceText(dialogueSpeakerText, 28, DialogueGoldColor);
                dialogueSpeakerText.alignment = TextAnchor.MiddleLeft;
            }

            SetTopLeft(advanceButton.GetComponent<RectTransform>(), 882, panelHeight - 74, 312, 60);
            WorkspaceButton(advanceButton);
            actionPanel.SetActive(lastPhase == Day1Phase.Ready);
            var actionsImage = actionPanel.GetComponent<Image>();
            if (actionsImage != null) actionsImage.enabled = false;
            var actionsLayout = actionPanel.GetComponent<HorizontalLayoutGroup>();
            if (actionsLayout != null) actionsLayout.enabled = false;
            SetTopLeft(actionPanel.GetComponent<RectTransform>(), 1300, 836, 560, 208);
            var actions = new[] { observeButton, conversationButton, brewButton };
            for (var i = 0; i < actions.Length; i++)
            {
                SetTopLeft(actions[i].GetComponent<RectTransform>(), 0, i * 72, 560, 64);
                WorkspaceButton(actions[i]);
            }

            if (observationCloseup != null && observationCloseup.activeSelf)
            {
                SetTopLeft(observationCloseup.GetComponent<RectTransform>(), 100, 302, 870, 360);
                SetTopLeft(observationTitle.rectTransform, 24, 16, 822, 40);
                observationObject.rectTransform.sizeDelta = new Vector2(806, 270);
            }
            if (lastPhase == Day1Phase.Feedback) LayoutWorkspaceFeedback();
        }

        private void LayoutWorkspaceFeedback()
        {
            SetTopLeft(feedbackPanel.GetComponent<RectTransform>(), 48, 664, 1230, 380);
            var image = feedbackPanel.GetComponent<Image>();
            if (image != null)
            {
                if (pageArt != null) Paint(image, "operating", "panel-dialogue");
                image.color = Color.white;
            }
            var artwork = feedbackPanel.transform.Find("ImportedArtwork");
            if (artwork != null) artwork.gameObject.SetActive(false);
            var caption = feedbackPanel.transform.Find("FeedbackCaption");
            if (caption != null) caption.gameObject.SetActive(false);
            SetTopLeft(feedbackTitleText.rectTransform, 32, 20, 1166, 48);
            WorkspaceText(feedbackTitleText, 32, DialogueGoldColor);
            var scroll = feedbackPanel.transform.Find("FeedbackScroll") as RectTransform;
            if (scroll != null) SetTopLeft(scroll, 32, 86, 1166, feedbackDetailsExpanded ? 104 : 194);
            WorkspaceText(feedbackBodyText, 30, DialogueBodyColor);
            SetTopLeft(feedbackDetailsButton.GetComponent<RectTransform>(), 32, 294, 260, 62);
            SetTopLeft(FeedbackContinueButton.GetComponent<RectTransform>(), 742, 294, 456, 62);
            WorkspaceButton(feedbackDetailsButton);
            WorkspaceButton(FeedbackContinueButton);
            var values = new[] { feedbackTeaText, feedbackDetailText, feedbackGradeText };
            for (var i = 0; i < values.Length; i++)
            {
                values[i].gameObject.SetActive(feedbackDetailsExpanded);
                WorkspaceText(values[i], 24, DialogueBodyColor);
                SetTopLeft(values[i].rectTransform, 32 + (i % 2) * 582, 194 + (i / 2) * 44, 560, 40);
            }
            feedbackMemoryText?.gameObject.SetActive(false);
        }

        private static void WorkspaceText(Text text, int size, Color color)
        {
            if (text == null) return;
            text.fontSize = size;
            text.color = color;
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1.25f;
            text.alignment = TextAnchor.UpperLeft;
        }

        private static void WorkspaceButton(Button button)
        {
            if (button == null) return;
            var label = button.GetComponentInChildren<Text>(true);
            WorkspaceText(label, 28, DialogueBodyColor);
            if (label != null) label.alignment = TextAnchor.MiddleCenter;
        }
    }
}
