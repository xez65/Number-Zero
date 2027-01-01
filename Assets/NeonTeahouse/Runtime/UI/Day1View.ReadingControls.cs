using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private readonly DialogueReadingSession readingSession = new DialogueReadingSession();
        private readonly DialogueReadHistory readingHistory = new DialogueReadHistory();
        private readonly Dictionary<GameObject, DialogueReadingControlsBar> readingBars = new Dictionary<GameObject, DialogueReadingControlsBar>();
        private DialogueReadingControlsBar activeReadingBar, readingBarPrefab;
        private GameObject lastIneligibleReadingPanel;
        private CinematicCatalog readingMedia;
        private Func<bool> readingVoicePlaying;
        private NeonTeahouse.UI.Production.VoiceLipSyncEnvelope voiceLipSyncEnvelope;
        private NeonTeahouse.UI.Production.VoiceWaveformGraphic serviceWaveformGraphic, narrativeWaveformGraphic;
        private bool readingFocused = true, dispatchingAutomaticAdvance, readingPrefabChecked;
        private bool allowSkipUnread = true;
        private UnityEngine.UI.Text measuredReadingText;
        private UnityEngine.UI.ScrollRect measuredReadingScroll;
        private string measuredReadingBody, legacyReadingKey;
        private int readingCharacterCount, legacyReadingDay = -1, legacyReadingIndex = -1;
        private Day1Phase legacyReadingPhase;
        public DialogueReadingMode ReadingMode => readingSession.Mode;
        public DialogueReadingControlsBar ReadingControls => activeReadingBar;
        public bool AllowSkipUnread => allowSkipUnread;
        public DialogueReadingSession ReadingSession => readingSession;
        public NeonTeahouse.UI.Production.VoiceLipSyncEnvelope VoiceLipSyncEnvelope => voiceLipSyncEnvelope;

        public void ConfigureVoiceLipSync(NeonTeahouse.UI.Production.VoiceLipSyncEnvelope envelope)
        {
            voiceLipSyncEnvelope = envelope;
            EnsureWaveformGraphics();
        }

        private void EnsureWaveformGraphics()
        {
            if (formalServicePage != null && formalServicePage.nameplate != null && serviceWaveformGraphic == null)
            {
                serviceWaveformGraphic = AttachWaveform(formalServicePage.nameplate.transform, "ServiceVoiceWaveform");
            }
            if (formalNarrativePage != null)
            {
                var slot = formalNarrativePage.Find("nameplate");
                if (slot != null && slot.rect != null && narrativeWaveformGraphic == null)
                {
                    var target = slot.rect.GetComponentInChildren<UnityEngine.UI.Image>(true);
                    narrativeWaveformGraphic = AttachWaveform(target != null ? target.transform : slot.rect, "NarrativeVoiceWaveform");
                }
            }
            if (serviceWaveformGraphic != null) serviceWaveformGraphic.Bind(voiceLipSyncEnvelope);
            if (narrativeWaveformGraphic != null) narrativeWaveformGraphic.Bind(voiceLipSyncEnvelope);
        }

        private static NeonTeahouse.UI.Production.VoiceWaveformGraphic AttachWaveform(Transform parent, string name)
        {
            var existing = parent.Find(name);
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(NeonTeahouse.UI.Production.VoiceWaveformGraphic));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = new Vector2(1f, 0f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(1f, 0.5f);
                rect.anchoredPosition = new Vector2(-2f, 0f);
                rect.sizeDelta = new Vector2(26f, 0f);
            }
            var graphic = go.GetComponent<NeonTeahouse.UI.Production.VoiceWaveformGraphic>();
            graphic.raycastTarget = false;
            return graphic;
        }

        public void ConfigureSkipUnread(bool allow)
        {
            allowSkipUnread = allow;
            readingSession.AllowSkipUnread = allow;
        }

        public void ConfigureReadingMedia(CinematicCatalog media, Func<bool> voicePlaying = null)
        {
            readingMedia = media;
            readingVoicePlaying = voicePlaying;
            if (backroomSnapshot != null && lastContent != null)
                readingHistory.Import(backroomSnapshot, lastContent, readingMedia);
        }

        private void RefreshReadingControls(bool importHistory)
        {
            if (backroomSnapshot == null || lastContent == null) { readingSession.Stop(); return; }
            if (importHistory)
                readingHistory.Import(backroomSnapshot, lastContent, readingMedia != null ? readingMedia : pageArt?.cinematics);
            var eligible = ReadingLineEligible();
            var id = ReadingLineId();
            var text = CurrentDialogueLine?.text ?? "";
            if (!string.Equals(measuredReadingBody, text, StringComparison.Ordinal))
            {
                measuredReadingBody = text;
                readingCharacterCount = DialogueTextElements.EndOffsets(text).Length;
            }
            var count = readingCharacterCount;
            var scroll = ReadingScroll();
            if (scroll != null && scroll.viewport != null && dialogueText != null)
            {
                var columns = Mathf.Max(1, Mathf.FloorToInt(scroll.viewport.rect.width / Mathf.Max(1, dialogueText.fontSize)));
                var rows = Mathf.Max(1, Mathf.FloorToInt(scroll.viewport.rect.height /
                    Mathf.Max(1, dialogueText.fontSize * dialogueText.lineSpacing)));
                count = Mathf.Min(count, columns * rows);
            }
            readingSession.AllowSkipUnread = allowSkipUnread;
            readingSession.Present(backroomSnapshot.CampaignId, id, text, eligible,
                readingHistory.Contains(id), count, dialogueCharactersPerSecond);
            if (!eligible || ReadingBlocked()) readingSession.Stop();
            if (eligible) { lastIneligibleReadingPanel = null; EnsureReadingBar(); }
            else if (dialoguePanel != null && lastIneligibleReadingPanel != dialoguePanel)
            {
                // A prefab can begin on observation (including a resumed save) before
                // this view has ever registered a reading bar. Hide that authored instance too.
                foreach (var bar in dialoguePanel.GetComponentsInChildren<DialogueReadingControlsBar>(true))
                    bar.gameObject.SetActive(false);
                lastIneligibleReadingPanel = dialoguePanel;
            }
            foreach (var entry in readingBars)
                if (entry.Value != null) entry.Value.gameObject.SetActive(eligible && entry.Key == dialoguePanel);
            if (activeReadingBar != null)
                activeReadingBar.Render(readingSession.Mode, eligible && !ReadingBlocked(), readingSession.CanSkip,
                    allowSkipUnread, readingSession.CountdownProgress01, readingSession.HoldFastForward);
        }

        private bool ReadingLineEligible()
        {
            if (CurrentDialogueLine == null || dialoguePanel == null || !dialoguePanel.activeInHierarchy ||
                advanceButton == null || !advanceButton.gameObject.activeInHierarchy || !advanceButton.interactable ||
                conversationPreviewComplete || choicesPanel != null && choicesPanel.activeInHierarchy) return false;
            if (lastPhase == Day1Phase.Narrative &&
                (backroomSnapshot.narrativeCursor?.sequenceId?.EndsWith(".observation", StringComparison.Ordinal) ?? false)) return false;
            return lastPhase == Day1Phase.Narrative || lastPhase == Day1Phase.Intro ||
                lastPhase == Day1Phase.Conversation || lastPhase == Day1Phase.IdentityReveal || lastPhase == Day1Phase.Departure;
        }

        private string ReadingLineId()
        {
            if (CurrentDialogueLine == null) return null;
            if (!string.IsNullOrEmpty(CurrentDialogueLineKey)) return CurrentDialogueLineKey;
            // The legacy conversation preview has no cue key. Its stable index is session-only;
            // it is never added to readNarrativeNodes or persisted as a new story ID.
            if (legacyReadingKey == null || legacyReadingDay != backroomSnapshot.Day || legacyReadingPhase != lastPhase ||
                legacyReadingIndex != backroomSnapshot.ConversationLineIndex)
            {
                legacyReadingDay = backroomSnapshot.Day; legacyReadingPhase = lastPhase;
                legacyReadingIndex = backroomSnapshot.ConversationLineIndex;
                legacyReadingKey = "legacy:" + legacyReadingDay + ":" + lastPhase + ":" + legacyReadingIndex;
            }
            return legacyReadingKey;
        }

        private bool ReadingBlocked()
        {
            if (!readingFocused || !isActiveAndEnabled || DialoguePaused) return true;
            var selected = EventSystem.current?.currentSelectedGameObject;
            return selected != null && selected.GetComponentInParent<UnityEngine.UI.InputField>() != null;
        }

        private void EnsureReadingBar()
        {
            if (!readingBars.TryGetValue(dialoguePanel, out var bar) || bar == null)
            {
                bar = dialoguePanel.GetComponentInChildren<DialogueReadingControlsBar>(true);
                if (bar == null)
                {
                    if (!readingPrefabChecked)
                    {
                        readingBarPrefab = Resources.Load<DialogueReadingControlsBar>(DialogueReadingControlsBar.ResourcePath);
                        readingPrefabChecked = true;
                    }
                    if (readingBarPrefab == null) return; // Installer/test verifies the shipped resource exists.
                    bar = Instantiate(readingBarPrefab, dialoguePanel.transform, false);
                    var rect = (RectTransform)bar.transform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                    rect.localScale = Vector3.one * (FormalServiceActive || FormalNarrativeActive ? 1 : 3);
                    // This is an initial placement only. An authored prefab instance is never repositioned.
                    PlaceNewReadingBar(rect);
                }
                var captured = bar;
                bar.Bind(() => ToggleReading(captured, false), () => ToggleReading(captured, true));
                readingBars[dialoguePanel] = bar;
            }
            activeReadingBar = bar;
        }

        private void PlaceNewReadingBar(RectTransform rect)
        {
            if (FormalNarrativeActive) { formalNarrativePage.PlaceReadingBar(rect); return; }
            var parent = (RectTransform)dialoguePanel.transform;
            var corners = new Vector3[4]; ((RectTransform)advanceButton.transform).GetWorldCorners(corners);
            var bottom = parent.InverseTransformPoint(corners[0]).y - parent.rect.yMin;
            rect.anchoredPosition = new Vector2(FormalServiceActive ? 104 : 24, Mathf.Round(bottom));
        }

        private void ToggleReading(DialogueReadingControlsBar source, bool skip)
        {
            if (source == null || source != activeReadingBar || !source.gameObject.activeInHierarchy ||
                !CanInteract(source.transform) || ReadingBlocked()) return;
            RefreshReadingControls(false);
            if (skip) readingSession.ToggleReadSkip(); else readingSession.ToggleAutomatic();
            source.Render(readingSession.Mode, readingSession.CanRead, readingSession.CanSkip,
                allowSkipUnread, readingSession.CountdownProgress01, readingSession.HoldFastForward);
        }

        private void TickReadingControls()
        {
            if (voiceLipSyncEnvelope != null && (serviceWaveformGraphic == null || narrativeWaveformGraphic == null))
                EnsureWaveformGraphics();
            RefreshReadingControls(false);
            var complete = !revealDialogue || dialogueReveal.State.IsComplete && !dialogueReveal.State.WasCancelled;
            var more = ReadingHasMoreTextBelow();
            var blocked = ReadingBlocked();
            var holdingCtrl = !blocked && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
            readingSession.HoldFastForward = holdingCtrl;
            if (readingSession.CanRead && !blocked && complete && !more)
                readingHistory.ObserveComplete(backroomSnapshot.CampaignId, ReadingLineId());
            // A normal voiced line can play without a CG overlay. Automatic reading must not
            // cut that voice off; deliberate read-skip / Ctrl fast-forward keeps its fast-forward semantics.
            var readyToWait = complete && !(readingSession.Mode == DialogueReadingMode.Automatic && !holdingCtrl && readingVoicePlaying?.Invoke() == true);
            var action = readingSession.Tick(Time.unscaledDeltaTime, Time.frameCount, readyToWait, blocked,
                more, GuiMotionPreferences.ReducedMotion);
            if (activeReadingBar != null && activeReadingBar.gameObject.activeInHierarchy)
                activeReadingBar.Render(readingSession.Mode, readingSession.CanRead && !blocked, readingSession.CanSkip,
                    allowSkipUnread, readingSession.CountdownProgress01, readingSession.HoldFastForward);
            switch (action)
            {
                case DialogueReadingAction.RevealLine:
                    CompleteRevealingDialogue();
                    break;
                case DialogueReadingAction.ScrollDown:
                    ScrollReadingForward();
                    break;
                case DialogueReadingAction.AdvanceLine:
                    dispatchingAutomaticAdvance = true;
                    try { OnAdvanceClicked(); }
                    finally { dispatchingAutomaticAdvance = false; }
                    break;
            }
        }

        private UnityEngine.UI.ScrollRect ReadingScroll()
        {
            if (FormalNarrativeActive) return formalNarrativePage.ActiveReadingScroll;
            if (measuredReadingText != dialogueText)
            {
                measuredReadingText = dialogueText;
                measuredReadingScroll = dialogueText == null ? null : dialogueText.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            }
            return measuredReadingScroll;
        }

        private bool ReadingHasMoreTextBelow()
        {
            var scroll = ReadingScroll();
            return scroll != null && scroll.viewport != null && scroll.content != null &&
                scroll.content.rect.height > scroll.viewport.rect.height + 1 && scroll.verticalNormalizedPosition > .005f;
        }

        private void ScrollReadingForward()
        {
            var scroll = ReadingScroll();
            if (scroll == null || scroll.content == null || scroll.viewport == null) return;
            var overflow = scroll.content.rect.height - scroll.viewport.rect.height;
            if (overflow <= 1) return;
            scroll.StopMovement();
            var overlap = dialogueText == null ? 0 : dialogueText.fontSize * dialogueText.lineSpacing;
            var step = Mathf.Max(scroll.viewport.rect.height * .5f, scroll.viewport.rect.height - overlap);
            scroll.verticalNormalizedPosition = Mathf.Max(0, scroll.verticalNormalizedPosition - step / overflow);
            var position = scroll.content.anchoredPosition;
            scroll.content.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
        }

        private bool AcceptReadingAdvanceInput() => dispatchingAutomaticAdvance || readingSession.AcceptManualInput(Time.frameCount);

        private void OnApplicationFocus(bool focused)
        {
            readingFocused = focused;
            if (!focused) readingSession.Stop();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) { readingFocused = false; readingSession.Stop(); }
            else readingFocused = Application.isFocused;
        }
    }
}
