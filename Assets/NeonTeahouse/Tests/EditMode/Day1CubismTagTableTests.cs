using NeonTeahouse.UI;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The Cubism half of the tag vocabulary, read off the shipped model3.json. The two counts are
    /// measured readings (2026-09-25, tmp/stage12-multi-day-base-20260925/
    /// tag-namespace-crosscheck-stage12-plan.txt) and they are pinned here precisely because the
    /// coverage test in task 18 asks this table whether a tag exists: a table that silently stopped
    /// reading one of the 397 would turn a real asset into a reported gap.
    /// </summary>
    public sealed class Day1CubismTagTableTests
    {
        private const string Model3Path =
            "Assets/Live2D/Models/FengChuanXiang/FengChuanXiang.model3.json";

        /// <summary>
        /// The four motion tags the Day 1 bake already carries (the same list task 14 asserts on the
        /// frame side, in the same order), which the crosscheck measured as resolvable on BOTH
        /// backends. They are the proof that the two namespaces meet in the middle at all.
        /// </summary>
        private static readonly string[] Day1MotionTags =
        {
            "soyo_idle01", "soyo_thinking01", "soyo_odoodo01", "soyo_bye01",
        };

        private static CubismTagTable Build(string json)
        {
            string error;
            CubismTagTable table;
            Assert.That(
                CubismTagTable.TryBuild(json, out table, out error),
                Is.True,
                "TryBuild failed: " + error);
            return table;
        }

        private static CubismTagTable ShippedTable()
        {
            return Build(TestFiles.Read(Model3Path));
        }

        [Test]
        public void TheShippedModel3_DeclaresTheMeasuredTagNamespace()
        {
            var table = ShippedTable();

            Assert.That(table.MotionTagCount, Is.EqualTo(397),
                "The shipped model3 must expose 397 motion tags via group key fallback.");
            Assert.That(table.ExpressionTagCount, Is.EqualTo(218),
                "The shipped model3 must expose 218 expression Names.");

            foreach (var tag in new[] { "soyo_smile01", "soyo_idle01", "tomori_sing01" })
            {
                Assert.That(table.HasMotion(tag), Is.True,
                    "The shipped model3 must declare this overlapping motion tag: " + tag);
                Assert.That(table.HasExpression(tag), Is.True,
                    "The shipped model3 must declare this overlapping expression Name: " + tag);
            }
        }

        [Test]
        public void TheSixTagsDay1AlreadyBakes_ResolveOnThisSideToo()
        {
            var table = ShippedTable();

            foreach (var tag in Day1MotionTags)
            {
                Assert.That(table.HasMotion(tag), Is.True, tag);
                Assert.That(table.HasTag(tag), Is.True, tag);
            }

            Assert.That(table.HasExpression("soyo_smile01"), Is.True);
            Assert.That(table.HasExpression("soyo_odoodo01"), Is.True);
        }

        [Test]
        public void AnExpressionWrittenAsABakeDirectory_StillResolves()
        {
            // The extraction leg copies tags out of the web's file names, and the bake stores an
            // expression as exp_<Name>. Both spellings have to answer for the same expression.
            var table = ShippedTable();

            Assert.That(table.HasExpression("exp_soyo_smile01"), Is.True);
            Assert.That(
                CubismTagTable.StripExpressionPrefix("exp_soyo_smile01"),
                Is.EqualTo("soyo_smile01"));
            Assert.That(
                CubismTagTable.StripExpressionPrefix("soyo_smile01"),
                Is.EqualTo("soyo_smile01"),
                "stripping is idempotent, not a rename");
            Assert.That(CubismTagTable.StripExpressionPrefix(null), Is.Null);
        }

        [Test]
        public void TheTwoKindsStayApart()
        {
            var table = Build(
                "{\"FileReferences\":{\"Motions\":{" +
                "\"MotionGroup\":[{\"Id\":\"motion_only\"}]," +
                "\"SharedGroup\":[{\"Id\":\"shared_tag\"}]}," +
                "\"Expressions\":[{\"Name\":\"expression_only\"},{\"Name\":\"shared_tag\"}]}}");

            Assert.That(table.HasMotion("motion_only"), Is.True,
                "The motion-only Id must resolve as a motion.");
            Assert.That(table.HasExpression("motion_only"), Is.False,
                "A motion-only Id must not create an expression Name.");
            Assert.That(table.HasMotion("expression_only"), Is.False,
                "An expression-only Name must not create a motion tag.");
            Assert.That(table.HasExpression("expression_only"), Is.True,
                "The expression-only Name must resolve as an expression.");
            Assert.That(table.HasMotion("shared_tag"), Is.True,
                "The shared tag must resolve independently as a motion.");
            Assert.That(table.HasExpression("shared_tag"), Is.True,
                "The shared tag must resolve independently as an expression.");
            Assert.That(table.HasMotion("MotionGroup"), Is.False,
                "A declared motion Id must take priority over its different group key.");
            Assert.That(table.HasMotion("SharedGroup"), Is.False,
                "A shared motion Id must take priority over its different group key.");
        }

        [Test]
        public void UnknownEmptyAndNullTags_AnswerFalse_AndNeverThrow()
        {
            var table = ShippedTable();

            Assert.That(table.HasMotion("stage12_nonexistent_tag"), Is.False,
                "An unknown tag must not resolve as a motion.");
            Assert.That(table.HasExpression("stage12_nonexistent_tag"), Is.False,
                "An unknown tag must not resolve as an expression.");
            Assert.That(table.HasTag("stage12_nonexistent_tag"), Is.False,
                "An unknown tag must not resolve in either namespace.");
            Assert.That(table.HasMotion(null), Is.False,
                "A null tag must not resolve as a motion.");
            Assert.That(table.HasMotion(string.Empty), Is.False,
                "An empty tag must not resolve as a motion.");
            Assert.That(table.HasExpression(null), Is.False,
                "A null tag must not resolve as an expression.");
            Assert.That(table.HasExpression(string.Empty), Is.False,
                "An empty tag must not resolve as an expression.");
            Assert.That(table.HasTag(null), Is.False,
                "A null tag must not resolve in either namespace.");
            Assert.That(table.HasTag(string.Empty), Is.False,
                "An empty tag must not resolve in either namespace.");
        }

        [Test]
        public void UnparseableJson_IsAnErrorAndNotAnException()
        {
            CubismTagTable table;
            string error;

            Assert.That(
                CubismTagTable.TryBuild("{ not json", out table, out error),
                Is.False);
            Assert.That(table, Is.Null);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void AMissingMotionsBlock_IsReportedByName()
        {
            CubismTagTable table;
            string error;

            Assert.That(
                CubismTagTable.TryBuild(
                    "{\"Version\":\"R3.2\",\"FileReferences\":{\"Moc\":\"x.moc3\"}}",
                    out table,
                    out error),
                Is.False,
                "Motions is the block the tag seam is about, so its absence is a failure rather " +
                "than an empty table");
            Assert.That(error, Does.Contain("Motions"));

            Assert.That(
                CubismTagTable.TryBuild("{}", out table, out error),
                Is.False);
            Assert.That(error, Does.Contain("FileReferences"));
        }

        [Test]
        public void ExpressionsAreOptional_WhenMotionsAreThere()
        {
            // The shipped file has 218, but a model3.json is still valid without the block, and a
            // table that threw here would take the motion tags down with it.
            var table = Build(
                "{\"FileReferences\":{\"Motions\":{\"Idle\":" +
                "[{\"Id\":\"soyo_idle01\"}]}}}");

            Assert.That(table.MotionTagCount, Is.EqualTo(1));
            Assert.That(table.ExpressionTagCount, Is.EqualTo(0));
            Assert.That(table.HasMotion("soyo_idle01"), Is.True);
        }

        [Test]
        public void AnItemWithoutAnId_FallsBackToItsGroupKey_AndAFilePathIsNeverAKey()
        {
            var table = Build(
                "{\"FileReferences\":{\"Motions\":{" +
                "\"Anon_Wait\":[{\"FilePath\":\"Motions/anon/wait01.motion3.json\"}]}}}");

            Assert.That(table.HasMotion("Anon_Wait"), Is.True);
            Assert.That(table.HasMotion("wait01"), Is.False);
            Assert.That(
                table.MotionTagCount,
                Is.EqualTo(1),
                "one group, one tag - the fallback adds the key only when no item carried an Id");

            Assert.That(
                ShippedTable().MotionTagCount,
                Is.EqualTo(397),
                "The shipped file has no item Id values; group key fallback produces " +
                "all 397 motion tags.");
        }
    }
}
