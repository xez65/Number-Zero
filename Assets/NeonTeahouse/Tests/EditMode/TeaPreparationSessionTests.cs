using System;
using System.IO;
using NeonTeahouse.Tea;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class TeaPreparationSessionTests
    {
        private TeaCatalog catalog;

        [SetUp]
        public void LoadCatalog() => catalog = TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json"));

        [Test]
        public void DryCup_AllowsChangesAndReset_ButCannotPourWithoutTea()
        {
            var session = new TeaPreparationSession(catalog);
            Assert.That(session.PourWater(), Is.False);
            Assert.That(session.PlaceBase("white"), Is.True);
            Assert.That(session.CanPour, Is.True);
            Assert.That(session.PlaceBase("longjing"), Is.True);
            Assert.That(session.SelectAddon("mint"), Is.True);
            Assert.That(session.SetTemperature(72), Is.True);
            Assert.That(session.Reset(), Is.True);
            Assert.That(session.BaseId, Is.Null);
            Assert.That(session.AddonId, Is.EqualTo("osmanthus"));
            Assert.That(session.Temperature, Is.EqualTo(72));
            Assert.That(session.CanPour, Is.False);
        }

        [Test]
        public void WaterAddition_LocksAllParametersAndReset_BeforeLidCloses()
        {
            var session = CompleteDryCup();
            Assert.That(session.PourWater(), Is.True);
            var locked = JsonUtility.ToJson(session.Capture());
            Assert.That(session.PlaceBase("black"), Is.False);
            Assert.That(session.SelectAddon("honey"), Is.False);
            Assert.That(session.SetTemperature(90), Is.False);
            Assert.That(session.Reset(), Is.False);
            Assert.That(session.PourWater(), Is.False);
            Assert.That(JsonUtility.ToJson(session.Capture()), Is.EqualTo(locked));
            Assert.That(session.TryServe(out _), Is.False);
        }

        [Test]
        public void LidAndExplicitStart_AreRequiredBeforeAnimation()
        {
            var session = CompleteDryCup();
            Assert.That(session.CloseLid(), Is.False);
            Assert.That(session.BeginSteeping(), Is.False);
            Assert.That(session.StopSteeping(), Is.False);
            Assert.That(session.PourWater(), Is.True);
            Assert.That(session.BeginSteeping(), Is.False);
            Assert.That(session.CloseLid(), Is.True);
            Assert.That(session.Stage, Is.EqualTo(TeaPreparationStage.Lidded));
            Assert.That(session.Advance(1f), Is.False);
            Assert.That(session.BeginSteeping(), Is.True);
            Assert.That(session.Advance(1f), Is.True);
            Assert.That(session.Stage, Is.EqualTo(TeaPreparationStage.Steeping));
        }

        [Test]
        public void FullProgress_DoesNotFinishUntilPlayerStops_AndOnlyServesOnce()
        {
            var session = StartSteeping();
            session.Advance(60f);
            Assert.That(session.Progress, Is.EqualTo(1f));
            Assert.That(session.Stage, Is.EqualTo(TeaPreparationStage.Steeping));
            Assert.That(session.SteepSeconds, Is.Zero);
            Assert.That(session.TryServe(out _), Is.False);
            Assert.That(session.StopSteeping(), Is.True);
            Assert.That(session.TryServe(out var selection), Is.True);
            Assert.That(selection.SteepSeconds, Is.EqualTo(90));
            Assert.That(selection.BaseId, Is.EqualTo("white"));
            Assert.That(selection.AddonId, Is.EqualTo("osmanthus"));
            Assert.That(session.TryServe(out _), Is.False);
            Assert.That(session.Reset(), Is.False);
        }

        [TestCase(0f, 30)]
        [TestCase(1f, 45)]
        [TestCase(2f, 60)]
        [TestCase(3f, 75)]
        [TestCase(4f, 90)]
        public void StopProgress_MapsToGameWorldSteepingSeconds(float elapsed, int expectedSeconds)
        {
            var session = StartSteeping();
            session.Advance(elapsed);
            Assert.That(session.StopSteeping(), Is.True);
            Assert.That(session.TryServe(out var selection), Is.True);
            Assert.That(selection.SteepSeconds, Is.EqualTo(expectedSeconds));
            Assert.That(session.StopSteeping(), Is.False);
        }

        [Test]
        public void JsonRoundTrip_MidSteepRetainsLockedCupAndProgress()
        {
            var session = StartSteeping();
            session.Advance(1.5f);
            var saved = JsonUtility.FromJson<TeaPreparationData>(JsonUtility.ToJson(session.Capture()));
            var restored = TeaPreparationSession.Restore(catalog, saved);
            Assert.That(restored.Stage, Is.EqualTo(TeaPreparationStage.Steeping));
            Assert.That(restored.Progress, Is.EqualTo(.375f));
            Assert.That(restored.SetTemperature(90), Is.False);
            Assert.That(restored.Reset(), Is.False);
            restored.Advance(.5f);
            Assert.That(restored.StopSteeping(), Is.True);
            Assert.That(restored.TryServe(out var selection), Is.True);
            Assert.That(selection.SteepSeconds, Is.EqualTo(60));
            Assert.That(session.ElapsedSeconds, Is.EqualTo(1.5f), "Restored session must not share state with its source.");
        }

        [Test]
        public void SavedAfterServing_CannotServeAgain()
        {
            var session = StartSteeping();
            session.StopSteeping(); session.TryServe(out _);
            var restored = TeaPreparationSession.Restore(catalog, session.Capture());
            Assert.That(restored.Stage, Is.EqualTo(TeaPreparationStage.Served));
            Assert.That(restored.TryServe(out _), Is.False);
        }

        [Test]
        public void CapturedState_IsDetachedFromSession()
        {
            var session = CompleteDryCup();
            var captured = session.Capture();
            captured.baseId = "black";
            captured.stage = TeaPreparationStage.Served;
            Assert.That(session.BaseId, Is.EqualTo("white"));
            Assert.That(session.Stage, Is.EqualTo(TeaPreparationStage.Preparing));
        }

        [Test]
        public void LegacyEmptyObject_IsDistinctFromAnyPreparationState()
        {
            var empty = JsonUtility.FromJson<TeaPreparationData>("{}");
            Assert.That(empty.IsEmpty, Is.True);
            Assert.That(new TeaPreparationSession(catalog).Capture().IsEmpty, Is.False);
            empty.temperature = 80;
            Assert.That(empty.IsEmpty, Is.False);
            Assert.Throws<ArgumentException>(() => TeaPreparationSession.Restore(catalog, empty));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidAnimationDelta_DoesNotChangeProgress(float invalid)
        {
            var session = StartSteeping();
            session.Advance(1f);
            Assert.That(session.Advance(invalid), Is.False);
            Assert.That(session.ElapsedSeconds, Is.EqualTo(1f));
            Assert.That(session.Stage, Is.EqualTo(TeaPreparationStage.Steeping));
        }

        [Test]
        public void UnknownIngredientAndOutOfRangeTemperature_AreRejectedWithoutMutation()
        {
            var session = CompleteDryCup();
            var before = JsonUtility.ToJson(session.Capture());
            Assert.That(session.PlaceBase("missing"), Is.False);
            Assert.That(session.SelectAddon(null), Is.False);
            Assert.That(session.SetTemperature(69), Is.False);
            Assert.That(JsonUtility.ToJson(session.Capture()), Is.EqualTo(before));
        }

        [TestCase(TeaPreparationStage.WaterAdded, null, "osmanthus", 0f, 0)]
        [TestCase(TeaPreparationStage.Ready, "white", "osmanthus", 1f, 60)]
        [TestCase(TeaPreparationStage.Preparing, "white", "osmanthus", 1f, 0)]
        [TestCase(TeaPreparationStage.Lidded, "white", "osmanthus", 1f, 0)]
        [TestCase(TeaPreparationStage.Steeping, "white", "osmanthus", 1f, 45)]
        [TestCase(TeaPreparationStage.Steeping, "unknown", "osmanthus", 1f, 0)]
        [TestCase((TeaPreparationStage)99, "white", "osmanthus", 0f, 0)]
        public void ImpossibleSavedStates_AreRejected(TeaPreparationStage stage, string baseId, string addonId, float elapsed, int steepSeconds)
        {
            var saved = new TeaPreparationData
            {
                version = 1, temperature = 80, animationSeconds = 4f,
                stage = stage, baseId = baseId, addonId = addonId, elapsedSeconds = elapsed, steepSeconds = steepSeconds
            };
            Assert.Throws<ArgumentException>(() => TeaPreparationSession.Restore(catalog, saved));
        }

        [Test]
        public void UnsupportedVersionAndNonFiniteSavedTime_AreRejected()
        {
            var saved = CompleteDryCup().Capture();
            saved.version = 2;
            Assert.Throws<ArgumentException>(() => TeaPreparationSession.Restore(catalog, saved));
            saved.version = 1; saved.elapsedSeconds = float.NaN;
            Assert.Throws<ArgumentException>(() => TeaPreparationSession.Restore(catalog, saved));
        }

        [TestCase(1.99f)]
        [TestCase(5.01f)]
        public void AnimationDurationMustRemainWithinApprovedTwoToFiveSeconds(float duration)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TeaPreparationSession(catalog, animationSeconds: duration));
        }

        private TeaPreparationSession CompleteDryCup(float animationSeconds = 4f)
        {
            var session = new TeaPreparationSession(catalog, animationSeconds);
            session.PlaceBase("white");
            return session;
        }

        private TeaPreparationSession StartSteeping()
        {
            var session = CompleteDryCup();
            session.PourWater(); session.CloseLid(); session.BeginSteeping();
            return session;
        }
    }
}
