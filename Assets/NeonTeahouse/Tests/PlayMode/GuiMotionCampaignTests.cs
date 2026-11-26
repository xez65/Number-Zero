#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    /// <summary>Formal-scene acceptance of real motion hooks, distinct from four-day campaign acceptance.</summary>
    [Ignore("Retired pre-Scheme-B 1920x1080 GuiButtonMotion/GuiMotionAtlas suite; Scheme B intentionally skips GuiButtonMotion and PlayGuiEffect on Formal* pixel-UI pages (Day1View.GuiMotion.cs:27,79 & handoff.md:41-42). Underlying tea/modal/forum gameplay is covered by FormalServiceIntegrationTests, TeaWorkspaceIntegrationTests, and FormalBackroomPagesPlayModeTests.")]
    public sealed class GuiMotionCampaignTests
    {
        private Day1Bootstrap boot;
        private bool previousReduced;
        private Day1View View => boot.View;
        private Day1Snapshot State => boot.Flow.Snapshot;

        [SetUp]
        public void Setup()
        {
            previousReduced = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FormalChoicesDragAndInfusionUseAcceptedCommandsOnly()
        {
            yield return StartGame();
            var buttons = View.GetComponentsInChildren<Button>(true);
            Assert.That(buttons.All(x => x.GetComponent<GuiButtonMotion>() != null), Is.True,
                "Dynamically built tea controls and existing pages must share the same motion component.");
            var motion = GuiButtonMotion.Attach(View.ObserveButton);
            var childCount = View.ObserveButton.transform.childCount;
            Assert.That(GuiButtonMotion.Attach(View.ObserveButton), Is.SameAs(motion));
            Assert.That(View.ObserveButton.transform.childCount, Is.EqualTo(childCount));
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            motion.OnPointerEnter(pointer);
            yield return new WaitForSecondsRealtime(.14f);
            Assert.That(motion.FrameAlpha, Is.GreaterThan(.5f));
            yield return FrameworkPresentationTests.Capture(View, "gui-01-button-hover");
            motion.OnPointerDown(pointer);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(motion.VisualOffset, Is.LessThan(-1.5f));
            yield return FrameworkPresentationTests.Capture(View, "gui-02-button-press");
            motion.OnPointerUp(pointer); motion.OnPointerExit(pointer);

            Press(View.ObserveButton);
            yield return ReadTo(Day1Phase.Ready);
            Press(View.ConversationButton);
            var sawChoice = false;
            var guard = 0;
            while (State.Phase != Day1Phase.Ready)
            {
                Assert.That(++guard, Is.LessThan(1600));
                if (SkipBlocking()) { yield return null; continue; }
                var choice = View.ChoiceButtons.FirstOrDefault(x => x.gameObject.activeInHierarchy && x.IsInteractable());
                if (choice != null)
                {
                    var choicesBefore = State.narrativeChoices.Count;
                    Press(choice);
                    Assert.That(View.LastGuiFeedback, Is.EqualTo("ink-stroke"));
                    Assert.That(State.narrativeChoices.Count, Is.GreaterThanOrEqualTo(choicesBefore));
                    if (!sawChoice)
                    {
                        sawChoice = true;
                        yield return new WaitForSecondsRealtime(.1f);
                        yield return FrameworkPresentationTests.Capture(View, "gui-03-choice-ink");
                    }
                }
                else Press(View.AdvanceButton);
                yield return null;
            }
            Assert.That(sawChoice, Is.True);

            // Rendering an effect must not award flags, change disposition or advance narrative.
            var beforeVisual = JsonUtility.ToJson(State);
            var visual = View.PlayGuiEffect("cup-ripple", View.PreparationCup, new Vector2(210, 105),
                new Vector2(.5f, .5f), new Vector2(0, 20));
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.GetComponent<RawImage>().raycastTarget, Is.False);
            Assert.That(JsonUtility.ToJson(State), Is.EqualTo(beforeVisual));

            Press(View.BrewButton);
            yield return ReadTo(Day1Phase.Brewing);
            var ideal = boot.Content.teaProfile.ideal;
            var leaf = Find("TeaLeaf:" + ideal.@base);
            Drag(leaf, View.PreparationCup);
            Assert.That(State.teaPreparation.baseId, Is.EqualTo(ideal.@base));
            Assert.That(View.LastGuiFeedback, Is.EqualTo("cup-ripple"));
            Press(Find("TeaAddon:" + ideal.addon));
            View.PreparationTemperatureSlider.value = ideal.temperature[0];
            Press(View.PreparationActionButton);
            Assert.That(State.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.WaterAdded));
            Assert.That(View.LastGuiFeedback, Is.EqualTo("cup-ripple"));
            Assert.That(View.PreparationTemperatureSlider.IsInteractable(), Is.False);
            yield return new WaitForSecondsRealtime(.12f);
            yield return FrameworkPresentationTests.Capture(View, "gui-04-cup-ripple");
            Press(View.PreparationActionButton); // lid
            Press(View.PreparationActionButton); // infusion
            Assert.That(State.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Steeping));
            Assert.That(View.LastGuiFeedback, Is.EqualTo("steam"));
            yield return null;
            var steam = View.GetComponentsInChildren<GuiMotionAtlas>(true).First(x => x.ClipId == "steam");
            Assert.That(steam.IsPlaying, Is.True);
            View.OpenSettings();
            yield return null;
            var heldTime = State.teaPreparation.elapsedSeconds;
            Assert.That(steam.IsPlaying, Is.False, "A modal stops the decorative loop.");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(State.teaPreparation.elapsedSeconds, Is.EqualTo(heldTime), "A modal pauses the real infusion too.");
            Assert.That(View.ReducedMotionToggle, Is.Not.Null);
            View.ReducedMotionToggle.isOn = true;
            yield return FrameworkPresentationTests.Capture(View, "gui-05-reduced-motion-settings");
            Press(View.SettingsCloseButton);
            yield return null;
            Assert.That(steam.IsPlaying, Is.False);
            Assert.That(View.PreparationActionButton.IsInteractable(), Is.True,
                "Reducing motion must preserve the action controls.");
            Assert.That(View.StopTeaInfusion(), Is.True);
            Assert.That(State.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Ready));
            Press(View.PreparationActionButton);
            Assert.That(State.Brewed, Is.True);
            Assert.That(State.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Served));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SaveAndForumAnimationsFollowSuccessAndDoNotWriteCampaignState()
        {
            yield return StartGame();
            Assert.That(GuiMotionAtlas.HasClip("save-seal"), Is.True);
            Assert.That(GuiMotionAtlas.HasClip("paper-reveal"), Is.True);
            var realState = JsonUtility.ToJson(State);
            var count = View.GuiFeedbackCount;
            View.NotifyGuiSaveSucceeded(false);
            Assert.That(View.GuiFeedbackCount, Is.EqualTo(count), "No pending journal save means no journal stamp.");
            View.NotifyGuiSaveSucceeded(true);
            Assert.That(View.LastGuiFeedback, Is.EqualTo("save-seal"));
            Assert.That(View.GuiFeedbackCount, Is.EqualTo(count + 1));
            yield return new WaitForSecondsRealtime(.14f);
            yield return FrameworkPresentationTests.Capture(View, "gui-06-save-seal");

            // This is a visual-hook check using formal content, not a fabricated completed campaign.
            var beforeJournal = State.Clone();
            beforeJournal.phase = Day1Phase.Backroom; beforeJournal.observed = true;
            beforeJournal.conversationResolved = true; beforeJournal.brewed = true; beforeJournal.grade = "A";
            beforeJournal.journalSaved = false;
            View.Render(beforeJournal, boot.Content);
            var afterJournal = beforeJournal.Clone();
            afterJournal.journalSaved = true; afterJournal.journalText = "今夜先留下她说过的话。";
            View.Render(afterJournal, boot.Content);
            count = View.GuiFeedbackCount;
            View.ReactToAcceptedGuiCommand(Day1Command.SaveJournal(afterJournal.journalText), beforeJournal, afterJournal);
            Assert.That(View.GuiFeedbackCount, Is.EqualTo(count), "Accepting the journal command alone is not disk success.");
            View.NotifyGuiSaveSucceeded();
            Assert.That(View.LastGuiFeedback, Is.EqualTo("save-seal"));
            Assert.That(View.GuiFeedbackCount, Is.EqualTo(count + 1));
            yield return new WaitForSecondsRealtime(.14f);
            yield return FrameworkPresentationTests.Capture(View, "gui-07-journal-seal");
            View.NotifyGuiSaveSucceeded();
            Assert.That(View.GuiFeedbackCount, Is.EqualTo(count + 1), "Repeated save notification cannot repeat a consumed journal stamp.");

            Press(Find("phoneEntry"));
            Press(Find("phoneForum"));
            yield return null;
            Press(Find("PhoneRecord:0"));
            yield return null;
            count = View.GuiFeedbackCount;
            View.CompleteForumReply(false, "本次没有保存成功。");
            Assert.That(View.GuiFeedbackCount, Is.EqualTo(count), "Failed reply must not celebrate success.");
            View.CompleteForumReply(true, "");
            Assert.That(View.LastGuiFeedback, Is.EqualTo("paper-reveal"));
            Assert.That(View.GuiFeedbackCount, Is.EqualTo(count + 1));
            yield return new WaitForSecondsRealtime(.12f);
            yield return FrameworkPresentationTests.Capture(View, "gui-08-forum-reply-reveal");
            Assert.That(JsonUtility.ToJson(State), Is.EqualTo(realState),
                "Invoking presentation hooks and synthetic View.Render states must leave the actual Flow unchanged.");
        }

        private IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            Press(View.NewGameButton);
            yield return ReadTo(Day1Phase.Ready);
        }

        private IEnumerator ReadTo(Day1Phase target)
        {
            var guard = 0;
            while (State.Phase != target)
            {
                Assert.That(++guard, Is.LessThan(1800), "Could not reach " + target);
                if (!SkipBlocking())
                {
                    var choice = View.ChoiceButtons.FirstOrDefault(x => x.gameObject.activeInHierarchy && x.IsInteractable());
                    if (choice != null) Press(choice);
                    else Press(View.AdvanceButton);
                }
                yield return null;
            }
            yield return null;
        }

        private bool SkipBlocking()
        {
            if (boot.Cinematics == null || !boot.Cinematics.IsBlocking) return false;
            Press(Find(boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue"));
            return true;
        }
        private Button Find(string name) => View.GetComponentsInChildren<Button>(true).First(x => x.name == name);
        private static void Press(Button button)
        {
            Assert.That(button != null && button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True,
                button == null ? "missing control" : button.name);
            button.onClick.Invoke();
        }
        private static void Drag(Button leaf, RectTransform cup)
        {
            var start = RectTransformUtility.WorldToScreenPoint(null, leaf.transform.position);
            var end = RectTransformUtility.WorldToScreenPoint(null, cup.TransformPoint(cup.rect.center));
            var pointer = new PointerEventData(EventSystem.current) {
                button = PointerEventData.InputButton.Left, position = start, pressPosition = start };
            ExecuteEvents.Execute(leaf.gameObject, pointer, ExecuteEvents.beginDragHandler);
            pointer.position = end;
            ExecuteEvents.Execute(leaf.gameObject, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(leaf.gameObject, pointer, ExecuteEvents.endDragHandler);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            GuiMotionPreferences.SetReducedMotion(previousReduced, true);
            if (boot == null) yield break;
            var scene = boot.gameObject.scene;
            SceneManager.SetActiveScene(SceneManager.CreateScene("GuiMotionCleanup"));
            yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
#endif
