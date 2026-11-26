using System;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class TeaPreparationFlowTests
    {
        [Test]
        public void PreparationCannotStartBeforeObservationAndConversationAreComplete()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            AssertRejectedWithoutMutation(flow, Day1Command.PrepareTea("base", "white"));
            AssertRejectedWithoutMutation(flow, Day1Command.OpenBrewing());
            AssertAccepted(flow, Day1Command.Observe());
            AssertRejectedWithoutMutation(flow, Day1Command.PrepareTea("temperature", value: 80));
            AssertAccepted(flow, Day1Command.ReturnToReady());
            AssertRejectedWithoutMutation(flow, Day1Command.OpenBrewing());
            AssertAccepted(flow, Day1Command.OpenConversation());
            Day1Fixtures.AdvanceConversationPreview(flow);
            AssertAccepted(flow, Day1Command.Choose("preserve_variants"));
            AssertRejectedWithoutMutation(flow, Day1Command.PrepareTea("base", "white"));
            AssertAccepted(flow, Day1Command.OpenBrewing());
            AssertAccepted(flow, Day1Command.PrepareTea("base", "white"));
        }

        [Test]
        public void OnlyFinalServeAppliesTeaFeedback_AndDuplicateServeCannotApplyItAgain()
        {
            var flow = CreateBrewingFlow();
            var before = flow.Snapshot;
            foreach (var command in new[]
            {
                Day1Command.PrepareTea("base", "white"),
                Day1Command.PrepareTea("addon", "osmanthus"),
                Day1Command.PrepareTea("temperature", value: 80),
                Day1Command.PrepareTea("pour"),
                Day1Command.PrepareTea("lid"),
                Day1Command.PrepareTea("steep"),
                Day1Command.PrepareTea("tick", value: 1f),
                Day1Command.PrepareTea("stop")
            })
            {
                AssertAccepted(flow, command);
                Assert.That(Disposition(flow.Snapshot), Is.EqualTo(Disposition(before)));
                Assert.That(flow.Snapshot.Grade, Is.Null.Or.Empty);
                Assert.That(flow.Snapshot.Brewed, Is.False);
                Assert.That(flow.Snapshot.CanRevealDisposition, Is.False);
            }
            Assert.That(flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Ready));
            AssertAccepted(flow, Day1Command.PrepareTea("serve"));
            var served = flow.Snapshot;
            Assert.That(served.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(served.Grade, Is.EqualTo("A"));
            Assert.That(served.SteepSeconds, Is.EqualTo(45));
            Assert.That(served.Memory, Is.EqualTo(before.Memory + 20));
            Assert.That(served.Empathy, Is.EqualTo(before.Empathy + 8));
            Assert.That(served.Obsession, Is.EqualTo(before.Obsession - 2));
            Assert.That(served.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Served));
            AssertRejectedWithoutMutation(flow, Day1Command.PrepareTea("serve"));
            AssertRejectedWithoutMutation(flow, Day1Command.Brew(new TeaSelection("white", "osmanthus", 80, 45)));
        }

        [Test]
        public void PouringLocksSelectionAndReset_EvenBeforeClosingLid()
        {
            var flow = CreateBrewingFlow();
            AssertAccepted(flow, Day1Command.PrepareTea("base", "white"));
            AssertAccepted(flow, Day1Command.PrepareTea("base", "longjing"));
            AssertAccepted(flow, Day1Command.PrepareTea("reset"));
            Assert.That(flow.Snapshot.teaPreparation.baseId, Is.Null);
            AssertRejectedWithoutMutation(flow, Day1Command.PrepareTea("pour"));
            AssertAccepted(flow, Day1Command.PrepareTea("base", "white"));
            AssertAccepted(flow, Day1Command.PrepareTea("pour"));
            foreach (var command in new[]
            {
                Day1Command.PrepareTea("base", "black"),
                Day1Command.PrepareTea("addon", "honey"),
                Day1Command.PrepareTea("temperature", value: 90),
                Day1Command.PrepareTea("reset"),
                Day1Command.PrepareTea("serve")
            }) AssertRejectedWithoutMutation(flow, command);
            Assert.That(flow.Snapshot.teaPreparation.baseId, Is.EqualTo("white"));
        }

        [Test]
        public void ParameterBrewCannotBypassAStartedPhysicalPreparation()
        {
            var flow = CreateBrewingFlow();
            AssertAccepted(flow, Day1Command.PrepareTea("base", "white"));
            AssertRejectedWithoutMutation(flow, Day1Command.Brew(new TeaSelection("white", "osmanthus", 80, 45)));
            PrepareTo(flow, TeaPreparationStage.Ready);
            AssertRejectedWithoutMutation(flow, Day1Command.Brew(new TeaSelection("black", "honey", 90, 90)));
            AssertAccepted(flow, Day1Command.PrepareTea("serve"));
        }

        [Test]
        public void FullProgressStillRequiresStopBeforeServing()
        {
            var flow = CreateBrewingFlow();
            PrepareTo(flow, TeaPreparationStage.Steeping);
            AssertAccepted(flow, Day1Command.PrepareTea("tick", value: 20f));
            Assert.That(flow.Snapshot.teaPreparation.elapsedSeconds, Is.EqualTo(4f));
            Assert.That(flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Steeping));
            AssertRejectedWithoutMutation(flow, Day1Command.PrepareTea("serve"));
            AssertAccepted(flow, Day1Command.PrepareTea("stop"));
            Assert.That(flow.Snapshot.teaPreparation.steepSeconds, Is.EqualTo(90));
            AssertAccepted(flow, Day1Command.PrepareTea("serve"));
        }

        [TestCase(TeaPreparationStage.WaterAdded)]
        [TestCase(TeaPreparationStage.Lidded)]
        [TestCase(TeaPreparationStage.Steeping)]
        [TestCase(TeaPreparationStage.Ready)]
        [TestCase(TeaPreparationStage.Served)]
        public void JsonAndFlowRestorePreservePhysicalStepAndDoNotReplayRewards(TeaPreparationStage stage)
        {
            var flow = CreateBrewingFlow();
            PrepareTo(flow, stage);
            var before = flow.Snapshot;
            var loaded = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(before));
            var restored = Restore(loaded);
            Assert.That(restored.Snapshot.teaPreparation.stage, Is.EqualTo(stage));
            Assert.That(restored.Snapshot.teaPreparation.elapsedSeconds, Is.EqualTo(before.teaPreparation.elapsedSeconds));
            Assert.That(Disposition(restored.Snapshot), Is.EqualTo(Disposition(before)));
            AssertRejectedWithoutMutation(restored, Day1Command.PrepareTea("reset"));
            AssertRejectedWithoutMutation(restored, Day1Command.PrepareTea("temperature", value: 90));
            if (stage == TeaPreparationStage.Ready)
                AssertAccepted(restored, Day1Command.PrepareTea("serve"));
            if (stage == TeaPreparationStage.Served)
                AssertRejectedWithoutMutation(restored, Day1Command.PrepareTea("serve"));
            if (stage == TeaPreparationStage.Steeping)
            {
                Assert.That(restored.Snapshot.teaPreparation.elapsedSeconds, Is.EqualTo(1f));
                AssertAccepted(restored, Day1Command.PrepareTea("tick", value: 1f));
                AssertAccepted(restored, Day1Command.PrepareTea("stop"));
                Assert.That(restored.Snapshot.teaPreparation.steepSeconds, Is.EqualTo(60));
            }
        }

        [Test]
        public void SaveStoreRoundTripPreservesMidSteepAndResumesLockedCup()
        {
            var directory = Path.Combine(Path.GetTempPath(), "neon-tea-preparation-" + Guid.NewGuid().ToString("N"));
            try
            {
                var flow = CreateBrewingFlow();
                PrepareTo(flow, TeaPreparationStage.Steeping);
                Directory.CreateDirectory(directory);
                var store = new JsonDay1SaveStore(Path.Combine(directory, "save.json"), Day1Fixtures.CanonicalSaveSchemaVersion);
                store.Save(flow.Snapshot);
                Assert.That(store.TryLoad(out var saved, out var error), Is.True, error);
                var restored = Restore(saved);
                Assert.That(restored.Snapshot.teaPreparation.elapsedSeconds, Is.EqualTo(1f));
                AssertRejectedWithoutMutation(restored, Day1Command.PrepareTea("base", "black"));
                AssertAccepted(restored, Day1Command.PrepareTea("stop"));
                AssertAccepted(restored, Day1Command.PrepareTea("serve"));
                Assert.That(restored.Snapshot.SteepSeconds, Is.EqualTo(45));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        [Test]
        public void SnapshotAndRestoredFlowDoNotShareMutablePreparationData()
        {
            var flow = CreateBrewingFlow();
            PrepareTo(flow, TeaPreparationStage.Steeping);
            var detached = flow.Snapshot;
            var restored = Restore(detached);
            detached.teaPreparation.temperature = 90;
            detached.teaPreparation.elapsedSeconds = 3f;
            Assert.That(flow.Snapshot.teaPreparation.temperature, Is.EqualTo(80));
            Assert.That(restored.Snapshot.teaPreparation.temperature, Is.EqualTo(80));
            Assert.That(restored.Snapshot.teaPreparation.elapsedSeconds, Is.EqualTo(1f));
            AssertAccepted(restored, Day1Command.PrepareTea("tick", value: 1f));
            Assert.That(flow.Snapshot.teaPreparation.elapsedSeconds, Is.EqualTo(1f));
        }

        [Test]
        public void LegacyEmptyPreparationObjectMigratesToNullWithoutChangingCampaign()
        {
            var saved = CreateBrewingFlow().Snapshot;
            var values = Disposition(saved);
            saved.teaPreparation = JsonUtility.FromJson<TeaPreparationData>("{}");
            var restored = Restore(saved);
            Assert.That(restored.Snapshot.teaPreparation, Is.Null);
            Assert.That(restored.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));
            Assert.That(Disposition(restored.Snapshot), Is.EqualTo(values));
            AssertAccepted(restored, Day1Command.PrepareTea("base", "white"));
        }

        [Test]
        public void NonEmptyVersionZeroPreparationIsNotSilentlyTreatedAsLegacy()
        {
            var saved = CreateBrewingFlow().Snapshot;
            saved.teaPreparation = new TeaPreparationData { temperature = 80 };
            Assert.Throws<ContentValidationException>(() => Restore(saved));
        }

        [Test]
        public void ServedPreparationMustAgreeWithStoredGradeInputsAndBrewedFlag()
        {
            var flow = CreateBrewingFlow();
            PrepareTo(flow, TeaPreparationStage.Served);
            var mismatch = flow.Snapshot;
            mismatch.temperature = 90;
            Assert.Throws<ContentValidationException>(() => Restore(mismatch));
            mismatch = flow.Snapshot;
            mismatch.brewed = false;
            Assert.Throws<ContentValidationException>(() => Restore(mismatch));
        }

        [Test]
        public void SavePolicyPersistsPhysicalStepsButNotEveryProgressTick()
        {
            var flow = CreateBrewingFlow();
            AssertAccepted(flow, Day1Command.PrepareTea("base", "white"));
            foreach (var action in new[] { "pour", "lid", "steep" })
            {
                var before = flow.Snapshot;
                AssertAccepted(flow, Day1Command.PrepareTea(action));
                Assert.That(Day1SavePolicy.ShouldPersist(before, flow.Snapshot), Is.True, action);
                Assert.That(Day1SavePolicy.ShouldPersist(before, flow.Snapshot,
                    new Day1Settings { autosave = false }), Is.False, action);
            }
            for (var frame = 0; frame < 3; frame++)
            {
                var before = flow.Snapshot;
                AssertAccepted(flow, Day1Command.PrepareTea("tick", value: .1f));
                Assert.That(Day1SavePolicy.ShouldPersist(before, flow.Snapshot), Is.False);
            }
            var beforeStop = flow.Snapshot;
            AssertAccepted(flow, Day1Command.PrepareTea("stop"));
            Assert.That(Day1SavePolicy.ShouldPersist(beforeStop, flow.Snapshot), Is.True);
            var beforeServe = flow.Snapshot;
            AssertAccepted(flow, Day1Command.PrepareTea("serve"));
            Assert.That(Day1SavePolicy.ShouldPersist(beforeServe, flow.Snapshot), Is.True);
        }

        private static int[] Disposition(Day1Snapshot state) => new[] { state.Memory, state.Empathy, state.Obsession };

        private static Day1Flow CreateBrewingFlow()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            AssertAccepted(flow, Day1Command.Observe());
            AssertAccepted(flow, Day1Command.ReturnToReady());
            AssertAccepted(flow, Day1Command.OpenConversation());
            Day1Fixtures.AdvanceConversationPreview(flow);
            AssertAccepted(flow, Day1Command.Choose("preserve_variants"));
            AssertAccepted(flow, Day1Command.OpenBrewing());
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));
            return flow;
        }

        private static void PrepareTo(Day1Flow flow, TeaPreparationStage stage)
        {
            AssertAccepted(flow, Day1Command.PrepareTea("base", "white"));
            AssertAccepted(flow, Day1Command.PrepareTea("temperature", value: 80));
            if (stage == TeaPreparationStage.Preparing) return;
            AssertAccepted(flow, Day1Command.PrepareTea("pour"));
            if (stage == TeaPreparationStage.WaterAdded) return;
            AssertAccepted(flow, Day1Command.PrepareTea("lid"));
            if (stage == TeaPreparationStage.Lidded) return;
            AssertAccepted(flow, Day1Command.PrepareTea("steep"));
            AssertAccepted(flow, Day1Command.PrepareTea("tick", value: 1f));
            if (stage == TeaPreparationStage.Steeping) return;
            AssertAccepted(flow, Day1Command.PrepareTea("stop"));
            if (stage == TeaPreparationStage.Ready) return;
            AssertAccepted(flow, Day1Command.PrepareTea("serve"));
        }

        private static Day1Flow Restore(Day1Snapshot state) =>
            new Day1Flow(Day1Fixtures.Content(), Day1Fixtures.CreateCatalog(), state);

        private static void AssertAccepted(Day1Flow flow, Day1Command command)
        {
            var result = flow.Dispatch(command);
            Assert.That(result.Accepted, Is.True, command.TeaAction + " " + result.Message);
        }

        private static void AssertRejectedWithoutMutation(Day1Flow flow, Day1Command command)
        {
            var before = JsonUtility.ToJson(flow.Snapshot);
            Assert.That(flow.Dispatch(command).Accepted, Is.False);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }
    }
}

