using System.Collections;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class GuiInteractionMotionTests
    {
        private GameObject root;
        private bool previousReduced;

        [SetUp]
        public void SetUp()
        {
            previousReduced = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
            root = new GameObject("GuiMotionTests", typeof(Canvas));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            GuiMotionPreferences.SetReducedMotion(previousReduced, false);
        }

        [UnityTest]
        public IEnumerator ButtonPointerFeedbackDoesNotMoveLayoutOrDuplicateClicks()
        {
            var button = CreateButton();
            var rect = button.GetComponent<RectTransform>();
            var position = rect.anchoredPosition; var size = rect.sizeDelta;
            var motion = GuiButtonMotion.Attach(button);
            var count = button.transform.childCount;
            Assert.That(GuiButtonMotion.Attach(button), Is.SameAs(motion));
            Assert.That(button.transform.childCount, Is.EqualTo(count));
            var clicks = 0; button.onClick.AddListener(() => clicks++);
            var pointer = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
            motion.OnPointerEnter(pointer);
            yield return new WaitForSecondsRealtime(.16f);
            Assert.That(motion.FrameAlpha, Is.GreaterThan(.5f));
            motion.OnPointerDown(pointer);
            yield return new WaitForSecondsRealtime(.14f);
            Assert.That(motion.VisualOffset, Is.LessThan(-1.5f));
            Assert.That(rect.anchoredPosition, Is.EqualTo(position));
            Assert.That(rect.sizeDelta, Is.EqualTo(size));
            button.onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(1), "Motion must never invoke or duplicate business callbacks.");
            button.gameObject.SetActive(false);
            Assert.That(motion.IsAnimating, Is.False);
            Assert.That(motion.VisualOffset, Is.Zero);
            Assert.That(motion.FrameAlpha, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ReducedMotionKeepsStaticFocusAndClearsPhysicalDisplacement()
        {
            var motion = GuiButtonMotion.Attach(CreateButton());
            motion.OnPointerDown(new PointerEventData(null) { button = PointerEventData.InputButton.Left });
            yield return new WaitForSecondsRealtime(.14f);
            Assert.That(motion.VisualOffset, Is.LessThan(-1.5f));
            GuiMotionPreferences.SetReducedMotion(true, false);
            motion.OnSelect(new BaseEventData(null));
            Assert.That(motion.VisualOffset, Is.Zero);
            Assert.That(motion.FrameAlpha, Is.GreaterThan(.5f));
            Assert.That(motion.IsAnimating, Is.False);
            motion.OnDeselect(new BaseEventData(null));
            Assert.That(motion.FrameAlpha, Is.Zero);
        }

        [UnityTest]
        public IEnumerator PanelFadeRetainsInputFlagsAndRestoresOnInterruption()
        {
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            panel.transform.SetParent(root.transform, false);
            var group = panel.GetComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false; group.alpha = .8f;
            var position = panel.GetComponent<RectTransform>().anchoredPosition;
            var motion = GuiPanelMotion.Attach(panel);
            Assert.That(GuiPanelMotion.Attach(panel), Is.SameAs(motion));
            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(group.alpha, Is.GreaterThan(0f).And.LessThanOrEqualTo(.8f));
            Assert.That(group.interactable || group.blocksRaycasts, Is.False);
            Assert.That(panel.GetComponent<RectTransform>().anchoredPosition, Is.EqualTo(position));
            panel.SetActive(false);
            Assert.That(motion.IsAnimating, Is.False);
            Assert.That(group.alpha, Is.EqualTo(.8f));
            panel.SetActive(true);
            GuiMotionPreferences.SetReducedMotion(true, false);
            Assert.That(motion.IsAnimating, Is.False);
            Assert.That(group.alpha, Is.EqualTo(.8f));
            Assert.That(group.interactable || group.blocksRaycasts, Is.False);
        }

        private Button CreateButton()
        {
            var node = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            node.transform.SetParent(root.transform, false);
            node.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 72);
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(node.transform, false);
            label.GetComponent<Text>().text = "继续";
            var button = node.GetComponent<Button>(); button.targetGraphic = node.GetComponent<Image>();
            return button;
        }
    }
}
