using System.Linq;
using NeonTeahouse.Content;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The four sequences the web derives at render time instead of storing:
    /// introLinesForCurrentDay (main_extended.js:152-156), the choice follow-up (:630-635),
    /// renderIdentityRevealPhase (:679-682) and departureLinesForCurrentDay (:685-689).
    ///
    /// Task 8 (the flow's step counts) and task 9 (the view's line index) both read these through
    /// the single entry point below, which is the whole point of the class: the day's length and
    /// the day's lines must not be two separate computations that can drift apart. That drift was
    /// how the build up to task 8 could hold the number 9 in Day1Flow while Day1View re-derived
    /// prologue+intro by index (bbf6741's Day1View.cs:3176-3202) - legal only while both
    /// describe the same four-plus-five literals, silent the moment one is a function of a flag.
    /// </summary>
    public sealed class DayLineSequencesTests
    {
        private const string Preservation = "day1_preservation";

        private static DialogueLine Line(string text)
        {
            return new DialogueLine { speaker = "旁白", text = text };
        }

        private static ConditionalDialogueLine Beat(string text)
        {
            return new ConditionalDialogueLine { speaker = "旁白", text = text };
        }

        private static ConditionalDialogueLine Beat(string text, string flag, string equals)
        {
            return new ConditionalDialogueLine
            {
                speaker = "旁白",
                text = text,
                whenFlag = flag,
                whenEquals = equals
            };
        }

        private static DepartureVariant Variant(string flag, string equals, params string[] texts)
        {
            return new DepartureVariant
            {
                whenFlag = flag,
                whenEquals = equals,
                lines = texts.Select(text => Line(text)).ToArray()
            };
        }

        private static ChoiceFlagState Flags(string name, string value)
        {
            var flags = new ChoiceFlagState();
            flags.Set(name, value);
            return flags;
        }

        /// <summary>
        /// One content object carrying every block, so a single fixture covers all four sequences
        /// and each test only states the difference it cares about.
        /// </summary>
        private static Day1Content FullContent()
        {
            return new Day1Content
            {
                prologue = new[] { Line("P1"), Line("P2") },
                introLines = new[] { Line("I1") },
                supportingBeatLines = new[]
                {
                    Beat("B-plain"),
                    Beat("B-variants", Preservation, "variants")
                },
                departureLines = new[] { Line("D1") },
                departureVariants = new[]
                {
                    Variant(Preservation, "variants", "V1", "V2"),
                    Variant(Preservation, "consent", "C1")
                },
                postConversationLines = new[]
                {
                    Beat("F-plain"),
                    Beat("F-consent", Preservation, "consent")
                },
                identityRevealLines = new[] { Line("R1"), Line("R2") }
            };
        }

        private static string[] Texts(System.Collections.Generic.IReadOnlyList<DialogueLine> lines)
        {
            return lines.Select(line => line.text).ToArray();
        }

        [Test]
        public void Opening_FirstNightIsPrologueThenBeatsThenIntro()
        {
            Assert.That(
                Texts(DayLineSequences.Opening(FullContent(), new ChoiceFlagState(), 1)),
                Is.EqualTo(new[] { "P1", "P2", "B-plain", "I1" }));
        }

        [Test]
        public void Opening_BeatsLandBetweenThePrologueAndTheIntro()
        {
            Assert.That(
                Texts(DayLineSequences.Opening(
                    FullContent(), Flags(Preservation, "variants"), 1)),
                Is.EqualTo(new[] { "P1", "P2", "B-plain", "B-variants", "I1" }));
        }

        [Test]
        public void Opening_SecondNightDropsThePrologue()
        {
            Assert.That(
                Texts(DayLineSequences.Opening(FullContent(), new ChoiceFlagState(), 2)),
                Is.EqualTo(new[] { "B-plain", "I1" }));
        }

        [Test]
        public void Opening_ADayNobodyWroteIntoTheSaveStillReadsAsTheFirstNight()
        {
            // The gate for task 6: a snapshot saved by a build without the day field restores as
            // zero, and zero must not silently cost the player the prologue.
            Assert.That(
                Texts(DayLineSequences.Opening(FullContent(), new ChoiceFlagState(), 0)),
                Is.EqualTo(new[] { "P1", "P2", "B-plain", "I1" }));
        }

        [Test]
        public void Departure_VariantLinesComeFirstAndWholeVariantsAreDropped()
        {
            Assert.That(
                Texts(DayLineSequences.Departure(
                    FullContent(), Flags(Preservation, "variants"))),
                Is.EqualTo(new[] { "V1", "V2", "D1" }));
        }

        [Test]
        public void Departure_WithoutVariants_IsThePlainSendOff()
        {
            var content = FullContent();
            content.departureVariants = null;

            Assert.That(
                Texts(DayLineSequences.Departure(content, new ChoiceFlagState())),
                Is.EqualTo(new[] { "D1" }));
        }

        [Test]
        public void PostConversation_KeepsTheFollowUpMatchingTheChoice()
        {
            Assert.That(
                Texts(DayLineSequences.PostConversation(
                    FullContent(), Flags(Preservation, "consent"))),
                Is.EqualTo(new[] { "F-plain", "F-consent" }));
        }

        [Test]
        public void IdentityReveal_CarriesEveryWrittenLineBecauseTheWebFiltersNone()
        {
            // main_extended.js:682 spreads identityRevealLines straight in - no matchingEntries -
            // so a flag must not be able to hide one of them. Day 4's reveal is unconditional
            // by design.
            Assert.That(
                Texts(DayLineSequences.IdentityReveal(FullContent(), Flags(Preservation, "variants"))),
                Is.EqualTo(new[] { "R1", "R2" }));
        }

        [Test]
        public void OpeningWithCueKeys_PreservesWrittenIndexAfterFiltering()
        {
            var content = FullContent();
            content.supportingBeatLines = new[]
            {
                Beat("filtered", Preservation, "other"),
                Beat("kept", Preservation, "variants")
            };

            var entries = DayLineSequences.OpeningWithCueKeys(
                content, Flags(Preservation, "variants"), 2);

            Assert.That(entries.Select(entry => entry.Line.text),
                Is.EqualTo(new[] { "kept", "I1" }));
            Assert.That(entries.Select(entry => entry.LineKey),
                Is.EqualTo(new[] { "2.supportingBeat.1", "2.intro.0" }));
        }

        [Test]
        public void DepartureWithCueKeys_PreservesVariantAndLineIndices()
        {
            var content = FullContent();
            content.departureVariants = new[]
            {
                Variant(Preservation, "other", "filtered"),
                Variant(Preservation, "variants", "kept-1", "kept-2")
            };

            var entries = DayLineSequences.DepartureWithCueKeys(
                content, Flags(Preservation, "variants"), 2);

            Assert.That(entries.Select(entry => entry.Line.text),
                Is.EqualTo(new[] { "kept-1", "kept-2", "D1" }));
            Assert.That(entries.Select(entry => entry.LineKey),
                Is.EqualTo(new[]
                {
                    "2.departureVariant.1.0",
                    "2.departureVariant.1.1",
                    "2.departure.0"
                }));
        }

        [Test]
        public void PostConversationWithCueKeys_PreservesWrittenIndexAfterFiltering()
        {
            var content = FullContent();
            content.postConversationLines = new[]
            {
                Beat("filtered", Preservation, "other"),
                Beat("kept", Preservation, "consent")
            };

            var entries = DayLineSequences.PostConversationWithCueKeys(
                content, Flags(Preservation, "consent"), 2);

            Assert.That(entries.Select(entry => entry.LineKey),
                Is.EqualTo(new[] { "2.postConversation.1" }));
        }

        [Test]
        public void IdentityRevealWithCueKeys_LeavesSyntheticResponseUnkeyed()
        {
            var content = FullContent();
            content.conversation = new ConversationContent
            {
                postTeaChoices = new[]
                {
                    new ConversationChoice { id = "preserve", response = "response" }
                }
            };

            var entries = DayLineSequences.IdentityRevealWithCueKeys(
                content, Flags(Preservation, "variants"), "preserve", 2);

            Assert.That(entries.Select(entry => entry.Line.text),
                Is.EqualTo(new[] { "response", "R1", "R2" }));
            Assert.That(entries.Select(entry => entry.LineKey),
                Is.EqualTo(new[] { null, "2.identityReveal.0", "2.identityReveal.1" }));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void OpeningWithCueKeys_LeavesPrologueUnkeyed(int day)
        {
            var entries = DayLineSequences.OpeningWithCueKeys(FullContent(), null, day);

            Assert.That(entries.Select(entry => entry.LineKey),
                Is.EqualTo(new[] { null, null, "1.supportingBeat.0", "1.intro.0" }));
        }

        [Test]
        public void CueKeys_NullSlotsDoNotRenumberPlainOrVariantLines()
        {
            var content = FullContent();
            content.introLines = new[] { null, Line("intro") };
            content.departureVariants = new[]
            {
                null,
                new DepartureVariant { lines = new[] { null, Line("variant") } }
            };
            content.departureLines = new[] { null, Line("departure") };
            content.identityRevealLines = new[] { null, Line("reveal") };

            Assert.That(DayLineSequences.OpeningWithCueKeys(content, null, 4).Last().LineKey,
                Is.EqualTo("4.intro.1"));
            var departure = DayLineSequences.DepartureWithCueKeys(content, null, 4);
            Assert.That(departure.Select(entry => entry.LineKey),
                Is.EqualTo(new[] { "4.departureVariant.1.1", "4.departure.1" }));
            Assert.That(departure[0].Line, Is.SameAs(content.departureVariants[1].lines[1]));
            Assert.That(departure[1].Line, Is.SameAs(content.departureLines[1]));
            Assert.That(DayLineSequences.IdentityRevealWithCueKeys(content, null, null, 4)[0].LineKey,
                Is.EqualTo("4.identityReveal.1"));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void CueSequences_KeepLegacyTextAndOrder(int day)
        {
            var content = FullContent();
            var flags = Flags(Preservation, "variants");

            Assert.That(DayLineSequences.OpeningWithCueKeys(content, flags, day)
                .Select(entry => entry.Line.text), Is.EqualTo(Texts(DayLineSequences.Opening(content, flags, day))));
            Assert.That(DayLineSequences.DepartureWithCueKeys(content, flags, day)
                .Select(entry => entry.Line.text), Is.EqualTo(Texts(DayLineSequences.Departure(content, flags))));
            Assert.That(DayLineSequences.PostConversationWithCueKeys(content, flags, day)
                .Select(entry => entry.Line.text), Is.EqualTo(Texts(DayLineSequences.PostConversation(content, flags))));
            Assert.That(DayLineSequences.IdentityRevealWithCueKeys(content, flags, null, day)
                .Select(entry => entry.Line.text), Is.EqualTo(Texts(DayLineSequences.IdentityReveal(content, flags, null))));
        }

        [Test]
        public void CueKeys_ResolveWrittenAnnotationsAcrossFlagStates()
        {
            var content = FullContent();
            var table = Day1CueTable.Load("day2.cues", @"{
                ""schemaVersion"": 1, ""day"": 2, ""cues"": [
                    { ""lineKey"": ""2.supportingBeat.0"", ""expressionTag"": ""B-plain"" },
                    { ""lineKey"": ""2.supportingBeat.1"", ""expressionTag"": ""B-variants"" },
                    { ""lineKey"": ""2.intro.0"", ""expressionTag"": ""I1"" },
                    { ""lineKey"": ""2.departureVariant.0.0"", ""expressionTag"": ""V1"" },
                    { ""lineKey"": ""2.departureVariant.0.1"", ""expressionTag"": ""V2"" },
                    { ""lineKey"": ""2.departureVariant.1.0"", ""expressionTag"": ""C1"" },
                    { ""lineKey"": ""2.departure.0"", ""expressionTag"": ""D1"" },
                    { ""lineKey"": ""2.postConversation.0"", ""expressionTag"": ""F-plain"" },
                    { ""lineKey"": ""2.postConversation.1"", ""expressionTag"": ""F-consent"" },
                    { ""lineKey"": ""2.identityReveal.0"", ""expressionTag"": ""R1"" },
                    { ""lineKey"": ""2.identityReveal.1"", ""expressionTag"": ""R2"" }
                ]
            }");

            Assert.That(table.ValidateAgainst(content), Is.Empty);
            foreach (var value in new[] { "variants", "consent", "other" })
            {
                var flags = Flags(Preservation, value);
                var entries = DayLineSequences.OpeningWithCueKeys(content, flags, 2)
                    .Concat(DayLineSequences.DepartureWithCueKeys(content, flags, 2))
                    .Concat(DayLineSequences.PostConversationWithCueKeys(content, flags, 2))
                    .Concat(DayLineSequences.IdentityRevealWithCueKeys(content, flags, null, 2));
                foreach (var entry in entries)
                {
                    Assert.That(table.TryGet(entry.LineKey, out var cue), Is.True, entry.LineKey);
                    Assert.That(cue.expressionTag, Is.EqualTo(entry.Line.text), entry.LineKey);
                }
            }
        }

        [Test]
        public void Counts_AgreeWithTheSequencesTheyReport()
        {
            var content = FullContent();
            var flags = Flags(Preservation, "variants");

            Assert.That(
                DayLineSequences.OpeningCount(content, flags, 2),
                Is.EqualTo(DayLineSequences.Opening(content, flags, 2).Count));
            Assert.That(
                DayLineSequences.DepartureCount(content, flags),
                Is.EqualTo(DayLineSequences.Departure(content, flags).Count));
            Assert.That(
                DayLineSequences.PostConversationCount(content, flags),
                Is.EqualTo(DayLineSequences.PostConversation(content, flags).Count));
            Assert.That(
                DayLineSequences.IdentityRevealCount(content),
                Is.EqualTo(DayLineSequences.IdentityReveal(content, flags).Count));
        }

        [Test]
        public void EmptyContent_ProducesEmptySequencesAndZeroCounts()
        {
            var content = new Day1Content();

            Assert.That(DayLineSequences.Opening(content, null, 1).Count, Is.EqualTo(0));
            Assert.That(DayLineSequences.Departure(content, null).Count, Is.EqualTo(0));
            Assert.That(DayLineSequences.PostConversation(content, null).Count, Is.EqualTo(0));
            Assert.That(DayLineSequences.IdentityReveal(content, null).Count, Is.EqualTo(0));
            Assert.That(DayLineSequences.OpeningCount(null, null, 1), Is.EqualTo(0));
        }

        [Test]
        public void CanonicalDay1Content_IsStillNineStepsAndTwoSendOffLines()
        {
            // The gate evidence for "Day 1 全流程不变", as a unit test rather than a screenshot:
            // day1.json carries none of the five blocks, so the derived sequences collapse onto the
            // literals the current build hard-codes (4+5=9 opening, 2 departure) and the follow-up
            // and reveal lists stay empty.
            var content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));

            Assert.That(
                DayLineSequences.OpeningCount(content, new ChoiceFlagState(), 1),
                Is.EqualTo(9));
            Assert.That(
                DayLineSequences.DepartureCount(content, new ChoiceFlagState()),
                Is.EqualTo(2));
            Assert.That(
                DayLineSequences.PostConversationCount(content, new ChoiceFlagState()),
                Is.EqualTo(0));
            Assert.That(
                DayLineSequences.IdentityRevealCount(content),
                Is.EqualTo(0));
        }

        [Test]
        public void CanonicalDay1Content_IgnoresEveryFlagThePlayerCouldHaveSet()
        {
            // Day 1 has no conditional rows at all, so the seven flags cannot reach its
            // sequences. If this ever reddens, day1.json grew a when and the screenshot baseline
            // stops being comparable with Stage 10.
            var content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            var flags = Flags(Preservation, "variants");
            flags.Set("letter_status", "waiting");
            flags.Set("tomori_resolved", "true");

            Assert.That(
                Texts(DayLineSequences.Opening(content, flags, 1)),
                Is.EqualTo(Texts(DayLineSequences.Opening(content, new ChoiceFlagState(), 1))));
            Assert.That(
                Texts(DayLineSequences.Departure(content, flags)),
                Is.EqualTo(Texts(DayLineSequences.Departure(content, new ChoiceFlagState()))));
        }
    }
}
