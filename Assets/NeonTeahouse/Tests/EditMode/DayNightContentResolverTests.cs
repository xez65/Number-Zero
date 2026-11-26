using System;
using System.Collections.Generic;
using System.Globalization;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class DayNightContentResolverTests
    {
        private Day1Content firstNight;
        private readonly List<TextAsset> assets = new List<TextAsset>();

        [SetUp]
        public void SetUp()
        {
            firstNight = Day1Fixtures.Content();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in assets)
            {
                Object.DestroyImmediate(asset);
            }
            assets.Clear();
        }

        [Test]
        public void FirstNight_ReturnsCanonicalCachedContentWithoutReadingLaterSlots()
        {
            var malformed = Asset("not JSON", "day2");
            var before = JsonUtility.ToJson(firstNight);

            Assert.That(DayNightContentResolver.TryResolve(firstNight,
                new[] { malformed }, 1, firstNight.saveSchemaVersion,
                out var resolved, out var error), Is.True, error);

            Assert.That(resolved, Is.SameAs(firstNight));
            Assert.That(error, Is.Null.Or.Empty);
            Assert.That(JsonUtility.ToJson(firstNight), Is.EqualTo(before));
            Assert.That(malformed.text, Is.EqualTo("not JSON"));
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(2)]
        [TestCase(4)]
        public void LaterNight_UsesItsPositionalSlotAndProductionShapeWithoutMutatingInputs(int night)
        {
            var slots = new[] {
                Asset(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), "day2"),
                Asset(TestFiles.Read("Assets/NeonTeahouse/Data/day3.json"), "day3"),
                Asset(TestFiles.Read("Assets/NeonTeahouse/Data/day4.json"), "day4") };
            var before = JsonUtility.ToJson(firstNight);
            var selected = slots[night - 2];
            var originalText = selected.text;
            var expected = Day1ContentLoader.Load(originalText, DayContentShape.ForDay(night));

            Assert.That(DayNightContentResolver.TryResolve(firstNight, slots, night,
                firstNight.saveSchemaVersion, out var resolved, out var error), Is.True, error);

            Assert.That(resolved, Is.Not.SameAs(firstNight));
            Assert.That(resolved.title, Is.EqualTo(expected.title));
            Assert.That(resolved.customer.id, Is.EqualTo(expected.customer.id));
            Assert.That(resolved.prologue, Is.Empty);
            Assert.That(resolved.introLines.Length, Is.EqualTo(5));
            Assert.That(resolved.customer.initial.trust, Is.EqualTo(expected.customer.initial.trust));
            Assert.That(resolved.saveSchemaVersion, Is.EqualTo(firstNight.saveSchemaVersion));
            Assert.That(error, Is.Null.Or.Empty);
            Assert.That(JsonUtility.ToJson(firstNight), Is.EqualTo(before));
            Assert.That(slots[night - 2], Is.SameAs(selected));
            Assert.That(selected.text, Is.EqualTo(originalText));
            Assert.That(selected.name, Is.EqualTo("day" + night));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void MissingSlots_RejectNullShortAndMiddleHoleWithoutSearchingOtherSlots()
        {
            Reject(null, 2);
            Reject(Array.Empty<TextAsset>(), 2);
            Reject(new[] { SyntheticNight(2) }, 4);
            Reject(new[] { (TextAsset)null, SyntheticNight(3), SyntheticNight(4) }, 2);
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase("day3")]
        [TestCase("Day2")]
        [TestCase("day2backup")]
        public void NonCanonicalAssetName_RejectsWrongNightCaseAndSuffix(string name)
        {
            var asset = SyntheticNight(2);
            asset.name = name;
            var originalText = asset.text;

            Reject(new[] { asset }, 2);

            Assert.That(asset.name, Is.EqualTo(name));
            Assert.That(asset.text, Is.EqualTo(originalText));
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase("blank")]
        [TestCase("malformed")]
        [TestCase("invalid-shape")]
        public void InvalidPayload_ReturnsFailureInsteadOfThrowingOrLogging(string defect)
        {
            var root = JObject.Parse(TestFiles.Read(Day1Fixtures.CanonicalContentPath));
            root.Remove("customer");
            var json = defect == "blank" ? " \r\n " :
                defect == "malformed" ? "{\"customer\":" : root.ToString(Formatting.None);
            var asset = Asset(json, "day2");

            Reject(new[] { asset }, 2);

            Assert.That(asset.text, Is.EqualTo(json));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SessionSchemaMismatch_RejectsBothCachedAndLaterContentWithoutRewritingSchemas()
        {
            var sessionSchema = firstNight.saveSchemaVersion + 1;
            Assert.That(DayNightContentResolver.TryResolve(firstNight, null, 1,
                sessionSchema, out var firstResolved, out var firstError), Is.False);
            AssertFailure(1, firstResolved, firstError);
            Assert.That(firstNight.saveSchemaVersion, Is.EqualTo(Day1Fixtures.CanonicalSaveSchemaVersion));

            var root = JObject.Parse(TestFiles.Read(Day1Fixtures.CanonicalContentPath));
            root["saveSchemaVersion"] = sessionSchema;
            var asset = Asset(root.ToString(Formatting.None), "day2");
            var text = asset.text;
            Reject(new[] { asset }, 2);
            Assert.That(asset.text, Is.EqualTo(text));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void InvalidBoundsOrMissingFirstNight_ReturnNullAndNameTheTargetNight()
        {
            Reject(null, 0);
            Reject(new[] { SyntheticNight(2), SyntheticNight(3), SyntheticNight(4) }, 5);
            Assert.That(DayNightContentResolver.TryResolve(null,
                new[] { SyntheticNight(2) }, 2, firstNight.saveSchemaVersion,
                out var resolved, out var error), Is.False);
            AssertFailure(2, resolved, error);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AdvancePolicy_RequiresOnlyTheContentBackroomGateSnapshotAndIncomingContent()
        {
            var snapshot = Day1Fixtures.CreateCompleteDay().Snapshot;
            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, snapshot, true), Is.False,
                "canonical Day 1 has no gate");
            firstNight.gate = new GateContent { title = "t", description = "d", next = "经营" };
            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, snapshot, true), Is.True);
            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, snapshot, false), Is.False);
            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, null, true), Is.False);
            Assert.That(DayNightAdvancePolicy.CanAdvance(null, snapshot, true), Is.False);
            firstNight.backroom = null;
            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, snapshot, true), Is.False);
        }

        [Test]
        public void IncomingGate_AllowsCanonicalFirstNightAndRequiresResolvedTarget()
        {
            var snapshot = Day1Fixtures.CreateCompleteDay().Snapshot;
            var incoming = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"),
                DayContentShape.ForDay(2));
            Assert.That(firstNight.gate, Is.Null);
            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, snapshot, true, incoming.gate), Is.True);
            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, snapshot, false, incoming.gate), Is.False);
            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, snapshot, true, null), Is.False);
            Assert.That(firstNight.gate, Is.Null);
        }

        [Test]
        public void AdvancePolicy_LeavesPhaseJournalAndLastNightLegalityToTheFlow()
        {
            firstNight.gate = new GateContent { title = "t", description = "d", next = "经营" };
            var snapshot = Day1Fixtures.CreateFlow().Snapshot;
            snapshot.day = 4;
            var before = JsonUtility.ToJson(snapshot);
            var contentBefore = JsonUtility.ToJson(firstNight);

            Assert.That(DayNightAdvancePolicy.CanAdvance(firstNight, snapshot, true), Is.True,
                "this integration policy must not duplicate the flow's command guards");

            Assert.That(snapshot.Phase, Is.EqualTo(Day1Phase.Intro));
            Assert.That(snapshot.JournalSaved, Is.False);
            Assert.That(JsonUtility.ToJson(snapshot), Is.EqualTo(before));
            Assert.That(JsonUtility.ToJson(firstNight), Is.EqualTo(contentBefore));
            LogAssert.NoUnexpectedReceived();
        }

        private void Reject(TextAsset[] slots, int night)
        {
            Day1Content resolved = firstNight;
            string error = "stale output";
            var before = JsonUtility.ToJson(firstNight);
            Assert.That(DayNightContentResolver.TryResolve(firstNight, slots, night,
                firstNight.saveSchemaVersion, out resolved, out error), Is.False);
            AssertFailure(night, resolved, error);
            Assert.That(JsonUtility.ToJson(firstNight), Is.EqualTo(before));
        }

        private static void AssertFailure(int night, Day1Content resolved, string error)
        {
            Assert.That(resolved, Is.Null, "rejection must clear any stale output");
            Assert.That(error, Is.Not.Null.And.Not.Empty);
            Assert.That(error, Does.Match(@"(?i)\bnight\s*[:=]?\s*" +
                night.ToString(CultureInfo.InvariantCulture) + @"\b"));
            foreach (var character in error)
            {
                Assert.That((int)character, Is.LessThanOrEqualTo(127),
                    "resolver diagnostics are required to remain ASCII");
            }
        }

        private TextAsset SyntheticNight(int night)
        {
            // In-memory test content only. No later-night files or deployed-content claim.
            var root = JObject.Parse(TestFiles.Read(Day1Fixtures.CanonicalContentPath));
            root["title"] = "SYNTHETIC-NIGHT-" + night;
            root["customer"]["id"] = "synthetic-customer-" + night;
            root["customer"]["initial"]["trust"] = 20 + night;
            root["introLines"] = new JArray(((JArray)root["introLines"])[0].DeepClone());
            var asset = Asset(root.ToString(Formatting.None), "day" + night);
            Day1ContentLoader.Load(asset.text, DayContentShape.Undeclared(night));
            return asset;
        }

        private TextAsset Asset(string json, string name)
        {
            var asset = new TextAsset(json) { name = name };
            assets.Add(asset);
            return asset;
        }
    }
}
