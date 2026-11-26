using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// spec 3.1's worked example for "参数化不是改名": the opening's length stops being the
    /// literal 9 and becomes prologue + surviving beats + introLines, which for Day 1's shipped
    /// content is still 9 (4+0+5) and therefore plays exactly as it does today - and which is
    /// 14 the moment Stage 13 adds day1.json's five beats, with no further code change.
    /// </summary>
    public sealed class Day1FlowSequencesTests
    {
        private static Day1Content DayOneWithBeats(int beatCount, int gatedIndex)
        {
            var content = Day1Fixtures.Content();
            var beats = new ConditionalDialogueLine[beatCount];
            for (var index = 0; index < beatCount; index++)
            {
                beats[index] = new ConditionalDialogueLine
                {
                    speaker = "旁白",
                    text = "beat" + index
                };

                if (index == gatedIndex)
                {
                    beats[index].whenFlag = "day1_preservation";
                    beats[index].whenEquals = "variants";
                }
            }

            content.supportingBeatLines = beats;
            return content;
        }

        [Test]
        public void DayOne_SetsOffToReadyOnTheNinthAdvance()
        {
            var flow = Day1Fixtures.CreateFlow();

            for (var index = 0; index < 8; index++)
            {
                Assert.That(
                    flow.Dispatch(Day1Command.AdvanceOpening()).Accepted,
                    Is.True,
                    "advance " + index);
                Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));
            }

            Assert.That(
                flow.Dispatch(Day1Command.AdvanceOpening()).Accepted,
                Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            Assert.That(
                flow.Dispatch(Day1Command.AdvanceOpening()).Accepted,
                Is.False,
                "a tenth advance would mean the count drifted away from the content");
        }

        [Test]
        public void FiveMoreBeats_MakeTheOpeningFourteenStepsWithoutAnyOtherChange()
        {
            var flow = new Day1Flow(
                DayOneWithBeats(5, -1),
                Day1Fixtures.CreateCatalog());

            Assert.That(
                Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceOpening),
                Is.EqualTo(14));
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
        }

        [Test]
        public void AGatedBeat_ExtendsTheOpeningOnlyAfterTheChoiceThatSetsIt()
        {
            // The tenth step exists only in a save where day1_preservation says variants, which is
            // the flag's whole purpose (story.js:236-241). It is set at ChooseConversation, i.e.
            // long after the opening has been walked, so the same content gives a nine-step opening
            // on the first visit - and the difference becomes visible on the next night's opening.
            var content = DayOneWithBeats(1, 0);
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());

            Assert.That(DayLineSequences.OpeningCount(
                content, flow.Snapshot.Flags, flow.Snapshot.Day),
                Is.EqualTo(9));

            Day1Fixtures.PlayToConversation(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);

            Assert.That(
                flow.Snapshot.Flags.Get("day1_preservation"),
                Is.EqualTo("variants"));
            Assert.That(DayLineSequences.OpeningCount(
                content, flow.Snapshot.Flags, flow.Snapshot.Day),
                Is.EqualTo(10));
        }

        [Test]
        public void SendOff_GrowsWithTheVariantsTheFlagsLetThrough()
        {
            var content = Day1Fixtures.Content();
            content.departureVariants = new[]
            {
                new DepartureVariant
                {
                    whenFlag = "letter_status",
                    whenEquals = "kept",
                    lines = new[]
                    {
                        new DialogueLine { speaker = "绘里", text = "v1" },
                        new DialogueLine { speaker = "绘里", text = "v2" }
                    }
                }
            };
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
            Day1Fixtures.PlayToBrew(flow, Day1Fixtures.GradeA);
            Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted,
                Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Departure));

            // Two literal send-off lines, no variant matches yet.
            Assert.That(Day1Fixtures.AdvanceUntilRejected(flow, Day1Command.AdvanceDeparture),
                Is.EqualTo(2),
                "the count moved before the flag did");

            var snapshot = flow.Snapshot;
            snapshot.Flags.Set("letter_status", "kept");

            Assert.That(
                DayLineSequences.DepartureCount(content, snapshot.Flags),
                Is.EqualTo(4));
        }

        [Test]
        public void Choose_WritesEveryFlagTheContentDeclaredAndKeepsTheAliasInStep()
        {
            var content = Day1Fixtures.Content();
            foreach (var choice in content.conversation.choices)
            {
                if (choice.id == "preserve_variants")
                {
                    choice.flags = new ChoiceFlags
                    {
                        day1_preservation = "variants",
                        sakiko_stance = "listening"
                    };
                }
            }
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
            Day1Fixtures.PlayToConversation(flow);

            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);

            Assert.That(flow.Snapshot.PreservationFlag, Is.EqualTo("variants"));
            Assert.That(flow.Snapshot.Flags.Get("day1_preservation"), Is.EqualTo("variants"));
            Assert.That(flow.Snapshot.Flags.Get("sakiko_stance"), Is.EqualTo("listening"));
        }

        [Test]
        public void TodayRecord_QuotesTheNightTheSnapshotIsOn()
        {
            // main_extended.js:990 writes `第 ${state.day} 日自行调配…`, so the description and the
            // record's own day field both follow state.day and not a constant.
            var content = Day1Fixtures.Content();
            var snapshot = new Day1Snapshot
            {
                schema = Day1Fixtures.CanonicalSaveSchemaVersion
            };
            snapshot.day = 3;
            snapshot.completedNights = Day1Fixtures.CompletedNightsBefore(snapshot.day);

            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot);
            Day1Fixtures.PlayToBrew(flow, Day1Fixtures.GradeA);

            Assert.That(flow.Snapshot.TodayRecipe.Day, Is.EqualTo(3));
            StringAssert.Contains("第 3 日", flow.Snapshot.TodayRecipe.Description);
        }

        [Test]
        public void TodayRecord_OnTheFirstNight_QuotesDayOne()
        {
            var flow = Day1Fixtures.CreateFlow();
            Day1Fixtures.PlayToBrew(flow, Day1Fixtures.GradeA);

            Assert.That(flow.Snapshot.TodayRecipe.Day, Is.EqualTo(1));
            StringAssert.Contains("第 1 日", flow.Snapshot.TodayRecipe.Description);
        }

        [Test]
        public void Cabinet_MarksTodaysRecordByTheSnapshotNight()
        {
            var content = Day1Fixtures.Content();
            var snapshot = new Day1Snapshot
            {
                schema = Day1Fixtures.CanonicalSaveSchemaVersion
            };
            snapshot.day = 2;
            snapshot.completedNights = Day1Fixtures.CompletedNightsBefore(snapshot.day);
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot);
            Day1Fixtures.PlayToBrew(flow, Day1Fixtures.GradeA);

            var cards = Day1Cabinet.Cards(
                content,
                Day1Fixtures.CreateCatalog(),
                flow.Snapshot,
                Day1CabinetEntry.Backroom);

            Assert.That(cards[0].IsToday, Is.True,
                "a third-night record read as someone else's");
        }

        [Test]
        public void Recap_RowsCarryTheSnapshotNight()
        {
            var flow = Day1Fixtures.CreateFlow();
            Day1Fixtures.PlayToBrew(flow, Day1Fixtures.GradeA);

            var rows = Day1StoryRecap.Rows(
                Day1Fixtures.Content(),
                flow.Snapshot);

            Assert.That(rows[0].Day, Is.EqualTo(1));
        }

        [Test]
        public void Restore_WhenTheTwoDoorsDisagreeTheContainerWins()
        {
            // Day1Flow.cs documents the choice in a comment and nothing else: its backfill runs
            // key by key, only when day1_preservation is unset in the container, so a save that
            // carries both doors keeps the container's value and leaves the alias as the file
            // wrote it. The container is the door the derived counts read, which is what makes
            // the disagreement observable.
            var content = DayOneWithBeats(1, 0);
            var snapshot = new Day1Snapshot
            {
                schema = Day1Fixtures.CanonicalSaveSchemaVersion
            };
            snapshot.preservationFlag = "letters";
            snapshot.Flags.Set("day1_preservation", "variants");

            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot);

            Assert.That(flow.Snapshot.PreservationFlag, Is.EqualTo("letters"));
            Assert.That(flow.Snapshot.Flags.Get("day1_preservation"), Is.EqualTo("variants"));
            Assert.That(DayLineSequences.OpeningCount(
                content, flow.Snapshot.Flags, flow.Snapshot.Day),
                Is.EqualTo(10));
        }
    }
}
