// Matrix row E4, the mapping half - Stage 9.
//
// Day1ExpressionCue is the single place that decides which expression the character wears when
// the day is in a given phase. It is deliberately pure (no Unity object, no library, no clock) so
// the decision can be read as a table, and so the PlayMode suite (Day1ExpressionPlayModeTests)
// can stay about playback instead.
//
// Why this needs its own test at all: SetExpression reaching the screen is not the same claim as
// SetExpression being requested. The flow reaches for the cue after every accepted command
// (Day1Bootstrap.cs:422-423) and again after a new-day reset (:585-586), and it is the edge-skip in
// RefreshPresenterExpression that turns those attempts into one request per change of the mapped
// value. So a mapping that hands back Neutral everywhere would still produce a green PlayMode run
// if a case called SetExpression(Concerned) by hand - which three of the four do (Concerned's
// accent case, the Concerned-vs-Relieved case and the Neutral case; only ConversationPhase_...
// leaves the request to the flow). Only a table test can catch the driver asking for the wrong
// face, and the driver is the
// part that makes row E4 a game feature rather than a presenter capability.
//
// The table is this build's own design choice, stated plainly: the browser demo has no expression
// concept at all - the matrix's Web column for E4 reads 「无表情概念」 - so nothing here can be
// judged as parity, and the Unity side of that row was 缺失 until this batch. What the
// rows below pin is the intent recorded in 论文 7.31 - the guest is composed while the shop is
// doing ordinary work, guarded while being asked, pleased when the tea lands well, and warm on
// the way out.
using System;
using System.Collections.Generic;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class Day1ExpressionCueTests
    {
        [TestCase(Day1Phase.Intro)]
        [TestCase(Day1Phase.Ready)]
        [TestCase(Day1Phase.Observation)]
        [TestCase(Day1Phase.Brewing)]
        public void BeforeTheAsking_TheMotionAloneCarriesThePicture(Day1Phase phase)
        {
            Assert.That(
                Day1ExpressionCue.ForPhase(phase, null),
                Is.EqualTo(CharacterExpression.Neutral),
                "the phases before the conversation are meant to wear no expression layer: " +
                "the gestures (idle / look / brew) are the acting there.");
        }

        [Test]
        public void Conversation_TheGuestIsGuarded()
        {
            Assert.That(
                Day1ExpressionCue.ForPhase(Day1Phase.Conversation, null),
                Is.EqualTo(CharacterExpression.Concerned),
                "the same phase that plays the listen gesture is the one where the guest is " +
                "being asked, so the face has to disagree with the body a little.");
        }

        [TestCase("A")]
        [TestCase("B")]
        public void Feedback_AGoodCup_LandsAsRelief(string grade)
        {
            Assert.That(
                Day1ExpressionCue.ForPhase(Day1Phase.Feedback, grade),
                Is.EqualTo(CharacterExpression.Relieved),
                "grade " + grade + " is the tea working, and the reading of the baked " +
                "expression set is that the closed smile carries that and the tense brow does " +
                "not.");
        }

        [TestCase("C")]
        [TestCase("")]
        [TestCase(null)]
        public void Feedback_AMissedCup_StaysConcerned(string grade)
        {
            Assert.That(
                Day1ExpressionCue.ForPhase(Day1Phase.Feedback, grade),
                Is.EqualTo(CharacterExpression.Concerned),
                "a grade the tea did not earn - or no grade at all, which is what a snapshot " +
                "before the pour says - must not read as satisfaction.");
        }

        [TestCase(Day1Phase.Departure)]
        [TestCase(Day1Phase.DayComplete)]
        [TestCase(Day1Phase.Backroom)]
        [TestCase(Day1Phase.SliceComplete)]
        public void AfterTheDoor_OurGuestLeavesWarm(Day1Phase phase)
        {
            Assert.That(
                Day1ExpressionCue.ForPhase(phase, "C"),
                Is.EqualTo(CharacterExpression.Relieved),
                "the closing phases do not re-litigate the grade: 7.31 records the choice that " +
                "the day ends on the warm face even after a missed cup, which is also the only " +
                "place this build departs from a literal reading of the grade.");
        }

        [Test]
        public void EveryPhaseHasARow_NoPhaseCanFallThroughUnlisted()
        {
            var seen = new List<string>();
            foreach (Day1Phase phase in Enum.GetValues(typeof(Day1Phase)))
            {
                var expression = Day1ExpressionCue.ForPhase(phase, "A");
                Assert.That(
                    Enum.IsDefined(typeof(CharacterExpression), expression),
                    Is.True,
                    phase + " mapped to " + expression + ", which is not a CharacterExpression.");
                seen.Add(phase + "=" + expression);
            }

            // The list exists so a report can show the whole table at a glance rather than
            // asserting 10 separate expectations that all read the same way.
            Assert.That(
                seen,
                Is.EquivalentTo(new[]
                {
                    "Intro=Neutral",
                    "Ready=Neutral",
                    "Observation=Neutral",
                    "Conversation=Concerned",
                    "Brewing=Neutral",
                    "Feedback=Relieved",
                    "Departure=Relieved",
                    "DayComplete=Relieved",
                    "Backroom=Relieved",
                    "SliceComplete=Relieved",
                    "PostTeaChoice=Neutral",
                    "IdentityReveal=Neutral",
                    "Narrative=Neutral",
                    "FinalChoice=Neutral",
                    "CampaignComplete=Neutral"
                }),
                "the mapping table changed: " + string.Join(" | ", seen));
        }
    }
}
