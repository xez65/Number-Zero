using System;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private string pendingEndingChoice;
        private Image narrativeBackdrop;
        public string CurrentNarrativeGuestId { get; private set; }

        private void RenderNarrativePage(Day1Snapshot state, Day1Content content)
        {
            var node = NarrativeSequencePlayer.Current(content, state);
            var finalChoice = state.Phase == Day1Phase.FinalChoice;
            var complete = state.Phase == Day1Phase.CampaignComplete;
            if (complete && TryRenderFormalSummary(state, content)) return;
            if (!finalChoice) pendingEndingChoice = null;
            dialoguePanel.SetActive(true);
            // Imported bust models may end inside the reading area. An opaque reading surface
            // gives them a deliberate crop instead of exposing the mesh's lower edge.
            if (!FormalServiceActive && !FormalNarrativeActive && narrativeBackdrop == null)
            {
                var backdrop = new GameObject("NarrativeBackdrop", typeof(RectTransform), typeof(Image));
                backdrop.transform.SetParent(dialoguePanel.transform, false);
                backdrop.transform.SetAsFirstSibling();
                Stretch(backdrop.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
                narrativeBackdrop = backdrop.GetComponent<Image>();
                narrativeBackdrop.color = new Color(.045f, .04f, .065f, 1f);
                narrativeBackdrop.raycastTarget = false;
            }
            if (narrativeBackdrop != null) narrativeBackdrop.gameObject.SetActive(!FormalServiceActive && !FormalNarrativeActive);
            actionPanel.SetActive(false);
            teaPanel.SetActive(false);
            feedbackPanel.SetActive(false);
            SetPageVisible(backroomPanel, false, .2f);
            contextPanel?.SetActive(false);
            servicePanel?.SetActive(false);
            sceneHeaderPanel?.SetActive(true);
            observeButton.interactable = conversationButton.interactable = brewButton.interactable = false;
            var options = finalChoice
                ? content.narrative.endings.Where(x => CampaignFinale.CanChooseEnding(state, x.id)).Select(x => new NarrativeOption { id = x.id, label = x.label }).ToArray()
                : node?.kind == "choice" ? node.options : Array.Empty<NarrativeOption>();
            choicesPanel.SetActive(options.Length > 0);
            RecordChoicesShown(options.Length > 0);
            Array.Clear(lastChoiceIds, 0, lastChoiceIds.Length);
            for (var i = 0; i < choiceButtons.Count; i++)
            {
                var visible = i < options.Length;
                choiceButtons[i].gameObject.SetActive(visible);
                choiceButtons[i].interactable = visible;
                if (!visible) continue;
                lastChoiceIds[i] = options[i].id;
                choiceLabels[i].text = finalChoice ? EndingDescription(options[i].id) : options[i].label;
            }
            CurrentDialogueLineKey = node?.id;
            CurrentNarrativeGuestId = node?.guestId;
            CurrentDialogueLine = node?.kind == "line" ? new DialogueLine {
                id = node.id, speakerId = node.speakerId, speaker = node.speaker, text = node.text } : null;
            if (finalChoice)
                dialogueText.text = "面对天亮\n我想怎样走下去？";
            else if (complete)
            {
                var label = EndingDescription(state.endingChoice);
                dialogueText.text = label + "\n四日故事已完成。\n" +
                    CampaignFinale.OutcomeSummary(state.tomoriOutcome) +
                    "\n\n立希的四日回望\n回忆度 " + state.Memory + " / 100　共情度 " + state.Empathy + " / 100　执念值 " + state.Obsession + " / 100";
            }
            else dialogueText.text = node == null ? string.Empty :
                (node.kind == "choice" ? node.text : NarrativePresentation.Speaker(node.speaker, node.speakerId, node.id) + "\n" + NarrativePresentation.Body(node.speaker, node.text));
            if (sceneTitleText != null) sceneTitleText.text = finalChoice ? "面对天亮" : complete ? "四日之后" : NarrativePresentation.Title(node?.title);
            if (sceneSubtitleText != null) sceneSubtitleText.text = node?.context ?? "当下 · 茶舍";
            if (sceneMetaText != null) sceneMetaText.text = state.Day + " / 四日";
            if (sceneDescriptionText != null) sceneDescriptionText.text = string.Empty;
            conversationPreviewComplete = false;
            advanceButton.gameObject.SetActive(!complete && options.Length == 0 || finalChoice);
            advanceButton.interactable = finalChoice ? !string.IsNullOrEmpty(pendingEndingChoice) : !complete && node?.kind == "line";
            SetButtonLabel(advanceButton, finalChoice ? "确认这个方向" : "继续");
            if (dialogueProgressText != null)
                dialogueProgressText.text = complete ? "已完成" : options.Length > 0 ? "选择回应" : "继续阅读";
            ApplyServiceLayout();
            // A long action paragraph must have real reading space; do not shrink text to fit.
            if (!FormalServiceActive && !FormalNarrativeActive)
            {
            SetBottomLeft(dialoguePanel.GetComponent<RectTransform>(), 24f,
                options.Length > 0 ? 272f : 24f, 1272f, options.Length > 0 ? 160f : 380f);
            Stretch(dialogueText.rectTransform, 24f, 48f, 24f, options.Length > 0 ? 12f : 96f);
            dialogueText.fontSize = 26;
            dialogueText.resizeTextForBestFit = false;
            dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dialogueText.verticalOverflow = VerticalWrapMode.Truncate;
            }
            RenderNarrativeArt(state, true);
            RefreshObservationCloseup(state, content);
            CloseCabinetIfItsEntryLeft();
            CloseStoryRecapIfTheMenuLeft();
            RefreshModalInteraction();
            ApplyStoryFocus();
            RenderAnnouncement();
            ApplyImportedPageArt();
            RefreshDialogueReveal();
            RefreshReadingControls(true);
        }

        private static string EndingDescription(string id)
        {
            switch (id)
            {
                case "keep-light": return "留灯　留在茶馆";
                case "old-aroma": return "旧香　追查过去，营救爱音";
                default: return "静灯　离开茶馆";
            }
        }

        private void BuildNarrativeTranscript(System.Collections.Generic.IReadOnlyList<Day1StoryRow> rows)
        {
            if (storyRowRoot == null) return;
            var viewport = CreatePanel("TranscriptViewport", storyRowRoot.transform, new Color(.07f, .06f, .055f, .94f));
            Stretch(viewport.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            viewport.AddComponent<RectMask2D>();
            storyRows.Add(viewport);
            var content = CreatePanel("TranscriptContent", viewport.transform, Color.clear).GetComponent<RectTransform>();
            var scroll = storyRowRoot.GetComponent<ScrollRect>() ?? storyRowRoot.AddComponent<ScrollRect>();
            scroll.enabled = true;
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            var top = 24f;
            var font = LoadFont();
            foreach (var row in rows)
            {
                if (row == null) continue;
                var title = CreateText("TranscriptTitle", content, font, row.Title, 26,
                    TextAnchor.UpperLeft, Color.white, Color.clear);
                var width = StoryRowWidth - 64f;
                var titleHeight = LayoutTranscriptText(title, top, width, 32);
                top += titleHeight + 20f;
                var body = CreateText("TranscriptBody", content, font, row.Body, 24,
                    TextAnchor.UpperLeft, Color.white, Color.clear);
                var height = LayoutTranscriptText(body, top, width, 30);
                top += height + 32f;
            }
            SetTopLeft(content, 0f, 0f, StoryRowWidth, top);
            scroll.verticalNormalizedPosition = 1f;
        }

        private static float LayoutTranscriptText(Text text, float top, float width, int size)
        {
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1.3f;
            text.raycastTarget = false;
            SetTopLeft(text.rectTransform, 32, top, width, 1);
            // Fix the actual width and style before measuring; multi-line chapter headings
            // must reserve their own space rather than overflow a fixed 44px row.
            var height = Mathf.Ceil(text.preferredHeight) + 16;
            SetTopLeft(text.rectTransform, 32, top, width, height);
            return height;
        }
    }
}
