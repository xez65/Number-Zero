using System;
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
        public event Action OpeningRitualCompleted;
        public event Action<string> HotspotClueDiscovered;
        public event Action<int> RadioDecoded;
        public event Action<int> DeductionSolved;
        public event Action<string> ModuleIntroSeen;
        public event Action<TeaAromaZone, int> TeaMicroReactionChanged;

        private OpeningTeahouseRitualOverlay openingRitual;
        private GongfuTeaThermalController teaThermalController;
        private CharacterGazeTracker characterGazeTracker;
        private SceneHotspotLayer sceneHotspotLayer;
        private BackroomRadioMinigame radioMinigame;
        private BackroomDeductionBoard deductionBoard;

        private Button backroomRadioButton;
        private Button backroomDeductionButton;
        private Text backroomRadioLabel;
        private Text backroomDeductionLabel;
        private bool gameplayV2Attached;

        public OpeningTeahouseRitualOverlay OpeningRitual => openingRitual;
        public GongfuTeaThermalController TeaThermalController => teaThermalController;
        public CharacterGazeTracker GazeTracker => characterGazeTracker;
        public SceneHotspotLayer HotspotLayer => sceneHotspotLayer;
        public BackroomRadioMinigame RadioMinigame => radioMinigame;
        public BackroomDeductionBoard DeductionBoard => deductionBoard;
        public Button BackroomRadioButton => backroomRadioButton;
        public Button BackroomDeductionButton => backroomDeductionButton;

        public bool OpeningRitualActive => openingRitual != null && openingRitual.IsActive;

        public bool IsV2WorkshopOpen =>
            OpeningRitualActive ||
            (radioMinigame != null && radioMinigame.IsOpen) ||
            (deductionBoard != null && deductionBoard.IsOpen);

        public void EnsureGameplayV2Attached()
        {
            if (gameplayV2Attached || formalServicePage == null) return;
            gameplayV2Attached = true;

            if (openingRitual == null)
                openingRitual = gameObject.AddComponent<OpeningTeahouseRitualOverlay>();

            if (characterGazeTracker == null)
                characterGazeTracker = gameObject.AddComponent<CharacterGazeTracker>();
            if (formalServicePage.characterViewport != null)
                characterGazeTracker.BindViewport(formalServicePage.characterViewport);

            if (sceneHotspotLayer == null)
                sceneHotspotLayer = gameObject.AddComponent<SceneHotspotLayer>();
            sceneHotspotLayer.Attach(
                formalServicePage,
                characterGazeTracker,
                () => backroomSnapshot != null ? backroomSnapshot.Day : 1,
                clueId => backroomSnapshot != null && backroomSnapshot.discoveredHotspotClues != null &&
                          backroomSnapshot.discoveredHotspotClues.Contains(clueId),
                CanShowSceneHotspots,
                OnSceneHotspotClicked,
                () => !HasSeenModuleIntro("hotspots"),
                () => MarkModuleIntroSeen("hotspots"));

            if (teaThermalController == null)
                teaThermalController = gameObject.AddComponent<GongfuTeaThermalController>();
            teaThermalController.Attach(
                formalServicePage,
                delta =>
                {
                    if (!CanEditTea()) return;
                    var current = displayedPreparation != null ? displayedPreparation.temperature : 80;
                    var next = Mathf.Clamp(current + delta, MinimumTemperature, MaximumTemperature);
                    if (next != current) TeaInput("temperature", value: next);
                },
                CanEditTea,
                () => displayedPreparation,
                () => lastPhase == Day1Phase.Brewing,
                (zone, temp) => TeaMicroReactionChanged?.Invoke(zone, temp),
                () => !HasSeenModuleIntro("gongfu_tea"),
                () => MarkModuleIntroSeen("gongfu_tea"));

            if (radioMinigame == null)
                radioMinigame = gameObject.AddComponent<BackroomRadioMinigame>();
            if (deductionBoard == null)
                deductionBoard = gameObject.AddComponent<BackroomDeductionBoard>();
        }

        public void TriggerOpeningRitual(Action<bool> onDone = null)
        {
            EnsureGameplayV2Attached();
            if (openingRitual == null) return;
            readingSession.Stop();
            openingRitual.Show(skipped =>
            {
                OpeningRitualCompleted?.Invoke();
                onDone?.Invoke(skipped);
            });
        }

        public bool HasSeenModuleIntro(string moduleId)
        {
            return !string.IsNullOrEmpty(moduleId) &&
                   backroomSnapshot != null &&
                   backroomSnapshot.seenModuleIntros != null &&
                   backroomSnapshot.seenModuleIntros.Contains(moduleId);
        }

        public void MarkModuleIntroSeen(string moduleId)
        {
            if (string.IsNullOrEmpty(moduleId) || backroomSnapshot == null) return;
            if (backroomSnapshot.seenModuleIntros == null)
                backroomSnapshot.seenModuleIntros = new System.Collections.Generic.List<string>();
            if (backroomSnapshot.seenModuleIntros.Contains(moduleId)) return;
            backroomSnapshot.seenModuleIntros.Add(moduleId);
            ModuleIntroSeen?.Invoke(moduleId);
        }

        public void OpenRadioMinigame()
        {
            EnsureGameplayV2Attached();
            if (radioMinigame == null || backroomSnapshot == null) return;
            var day = backroomSnapshot.Day;
            var already = backroomSnapshot.decodedRadioDays != null && backroomSnapshot.decodedRadioDays.Contains(day);
            var showIntro = !HasSeenModuleIntro("radio") && !already;
            radioMinigame.Open(day, already, d =>
            {
                if (backroomSnapshot != null)
                {
                    if (backroomSnapshot.decodedRadioDays == null) backroomSnapshot.decodedRadioDays = new System.Collections.Generic.List<int>();
                    if (!backroomSnapshot.decodedRadioDays.Contains(d)) backroomSnapshot.decodedRadioDays.Add(d);
                }
                RadioDecoded?.Invoke(d);
                RefreshBackroomWorkshopButtons();
            }, () =>
            {
                RefreshBackroomWorkshopButtons();
                focusAnchorPhase = null;
                ApplyStoryFocus();
            }, showIntro, () => MarkModuleIntroSeen("radio"));
        }

        public void OpenDeductionBoard()
        {
            EnsureGameplayV2Attached();
            if (deductionBoard == null || backroomSnapshot == null) return;
            var day = backroomSnapshot.Day;
            var already = backroomSnapshot.solvedDeductionDays != null && backroomSnapshot.solvedDeductionDays.Contains(day);
            var showIntro = !HasSeenModuleIntro("deduction") && !already;
            deductionBoard.Open(day, backroomSnapshot, already, d =>
            {
                if (backroomSnapshot != null)
                {
                    if (backroomSnapshot.solvedDeductionDays == null) backroomSnapshot.solvedDeductionDays = new System.Collections.Generic.List<int>();
                    if (!backroomSnapshot.solvedDeductionDays.Contains(d)) backroomSnapshot.solvedDeductionDays.Add(d);
                }
                DeductionSolved?.Invoke(d);
                RefreshBackroomWorkshopButtons();
            }, () =>
            {
                RefreshBackroomWorkshopButtons();
                focusAnchorPhase = null;
                ApplyStoryFocus();
            }, showIntro, () => MarkModuleIntroSeen("deduction"));
        }

        private bool CloseV2WorkshopsIfOpen()
        {
            if (openingRitual != null && openingRitual.IsActive) { openingRitual.Skip(); return true; }
            if (radioMinigame != null && radioMinigame.IsOpen) { radioMinigame.Close(); return true; }
            if (deductionBoard != null && deductionBoard.IsOpen) { deductionBoard.Close(); return true; }
            return false;
        }

        private bool CanShowSceneHotspots()
        {
            if (!FormalServiceActive || backroomSnapshot == null) return false;
            if (VisibleModal != null || CinematicInputBlocked || ScreenTransitionBlocked || IsV2WorkshopOpen) return false;
            if (choicesPanel != null && choicesPanel.activeInHierarchy) return false;
            if (formalServicePage != null && formalServicePage.feedbackPanel != null && formalServicePage.feedbackPanel.activeInHierarchy) return false;
            if (formalServicePage != null && formalServicePage.observationPanel != null && formalServicePage.observationPanel.activeInHierarchy) return false;
            return lastPhase == Day1Phase.Ready || lastPhase == Day1Phase.Intro ||
                   lastPhase == Day1Phase.Narrative || lastPhase == Day1Phase.Conversation ||
                   lastPhase == Day1Phase.Brewing || lastPhase == Day1Phase.IdentityReveal ||
                   lastPhase == Day1Phase.Departure;
        }

        private void OnSceneHotspotClicked(string clueId, string banterText)
        {
            // Pause Auto-Read without disrupting the active narrative cursor or dialogue text.
            if (readingSession.Mode == DialogueReadingMode.Automatic)
                readingSession.Stop();
            if (backroomSnapshot != null)
            {
                if (backroomSnapshot.discoveredHotspotClues == null) backroomSnapshot.discoveredHotspotClues = new System.Collections.Generic.List<string>();
                if (!backroomSnapshot.discoveredHotspotClues.Contains(clueId))
                    backroomSnapshot.discoveredHotspotClues.Add(clueId);
            }
            UiAudioRequested?.Invoke("sfx.paper");
            HotspotClueDiscovered?.Invoke(clueId);
        }

        private void EnsureBackroomWorkshopButtons()
        {
            if (formalBackroomPage == null || backroomRadioButton != null) return;
            var theme = formalBackroomPage.theme;
            var font = theme != null && theme.font != null ? theme.font : LoadFont();

            backroomRadioButton = CreateBackroomWorkshopButton("BackroomRadioEntry", formalBackroomPage.transform, font, theme,
                "长安暗频 · 未破译", 296f, 258f, 156f, 28f, out backroomRadioLabel);
            backroomRadioButton.onClick.AddListener(() => RunControl(backroomRadioButton, OpenRadioMinigame));

            backroomDeductionButton = CreateBackroomWorkshopButton("BackroomDeductionEntry", formalBackroomPage.transform, font, theme,
                "记忆证物 · 推理板", 296f, 292f, 156f, 28f, out backroomDeductionLabel);
            backroomDeductionButton.onClick.AddListener(() => RunControl(backroomDeductionButton, OpenDeductionBoard));

            RefreshBackroomWorkshopButtons();
        }

        private void RefreshBackroomWorkshopButtons()
        {
            if (backroomRadioButton == null || backroomDeductionButton == null) return;
            var show = formalBackroomBound && !phoneOpen && !journalEditorOpen && !nightTeahouseOpen && IsBackroomHubPhase;
            backroomRadioButton.gameObject.SetActive(show);
            backroomDeductionButton.gameObject.SetActive(show);
            if (!show || backroomSnapshot == null) return;

            var day = backroomSnapshot.Day;
            var radioDone = backroomSnapshot.decodedRadioDays != null && backroomSnapshot.decodedRadioDays.Contains(day);
            var solvedDone = backroomSnapshot.solvedDeductionDays != null && backroomSnapshot.solvedDeductionDays.Contains(day);
            var clueCount = 3;
            if (backroomSnapshot.discoveredHotspotClues != null)
                foreach (var c in backroomSnapshot.discoveredHotspotClues)
                    if (c.StartsWith("day" + day + ".", StringComparison.Ordinal)) clueCount++;
            if (radioDone) clueCount++;

            if (backroomRadioLabel != null)
                backroomRadioLabel.text = radioDone ? "长安暗频 · 已破译" : "长安暗频 · 调频";
            if (backroomDeductionLabel != null)
                backroomDeductionLabel.text = solvedDone ? "记忆证物 · 已结案" : "记忆证物 · " + clueCount + " 条";

            var rb = backroomRadioButton.GetComponentInChildren<FormalBackroomBorder>(true);
            if (rb != null) rb.SetMotionState(radioDone ? 1f : 0f, 0f, 0f);
            var db = backroomDeductionButton.GetComponentInChildren<FormalBackroomBorder>(true);
            if (db != null) db.SetMotionState(solvedDone ? 1f : 0f, 0f, 0f);
        }

        private static Button CreateBackroomWorkshopButton(string name, Transform parent, Font font, GameUITheme theme,
            string caption, float x, float y, float w, float h, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.color = Color.white;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = theme != null ? theme.ButtonIdleColor : new Color32(31, 27, 34, 244);
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme != null ? theme.button : new Color32(47, 39, 44, 250);
            colors.disabledColor = theme != null ? theme.panel : new Color32(20, 18, 24, 220);
            btn.colors = colors;

            var borderGo = new GameObject("FormalBackroomBorder", typeof(RectTransform), typeof(FormalBackroomBorder));
            borderGo.transform.SetParent(go.transform, false);
            var br = (RectTransform)borderGo.transform;
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            var border = borderGo.GetComponent<FormalBackroomBorder>();
            border.theme = theme; border.tier = FormalButtonTier.Secondary; border.raycastTarget = false;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(go.transform, false);
            var lr = (RectTransform)lblGo.transform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(6f, 2f); lr.offsetMax = new Vector2(-6f, -2f);
            label = lblGo.GetComponent<Text>();
            label.font = font; label.fontSize = 12; label.text = caption;
            label.color = theme != null ? (Color)theme.body : new Color32(242, 234, 224, 255);
            label.alignment = TextAnchor.MiddleCenter; label.supportRichText = false; label.raycastTarget = false;
            return btn;
        }
    }
}
