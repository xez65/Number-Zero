using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private GameObject teaWorkspacePanel;
        private Text preparationTitle, preparationStatus, preparationSelection, preparationTemperature, infusionTime;
        private Slider preparationTemperatureSlider, infusionProgress;
        private RectTransform preparationCup;
        private Image preparationTeaImage, preparationLeafImage, preparationLidImage;
        private Button preparationAction, preparationReset;
        private readonly Button[] preparationLeaves = new Button[4];
        private readonly Button[] preparationAddons = new Button[4];
        private TeaPreparationData displayedPreparation;
        private int infusionStoppedFrame = -1;
        private bool preparationRefreshing;

        public GameObject TeaWorkspacePanel => teaWorkspacePanel;
        public Slider PreparationTemperatureSlider => preparationTemperatureSlider;
        public Slider InfusionProgress => infusionProgress;
        public RectTransform PreparationCup => preparationCup;
        public Button PreparationActionButton => preparationAction;
        public Button PreparationResetButton => preparationReset;
        private Selectable PreferredTeaPreparationControl => FindTeaPreparationFocus();

        private Selectable FindTeaPreparationFocus()
        {
            if (preparationAction != null && preparationAction.gameObject.activeInHierarchy && preparationAction.IsInteractable())
                return preparationAction;
            for (var i = 0; i < preparationLeaves.Length; i++)
            {
                var leaf = preparationLeaves[i];
                if (leaf != null && leaf.gameObject.activeInHierarchy && leaf.IsInteractable())
                    return leaf;
            }
            if (preparationTemperatureSlider != null && preparationTemperatureSlider.gameObject.activeInHierarchy &&
                preparationTemperatureSlider.IsInteractable())
                return preparationTemperatureSlider;
            for (var i = 0; i < preparationAddons.Length; i++)
            {
                var addon = preparationAddons[i];
                if (addon != null && addon.gameObject.activeInHierarchy && addon.IsInteractable())
                    return addon;
            }
            if (preparationReset != null && preparationReset.gameObject.activeInHierarchy && preparationReset.IsInteractable())
                return preparationReset;
            return null;
        }

        private void BuildTeaPreparationWorkspace()
        {
            if (teaWorkspacePanel != null) return;
            teaWorkspacePanel = CreatePanel("TeaWorkspace", transform, new Color(.12f, .10f, .09f, .98f));
            if (pageArt != null) Paint(teaWorkspacePanel.GetComponent<Image>(), "operating", "panel-general");
            preparationTitle = TeaLabel("PreparationTitle", "备一盏茶", 32);
            preparationStatus = TeaLabel("PreparationStatus", "", 26);
            preparationSelection = TeaLabel("PreparationSelection", "", 24);
            preparationTemperature = TeaLabel("PreparationTemperature", "水温 80°C", 26);
            infusionTime = TeaLabel("InfusionTime", "", 24);
            preparationTemperatureSlider = CreateSlider("PreparationTemperature", teaWorkspacePanel.transform,
                goldInk, MinimumTemperature, MaximumTemperature, 80);
            preparationTemperatureSlider.wholeNumbers = true;
            preparationTemperatureSlider.onValueChanged.AddListener(value => {
                if (!preparationRefreshing && CanEditTea()) TeaInput("temperature", value: Mathf.RoundToInt(value));
            });
            for (var i = 0; i < BaseIds.Length; i++)
            {
                var id = BaseIds[i];
                var button = CreateButton("TeaLeaf:" + id, teaWorkspacePanel.transform, LoadFont(), BaseName(id), 24);
                preparationLeaves[i] = button;
                var icon = CreateArtImage("Ingredient", button.transform);
                icon.sprite = pageArt?.Find("operating", "base-" + id); icon.preserveAspect = true; icon.raycastTarget = false;
                button.gameObject.AddComponent<TeaWorkspaceDrag>().Configure(CanEditTea,
                    pointer => DropTeaIntoCup("base", id, pointer.position, pointer.pressEventCamera), icon);
                button.onClick.AddListener(() => {
                    if (NeonTeahouse.UI.Production.MobileLayoutRuntime.IsMobileLayout && CanEditTea())
                        TeaInput("base", id);
                });
                // Pointer input uses dragging on desktop, tap-or-drag on mobile. Keyboard submission places the focused ingredient.
                BindTeaIngredientSubmit(button, id);
                var addon = AddonIds[i];
                preparationAddons[i] = CreateButton("TeaAddon:" + addon, teaWorkspacePanel.transform, LoadFont(), AddonName(addon), 24);
                preparationAddons[i].onClick.AddListener(() => TeaInput("addon", addon));
            }
            var cup = CreatePanel("PreparationCup", teaWorkspacePanel.transform, new Color(.20f, .17f, .13f));
            preparationCup = cup.GetComponent<RectTransform>();
            preparationTeaImage = CreateArtImage("CupArt", cup.transform);
            preparationTeaImage.sprite = pageArt?.Find("operating", "icon-brew");
            preparationTeaImage.preserveAspect = true; preparationTeaImage.raycastTarget = false;
            preparationLeafImage = CreateArtImage("LeavesInCup", cup.transform);
            preparationLeafImage.preserveAspect = true; preparationLeafImage.raycastTarget = false;
            var cupLabel = CreateText("CupLabel", cup.transform, LoadFont(), "茶盏", 24, TextAnchor.MiddleCenter, warmInk, Color.clear);
            Box(cupLabel, 0, 158, 230, 36);
            preparationLidImage = CreateArtImage("Lid", cup.transform);
            preparationLidImage.color = goldInk;
            preparationLidImage.raycastTarget = false;
            infusionProgress = CreateSlider("InfusionProgress", teaWorkspacePanel.transform, goldInk, 0, 1, 0);
            infusionProgress.interactable = false;
            preparationReset = CreateButton("ResetPreparation", teaWorkspacePanel.transform, LoadFont(), "清空茶盏", 26);
            preparationReset.onClick.AddListener(() => TeaInput("reset"));
            preparationAction = CreateButton("TeaPreparationAction", teaWorkspacePanel.transform, LoadFont(), "开始备茶", 28);
            preparationAction.onClick.AddListener(TeaPreparationAction);
            LayoutTeaPreparationWorkspace();
            // Keep the newly created page below menus and modal blockers.
            teaWorkspacePanel.transform.SetSiblingIndex(teaPanel.transform.GetSiblingIndex());
        }

        private Text TeaLabel(string name, string text, int size)
        {
            var label = CreateText(name, teaWorkspacePanel.transform, LoadFont(), text, size, TextAnchor.UpperLeft, warmInk, Color.clear);
            label.resizeTextForBestFit = false; label.lineSpacing = 1.2f; label.raycastTarget = false;
            return label;
        }

        private void LayoutTeaPreparationWorkspace()
        {
            if (teaWorkspacePanel == null || IsFormalServiceTransform(teaWorkspacePanel.transform)) return;
            Box(preparationTitle, 28, 20, 730, 48);
            Box(preparationStatus, 28, 76, 730, 76);
            Box(preparationTemperature, 28, 156, 200, 40);
            Box(preparationTemperatureSlider, 250, 152, 510, 48);
            for (var i = 0; i < 4; i++)
            {
                Box(preparationLeaves[i], 28 + i * 187, 218, 174, 96);
                var icon = preparationLeaves[i].transform.Find("Ingredient");
                Box(icon, 10, 10, 52, 64);
                var label = preparationLeaves[i].GetComponentInChildren<Text>();
                if (label != null) { Box(label, 62, 18, 108, 58); label.alignment = TextAnchor.MiddleCenter; }
                Box(preparationAddons[i], 28 + i * 187, 326, 174, 54);
            }
            Box(preparationCup, 295, 394, 230, 198);
            Box(preparationTeaImage, 48, 18, 135, 122);
            Box(preparationLeafImage, 90, 53, 54, 48);
            Box(preparationLidImage, 48, 18, 135, 14);
            Box(preparationSelection, 30, 396, 244, 130);
            Box(preparationReset, 30, 535, 232, 62);
            Box(preparationAction, 552, 520, 210, 76);
            Box(infusionProgress, 30, 602, 500, 24);
            Box(infusionTime, 550, 604, 225, 36);
        }

        public void RefreshTeaPreparationWorkspace(Day1Snapshot state, Day1Content content)
        {
            if (state == null || content == null) return;
            BuildTeaPreparationWorkspace();
            displayedPreparation = state.teaPreparation?.version == 1 ? state.teaPreparation : null;
            var brewing = state.Phase == Day1Phase.Brewing;
            var stage = displayedPreparation?.stage ?? TeaPreparationStage.Preparing;
            var editable = brewing && stage == TeaPreparationStage.Preparing;
            preparationRefreshing = true;
            preparationTemperatureSlider.SetValueWithoutNotify(displayedPreparation?.temperature ?? 80);
            preparationRefreshing = false;
            preparationTemperatureSlider.interactable = editable;
            preparationTemperature.text = "水温 " + (displayedPreparation?.temperature ?? 80) + "°C";
            for (var i = 0; i < 4; i++)
            {
                preparationLeaves[i].interactable = editable;
                preparationAddons[i].interactable = editable;
                var image = preparationLeaves[i].GetComponent<Image>();
                if (FormalServiceActive) image.sprite = null;
                else if (pageArt != null) Paint(image, "operating", displayedPreparation?.baseId == BaseIds[i] ? "button-choice-selected" : "button-choice-normal");
            }
            preparationReset.interactable = editable && !string.IsNullOrEmpty(displayedPreparation?.baseId);
            var baseId = displayedPreparation?.baseId;
            var isMobile = NeonTeahouse.UI.Production.MobileLayoutRuntime.IsMobileLayout;
            preparationSelection.text = string.IsNullOrEmpty(baseId) ? (isMobile ? "轻点或拖入茶盏" : "将茶叶拖入茶盏") :
                BaseName(baseId) + "\n" + AddonName(displayedPreparation.addonId) +
                (stage >= TeaPreparationStage.WaterAdded ? "\n本杯已注水" : "\n尚未注水");
            preparationLeafImage.sprite = TeaPreparationLeafSprite(baseId);
            if (FormalServiceActive) preparationLeafImage.overrideSprite = null;
            var lidClosed = stage == TeaPreparationStage.Lidded || stage == TeaPreparationStage.Steeping;
            preparationLeafImage.enabled = preparationLeafImage.sprite != null && !lidClosed;
            preparationLidImage.gameObject.SetActive(lidClosed);
            var activeInfusion = brewing && stage == TeaPreparationStage.Steeping;
            var progress = displayedPreparation == null ? 0 : displayedPreparation.elapsedSeconds / displayedPreparation.animationSeconds;
            infusionProgress.gameObject.SetActive(activeInfusion || brewing && stage == TeaPreparationStage.Ready);
            infusionProgress.SetValueWithoutNotify(progress);
            infusionTime.gameObject.SetActive(infusionProgress.gameObject.activeSelf);
            infusionTime.text = "浸泡 " + Mathf.RoundToInt(30 + progress * 60) + " 秒";
            preparationStatus.text = !brewing ? state.Brewed ? "本日的茶已奉上。" : "先观察顾客，再听她说。" :
                stage == TeaPreparationStage.Preparing ? (isMobile ? "选好水温，轻点或将茶叶拖入茶盏。" : "选好水温，将茶叶拖入茶盏。") :
                stage == TeaPreparationStage.WaterAdded ? "水已入盏，请盖上盖子。" :
                stage == TeaPreparationStage.Lidded ? "盖子已合上，可以开始浸泡。" :
                stage == TeaPreparationStage.Steeping ? (isMobile ? "浸泡完成后点击「出汤」。" : "按回车出汤，也可以点击「出汤」。") :
                stage == TeaPreparationStage.Ready ? "茶已出汤，请奉给顾客。" : "本日的茶已奉上。";
            var canStart = state.Phase == Day1Phase.Ready && state.Observed && state.ConversationResolved && !state.Brewed;
            preparationAction.gameObject.SetActive(true);
            preparationAction.interactable = canStart || brewing &&
                (stage != TeaPreparationStage.Preparing || !string.IsNullOrEmpty(baseId));
            SetButtonLabel(preparationAction, !brewing ? (FormalServiceActive ? (state.Brewed ? "茶已奉上" : canStart ? "进入备茶" : "待前置完成") : "开始备茶") :
                stage == TeaPreparationStage.Preparing ? "加水" : stage == TeaPreparationStage.WaterAdded ? "盖盖子" :
                stage == TeaPreparationStage.Lidded ? "浸泡" : stage == TeaPreparationStage.Steeping ? "出汤 ↵" : "奉茶");
            teaWorkspacePanel.SetActive(UsesServiceWorkspace(state, content));
            ApplyTeaGuidanceStatus();
        }

        public void RefreshTeaPreparationProgress(float elapsed, float duration)
        {
            if (displayedPreparation == null || displayedPreparation.stage != TeaPreparationStage.Steeping || duration <= 0) return;
            var previousSeconds = Mathf.RoundToInt(30 + displayedPreparation.elapsedSeconds / duration * 60);
            displayedPreparation.elapsedSeconds = elapsed;
            var progress = elapsed / duration;
            infusionProgress.SetValueWithoutNotify(progress);
            var seconds = Mathf.RoundToInt(30 + progress * 60);
            if (previousSeconds != seconds) infusionTime.text = "浸泡 " + seconds + " 秒";
        }

        private bool CanEditTea() => lastPhase == Day1Phase.Brewing && teaWorkspacePanel != null &&
            teaWorkspacePanel.activeInHierarchy && CanInteract(teaWorkspacePanel.transform) &&
            (displayedPreparation == null || displayedPreparation.stage == TeaPreparationStage.Preparing);

        private void TeaInput(string action, string id = null, float value = 0)
        {
            if (teaWorkspacePanel == null || !teaWorkspacePanel.activeInHierarchy || !CanInteract(teaWorkspacePanel.transform)) return;
            Raise(Day1Command.PrepareTea(action, id, value));
        }

        public bool DropTeaIntoCup(string kind, string id, Vector2 position, Camera camera = null)
        {
            if (!CanEditTea()) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(preparationCup, position, camera))
            {
                ShowNotice(NeonTeahouse.UI.Production.MobileLayoutRuntime.IsMobileLayout
                    ? "茶叶还没入盏。请拖到茶盏中央，或直接轻点茶叶放入。"
                    : "茶叶还没入盏。请拖到茶盏中央，或选中茶叶后按回车放入。");
                return false;
            }
            TeaInput(kind, id); return true;
        }

        private void TeaPreparationAction()
        {
            if (!preparationAction.IsInteractable() || !CanInteract(teaWorkspacePanel.transform)) return;
            if (lastPhase == Day1Phase.Ready) { Raise(Day1Command.OpenBrewing()); return; }
            if (lastPhase != Day1Phase.Brewing) return;
            switch (displayedPreparation?.stage ?? TeaPreparationStage.Preparing)
            {
                case TeaPreparationStage.Preparing: TeaInput("pour"); break;
                case TeaPreparationStage.WaterAdded: TeaInput("lid"); break;
                case TeaPreparationStage.Lidded:
                    // Prevent the same Return event that starts infusion from also stopping it.
                    infusionStoppedFrame = Time.frameCount; TeaInput("steep"); break;
                case TeaPreparationStage.Steeping:
                    if (TeaIngredientSubmit.TeaTextInputHasFocus()) return;
                    infusionStoppedFrame = Time.frameCount; TeaInput("stop"); break;
                case TeaPreparationStage.Ready:
                    TeaInput("serve"); break;
            }
        }

        public bool StopTeaInfusion()
        {
            if (TeaIngredientSubmit.TeaTextInputHasFocus()) return false;
            if (lastPhase != Day1Phase.Brewing || displayedPreparation?.stage != TeaPreparationStage.Steeping ||
                !CanInteract(teaWorkspacePanel.transform) || !teaWorkspacePanel.activeInHierarchy) return false;
            infusionStoppedFrame = Time.frameCount;
            TeaInput("stop");
            if (preparationAction != null && preparationAction.gameObject.activeInHierarchy && preparationAction.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(preparationAction.gameObject);
            return true;
        }

        private void UpdateTeaPreparationWorkspace()
        {
            if (teaWorkspacePanel == null || !teaWorkspacePanel.activeInHierarchy || !CanInteract(teaWorkspacePanel.transform) ||
                lastPhase != Day1Phase.Brewing || displayedPreparation?.stage != TeaPreparationStage.Steeping) return;
            if (!TeaIngredientSubmit.TeaTextInputHasFocus() && infusionStoppedFrame != Time.frameCount && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            { StopTeaInfusion(); return; }
            if (displayedPreparation.elapsedSeconds < displayedPreparation.animationSeconds)
                TeaInput("tick", value: Time.unscaledDeltaTime);
            // Animate only local cup contents. Background and characters keep their own transforms.
            if (FormalServiceActive) return; // Pixel cup and leaves keep integer transforms.
            var scale = 1f + .025f * Mathf.Sin(Time.unscaledTime * 3f);
            preparationLeafImage.rectTransform.localScale = Vector3.one * scale;
        }
    }
}
