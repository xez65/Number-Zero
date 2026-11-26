using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class LaterNightFlowTests
    {
        private static Day1Content Content(int day)
        {
            return Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
        }

        private static Day1Flow Brewing(Day1Content content, int day)
        {
            return new Day1Flow(content, Day1Fixtures.CreateCatalog(), new Day1Snapshot
            {
                schema = content.saveSchemaVersion, day = day, phase = Day1Phase.Brewing,
                observed = true, conversationResolved = true,
                completedNights = Day1Fixtures.CompletedNightsBefore(day)
            });
        }

        private static Day1Flow Feedback(Day1Content content, int day)
        {
            var flow = Brewing(content, day);
            var ideal = content.teaProfile.ideal;
            Assert.That(flow.Dispatch(Day1Command.Brew(new TeaSelection(
                ideal.@base, ideal.addon, ideal.temperature[0], ideal.steep[0]))).Accepted, Is.True);
            return flow;
        }

        [Test]
        public void LaterNightConversationChoicePreservesTheDayOnePreservationAlias()
        {
            var content = Content(2);
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), new Day1Snapshot
            {
                schema = content.saveSchemaVersion,
                day = 2,
                phase = Day1Phase.Ready,
                flags = new ChoiceFlagState { day1_preservation = "variants" },
                completedNights = new System.Collections.Generic.List<Day1CompletedNight>
                {
                    new Day1CompletedNight { day = 1 }
                }
            });

            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            for (var index = 0; index < content.conversation.previewLines.Length; index++)
            {
                Assert.That(flow.Dispatch(Day1Command.AdvanceConversation()).Accepted, Is.True);
            }

            Assert.That(
                flow.Dispatch(Day1Command.Choose(content.conversation.choices[0].id)).Accepted,
                Is.True);
            Assert.That(flow.Snapshot.Flags.Get("day1_preservation"), Is.EqualTo("variants"));
            Assert.That(flow.Snapshot.PreservationFlag, Is.EqualTo("variants"));
        }

        [Test]
        public void NewPhasesAppendWithoutRenumberingOldSaves()
        {
            Assert.That((int)Day1Phase.SliceComplete, Is.EqualTo(9));
            Assert.That((int)Day1Phase.PostTeaChoice, Is.EqualTo(10));
            Assert.That((int)Day1Phase.IdentityReveal, Is.EqualTo(11));
        }

        [Test]
        public void PostTeaRejectsWrongPhaseUnknownChoiceAndDoubleApplyWithoutGains()
        {
            var content = Content(4);
            var flow = Feedback(content, 4);
            var choice = content.conversation.postTeaChoices[0];
            var before = JsonUtility.ToJson(flow.Snapshot);
            Assert.That(flow.Dispatch(Day1Command.ChoosePostTea(choice.id)).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
            Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.PostTeaChoice));
            before = JsonUtility.ToJson(flow.Snapshot);
            Assert.That(flow.Dispatch(Day1Command.ChoosePostTea("missing")).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
            var understanding = flow.Snapshot.Understanding;
            var facts = flow.Snapshot.facts.ToArray();
            choice.understandingGain = 100;
            choice.facts = new[] { "must_not_apply" };
            Assert.That(flow.Dispatch(Day1Command.ChoosePostTea(choice.id)).Accepted, Is.True);
            Assert.That(flow.Snapshot.Understanding, Is.EqualTo(understanding));
            Assert.That(flow.Snapshot.facts, Is.EqualTo(facts));
            Assert.That(flow.Snapshot.PostTeaChoiceId, Is.EqualTo(choice.id));
            Assert.That(flow.Snapshot.Flags.Get("sakiko_stance"), Is.EqualTo(choice.flags.sakiko_stance));
            before = JsonUtility.ToJson(flow.Snapshot);
            Assert.That(flow.Dispatch(Day1Command.ChoosePostTea(content.conversation.postTeaChoices[1].id)).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void IdentityIncludesSelectedResponseThenThreeSourceLinesAndRestoresMidSequence(int choiceIndex)
        {
            var content = Content(4);
            var flow = Feedback(content, 4);
            flow.Dispatch(Day1Command.ContinueFeedback());
            var choice = content.conversation.postTeaChoices[choiceIndex];
            flow.Dispatch(Day1Command.ChoosePostTea(choice.id));
            var lines = DayLineSequences.IdentityReveal(content, flow.Snapshot.Flags, choice.id);
            Assert.That(lines.Count, Is.EqualTo(4));
            Assert.That(lines[0].speaker, Is.EqualTo("回应"));
            Assert.That(lines[0].text, Is.EqualTo(choice.response));
            Assert.That(lines.Skip(1).Select(line => line.text),
                Is.EqualTo(content.identityRevealLines.Select(line => line.text)));
            for (var cursor = 0; cursor < 4; cursor++)
            {
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.IdentityReveal));
                Assert.That(flow.Snapshot.IdentityRevealLineIndex, Is.EqualTo(cursor));
                var json = JsonUtility.ToJson(flow.Snapshot);
                flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(json));
                Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(json));
                Assert.That(flow.Dispatch(Day1Command.AdvanceIdentityReveal()).Accepted, Is.True);
            }
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Departure));
            Assert.That(flow.Snapshot.DepartureLineIndex, Is.Zero);
            Assert.That(flow.Dispatch(Day1Command.AdvanceIdentityReveal()).Accepted, Is.False);
        }

        [TestCase("day")]
        [TestCase("brew")]
        [TestCase("observed")]
        [TestCase("conversation")]
        [TestCase("grade")]
        [TestCase("id")]
        [TestCase("flags")]
        [TestCase("negative")]
        [TestCase("past-end")]
        public void RestoreRejectsInvalidIdentityState(string defect)
        {
            var content = Content(4);
            var flow = Feedback(content, 4);
            flow.Dispatch(Day1Command.ContinueFeedback());
            flow.Dispatch(Day1Command.ChoosePostTea(content.conversation.postTeaChoices[0].id));
            var snapshot = flow.Snapshot;
            switch (defect)
            {
                case "day": snapshot.day = 3; break;
                case "brew": snapshot.brewed = false; break;
                case "observed": snapshot.observed = false; break;
                case "conversation": snapshot.conversationResolved = false; break;
                case "grade": snapshot.grade = null; break;
                case "id": snapshot.postTeaChoiceId = "missing"; break;
                case "flags": snapshot.flags.sakiko_stance = "wrong"; break;
                case "negative": snapshot.identityRevealLineIndex = -1; break;
                case "past-end": snapshot.identityRevealLineIndex = 4; break;
            }
            Assert.Throws<ContentValidationException>(() =>
                new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot));
        }

        [Test]
        public void RestoreChoiceRequiresUnchosenDayFourAndCannotSkipReveal()
        {
            var content = Content(4);
            var flow = Feedback(content, 4);
            flow.Dispatch(Day1Command.ContinueFeedback());
            var snapshot = flow.Snapshot;
            Assert.DoesNotThrow(() => new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot));
            snapshot.flags.sakiko_stance = content.conversation.postTeaChoices[0].flags.sakiko_stance;
            Assert.Throws<ContentValidationException>(() => new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot));
            snapshot = flow.Snapshot;
            snapshot.phase = Day1Phase.Departure;
            Assert.Throws<ContentValidationException>(() => new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot));
        }

        [Test]
        public void RestoreRejectsFeedbackWithPostTeaStanceButNoChoice()
        {
            var content = Content(4);
            var snapshot = Feedback(content, 4).Snapshot;
            snapshot.flags.sakiko_stance = content.conversation.postTeaChoices[0].flags.sakiko_stance;

            Assert.Throws<ContentValidationException>(() =>
                new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void RestoreRejectsDepartureCursorAtOrBeyondEnd(int extra)
        {
            var content = Content(4);
            var flow = Feedback(content, 4);
            flow.Dispatch(Day1Command.ContinueFeedback());
            flow.Dispatch(Day1Command.ChoosePostTea(content.conversation.postTeaChoices[0].id));
            Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceIdentityReveal);
            var snapshot = flow.Snapshot;
            snapshot.departureLineIndex = DayLineSequences.DepartureCount(content, snapshot.Flags) + extra;

            Assert.Throws<ContentValidationException>(() =>
                new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot));
        }

        [Test]
        public void EveryDepartureBeatAndCompletedDayRestoreWithoutBlockingAdvance()
        {
            var content = Content(4);
            var flow = Feedback(content, 4);
            flow.Dispatch(Day1Command.ContinueFeedback());
            flow.Dispatch(Day1Command.ChoosePostTea(content.conversation.postTeaChoices[0].id));
            Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceIdentityReveal);
            var count = DayLineSequences.DepartureCount(content, flow.Snapshot.Flags);
            for (var cursor = 0; cursor < count; cursor++)
            {
                flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), flow.Snapshot);
                Assert.That(flow.Snapshot.DepartureLineIndex, Is.EqualTo(cursor));
                Assert.That(flow.Dispatch(Day1Command.AdvanceDeparture()).Accepted, Is.True);
            }

            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), flow.Snapshot);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));
            Assert.That(flow.Dispatch(Day1Command.OpenBackroom()).Accepted, Is.True);
        }

        [TestCase("A", "aged_peel", 85, 80)]
        [TestCase("B", "aged_peel", 70, 30)]
        [TestCase("C", "honey", 80, 45)]
        public void OnlyDayThreeAFeedbackSetsResolvedAndCannotApplyTwice(string grade, string addon, int temperature, int steep)
        {
            var content = Content(3);
            var flow = Brewing(content, 3);
            var command = Day1Command.Brew(new TeaSelection("white", addon, temperature, steep));
            Assert.That(flow.Dispatch(command).Accepted, Is.True);
            Assert.That(flow.Snapshot.Grade, Is.EqualTo(grade));
            Assert.That(flow.Snapshot.Flags.Get("tomori_resolved"), Is.EqualTo(grade == "A" ? "true" : null));
            var json = JsonUtility.ToJson(flow.Snapshot);
            Assert.That(flow.Dispatch(command).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(json));
            var restored = new Day1Flow(content, Day1Fixtures.CreateCatalog(), flow.Snapshot);
            Assert.That(JsonUtility.ToJson(restored.Snapshot), Is.EqualTo(json));
        }

        [TestCase(0, "kept")]
        [TestCase(1, "waiting")]
        public void DayFourDepartureCombinesLetterStanceAndOrdinaryBeats(int choiceIndex, string letter)
        {
            var content = Content(4);
            var flow = Feedback(content, 4);
            var snapshot = flow.Snapshot;
            snapshot.flags.letter_status = letter;
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot);
            flow.Dispatch(Day1Command.ContinueFeedback());
            flow.Dispatch(Day1Command.ChoosePostTea(content.conversation.postTeaChoices[choiceIndex].id));
            Assert.That(Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceIdentityReveal), Is.EqualTo(4));
            var lines = DayLineSequences.Departure(content, flow.Snapshot.Flags);
            Assert.That(lines.Count, Is.EqualTo(5));
            Assert.That(lines.Skip(3).Select(line => line.text), Is.EqualTo(content.departureLines.Select(line => line.text)));
            Assert.That(Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceDeparture), Is.EqualTo(5));
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));
        }

        [Test]
        public void FourNightSummaryUsesCurrentFourthNightWithoutCommittingOrOpeningDayFive()
        {
            var content = Content(4);
            var flow = Feedback(content, 4);
            flow.Dispatch(Day1Command.ContinueFeedback());
            flow.Dispatch(Day1Command.ChoosePostTea(content.conversation.postTeaChoices[0].id));
            Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceIdentityReveal);
            Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceDeparture);
            flow.Dispatch(Day1Command.OpenBackroom());
            flow.Dispatch(Day1Command.SaveJournal("第四夜记录"));
            var snapshot = flow.Snapshot;
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot);
            var before = JsonUtility.ToJson(flow.Snapshot);
            var summary = Day1StoryRecap.FourNightSummary(content, flow.Snapshot);
            for (var day = 1; day <= 4; day++)
            {
                StringAssert.Contains(Content(day).title, summary);
                StringAssert.Contains(Content(day).backroom.unlockedRecipe, summary);
            }
            StringAssert.Contains("评级 A", summary);
            StringAssert.Contains("评级 B", summary);
            StringAssert.Contains(flow.Snapshot.Flags.sakiko_stance, summary);
            StringAssert.Contains("这一夜的记录到这里。", summary);
            Assert.That(flow.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
            Assert.That(flow.Snapshot.CompletedNights.Count, Is.EqualTo(3));
            Assert.That(Day1StoryRecap.Rows(Day1Fixtures.Content(), Day1Fixtures.CreateFeedbackSnapshot()).Count, Is.EqualTo(1));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void EarlierNightsContinueDirectlyToDeparture(int day)
        {
            var content = Content(day);
            var flow = Feedback(content, day);
            Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Departure));
            Assert.That(flow.Dispatch(Day1Command.ChoosePostTea("missing")).Accepted, Is.False);
            Assert.That(Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceDeparture),
                Is.EqualTo(DayLineSequences.DepartureCount(content, flow.Snapshot.Flags)));
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));
        }

        [Test]
        public void NightAdvanceResetsPostTeaFieldsAndDayOneHasNoInventedBeats()
        {
            var content = Content(1);
            Assert.That(content.supportingBeatLines == null || content.supportingBeatLines.Length == 0, Is.True);
            var flow = Day1Fixtures.CreateCompleteDay();
            Assert.That(flow.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted, Is.True);
            Assert.That(flow.Snapshot.PostTeaChoiceId, Is.Null.Or.Empty);
            Assert.That(flow.Snapshot.IdentityRevealLineIndex, Is.Zero);
        }
    }
}
