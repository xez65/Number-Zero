using NeonTeahouse.UI.Production;
using System;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTeahouse.ReleaseReadiness
{
    public enum ServiceSampleState { Conversation = 0, Observation = 1, Brewing = 2, Feedback = 3 }

    /// <summary>
    /// An isolated visual acceptance scene. Checkpoints are reached through the production
    /// commands; only the review controls jump between them. This never loads or writes a save.
    /// </summary>
    public sealed class ServiceComparisonSample : MonoBehaviour
    {
        public TextAsset dayJson;
        public TextAsset teaJson;
        public TextAsset narrativeJson;
        public GameUITheme theme;
        public IntegerPixelCanvas pixelCanvas;
        public SoyoPixelComparisonPortrait portrait;
        public UnityEngine.UI.Text speakerText;
        public UnityEngine.UI.Text bodyText;
        public UnityEngine.UI.Text teaTitle;
        public UnityEngine.UI.Text teaHint;
        public UnityEngine.UI.Text temperatureText;
        public UnityEngine.UI.Text selectionText;
        public UnityEngine.UI.Text progressText;
        public UnityEngine.UI.Text noticeText;
        public UnityEngine.UI.Text reviewStatus;
        public UnityEngine.UI.Text feedbackDetailText;
        public UnityEngine.UI.Slider temperatureSlider;
        public UnityEngine.UI.Slider progressSlider;
        public UnityEngine.UI.Button mainButton;
        public UnityEngine.UI.Button teaActionButton;
        public UnityEngine.UI.Button resetTeaButton;
        public UnityEngine.UI.Button returnObservationButton;
        public UnityEngine.UI.Button detailsButton;
        public UnityEngine.UI.Button observeButton;
        public UnityEngine.UI.Button[] baseButtons;
        public UnityEngine.UI.Button[] addonButtons;
        public UnityEngine.UI.Button[] choiceButtons;
        public GameObject teaControls;
        public GameObject quietTea;
        public GameObject evidencePanel;
        public GameObject choicesPanel;
        public GameObject reviewPanel;
        public CanvasGroup gameplayInteractions;
        public GameObject feedbackDetails;
        public RectTransform cupDropTarget;
        [Range(1, 80)] public float dialogueGraphemesPerSecond = 22;

        public ServiceSampleState State { get; private set; }
        public string RenderedNodeId { get; private set; }
        public string LastTransition { get; private set; }
        public string BodySourceText => bodySourceText;
        public DialogueRevealSession Dialogue => dialogue;
        public Day1Flow Flow => flow;
        public Day1Content Content => content;
        public bool CanEditTea => State == ServiceSampleState.Brewing &&
            cached?.Phase == Day1Phase.Brewing &&
            (cached.teaPreparation == null || cached.teaPreparation.stage == TeaPreparationStage.Preparing);
        public bool ReviewControlsVisible => reviewPanel != null && reviewPanel.activeSelf;
        public bool IsSteeping => !ReviewControlsVisible && State == ServiceSampleState.Brewing &&
            cached?.teaPreparation?.stage == TeaPreparationStage.Steeping;

        private Day1Flow flow;
        private Day1Content content;
        private TeaCatalog catalog;
        private Day1Snapshot cached;
        private string lastBehaviorKey;
        private bool ready;
        private int displayedProgress = -1;
        private Day1Flow returnFromObservation;
        private ServiceSampleState returnState;
        private GameObject focusBeforeReview;
        private bool interactionBeforeReview;
        private bool raycastsBeforeReview;
        private readonly TextGenerator bodyLayout = new TextGenerator();
        private string bodySourceText = "";
        private float bodyLayoutWidth = -1;
        private float bodyLayoutScale = -1;
        private readonly DialogueRevealSession dialogue = new DialogueRevealSession();
        private StableDialogueRevealText bodyReveal;
        private bool dialogueCanAnimateMouth;
        private bool externallyPausedDialogue;

        private void Start()
        {
            try
            {
                content = Day1ContentLoader.Load(dayJson.text);
                FourDayNarrativeContent.Load(narrativeJson.text).Attach(content, 1);
                catalog = TeaCatalog.Load(teaJson.text);
                bodyReveal = bodyText.GetComponent<StableDialogueRevealText>() ?? bodyText.gameObject.AddComponent<StableDialogueRevealText>();
                dialogue.Changed += ApplyDialogueState;
                WireControls();
                ready = true;
                SelectState(ServiceSampleState.Conversation);
            }
            catch (Exception error)
            {
                ready = false;
                noticeText.text = "样板未能载入，请查看运行记录。";
                Debug.LogException(error, this);
            }
        }

        private void WireControls()
        {
            mainButton.onClick.AddListener(Advance);
            teaActionButton.onClick.AddListener(TeaAction);
            resetTeaButton.onClick.AddListener(() => Send(Day1Command.PrepareTea("reset")));
            returnObservationButton.onClick.AddListener(ReturnFromObservation);
            observeButton.onClick.AddListener(OpenObservation);
            detailsButton.onClick.AddListener(() => SetFeedbackDetailsVisible(!feedbackDetails.activeSelf));
            temperatureSlider.minValue = catalog.TemperaturePoints.Min(x => x.Value);
            temperatureSlider.maxValue = catalog.TemperaturePoints.Max(x => x.Value);
            temperatureSlider.wholeNumbers = true;
            temperatureSlider.onValueChanged.AddListener(value =>
            {
                if (CanEditTea) Send(Day1Command.PrepareTea("temperature", value: Mathf.RoundToInt(value)));
            });
            for (var i = 0; i < baseButtons.Length && i < catalog.Bases.Count; i++)
            {
                var id = catalog.Bases[i].Id;
                baseButtons[i].onClick.AddListener(() => SelectIngredient(id, false));
                Label(baseButtons[i], catalog.Bases[i].Name);
                var drag = baseButtons[i].GetComponent<TeaIngredientDrag>();
                drag.owner = this; drag.ingredientId = id; drag.addon = false;
            }
            for (var i = 0; i < addonButtons.Length && i < catalog.Addons.Count; i++)
            {
                var id = catalog.Addons[i].Id;
                addonButtons[i].onClick.AddListener(() => SelectIngredient(id, true));
                Label(addonButtons[i], catalog.Addons[i].Name);
                var drag = addonButtons[i].GetComponent<TeaIngredientDrag>();
                drag.owner = this; drag.ingredientId = id; drag.addon = true;
            }
        }

        public void SelectCandidate(int candidate)
        {
            portrait.SelectCandidate((PortraitCandidate)Mathf.Clamp(candidate, 0, 1));
            UpdateReviewStatus();
        }

        public void SelectState(int state) => SelectState((ServiceSampleState)Mathf.Clamp(state, 0, 3));

        public void SelectState(ServiceSampleState state)
        {
            if (!ready) return;
            returnFromObservation = null;
            CancelDialogue();
            State = state;
            feedbackDetails.SetActive(false);
            lastBehaviorKey = null;
            displayedProgress = -1;
            noticeText.text = "";
            // Jump controls are review-only. Each checkpoint is rebuilt from accepted real
            // commands so there are no fabricated observed/brewed flags or hidden values.
            flow = new Day1Flow(content, catalog);
            FinishNarrative();
            Require(Day1Command.Observe());
            if (state == ServiceSampleState.Observation)
            {
                SeekLongestGuestLine("day1.observation");
                Refresh();
                return;
            }
            FinishNarrative();
            Require(Day1Command.OpenConversation());
            if (state == ServiceSampleState.Conversation)
            {
                SeekLongestGuestLine("day1.conversation");
                Refresh();
                return;
            }
            FinishNarrative();
            Require(Day1Command.OpenBrewing());
            FinishNarrative();
            Require(Day1Command.PrepareTea("temperature", value: 80));
            if (state == ServiceSampleState.Feedback)
            {
                Require(Day1Command.PrepareTea("base", "white"));
                Require(Day1Command.PrepareTea("addon", "osmanthus"));
                Require(Day1Command.PrepareTea("pour"));
                Require(Day1Command.PrepareTea("lid"));
                Require(Day1Command.PrepareTea("steep"));
                Require(Day1Command.PrepareTea("tick", value: 1f));
                Require(Day1Command.PrepareTea("stop"));
                Require(Day1Command.PrepareTea("serve"));
            }
            Refresh();
        }

        private void Require(Day1Command command)
        {
            var result = flow.Dispatch(command);
            LastTransition = result.Message;
            if (!result.Accepted) throw new InvalidOperationException("Sample checkpoint rejected " + command.Type + ": " + result.Message);
        }

        private void FinishNarrative()
        {
            for (var guard = 0; guard < 400; guard++)
            {
                var state = flow.Snapshot;
                if (state.Phase != Day1Phase.Narrative) return;
                var node = NarrativeSequencePlayer.Current(content, state);
                Require(node.kind == "choice" ? Day1Command.ChooseNarrative(node.options[0].id) : Day1Command.AdvanceNarrative());
            }
            throw new InvalidOperationException("Sample narrative checkpoint exceeded 400 accepted paragraphs.");
        }

        private void SeekLongestGuestLine(string sequenceId)
        {
            var desired = content.narrative.Find(sequenceId).nodes
                .Where(x => x.kind == "line" && x.speakerId == content.customer.id)
                .OrderByDescending(x => x.text.Length).First();
            for (var guard = 0; guard < 400; guard++)
            {
                var state = flow.Snapshot;
                var node = NarrativeSequencePlayer.Current(content, state);
                if (node == null) throw new InvalidOperationException("Sample line is not on the default legal route: " + desired.id);
                if (node.id == desired.id) return;
                Require(node.kind == "choice" ? Day1Command.ChooseNarrative(node.options[0].id) : Day1Command.AdvanceNarrative());
            }
            throw new InvalidOperationException("Sample line navigation exceeded its limit.");
        }

        public bool SelectIngredient(string id, bool addon)
        {
            return Send(Day1Command.PrepareTea(addon ? "addon" : "base", id));
        }

        public bool Send(Day1Command command)
        {
            if (!ready || flow == null) return false;
            var result = flow.Dispatch(command);
            LastTransition = result.Message;
            noticeText.text = result.Accepted ? "" : command.Type == Day1CommandType.PrepareTea
                ? "当前步骤不能这样操作；注水后不能修改。" : result.Message;
            if (result.Accepted)
            {
                var state = flow.Snapshot;
                if (state.Brewed) State = ServiceSampleState.Feedback;
                else if (state.Phase == Day1Phase.Brewing) State = ServiceSampleState.Brewing;
            }
            Refresh();
            return result.Accepted;
        }

        public void Advance()
        {
            if (!ready) return;
            if (TryCompleteDialogue()) return;
            if (State == ServiceSampleState.Feedback)
            { SelectState(ServiceSampleState.Conversation); return; }
            if (cached.Phase == Day1Phase.Ready && cached.ConversationResolved)
            {
                Require(Day1Command.OpenBrewing());
                FinishNarrative();
                State = ServiceSampleState.Brewing;
                Refresh();
                return;
            }
            if (cached.Phase == Day1Phase.Narrative) Send(Day1Command.AdvanceNarrative());
        }

        public void OpenObservation()
        {
            var previousFlow = flow;
            var previousState = State;
            SelectState(ServiceSampleState.Observation);
            returnFromObservation = previousFlow;
            returnState = previousState;
        }

        public void ReturnFromObservation()
        {
            if (returnFromObservation == null) { SelectState(ServiceSampleState.Conversation); return; }
            flow = returnFromObservation;
            State = returnState;
            returnFromObservation = null;
            lastBehaviorKey = null;
            Refresh();
        }

        public void TeaAction()
        {
            if (State != ServiceSampleState.Brewing) return;
            var preparation = cached.teaPreparation;
            var stage = preparation?.stage ?? TeaPreparationStage.Preparing;
            var action = stage == TeaPreparationStage.Preparing ? "pour" :
                stage == TeaPreparationStage.WaterAdded ? "lid" :
                stage == TeaPreparationStage.Lidded ? "steep" :
                stage == TeaPreparationStage.Steeping ? "stop" : "serve";
            Send(Day1Command.PrepareTea(action));
        }

        private void Update()
        {
            if (!ready) return;
            EnsureReviewFocus();
            RefreshBodyLineBreaks();
            RefreshDialoguePause();
            dialogue.Advance(Time.unscaledDeltaTime);
            if (State == ServiceSampleState.Brewing && !ReviewControlsVisible &&
                flow.TryGetTeaPreparationProgress(out _, out _))
            {
                flow.Dispatch(Day1Command.PrepareTea("tick", value: Time.unscaledDeltaTime));
                if (flow.TryGetTeaPreparationProgress(out var elapsed, out var duration))
                {
                    progressSlider.SetValueWithoutNotify(duration > 0 ? elapsed / duration : 0);
                    var rounded = Mathf.RoundToInt(elapsed / Mathf.Max(duration, .001f) * 100);
                    if (displayedProgress != rounded)
                    { progressText.text = "浸泡中 · 回车出汤"; displayedProgress = rounded; }
                }
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F1)) SetReviewControlsVisible(!ReviewControlsVisible);
            if (Input.GetKeyDown(KeyCode.F2)) SelectCandidate(1 - (int)portrait.Candidate);
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectState(ServiceSampleState.Conversation);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectState(ServiceSampleState.Observation);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectState(ServiceSampleState.Brewing);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SelectState(ServiceSampleState.Feedback);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (ReviewControlsVisible) SetReviewControlsVisible(false);
                else if (feedbackDetails.activeSelf) feedbackDetails.SetActive(false);
                else if (State == ServiceSampleState.Observation) ReturnFromObservation();
            }
#endif
        }

        public void SetReviewControlsVisible(bool visible)
        {
            if (gameplayInteractions == null)
                gameplayInteractions = pixelCanvas.contentRoot.GetComponent<CanvasGroup>() ??
                    pixelCanvas.contentRoot.gameObject.AddComponent<CanvasGroup>();
            var modalGroup = reviewPanel.GetComponent<CanvasGroup>() ?? reviewPanel.AddComponent<CanvasGroup>();
            modalGroup.ignoreParentGroups = true;
            modalGroup.interactable = true;
            modalGroup.blocksRaycasts = true;
            if (visible && !ReviewControlsVisible)
            {
                focusBeforeReview = EventSystem.current?.currentSelectedGameObject;
                interactionBeforeReview = gameplayInteractions.interactable;
                raycastsBeforeReview = gameplayInteractions.blocksRaycasts;
                gameplayInteractions.interactable = false;
                gameplayInteractions.blocksRaycasts = false;
            }
            else if (!visible && ReviewControlsVisible)
            {
                gameplayInteractions.interactable = interactionBeforeReview;
                gameplayInteractions.blocksRaycasts = raycastsBeforeReview;
            }
            reviewPanel.SetActive(visible);
            RefreshDialoguePause();
            if (visible)
            {
                UpdateReviewStatus();
                var first = reviewPanel.GetComponentInChildren<UnityEngine.UI.Button>();
                if (first != null) EventSystem.current?.SetSelectedGameObject(first.gameObject);
            }
            else
            {
                EventSystem.current?.SetSelectedGameObject(focusBeforeReview != null && focusBeforeReview.activeInHierarchy
                    ? focusBeforeReview : null);
                EnsureValidFocus();
            }
        }

        public void EnsureReviewFocus()
        {
            if (!ReviewControlsVisible || EventSystem.current == null) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            var selectable = selected == null ? null : selected.GetComponent<UnityEngine.UI.Selectable>();
            if (selected != null && selected.transform.IsChildOf(reviewPanel.transform) &&
                selected.activeInHierarchy && selectable != null && selectable.IsInteractable()) return;
            var first = reviewPanel.GetComponentsInChildren<UnityEngine.UI.Button>()
                .FirstOrDefault(x => x.IsInteractable());
            EventSystem.current.SetSelectedGameObject(first == null ? null : first.gameObject);
        }

        private void Refresh()
        {
            cached = flow.Snapshot;
            var node = NarrativeSequencePlayer.Current(content, cached);
            RenderedNodeId = node?.id ?? "day1.tea-feedback." + cached.Grade;
            var observation = State == ServiceSampleState.Observation;
            var brewing = State == ServiceSampleState.Brewing;
            var feedback = State == ServiceSampleState.Feedback;
            NarrativeNode feedbackLine = null;
            var dialogueSpeaker = node?.speakerId ?? "";
            var animateMouth = node != null && node.speaker != "旁白" && node.kind == "line";
            var choosing = node?.kind == "choice";
            evidencePanel.SetActive(observation);
            teaControls.SetActive(brewing);
            teaHint.gameObject.SetActive(!brewing);
            quietTea.SetActive(!brewing && !observation && !choosing);
            choicesPanel.SetActive(choosing && !observation);
            detailsButton.gameObject.SetActive(feedback);
            observeButton.gameObject.SetActive(State == ServiceSampleState.Conversation);
            mainButton.gameObject.SetActive(!brewing && !observation && !choosing);

            if (node != null && !brewing && !feedback)
            {
                speakerText.text = NarrativePresentation.Speaker(node.speaker, node.speakerId);
                bodyText.text = NarrativePresentation.Body(node.speaker, node.text);
            }
            else if (feedback)
            {
                var result = cached.Grade == "A" ? content.teaProfile.gradeFeedback.A :
                    cached.Grade == "B" ? content.teaProfile.gradeFeedback.B : content.teaProfile.gradeFeedback.C;
                // Attach() can replace legacy grade feedback with a narrative-only version
                // whose quote is empty. Read the actual visible, grade-matched guest line.
                feedbackLine = content.narrative.Find("day1.post-tea")?.nodes.FirstOrDefault(x =>
                    x.kind == "line" && x.speakerId == content.customer.id &&
                    !string.IsNullOrWhiteSpace(x.text) && NarrativeSequencePlayer.IsVisible(x, cached));
                if (feedbackLine != null)
                {
                    speakerText.text = NarrativePresentation.Speaker(feedbackLine.speaker, feedbackLine.speakerId);
                    bodyText.text = NarrativePresentation.Body(feedbackLine.speaker, feedbackLine.text);
                    RenderedNodeId = feedbackLine.id;
                    dialogueSpeaker = feedbackLine.speakerId;
                    animateMouth = true;
                }
                else if (!string.IsNullOrWhiteSpace(result.quote))
                {
                    speakerText.text = content.customer.name;
                    bodyText.text = ApplyTeaNames(result.quote);
                    dialogueSpeaker = content.customer.id;
                    animateMouth = true;
                }
                else
                {
                    speakerText.text = "旁白";
                    bodyText.text = NarrativePresentation.Body("旁白", ApplyTeaNames(result.text));
                    dialogueSpeaker = "";
                    animateMouth = false;
                }
                feedbackDetailText.text = ApplyTeaNames(result.title) + "\n\n" + ApplyTeaNames(result.text);
            }
            else
            {
                speakerText.text = "椎名立希";
                bodyText.text = brewing ? "（她要甜一点、温暖一点，香气不要太重。我先把这一盏茶泡好。）" :
                    "（她的话说完了。看看茶叶，再想一想这盏茶。）";
                dialogueSpeaker = "taki";
                animateMouth = false;
            }
            bodySourceText = bodyText.text;
            bodyLayoutWidth = -1;
            RefreshBodyLineBreaks();

            teaTitle.text = observation ? "册页近观" : feedback ? "这盏茶已奉上" : brewing ? "为素世备茶" : "茶台";
            teaHint.text = observation ? "旧纸与针脚，修补留下的痕迹。" :
                feedback ? "先听她说，再回味这一盏。" :
                brewing ? "茶叶与水温在注水前可以调整。" : "先完成观察与交谈，再为她备茶。";
            Label(mainButton, feedback ? "回到交谈" : cached.Phase == Day1Phase.Ready ? "开始备茶" : "继续  ›");
            if (choosing)
            {
                for (var i = 0; i < choiceButtons.Length; i++)
                {
                    var visible = i < node.options.Length;
                    choiceButtons[i].gameObject.SetActive(visible);
                    choiceButtons[i].onClick.RemoveAllListeners();
                    if (!visible) continue;
                    var optionId = node.options[i].id;
                    Label(choiceButtons[i], node.options[i].label);
                    choiceButtons[i].onClick.AddListener(() => Send(Day1Command.ChooseNarrative(optionId)));
                }
            }
            RefreshTea();
            var behaviorKey = State + ":" + RenderedNodeId;
            if (behaviorKey != lastBehaviorKey)
            {
                lastBehaviorKey = behaviorKey;
                portrait.ApplyBehavior(feedback ? (feedbackLine?.behavior?.tag ?? (cached.Grade == "C" ? "hurt" : "warm")) :
                    brewing ? "listen" : node?.behavior?.tag ?? "listen", !brewing && node?.speakerId == "suyo" || feedback);
            }
            UpdateReviewStatus();
            EnsureValidFocus();
            PresentCurrentDialogue(RenderedNodeId, dialogueSpeaker, bodySourceText, animateMouth);
        }

        private void PresentCurrentDialogue(string id, string speaker, string text, bool animateMouth)
        {
            var old = dialogue.State;
            if (old.Generation != 0 && !old.WasCancelled && old.LineId == id && old.SpeakerId == speaker &&
                dialogue.Text == text && dialogueCanAnimateMouth == animateMouth) return;
            dialogueCanAnimateMouth = animateMouth;
            dialogue.Begin(id, speaker, text, dialogueGraphemesPerSecond, animateMouth);
            RefreshDialoguePause();
        }

        private void ApplyDialogueState(DialogueRevealState state)
        {
            if (bodyReveal != null) bodyReveal.SetVisibleSourceLength(state.VisibleUtf16Length);
            if (portrait != null) portrait.ApplyDialogueState(state);
        }

        public bool TryCompleteDialogue()
        {
            var state = dialogue.State;
            if (state.Generation == 0 || state.IsComplete || state.WasCancelled) return false;
            dialogue.Complete();
            return true;
        }

        public void CancelDialogue() { dialogue.Cancel(); }
        public void SetDialoguePaused(bool paused) { externallyPausedDialogue = paused; RefreshDialoguePause(); }
        public void SetFeedbackDetailsVisible(bool visible)
        {
            feedbackDetails.SetActive(visible);
            RefreshDialoguePause();
        }

        private void RefreshDialoguePause()
        {
            dialogue.SetPaused(externallyPausedDialogue || ReviewControlsVisible ||
                (feedbackDetails != null && feedbackDetails.activeInHierarchy));
        }

        private void RefreshBodyLineBreaks()
        {
            if (bodyText == null || bodyText.font == null) return;
            var width = bodyText.rectTransform.rect.width;
            var scale = bodyText.canvas == null ? 1f : bodyText.canvas.scaleFactor;
            if (width <= 0 || (Mathf.Approximately(width, bodyLayoutWidth) && Mathf.Approximately(scale, bodyLayoutScale))) return;
            bodyLayoutWidth = width;
            bodyLayoutScale = scale;
            var formatted = bodySourceText ?? "";
            var settings = bodyText.GetGenerationSettings(new Vector2(width, bodyText.rectTransform.rect.height));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            // Measure with the actual font and viewport. Insert layout-only newlines at a
            // preceding clause or grapheme boundary; no authoring character is removed.
            for (var pass = 0; pass < 12; pass++)
            {
                bodyLayout.Populate(formatted, settings);
                var lines = bodyLayout.lines;
                var changed = false;
                for (var i = 1; i < lines.Count; i++)
                {
                    var start = lines[i].startCharIdx;
                    var previous = lines[i - 1].startCharIdx;
                    if (start <= 0 || start >= formatted.Length || formatted[start - 1] == '\n') continue;
                    var splitTextElement = DialogueTextElements.BoundaryAtOrBefore(formatted, start) != start;
                    if (!splitTextElement && !ForbiddenLineStart(formatted[start]) && !ForbiddenLineEnd(formatted[start - 1])) continue;
                    var insert = PreferredChineseBreak(formatted, previous, start);
                    if (insert <= previous || insert >= start) continue;
                    formatted = formatted.Insert(insert, "\n");
                    changed = true;
                    break;
                }
                if (!changed) break;
            }
            if (bodyReveal != null)
            {
                bodyReveal.SetText(bodySourceText, formatted);
                bodyReveal.SetVisibleSourceLength(dialogue.Text == bodySourceText ? dialogue.State.VisibleUtf16Length : 0);
            }
            else bodyText.text = formatted;
        }

        private static bool ForbiddenLineStart(char c) => "，。、；：？！）】》〉」』〕］｝’”％‰℃…—".IndexOf(c) >= 0;
        private static bool ForbiddenLineEnd(char c) => "（【《〈「『〔［｛‘“".IndexOf(c) >= 0;

        private static int PreferredChineseBreak(string text, int previousLineStart, int nextLineStart)
        {
            // Prefer carrying a short complete clause over leaving only a quote or a single
            // final character on the next line. Original explicit paragraph breaks stay put.
            var lower = Math.Max(previousLineStart + 8, nextLineStart - 18);
            for (var i = nextLineStart - 3; i >= lower; i--)
                if ("，；。！？".IndexOf(text[i]) >= 0 && !ForbiddenLineStart(text[i + 1]) &&
                    DialogueTextElements.BoundaryAtOrBefore(text, i + 1) == i + 1) return i + 1;
            var boundary = DialogueTextElements.BoundaryAtOrBefore(text, nextLineStart - 1);
            while (boundary > previousLineStart && ForbiddenLineStart(text[boundary]))
                boundary = DialogueTextElements.BoundaryAtOrBefore(text, boundary - 1);
            while (boundary > previousLineStart)
            {
                var previous = DialogueTextElements.BoundaryAtOrBefore(text, boundary - 1);
                if (!ForbiddenLineEnd(text[previous])) break;
                boundary = previous;
            }
            return boundary;
        }

        private void OnEnable()
        {
            if (ready) dialogue.Begin(dialogue.State.LineId, dialogue.State.SpeakerId, bodySourceText,
                dialogueGraphemesPerSecond, dialogueCanAnimateMouth);
        }
        private void OnDisable() { CancelDialogue(); }
        private void OnDestroy()
        {
            dialogue.Changed -= ApplyDialogueState;
            ((IDisposable)bodyLayout).Dispose();
        }

        private string ApplyTeaNames(string text)
        {
            // Day1View.ApplyTeaNames is private. Use its same two authored tokens here,
            // resolving names from the actual tea catalog rather than a parallel recipe list.
            var baseName = catalog.Bases.FirstOrDefault(x => x.Id == cached.SelectedBaseId)?.Name ?? "茶叶";
            var addonName = catalog.Addons.FirstOrDefault(x => x.Id == cached.SelectedAddonId)?.Name ?? "辅料";
            return (text ?? string.Empty).Replace("{{base}}", baseName).Replace("{{addon}}", addonName);
        }

        private void EnsureValidFocus()
        {
            if (EventSystem.current == null || ReviewControlsVisible) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            var selectable = selected == null ? null : selected.GetComponent<UnityEngine.UI.Selectable>();
            if (selectable != null && selected.activeInHierarchy && selectable.IsInteractable()) return;
            var preferred = State == ServiceSampleState.Observation ? returnObservationButton :
                State == ServiceSampleState.Brewing ? (teaActionButton.interactable ? teaActionButton : baseButtons[0]) :
                choicesPanel.activeSelf ? choiceButtons[0] : mainButton;
            EventSystem.current.SetSelectedGameObject(preferred.gameObject);
        }

        private void RefreshTea()
        {
            var preparation = cached.teaPreparation;
            var stage = preparation?.stage ?? TeaPreparationStage.Preparing;
            var editable = CanEditTea;
            for (var i = 0; i < baseButtons.Length; i++)
            {
                baseButtons[i].interactable = editable;
                baseButtons[i].image.color = i < catalog.Bases.Count && catalog.Bases[i].Id == preparation?.baseId
                    ? theme.selected : theme.button;
            }
            for (var i = 0; i < addonButtons.Length; i++)
            {
                addonButtons[i].interactable = editable;
                addonButtons[i].image.color = i < catalog.Addons.Count && catalog.Addons[i].Id == (preparation?.addonId ?? "osmanthus")
                    ? theme.selected : theme.button;
            }
            var temperature = preparation?.temperature ?? 80;
            temperatureSlider.interactable = editable;
            temperatureSlider.SetValueWithoutNotify(temperature);
            temperatureText.text = "水温  " + temperature + "°C";
            resetTeaButton.interactable = editable && !string.IsNullOrEmpty(preparation?.baseId);
            selectionText.text = string.IsNullOrEmpty(preparation?.baseId) ? "把茶叶放入茶盏" :
                catalog.Bases.First(x => x.Id == preparation.baseId).Name + " · " +
                catalog.Addons.First(x => x.Id == preparation.addonId).Name;
            progressSlider.gameObject.SetActive(stage == TeaPreparationStage.Steeping || stage == TeaPreparationStage.Ready);
            progressText.text = stage == TeaPreparationStage.Steeping ? "浸泡中 · 回车出汤" :
                stage == TeaPreparationStage.Ready ? "已出汤 · " + preparation.steepSeconds + " 秒" : "";
            progressSlider.SetValueWithoutNotify(preparation == null ? 0 : preparation.elapsedSeconds / preparation.animationSeconds);
            Label(teaActionButton, stage == TeaPreparationStage.Preparing ? "注水" :
                stage == TeaPreparationStage.WaterAdded ? "盖上杯盖" :
                stage == TeaPreparationStage.Lidded ? "开始浸泡" :
                stage == TeaPreparationStage.Steeping ? "出汤  ↵" : "奉茶");
            teaActionButton.interactable = State == ServiceSampleState.Brewing &&
                (stage != TeaPreparationStage.Preparing || !string.IsNullOrEmpty(preparation?.baseId));
        }

        private void UpdateReviewStatus()
        {
            if (reviewStatus != null)
                reviewStatus.text = (portrait.Candidate == PortraitCandidate.Live2D ? "V1 · 实时 Live2D" : "V2 · 像素胸像") +
                    "   /   " + State + "\nF1 收起对照工具  ·  F2 切换角色  ·  1–4 切换场景";
        }

        private static void Label(UnityEngine.UI.Button button, string value)
        {
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (label != null) label.text = value;
        }

        public string CaptureDiagnostics()
        {
            return JsonUtility.ToJson(new SampleDiagnostics
            {
                frame = Time.frameCount, width = Screen.width, height = Screen.height,
                scale = pixelCanvas.Scale, contentPixels = pixelCanvas.ContentPixels,
                minimumSizeCorrectionAttempted = pixelCanvas.MinimumSizeCorrectionAttempted,
                candidate = portrait.Candidate.ToString(), state = State.ToString(),
                flowPhase = cached?.Phase.ToString(), nodeId = RenderedNodeId,
                liveReady = portrait.LiveReady, liveFailed = portrait.LiveFailed, acceptedMotionVersion = portrait.AcceptedMotionVersion,
                liveDiagnostic = portrait.Diagnostic, teaStage = cached?.teaPreparation?.stage.ToString(),
                body = bodyText.text, bodySource = bodySourceText, textPreferredHeight = bodyText.preferredHeight,
                visibleGraphemes = dialogue.State.VisibleGraphemeCount,
                totalGraphemes = dialogue.State.TotalGraphemeCount,
                dialogueComplete = dialogue.State.IsComplete, mouthOpen = portrait.MouthOpen,
                textAvailableHeight = bodyText.rectTransform.rect.height, writesPlayerSaves = false
            }, true);
        }

        [Serializable] private sealed class SampleDiagnostics
        {
            public int frame, width, height, scale, acceptedMotionVersion;
            public int visibleGraphemes, totalGraphemes;
            public Rect contentPixels;
            public string candidate, state, flowPhase, nodeId, liveDiagnostic, teaStage, body, bodySource;
            public bool liveReady, liveFailed, writesPlayerSaves, minimumSizeCorrectionAttempted;
            public bool dialogueComplete, mouthOpen;
            public float textPreferredHeight, textAvailableHeight;
        }
    }
}
