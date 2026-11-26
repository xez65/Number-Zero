using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class LaterNightViewTests
    {
        private GameObject canvas;
        private Day1View view;
        private Day1Content content;

        [SetUp]
        public void SetUp()
        {
            canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            view = Day1View.Create(canvas.transform);
            // Tests exercise a gameplay page directly; close the startup menu so modal guards
            // do not intercept the page controls under test.
            view.CloseMenu();
            content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvas);
        }

        [Test]
        public void PostTeaChoicesAndIdentityAdvanceUseTheirOwnCommandsAndProgress()
        {
            var snapshot = new Day1Snapshot { day = 4, phase = Day1Phase.PostTeaChoice };
            view.Render(snapshot, content);
            Assert.That(view.DialoguePanel.activeSelf, Is.True);
            Assert.That(view.ChoicesPanel.activeSelf, Is.True);
            Assert.That(view.AdvanceButton.gameObject.activeSelf, Is.False);
            StringAssert.Contains(content.conversation.postTeaPrompt, view.DialogueText.text);
            Assert.That(view.DialogueProgressText.text, Is.Empty);
            Day1Command emitted = null;
            view.CommandRequested += command => emitted = command;
            view.ChoiceButtons[1].onClick.Invoke();
            Assert.That(emitted.Type, Is.EqualTo(Day1CommandType.ChoosePostTea));
            Assert.That(emitted.ChoiceId, Is.EqualTo(content.conversation.postTeaChoices[1].id));
            snapshot.postTeaChoiceId = emitted.ChoiceId;
            snapshot.phase = Day1Phase.IdentityReveal;
            view.Render(snapshot, content);
            Assert.That(view.ChoicesPanel.activeSelf, Is.False);
            Assert.That(view.AdvanceButton.gameObject.activeSelf, Is.True);
            Assert.That(view.DialogueText.text, Is.EqualTo("回应\n" + content.conversation.postTeaChoices[1].response));
            Assert.That(view.DialogueProgressText.text, Is.EqualTo("01 / 04"));
            view.AdvanceButton.onClick.Invoke();
            Assert.That(emitted.Type, Is.EqualTo(Day1CommandType.AdvanceIdentityReveal));
            snapshot.identityRevealLineIndex = 3;
            view.Render(snapshot, content);
            StringAssert.Contains(content.identityRevealLines[2].text, view.DialogueText.text);
            Assert.That(view.DialogueProgressText.text, Is.EqualTo("04 / 04"));
        }

        [Test]
        public void FeedbackAppendsOnlyMatchingVariantsAndUsesSourceContinueLabel()
        {
            var snapshot = new Day1Snapshot { day = 4, phase = Day1Phase.Feedback, grade = "A" };
            var matching = content.teaProfile.feedbackVariants[0];
            snapshot.flags.Set(matching.whenFlag, matching.whenEquals);
            view.Render(snapshot, content);
            StringAssert.Contains(matching.speaker + "：" + matching.text, view.FeedbackBodyText.text);
            StringAssert.DoesNotContain(content.teaProfile.feedbackVariants[1].text, view.FeedbackBodyText.text);
            var button = view.FeedbackPanel.transform.Find("ContinueButton").GetComponent<Button>();
            Assert.That(button.GetComponentInChildren<Text>().text, Is.EqualTo("回应丰川祥子 →"));
        }

        [Test]
        public void IncomingGateOverridesOutgoingGateAndExplicitNullClearsIt()
        {
            var day1 = Day1Fixtures.Content();
            var snapshot = Day1Fixtures.CreateCompleteDay().Snapshot;
            var day2 = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
            view.CloseMenu();
            view.SetNextNightGate(day2.gate);
            view.Render(snapshot, day1);
            Assert.That(view.GateButton.gameObject.activeSelf, Is.True);
            Assert.That(view.GateTitleText.text, Is.EqualTo(day2.gate.title));
            var calls = 0;
            view.GateAdvanceRequested += () => calls++;
            view.GateButton.onClick.Invoke();
            Assert.That(calls, Is.EqualTo(1));
            view.SetNextNightGate(null);
            view.Render(snapshot, day2);
            Assert.That(view.GateButton.gameObject.activeSelf, Is.False);
            view.GateButton.onClick.Invoke();
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void IncomingGateAllocatesEnoughWidthForOfficialCopy()
        {
            var day1 = Day1Fixtures.Content();
            var snapshot = Day1Fixtures.CreateCompleteDay().Snapshot;
            var day2 = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));

            view.CloseMenu();
            view.SetNextNightGate(day2.gate);
            view.Render(snapshot, day1);

            Assert.That(view.GateTitleText.rectTransform.rect.width, Is.GreaterThanOrEqualTo(544f));
            Assert.That(view.GateDescriptionText.rectTransform.rect.width, Is.GreaterThanOrEqualTo(544f));
            var gateLabel = view.GateButton.GetComponentInChildren<Text>();
            Assert.That(gateLabel, Is.Not.Null);
            Canvas.ForceUpdateCanvases();
            Assert.That(gateLabel.preferredHeight,
                Is.LessThanOrEqualTo(gateLabel.rectTransform.rect.height),
                "the gate label must wrap inside the formal 544px button");
        }

        [Test]
        public void SerializedViewCanRenderIncomingGateBeforeAwakeAndWiresOnce()
        {
            view.gameObject.SetActive(false);
            var serializedView = Object.Instantiate(view, canvas.transform);
            Assert.That(serializedView.GateButton, Is.Null);
            var day1 = Day1Fixtures.Content();
            var day2 = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
            var snapshot = Day1Fixtures.CreateCompleteDay().Snapshot;
            serializedView.SetNextNightGate(day2.gate);
            serializedView.gameObject.SetActive(true);
            serializedView.CloseMenu();
            serializedView.Render(snapshot, day1);
            serializedView.Render(snapshot, day1);
            Assert.That(serializedView.GateTitleText.text, Is.EqualTo(day2.gate.title));
            Assert.That(serializedView.GateButton.gameObject.activeSelf, Is.True);
            var calls = 0;
            serializedView.GateAdvanceRequested += () => calls++;
            serializedView.GateButton.onClick.Invoke();
            Assert.That(calls, Is.EqualTo(1));
        }

        [TestCase("variants", 0)]
        [TestCase("consent", 1)]
        public void DialogueCueKey_OpeningMatchesVisibleWrittenRow(string flag, int writtenIndex)
        {
            var day2 = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
            var snapshot = new Day1Snapshot { day = 2, phase = Day1Phase.Intro };
            snapshot.flags.Set("day1_preservation", flag);
            view.Render(snapshot, day2);
            StringAssert.Contains(day2.supportingBeatLines[writtenIndex].text, view.DialogueText.text);
            Assert.That(DialogueCueKey(), Is.EqualTo("2.supportingBeat." + writtenIndex));
            snapshot.openingLineIndex = 2;
            view.Render(snapshot, day2);
            StringAssert.Contains(day2.introLines[0].text, view.DialogueText.text);
            Assert.That(DialogueCueKey(), Is.EqualTo("2.intro.0"));
        }

        [TestCase("kept", 0)]
        [TestCase("waiting", 1)]
        public void DialogueCueKey_DepartureRetainsBothWrittenIndices(string flag, int variant)
        {
            var day2 = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
            var snapshot = new Day1Snapshot { day = 2, phase = Day1Phase.Departure, departureLineIndex = 1 };
            snapshot.flags.Set("letter_status", flag);
            view.Render(snapshot, day2);
            StringAssert.Contains(day2.departureVariants[variant].lines[1].text, view.DialogueText.text);
            Assert.That(DialogueCueKey(), Is.EqualTo("2.departureVariant." + variant + ".1"));
            snapshot.departureLineIndex = 2;
            view.Render(snapshot, day2);
            Assert.That(DialogueCueKey(), Is.EqualTo("2.departure.0"));
        }

        [Test]
        public void DialogueCueKey_UnkeyedResponseAndOtherPhasesClearPreviousKey()
        {
            var snapshot = new Day1Snapshot { day = 4, phase = Day1Phase.IdentityReveal,
                postTeaChoiceId = content.conversation.postTeaChoices[0].id, identityRevealLineIndex = 1 };
            view.Render(snapshot, content);
            Assert.That(DialogueCueKey(), Is.EqualTo("4.identityReveal.0"));
            snapshot.identityRevealLineIndex = 0;
            view.Render(snapshot, content);
            Assert.That(DialogueCueKey(), Is.Null);
            StringAssert.Contains(content.conversation.postTeaChoices[0].response, view.DialogueText.text);
            snapshot.phase = Day1Phase.Ready;
            view.Render(snapshot, content);
            Assert.That(DialogueCueKey(), Is.Null);
            view.Render(new Day1Snapshot(), Day1Fixtures.Content());
            Assert.That(DialogueCueKey(), Is.Null, "prologue has no legal cue key");
        }

        private string DialogueCueKey()
        {
            var property = typeof(Day1View).GetProperty("CurrentDialogueLineKey");
            Assert.That(property, Is.Not.Null, "the view must expose the key of its actual displayed line");
            return (string)property.GetValue(view);
        }

        [Test]
        public void FourthNightCompletionShowsSummaryAndHidesNextNight()
        {
            var snapshot = new Day1Snapshot
            { day = 4, phase = Day1Phase.SliceComplete, grade = "A", journalSaved = true, journalText = "记录" };
            for (var day = 1; day <= 3; day++)
                snapshot.completedNights.Add(new Day1CompletedNight
                { day = day, title = "夜" + day, grade = "B", unlockedRecipe = "茶" + day });
            view.SetNextNightGate(content.gate);
            view.Render(snapshot, content);
            StringAssert.Contains("四夜回顾", view.BackroomPromptText.text);
            StringAssert.Contains(content.title, view.BackroomPromptText.text);
            StringAssert.Contains("这一夜的记录到这里。", view.BackroomPromptText.text);
            Assert.That(view.JournalInput.gameObject.activeSelf, Is.False);
            Assert.That(view.GateButton.gameObject.activeSelf, Is.False);
        }
    }
}

