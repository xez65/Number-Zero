using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The slot rule plan 0.1-B settled: the campaign file wins only when it exists, and it only
    /// ever exists after a night has been committed. That is what lets spec 3.2's migration leg land
    /// without touching the write order or the file name the VerticalSlice and Settings suites
    /// pin - Day 1 play keeps reading and writing the old slot, byte for byte as today.
    /// </summary>
    public sealed class Day1SaveSlotsTests
    {
        private const string LegacyName = "neon-teahouse-day1-save.json";
        private const string CampaignName = "neon-teahouse-changan-save.json";

        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "save-slots-" + Path.GetRandomFileName());
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        private string Slot(string name)
        {
            return Path.Combine(directory, name);
        }

        [Test]
        public void Names_AreTheTwoTheWebAndTheSliceEachAlreadyKnow()
        {
            Assert.That(Day1SaveSlots.LegacyFileName, Is.EqualTo(LegacyName));
            Assert.That(Day1SaveSlots.CampaignFileName, Is.EqualTo(CampaignName));
        }

        [Test]
        public void WithNeitherFile_TheLegacySlotAnswers()
        {
            var resolved = Day1SaveSlots.Resolve(
                Slot(LegacyName),
                Slot(CampaignName));

            Assert.That(resolved.WritePath, Is.EqualTo(Slot(LegacyName)));
            Assert.That(resolved.ReadPath, Is.EqualTo(Slot(LegacyName)));
            Assert.That(resolved.IsCampaign, Is.False);
        }

        [Test]
        public void WithOnlyTheLegacyFile_TheLegacySlotStillAnswers_NothingMigratesItself()
        {
            File.WriteAllText(Slot(LegacyName), JsonUtility.ToJson(new Day1Snapshot()));

            var resolved = Day1SaveSlots.Resolve(
                Slot(LegacyName),
                Slot(CampaignName));

            Assert.That(resolved.WritePath, Is.EqualTo(Slot(LegacyName)));
            Assert.That(File.Exists(Slot(CampaignName)), Is.False,
                "resolve must not create a file - that would move the Day-1 write on its own");
        }

        [Test]
        public void WithTheCampaignFile_TheCampaignSlotWins()
        {
            File.WriteAllText(Slot(CampaignName), JsonUtility.ToJson(new Day1Snapshot()));
            File.WriteAllText(Slot(LegacyName), JsonUtility.ToJson(new Day1Snapshot()));

            var resolved = Day1SaveSlots.Resolve(
                Slot(LegacyName),
                Slot(CampaignName));

            Assert.That(resolved.ReadPath, Is.EqualTo(Slot(CampaignName)));
            Assert.That(resolved.WritePath, Is.EqualTo(Slot(CampaignName)));
            Assert.That(resolved.IsCampaign, Is.True);
        }

        [Test]
        public void CommittingANight_WritesBothSlotsAndLeavesTheLegacyOneReadable()
        {
            var legacy = Slot(LegacyName);
            var campaign = Slot(CampaignName);
            File.WriteAllText(legacy, JsonUtility.ToJson(new Day1Snapshot()));

            var store = new JsonDay1SaveStore(legacy, Content().saveSchemaVersion, campaign);
            // The schema stamp is the flow's to write in play (Day1Flow.cs:60), and a hand-built
            // snapshot would otherwise default to 1 while the store above is handed the content's
            // 2 - which is a fixture artifact, not a slot that refuses to load.
            var snapshot = new Day1Snapshot
            {
                schema = Content().saveSchemaVersion,
                day = 2,
                campaignSchema = 1
            };
            snapshot.completedNights.Add(new Day1CompletedNight { day = 1, grade = "A" });

            store.Save(snapshot);

            Assert.That(File.Exists(campaign), Is.True);
            var written = JsonUtility.FromJson<Day1Snapshot>(File.ReadAllText(campaign));
            Assert.That(written.Day, Is.EqualTo(2));
            Assert.That(written.CompletedNights.Count, Is.EqualTo(1));

            // The primary write lands on the legacy path this store was handed, and the copy
            // leg mirrors those same bytes into the campaign slot: the two files cannot
            // disagree about the night just finished. What spec 3.2 protects is that the old
            // slot stays readable, not that its pre-Save bytes survive a committed night.
            Assert.That(File.ReadAllText(legacy), Is.EqualTo(File.ReadAllText(campaign)),
                "the migration leg is a copy, so both slots end up byte-identical");
            Assert.That(store.TryLoad(out _, out var legacyError), Is.True,
                "the name of this case is the old slot staying readable: " + legacyError);
        }

        [Test]
        public void AFirstNightWrite_TouchesOnlyTheSlotItWasGiven()
        {
            var legacy = Slot(LegacyName);
            var campaign = Slot(CampaignName);
            var store = new JsonDay1SaveStore(legacy, Content().saveSchemaVersion, campaign);

            store.Save(new Day1Snapshot());

            Assert.That(File.Exists(legacy), Is.True);
            Assert.That(File.Exists(campaign), Is.False,
                "no night has been committed, so no campaign file may appear");
        }

        [Test]
        public void TheTwoArgumentForm_StillWorks_AndNeverWritesASecondFile()
        {
            // Every one of the 33 construction sites in seven test files and Day1Bootstrap.cs
            // passes two arguments, and none of them is an Editor driver; that spread is the
            // reason the campaign path is optional rather than a third required parameter.
            var legacy = Slot(LegacyName);
            var store = new JsonDay1SaveStore(legacy, Content().saveSchemaVersion);
            var snapshot = new Day1Snapshot { day = 2, campaignSchema = 1 };

            store.Save(snapshot);

            Assert.That(File.Exists(legacy), Is.True);
            Assert.That(Directory.GetFiles(directory, "*changan*").Length, Is.EqualTo(0));
        }

        [Test]
        public void HasSave_AnswersForWhicheverSlotWouldBeRead()
        {
            var legacy = Slot(LegacyName);
            var campaign = Slot(CampaignName);
            var store = new JsonDay1SaveStore(legacy, Content().saveSchemaVersion, campaign);

            Assert.That(store.HasSave, Is.False);
            File.WriteAllText(campaign, JsonUtility.ToJson(new Day1Snapshot()));
            Assert.That(store.HasSave, Is.True);
        }

        private static Day1Content Content()
        {
            return Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
        }
    }
}
