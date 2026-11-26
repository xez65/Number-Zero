using System.Collections.Generic;
using NeonTeahouse.Content;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The annotation layer's parse contract (spec 3.8 ruling 1). Two things this suite insists on
    /// that a JsonUtility call alone would not: the day a table declares has to agree with the file
    /// it was read from, and a lineKey has to name one of the six approved blocks with indices that
    /// actually exist in the content file. The second one is what keeps the annotation layer from
    /// becoming a comment nobody can check - a cue pointing past the end of its block would
    /// otherwise only show up as a line that never gets its gesture.
    /// </summary>
    public sealed class Day1CueTableTests
    {
        private const string Asset = "day2.cues";

        private static Day1CueTable Table(string cuesJson)
        {
            return Day1CueTable.Load(Asset, "{\"schemaVersion\":1,\"day\":2,\"cues\":" +
                cuesJson + "}");
        }

        /// <summary>
        /// One cue object, spelled the way the shipped files will spell it. Omitted tags are left out
        /// rather than written empty, because "no gesture for this line" and "an empty gesture tag"
        /// must not be the same bytes.
        /// </summary>
        private static string Row(string lineKey, string gesture = null,
            string expression = null, string note = null)
        {
            var fields = new List<string> { "\"lineKey\":\"" + lineKey + "\"" };
            if (gesture != null)
            {
                fields.Add("\"gestureTag\":\"" + gesture + "\"");
            }

            if (expression != null)
            {
                fields.Add("\"expressionTag\":\"" + expression + "\"");
            }

            if (note != null)
            {
                fields.Add("\"note\":\"" + note + "\"");
            }

            return "{" + string.Join(",", fields) + "}";
        }

        private static string Rows(params string[] rows)
        {
            return "[" + string.Join(",", rows) + "]";
        }

        [Test]
        public void ALegalTable_AnswersByLineKeyAndKeepsEveryField()
        {
            var table = Table(Rows(
                Row("2.intro.0", "soyo_thinking01", "soyo_smile01", "beat: she is asked twice"),
                Row("2.departureVariant.1.2", "soyo_bye01"),
                Row("2.identityReveal.0", null, "soyo_serious03")));

            Assert.That(table.Day, Is.EqualTo(2));
            Assert.That(table.Count, Is.EqualTo(3));
            Assert.That(table.AssetName, Is.EqualTo(Asset));

            DayCueEntry cue;
            Assert.That(table.TryGet("2.departureVariant.1.2", out cue), Is.True);
            Assert.That(cue.gestureTag, Is.EqualTo("soyo_bye01"));
            Assert.That(cue.expressionTag, Is.Null);
            Assert.That(cue.HasGesture, Is.True);
            Assert.That(cue.HasExpression, Is.False);

            Assert.That(table.TryGet("2.identityReveal.0", out cue), Is.True);
            Assert.That(cue.HasGesture, Is.False);
            Assert.That(cue.HasExpression, Is.True);

            Assert.That(table.TryGet("2.intro.1", out cue), Is.False,
                "a line nobody annotated is the normal case, not an error: the row plays with the "
                + "phase default the presenter already applies");
            Assert.That(table.TryGet("2.intro.0", out cue), Is.True);
            Assert.That(cue.note, Is.EqualTo("beat: she is asked twice"));
        }

        [Test]
        public void TheSchemaVersion_HasToBeTheOneThisBuildReads()
        {
            Assert.That(
                () => Day1CueTable.Load(Asset,
                    "{\"schemaVersion\":2,\"day\":2,\"cues\":[]}"),
                Throws.TypeOf<ContentValidationException>().With.Message.Contains("schemaVersion"));
            Assert.That(
                () => Day1CueTable.Load(Asset, "{\"day\":2,\"cues\":[]}"),
                Throws.TypeOf<ContentValidationException>().With.Message.Contains("schemaVersion"),
                "JsonUtility would read a missing number as 0 and a string as 0 too, so presence is "
                + "checked on the raw shape exactly as the content loader checks storyVersion");
        }

        [Test]
        public void ATableWhoseDayContradictsItsFileName_IsRefused()
        {
            Assert.That(
                () => Day1CueTable.Load("day3.cues",
                    "{\"schemaVersion\":1,\"day\":2,\"cues\":[]}"),
                Throws.TypeOf<ContentValidationException>().With.Message.Contains("day3"),
                "the two readings of which night this table belongs to have to agree, or a file "
                + "renamed during extraction would annotate the wrong day's lines");
        }

        [TestCase("day0.cues")]
        [TestCase("day00.cues")]
        public void AZeroDayFileName_IsReportedAsContentValidationError(string assetName)
        {
            var error = Assert.Throws<ContentValidationException>(
                () => Day1CueTable.Load(assetName,
                    "{\"schemaVersion\":1,\"day\":2,\"cues\":[]}"));

            Assert.That(error.Message, Does.Contain(assetName));
            Assert.That(error.InnerException, Is.TypeOf<System.ArgumentException>());
        }

        [Test]
        public void ARowNamingAnotherDaysLine_IsRefused()
        {
            Assert.That(
                () => Table(Rows(Row("3.intro.0", "soyo_idle01"))),
                Throws.TypeOf<ContentValidationException>().With.Message.Contains("3.intro.0"),
                "the key starts with a day number, so a row can disagree with the table that holds "
                + "it; a day2 table with one day3 row would otherwise hand Stage 13 a cue that "
                + "never matches a line, with nothing to point at");
        }

        [Test]
        public void ATableForANightOutsideTheFour_IsRefused()
        {
            Assert.That(
                () => Day1CueTable.Load("day5.cues",
                    "{\"schemaVersion\":1,\"day\":5,\"cues\":[]}"),
                Throws.TypeOf<ContentValidationException>().With.Message.Contains("between"));
        }

        [Test]
        public void TheCuesArray_IsRequiredButMayBeEmpty()
        {
            Assert.That(
                () => Day1CueTable.Load(Asset, "{\"schemaVersion\":1,\"day\":2}"),
                Throws.TypeOf<ContentValidationException>().With.Message.Contains("cues"));

            var empty = Table("[]");
            Assert.That(empty.Count, Is.EqualTo(0),
                "a night whose rows are not annotated yet is a legal file, so the extraction leg can "
                + "land dayN.json and dayN.cues.json in the same commit without the second one "
                + "having to be complete on day one");
        }

        [Test]
        public void ARowWithNeitherTag_IsRefused()
        {
            Assert.That(
                () => Table(Rows(Row("2.intro.0", null, null, "just a comment"))),
                Throws.TypeOf<ContentValidationException>().With.Message.Contains("2.intro.0"),
                "a cue with nothing to play is a comment; the note field exists for the table's own "
                + "readers, and the note stays with a row that also carries a tag");
        }

        [Test]
        public void ADuplicateLineKey_IsRefused()
        {
            Assert.That(
                () => Table(Rows(
                    Row("2.intro.0", "soyo_idle01"),
                    Row("2.intro.0", "soyo_thinking01"))),
                Throws.TypeOf<ContentValidationException>().With.Message.Contains("duplicate"));
        }

        [Test]
        public void ABlockNameOutsideTheSix_IsRefusedAndTheSixAreListed()
        {
            // prologue is the one the approved vocabulary does not cover, even though the web's
            // opening sequence is [prologue] + supportingBeat + introLines. Naming all six in the
            // refusal is what turns that gap into a decision someone can see rather than a key that
            // quietly stops matching; see the class comment on Day1CueTable.
            var error = Assert.Throws<ContentValidationException>(
                () => Table(Rows(Row("2.prologue.0", "soyo_idle01"))));
            StringAssert.Contains("prologue", error.Message);
            foreach (var block in Day1CueTable.BlockNames)
            {
                StringAssert.Contains(block, error.Message, "the refusal has to teach the caller "
                    + "which names are legal, and " + block + " is one of them");
            }

            Assert.That(Day1CueTable.BlockNames, Is.EquivalentTo(new[]
            {
                "intro", "supportingBeat", "departure", "departureVariant",
                "postConversation", "identityReveal"
            }), "six, spelled exactly as spec 3.8 ruling 1 spells them");
        }

        [Test]
        public void TheTwoIndexForms_ParseIntoTheSameShape()
        {
            int day;
            string block;
            int variant;
            int index;

            Assert.That(
                Day1CueTable.TryParseLineKey(
                    "2.intro.3", out day, out block, out variant, out index),
                Is.True);
            Assert.That(day, Is.EqualTo(2));
            Assert.That(block, Is.EqualTo("intro"));
            Assert.That(variant, Is.EqualTo(-1), "single-index blocks carry no variant slot");
            Assert.That(index, Is.EqualTo(3));

            Assert.That(
                Day1CueTable.TryParseLineKey(
                    "2.departureVariant.1.2", out day, out block, out variant, out index),
                Is.True);
            Assert.That(block, Is.EqualTo("departureVariant"));
            Assert.That(variant, Is.EqualTo(1));
            Assert.That(index, Is.EqualTo(2));
        }

        [Test]
        public void MalformedKeys_AreNotParsedRatherThanGuessedAt()
        {
            int day;
            string block;
            int variant;
            int index;

            foreach (var key in new[]
            {
                null, "", "   ", "2", "2.intro", "2.intro.x", "2.INTRO.0", "2.intro.0.0",
                "2.intro.-1", "2.departureVariant.1", "intro.0", "2..0"
            })
            {
                Assert.That(
                    Day1CueTable.TryParseLineKey(key, out day, out block, out variant, out index),
                    Is.False,
                    "\"" + key + "\" is not a lineKey");
            }
        }

        [Test]
        public void ValidateAgainst_CatchesAKeyPointingPastTheEndOfItsBlock()
        {
            var content = new Day1Content
            {
                introLines = Lines(5),
                departureLines = Lines(2)
            };

            var clean = Table(Rows(
                Row("2.intro.0", "soyo_idle01"),
                Row("2.intro.4", "soyo_idle01"),
                Row("2.departure.1", "soyo_bye01")));
            Assert.That(clean.ValidateAgainst(content), Is.Empty);

            var past = Table(Rows(Row("2.intro.5", "soyo_idle01")));
            var errors = past.ValidateAgainst(content);
            Assert.That(errors, Has.Count.EqualTo(1));
            StringAssert.Contains("2.intro.5", errors[0]);
            StringAssert.Contains("intro", errors[0]);

            // The blocks Day 2 does not have at all: an absent array holds no row, so any index into
            // it is a mistake rather than an empty slot.
            var missing = Table(Rows(
                Row("2.identityReveal.0", "soyo_smile01"),
                Row("2.supportingBeat.0", "soyo_idle01")));
            Assert.That(missing.ValidateAgainst(content), Has.Count.EqualTo(2));
        }

        [Test]
        public void ValidateAgainst_ChecksTheVariantAndTheLineTogether()
        {
            var content = new Day1Content
            {
                departureVariants = new[]
                {
                    new DepartureVariant { lines = Lines(2) },
                    new DepartureVariant { lines = Lines(1) }
                }
            };

            var clean = Table(Rows(
                Row("2.departureVariant.0.1", "soyo_idle01"),
                Row("2.departureVariant.1.0", "soyo_bye01")));
            Assert.That(clean.ValidateAgainst(content), Is.Empty);

            var wrong = Table(Rows(
                Row("2.departureVariant.1.1", "soyo_idle01"),
                Row("2.departureVariant.2.0", "soyo_bye01")));
            var errors = wrong.ValidateAgainst(content);
            Assert.That(errors, Has.Count.EqualTo(2),
                "one index past the end of a two-line variant, one variant that is not there");
            StringAssert.Contains("2.departureVariant.1.1", errors[0]);
            StringAssert.Contains("2.departureVariant.2.0", errors[1]);
        }

        /// <summary>
        /// Content rows with ASCII placeholders. The text is irrelevant to this suite - it counts
        /// array lengths - and keeping it ASCII is what stops a parse-layer test from adding
        /// codepoints to the glyph corpus the font asset is pinned against (585, Day1RequiredGlyph
        /// Corpus).
        /// </summary>
        private static DialogueLine[] Lines(int count)
        {
            var lines = new DialogueLine[count];
            for (var index = 0; index < count; index++)
            {
                lines[index] = new DialogueLine { speaker = "A", text = "line " + index };
            }

            return lines;
        }
    }
}
