using System.Linq;
using NeonTeahouse.Content;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The one new logic unit this batch adds, and the face G7 can be tested through.
    /// The rule is quoted from main_extended.js:143-146, where matchesCondition reads the flag and
    /// compares it - guard :144, equality :145, and matchingEntries at :148-150 is only the
    /// filter that calls it: no when means always, a when means the flag's stored value must equal
    /// the expected one, and a flag nobody has written yet matches nothing. One Test attribute per
    /// rule rather than a TestCase table, so a red line names the rule that broke; Day 2's four
    /// conditions and Day 4's ten are more cases in this same shape, not new rows on a table.
    /// </summary>
    public sealed class DayLineSelectorTests
    {
        private static ConditionalDialogueLine Row(
            string text,
            string flag,
            string equals)
        {
            return new ConditionalDialogueLine
            {
                speaker = "旁白",
                text = text,
                whenFlag = flag,
                whenEquals = equals
            };
        }

        [Test]
        public void NullRows_SelectToEmpty()
        {
            Assert.That(
                DayLineSelector.Select(null, new ChoiceFlagState()).Count,
                Is.EqualTo(0));
        }

        [Test]
        public void UnconditionalRows_AlwaysPass()
        {
            var rows = new[] { Row("A", null, null), Row("B", null, null) };

            Assert.That(
                DayLineSelector.Select(rows, new ChoiceFlagState())
                    .Select(line => line.text),
                Is.EqualTo(new[] { "A", "B" }));
        }

        [Test]
        public void ConditionOnAnUnwrittenFlag_Fails()
        {
            var rows = new[] { Row("A", "day1_preservation", "variants") };

            Assert.That(
                DayLineSelector.Select(rows, new ChoiceFlagState()).Count,
                Is.EqualTo(0));
        }

        [Test]
        public void MatchingStringFlag_Survives()
        {
            var flags = new ChoiceFlagState();
            flags.Set("day1_preservation", "variants");
            var rows = new[]
            {
                Row("variants", "day1_preservation", "variants"),
                Row("consent", "day1_preservation", "consent")
            };

            Assert.That(
                DayLineSelector.Select(rows, flags).Select(line => line.text),
                Is.EqualTo(new[] { "variants" }));
        }

        [Test]
        public void MatchingBooleanFlag_SurvivesOnTheNormalisedWord()
        {
            var flags = new ChoiceFlagState();
            flags.Set("tomori_accountability", "true");
            var rows = new[] { Row("A", "tomori_accountability", "true") };

            Assert.That(
                DayLineSelector.Select(rows, flags).Select(line => line.text),
                Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void Selection_KeepsTheWrittenOrderOfTheSurvivingRows()
        {
            var flags = new ChoiceFlagState();
            flags.Set("letter_status", "waiting");
            var rows = new[]
            {
                Row("kept", "letter_status", "kept"),
                Row("plain", null, null),
                Row("waiting", "letter_status", "waiting")
            };

            Assert.That(
                DayLineSelector.Select(rows, flags).Select(line => line.text),
                Is.EqualTo(new[] { "plain", "waiting" }));
        }

        [Test]
        public void NullFlags_BeatsNothingButPassesUnconditionalRows()
        {
            var rows = new[]
            {
                Row("A", null, null),
                Row("B", "day1_preservation", "variants")
            };

            Assert.That(
                DayLineSelector.Select(rows, null).Select(line => line.text),
                Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void SelectWithSource_PreservesOriginalWrittenIndexWhenEarlierRowIsFiltered()
        {
            var flags = new ChoiceFlagState();
            flags.Set("letter_status", "waiting");
            var rows = new[]
            {
                Row("filtered", "letter_status", "kept"),
                Row("waiting", null, null)
            };

            var selected = DayLineSelector.SelectWithSource(rows, flags);

            Assert.That(selected.Count, Is.EqualTo(1));
            Assert.That(selected[0].SourceIndex, Is.EqualTo(1));
            Assert.That(selected[0].Line.text, Is.EqualTo("waiting"));
        }

        [Test]
        public void SelectWithSource_NullAndFilteredRowsDoNotRenumberSurvivors()
        {
            var flags = new ChoiceFlagState();
            flags.Set("letter_status", "waiting");
            var rows = new[]
            {
                null,
                Row("filtered", "letter_status", "kept"),
                Row("plain", null, null),
                Row("waiting", "letter_status", "waiting"),
                null,
                Row("unwritten", "day1_preservation", "variants"),
                Row("last", null, null)
            };

            var selected = DayLineSelector.SelectWithSource(rows, flags);

            Assert.That(selected.Select(row => row.SourceIndex), Is.EqualTo(new[] { 2, 3, 6 }));
            Assert.That(selected.Select(row => row.Line.text), Is.EqualTo(new[] { "plain", "waiting", "last" }));
            foreach (var row in selected)
            {
                Assert.That(row.Line, Is.Not.SameAs(rows[row.SourceIndex]));
                Assert.That(row.Line.speaker, Is.EqualTo(rows[row.SourceIndex].speaker));
            }
        }

        [Test]
        public void FlattenedVariants_PutTheirLinesInWrittenOrder()
        {
            var flags = new ChoiceFlagState();
            flags.Set("letter_status", "kept");
            var variants = new[]
            {
                new DepartureVariant
                {
                    whenFlag = "letter_status",
                    whenEquals = "waiting",
                    lines = new[] { new DialogueLine { speaker = "绘里", text = "W" } }
                },
                new DepartureVariant
                {
                    whenFlag = "letter_status",
                    whenEquals = "kept",
                    lines = new[]
                    {
                        new DialogueLine { speaker = "绘里", text = "K1" },
                        new DialogueLine { speaker = "绘里", text = "K2" }
                    }
                }
            };

            Assert.That(
                DayLineSelector.FlattenVariants(variants, flags).Select(line => line.text),
                Is.EqualTo(new[] { "K1", "K2" }));
        }

        [Test]
        public void FlattenedVariants_AreSafeWithNoVariants()
        {
            Assert.That(
                DayLineSelector.FlattenVariants(null, new ChoiceFlagState()).Count,
                Is.EqualTo(0));
        }

        // Pins the difference plan step 5 registers: Select copies at DayLineSelector.cs:46-50, so
        // the line it returns is never the row it came from, while FlattenVariants passes the
        // variant's own line reference through at DayLineSelector.cs:92. This is a pin of current
        // behaviour, not a demand that the two paths converge - deferring that to Stage 13 was
        // asked in plan-drift-stage12.txt entry 7 section 5 and decided in entry 8 sections 2/6.
        [Test]
        public void Select_Copies_FlattenVariants_PassesThrough()
        {
            var flags = new ChoiceFlagState();
            flags.Set("letter_status", "kept");
            // The row's text deliberately differs from the flag value it matches on, so a copy that
            // reached for the wrong field could not pass the assertions below.
            var rows = new[] { Row("row body", "letter_status", "kept") };
            var variantLine = new DialogueLine { speaker = "Eri", text = "K1" };
            var variants = new[]
            {
                new DepartureVariant
                {
                    whenFlag = "letter_status",
                    whenEquals = "kept",
                    lines = new[] { variantLine }
                }
            };

            var selected = DayLineSelector.Select(rows, flags);
            var flattened = DayLineSelector.FlattenVariants(variants, flags);

            Assert.That(
                selected.Count,
                Is.EqualTo(1));
            Assert.That(
                selected[0],
                Is.Not.SameAs(rows[0]));
            Assert.That(
                selected[0].speaker,
                Is.EqualTo(rows[0].speaker));
            Assert.That(
                selected[0].text,
                Is.EqualTo(rows[0].text));
            Assert.That(
                flattened.Count,
                Is.EqualTo(1));
            Assert.That(
                flattened[0],
                Is.SameAs(variantLine));
        }
    }
}
