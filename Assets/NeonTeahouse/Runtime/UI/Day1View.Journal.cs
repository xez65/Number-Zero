using System;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private JournalDraftSession journalDraftSession;
        private string journalDraftSlot = "main";
        private bool journalDraftInputBound;
        private Button endNightButton;
        private GameObject unsavedJournalPanel;
        private Text unsavedJournalMessage;
        private Button unsavedJournalSaveButton;
        private Action journalDepartureConfirmed;
        private uint renderedDraftRevision = uint.MaxValue;
        private string lastJournalTypedText = string.Empty;
        private bool restoringJournalFromEscape;

        public bool HasJournalDraftSession => journalDraftSession != null;
        public bool HasUnsavedJournalDrafts => journalDraftSession != null && journalDraftSession.HasUnsavedChanges;
        public Button EndNightButton => endNightButton;
        public string CurrentJournalDraftText => journalDraftSession?.Text ?? journalInput?.text ?? string.Empty;
        public string JournalDraftStatusText => journalDraftSession == null ? "草稿" :
            !string.IsNullOrEmpty(journalDraftSession.LastError) ? "保存未完成，文字仍保留在这里。" :
            journalDraftSession.CurrentDirty ? "草稿有未保存的修改" :
            journalDraftSession.HasSavedCopy ? "草稿已保存" : "草稿尚未保存";

        public void BindJournalDraftSession(JournalDraftSession session, string logicalSlot = "main")
        {
            journalDraftSession = session ?? throw new ArgumentNullException(nameof(session));
            journalDraftSlot = logicalSlot;
            EnsureJournalDraftControls();
            renderedDraftRevision = uint.MaxValue;
        }

        public void SetJournalDraftContext(Day1Snapshot state)
        {
            if (journalDraftSession == null || state == null) return;
            journalDraftSession.SetAutoSave(state.Settings == null || state.Settings.AutoSave);
            journalDraftSession.Bind(new JournalDraftKey(journalDraftSlot, state.CampaignId, state.Day), state.JournalText);
            lastJournalTypedText = journalDraftSession.Text;
            RenderJournalDraftControls();
        }

        private void EnsureJournalDraftControls()
        {
            if (journalInput == null || backroomPanel == null) return;
            if (!journalDraftInputBound)
            {
                journalInput.onValueChanged.AddListener(text =>
                {
                    if (restoringJournalFromEscape) return;
                    if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKey(KeyCode.Escape))
                    {
                        RestoreJournalTextAfterEscape();
                        return;
                    }
                    lastJournalTypedText = text ?? string.Empty;
                    if (journalDraftSession?.Key == null) return;
                    journalDraftSession.Edit(lastJournalTypedText);
                    RenderJournalDraftControls();
                });
                journalDraftInputBound = true;
            }
            if (endNightButton == null)
            {
                endNightButton = CreateButton("EndNight", backroomPanel.transform, LoadFont(), "结束夜晚", 24);
                Box(endNightButton, 1400, 930, 376, 78);
                endNightButton.onClick.AddListener(() => RunControl(endNightButton, RequestNightConclusion));
            }
        }

        public void RenderJournalDraftControls()
        {
            if (journalDraftSession?.Key == null || journalInput == null) return;
            EnsureJournalDraftControls();
            if (journalInput.text != journalDraftSession.Text) journalInput.SetTextWithoutNotify(journalDraftSession.Text);
            lastJournalTypedText = journalDraftSession.Text ?? string.Empty;
            var resting = lastPhase == Day1Phase.Backroom || lastPhase == Day1Phase.SliceComplete;
            journalInput.interactable = resting;
            saveJournalButton.interactable = resting;
            SetButtonLabel(saveJournalButton, "保存草稿");
            if (journalState != null) journalState.text = JournalDraftStatusText;
            if (journalCount != null) journalCount.text = journalDraftSession.Text.Length + " 字";
            if (endNightButton != null)
            {
                endNightButton.gameObject.SetActive(resting);
                endNightButton.interactable = CanConcludeNight;
                SetButtonLabel(endNightButton, NightConclusionLabel);
                if (pageArt == null && !HasFormalJournal)
                {
                    SetBottomLeft(saveJournalButton.GetComponent<RectTransform>(), 16, 8, 264, 68);
                    SetBottomRight(endNightButton.GetComponent<RectTransform>(), 16, 8, 264, 68);
                    SetPageControlVisible(gateButton, false);
                }
            }
            renderedDraftRevision = journalDraftSession.Revision;
        }

        public void TickJournalDraft(float unscaledSeconds)
        {
            if (journalDraftSession?.Key == null) return;
            var result = journalDraftSession.Tick(unscaledSeconds);
            if (result == JournalDraftSaveOutcome.Failed)
                ShowNotice("草稿没有保存成功，文字仍保留在这里。");
            if (renderedDraftRevision != journalDraftSession.Revision) RenderJournalDraftControls();
        }

        private void RestoreJournalTextAfterEscape()
        {
            if (journalInput == null) return;
            var target = !string.IsNullOrEmpty(lastJournalTypedText) ? lastJournalTypedText : (journalDraftSession?.Text ?? string.Empty);
            if (journalInput.text == target && (journalDraftSession?.Key == null || journalDraftSession.Text == target)) return;
            restoringJournalFromEscape = true;
            try
            {
                journalInput.SetTextWithoutNotify(target);
                if (journalDraftSession?.Key != null && journalDraftSession.Text != target)
                    journalDraftSession.Edit(target);
                RenderJournalDraftControls();
            }
            finally { restoringJournalFromEscape = false; }
        }

        // OnSaveJournalClicked calls this first; the legacy command remains available
        // for old callers that do not bind a draft session.
        public bool TryHandleJournalDraftSave()
        {
            if (journalDraftSession == null) return false;
            if (!CanInteract(saveJournalButton.transform)) return true;
            if (string.IsNullOrWhiteSpace(journalInput?.text))
            {
                ShowNotice("手账内容不能为空。");
                RenderJournalDraftControls();
                return true;
            }
            var saved = journalDraftSession.TrySaveCurrent(out _);
            if (!saved) ShowNotice("草稿没有保存成功，文字仍保留在这里。");
            RenderJournalDraftControls();
            if (saved && journalState != null && formalJournalPage?.theme != null)
                journalState.color = formalJournalPage.theme.gold;
            return true;
        }

        public bool TrySaveJournalDrafts(out string error)
        {
            error = null;
            var saved = journalDraftSession == null || journalDraftSession.TrySaveAll(out error);
            RenderJournalDraftControls();
            return saved;
        }

        public void NotifyJournalDraftLeaving()
        {
            if (journalDraftSession != null && !journalDraftSession.FlushOnLeave(out _))
                ShowNotice("草稿没有保存成功，文字仍保留在这里。");
            RenderJournalDraftControls();
        }

        public string JournalNoteForDay(int day, string originalWriting, string summary)
        {
            var text = originalWriting;
            if (journalDraftSession != null && backroomSnapshot != null)
            {
                var key = new JournalDraftKey(journalDraftSlot, backroomSnapshot.CampaignId, day);
                text = journalDraftSession.ReadText(key, originalWriting, out var error);
                if (!string.IsNullOrEmpty(error))
                {
                    text = null;
                    ShowNotice("这页草稿暂时读不到，先显示当日的简记。");
                }
            }
            return string.IsNullOrWhiteSpace(text) ? summary ?? string.Empty : text;
        }

        private bool CanConcludeNight => lastPhase == Day1Phase.Backroom ||
            lastPhase == Day1Phase.SliceComplete && backroomSnapshot != null && backroomSnapshot.NightClosed && lastGate != null;
        private string NightConclusionLabel => lastPhase == Day1Phase.Backroom ? "结束夜晚" :
            backroomSnapshot?.Day == 4 ? "面对天亮 →" : "继续下一日 →";

        private void RequestNightConclusion()
        {
            if (BackroomTextInputActive || !CanConcludeNight) return;
            NotifyJournalDraftLeaving();
            if (lastPhase == Day1Phase.Backroom) Raise(Day1Command.EndNight(CurrentJournalDraftText));
            else OnGateClicked();
        }

        /// <summary>Return false while a choice is pending. Call the continuation only after that choice.</summary>
        public bool CanLeaveJournalNow(Action continueAfterConfirmation)
        {
            if (journalDraftSession == null || !journalDraftSession.HasUnsavedChanges) return true;
            if (journalDraftSession.AutoSave && journalDraftSession.FlushOnNormalExit(out _)) return true;
            journalDepartureConfirmed = continueAfterConfirmation;
            EnsureUnsavedJournalPrompt();
            unsavedJournalMessage.text = "还有未保存的手账草稿。要保存后再离开吗？";
            OpenOverlay(unsavedJournalPanel);
            if (!DeferFocusDuringTransition(unsavedJournalSaveButton.gameObject))
                EventSystem.current?.SetSelectedGameObject(unsavedJournalSaveButton.gameObject);
            return false;
        }

        private void EnsureUnsavedJournalPrompt()
        {
            if (unsavedJournalPanel != null) return;
            unsavedJournalPanel = CreatePanel("UnsavedJournalPrompt", transform, new Color(0.09f, 0.10f, 0.14f, 1));
            Box(unsavedJournalPanel.transform, 480, 330, 960, 400);
            unsavedJournalMessage = CreateText("Message", unsavedJournalPanel.transform, LoadFont(), "", 30,
                TextAnchor.UpperLeft, new Color(0.90f, 0.84f, 0.71f, 1), Color.clear);
            SetTopLeft(unsavedJournalMessage.rectTransform, 40, 48, 880, 120);
            var save = CreateButton("SaveAndLeave", unsavedJournalPanel.transform, LoadFont(), "保存后继续", 24);
            unsavedJournalSaveButton = save;
            var discard = CreateButton("DiscardAndLeave", unsavedJournalPanel.transform, LoadFont(), "放弃未保存内容", 24);
            var stay = CreateButton("Stay", unsavedJournalPanel.transform, LoadFont(), "继续编辑", 24);
            SetTopLeft(save.GetComponent<RectTransform>(), 40, 240, 270, 72);
            SetTopLeft(discard.GetComponent<RectTransform>(), 344, 240, 280, 72);
            SetTopLeft(stay.GetComponent<RectTransform>(), 658, 240, 262, 72);
            save.onClick.AddListener(() => RunControl(save, () =>
            {
                if (!TrySaveJournalDrafts(out _))
                {
                    unsavedJournalMessage.text = "保存没有成功。文字仍在这里，可以重试或继续编辑。";
                    return;
                }
                CompleteJournalDeparture();
            }));
            discard.onClick.AddListener(() => RunControl(discard, () =>
            {
                journalDraftSession.DiscardAllChanges();
                RenderJournalDraftControls();
                CompleteJournalDeparture();
            }));
            stay.onClick.AddListener(() => RunControl(stay, () =>
            {
                journalDepartureConfirmed = null;
                CloseOverlay(unsavedJournalPanel);
            }));
            RefreshFormalFinalUiPages();
            unsavedJournalPanel.SetActive(false);
        }

        public bool CancelJournalDeparturePrompt()
        {
            if (unsavedJournalPanel == null || !PageVisible(unsavedJournalPanel)) return false;
            journalDepartureConfirmed = null;
            CloseOverlay(unsavedJournalPanel);
            return true;
        }

        private void CompleteJournalDeparture()
        {
            var continuation = journalDepartureConfirmed;
            journalDepartureConfirmed = null;
            CloseOverlay(unsavedJournalPanel);
            continuation?.Invoke();
        }
    }
}
