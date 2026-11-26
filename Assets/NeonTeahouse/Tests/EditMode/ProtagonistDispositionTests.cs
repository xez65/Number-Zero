using System;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class ProtagonistDispositionTests
    {
        [TestCase(79,50,"sheltered")]
        [TestCase(80,49,"fox")]
        [TestCase(80,50,"partner")]
        [TestCase(100,0,"fox")]
        [TestCase(0,100,"sheltered")]
        [TestCase(79,49,"ashes")]
        public void EpilogueUsesOnlyMemoryAndEmpathy(int memory, int empathy, string outcome)
        {
            var state = new Day1Snapshot { memoryProgress = memory, empathy = empathy,
                finaleFlowVersion = CampaignFinale.CurrentFlowVersion };
            foreach (var obsession in new[] { 0, 29, 30, 69, 70, 100 })
            {
                state.obsession = obsession;
                Assert.That(CampaignFinale.Outcome(state), Is.EqualTo(outcome));
            }
            state.flags.Set("tomori_resolved", "true");
            state.characterUnderstanding.Add(new CharacterUnderstandingRecord { characterId = "tomori", value = 999 });
            Assert.That(CampaignFinale.Outcome(state), Is.EqualTo(outcome), "Guest flags/understanding no longer gate the new epilogue.");
        }

        [Test]
        public void NewEpilogueShowsExistingUnderstandingReasonForLowEmpathyWithoutChangingLegacyConditions()
        {
            var narrative = FourDayNarrativeContent.Load(TestFiles.Read("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var node = narrative.Find("epilogue.missing").nodes.Single(x => x.id == "epilogue.missing.2f242ab65f5b.1");
            var state = new Day1Snapshot { memoryProgress = 97, empathy = 49,
                finaleFlowVersion = CampaignFinale.TwoOutcomeFlowVersion };
            state.flags.Set("tomori_resolved", "true");
            state.characterUnderstanding.Add(new CharacterUnderstandingRecord { characterId = "tomori", value = 999 });
            state.tomoriOutcome = CampaignFinale.Outcome(state);
            state.finaleMissingRequirements = CampaignFinale.MissingRequirements(state);
            Assert.That(state.tomoriOutcome, Is.EqualTo("missing"));
            Assert.That(state.finaleMissingRequirements, Is.EqualTo(new[] { "empathy" }));
            Assert.That(NarrativeSequencePlayer.IsVisible(node, state), Is.True);
            state.finaleFlowVersion = 0;
            Assert.That(NarrativeSequencePlayer.IsVisible(node, state), Is.False, "Legacy tags do not gain new aliases.");
            state.finaleMissingRequirements = new[] { "understanding" };
            Assert.That(NarrativeSequencePlayer.IsVisible(node, state), Is.True);
            state.finaleFlowVersion = CampaignFinale.TwoOutcomeFlowVersion;
            state.empathy = 50;
            state.tomoriOutcome = CampaignFinale.Outcome(state);
            state.finaleMissingRequirements = CampaignFinale.MissingRequirements(state);
            Assert.That(state.tomoriOutcome, Is.EqualTo("rescued"));
            Assert.That(NarrativeSequencePlayer.IsVisible(node, state), Is.False);
        }

        [TestCase(0,"quiet-light")]
        [TestCase(29,"quiet-light")]
        [TestCase(30,"keep-light")]
        [TestCase(69,"keep-light")]
        [TestCase(70,"old-aroma")]
        [TestCase(100,"old-aroma")]
        public void ObsessionDeterminesOneDirectionAtEveryBoundary(int obsession, string ending)
        {
            var state = new Day1Snapshot { memoryProgress = 0, empathy = 0, obsession = obsession,
                finaleFlowVersion = CampaignFinale.CurrentFlowVersion };
            Assert.That(CampaignFinale.ResolveEnding(state), Is.EqualTo(ending));
            Assert.That(CampaignFinale.AvailableEndings(state), Is.EqualTo(new[] { ending }));
            state.memoryProgress = 100; state.empathy = 100;
            Assert.That(CampaignFinale.ResolveEnding(state), Is.EqualTo(ending), "Only obsession determines the final direction.");
            Assert.That(CampaignFinale.CanChooseEnding(state, "invented"), Is.False);
        }

        [Test]
        public void FourOutcomeSummariesPreserveWhoSurvivedAndFoxBranchUncertainty()
        {
            Assert.That(CampaignFinale.IsTomoriSaved("partner"), Is.True);
            Assert.That(CampaignFinale.IsTomoriSaved("sheltered"), Is.True);
            Assert.That(CampaignFinale.IsTomoriSaved("fox"), Is.False);
            Assert.That(CampaignFinale.IsTomoriSaved("ashes"), Is.False);
            Assert.That(CampaignFinale.OutcomeSummary("fox"), Does.Contain("生死仍未确认"));
            Assert.That(CampaignFinale.OutcomeSummary("fox"), Does.Not.Contain("死亡"));
            Assert.That(CampaignFinale.OutcomeSummary("ashes"), Does.Contain("死亡"));
        }

        [Test]
        public void ConversationAndTeaAffectTakiOnceAndSurviveDiskRestore()
        {
            var content = Day1Fixtures.CreateContentWithSaveSchemaVersion(Day1Fixtures.CanonicalSaveSchemaVersion);
            var catalog = Day1Fixtures.CreateCatalog();
            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(flow.Snapshot.Empathy, Is.Zero);
            Assert.That(flow.Snapshot.Obsession, Is.EqualTo(40));
            flow.Dispatch(Day1Command.Observe()); flow.Dispatch(Day1Command.ReturnToReady());
            flow.Dispatch(Day1Command.OpenConversation()); Day1Fixtures.AdvanceConversationPreview(flow);
            Assert.That(flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted, Is.True);
            Assert.That(flow.Snapshot.Empathy, Is.EqualTo(4));
            Assert.That(flow.Snapshot.Obsession, Is.EqualTo(46));
            Assert.That(flow.Dispatch(Day1Command.Choose("ask_witnesses")).Accepted, Is.False);
            flow.Dispatch(Day1Command.OpenBrewing());
            Assert.That(flow.Dispatch(Day1Command.Brew(new TeaSelection("white", "osmanthus", 80, 45))).Accepted, Is.True);
            var before = flow.Snapshot;
            Assert.That(before.Memory, Is.EqualTo(20));
            Assert.That(before.Empathy, Is.EqualTo(12));
            Assert.That(before.Obsession, Is.EqualTo(44));
            Assert.That(before.CanRevealDisposition, Is.False);
            Assert.That(flow.Dispatch(Day1Command.Brew(new TeaSelection("white", "osmanthus", 80, 45))).Accepted, Is.False);
            var path = Path.Combine(Path.GetTempPath(), "neon-disposition-" + Guid.NewGuid() + ".json");
            try
            {
                var store = new JsonDay1SaveStore(path, content.saveSchemaVersion);
                store.Save(before);
                Assert.That(store.TryLoad(out var loaded, out var error), Is.True, error);
                var restored = new Day1Flow(content, catalog, loaded).Snapshot;
                Assert.That(restored.Memory, Is.EqualTo(before.Memory));
                Assert.That(restored.Empathy, Is.EqualTo(before.Empathy));
                Assert.That(restored.Obsession, Is.EqualTo(before.Obsession));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Test]
        public void OldSaveRecoversOnlyRecordedChoicesAndFeedbackWithoutRepeatingMemoryRewards()
        {
            var content = Day1Fixtures.CreateContentWithSaveSchemaVersion(Day1Fixtures.CanonicalSaveSchemaVersion);
            var state = new Day1Snapshot { schema = content.saveSchemaVersion, phase = Day1Phase.Feedback,
                observed = true, conversationResolved = true, brewed = true, grade = "A",
                conversationChoiceId = "preserve_variants", memoryProgress = 20, understanding = 999 };
            var migrated = new Day1Flow(content, Day1Fixtures.CreateCatalog(), state).Snapshot;
            Assert.That(migrated.Empathy, Is.EqualTo(12), "Global understanding is not an empathy migration source.");
            Assert.That(migrated.Obsession, Is.EqualTo(44));
            Assert.That(migrated.MemoryProgress, Is.EqualTo(20));
            var again = new Day1Flow(content, Day1Fixtures.CreateCatalog(), migrated).Snapshot;
            Assert.That(JsonUtility.ToJson(again), Is.EqualTo(JsonUtility.ToJson(migrated)));
        }

        [TestCase(-1,40)] [TestCase(101,40)] [TestCase(0,-1)] [TestCase(0,101)]
        public void NewFormatRejectsCorruptHiddenState(int empathy, int obsession)
        {
            var content = Day1Fixtures.CreateContentWithSaveSchemaVersion(Day1Fixtures.CanonicalSaveSchemaVersion);
            var state = new Day1Flow(content, Day1Fixtures.CreateCatalog()).Snapshot;
            state.empathy = empathy; state.obsession = obsession;
            Assert.Throws<ContentValidationException>(() => new Day1Flow(content, Day1Fixtures.CreateCatalog(), state));
        }

        [Test]
        public void OnlyCompletedCampaignAllowsNumericDisclosure()
        {
            var state = new Day1Snapshot { phase = Day1Phase.FinalChoice };
            Assert.That(state.CanRevealDisposition, Is.False);
            state.phase = Day1Phase.Narrative;
            Assert.That(state.CanRevealDisposition, Is.False);
            state.phase = Day1Phase.CampaignComplete;
            Assert.That(state.CanRevealDisposition, Is.True);
        }

        [Test]
        public void RecapDoesNotDiscloseHiddenValuesBeforeCampaignCompletion()
        {
            var content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            var narrative = FourDayNarrativeContent.Load(TestFiles.Read("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            narrative.Attach(content, 1);
            var state = new Day1Snapshot { phase = Day1Phase.Ready };
            state.readNarrativeNodes.Add(narrative.Find("day1.opening").nodes.First(x => x.kind == "line").id);
            var before = Day1StoryRecap.Rows(content, state).Select(x => x.Title + x.Body + x.Clue).ToArray();
            state.memoryProgress = 97; state.empathy = 83; state.obsession = 71;
            var after = Day1StoryRecap.Rows(content, state).Select(x => x.Title + x.Body + x.Clue).ToArray();
            Assert.That(after, Is.EqualTo(before), "Changing hidden values must not alter the visible recap.");
            Assert.That(string.Join("\n", after), Does.Not.Contain("共情度").And.Not.Contain("执念值").And.Not.Contain("回忆度"));
        }

        [Test]
        public void NewFlowRejectsFinalChoiceInsteadOfLettingACommandOverrideObsession()
        {
            var content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            var narrative = FourDayNarrativeContent.Load(TestFiles.Read("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            narrative.Attach(content, 4);
            var state = new Day1Snapshot { schema = content.saveSchemaVersion, day = 4,
                phase = Day1Phase.SliceComplete, journalSaved = true, journalText = "四日记录",
                observed = true, conversationResolved = true, brewed = true, grade = "A",
                completedNights = Day1Fixtures.CompletedNightsBefore(4), narrativeRevision = narrative.revision };
            ProtagonistDisposition.Initialize(state);
            state.finaleFlowVersion = CampaignFinale.CurrentFlowVersion;
            state.obsession = 0;
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), state);
            var before = JsonUtility.ToJson(flow.Snapshot);
            Assert.That(flow.Dispatch(Day1Command.ChooseEnding("keep-light")).Accepted, Is.False);
            Assert.That(flow.Dispatch(Day1Command.ChooseEnding("old-aroma")).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
            Assert.That(flow.Dispatch(Day1Command.ChooseEnding("quiet-light")).Accepted, Is.False);
            state.phase = Day1Phase.FinalChoice;
            Assert.Throws<ContentValidationException>(() => new Day1Flow(content, Day1Fixtures.CreateCatalog(), state));
        }
    }
}
