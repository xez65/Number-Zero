using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NUnit.Framework;
using System.IO;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// spec 3.8's global switch, carried on the settings block the D8 batch already persists.
    ///
    /// It is a settings field and not a snapshot field because spec 3.2 froze saveSchemaVersion at
    /// the web's number and spec 3.8 says "不加存档字段、不动 saveSchemaVersion" for this switch:
    /// the settings block is the one place in this save that already knows how to backfill a
    /// member an older file never wrote (JsonDay1SaveStore's ValidateSettingsBlock treats an
    /// absent block, and an absent switch, as legal).
    /// </summary>
    public sealed class Day1PresenterModeTests
    {
        private string directory;
        private string path;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "presenter-mode-" + Path.GetRandomFileName());
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "neon-teahouse-day1-save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        private static Day1Content Content()
        {
            return Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
        }

        [Test]
        public void DefaultsToTheFrameRoute_TheWayTodayBoots()
        {
            Assert.That(new Day1Settings().PresenterMode, Is.EqualTo(PresenterMode.FramePrimary));
        }

        [Test]
        public void SameAs_ReadsTheModeAsPartOfTheSettings()
        {
            var first = new Day1Settings();
            var second = first.Clone();
            second.presenterMode = PresenterMode.CubismPrimary;

            Assert.That(first.SameAs(second), Is.False);
        }

        [Test]
        public void UpdateSettings_KeepsTheThreeArgumentFormAndItsMeaning()
        {
            // What this case pins is the reachable factory's shape: the block it builds carries
            // the frame default, because it has no route argument at all. The factory's own doc
            // documents what that means the moment a control starts picking a route.
            var command = Day1Command.UpdateSettings(true, true, 0.5f);

            Assert.That(command.Settings.PresenterMode, Is.EqualTo(PresenterMode.FramePrimary));
        }

        [Test]
        public void FourArgumentForm_CarriesTheRoute()
        {
            var command = Day1Command.UpdateSettings(
                true, true, 0.5f, PresenterMode.StaticOnly);

            Assert.That(command.Settings.PresenterMode, Is.EqualTo(PresenterMode.StaticOnly));
        }

        [Test]
        public void ACleanBlock_NormaliseReportsNoChange()
        {
            // The unknown-number case below pins the True side. Without this one, a Normalise that
            // flagged every load as repaired - and so reported a clean save as a fixed one -
            // would stay green.
            Assert.That(
                new Day1Settings().Normalise(),
                Is.False,
                TestContext.CurrentContext.Test.Name);
        }

        [Test]
        public void AnUnknownStoredNumber_NormalisesBackToTheFrameRoute()
        {
            var settings = new Day1Settings { presenterMode = (PresenterMode)99 };

            Assert.That(
                settings.Normalise(),
                Is.True,
                "the route is the only field here that needs folding.");
            Assert.That(settings.PresenterMode, Is.EqualTo(PresenterMode.FramePrimary));
        }

        [Test]
        public void ASaveWithoutTheField_LoadsAsTheFrameRoute()
        {
            // Two corrections to how this case builds its bytes, neither about what it asserts.
            // The green-t9a reading was "Failed to load save: JSON parse error: Missing a comma
            // or '}' after an object member.", which is the first one below:
            //   1. the cut. presenterMode is a member INSIDE the settings block, and the settings
            //      block is not the tail of the snapshot (todayRecipe and the campaign members
            //      follow it), so IndexOf + Substring + "}" closed the settings object and left
            //      the root open. The bytes an older build wrote are today's bytes with this one
            //      member removed and nothing else touched, so the member is removed.
            //   2. schema. new Day1Snapshot() does carry 1 while day1.json declares 2, but that
            //      is not what stops this path: TryLoad reads the settings block out of the raw
            //      JSON first and only compares loaded.Schema afterwards, so a bad route member is
            //      refused by ValidateSettingsBlock either way.
            var snapshot = new Day1Snapshot { schema = Day1Fixtures.CanonicalSaveSchemaVersion };
            var written = JsonUtility.ToJson(snapshot);
            var member = ",\"presenterMode\":" + (int)PresenterMode.FramePrimary;
            Assert.That(
                written.IndexOf(member, System.StringComparison.Ordinal),
                Is.GreaterThan(0),
                "precondition: this build writes the member the older file never did.");
            var legacy = written.Replace(member, "");

            File.WriteAllText(path, legacy);
            var store = new JsonDay1SaveStore(path, Content().saveSchemaVersion);

            Assert.That(store.TryLoad(out var restored, out var error), Is.True, error);
            Assert.That(restored.Settings.PresenterMode, Is.EqualTo(PresenterMode.FramePrimary));
        }

        [Test]
        public void ADozensValuedField_IsRefusedTheWayASwitchOfStringIs()
        {
            var editedJson = JsonUtility.ToJson(
                new Day1Snapshot { schema = Day1Fixtures.CanonicalSaveSchemaVersion })
                .Replace("\"presenterMode\":0", "\"presenterMode\":\"frames\"");
            File.WriteAllText(path, editedJson);
            var store = new JsonDay1SaveStore(path, Content().saveSchemaVersion);

            Assert.That(
                store.TryLoad(out _, out var error),
                Is.False,
                "a string where a small integer belongs must not be backfilled in silence");
            StringAssert.Contains("presenterMode", error);
        }

        [Test]
        public void ANumberOutsideTheEnum_IsRefused()
        {
            var editedJson = JsonUtility.ToJson(
                new Day1Snapshot { schema = Day1Fixtures.CanonicalSaveSchemaVersion })
                .Replace("\"presenterMode\":0", "\"presenterMode\":7");
            File.WriteAllText(path, editedJson);
            var store = new JsonDay1SaveStore(path, Content().saveSchemaVersion);

            Assert.That(
                store.TryLoad(out _, out var error),
                Is.False,
                "a number with no tier behind it must be refused, not read as a route");
            StringAssert.Contains("presenterMode", error);
        }
    }
}
