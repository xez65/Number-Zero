using System;
using NeonTeahouse.Content;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class Day1ChoiceFlagStateTests
    {
        [Test]
        public void Names_AreTheSevenWebFlagsInOrder()
        {
            Assert.That(ChoiceFlagState.Names, Is.EqualTo(new[]
            {
                "day1_preservation",
                "letter_status",
                "tomori_accountability",
                "tomori_consent_focus",
                "tomori_resolved",
                "sakiko_evidence_stance",
                "sakiko_stance"
            }));
        }

        [Test]
        public void UnsetFlag_ReadsNullAndMatchesNothing()
        {
            var flags = new ChoiceFlagState();

            Assert.That(flags.Get("letter_status"), Is.Null);
            Assert.That(flags.Matches("letter_status", "kept"), Is.False);
        }

        [Test]
        public void EmptiedFlag_MatchesNothing_TheWayAnUnsetOneDoes()
        {
            // The save's JSON face can hand an empty string back where this build stored a null
            // (JsonUtility's own choice, not ours), so both readings have to mean "no choice yet".
            var flags = new ChoiceFlagState();
            flags.Set("letter_status", string.Empty);

            Assert.That(flags.Matches("letter_status", string.Empty), Is.False);
            Assert.That(flags.Matches("letter_status", "kept"), Is.False);
        }

        [Test]
        public void SetThenMatches_ReadsTheStoredValue()
        {
            var flags = new ChoiceFlagState();
            flags.Set("letter_status", "kept");

            Assert.That(flags.Get("letter_status"), Is.EqualTo("kept"));
            Assert.That(flags.Matches("letter_status", "kept"), Is.True);
            Assert.That(flags.Matches("letter_status", "waiting"), Is.False);
        }

        [Test]
        public void FlagValues_AreStoredVerbatimAndMatchedOrdinally()
        {
            // This container never converts a value: it holds what it was handed and compares it
            // ordinally. The boolean-to-word conversion is the content loader's job
            // (Day1ContentLoader.NormaliseChoiceFlags), and per entry 1-I of plan-drift-stage12.txt
            // the coverage for that moved to task 2's Day1ConditionalContentTests.
            var flags = new ChoiceFlagState();
            flags.Set("tomori_resolved", "true");

            Assert.That(flags.Matches("tomori_resolved", "true"), Is.True);
            Assert.That(flags.Matches("tomori_resolved", "false"), Is.False);
        }

        [Test]
        public void Apply_CopiesEveryDeclaredFieldOfAChoiceFlagBlock()
        {
            var flags = new ChoiceFlagState();
            flags.Apply(new ChoiceFlags
            {
                day1_preservation = "variants",
                sakiko_stance = "trying"
            });

            Assert.That(flags.Get("day1_preservation"), Is.EqualTo("variants"));
            Assert.That(flags.Get("sakiko_stance"), Is.EqualTo("trying"));
            Assert.That(flags.Get("letter_status"), Is.Null);

            flags.Apply(null);

            Assert.That(flags.Get("day1_preservation"), Is.EqualTo("variants"));
            Assert.That(flags.Get("sakiko_stance"), Is.EqualTo("trying"));
            Assert.That(flags.Get("letter_status"), Is.Null);
        }

        [Test]
        public void EveryDeclaredName_RoundTripsThroughBothFlagContainers()
        {
            // The loader writes the flag block and this container reads it, and both switch over
            // the same seven names by hand. A name added to Names without its case in ChoiceFlags
            // has to fail here rather than drop the flag on the floor.
            var block = new ChoiceFlags();
            foreach (var name in ChoiceFlagState.Names)
            {
                block.Set(name, "v-" + name);
            }

            var flags = new ChoiceFlagState();
            flags.Apply(block);

            foreach (var name in ChoiceFlagState.Names)
            {
                Assert.That(flags.Get(name), Is.EqualTo("v-" + name), name);
            }
        }

        [Test]
        public void Clone_IsIndependentOfTheOriginal()
        {
            var flags = new ChoiceFlagState();
            flags.Set("day1_preservation", "variants");
            var copy = flags.Clone();
            copy.Set("day1_preservation", "consent");

            Assert.That(flags.Get("day1_preservation"), Is.EqualTo("variants"));
            Assert.That(copy.Get("day1_preservation"), Is.EqualTo("consent"));
        }

        [Test]
        public void UnknownFlagName_IsRejected()
        {
            var flags = new ChoiceFlagState();

            Assert.That(
                () => flags.Set("day2_preservation", "variants"),
                Throws.ArgumentException);
            Assert.That(ChoiceFlagState.IsKnownName(null), Is.False);
            Assert.That(ChoiceFlagState.IsKnownName("Day1_Preservation"), Is.False);
        }
    }
}
