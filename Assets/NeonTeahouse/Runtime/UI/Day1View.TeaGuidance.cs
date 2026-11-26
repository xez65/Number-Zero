using NeonTeahouse.Tea;
using NeonTeahouse.UI.Production;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private TeaCatalog guidanceCatalog;
        private TeaGuidancePanel teaGuidance;
        private TeaGuidancePage guidancePage;
        private bool teaGuidanceBound;
        private Button teaGuidanceButton;
        public TeaGuidancePanel TeaGuidance => teaGuidance;
        public void ConfigureTeaGuidance(TeaCatalog catalog) { guidanceCatalog = catalog; }

        private static bool IsFormalTeaGuidanceTransform(Transform target) => target != null &&
            target.GetComponentInParent<TeaGuidancePanel>(true) != null;

        private bool PrepareTeaGuidance()
        {
            if (infoPanel == null || guidanceCatalog == null) return false;
            if (teaGuidance == null) teaGuidance = infoPanel.GetComponentInChildren<TeaGuidancePanel>(true);
            // Explicit installation, so fixtures and older scenes keep their own layout.
            if (teaGuidance == null || !teaGuidance.Validate(out _)) return false;
            if (teaGuidanceBound) return true;
            var oldScroll = infoPanel.transform.Find("InfoScroll");
            if (oldScroll != null) oldScroll.gameObject.SetActive(false);
            Stretch((RectTransform)infoPanel.transform, 0, 0, 0, 0);
            var background = infoPanel.GetComponent<Image>();
            if (background != null) { background.sprite = null; background.overrideSprite = null; background.color = Color.clear; }
            infoCloseButton.transform.SetParent(teaGuidance.closeSlot, false);
            Stretch((RectTransform)infoCloseButton.transform, 0, 0, 0, 0);
            infoCloseButton.transform.localScale = Vector3.one;
            StyleTeaGuidanceButton(infoCloseButton, teaGuidance.theme);
            for (var i = 0; i < teaGuidance.tabs.Length; i++)
            {
                var index = i;
                StyleTeaGuidanceButton(teaGuidance.tabs[i], teaGuidance.theme);
                teaGuidance.tabs[i].onClick.AddListener(() => {
                    if (!CanInteract(teaGuidance.tabs[index].transform)) return;
                    guidancePage = (TeaGuidancePage)index; RefreshTeaGuidance(true);
                });
            }
            teaGuidanceBound = true;
            return true;
        }

        private void BindTeaGuidanceEntry()
        {
            if (formalServicePage == null || teaGuidanceButton != null) return;
            var node = formalServicePage.teaPanel.transform.Find("TeaGuidanceButton");
            teaGuidanceButton = node != null ? node.GetComponent<Button>() : null;
            if (teaGuidanceButton == null) return;
            teaGuidanceButton.onClick.AddListener(() => RunFormalControl(teaGuidanceButton,
                () => OpenTeaGuidance(TeaGuidancePage.CurrentStep)));
        }

        public void OpenTeaGuidance(TeaGuidancePage page = TeaGuidancePage.CurrentStep)
        {
            if (infoPanel == null) return;
            if (!PrepareTeaGuidance()) { OpenOverlay(infoPanel); return; }
            guidancePage = page;
            RefreshTeaGuidance(true);
            OpenOverlay(infoPanel);
        }

        private void RefreshTeaGuidance(bool resetScroll = false)
        {
            if (!PrepareTeaGuidance() || backroomSnapshot == null || lastContent == null) return;
            teaGuidance.Present(guidancePage,
                TeaGuidanceContent.Build(guidancePage, backroomSnapshot, lastContent, guidanceCatalog), resetScroll);
        }

        private void ApplyTeaGuidanceStatus()
        {
            if (backroomSnapshot?.Day == 1 && backroomSnapshot.Phase == NeonTeahouse.Flow.Day1Phase.Brewing &&
                (backroomSnapshot.settings?.Tips ?? true) && preparationStatus != null)
                preparationStatus.text = TeaGuidanceContent.ShortStep(backroomSnapshot);
        }

        private void ApplyTeaGuidanceFeedback()
        {
            if (guidanceCatalog == null || backroomSnapshot == null || lastContent == null ||
                !backroomSnapshot.Brewed || feedbackDetailText == null) return;
            feedbackDetailText.text = TeaGuidanceContent.Feedback(backroomSnapshot, lastContent, guidanceCatalog);
        }

        private void BindTeaIngredientSubmit(Button button, string id)
        {
            var submit = button.GetComponent<TeaIngredientSubmit>();
            if (submit == null) submit = button.gameObject.AddComponent<TeaIngredientSubmit>();
            submit.Configure(() => button.IsInteractable() && CanEditTea(), () => TeaInput("base", id));
        }

        private static void StyleTeaGuidanceButton(Button button, GameUITheme theme)
        {
            foreach (var motion in button.GetComponents<GuiButtonMotion>()) motion.enabled = false;
            foreach (var focus in button.GetComponents<Day1FocusRing>()) focus.enabled = false;
            foreach (var outline in button.GetComponentsInChildren<Outline>(true)) outline.enabled = false;
            var oldMotionBorder = button.transform.Find("GuiMotionBorder");
            if (oldMotionBorder != null) oldMotionBorder.gameObject.SetActive(false);
            button.transition = Selectable.Transition.ColorTint; button.spriteState = default;
            var image = button.GetComponent<Image>();
            if (image != null) { image.sprite = null; image.overrideSprite = null; image.color = Color.white; }
            var colors = button.colors;
            colors.normalColor = colors.disabledColor = theme.ink;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
            colors.colorMultiplier = 1; colors.fadeDuration = .1f; button.colors = colors;
            var border = button.GetComponentInChildren<FormalPixelBorder>(true);
            if (border == null)
            {
                var node = new GameObject("FormalTeaGuidanceBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(FormalPixelBorder));
                node.transform.SetParent(button.transform, false);
                Stretch((RectTransform)node.transform, 0, 0, 0, 0);
                border = node.GetComponent<FormalPixelBorder>();
            }
            border.theme = theme; border.raycastTarget = false; border.color = theme.border;
            var text = button.GetComponentInChildren<Text>(true);
            if (text == null) return;
            Stretch(text.rectTransform, 4, 2, 4, 2); text.rectTransform.localScale = Vector3.one;
            text.font = theme.font; text.fontSize = theme.bodySize; text.color = theme.body; text.lineSpacing = theme.lineSpacing;
            text.resizeTextForBestFit = false; text.raycastTarget = false; text.alignment = TextAnchor.MiddleCenter;
        }
    }
}
