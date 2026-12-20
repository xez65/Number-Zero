using System.Collections.Generic;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI.Production;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private bool guiMotionBound, pendingJournalStamp;
        private Toggle reducedMotionToggle;
        private readonly Dictionary<string, GuiMotionAtlas> guiEffects = new Dictionary<string, GuiMotionAtlas>();
        private GuiMotionAtlas cupSteam;
        private FormalMotionCoordinator formalMotion;
        private Button[] cachedToolbarButtons;
        private int feedbackDay;
        private string motionPhonePage;
        private readonly HashSet<string> revealedRecipeCards = new HashSet<string>();
        public Toggle ReducedMotionToggle => reducedMotionToggle;
        public int GuiFeedbackCount { get; private set; }
        public string LastGuiFeedback { get; private set; }

        private void EnsureGuiMotion()
        {
            EnsureFormalMotion();
            if (guiMotionBound || menuPanel == null || settingsPanel == null) return;
            guiMotionBound = true;
            foreach (var button in GetComponentsInChildren<Button>(true))
                if (!IsFormalServiceTransform(button.transform) && !IsFormalNarrativeTransform(button.transform) && !IsFormalUtilityTransform(button.transform) && !IsFormalFinalUiTransform(button.transform) && !IsFormalTeaGuidanceTransform(button.transform) && !IsFormalBackroomTransform(button.transform) && !IsFormalArchiveTransform(button.transform) && !IsFormalCinematicTransform(button.transform) && !IsFormalExtrasTransform(button.transform)) GuiButtonMotion.Attach(button);
            foreach (var panel in new[] { menuPanel, settingsPanel, infoPanel, brewReviewPanel,
                backroomPanel, cabinetPanel, storyPanel, backroomHubPanel, nightTeahousePanel, forumComposer })
                if (panel != null) GuiPanelMotion.Attach(panel);
            var label = CreateText("ReduceGuiMotionLabel", settingsPanel.transform, LoadFont(), "减少界面动效", 28,
                TextAnchor.MiddleLeft, warmInk, Color.clear);
            Box(label, 722, 510, 620, 56);
            reducedMotionToggle = CreateToggle("ReduceGuiMotion", settingsPanel.transform, GuiMotionPreferences.ReducedMotion);
            Box(reducedMotionToggle, 1620, 500, 80, 80);
            if (reducedMotionToggle.graphic != null) reducedMotionToggle.graphic.color = goldInk;
            if (pageArt != null)
            {
                Paint(reducedMotionToggle.targetGraphic as Image, "settings", "checkbox-off");
                Paint(reducedMotionToggle.graphic as Image, "settings", "checkbox-on");
            }
            reducedMotionToggle.onValueChanged.AddListener(value => {
                GuiMotionPreferences.SetReducedMotion(value);
                if (value && cupSteam != null) cupSteam.Stop();
            });
            GuiMotionPreferences.Changed += OnGuiMotionPreferenceChanged;
        }

        private void EnsureFormalMotion()
        {
            if (formalMotion == null) formalMotion = FormalMotionCoordinator.Attach(this);
            if (cachedToolbarButtons == null && (topMenuButton != null || topSaveButton != null || topResetButton != null || settingsButton != null))
                cachedToolbarButtons = new[] { topMenuButton, topSaveButton, topResetButton, settingsButton };
            if (formalMotion != null)
                formalMotion.SyncAll(this, backroomSnapshot, displayedPreparation, IsDialogueRevealSettled, CurrentDialogueLineKey, cachedToolbarButtons);
        }

        private void OnGuiMotionPreferenceChanged()
        {
            if (reducedMotionToggle != null) reducedMotionToggle.SetIsOnWithoutNotify(GuiMotionPreferences.ReducedMotion);
            if (GuiMotionPreferences.ReducedMotion)
                foreach (var effect in guiEffects.Values) if (effect != null) effect.Stop();
        }

        private void AnimatePhoneNavigation()
        {
            var next = backroomSnapshot?.Day + ":" + phoneApp + ":" + phoneItem;
            if (motionPhonePage == next || phoneContent == null) return;
            motionPhonePage = next;
            GuiPanelMotion.Attach(phoneContent.gameObject).PlayEnter();
            if (formalMotion != null) formalMotion.TriggerPhoneNavigationSheen();
        }

        private void RevealCabinetCards(IReadOnlyList<RecipeCardViewData> cards)
        {
            if (cards == null) return;
            for (var i = 0; i < cards.Count && i < cabinetCards.Count; i++)
            {
                var card = cards[i];
                if (card == null || !card.IsToday || !revealedRecipeCards.Add(card.Title + ":" + backroomSnapshot?.Day)) continue;
                PlayGuiEffect("paper-reveal", cabinetCards[i].GetComponent<RectTransform>(), new Vector2(450, 225),
                    new Vector2(.5f, .5f), Vector2.zero);
            }
        }

        public GuiMotionAtlas PlayGuiEffect(string id, RectTransform target, Vector2 size, Vector2 anchor,
            Vector2 offset, bool? loop = null)
        {
            if (target == null || IsFormalServiceTransform(target) || IsFormalNarrativeTransform(target) || IsFormalFinalUiTransform(target) || IsFormalTeaGuidanceTransform(target) || IsFormalBackroomTransform(target) || IsFormalArchiveTransform(target) || IsFormalCinematicTransform(target) || IsFormalExtrasTransform(target) || !target.gameObject.activeInHierarchy || !GuiMotionAtlas.HasClip(id)) return null;
            if (GuiMotionPreferences.ReducedMotion && loop == true) return null;
            var key = target.GetHashCode() + ":" + id;
            if (!guiEffects.TryGetValue(key, out var player) || player == null)
            {
                var node = new GameObject("GuiEffect-" + id, typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
                node.transform.SetParent(target, false);
                node.GetComponent<LayoutElement>().ignoreLayout = true;
                node.GetComponent<RawImage>().raycastTarget = false;
                player = node.AddComponent<GuiMotionAtlas>();
                guiEffects[key] = player;
            }
            var rect = player.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size; rect.anchoredPosition = offset;
            if (!player.Play(id, loop)) return null;
            GuiFeedbackCount++; LastGuiFeedback = id;
            return player;
        }

        public void ReactToAcceptedGuiCommand(Day1Command command, Day1Snapshot before, Day1Snapshot after)
        {
            if (command == null || before == null || after == null) return;
            if (feedbackDay != after.Day)
            {
                foreach (var effect in guiEffects.Values) if (effect != null) effect.Stop();
                feedbackDay = after.Day; pendingJournalStamp = false;
            }
            switch (command.Type)
            {
                case Day1CommandType.ChooseConversation:
                case Day1CommandType.ChoosePostTea:
                case Day1CommandType.ChooseNarrative:
                    // The choice controls are removed immediately by the accepted command. Keep
                    // their ink confirmation at the stable nameplate edge of the resulting line.
                    PlayGuiEffect("ink-stroke", dialoguePanel.GetComponent<RectTransform>(), new Vector2(360, 54),
                        new Vector2(0, 1), new Vector2(214, -24));
                    TriggerFormalBorderSheen(dialoguePanel);
                    break;
                case Day1CommandType.SaveJournal:
                    if (!before.JournalSaved && after.JournalSaved) pendingJournalStamp = true;
                    break;
                case Day1CommandType.PrepareTea:
                    if (command.TeaAction == "base" || command.TeaAction == "pour" || command.TeaAction == "stop")
                        PlayGuiEffect("cup-ripple", preparationCup, new Vector2(210, 105), new Vector2(.5f, .5f), new Vector2(0, 22));
                    if (command.TeaAction == "steep")
                        cupSteam = PlayGuiEffect("steam", preparationCup, new Vector2(160, 160), new Vector2(.5f, 1), new Vector2(0, 0), true);
                    if (command.TeaAction == "stop" || command.TeaAction == "serve")
                        if (cupSteam != null) cupSteam.Stop();
                    if (command.TeaAction == "serve")
                    {
                        PlayGuiEffect("paper-reveal", feedbackPanel.GetComponent<RectTransform>(), new Vector2(360, 150),
                            new Vector2(.75f, 1), new Vector2(0, -70));
                        TriggerFormalBorderSheen(feedbackPanel);
                    }
                    break;
            }
        }

        public void NotifyGuiSaveSucceeded(bool manual = false)
        {
            if (pendingJournalStamp)
            {
                pendingJournalStamp = false;
                var target = journalEditorOpen ? backroomPanel.transform : backroomHubPanel != null ? backroomHubPanel.transform : transform;
                PlayGuiEffect("save-seal", target as RectTransform, new Vector2(100, 100), new Vector2(.8f, .2f), Vector2.zero);
                if (HasFormalJournal && saveJournalButton != null)
                {
                    var saveFeel = saveJournalButton.GetComponent<FormalButtonFeel>();
                    if (saveFeel != null) saveFeel.TriggerFlash();
                }
            }
            else if (manual)
            {
                PlayGuiEffect("save-seal", topSaveButton.GetComponent<RectTransform>(), new Vector2(80, 80), new Vector2(.5f, .5f), new Vector2(0, -40));
                if (topSaveButton != null && topSaveButton.gameObject.activeInHierarchy)
                {
                    var topFeel = topSaveButton.GetComponent<FormalButtonFeel>();
                    if (topFeel != null) topFeel.TriggerFlash();
                }
                if (formalBackroomPage != null && formalBackroomPage.gameObject.activeInHierarchy)
                {
                    var saveSlot = formalBackroomPage.Find("save");
                    var backroomSave = saveSlot != null && saveSlot.rect != null ? saveSlot.rect.GetComponentInChildren<Button>(true) : null;
                    var backroomFeel = backroomSave != null ? backroomSave.GetComponent<FormalButtonFeel>() : null;
                    if (backroomFeel != null) backroomFeel.TriggerFlash();
                }
            }
        }

        private void NotifyForumMotion(bool success)
        {
            if (!success || phoneContent == null || phoneScroll == null) return;
            GuiPanelMotion.Attach(phoneContent.gameObject).PlayEnter();
            PlayGuiEffect("paper-reveal", phoneScroll.viewport, new Vector2(400, 180), new Vector2(.5f, 0), new Vector2(0, 90));
            if (formalMotion != null) formalMotion.TriggerPhoneNavigationSheen();
        }

        private void TickGuiMotion()
        {
            EnsureFormalMotion();
            if (VisibleModal != null || CinematicInputBlocked)
            {
                foreach (var effect in guiEffects.Values)
                    if (effect != null && effect.IsPlaying && effect.ClipId == "ink-stroke") effect.Stop();
            }
            if (cupSteam != null && cupSteam.IsPlaying &&
                (VisibleModal != null || CinematicInputBlocked || lastPhase != Day1Phase.Brewing)) cupSteam.Stop();
            else if (cupSteam != null && !cupSteam.IsPlaying && !GuiMotionPreferences.ReducedMotion &&
                VisibleModal == null && !CinematicInputBlocked && lastPhase == Day1Phase.Brewing &&
                displayedPreparation?.stage == TeaPreparationStage.Steeping && preparationCup.gameObject.activeInHierarchy)
                cupSteam.Play("steam", true);
        }

        private void TriggerFormalBorderSheen(GameObject target)
        {
            if (target == null || !target.activeInHierarchy) return;
            foreach (var border in target.GetComponentsInChildren<FormalPixelBorder>(true))
                if (border.gameObject.activeInHierarchy && border.GetComponentInParent<Selectable>() == null)
                    border.TriggerSheen();
        }

        private void ReleaseGuiMotion()
        {
            GuiMotionPreferences.Changed -= OnGuiMotionPreferenceChanged;
            guiEffects.Clear();
        }

        private void ResetGuiFeedback()
        {
            foreach (var effect in guiEffects.Values) if (effect != null) effect.Stop();
            pendingJournalStamp = false; motionPhonePage = null; feedbackDay = 0;
            revealedRecipeCards.Clear();
        }
    }
}
