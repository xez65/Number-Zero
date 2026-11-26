using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    internal static class Day1Fixtures
    {
        public const string CanonicalContentPath = "Assets/NeonTeahouse/Data/day1.json";

        /// <summary>
        /// The save schema number the content file declares. The web prototype
        /// keeps the same authority in data/story.js:3 (saveSchemaVersion: 2),
        /// so tests must read it from the content rather than hard-code it.
        /// </summary>
        public static int CanonicalSaveSchemaVersion =>
            Day1ContentLoader.Load(TestFiles.Read(CanonicalContentPath)).saveSchemaVersion;

        public static Day1Content CreateContentWithSaveSchemaVersion(int saveSchemaVersion)
        {
            var root = JObject.Parse(TestFiles.Read(CanonicalContentPath));
            root["saveSchemaVersion"] = saveSchemaVersion;
            return Day1ContentLoader.Load(root.ToString(Formatting.None));
        }

        /// <summary>
        /// The catalogue the canonical tea file ships with, on its own. The plan's
        /// Day1CampaignSnapshotTests builds its own snapshots and calls the three-argument
        /// Day1Flow constructor directly, so it needs the catalogue half of CreateFlow()
        /// without the two-argument construction that CreateFlow owns.
        /// </summary>
        public static TeaCatalog CreateCatalog()
        {
            return TeaCatalog.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/tea.json"));
        }

        public static List<Day1CompletedNight> CompletedNightsBefore(int day)
        {
            var records = new List<Day1CompletedNight>();
            for (var night = Day1Nights.FirstNight; night < day; night++)
            {
                var content = Day1ContentLoader.Load(
                    TestFiles.Read("Assets/NeonTeahouse/Data/day" + night + ".json"),
                    DayContentShape.ForDay(night));
                records.Add(new Day1CompletedNight
                {
                    day = night,
                    title = content.title,
                    grade = "B",
                    unlockedRecipe = content.backroom?.unlockedRecipe
                });
            }

            return records;
        }

        public static Day1Flow CreateFlow()
        {
            var content = Day1ContentLoader.Load(
                TestFiles.Read(CanonicalContentPath));
            var catalog = TeaCatalog.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/tea.json"));
            return new Day1Flow(content, catalog);
        }

        public static Day1Flow CreateReadyFlow()
        {
            var flow = CreateFlow();
            AdvanceOpening(flow);
            return flow;
        }

        public static void AdvanceOpening(Day1Flow flow)
        {
            for (var index = 0; index < 9; index++)
            {
                Assert.That(flow.Dispatch(Day1Command.AdvanceOpening()).Accepted, Is.True);
            }

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
        }

        public static void AdvanceConversationPreview(Day1Flow flow)
        {
            for (var index = 0; index < 3; index++)
            {
                Assert.That(flow.Dispatch(Day1Command.AdvanceConversation()).Accepted, Is.True);
            }

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Conversation));
            Assert.That(flow.Snapshot.ConversationLineIndex, Is.EqualTo(3));
        }

        public static Day1Snapshot CreateFeedbackSnapshot()
        {
            var flow = CreateReadyFlow();
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            AdvanceConversationPreview(flow);
            Assert.That(flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.Brew(
                new TeaSelection("white", "osmanthus", 80, 45))).Accepted, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            return flow.Snapshot;
        }

        /// <summary>
        /// The flow parked in the backroom: graded, feedback read, departure line spent,
        /// journal not yet written. Stage 7's cabinet needs this because one of its two
        /// entries lives in the backroom, and the entry-dependent strings can only be
        /// exercised while the page that hosts the entry is actually on screen.
        /// </summary>
        public static Day1Flow CreateBackroomFlow()
        {
            var flow = CreateReadyFlow();
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            AdvanceConversationPreview(flow);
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
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
            return flow;
        }

        public static Day1Flow CreateCompleteDay()
        {
            var flow = CreateReadyFlow();
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            AdvanceConversationPreview(flow);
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
            return flow;
        }

        /// <summary>
        /// The 白茶 + 蜂蜜 + 80 度 + 60 秒 cup the sequence cases brew with.
        /// The name is a handle, not a claim about the letter: TeaEvaluator returns "A" only
        /// for teaProfile.ideal, which day1.json sets to 白茶 + 桂花 at 70-82 度 and 30-55 秒
        /// (白茶 being the name tea.json gives base "white"), and this
        /// cup's 蜂蜜 is not that addon. So the letter comes from the two tiers day1.json
        /// ships under teaProfile.grading - cRules first, then bRules, with "C" as the
        /// fall-through (TeaEvaluator.cs:65-81). Neither content file ships an aRules tier.
        /// No case here asserts on the letter it lands on. The readings that do consume it:
        /// Day1Cabinet.cs:99 unlocks on any non-empty grade, and Day1StoryRecap.cs:74,
        /// Day1Bootstrap.cs:812 and Day1View.cs's feedback block each read it too.
        /// </summary>
        public static TeaSelection GradeA
        {
            get
            {
                return new TeaSelection("white", "honey", 80, 60);
            }
        }

        public static Day1Content Content()
        {
            return Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
        }

        /// <summary>
        /// Observe, talk out the conversation, and reach Brewing - the road every case that only
        /// cares about the tea takes. Fails loudly rather than brewing from a phase that would
        /// refuse, so a broken helper shows up as itself and not as a confusing Reject.
        /// </summary>
        public static void PlayToBrew(Day1Flow flow, TeaSelection selection)
        {
            WalkToReady(flow);
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            OpenAndResolveConversation(flow, "preserve_variants");
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.Brew(selection)).Accepted, Is.True);
        }

        /// <summary>
        /// Advance a command until it is refused and report how many took. Used by the cases whose
        /// whole subject is a sequence's length, so the loop is written once.
        /// </summary>
        public static int AdvanceUntilRejected(
            Day1Flow flow,
            System.Func<Day1Command> factory)
        {
            var accepted = 0;
            while (flow.Dispatch(factory()).Accepted)
            {
                accepted++;
                Assert.That(accepted, Is.LessThan(64), "the sequence never ended");
            }

            return accepted;
        }

        /// <summary>
        /// Walk the day's opening to its end. The length is the content's, not a literal 9:
        /// DayLineSequences.Opening keys the prologue on day <= 1, so a snapshot handed in on a
        /// second or third night has a shorter opening and a fixed loop would be wrong on the
        /// very cases that ask for that night.
        /// </summary>
        public static void WalkToReady(Day1Flow flow)
        {
            AdvanceUntilRejected(flow, Day1Command.AdvanceOpening);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
        }

        /// <summary>
        /// Talk the conversation out: back to Ready from the observation, through every preview
        /// line, then the choice. The same road CreateFeedbackSnapshot and CreateBackroomFlow
        /// already walk, with each guard asserted rather than skipped.
        /// </summary>
        public static void OpenAndResolveConversation(Day1Flow flow, string choiceId)
        {
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            AdvanceConversationPreview(flow);
            Assert.That(flow.Dispatch(Day1Command.Choose(choiceId)).Accepted, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
        }

        /// <summary>
        /// The road up to the choice and no further, for the cases whose whole subject is what
        /// Choose writes: they have to dispatch it themselves, so this stops with the preview
        /// spent, the conversation open and nothing resolved yet.
        /// </summary>
        public static void PlayToConversation(Day1Flow flow)
        {
            WalkToReady(flow);
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            AdvanceConversationPreview(flow);
            Assert.That(flow.Snapshot.ConversationResolved, Is.False);
        }
    }
}
