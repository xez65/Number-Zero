using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The four campaign members the multi-day base hangs off the snapshot, and the compatibility
    /// promise that comes with them: they are appended at the tail in a fixed order, so a save from
    /// the previous build is exactly these bytes with the campaign tail cut off. That cut is how
    /// every case below replays an old file, the same trick Day1SettingsTests and
    /// Day1RecipeRecordTests already use for settings and todayRecipe.
    /// </summary>
    public sealed class Day1CampaignSnapshotTests
    {
        /// <summary>
        /// The campaign tail's first key. Cutting here reproduces the last byte the pre-multi-day
        /// build ever wrote.
        /// </summary>
        private const string CampaignTailMarker = ",\"campaignSchema\"";

        private static string CutAtCampaignTail(string json)
        {
            var index = json.IndexOf(CampaignTailMarker, System.StringComparison.Ordinal);
            Assert.That(index, Is.GreaterThan(0), "snapshot JSON lost the campaign tail marker: " + json);
            return json.Substring(0, index) + "}";
        }

        [Test]
        public void CampaignMembers_AreAppendedAfterTodayRecipeInThisOrder()
        {
            var json = JsonUtility.ToJson(new Day1Snapshot());

            var schemaIndex = json.IndexOf(CampaignTailMarker, System.StringComparison.Ordinal);
            var dayIndex = json.IndexOf(",\"day\"", schemaIndex, System.StringComparison.Ordinal);
            var flagsIndex = json.IndexOf(",\"flags\"", System.StringComparison.Ordinal);
            var nightsIndex = json.IndexOf(",\"completedNights\"", System.StringComparison.Ordinal);

            Assert.That(schemaIndex, Is.GreaterThan(json.IndexOf(",\"todayRecipe\"", System.StringComparison.Ordinal)));
            Assert.That(dayIndex, Is.GreaterThan(schemaIndex));
            Assert.That(flagsIndex, Is.GreaterThan(dayIndex));
            Assert.That(nightsIndex, Is.GreaterThan(flagsIndex));
        }

        [Test]
        public void FreshSnapshot_IsTheFirstNightWithNoFlagsAndNoHistory()
        {
            var snapshot = new Day1Snapshot();

            Assert.That(snapshot.CampaignSchema, Is.EqualTo(0));
            Assert.That(snapshot.Day, Is.EqualTo(1));
            Assert.That(snapshot.Flags, Is.Not.Null);
            Assert.That(snapshot.Flags.Get("day1_preservation"), Is.Null);
            Assert.That(snapshot.CompletedNights.Count, Is.EqualTo(0));
        }

        [Test]
        public void FlagsAndNights_SurviveTheJsonRoundTrip()
        {
            var snapshot = new Day1Snapshot();
            snapshot.day = 3;
            snapshot.campaignSchema = 1;
            snapshot.Flags.Set("day1_preservation", "variants");
            snapshot.Flags.Set("tomori_resolved", "true");
            snapshot.completedNights.Add(new Day1CompletedNight
            {
                day = 1,
                title = "长安夜话·第一夜",
                grade = "A",
                journalText = "灯下说完的那句",
                unlockedRecipe = "jasmine_white"
            });

            var restored = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(snapshot));

            Assert.That(restored.Day, Is.EqualTo(3));
            Assert.That(restored.CampaignSchema, Is.EqualTo(1));
            Assert.That(restored.Flags.Get("day1_preservation"), Is.EqualTo("variants"));
            Assert.That(restored.Flags.Get("tomori_resolved"), Is.EqualTo("true"));
            Assert.That(string.IsNullOrEmpty(restored.Flags.Get("letter_status")), Is.True);
            Assert.That(restored.CompletedNights.Count, Is.EqualTo(1));
            Assert.That(restored.CompletedNights[0].Grade, Is.EqualTo("A"));
            Assert.That(restored.CompletedNights[0].UnlockedRecipe, Is.EqualTo("jasmine_white"));
        }

        [Test]
        public void Clone_IsDeepEnoughThatTwoSnapshotsCannotWriteTheSameFlags()
        {
            var original = new Day1Snapshot();
            original.Flags.Set("letter_status", "waiting");
            original.completedNights.Add(new Day1CompletedNight { day = 1, grade = "B" });

            var copy = original.Clone();
            copy.Flags.Set("letter_status", "kept");
            copy.day = 2;
            copy.CompletedNights[0].grade = "A";
            copy.completedNights.Add(new Day1CompletedNight { day = 2 });

            Assert.That(original.Flags.Get("letter_status"), Is.EqualTo("waiting"));
            Assert.That(original.Day, Is.EqualTo(1));
            Assert.That(original.CompletedNights.Count, Is.EqualTo(1));
            Assert.That(original.CompletedNights[0].Grade, Is.EqualTo("B"));
        }

        [Test]
        public void PreCampaignBytes_RestoreAsTheFirstNight()
        {
            var legacy = CutAtCampaignTail(JsonUtility.ToJson(new Day1Snapshot()));

            var restored = JsonUtility.FromJson<Day1Snapshot>(legacy);

            Assert.That(restored.CampaignSchema, Is.EqualTo(0));
            Assert.That(Day1Nights.Of(restored), Is.EqualTo(1));
            Assert.That(Day1Nights.IsFirstNight(restored), Is.True);
            Assert.That(restored.CompletedNights, Is.Not.Null);
        }

        [Test]
        public void NightsOf_ReadsZeroAndNegativeAsTheFirstNight()
        {
            Assert.That(Day1Nights.Of(null), Is.EqualTo(1));
            Assert.That(Day1Nights.Of(new Day1Snapshot { day = 0 }), Is.EqualTo(1));
            Assert.That(Day1Nights.Of(new Day1Snapshot { day = -4 }), Is.EqualTo(1));
            Assert.That(Day1Nights.Of(new Day1Snapshot { day = 4 }), Is.EqualTo(4));
        }

        [Test]
        public void NightsOf_KeepsANightBeyondTheFourInsteadOfClampingIt()
        {
            // Deliberate: clamping would hide a write bug in CommitDayAndAdvance, and the fourth
            // night's exit is a review card, not a fifth loop (spec 3.4). Nothing in this batch
            // can reach five, so this records which way the helper leans.
            Assert.That(Day1Nights.Of(new Day1Snapshot { day = 5 }), Is.EqualTo(5));
        }

        [Test]
        public void Flow_RejectsAWriteThatSkipsTheNightCounter()
        {
            // Counter rule, not a phase rule: a save that remembers one finished night while day is
            // still 1 claims more finished nights than nights were played, and restoring it has to
            // be refused rather than handed to the recap card. The flow is the only writer of the
            // campaign tail (任务 10), so no played route can produce this - it comes from a file.
            var content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            var snapshot = new Day1Snapshot { phase = Day1Phase.Intro, schema = Day1Fixtures.CanonicalSaveSchemaVersion };
            snapshot.completedNights.Add(new Day1CompletedNight { day = 1, grade = "A" });

            Assert.That(
                () => new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot),
                Throws.TypeOf<ContentValidationException>());
        }

        [Test]
        public void Flow_RejectsANullCompletedNightRecord()
        {
            var snapshot = FourthNightSnapshotWithHistory();
            snapshot.completedNights[1] = null;

            Assert.That(
                () => RestoreCampaignSnapshot(snapshot),
                Throws.TypeOf<ContentValidationException>());
        }

        [Test]
        public void Flow_RejectsCompletedNightHistoryOutOfOrder()
        {
            var snapshot = FourthNightSnapshotWithHistory();
            snapshot.completedNights[1].day = 3;
            snapshot.completedNights[2].day = 2;

            Assert.That(
                () => RestoreCampaignSnapshot(snapshot),
                Throws.TypeOf<ContentValidationException>());
        }

        [Test]
        public void Flow_RejectsDuplicateCompletedNightDayNumber()
        {
            var snapshot = FourthNightSnapshotWithHistory();
            snapshot.completedNights[1].day = 1;

            Assert.That(
                () => RestoreCampaignSnapshot(snapshot),
                Throws.TypeOf<ContentValidationException>());
        }

        private static Day1Snapshot FourthNightSnapshotWithHistory()
        {
            var snapshot = new Day1Snapshot
            {
                phase = Day1Phase.Intro,
                day = 4,
                schema = Day1Fixtures.CanonicalSaveSchemaVersion
            };
            snapshot.completedNights.Add(new Day1CompletedNight { day = 1, grade = "A" });
            snapshot.completedNights.Add(new Day1CompletedNight { day = 2, grade = "B" });
            snapshot.completedNights.Add(new Day1CompletedNight { day = 3, grade = "A" });
            return snapshot;
        }

        private static Day1Flow RestoreCampaignSnapshot(Day1Snapshot snapshot)
        {
            var content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            return new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot);
        }

        [Test]
        public void Flow_RestoresACampaignSnapshotWithoutComplaint()
        {
            var content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            var snapshot = new Day1Snapshot { phase = Day1Phase.Intro, day = 2, schema = Day1Fixtures.CanonicalSaveSchemaVersion };
            snapshot.Flags.Set("day1_preservation", "consent");
            snapshot.completedNights.Add(new Day1CompletedNight { day = 1, grade = "A" });

            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot);

            Assert.That(flow.Snapshot.Day, Is.EqualTo(2));
            Assert.That(flow.Snapshot.Flags.Get("day1_preservation"), Is.EqualTo("consent"));
            Assert.That(flow.Snapshot.CompletedNights.Count, Is.EqualTo(1));
        }
    }
}
