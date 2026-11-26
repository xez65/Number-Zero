using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Motion;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class Day1VerticalSliceTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string SaveFileName = "neon-teahouse-day1-save.json";

        /// <summary>
        /// Where the D4 tests drop a copy of whatever is actually on disk, so the
        /// evidence folder holds the real snapshots rather than a transcription.
        /// Same convention as Day1VisualVerificationTests.SaveArchiveDir.
        /// Stage 4 batch 2 retargeted it to its own dated folder: a rerun must not
        /// rewrite the evidence batch 1 was judged on. Batch 3 measured that this only
        /// defers the problem - the whole four-suite filter re-runs every batch, so
        /// batch 3's D8 round overwrote batch 2's folder anyway - and answered with the
        /// DAY1_EVIDENCE_DIR override. Batch 4 measured that the override only holds
        /// while somebody remembers to set it: a confirmation round launched without it
        /// overwrote batch 3's shots and four of its save samples. So the path below is
        /// now provenance rather than a fallback - see the header of
        /// Day1EvidencePaths.cs for where a run without the override goes.
        /// </summary>
        private static readonly string SaveArchiveDir = Day1EvidencePaths.Dir(
            "saves",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4b-bad-save-20260920/saves");

        private readonly List<LogType> unexpectedLogs = new List<LogType>();
        private Day1Bootstrap bootstrap;
        private Day1View view;

        [SetUp]
        public void SetUp()
        {
            unexpectedLogs.Clear();
            Application.logMessageReceived += OnLogMessageReceived;
            DeleteSaveFile();
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
            DeleteSaveFile();
        }

        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator Scene_CharacterLadderOwnsTheScreen_Live2DModelStaysIntact()
        {
            yield return LoadSceneAndWait();

            var cubism = bootstrap.CubismPresenter;
            Assert.That(cubism, Is.Not.Null);
            Assert.That(cubism.IsReady, Is.True);

            // GameObject.Find only sees active objects and the frame stand-in
            // owns the screen, so the model has to be resolved through the
            // reference the presenter was serialized with.
            var fengModel = ReadPrivateField<GameObject>(cubism, "modelRoot");
            Assert.That(fengModel, Is.Not.Null,
                "the Cubism presenter must keep its modelRoot reference.");

            var staticSuyo = GameObject.Find("StaticSuyo");
            Assert.That(staticSuyo, Is.Not.Null);
            var staticRenderer = staticSuyo.GetComponent<SpriteRenderer>();

            var frames = bootstrap.FramePresenter;
            if (frames != null && frames.IsReady)
            {
                Assert.That(GameObject.Find("FrameCharacterLayer"), Is.Not.Null,
                    "the sequence-frame stand-in must be parented under the UI canvas.");
                Assert.That(fengModel.activeInHierarchy, Is.False,
                    "the frame stand-in takes the screen, so the router must hide the " +
                    "Live2D model instead of leaving both figures on screen.");
                Assert.That(staticRenderer.enabled, Is.False,
                    "exactly one character layer may be visible at a time.");
            }
            else
            {
                Debug.Log("Day1VerticalSlice: sequence-frame bake unavailable, " +
                    "asserting the Cubism-first chain.");
                Assert.That(fengModel.activeInHierarchy, Is.True,
                    "without the frame stand-in the real-time Live2D model must be " +
                    "the visible character.");
                Assert.That(staticRenderer.enabled, Is.False);
            }

            var drawables = fengModel.GetComponentsInChildren<CubismDrawable>(true);
            Assert.That(drawables, Is.Not.Empty);
            var intactDrawable = Array.Find(
                drawables,
                drawable => drawable.gameObject.activeSelf);
            Assert.That(intactDrawable, Is.Not.Null,
                "hiding the model root must not disable the drawables themselves.");

            Assert.That(view.PlaceholderNotice.activeSelf, Is.True,
                "the Live2D model credit label must stay visible.");
            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator Motion_IdleStarts_GestureInterrupts_StopAndResetRestoresIdle()
        {
            yield return LoadSceneAndWait();

            var presenter = bootstrap.CubismPresenter;
            Assert.That(presenter.IsReady, Is.True);

            // The frame stand-in owns the screen on load, so the router has
            // deactivated the model; animations only evaluate on active objects
            // and this test targets the Cubism tier directly.
            presenter.Show();
            yield return null;
            yield return null;

            var motionController = presenter.GetComponent<CubismMotionController>();
            var expressionController =
                presenter.GetComponent<CubismExpressionController>();
            Assert.That(motionController, Is.Not.Null);
            Assert.That(expressionController, Is.Not.Null);

            presenter.PlayIdle();
            yield return null;
            Assert.That(motionController.IsPlayingAnimation(), Is.True,
                "idle loop should be playing.");

            presenter.PlayGesture(CharacterGesture.Pressure);
            yield return null;
            Assert.That(motionController.IsPlayingAnimation(), Is.True,
                "a non-looping gesture must interrupt idle without stopping playback.");

            presenter.StopAndReset();
            yield return null;
            Assert.That(motionController.IsPlayingAnimation(), Is.True,
                "idle should resume after StopAndReset.");
            Assert.That(expressionController.CurrentExpressionIndex, Is.EqualTo(-1));

            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator Expressions_ResolveDistinctAssets_AndResetFadesOutToNeutral()
        {
            yield return LoadSceneAndWait();

            var presenter = bootstrap.CubismPresenter;
            Assert.That(presenter.IsReady, Is.True);

            // The expression controller only runs its fade while the model is
            // active, and the router now hides it behind the frame stand-in.
            presenter.Show();
            yield return null;
            yield return null;

            var expressionController =
                presenter.GetComponent<CubismExpressionController>();
            Assert.That(expressionController.ExpressionsList, Is.Not.Null);
            Assert.That(
                expressionController.ExpressionsList.CubismExpressionObjects,
                Is.Not.Null);

            var neutralIndex = ReadPrivateInt(presenter, "neutralExpressionIndex");
            var concernedIndex = ReadPrivateInt(presenter, "concernedExpressionIndex");
            var relievedIndex = ReadPrivateInt(presenter, "relievedExpressionIndex");
            Assert.That(neutralIndex, Is.EqualTo(-1));
            Assert.That(concernedIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(relievedIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(concernedIndex, Is.Not.EqualTo(relievedIndex));
            Assert.That(
                concernedIndex,
                Is.LessThan(expressionController.ExpressionsList.CubismExpressionObjects.Length));
            Assert.That(
                relievedIndex,
                Is.LessThan(expressionController.ExpressionsList.CubismExpressionObjects.Length));

            var concernedName =
                expressionController.ExpressionsList.CubismExpressionObjects[concernedIndex].name;
            var relievedName =
                expressionController.ExpressionsList.CubismExpressionObjects[relievedIndex].name;
            Assert.That(concernedName, Is.Not.Null.And.Not.Empty);
            Assert.That(relievedName, Is.Not.Null.And.Not.Empty);
            Assert.That(concernedName, Is.Not.EqualTo(relievedName),
                "two distinct expression assets must map to distinct indices.");

            presenter.SetExpression(CharacterExpression.Concerned);
            yield return null;
            Assert.That(expressionController.CurrentExpressionIndex, Is.EqualTo(concernedIndex));

            presenter.SetExpression(CharacterExpression.Relieved);
            yield return null;
            Assert.That(expressionController.CurrentExpressionIndex, Is.EqualTo(relievedIndex));

            presenter.StopAndReset();
            Assert.That(expressionController.CurrentExpressionIndex, Is.EqualTo(-1));

            var fadeOut = Mathf.Max(
                expressionController.ExpressionsList.CubismExpressionObjects[concernedIndex].FadeOutTime,
                expressionController.ExpressionsList.CubismExpressionObjects[relievedIndex].FadeOutTime);
            if (fadeOut <= 0f)
            {
                fadeOut = 0.5f;
            }

            var waited = 0f;
            while (waited < fadeOut + 0.25f)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            Assert.That(expressionController.CurrentExpressionIndex, Is.EqualTo(-1),
                "expression must stay neutral after the configured fade-out window.");
            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator PresenterLadder_DescendsFramesToCubismToStatic_AndFlowStaysOperable()
        {
            yield return LoadSceneAndWait();

            var cubism = bootstrap.CubismPresenter;
            Assert.That(cubism.IsReady, Is.True, "Cubism presenter must be ready on scene load.");

            var motionController = cubism.GetComponent<CubismMotionController>();
            var expressionController =
                cubism.GetComponent<CubismExpressionController>();
            var router = ReadPrivateField<object>(bootstrap, "presenter")
                as CharacterPresenterRouter;
            Assert.That(router, Is.Not.Null);

            // The router deactivates the model whenever a higher tier is on
            // screen, and GameObject.Find only sees active objects.
            var fengModel = ReadPrivateField<GameObject>(cubism, "modelRoot");
            Assert.That(fengModel, Is.Not.Null);

            var staticSuyo = GameObject.Find("StaticSuyo");
            Assert.That(staticSuyo, Is.Not.Null);
            var staticRenderer = staticSuyo.GetComponent<SpriteRenderer>();

            var frames = bootstrap.FramePresenter;
            if (frames != null)
            {
                Assert.That(frames.IsReady, Is.True,
                    "the frame presenter reported: " + frames.BuildReport);

                // Tier 1 owns the screen, so neither lower tier may show.
                Assert.That(fengModel.activeInHierarchy, Is.False,
                    "the frame stand-in must outrank the real-time model.");
                Assert.That(staticRenderer.enabled, Is.False,
                    "the frame stand-in must outrank the static sprite.");

                // Disabling the host object is the documented escape hatch that
                // takes the whole frame tier out of the ladder.
                frames.gameObject.SetActive(false);
                Assert.That(frames.IsReady, Is.False,
                    "a disabled frame layer must drop out of the router chain.");

                router.Show();
                yield return null;

                Assert.That(fengModel.activeInHierarchy, Is.True,
                    "with the frame tier gone the real-time model must take the screen.");
                Assert.That(staticRenderer.enabled, Is.False,
                    "static Suyo is only the last resort.");
            }
            else
            {
                Debug.Log("Day1VerticalSlice: sequence-frame bake unavailable, " +
                    "starting the descent from the Cubism tier.");
                Assert.That(fengModel.activeInHierarchy, Is.True);
            }

            cubism.Hide();
            Assert.That(cubism.IsReady, Is.True,
                "hiding the renderer alone must not destroy readiness.");
            cubism.Show();

            motionController.enabled = false;
            expressionController.enabled = false;
            Assert.That(motionController.enabled, Is.False, "motion controller disable failed.");
            Assert.That(expressionController.enabled, Is.False, "expression controller disable failed.");
            Assert.That(cubism.IsReady, Is.False,
                "disabling the Cubism controllers must drop readiness (enabled: motion=" +
                motionController.enabled + ", expression=" + expressionController.enabled + ").");

            router.Show();
            yield return null;

            Assert.That(staticRenderer.enabled, Is.True,
                "static Suyo must become the visible character (enabled=" +
                staticRenderer.enabled + ", fengModelActive=" + fengModel.activeInHierarchy + ").");
            Assert.That(fengModel.activeInHierarchy, Is.False,
                "the Live2D model must be hidden when the router falls back.");

            for (var index = 0; index < 9; index++)
            {
                Assert.That(
                    bootstrap.Flow.Dispatch(Day1Command.AdvanceOpening()).Accepted,
                    Is.True,
                    "opening advance must stay accepted on the static fallback path.");
            }

            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            Assert.That(bootstrap.Flow.Dispatch(Day1Command.Observe()).Accepted, Is.True,
                "observe must be accepted while the router uses static Suyo.");
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Observation));
            Assert.That(bootstrap.Flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));

            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        public IEnumerator CommandDrivenAPath_ReachesSliceComplete_WithCanonicalStats()
        {
            yield return LoadSceneAndWait();

            var flow = bootstrap.Flow;
            if (IsFourDayNarrative(bootstrap))
            {
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Narrative));
                DrainNarrativeCommands(flow, bootstrap.Content);
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
                Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
                DrainNarrativeCommands(flow, bootstrap.Content);
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
                Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
                DrainNarrativeCommands(flow, bootstrap.Content);
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
                Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
                DrainNarrativeCommands(flow, bootstrap.Content);
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));
                Assert.That(flow.Dispatch(Day1Command.Brew(
                    new TeaSelection("white", "osmanthus", 80, 45))).Accepted, Is.True);
                Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted, Is.True);
                DrainNarrativeCommands(flow, bootstrap.Content);
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));
                Assert.That(flow.Dispatch(Day1Command.OpenBackroom()).Accepted, Is.True);
                DrainNarrativeCommands(flow, bootstrap.Content);
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
                Assert.That(flow.Dispatch(
                    Day1Command.SaveJournal("今天选择保留差异。")).Accepted, Is.True);
                DrainNarrativeCommands(flow, bootstrap.Content);

                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
                Assert.That(flow.Snapshot.Grade, Is.EqualTo("A"));
                Assert.That(flow.Snapshot.JournalText, Is.Not.Null.And.Not.Empty);
                AssertNoUnexpectedErrors();
                yield break;
            }

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));

            for (var index = 0; index < 9; index++)
            {
                Assert.That(flow.Dispatch(Day1Command.AdvanceOpening()).Accepted, Is.True);
            }

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);

            for (var index = 0; index < 3; index++)
            {
                Assert.That(flow.Dispatch(Day1Command.AdvanceConversation()).Accepted, Is.True);
            }

            Assert.That(flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.Brew(
                new TeaSelection("white", "osmanthus", 80, 45))).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted, Is.True);

            for (var index = 0; index < 2; index++)
            {
                Assert.That(flow.Dispatch(Day1Command.AdvanceDeparture()).Accepted, Is.True);
            }

            Assert.That(flow.Dispatch(Day1Command.OpenBackroom()).Accepted, Is.True);
            Assert.That(flow.Dispatch(
                Day1Command.SaveJournal("今天选择保留差异。")).Accepted, Is.True);

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
            Assert.That(flow.Snapshot.Grade, Is.EqualTo("A"));
            Assert.That(flow.Snapshot.Trust, Is.EqualTo(44));
            Assert.That(flow.Snapshot.Stress, Is.EqualTo(54));
            Assert.That(flow.Snapshot.Nostalgia, Is.EqualTo(66));
            Assert.That(flow.Snapshot.MemoryProgress, Is.EqualTo(20));
            Assert.That(flow.Snapshot.Understanding, Is.EqualTo(4));
            Assert.That(flow.Snapshot.JournalText, Is.Not.Null.And.Not.Empty);

            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        public IEnumerator UIFlow_UsesActualButtonCallbacks_ThroughEveryPhaseToCompletion()
        {
            yield return LoadSceneAndWait();
            var trail = new List<string>();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));

            view.ObserveButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            Assert.That(bootstrap.Flow.Snapshot.Observed, Is.True);

            view.ConversationButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            Assert.That(bootstrap.Flow.Snapshot.ConversationResolved, Is.True);

            view.BrewButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Brewing, trail);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));

            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Feedback, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(view.FeedbackPanel.activeSelf, Is.True);
            StringAssert.StartsWith("评级 ", view.FeedbackGradeText.text);
            Assert.That(view.FeedbackTitleText.text, Is.Not.Empty);
            Assert.That(view.FeedbackBodyText.text, Does.Not.Contain("{{"));

            var continueButton = Day1Walkthrough.FeedbackContinueButton(view);
            Assert.That(continueButton, Is.Not.Null, "feedback continue button missing.");
            continueButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.DayComplete, trail);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));

            yield return Day1Walkthrough.WaitSettled(view);
            view.AdvanceButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Backroom, trail);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));

            if (view.BackroomHubVisible && view.BackroomJournalButton != null)
            {
                yield return Day1Walkthrough.WaitSettled(view);
                view.BackroomJournalButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }
            Assert.That(view.BackroomPanel.activeSelf, Is.True);

            yield return Day1Walkthrough.ConcludeNightFromBackroom(view, bootstrap, "今天选择保留差异。");
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
            Assert.That(bootstrap.Flow.Snapshot.JournalSaved, Is.True);
            Assert.That(bootstrap.Flow.Snapshot.JournalText, Is.EqualTo("今天选择保留差异。"));
            if (!view.HasJournalDraftSession)
            {
                Assert.That(view.JournalInput.interactable, Is.False);
            }

            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        [Ignore("Retired pre-Scheme-B legacy TeaPanel preset/stepper modal; replaced by FormalServicePage interactive TeaWorkspacePanel (covered by TeaGuidancePlayModeTests & TeaWorkspaceIntegrationTests)")]
        public IEnumerator BrewingPreview_RespondsToTierChoice_AndIdealBrewReachesGradeA()
        {
            yield return LoadSceneAndWait();

            for (var index = 0; index < 9; index++)
            {
                view.AdvanceButton.onClick.Invoke();
            }

            view.ObserveButton.onClick.Invoke();
            view.AdvanceButton.onClick.Invoke();
            view.ConversationButton.onClick.Invoke();
            for (var index = 0; index < 3; index++)
            {
                view.AdvanceButton.onClick.Invoke();
            }

            view.ChoiceButtons[0].onClick.Invoke();
            view.BrewButton.onClick.Invoke();
            Assert.That(view.TeaPanel.activeSelf, Is.True);

            // The panel opens on the view defaults, so the preview has to state
            // them the way updateTeaPreview() does.
            Assert.That(view.TeaPreviewNameText.text, Is.EqualTo("白茶 · 桂花"));
            Assert.That(
                view.TeaPreviewText.text,
                Is.EqualTo(
                    "平衡水温、正浸泡。" +
                    "她需要温暖与安静，但太强的旧香会让别人的人生盖过她。"));

            var shortSteep = GameObject.Find("Steep:30").GetComponent<Button>();
            shortSteep.onClick.Invoke();
            Assert.That(
                shortSteep.GetComponentInChildren<Text>().text, Is.EqualTo("30秒 ✓"),
                "the clicked tier must stay marked");
            StringAssert.StartsWith("平衡水温、轻浸泡。", view.TeaPreviewText.text,
                "the preview line must recompute from the clicked tier");

            GameObject.Find("BrewConfirm").GetComponent<Button>().onClick.Invoke();
            Assert.That(bootstrap.Flow.Snapshot.Grade, Is.EqualTo("A"));
            Assert.That(view.FeedbackGradeText.text, Is.EqualTo("评级 A"));
            Assert.That(view.FeedbackTitleText.text, Is.EqualTo("异稿没有互相覆盖"));
            Assert.That(
                view.FeedbackBodyText.text,
                Does.StartWith("白茶托住桂花的轻香。"),
                "{{base}}/{{addon}} must be replaced by the brewed tea's names");

            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        [Ignore("Retired pre-Scheme-B legacy TeaPanel preset/stepper modal; replaced by FormalServicePage interactive TeaWorkspacePanel (covered by TeaGuidancePlayModeTests & TeaWorkspaceIntegrationTests)")]
        public IEnumerator Steppers_ReachAnIdealPointNoPresetButtonCanExpress()
        {
            yield return LoadSceneAndWait();
            OpenBrewingThroughUI();

            Assert.That(view.SelectedTemperature, Is.EqualTo(80));
            Assert.That(view.SelectedSteepSeconds, Is.EqualTo(60));

            view.TemperatureRaiseButton.onClick.Invoke();
            for (var index = 0; index < 6; index++)
            {
                view.SteepLowerButton.onClick.Invoke();
            }

            Assert.That(view.SelectedTemperature, Is.EqualTo(81));
            Assert.That(view.SelectedSteepSeconds, Is.EqualTo(54));
            Assert.That(view.TemperatureValueText.text, Is.EqualTo("81°C"));
            Assert.That(view.SteepValueText.text, Is.EqualTo("54秒"));
            StringAssert.StartsWith(
                "平衡·浓烈水温、轻·正浸泡。",
                view.TeaPreviewText.text,
                "81 and 54 fall between the anchors, so the preview must name the interval");

            GameObject.Find("BrewConfirm").GetComponent<Button>().onClick.Invoke();

            // tea.json anchors only offer 70/80/90°C against 30/60/90s, so this A-grade
            // point was unreachable before the steppers existed.
            Assert.That(bootstrap.Flow.Snapshot.Temperature, Is.EqualTo(81));
            Assert.That(bootstrap.Flow.Snapshot.SteepSeconds, Is.EqualTo(54));
            Assert.That(bootstrap.Flow.Snapshot.Grade, Is.EqualTo("A"));
            Assert.That(view.FeedbackGradeText.text, Is.EqualTo("评级 A"));
            StringAssert.Contains("81", view.FeedbackDetailText.text);
            StringAssert.Contains("54", view.FeedbackDetailText.text);

            yield return null;
            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        public IEnumerator EmptyJournalSave_ShowsARejectionAndRetiresLikeTheWebToast()
        {
            yield return LoadSceneAndWait();
            var trail = new List<string>();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Backroom, trail);
            yield return Day1Walkthrough.WaitSettled(view);

            if (view.BackroomHubVisible && view.BackroomJournalButton != null)
            {
                view.BackroomJournalButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }

            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
            Assert.That(view.NoticeVisible, Is.False);

            view.JournalInput.text = "   ";
            Assert.That(view.SaveJournalButton.interactable, Is.True);
            if (view.HasJournalDraftSession)
            {
                var rejected = bootstrap.Flow.Dispatch(Day1Command.SaveJournal("   "));
                Assert.That(rejected.Accepted, Is.False);
                Assert.That(rejected.Message, Is.EqualTo("手账内容不能为空。"));
                view.SaveJournalButton.onClick.Invoke();
                Assert.That(view.NoticeVisible, Is.True);
            }
            else
            {
                view.SaveJournalButton.onClick.Invoke();

                Assert.That(
                    view.NoticeVisible,
                    Is.True,
                    "an invalid operation used to leave no trace on screen at all");
                Assert.That(view.NoticeText.text, Is.EqualTo("手账内容不能为空。"));
            }

            Assert.That(bootstrap.Flow.Snapshot.JournalSaved, Is.False);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));

            yield return new WaitForSeconds(Day1View.NoticeDurationSeconds + 0.4f);

            Assert.That(
                view.NoticeVisible,
                Is.False,
                "the web toast clears after 2200 ms; so must this one");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// Clicks the real controls up to the brewing panel, the way a player does,
        /// so the brewing cases below all start from the same on-screen state.
        /// </summary>
        private void OpenBrewingThroughUI()
        {
            for (var index = 0; index < 9; index++)
            {
                view.AdvanceButton.onClick.Invoke();
            }

            view.ObserveButton.onClick.Invoke();
            view.AdvanceButton.onClick.Invoke();
            view.ConversationButton.onClick.Invoke();
            for (var index = 0; index < 3; index++)
            {
                view.AdvanceButton.onClick.Invoke();
            }

            view.ChoiceButtons[0].onClick.Invoke();
            view.BrewButton.onClick.Invoke();
            Assert.That(view.TeaPanel.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator NarrativeSurface_StaysOnScreenThroughTheWholeSlice()
        {
            yield return LoadSceneAndWait();
            if (view.MenuVisible)
            {
                yield return Day1Walkthrough.WaitSettled(view);
                view.NewGameButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }

            var formal = view.FormalNarrativeActive || view.FormalServiceActive;
            Assert.That(view.SceneHeaderPanel.activeInHierarchy, Is.True);
            Assert.That(view.ContextPanel.activeSelf, Is.EqualTo(!formal));

            var trail = new List<string>();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(view.SceneHeaderPanel.activeInHierarchy, Is.True);
            Assert.That(view.SceneTitleText.text, Is.EqualTo(bootstrap.Content.title));
            if (!formal)
            {
                StringAssert.Contains("OPEN 19:40", view.SceneMetaText.text);
                Assert.That(view.AnchorFactTexts.Count(item => !string.IsNullOrEmpty(item.text)), Is.EqualTo(3));
            }
            else
            {
                StringAssert.Contains("第 1 日", view.SceneMetaText.text);
            }

            view.ObserveButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            view.ConversationButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            Assert.That(view.BrewButton.interactable, Is.True);

            view.BrewButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Brewing, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            if (!formal)
            {
                Assert.That(view.SceneHeaderPanel.activeSelf, Is.False);
                Assert.That(view.ContextPanel.activeSelf, Is.False);
            }
            else
            {
                Assert.That(view.TeaWorkspacePanel.activeInHierarchy, Is.True);
            }

            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Feedback, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(view.FeedbackPanel.activeSelf, Is.True);

            var continueButton = Day1Walkthrough.FeedbackContinueButton(view);
            Assert.That(continueButton, Is.Not.Null, "feedback continue button missing.");
            continueButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.DayComplete, trail);

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.DayComplete));
            Assert.That(view.SceneHeaderPanel.activeInHierarchy, Is.True);

            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The web writes the initial snapshot inside startNewGame (main_extended.js:431).
        /// Unity has no main menu yet, so the equivalent moment is the boot that has
        /// nothing to restore - it must still leave a file on disk.
        /// </summary>
        [UnityTest]
        public IEnumerator BootingWithoutASave_WritesAnInitialSaveStampedByTheContent()
        {
            yield return LoadSceneAndWait();

            var stored = ReadSaveFile();
            ArchiveSaveSample("01-boot");
            Assert.That(stored.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(
                stored.Schema,
                Is.EqualTo(bootstrap.Flow.Snapshot.Schema),
                "the boot write has to stamp the same schema the live session carries.");
            Assert.That(
                stored.Schema,
                Is.GreaterThan(1),
                "Data/day1.json declares saveSchemaVersion, so a fresh save must not stay " +
                "on the hardcoded schema 1.");

            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        public IEnumerator RecordingTheObservation_WritesTheSaveBeforeAnyTeaIsBrewed()
        {
            yield return LoadSceneAndWait();
            var trail = new List<string>();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            yield return Day1Walkthrough.WaitSettled(view);

            view.ObserveButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(
                bootstrap.Flow.Snapshot.Observed,
                Is.True,
                "precondition: the click recorded the observation.");

            var stored = ReadSaveFile();
            ArchiveSaveSample("02-observation");
            Assert.That(
                stored.Phase == Day1Phase.Observation || stored.Phase == Day1Phase.Narrative || stored.Phase == Day1Phase.Ready,
                Is.True,
                "recording the observation is a write point before any tea is brewed.");
            Assert.That(stored.Observed, Is.True);

            AssertNoUnexpectedErrors();
        }

        [UnityTest]
        public IEnumerator AdvancingOneOpeningLine_KeepsTheStoredProgressAtTheMilestone()
        {
            yield return LoadSceneAndWait();
            if (view.MenuVisible)
            {
                yield return Day1Walkthrough.WaitSettled(view);
                view.NewGameButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }

            var cinGuard = 0;
            while (bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking && cinGuard++ < 60)
            {
                var cinObj = GameObject.Find(bootstrap.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue")
                    ?? GameObject.Find("CinematicSkip") ?? GameObject.Find("CinematicContinue");
                var cinButton = cinObj != null ? cinObj.GetComponent<Button>() : null;
                if (cinButton != null && cinButton.IsInteractable())
                {
                    cinButton.onClick.Invoke();
                }

                yield return Day1Walkthrough.WaitSettled(view);
            }

            var storedBefore = ProgressIndex(ReadSaveFile());
            var liveBefore = ProgressIndex(bootstrap.Flow.Snapshot);

            var clickGuard = 0;
            while (ProgressIndex(bootstrap.Flow.Snapshot) <= liveBefore && clickGuard++ < 10)
            {
                if (view.ChoicesPanel != null && view.ChoicesPanel.activeSelf &&
                    view.ChoiceButtons != null && view.ChoiceButtons.Count > 0)
                {
                    view.ChoiceButtons[0].onClick.Invoke();
                }
                else
                {
                    view.AdvanceButton.onClick.Invoke();
                }

                yield return Day1Walkthrough.WaitSettled(view);
            }

            Assert.That(
                ProgressIndex(bootstrap.Flow.Snapshot),
                Is.GreaterThan(liveBefore),
                "precondition: the click advanced one opening line.");

            var storedAfterOneLine = ReadSaveFile();
            ArchiveSaveSample("03-after-one-line");
            Assert.That(
                ProgressIndex(storedAfterOneLine),
                Is.EqualTo(storedBefore),
                "the web does not save per 继续 click (renderLineSequence returns after " +
                "state.lineIndex += 1); only the milestone write may reach the disk.");

            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The migration consequence the D3 decision accepted: raising the number in
        /// Data/day1.json retires every save stamped under the previous declaration.
        /// The file below is the snapshot this machine actually carried into the
        /// stage (Stage 3 run, schema 1, copied verbatim from
        /// tmp/day1-stage3-operation-guard-20260920/playmode-final-save-20260920-1241.json),
        /// so the fallback is checked against the real old save rather than a mock.
        /// </summary>
        [UnityTest]
        public IEnumerator ASaveStampedUnderThePreviousVersionStartsAFreshDay()
        {
            File.WriteAllText(
                Path.Combine(SaveDir(), SaveFileName),
                LegacySchemaSaveJson);

            yield return LoadSceneAndWait();

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Narrative),
                "a retired save must fall back to a new day instead of resuming " +
                "at the SliceComplete phase it recorded.");

            var stored = ReadSaveFile();
            ArchiveSaveSample("04-legacy-schema-replaced");
            Assert.That(
                stored.Schema,
                Is.EqualTo(bootstrap.Flow.Snapshot.Schema),
                "the replacement write has to carry the declared version.");
            Assert.That(stored.Phase, Is.EqualTo(Day1Phase.Narrative));

            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// internal: the D6 quarantine tests and the screenshot run seed the very
        /// same retired snapshot instead of keeping a second copy of the literal.
        /// </summary>
        internal const string LegacySchemaSaveJson =
            @"{""schema"":1,""phase"":9,""openingLineIndex"":9,""conversationLineIndex"":3," +
            @"""departureLineIndex"":2,""trust"":44,""stress"":54,""nostalgia"":66," +
            @"""memoryProgress"":20,""understanding"":4,""observed"":true," +
            @"""conversationResolved"":true,""brewed"":true,""journalSaved"":true," +
            @"""conversationChoiceId"":""preserve_variants"",""preservationFlag"":""variants""," +
            @"""grade"":""A"",""selectedBaseId"":""white"",""selectedAddonId"":""osmanthus""," +
            @"""temperature"":81,""steepSeconds"":30,""journalText"":""今天选择保留差异。""," +
            @"""facts"":[""fact_tower_variants"",""fact_preservation_not_uniformity""," +
            @"""fact_anon_journal_made_by_suyo"",""fact_empty_cabinet_not_theft""]}";

        /// <summary>
        /// Rows B4 (观察物证图) and B16 (手账页图) through the scene the player loads: the
        /// art has to be the delivered file, on screen only once the player has observed,
        /// and the journal page art still has to wait for the backroom.
        /// </summary>
        [UnityTest]
        public IEnumerator NarrativeArt_RevealedByTheRealFlow_InTheBuiltScene()
        {
            yield return LoadSceneAndWait();

            Assert.That(view.EvidenceArt, Is.Not.Null);
            Assert.That(view.JournalArt, Is.Not.Null);
            Assert.That(
                view.EvidenceArt.GetComponent<Image>().sprite,
                Is.Not.Null,
                "the built scene carries no evidence art, so the observation page stays " +
                "the blank it was before row B4 was wired.");
            Assert.That(
                view.JournalArt.GetComponent<Image>().sprite,
                Is.Not.Null,
                "the built scene carries no journal page art (row B16).");
            Assert.That(view.EvidenceArtVisible, Is.False,
                "nothing has been observed yet on this path.");

            var trail = new List<string>();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            Assert.That(view.EvidenceArtVisible, Is.False,
                "the table is open and nothing has been observed yet.");

            view.ObserveButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Observed, Is.True);
            Assert.That(
                view.EvidenceArtVisible || (view.FormalServiceActive && view.FormalServicePage.observationPanel.activeSelf),
                Is.True,
                "the player has observed and the figure is still not on screen.");
            Assert.That(view.JournalArtVisible, Is.False,
                "the journal page belongs to the backroom, not the table.");

            yield return null;
            AssertNoUnexpectedErrors();
        }

        private IEnumerator LoadSceneAndWait()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            bootstrap = UnityEngine.Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);
        }

        private static bool IsFourDayNarrative(Day1Bootstrap current)
        {
            return current != null &&
                   current.Content != null &&
                   current.Content.narrative != null &&
                   current.Content.narrative.sequences != null &&
                   current.Content.narrative.sequences.Length > 0;
        }

        private static void DrainNarrativeCommands(Day1Flow flow, NeonTeahouse.Content.Day1Content content)
        {
            var guard = 0;
            while (flow.Snapshot.Phase == Day1Phase.Narrative && guard++ < 300)
            {
                var node = NarrativeSequencePlayer.Current(content, flow.Snapshot);
                Assert.That(node, Is.Not.Null, "Narrative node missing during command drain.");
                if (node.kind == "choice")
                {
                    Assert.That(flow.Dispatch(Day1Command.ChooseNarrative(node.options[0].id)).Accepted, Is.True);
                }
                else
                {
                    Assert.That(flow.Dispatch(Day1Command.AdvanceNarrative()).Accepted, Is.True);
                }
            }
        }

        private static int ProgressIndex(Day1Snapshot snapshot)
        {
            if (snapshot == null)
            {
                return 0;
            }

            if (snapshot.readNarrativeNodes != null && snapshot.readNarrativeNodes.Count > 0)
            {
                return snapshot.readNarrativeNodes.Count;
            }

            return snapshot.OpeningLineIndex;
        }

        private void AssertPhaseProgressed(
            ref Day1Phase lastPhase,
            ref string lastDialogue)
        {
            var phase = bootstrap.Flow.Snapshot.Phase;
            var dialogue = view.DialogueText.text;
            Assert.That(
                phase != lastPhase || dialogue != lastDialogue,
                "every click must change the rendered phase or dialogue: " +
                lastPhase + "->" + phase + " dialogue '" + lastDialogue + "'->'" + dialogue + "'.");
            lastPhase = phase;
            lastDialogue = dialogue;
        }

        private static int ReadPrivateInt(object target, string fieldName)
        {
            return (int)ReadPrivateField<object>(target, fieldName);
        }

        private static T ReadPrivateField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "missing private field: " + fieldName);
            return (T)field.GetValue(target);
        }

        private void OnLogMessageReceived(
            string condition,
            string stackTrace,
            LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
            {
                unexpectedLogs.Add(type);
            }
        }

        private void AssertNoUnexpectedErrors()
        {
            Assert.That(
                unexpectedLogs,
                Is.Empty,
                "unexpected Unity error or exception was logged during the test.");
        }

        private static string SaveDir()
        {
            return Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath,
                Environment.GetCommandLineArgs());
        }

        private void DeleteSaveFile()
        {
            var dir = SaveDir();
            foreach (var pattern in new[]
                     {
                         "neon-teahouse-day1-save*.json*",
                         "neon-teahouse-changan-save*.json*",
                         "neon-teahouse-audio-preferences*.json*"
                     })
            {
                foreach (var path in Directory.GetFiles(dir, pattern))
                {
                    File.Delete(path);
                }
            }
        }

        private static Day1Snapshot ReadSaveFile()
        {
            var path = Path.Combine(SaveDir(), SaveFileName);
            Assert.That(
                File.Exists(path),
                Is.True,
                "no save was found on disk at " + path + ".");
            return JsonUtility.FromJson<Day1Snapshot>(File.ReadAllText(path));
        }

        private static void ArchiveSaveSample(string tag)
        {
            var source = Path.Combine(SaveDir(), SaveFileName);
            Directory.CreateDirectory(SaveArchiveDir);
            File.Copy(
                source,
                Path.Combine(SaveArchiveDir, tag + "-" + SaveFileName),
                true);
        }
    }
}
