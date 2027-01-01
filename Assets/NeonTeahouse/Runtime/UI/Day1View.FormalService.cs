using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI.Production;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [SerializeField] private FormalServicePage formalServicePage;
        private ServicePageBindings legacyServiceBindings;
        private bool formalServicePrepared, formalServiceBound, formalServiceActive, formalServiceFailed;
        private CanvasGroup legacyFeedbackGroup, legacyTeaGroup, legacyInfoGroup, legacyObservationGroup;
        public bool FormalServiceActive => formalServiceActive && formalServicePage != null;
        public FormalServicePage FormalServicePage => formalServicePage;

        // Called before Wire's guard. It does not swap any legacy reference or subscribe a listener.
        private void PrepareFormalServiceBindingsBeforeWire()
        {
            if (formalServicePrepared || formalServiceFailed) return;
            if (formalServicePage == null) formalServicePage = GetComponentInChildren<FormalServicePage>(true);
            // Installation is explicit in the scene. A Resources asset alone must never migrate
            // old scenes or PlayMode fixtures to a different UI during Awake or Render.
            if (formalServicePage == null) return;
            if (!formalServicePage.ValidateBindings(out var reason))
            {
                Debug.LogError(reason, formalServicePage);
                formalServiceFailed = true;
                formalServicePage.gameObject.SetActive(false);
                formalServicePage = null;
                return;
            }
            // The only logical-to-legacy conversion. Children remain in 640 × 360 units.
            var rect = (RectTransform)formalServicePage.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1); rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(640, 360); rect.localScale = Vector3.one * 3;
            if (menuPanel != null) rect.SetSiblingIndex(menuPanel.transform.GetSiblingIndex());
            formalServicePage.gameObject.SetActive(false);
            formalServicePrepared = true;
        }

        // Render calls this before reading or writing presentation fields.
        private void PrepareFormalServiceRender(Day1Snapshot state, Day1Content content)
        {
            if (state == null || content == null) return;
            Wire(); // Finishes the legacy controls once, including baked scenes rendered before Awake.
            PrepareFormalServiceBindingsBeforeWire();
            PrepareFormalNarrativeBindings();
            if (formalServicePage == null) return;
            if (!formalServiceBound)
            {
                // Build legacy decorative pages while references still point at legacy objects.
                if (pageArt != null && !pageArtBuilt) ApplyImportedPageArt();
                EnsureWorkspaceNameplate();
                if (legacyServiceBindings == null) legacyServiceBindings = new ServicePageBindings(this);
                BindFormalServiceControls();
                EnsureGameplayV2Attached();
                formalServiceBound = true;
                formalServicePage.ApplyTheme();
            }
            var useFormal = UsesServiceWorkspace(state, content);
            RefreshFormalNarrativeAvailability(state, useFormal);
            formalServicePage.feedbackPanel.SetActive(useFormal && state.Phase == Day1Phase.Feedback);
            if (useFormal == formalServiceActive) return;
            ResetDialogueTypography();
            if (revealDialogue) dialogueReveal.SetPaused(true); // closes the mouth through the existing event
            if (dialogueRevealMesh != null) dialogueRevealMesh.enabled = false;
            dialogueRevealMesh = null;
            var eventSystem = EventSystem.current;
            var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            if (selected != null && (VisibleModal == null || !selected.transform.IsChildOf(VisibleModal.transform)))
                EventSystem.current.SetSelectedGameObject(null);
            focusBeforeModal = null; focusAnchorPhase = null;
            formalServiceActive = useFormal;
            SetFormalToolbarActive(useFormal);
            serviceWorkspaceVisible = useFormal;
            if (useFormal) AdoptFormalServiceBindings();
            else legacyServiceBindings.Restore(this);
            legacyServiceBindings.SetVisible(!useFormal);
            SetPageVisible(formalServicePage.gameObject, useFormal, .2f);
            SetLegacyServiceSurfacesSuppressed(useFormal);
            // A replacement mesh resumes the same reveal session; it does not create a story event.
            if (revealDialogue && dialogueText != null)
            {
                dialogueRevealMesh = dialogueText.GetComponent<StableDialogueRevealText>();
                if (dialogueRevealMesh == null)
                    dialogueRevealMesh = dialogueText.gameObject.AddComponent<StableDialogueRevealText>();
                dialogueRevealMesh.SetText(revealingText ?? "", revealingText ?? "");
                dialogueRevealMesh.SetVisibleSourceLength(dialogueReveal.State.VisibleUtf16Length);
            }
        }

        private bool IsFormalServiceTransform(Transform target) => formalServicePage != null && target != null &&
            (target == formalServicePage.transform || target.IsChildOf(formalServicePage.transform));

        private void AdoptFormalServiceBindings()
        {
            var page = formalServicePage;
            characterViewport = page.characterViewport;
            sceneHeaderPanel = page.header; sceneTitleText = page.title; sceneSubtitleText = page.subtitle; sceneMetaText = page.meta;
            dialoguePanel = page.dialoguePanel; dialogueText = page.body; dialogueSpeakerText = page.speaker;
            dialogueNameplate = page.nameplate; dialogueProgressText = page.progress; advanceButton = page.advance;
            choicesPanel = page.choicesPanel; actionPanel = page.actionPanel;
            observeButton = page.observe; conversationButton = page.converse; brewButton = page.brew;
            choiceButtons.Clear(); choiceButtons.AddRange(page.choices);
            choiceLabels.Clear(); choiceLabels.AddRange(page.choiceLabels);
        }

        private void BindFormalServiceControls()
        {
            var page = formalServicePage;
            page.advance.onClick.AddListener(() => RunFormalControl(page.advance, OnAdvanceClicked));
            page.observe.onClick.AddListener(() => RunFormalControl(page.observe, () => Raise(Day1Command.Observe())));
            page.converse.onClick.AddListener(() => RunFormalControl(page.converse, () => Raise(Day1Command.OpenConversation())));
            page.brew.onClick.AddListener(() => RunFormalControl(page.brew, () => Raise(Day1Command.OpenBrewing())));
            page.information.onClick.AddListener(() => RunFormalControl(page.information, () => OpenTeaGuidance(TeaGuidancePage.TodayNotes)));
            if (page.choiceInformation != null)
                page.choiceInformation.onClick.AddListener(() => RunFormalControl(page.choiceInformation, () => OpenTeaGuidance(TeaGuidancePage.TodayNotes)));
            page.feedbackContinue.onClick.AddListener(() => RunFormalControl(page.feedbackContinue, () => Raise(Day1Command.ContinueFeedback())));
            page.feedbackDetailsButton.onClick.AddListener(() => RunFormalControl(page.feedbackDetailsButton, () => {
                feedbackDetailsExpanded = !feedbackDetailsExpanded; ApplyFeedbackDetails(); ApplyFormalServicePresentation();
            }));
            for (var i = 0; i < page.choices.Length; i++)
            {
                var index = i;
                page.choices[i].onClick.AddListener(() => RunFormalControl(page.choices[index], () => OnChoiceClicked(index)));
            }
            BindFormalTeaControls();
            BindTeaGuidanceEntry();
        }

        private void RunFormalControl(Selectable control, Action action)
        {
            if (FormalServiceActive && control != null && control.gameObject.activeInHierarchy && control.IsInteractable() &&
                CanInteract(control.transform)) action();
        }

        private void BindFormalTeaControls()
        {
            var page = formalServicePage;
            if (teaWorkspacePanel != null && teaWorkspacePanel != page.teaPanel) teaWorkspacePanel.SetActive(false);
            teaWorkspacePanel = page.teaPanel;
            preparationTitle = page.preparationTitle; preparationStatus = page.preparationStatus;
            preparationSelection = page.preparationSelection; preparationTemperature = page.preparationTemperature;
            infusionTime = page.infusionTime; preparationTemperatureSlider = page.temperatureSlider;
            infusionProgress = page.infusionProgress; preparationCup = page.cup; preparationTeaImage = page.cupArt;
            preparationLeafImage = page.leavesInCup; preparationLidImage = page.lid;
            FormalTeaLidArt.Bind(page, Resources.Load<Sprite>(FormalTeaLidArt.ResourcePath));
            preparationAction = page.preparationAction; preparationReset = page.preparationReset;
            preparationTemperatureSlider.onValueChanged.AddListener(value => {
                if (!preparationRefreshing && CanEditTea()) TeaInput("temperature", value: Mathf.RoundToInt(value));
            });
            for (var i = 0; i < 4; i++)
            {
                var id = BaseIds[i]; var addonId = AddonIds[i]; var index = i;
                preparationLeaves[i] = page.leaves[i]; preparationAddons[i] = page.addons[i];
                page.leafIcons[i].sprite = FormalTeaLeafSprite(id, page.leafIcons[i].sprite);
                page.leafIcons[i].overrideSprite = null;
                if (page.addonIcons != null && i < page.addonIcons.Length && page.addonIcons[i] != null)
                {
                    page.addonIcons[i].sprite = FormalTeaAddonSprite(addonId, page.addonIcons[i].sprite);
                    page.addonIcons[i].overrideSprite = null;
                    page.addonIcons[i].enabled = page.addonIcons[i].sprite != null;
                }
                var drag = page.leaves[i].GetComponent<TeaWorkspaceDrag>();
                if (drag == null) drag = page.leaves[i].gameObject.AddComponent<TeaWorkspaceDrag>();
                drag.Configure(CanEditTea, pointer => DropTeaIntoCup("base", id, pointer.position, pointer.pressEventCamera), page.leafIcons[i]);
                page.leaves[i].onClick.AddListener(() => {
                    if (MobileLayoutRuntime.IsMobileLayout && CanEditTea())
                        RunFormalControl(page.leaves[index], () => TeaInput("base", id));
                });
                BindTeaIngredientSubmit(page.leaves[i], id);
                page.addons[i].onClick.AddListener(() => RunFormalControl(page.addons[index], () => TeaInput("addon", addonId)));
            }
            page.preparationReset.onClick.AddListener(() => RunFormalControl(page.preparationReset, () => TeaInput("reset")));
            page.preparationAction.onClick.AddListener(() => RunFormalControl(page.preparationAction, TeaPreparationAction));
        }

        private void ApplyFormalServicePresentation()
        {
            if (!FormalServiceActive || backroomSnapshot == null) return;
            RefreshFormalToolbarLayout();
            var page = formalServicePage; var state = backroomSnapshot;
            serviceWorkspaceVisible = true;
            page.subtitle.text = "当下 · 茶馆";
            SetLegacyServiceSurfacesSuppressed(true);
            if (contextPanel != null) contextPanel.SetActive(false);
            var hasChoices = choicesPanel.activeSelf;
            RecordChoicesShown(hasChoices);
            if (lastPhase == Day1Phase.Brewing)
            {
                dialoguePanel.SetActive(true); actionPanel.SetActive(false); advanceButton.gameObject.SetActive(false);
                var customerHint = lastContent?.teaProfile?.hint;
                if (!string.IsNullOrEmpty(customerHint))
                {
                    dialogueSpeakerText.text = (lastContent?.customer?.name ?? "来客") + " · 点茶线索";
                    dialogueText.text = customerHint;
                }
                else
                {
                    dialogueText.text = string.IsNullOrEmpty(workspaceHeldDialogue) ? "（先把这一盏茶泡好。）" : workspaceHeldDialogue;
                    dialogueSpeakerText.text = string.IsNullOrEmpty(workspaceHeldSpeaker) ? "椎名立希" : workspaceHeldSpeaker;
                }
            }
            else if (CurrentDialogueLine != null)
            {
                dialogueText.text = NarrativePresentation.Body(CurrentDialogueLine.speaker, CurrentDialogueLine.text);
                dialogueSpeakerText.text = NarrativePresentation.Speaker(CurrentDialogueLine.speaker, CurrentDialogueLine.speakerId, CurrentDialogueLineKey);
                workspaceHeldDialogue = dialogueText.text; workspaceHeldSpeaker = dialogueSpeakerText.text;
            }
            else if (lastPhase != Day1Phase.Narrative)
            {
                var text = dialogueText.text ?? "";
                if (text.StartsWith("观察记录\n", StringComparison.Ordinal) || text.StartsWith("回应\n", StringComparison.Ordinal))
                    dialogueText.text = text.Substring(text.IndexOf('\n') + 1);
                dialogueSpeakerText.text = lastPhase == Day1Phase.Observation ? "椎名立希 · 观察" : "椎名立希";
            }
            if (lastPhase == Day1Phase.Ready)
            {
                dialogueSpeakerText.text = "当前安排";
                dialogueText.text = state.Observed && state.ConversationResolved
                    ? "水温和材料都可以调整；注水后，这一盏便不能再改了。"
                    : !state.Observed && !state.ConversationResolved
                        ? "可以先观察她带来的东西，也可以先听她说说来意。"
                        : state.Observed ? "东西看过了，再听她说说来意。" : "交谈之后，再看看她带来的东西。";
            }
            dialoguePanel.SetActive(lastPhase != Day1Phase.Feedback);
            page.information.gameObject.SetActive(lastPhase != Day1Phase.Ready && lastPhase != Day1Phase.Feedback && !hasChoices);
            if (lastPhase == Day1Phase.Ready)
            {
                SetButtonLabel(page.observe, state.Observed ? "观察 · 已阅" : "观察");
                var observeBorder = page.observe.GetComponentInChildren<FormalPixelBorder>(true);
                if (observeBorder != null) observeBorder.marked = state.Observed;
                SetButtonLabel(page.converse, state.ConversationResolved ? "交谈 · 已毕" : "交谈");
                var converseBorder = page.converse.GetComponentInChildren<FormalPixelBorder>(true);
                if (converseBorder != null) converseBorder.marked = state.ConversationResolved;
                var brewReady = state.Observed && state.ConversationResolved && !state.Brewed;
                SetButtonLabel(page.brew, state.Brewed ? "已奉茶" : brewReady ? "开始备茶" : "备茶 · 未就绪");
                var brewBorder = page.brew.GetComponentInChildren<FormalPixelBorder>(true);
                if (brewBorder != null) brewBorder.marked = brewReady;
            }
            page.feedbackPanel.SetActive(lastPhase == Day1Phase.Feedback);
            page.feedbackTitle.text = feedbackTitleText.text;
            page.feedbackBody.text = feedbackBodyText.text + (feedbackDetailsExpanded
                ? "\n\n" + feedbackTeaText.text + "\n" + feedbackDetailText.text + "\n" + feedbackGradeText.text : "");
            page.feedbackDetails.gameObject.SetActive(false);
            SetButtonLabel(page.feedbackDetailsButton, feedbackDetailsExpanded ? "收起茶记" : "查看茶记");
            SetButtonLabel(page.feedbackContinue, "继续交谈");
            if (lastPhase == Day1Phase.Feedback)
            {
                var detailsNav = page.feedbackDetailsButton.navigation;
                detailsNav.mode = Navigation.Mode.Explicit; detailsNav.selectOnRight = page.feedbackContinue; detailsNav.selectOnLeft = null;
                page.feedbackDetailsButton.navigation = detailsNav;
                var contNav = page.feedbackContinue.navigation;
                contNav.mode = Navigation.Mode.Explicit; contNav.selectOnLeft = page.feedbackDetailsButton; contNav.selectOnRight = null;
                page.feedbackContinue.navigation = contNav;
            }
            page.task.text = state.Brewed ? "已奉茶" :
                lastPhase == Day1Phase.Brewing ? "备茶中" :
                lastPhase == Day1Phase.Ready && state.Observed && state.ConversationResolved ? "可备茶" : "茶客在座";
            page.preparationStatus.text = lastPhase == Day1Phase.Brewing ? preparationStatus.text : TeaPreparationPrerequisite(state);
            ApplyTeaGuidanceStatus();
            if (lastPhase != Day1Phase.Brewing) page.preparationSelection.text = "";
            ApplyFormalTeaConsoleVisuals(page, state);
            var currentTemp = displayedPreparation?.temperature ?? 80;
            var temperatureColor = !page.temperatureSlider.interactable
                ? (Color)page.theme.secondary
                : currentTemp <= 75
                    ? (Color)page.theme.neonCyan
                    : currentTemp >= 85
                        ? (Color)new Color32(236, 122, 82, 255)
                        : (Color)page.theme.gold;
            if (page.temperatureSlider.targetGraphic != null) page.temperatureSlider.targetGraphic.color = temperatureColor;
            if (page.temperatureSlider.fillRect != null)
                page.temperatureSlider.fillRect.GetComponent<Image>().color = temperatureColor;
            page.preparationTemperature.color = temperatureColor;
            page.infusionTime.color = page.theme.neonCyan;
            page.observationTitle.color = page.theme.neonCyan;
            page.teaControls.alpha = 1; // Opaque palette and readable disabled states; never fade the whole page.
            for (var i = 0; i < 4; i++)
            {
                var mark = page.leaves[i].GetComponentInChildren<FormalPixelBorder>(true);
                if (mark != null) mark.marked = displayedPreparation?.baseId == BaseIds[i];
                var addonMark = page.addons[i].GetComponentInChildren<FormalPixelBorder>(true);
                // The flow creates its session lazily on the first input; show the same default before then.
                var addonId = state.teaPreparation?.version == 1 ? state.teaPreparation.addonId : "osmanthus";
                if (addonMark != null) addonMark.marked = lastPhase == Day1Phase.Brewing && addonId == AddonIds[i];
            }
            page.observationPanel.SetActive(observationCloseup != null && observationCloseup.activeSelf);
            // The evidence occupies the inactive tea workspace; the customer's face and
            // hands remain visible while Taki reads. Leaving observation restores the cup.
            page.teaPanel.SetActive(!page.observationPanel.activeSelf);
            if (page.observationPanel.activeSelf)
            {
                page.observationTitle.text = observationTitle.text;
                page.observationArt.sprite = observationObject.sprite;
            }
            var readingKey = (CurrentDialogueLineKey ?? (state.Day + ":" + state.Phase)) +
                (lastPhase == Day1Phase.Feedback && feedbackDetailsExpanded ? ":details" : "");
            page.RefreshReading(hasChoices, readingKey, workspaceHeldDialogue);
        }

        private void ApplyFormalTeaConsoleVisuals(FormalServicePage page, Day1Snapshot state)
        {
            var theme = page.theme;
            var brewing = state.Phase == Day1Phase.Brewing;
            var stage = displayedPreparation?.stage ?? TeaPreparationStage.Preparing;
            var baseId = displayedPreparation?.baseId;
            var addonId = displayedPreparation?.addonId ?? "osmanthus";

            var emptySprite = FormalEmptyCupSprite(page.cupArt.sprite);
            var showBrewedCup = brewing && stage == TeaPreparationStage.Ready;
            page.cupArt.sprite = showBrewedCup ? FormalBrewedCupSprite(baseId, addonId, emptySprite) : emptySprite;
            if (!brewing && state.Brewed)
            {
                page.leavesInCup.enabled = false;
                page.lid.gameObject.SetActive(false);
            }
            if (page.cupSteamArt != null)
            {
                var showSteam = showBrewedCup || (brewing && stage == TeaPreparationStage.Steeping);
                page.cupSteamArt.gameObject.SetActive(showSteam);
                if (showSteam && !GuiMotionPreferences.ReducedMotion)
                {
                    var pulse = 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.2f);
                    page.cupSteamArt.color = new Color(0.86f, 0.94f, 0.95f, pulse);
                }
                else if (showSteam)
                {
                    page.cupSteamArt.color = new Color(0.86f, 0.94f, 0.95f, 0.65f);
                }
            }

            if (page.preparationReset != null)
            {
                var rc = page.preparationReset.colors;
                rc.normalColor = page.preparationReset.interactable ? theme.UtilityIdleColor : theme.panel;
                rc.highlightedColor = rc.selectedColor = rc.pressedColor = theme.button;
                rc.disabledColor = theme.panel;
                page.preparationReset.colors = rc;
                var rb = page.preparationReset.GetComponentInChildren<FormalPixelBorder>(true);
                if (rb != null)
                {
                    rb.tier = FormalButtonTier.UtilityChip;
                    rb.color = page.preparationReset.interactable ? theme.border : theme.button;
                }
            }
            if (page.preparationAction != null)
            {
                var ac = page.preparationAction.colors;
                var actionBorder = page.preparationAction.GetComponentInChildren<FormalPixelBorder>(true);
                if (showBrewedCup && page.preparationAction.interactable)
                {
                    ac.normalColor = new Color32(34, 112, 92, 255);
                    ac.highlightedColor = ac.selectedColor = ac.pressedColor = new Color32(50, 148, 122, 255);
                    if (actionBorder != null)
                    {
                        actionBorder.tier = FormalButtonTier.PrimaryCta;
                        actionBorder.marked = true;
                    }
                }
                else if (brewing && page.preparationAction.interactable)
                {
                    ac.normalColor = theme.CinnabarColor;
                    ac.highlightedColor = ac.selectedColor = ac.pressedColor = theme.CinnabarHoverColor;
                    if (actionBorder != null)
                    {
                        actionBorder.tier = FormalButtonTier.PrimaryCta;
                        actionBorder.marked = stage == TeaPreparationStage.Steeping;
                    }
                }
                else
                {
                    ac.normalColor = theme.UtilityIdleColor;
                    ac.highlightedColor = ac.selectedColor = ac.pressedColor = theme.button;
                    if (actionBorder != null)
                    {
                        actionBorder.tier = FormalButtonTier.UtilityChip;
                        actionBorder.marked = false;
                    }
                }
                ac.disabledColor = theme.panel;
                page.preparationAction.colors = ac;
            }
        }

        private static string TeaPreparationPrerequisite(Day1Snapshot state)
        {
            if (state.Brewed) return "本日的茶已奉上。";
            if (!state.Observed && !state.ConversationResolved) return "观察和交谈都完成后，就能备茶。";
            if (!state.Observed) return "再看看她带来的东西。";
            if (!state.ConversationResolved) return "听她把话说完，再备茶。";
            if (state.Phase != Day1Phase.Ready) return "这段交谈结束后就可以备茶。";
            return "水温与茶叶都可以调整，注水后便定下这一盏。";
        }

        private void SetLegacyServiceSurfacesSuppressed(bool suppressed)
        {
            SuppressLegacySurface(feedbackPanel, ref legacyFeedbackGroup, suppressed);
            SuppressLegacySurface(teaPanel, ref legacyTeaGroup, suppressed);
            SuppressLegacySurface(servicePanel, ref legacyInfoGroup, suppressed);
            SuppressLegacySurface(observationCloseup, ref legacyObservationGroup, suppressed);
        }

        private static void SuppressLegacySurface(GameObject surface, ref CanvasGroup group, bool suppressed)
        {
            if (surface == null) return;
            if (group == null)
            {
                group = surface.GetComponent<CanvasGroup>();
                if (group == null) group = surface.AddComponent<CanvasGroup>();
            }
            group.alpha = suppressed ? 0 : 1;
            group.interactable = group.blocksRaycasts = !suppressed;
        }

        private sealed class ServicePageBindings
        {
            private readonly RectTransform viewport;
            private readonly GameObject header, dialogue, choices, actions;
            private readonly Text title, subtitle, meta, body, speaker, progress;
            private readonly Image nameplate;
            private readonly Button advance, observe, converse, brew;
            private readonly Button[] choiceButtons;
            private readonly Text[] choiceLabels;
            public ServicePageBindings(Day1View view)
            {
                viewport = view.characterViewport; header = view.sceneHeaderPanel;
                title = view.sceneTitleText; subtitle = view.sceneSubtitleText; meta = view.sceneMetaText;
                dialogue = view.dialoguePanel; body = view.dialogueText; speaker = view.dialogueSpeakerText;
                nameplate = view.dialogueNameplate; progress = view.dialogueProgressText; advance = view.advanceButton;
                choices = view.choicesPanel; actions = view.actionPanel; observe = view.observeButton;
                converse = view.conversationButton; brew = view.brewButton;
                choiceButtons = view.choiceButtons.ToArray(); choiceLabels = view.choiceLabels.ToArray();
            }
            public void AdoptForNarrative(FormalNarrativePage page)
            {
                page.AdoptOriginal(viewport, header, title, subtitle, meta, dialogue, body,
                    speaker, nameplate, progress, advance, choices, choiceButtons, choiceLabels);
            }
            public void Restore(Day1View view)
            {
                view.characterViewport = viewport; view.sceneHeaderPanel = header;
                view.sceneTitleText = title; view.sceneSubtitleText = subtitle; view.sceneMetaText = meta;
                view.dialoguePanel = dialogue; view.dialogueText = body; view.dialogueSpeakerText = speaker;
                view.dialogueNameplate = nameplate; view.dialogueProgressText = progress; view.advanceButton = advance;
                view.choicesPanel = choices; view.actionPanel = actions; view.observeButton = observe;
                view.conversationButton = converse; view.brewButton = brew;
                view.choiceButtons.Clear(); view.choiceButtons.AddRange(choiceButtons);
                view.choiceLabels.Clear(); view.choiceLabels.AddRange(choiceLabels);
            }
            public void SetVisible(bool visible)
            {
                foreach (var node in new[] { header, dialogue, choices, actions, viewport != null ? viewport.gameObject : null })
                    if (node != null) node.SetActive(visible);
            }
        }
    }
}
