using System.Collections.Generic;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    // Imported artwork decorates the existing controls. Commands, saves and narrative
    // remain owned by Day1Bootstrap/Day1Flow; no preview state is copied into the campaign.
    public sealed partial class Day1View
    {
        [SerializeField] private PageArtCatalog pageArt;
        private bool pageArtBuilt;
        private readonly HashSet<Button> skinnedControls = new HashSet<Button>();
        private Slider teaTemperatureSlider, teaSteepSlider;
        private Image productArt, feedbackCup;
        private Text productDetails, journalState, journalCount;
        private GameObject journalPaper;
        private RectTransform cabinetViewport;
        private readonly Color paperInk = new Color(.19f, .13f, .10f);
        private readonly Color warmInk = new Color(.91f, .87f, .76f);
        private readonly Color goldInk = new Color(.83f, .71f, .47f);

        public PageArtCatalog ImportedPageArt => pageArt;
        public Slider TeaTemperatureSlider => teaTemperatureSlider;
        public Slider TeaSteepSlider => teaSteepSlider;

        public void ConfigurePageArt(PageArtCatalog catalog)
        {
            pageArt = catalog;
            if (Application.isPlaying) ApplyImportedPageArt();
        }

        private void LateUpdate() => ApplyImportedPageArt();

        public void ApplyImportedPageArt()
        {
            RefreshFormalBackroomPages();
            RefreshFormalUtilityPages();
            RefreshFormalArchivePages();
            RefreshFormalExtrasPages();
            if (dialoguePanel != null) ApplyProductionCopy();
            if (pageArt == null || dialoguePanel == null)
            {
                ApplyServiceWorkspaceLayout();
                return;
            }
            if (!pageArtBuilt)
            {
                pageArtBuilt = true;
                BuildImportedPages();
                RefreshFormalArchivePages();
                // Imported root panels are created after the startup menu was opened.
                // Restore the active overlay's layer before a restored backroom can cover it.
                RefreshModalInteraction();
            }
            // Existing rendering positions the same live controls for the fallback skin.
            // Reapply imported positions after that pass, including newly-created archive rows.
            LayoutImportedBrewing();
            LayoutImportedJournal();
            if (!UsesServiceWorkspace(backroomSnapshot, lastContent)) LayoutImportedFeedback();
            LayoutImportedSettings();
            SkinDynamicCards();
            if (teaPanel.activeSelf || feedbackPanel.activeSelf || PageVisible(backroomPanel)) servicePanel.SetActive(false);
            if (narrativeBackdrop != null) Paint(narrativeBackdrop, "operating", "panel-dialogue");
            teaTemperatureSlider.SetValueWithoutNotify(selectedTemperature);
            teaSteepSlider.SetValueWithoutNotify(selectedSteep);
            productArt.sprite = TeaProduct(selectedBase, selectedAddon, "brewing");
            productArt.enabled = productArt.sprite != null;
            productDetails.text = BaseName(selectedBase) + " × " + AddonName(selectedAddon) +
                "\n" + selectedTemperature + "°C · " + selectedSteep + " 秒";
            if (lastContent != null)
            {
                var gradeBase = lastPhase == Day1Phase.Feedback ? feedbackTeaText.text : "";
                feedbackCup.sprite = TeaProductFromLabel(gradeBase);
                feedbackCup.enabled = feedbackCup.sprite != null;
            }
            journalState.text = HasJournalDraftSession ? JournalDraftStatusText : IsWritingJournal ? "草稿" : "本夜手账已保存";
            journalCount.text = (journalInput.text ?? "").Length + " 字";
            if (journalPaper != null) journalPaper.SetActive(!HasFormalJournal && journalInput.gameObject.activeSelf);
            journalState.gameObject.SetActive(journalInput.gameObject.activeSelf);
            journalCount.gameObject.SetActive(journalInput.gameObject.activeSelf);
            var rows = Mathf.CeilToInt(cabinetCards.Count / (float)CabinetCardsPerRow);
            if (!HasFormalCabinet) cabinetCardRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(1728, Mathf.Max(662, rows * (CabinetCardHeight + CabinetCardRowGap)));
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (IsFormalServiceTransform(button.transform) || IsFormalNarrativeTransform(button.transform) || IsFormalUtilityTransform(button.transform) || IsFormalFinalUiTransform(button.transform) || IsFormalTeaGuidanceTransform(button.transform) || IsFormalBackroomTransform(button.transform) || IsFormalArchiveTransform(button.transform) || IsFormalCinematicTransform(button.transform) || IsFormalExtrasTransform(button.transform) || !skinnedControls.Add(button)) continue;
                GuiButtonMotion.Attach(button);
                SkinButton(button, PageFor(button.transform), button == newGameButton || button == saveJournalButton ||
                    button == BrewConfirmButton || button == FeedbackContinueButton ? "primary" : "secondary");
            }
            for (var i = 0; i < baseButtons.Count; i++)
                Paint(baseButtons[i].GetComponent<Image>(), "brewing", BaseIds[i] == selectedBase ? "button-choice-selected" : "button-choice-normal");
            for (var i = 0; i < addonButtons.Count; i++)
                Paint(addonButtons[i].GetComponent<Image>(), "brewing", AddonIds[i] == selectedAddon ? "button-choice-selected" : "button-choice-normal");
            foreach (var button in settingsPanel.GetComponentsInChildren<Button>(true))
                if (button.name.StartsWith("PresenterMode:") && !IsFormalUtilityTransform(button.transform))
                    Paint(button.GetComponent<Image>(), "settings", button.name == "PresenterMode:" + CurrentSettings.PresenterMode
                        ? "button-secondary-selected" : "button-secondary-normal");
            RefreshBackroomHub();
            if (lastPhase == Day1Phase.Narrative && backroomSnapshot != null)
            {
                var node = NarrativeSequencePlayer.Current(lastContent, backroomSnapshot);
                ApplyDialogueTypography(backroomSnapshot, node, node?.kind == "choice");
            }
            ApplyServiceWorkspaceLayout();
            RenderJournalDraftControls();
            EnsureGuiMotion();
            RefreshFormalUtilityPages();
            RefreshFormalArchivePages();
        }

        private void BuildImportedPages()
        {
            foreach (var text in GetComponentsInChildren<Text>(true))
                if (text != announcerText && !IsFormalServiceTransform(text.transform) && !IsFormalNarrativeTransform(text.transform) && !IsFormalUtilityTransform(text.transform) && !IsFormalFinalUiTransform(text.transform) && !IsFormalTeaGuidanceTransform(text.transform) && !IsFormalBackroomTransform(text.transform) && !IsFormalArchiveTransform(text.transform) && !IsFormalCinematicTransform(text.transform) && !IsFormalExtrasTransform(text.transform)) text.color = warmInk;
            Paint(sceneHeaderPanel.GetComponent<Image>(), "operating", "panel-name");
            Paint(contextPanel.GetComponent<Image>(), "operating", "panel-general");
            Paint(dialoguePanel.GetComponent<Image>(), "operating", "panel-dialogue");
            Paint(actionPanel.GetComponent<Image>(), "operating", "panel-general");
            Paint(choicesPanel.GetComponent<Image>(), "operating", "panel-general");
            Paint(servicePanel.GetComponent<Image>(), "operating", "panel-general");
            Paint(infoPanel.GetComponent<Image>(), "operating", "panel-modal");
            Paint(brewReviewPanel.GetComponent<Image>(), "brewing", "panel-modal");
            Paint(noticePanel.GetComponent<Image>(), "operating", "panel-toast");
            noticeText.color = warmInk;
            for (var i = 0; i < baseSprites.Length; i++) baseSprites[i] = pageArt.Find("brewing", "base-" + BaseIds[i]);
            for (var i = 0; i < addonSprites.Length; i++) addonSprites[i] = pageArt.Find("brewing", "addon-" + AddonIds[i].Replace('_', '-'));
            for (var i = 0; i < baseButtons.Count; i++) AddButtonIcon(baseButtons[i], baseSprites[i]);
            for (var i = 0; i < addonButtons.Count; i++) AddButtonIcon(addonButtons[i], addonSprites[i]);
            AddButtonIcon(observeButton, pageArt.Find("operating", "icon-observe"));
            AddButtonIcon(conversationButton, pageArt.Find("operating", "icon-talk"));
            AddButtonIcon(brewButton, pageArt.Find("operating", "icon-brew"));
            BuildImportedMenu();
            BuildImportedBrewing();
            BuildImportedJournal();
            BuildBackroomHub();
            FullPage(feedbackPanel, "feedback");
            Decoration(feedbackPanel.transform, "ResponsePanel", "feedback", "panel-general", 64, 100, 1040, 920);
            Decoration(feedbackPanel.transform, "TeaPanelArt", "feedback", "panel-general", 1132, 100, 724, 920);
            feedbackCup = Decoration(feedbackPanel.transform, "ServedTeaArt", "feedback", "recipe-osmanthus-white", 1320, 215, 340, 340);
            feedbackCup.preserveAspect = true;
            Caption(feedbackPanel.transform, "FeedbackCaption", "一盏茶后的回应", 116, 142, 860, 54, 36);
            if (!HasFormalSettings)
            {
                FullPage(settingsPanel, "settings");
                Decoration(settingsPanel.transform, "PreferencesFrame", "settings", "panel-general", 654, 100, 1196, 920);
                Decoration(settingsPanel.transform, "PreferencesTea", "settings", "recipe-osmanthus-white", 184, 612, 224, 224).preserveAspect = true;
            }
            AddPresenterModeButtons();
            if (!HasFormalCabinet)
            {
                FullPage(cabinetPanel, "cabinet");
                Box(cabinetLocationText, 96, 72, 1100, 40);
                Box(cabinetTitleText, 96, 122, 1100, 64);
                Box(cabinetHintText, 96, 196, 1400, 66);
                Box(cabinetSummaryText, 96, 270, 1400, 54);
                Box(cabinetBackButton, 1512, 96, 300, 76);
                Box(cabinetCardRoot, 96, 348, 1728, 662);
                var viewport = CreatePanel("CabinetViewport", cabinetPanel.transform, Color.clear);
                Box(viewport, 96, 348, 1728, 662);
                cabinetViewport = viewport.GetComponent<RectTransform>();
                viewport.AddComponent<RectMask2D>();
                cabinetCardRoot.transform.SetParent(cabinetViewport, false);
                Box(cabinetCardRoot, 0, 0, 1728, 662);
                var scroll = viewport.AddComponent<ScrollRect>();
                scroll.viewport = cabinetViewport;
                scroll.content = cabinetCardRoot.GetComponent<RectTransform>();
                scroll.horizontal = false;
                scroll.scrollSensitivity = 45;
                scroll.movementType = ScrollRect.MovementType.Clamped;
            }
            if (!HasFormalRecap)
            {
                FullPage(storyPanel, "backlog");
                Box(storyLocationText, 96, 72, 1100, 40);
                Box(storyTitleText, 96, 122, 1100, 64);
                Box(storyHintText, 96, 196, 1400, 66);
                Box(storyBackButton, 1512, 96, 300, 76);
                Box(storyRowRoot, 96, 300, 1728, 710);
            }
        }

        private void BuildImportedMenu()
        {
            if (HasFormalMenu) return;
            FullPage(menuPanel, "menu", "scene-tearoom-neon-rain");
            var hero = menuPanel.transform.Find("MenuHeroPanel");
            hero.GetComponent<Image>().color = Color.clear;
            Box(hero, 140, 160, 760, 650);
            hero.Find("MenuTitle").GetComponent<Text>().enabled = false;
            hero.Find("MenuTagline").GetComponent<Text>().enabled = false;
            var title = Decoration(hero, "ImportedTeapotTitle", "menu", "menu-teapot-title", 0, 0, 700, 260);
            title.preserveAspect = true;
            Decoration(hero, "ImportedTitleSteam", "menu", "menu-title-steam", 230, -50, 300, 200).preserveAspect = true;
            Decoration(hero, "ImportedTitleFlame", "menu", "menu-title-flame", 120, 180, 160, 120).preserveAspect = true;
            Caption(hero, "ImportedMenuTitle", "霓虹茶舍", 150, 96, 490, 96, 72);
            Caption(hero, "ImportedMenuTagline", "灯下有茶，也有未说完的故事。", 50, 264, 660, 44, 28);
            Box(newGameButton, 50, 320, 600, 84);
            Box(menuContinueButton, 50, 424, 600, 84);
            Box(menuSaveHintText, 50, 528, 650, 76);
            Box(menuStoryButton, 180, 830, 440, 82);
            Box(menuCabinetButton, 740, 830, 440, 82);
            Box(menuSettingsButton, 1300, 830, 440, 82);
            Box(menuStoryHintText, 180, 928, 440, 64);
            Box(menuCabinetHintText, 740, 928, 440, 64);
            Box(menuPanel.transform.Find("MenuSettingsCardHint"), 1300, 928, 440, 64);
        }

        private void BuildImportedBrewing()
        {
            FullPage(teaPanel, "brewing");
            Decoration(teaPanel.transform, "IngredientsFrame", "brewing", "panel-general", 64, 86, 768, 948);
            Decoration(teaPanel.transform, "ProductFrame", "brewing", "panel-general", 852, 86, 1004, 948);
            Caption(teaPanel.transform, "BaseCaption", "茶底", 120, 220, 610, 40, 30);
            Caption(teaPanel.transform, "AddonCaption", "辅料", 120, 470, 610, 40, 30);
            Caption(teaPanel.transform, "ParameterCaption", "水温与浸泡", 120, 716, 610, 40, 30);
            Caption(teaPanel.transform, "ProductCaption", "这一盏茶", 912, 132, 860, 50, 32);
            Decoration(teaPanel.transform, "ProductCard", "brewing", "panel-dialogue", 912, 320, 884, 440);
            productArt = Decoration(teaPanel.transform, "ProductArt", "brewing", "recipe-osmanthus-white", 952, 370, 340, 340);
            productArt.preserveAspect = true;
            productDetails = Caption(teaPanel.transform, "ProductDetails", "", 1336, 510, 410, 120, 28);
            teaTemperatureSlider = ParameterSlider("TeaTemperatureSlider", MinimumTemperature, MaximumTemperature, true);
            teaSteepSlider = ParameterSlider("TeaSteepSlider", MinimumSteepSeconds, MaximumSteepSeconds, false);
            // Presets and steppers remain compatible, but sliders own the imported layout.
            foreach (var name in new[] { "TemperatureRow", "SteepRow" }) teaPanel.transform.Find(name).gameObject.SetActive(false);
        }

        private Slider ParameterSlider(string name, int min, int max, bool temperature)
        {
            var slider = CreateSlider(name, teaPanel.transform, goldInk, min, max, temperature ? selectedTemperature : selectedSteep);
            slider.wholeNumbers = true;
            slider.onValueChanged.AddListener(value => {
                if (lastPhase != Day1Phase.Brewing || !CanInteract(teaPanel.transform)) return;
                if (temperature) selectedTemperature = Mathf.RoundToInt(value);
                else selectedSteep = Mathf.RoundToInt(value);
                RefreshBrewingButtons();
            });
            SkinSlider(slider, "brewing");
            return slider;
        }

        private void LayoutImportedBrewing()
        {
            FullRect(teaPanel);
            Box(teaPanel.transform.Find("TeaTitle"), 118, 130, 660, 54);
            Box(teaPreviewNameText, 1336, 395, 410, 90);
            teaPreviewNameText.alignment = TextAnchor.MiddleLeft;
            Box(teaPreviewText, 916, 790, 850, 100);
            LayoutIngredientGrid("BaseRow", baseButtons, 274);
            LayoutIngredientGrid("AddonRow", addonButtons, 520);
            Box(teaTemperatureSlider, 120, 782, 470, 60);
            Box(teaSteepSlider, 120, 908, 470, 60);
            PlaceStepper("TemperatureStepper", 600, 782);
            PlaceStepper("SteepStepper", 600, 908);
            Box(BrewConfirmButton, 1390, 922, 400, 78);
        }

        private void LayoutIngredientGrid(string rowName, List<Button> buttons, float top)
        {
            var row = teaPanel.transform.Find(rowName);
            Box(row, 116, top, 664, 172);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            if (layout != null) layout.enabled = false;
            for (var i = 0; i < buttons.Count; i++)
            {
                Box(buttons[i], (i % 2) * 340, (i / 2) * 90, 324, 78);
                var icon = buttons[i].transform.Find("ArtIcon");
                if (icon != null)
                {
                    icon.gameObject.SetActive(true);
                    Box(icon, 12, 14, 50, 50);
                    var label = buttons[i].transform.Find("Label").GetComponent<RectTransform>();
                    label.offsetMin = new Vector2(70, label.offsetMin.y);
                }
            }
        }

        private void PlaceStepper(string name, float left, float top)
        {
            var stepper = teaPanel.transform.Find(name);
            Box(stepper, left, top, 180, 110);
            var oldBackground = stepper.GetComponent<Image>();
            if (oldBackground != null) oldBackground.color = Color.clear;
            var layout = stepper.GetComponent<HorizontalLayoutGroup>();
            if (layout != null) layout.enabled = false;
            var controls = stepper.GetComponentsInChildren<Button>(true);
            if (controls.Length >= 2) { Box(controls[0], 0, 0, 78, 60); Box(controls[1], 96, 0, 78, 60); }
            var readout = name == "TemperatureStepper" ? temperatureValueText : steepValueText;
            Box(readout, 0, 64, 180, 40);
            readout.alignment = TextAnchor.MiddleCenter;
        }

        private void BuildImportedJournal()
        {
            if (HasFormalJournal) return;
            FullPage(backroomPanel, "journal");
            Decoration(backroomPanel.transform, "WritingFrame", "journal", "panel-general", 72, 86, 1776, 938);
            journalPaper = Decoration(backroomPanel.transform, "WritingPaper", "journal", "panel-journal", 640, 200, 1136, 644).gameObject;
            journalState = Caption(backroomPanel.transform, "JournalState", "", 680, 866, 1060, 48, 26);
            journalCount = Caption(backroomPanel.transform, "JournalCount", "", 728, 780, 944, 36, 24);
            journalCount.color = paperInk;
            journalInput.GetComponent<Image>().color = new Color(1, 1, 1, .08f);
            journalInput.textComponent.color = paperInk;
            journalPlaceholderText.color = new Color(.4f, .31f, .23f);
        }

        private void LayoutImportedJournal()
        {
            if (HasFormalJournal) return;
            FullRect(backroomPanel);
            Box(backroomPanel.transform.Find("JournalTitle"), 128, 140, 440, 64);
            Box(backroomPromptText, 680, 130, 1060, journalInput.gameObject.activeSelf ? 54 : 600);
            Box(journalInput, 728, 274, 944, 460);
            journalInput.textComponent.fontSize = 28;
            Box(journalArtImage, 160, 570, 300, 190);
            Box(backroomCabinetButton, 128, 814, 440, 76);
            Box(backroomCabinetHintText, 128, 904, 440, 50);
            Box(cabinetHotspotStatusText, 128, 962, 440, 36);
            Box(saveJournalButton, 1336, 930, 440, 78);
            if (HasJournalDraftSession)
            {
                Box(saveJournalButton, 680, 930, 440, 78);
                if (endNightButton != null) Box(endNightButton, 1336, 930, 440, 78);
                SetPageControlVisible(saveJournalButton, true);
                SetPageControlVisible(gateTitleText, false);
                SetPageControlVisible(gateDescriptionText, false);
                SetPageControlVisible(gateButton, false);
                return;
            }
            if (gateButton != null)
            {
                Box(gateTitleText, 128, 570, 440, 60);
                Box(gateDescriptionText, 128, 646, 440, 144);
                Box(gateButton, 1236, 930, 540, 78);
                SetPageControlVisible(gateTitleText, !IsWritingJournal);
                SetPageControlVisible(gateDescriptionText, !IsWritingJournal);
                SetPageControlVisible(gateButton, !IsWritingJournal);
                SetPageControlVisible(saveJournalButton, IsWritingJournal);
            }
        }

        private bool IsWritingJournal => (lastPhase == Day1Phase.Backroom || HasJournalDraftSession && lastPhase == Day1Phase.SliceComplete) && journalInput.interactable;

        private static void SetPageControlVisible(Component control, bool visible)
        {
            if (control == null) return;
            var group = control.GetComponent<CanvasGroup>();
            if (group == null) group = control.gameObject.AddComponent<CanvasGroup>();
            group.alpha = visible ? 1 : 0;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }

        private void LayoutImportedFeedback()
        {
            FullRect(feedbackPanel);
            Box(feedbackTitleText, 116, 222, 920, 80);
            Box(feedbackPanel.transform.Find("FeedbackScroll"), 116, 322, 920, feedbackDetailsExpanded ? 410 : 510);
            Box(feedbackDetailsButton, 116, 900, 280, 78);
            Box(FeedbackContinueButton, 560, 900, 476, 78);
            feedbackTeaText.gameObject.SetActive(true);
            feedbackDetailText.gameObject.SetActive(true);
            var values = new[] { feedbackTeaText, feedbackDetailText, feedbackGradeText };
            if (feedbackMemoryText != null) feedbackMemoryText.gameObject.SetActive(false);
            for (var i = 0; i < values.Length; i++) Box(values[i], 1196, 580 + i * 92, 600, 78);
        }

        private void LayoutImportedSettings()
        {
            if (HasFormalSettings) return;
            FullRect(settingsPanel);
            Box(settingsPanel.transform.Find("SettingsTitle"), 144, 150, 440, 96);
            Box(settingsPanel.transform.Find("VolumeLabel"), 722, 220, 420, 50);
            Box(volumeSlider, 1218, 216, 438, 60);
            Box(volumeValueText, 1680, 216, 130, 60);
            Box(settingsPanel.transform.Find("TipsLabel"), 722, 350, 440, 50);
            Box(settingsPanel.transform.Find("TipsHint"), 722, 410, 740, 80);
            Box(tipsToggle, 1620, 348, 80, 80);
            Box(settingsPanel.transform.Find("AutoSaveLabel"), 722, 400, 440, 50);
            Box(settingsPanel.transform.Find("AutoSaveHint"), 722, 580, 740, 80);
            Box(autoSaveToggle, 1620, 398, 80, 80);
            Box(dangerHeadingText, 722, 860, 180, 50);
            Box(clearSaveButton, 980, 850, 720, 78);
            Box(settingsCloseButton, 144, 930, 410, 84);
        }

        private void AddPresenterModeButtons()
        {
            Caption(settingsPanel.transform, "ModeCaption", "角色显示", 722, 700, 440, 48, 28);
            var modes = new[] { PresenterMode.FramePrimary, PresenterMode.CubismPrimary, PresenterMode.StaticOnly };
            var labels = new[] { "动态立绘", "实时立绘", "静态立绘" };
            for (var i = 0; i < modes.Length; i++)
            {
                var mode = modes[i];
                var button = CreateButton("PresenterMode:" + mode, settingsPanel.transform, LoadFont(), labels[i], 28);
                Box(button, 1150 + i * 215, 690, 200, 78);
                button.onClick.AddListener(() => {
                    if (!CanInteract(settingsPanel.transform)) return;
                    var next = CurrentSettings;
                    next.presenterMode = mode;
                    if (appliedSettings == null || !appliedSettings.SameAs(next))
                    {
                        appliedSettings = next.Clone();
                        SettingsChanged?.Invoke(next);
                    }
                    foreach (var choice in settingsPanel.GetComponentsInChildren<Button>(true))
                        if (choice.name.StartsWith("PresenterMode:") && !IsFormalUtilityTransform(choice.transform))
                            Paint(choice.GetComponent<Image>(), "settings", choice == button ? "button-secondary-selected" : "button-secondary-normal");
                });
            }
            if (HasFormalSettings) return;
            SkinSlider(volumeSlider, "settings");
            foreach (var toggle in new[] { tipsToggle, autoSaveToggle })
            {
                Paint(toggle.targetGraphic as Image, "settings", "checkbox-off");
                Paint(toggle.graphic as Image, "settings", "checkbox-on");
            }
        }

        private void SkinDynamicCards()
        {
            if (!HasFormalCabinet) foreach (var image in cabinetCardRoot.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "RecipeCard") Paint(image, "cabinet", "panel-recipe");
                if (image.name == "RecipeArt" && image.sprite != null)
                {
                    var replacement = pageArt.Find("cabinet", image.sprite.name);
                    if (replacement != null) image.sprite = replacement;
                }
            }
            if (!HasFormalRecap) foreach (var image in storyRowRoot.GetComponentsInChildren<Image>(true))
                if (image.name == "StoryEntry" || image.name == "TranscriptEntry") Paint(image, "backlog", "panel-chapter");
        }

        private string PageFor(Transform item)
        {
            if (backroomHubPanel != null && item.IsChildOf(backroomHubPanel.transform)) return "backroom";
            if (item.IsChildOf(teaPanel.transform)) return "brewing";
            if (item.IsChildOf(feedbackPanel.transform)) return "feedback";
            if (item.IsChildOf(backroomPanel.transform)) return "journal";
            if (item.IsChildOf(settingsPanel.transform)) return "settings";
            if (item.IsChildOf(cabinetPanel.transform)) return "cabinet";
            if (item.IsChildOf(storyPanel.transform)) return "backlog";
            if (item.IsChildOf(menuPanel.transform)) return "menu";
            return "operating";
        }

        private Sprite TeaProduct(string baseId, string addonId, string page)
        {
            var recipe = baseId == "white" && addonId == "osmanthus" ? "osmanthus-white" :
                baseId == "oolong" && addonId == "osmanthus" ? "osmanthus-oolong" :
                baseId == "black" && addonId == "honey" ? "honey-black" :
                baseId == "longjing" && addonId == "mint" ? "mint-longjing" :
                baseId == "white" && addonId == "aged_peel" ? "aged-white" : null;
            return pageArt.Find(page, recipe == null ? "base-" + baseId : "recipe-" + recipe);
        }

        private Sprite TeaProductFromLabel(string label)
        {
            foreach (var baseId in BaseIds)
                foreach (var addonId in AddonIds)
                    if (label.Contains(BaseName(baseId)) && label.Contains(AddonName(addonId))) return TeaProduct(baseId, addonId, "feedback");
            return null;
        }

        private void FullPage(GameObject panel, string page, string background = "scene-tearoom")
        {
            FullRect(panel);
            panel.GetComponent<Image>().color = new Color(.05f, .04f, .035f, 1);
            var image = Decoration(panel.transform, "ImportedBackground", page, background, 0, 0, 1920, 1080);
            image.transform.SetAsFirstSibling();
            var shade = Decoration(panel.transform, "ImportedShade", page, "", 0, 0, 1920, 1080);
            shade.color = new Color(.035f, .028f, .02f, page == "menu" ? .27f : .80f);
            shade.transform.SetSiblingIndex(1);
        }

        private static void FullRect(GameObject panel) => Stretch(panel.GetComponent<RectTransform>(), 0, 0, 0, 0);

        private Image Decoration(Transform parent, string name, string page, string asset, float x, float y, float w, float h)
        {
            var layer = parent.Find("ImportedArtwork");
            if (layer == null)
            {
                var root = new GameObject("ImportedArtwork", typeof(RectTransform));
                root.transform.SetParent(parent, false);
                Stretch(root.GetComponent<RectTransform>(), 0, 0, 0, 0);
                root.transform.SetAsFirstSibling();
                layer = root.transform;
            }
            var image = CreateArtImage(name, layer);
            Box(image, x, y, w, h);
            image.preserveAspect = false;
            image.raycastTarget = false;
            Paint(image, page, asset);
            return image;
        }

        private Text Caption(Transform parent, string name, string text, float x, float y, float w, float h, int size)
        {
            var result = CreateText(name, parent, LoadFont(), text, size, TextAnchor.UpperLeft, goldInk, Color.clear);
            result.raycastTarget = false;
            Box(result, x, y, w, h);
            return result;
        }

        private void Paint(Image image, string page, string asset)
        {
            if (image == null || IsFormalServiceTransform(image.transform) || IsFormalNarrativeTransform(image.transform) || IsFormalFinalUiTransform(image.transform) || IsFormalCinematicTransform(image.transform) || IsFormalExtrasTransform(image.transform) || string.IsNullOrEmpty(asset)) return;
            var sprite = pageArt.Find(page, asset);
            if (sprite == null) return;
            image.sprite = sprite;
            image.color = Color.white;
            image.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        }

        private void SkinButton(Button button, string page, string family)
        {
            if (button == null || IsFormalCinematicTransform(button.transform) || IsFormalFinalUiTransform(button.transform) || IsFormalServiceTransform(button.transform) || IsFormalNarrativeTransform(button.transform) || IsFormalUtilityTransform(button.transform) || IsFormalTeaGuidanceTransform(button.transform) || IsFormalExtrasTransform(button.transform)) return;
            Paint(button.targetGraphic as Image, page, "button-" + family + "-normal");
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState {
                highlightedSprite = pageArt.Find(page, "button-" + family + "-hover"),
                pressedSprite = pageArt.Find(page, "button-" + family + "-pressed"),
                selectedSprite = pageArt.Find(page, "button-" + family + "-selected"),
                disabledSprite = pageArt.Find(page, "button-" + family + "-disabled")
            };
            var text = button.GetComponentInChildren<Text>(true);
            if (text != null) text.color = warmInk;
        }

        private void SkinSlider(Slider slider, string page)
        {
            foreach (var image in slider.GetComponentsInChildren<Image>(true))
            {
                if (image.transform == slider.fillRect)
                {
                    // A second framed track on the changing fill creates a visible seam.
                    image.sprite = null;
                    image.color = new Color(goldInk.r, goldInk.g, goldInk.b, .4f);
                }
                else Paint(image, page, image.transform == slider.handleRect ? "slider-thumb" : "slider-track");
            }
        }

        private static void Box(Component target, float x, float y, float w, float h)
        {
            if (target != null) SetTopLeft(target.GetComponent<RectTransform>(), x, y, w, h);
        }
        private static void Box(GameObject target, float x, float y, float w, float h)
        {
            if (target != null) SetTopLeft(target.GetComponent<RectTransform>(), x, y, w, h);
        }
    }
}
