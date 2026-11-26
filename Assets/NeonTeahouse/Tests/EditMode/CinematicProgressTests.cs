using System;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class CinematicProgressTests
    {
        private Day1Content content;
        private Day1Flow flow;
        [SetUp] public void Setup()
        {
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
        }
        [Test] public void StartDoesNotCompleteOrAdvanceTheNarrativeAndSnapshotsAreIndependent()
        {
            var cursor = flow.Snapshot.narrativeCursor.nodeId;
            flow.RecordCinematicStart("film-01", true);
            var state = flow.Snapshot;
            Assert.That(state.pendingCinematic, Is.EqualTo("film-01"));
            Assert.That(state.completedCinematics, Is.Empty);
            Assert.That(state.narrativeCursor.nodeId, Is.EqualTo(cursor));
            state.unlockedCinematics.Clear();
            Assert.That(flow.Snapshot.unlockedCinematics.Count, Is.EqualTo(1));
        }
        [Test] public void PendingVideoSurvivesJsonAndResumesWithoutPretendingItWasWatched()
        {
            flow.RecordCinematicStart("film-01", true);
            var restored = new Day1Flow(content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(flow.Snapshot)));
            Assert.That(restored.Snapshot.pendingCinematic, Is.EqualTo("film-01"));
            Assert.That(restored.Snapshot.completedCinematics, Is.Empty);
        }
        [TestCase(false)] [TestCase(true)]
        public void FinishOrSkipIsIdempotentAndDoesNotApplyStoryRewards(bool skip)
        {
            var before = flow.Snapshot;
            flow.RecordCinematicStart("film-01", true);
            flow.RecordCinematicEnd("film-01", skip, false);
            flow.RecordCinematicEnd("film-01", skip, false);
            var after = flow.Snapshot;
            Assert.That(after.completedCinematics.Count, Is.EqualTo(1));
            Assert.That(after.skippedCinematics.Count, Is.EqualTo(skip ? 1 : 0));
            Assert.That(after.pendingCinematic, Is.Null);
            after.unlockedCinematics.Clear(); after.completedCinematics.Clear(); after.skippedCinematics.Clear();
            Assert.That(JsonUtility.ToJson(after), Is.EqualTo(JsonUtility.ToJson(before)));
        }
        [Test] public void DecodeFailureDoesNotMarkTheMovieCompleted()
        {
            flow.RecordCinematicStart("film-01", true); flow.RecordCinematicEnd("film-01", false, true);
            Assert.That(flow.Snapshot.pendingCinematic, Is.Null);
            Assert.That(flow.Snapshot.completedCinematics, Is.Empty);
        }
        [Test] public void MissingMediaOnRestoreCanFallBackToTextWithoutLeavingStaleProgress()
        {
            flow.RecordCinematicStart("film-01", true);
            Assert.That(flow.Dispatch(Day1Command.AdvanceNarrative()).Accepted, Is.True);
            Assert.That(flow.Snapshot.pendingCinematic, Is.Null);
        }
        [Test] public void OlderSaveWithoutNewFieldsStillLoads()
        {
            var json = JsonUtility.ToJson(flow.Snapshot);
            json = json.Substring(0, json.IndexOf(",\"unlockedCinematics\"", StringComparison.Ordinal)) + "}";
            var restored = new Day1Flow(content, Day1Fixtures.CreateCatalog(), JsonUtility.FromJson<Day1Snapshot>(json));
            Assert.That(restored.Snapshot.unlockedCinematics, Is.Empty);
            Assert.That(restored.Snapshot.completedCinematics, Is.Empty);
        }
        [Test] public void InconsistentCompletionRecordsAreRejected()
        {
            var state = flow.Snapshot; state.completedCinematics.Add("not-unlocked");
            Assert.Throws<ContentValidationException>(() => new Day1Flow(content, Day1Fixtures.CreateCatalog(), state));
        }
    }
}
