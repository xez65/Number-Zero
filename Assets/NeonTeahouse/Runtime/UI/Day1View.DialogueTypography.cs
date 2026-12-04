using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    // Pilot for the existing narrative dialogue page. Other page categories retain their layout.
    public sealed partial class Day1View
    {
        private Text dialogueSpeakerText;
        private Image dialogueNameplate;
        private bool dialogueTypographyActive;
        private bool dialogueStatusWasVisible;
        private readonly Dictionary<Text, DialogueTextState> dialogueOriginalTexts = new Dictionary<Text, DialogueTextState>();
        private readonly Dictionary<Button, DialogueButtonState> dialogueOriginalButtons = new Dictionary<Button, DialogueButtonState>();
        private sealed class DialogueTextState
        {
            public int size; public Color color; public FontStyle style; public TextAnchor alignment;
            public bool bestFit, rich; public float spacing; public HorizontalWrapMode horizontal; public VerticalWrapMode vertical;
            public Vector2 offsetMin, offsetMax;
        }
        private sealed class DialogueButtonState { public Sprite normal; public SpriteState sprites; public Selectable.Transition transition; }
        private static readonly Color DialogueBodyColor = new Color32(233, 222, 195, 255);
        private static readonly Color DialogueGoldColor = new Color32(212, 180, 119, 255);
        private static readonly Color DialogueMutedColor = new Color32(212, 180, 119, 255);

        private void ApplyDialogueTypography(Day1Snapshot state, NarrativeNode node, bool hasChoices)
        {
            if (node == null) return;
            if (FormalNarrativeActive) { ApplyFormalNarrativePresentation(); return; }
            if (FormalServiceActive) { ApplyServiceWorkspaceDialogue(state, node, hasChoices); return; }
            if (LegacyServiceOwnedByFormal) return;
            if (pageArt == null) return;
            if (!dialogueTypographyActive) dialogueStatusWasVisible = statusText.gameObject.activeSelf;
            dialogueTypographyActive = true;
            statusText.gameObject.SetActive(false);
            if (dialogueNameplate == null)
            {
                dialogueNameplate = CreatePanel("DialogueNameplate", dialoguePanel.transform, Color.white).GetComponent<Image>();
                Paint(dialogueNameplate, "operating", "panel-name");
                dialogueNameplate.raycastTarget = false;
                dialogueSpeakerText = CreateText("DialogueSpeaker", dialogueNameplate.transform, LoadFont(), "", 30,
                    TextAnchor.MiddleLeft, DialogueGoldColor, Color.clear);
            }
            if (IsServiceWorkspaceNarrative(state, node))
            {
                ApplyServiceWorkspaceDialogue(state, node, hasChoices);
                return;
            }
            // Approved operating layout: chapter above a large title, then context. No heading in a nameplate.
            SetTopLeft(sceneHeaderPanel.GetComponent<RectTransform>(), 100, 50, 1700, 220);
            sceneHeaderPanel.GetComponent<Image>().enabled = false;
            SetTopLeft(sceneMetaText.rectTransform, 0, 0, 860, 42);
            SetTopLeft(sceneTitleText.rectTransform, 0, 74, 1200, 80);
            SetTopLeft(sceneSubtitleText.rectTransform, 2, 164, 1600, 42);
            SetDialogueTextStyle(sceneMetaText, 24, DialogueGoldColor);
            SetDialogueTextStyle(sceneTitleText, 60, DialogueBodyColor);
            SetDialogueTextStyle(sceneSubtitleText, 24, DialogueMutedColor);
            sceneMetaText.text = "第" + new[] { "一", "二", "三", "四" }[Mathf.Clamp(state.Day - 1, 0, 3)] + "日 / " + lastContent.title;

            SetTopLeft(characterViewport, 100, 250, 1600, 540);
            // Keep the approved 100px outside margin and 60px text inset. 25px extra panel height
            // accommodates the longest real 91-character node at 36px / 1.3 line spacing.
            SetTopLeft(dialoguePanel.GetComponent<RectTransform>(), 100, 670, 1700, hasChoices ? 118 : 260);
            SetTopLeft(dialogueText.rectTransform, 60, hasChoices ? 28 : 52, 1550, hasChoices ? 64 : 150);
            SetDialogueTextStyle(dialogueText, 36, DialogueBodyColor);
            dialogueText.lineSpacing = 1.3f;
            dialogueText.text = NarrativePresentation.Body(node.speaker, node.text);
            dialogueNameplate.gameObject.SetActive(!hasChoices);
            SetTopLeft(dialogueNameplate.rectTransform, 35, -47, 350, 78);
            SetTopLeft(dialogueSpeakerText.rectTransform, 24, 14, 302, 48);
            SetDialogueTextStyle(dialogueSpeakerText, 30, DialogueGoldColor);
            dialogueSpeakerText.alignment = TextAnchor.MiddleLeft;
            dialogueSpeakerText.text = NarrativePresentation.Speaker(node.speaker, node.speakerId, node.id);
            SetTopLeft(dialogueProgressText.rectTransform, 1320, hasChoices ? 2 : 8, 320, 36);
            SetDialogueTextStyle(dialogueProgressText, 24, DialogueMutedColor);
            dialogueProgressText.alignment = TextAnchor.MiddleRight;

            SetTopLeft(advanceButton.GetComponent<RectTransform>(), 1370, 276, 330, 88);
            SaveDialogueButton(advanceButton); SkinButton(advanceButton, "operating", "primary");
            var nextLabel = advanceButton.GetComponentInChildren<Text>(true);
            SetDialogueTextStyle(nextLabel, 30, DialogueBodyColor); nextLabel.alignment = TextAnchor.MiddleCenter;
            SetButtonLabel(advanceButton, "继续 →");
            actionPanel.SetActive(!hasChoices);
            SetTopLeft(actionPanel.GetComponent<RectTransform>(), 100, 946, 960, 88);
            actionPanel.GetComponent<Image>().enabled = false;
            var actionLayout = actionPanel.GetComponent<HorizontalLayoutGroup>(); if (actionLayout != null) actionLayout.enabled = false;
            var actions = new[] { observeButton, conversationButton, brewButton };
            for (var i = 0; i < actions.Length; i++)
            {
                var button = actions[i];
                SetTopLeft(button.GetComponent<RectTransform>(), i * 330, 0, 300, 88);
                SaveDialogueButton(button); button.interactable = false; SkinButton(button, "operating", "secondary");
                var text = button.GetComponentInChildren<Text>(true);
                SetDialogueTextStyle(text, 30, DialogueMutedColor); text.alignment = TextAnchor.MiddleCenter;
            }
            if (hasChoices)
            {
                SetTopLeft(choicesPanel.GetComponent<RectTransform>(), 100, 804, 1700, 240);
                var layout = choicesPanel.GetComponent<VerticalLayoutGroup>();
                if (layout != null) { layout.padding = new RectOffset(24, 24, 12, 12); layout.spacing = 12; layout.childForceExpandHeight = false; }
                foreach (var button in choiceButtons)
                {
                    var element = button.GetComponent<LayoutElement>(); if (element != null) { element.minHeight = 88; element.preferredHeight = 88; }
                    var text = button.GetComponentInChildren<Text>(true);
                    SetDialogueTextStyle(text, 30, DialogueBodyColor); text.alignment = TextAnchor.MiddleLeft;
                    Stretch(text.rectTransform, 32, 8, 32, 8);
                }
            }
            // Existing top controls keep their commands and modal protection; only their text roles change.
            SetDialogueTextStyle(statusText, 24, DialogueMutedColor);
            foreach (var button in new[] { topMenuButton, topSaveButton, topResetButton, settingsButton })
            {
                var label = button?.GetComponentInChildren<Text>(true);
                if (label != null) { SetDialogueTextStyle(label, 24, DialogueBodyColor); label.alignment = TextAnchor.MiddleCenter; }
            }
            if (tipActionLabel != null) tipActionLabel.gameObject.SetActive(false);
        }

        private void SaveDialogueText(Text text)
        {
            if (dialogueOriginalTexts.ContainsKey(text)) return;
            dialogueOriginalTexts.Add(text, new DialogueTextState { size=text.fontSize, color=text.color, style=text.fontStyle,
                bestFit=text.resizeTextForBestFit, rich=text.supportRichText, spacing=text.lineSpacing, alignment=text.alignment,
                horizontal=text.horizontalOverflow, vertical=text.verticalOverflow, offsetMin=text.rectTransform.offsetMin, offsetMax=text.rectTransform.offsetMax });
        }

        private void SaveDialogueButton(Button button)
        {
            if (dialogueOriginalButtons.ContainsKey(button)) return;
            dialogueOriginalButtons.Add(button,new DialogueButtonState {normal=button.GetComponent<Image>().sprite,sprites=button.spriteState,transition=button.transition});
            var label=button.GetComponentInChildren<Text>(true); if(label!=null) SaveDialogueText(label);
        }

        private void SetDialogueTextStyle(Text text, int size, Color color)
        {
            if (IsFormalServiceTransform(text.transform) || IsFormalNarrativeTransform(text.transform)) return;
            SaveDialogueText(text);
            text.fontSize = size; text.color = color; text.fontStyle = FontStyle.Normal;
            text.resizeTextForBestFit = false; text.supportRichText = false; text.lineSpacing = 1.3f;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = TextAnchor.UpperLeft;
        }

        private void ResetDialogueTypography()
        {
            if (FormalServiceActive || FormalNarrativeActive || LegacyServiceOwnedByFormal || !dialogueTypographyActive) return;
            dialogueTypographyActive = false;
            if (dialogueNameplate != null) dialogueNameplate.gameObject.SetActive(false);
            sceneHeaderPanel.GetComponent<Image>().enabled = true;
            actionPanel.GetComponent<Image>().enabled = true;
            statusText.gameObject.SetActive(dialogueStatusWasVisible);
            foreach(var pair in dialogueOriginalTexts)
            {
                var text=pair.Key; if(text==null) continue; var old=pair.Value;
                text.fontSize=old.size;text.color=old.color;text.fontStyle=old.style;text.alignment=old.alignment;
                text.resizeTextForBestFit=old.bestFit;text.supportRichText=old.rich;text.lineSpacing=old.spacing;
                text.horizontalOverflow=old.horizontal;text.verticalOverflow=old.vertical;
                text.rectTransform.offsetMin=old.offsetMin;text.rectTransform.offsetMax=old.offsetMax;
            }
            dialogueOriginalTexts.Clear();
            foreach(var pair in dialogueOriginalButtons)
            {
                if(pair.Key==null) continue;pair.Key.GetComponent<Image>().sprite=pair.Value.normal;
                pair.Key.spriteState=pair.Value.sprites;pair.Key.transition=pair.Value.transition;
            }
            dialogueOriginalButtons.Clear();
            ApplyProductionCopy();
        }
    }
}
