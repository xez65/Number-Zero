using System;
using System.Collections.Generic;
using System.Reflection;
using NeonTeahouse.Content;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The one mapping rule between how a content file names its pictures ("assets/background/...",
    /// the web prototype's spelling) and where this build keeps them
    /// ("Assets/NeonTeahouse/Art/Day3/background/..."). Spec 3.6's import scope and spec 3.1's
    /// content-driven builder both read this, so the rule exists once or it exists wrongly.
    ///
    /// Row 3 is the Day 1 no-change gate for task 21: the expected strings there are the literals
    /// Day1SceneBuilder hard-codes today, written out rather than imported, so a builder that starts
    /// reading the content file cannot quietly aim at a different file.
    /// </summary>
    public sealed class DayArtPathsTests
    {
        [Test]
        public void ThePerNightSlots_AreExactlyTheArtKeysContentNames()
        {
            var declared = new List<string>();
            foreach (var field in typeof(DayArtContent).GetFields(BindingFlags.Public |
                         BindingFlags.Instance))
            {
                if (field.FieldType == typeof(string) &&
                    !field.Name.EndsWith("Alt", StringComparison.Ordinal))
                {
                    declared.Add(field.Name);
                }
            }

            Assert.That(
                DayArtPaths.PerNightSlots,
                Is.EquivalentTo(declared),
                "art has four picture keys and four Alt keys; if a fifth picture appears in the "
                + "content model this class has to know its folder, and that is a decision, not a "
                + "default");
        }

        [Test]
        public void NightRoot_FansOutAcrossTheFourNights()
        {
            Assert.That(DayArtPaths.NightRoot(1), Is.EqualTo("Assets/NeonTeahouse/Art/Day1/"));
            Assert.That(DayArtPaths.NightRoot(2), Is.EqualTo("Assets/NeonTeahouse/Art/Day2/"));
            Assert.That(DayArtPaths.NightRoot(4), Is.EqualTo("Assets/NeonTeahouse/Art/Day4/"));

            foreach (var impossible in new[] { 0, -1, 5, 99 })
            {
                Assert.That(
                    () => DayArtPaths.NightRoot(impossible),
                    Throws.ArgumentException,
                    "night " + impossible + " is not a night this campaign can reach, so naming an "
                    + "art root for it would be inventing a folder");
            }
        }

        [Test]
        public void DayOneMapsEveryArtKeyOntoTheFileThisBuildAlreadyLoads()
        {
            var content = Day1ContentLoader.Load(
                TestFiles.Read(Day1Fixtures.CanonicalContentPath));

            Assert.That(
                Map(1, content.art.background),
                Is.EqualTo("Assets/NeonTeahouse/Art/Day1/background/day1-ciensi-memory.png"));
            Assert.That(
                Map(1, content.art.evidence),
                Is.EqualTo("Assets/NeonTeahouse/Art/Day1/evidence/day1-evidence.png"));
            Assert.That(
                Map(1, content.art.journal),
                Is.EqualTo("Assets/NeonTeahouse/Art/Day1/journal/day1.png"));
            Assert.That(
                Map(1, content.art.transition),
                Is.EqualTo("Assets/NeonTeahouse/Art/Day1/transition/day1.png"));
        }

        [Test]
        public void SharedTeaArt_IgnoresWhichNightIsAsking()
        {
            Assert.That(
                Map(1, "assets/tea/base-longjing.png"),
                Is.EqualTo("Assets/NeonTeahouse/Art/Day1/tea/base-longjing.png"));
            Assert.That(
                Map(3, "assets/tea/base-longjing.png"),
                Is.EqualTo("Assets/NeonTeahouse/Art/Day1/tea/base-longjing.png"),
                "the tea shelf is the shop's furniture, not a night's scenery; a third night does "
                + "not get its own copy of the same 13 cups");
        }

        [Test]
        public void APathThatNamesNoKnownSlot_IsNotGuessedAt()
        {
            foreach (var web in new[]
            {
                null, "", "day1.png", "assets/day1.png", "assets/character/suyo.png",
                "assets/ui/action-button-normal.png", "Assets/NeonTeahouse/Art/Day1/ui/x.png",
                "tea/base-longjing.png"
            })
            {
                string mapped;
                Assert.That(
                    DayArtPaths.TryMapWebPath(1, web, out mapped),
                    Is.False,
                    "\"" + web + "\" is not a slot this rule knows");
                Assert.That(mapped, Is.Null,
                    "a refused mapping must not leave a half-built path behind");
            }
        }

        [Test]
        public void AWebPathThatEscapesItsSlotFolder_IsRefused()
        {
            foreach (var web in new[]
            {
                "assets/background/../../Day2/day2-x.png",
                "assets/background/../tea/base-black.png",
                "assets/background/sub/dir/x.png",
                "assets/background/sub\\x.png",
                "assets/background/\\x.png",
                "assets/background/C:x.png",
                "assets/tea/cup.png:stream",
                "assets//x.png",
                "assets/background/",
                "assets/../../outside.png"
            })
            {
                string mapped;
                Assert.That(
                    DayArtPaths.TryMapWebPath(1, web, out mapped),
                    Is.False,
                    "content is data; a path that walks out of its slot folder would let a data file "
                    + "point at anything on disk (" + web + ")");
            }
        }

        [Test]
        public void EveryNightAndSlotPair_LandsInsideThatNightsRoot()
        {
            foreach (var day in new[] { 1, 2, 3, 4 })
            {
                foreach (var slot in DayArtPaths.PerNightSlots)
                {
                    var file = "assets/" + slot + "/day" + day + "-x.png";
                    string mapped;
                    Assert.That(DayArtPaths.TryMapWebPath(day, file, out mapped), Is.True, file);
                    Assert.That(mapped, Does.StartWith(DayArtPaths.NightRoot(day)), file);
                    Assert.That(mapped, Does.EndWith("/day" + day + "-x.png"), file);
                    Assert.That(mapped.Split('/').Length, Is.EqualTo(6),
                        "Assets/NeonTeahouse/Art/DayN/slot/file.png is five separators; more means "
                        + "the rule stopped being one folder deep");
                }
            }

            string refused;
            Assert.That(
                DayArtPaths.TryMapWebPath(9, "assets/background/day9-x.png", out refused),
                Is.False,
                "a night outside the campaign has no folder to name");
        }

        private static string Map(int day, string webPath)
        {
            string mapped;
            Assert.That(
                DayArtPaths.TryMapWebPath(day, webPath, out mapped),
                Is.True,
                "expected " + webPath + " to map");
            return mapped;
        }
    }
}
