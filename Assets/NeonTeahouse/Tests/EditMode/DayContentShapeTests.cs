using NeonTeahouse.Content;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// Plan 0.1, 冲突 A: the Day 1 numbers are not deleted by the multi-day work, they move into a
    /// per-day table. That is the difference between "parameterised" and "unpinned" - day1.json
    /// stays as tightly checked as it was, while a day-3 file this batch has no content for is
    /// checked by its own shape instead of Day 1's - except for the grading and numeric-range
    /// counts, which the loader still pins to Day 1's numbers outside this table, as
    /// DayContentShape's own header names.
    /// </summary>
    public sealed class DayContentShapeTests
    {
        private const string CanonicalPath = "Assets/NeonTeahouse/Data/day1.json";

        private static JObject CanonicalRoot()
        {
            return JObject.Parse(TestFiles.Read(CanonicalPath));
        }

        [Test]
        public void Day1Row_IsTheMeasuredShapeOfTheShippedFile()
        {
            var shape = DayContentShape.Day1;

            Assert.That(shape.Day, Is.EqualTo(1));
            Assert.That(shape.CustomerId, Is.EqualTo("suyo"));
            Assert.That(shape.PrologueCount, Is.EqualTo(4));
            Assert.That(shape.IntroLineCount, Is.EqualTo(5));
            Assert.That(shape.DepartureLineCount, Is.EqualTo(2));
            Assert.That(shape.PreviewLineCount, Is.EqualTo(3));
            Assert.That(shape.ChoiceCount, Is.EqualTo(2));
            Assert.That(
                shape.ChoiceIds,
                Is.EqualTo(new[] { "preserve_variants", "ask_witnesses" }));
        }

        [Test]
        public void SingleArgumentLoad_IsTheDay1Row()
        {
            var oneArg = Day1ContentLoader.Load(TestFiles.Read(CanonicalPath));
            var twoArg = Day1ContentLoader.Load(
                TestFiles.Read(CanonicalPath),
                DayContentShape.Day1);

            Assert.That(
                twoArg.prologue.Length,
                Is.EqualTo(oneArg.prologue.Length));
            Assert.That(
                twoArg.conversation.choices.Length,
                Is.EqualTo(oneArg.conversation.choices.Length));
        }

        [Test]
        public void UndeclaredRow_RejectsTheSameBrokenFile()
        {
            var root = CanonicalRoot();
            root["prologue"] = new JArray();

            Assert.That(
                () => Day1ContentLoader.Load(
                    root.ToString(),
                    DayContentShape.Undeclared(2)),
                Throws.TypeOf<ContentValidationException>());
        }

        [Test]
        public void UndeclaredRow_AcceptsADifferentLengthItWasNeverToldAbout()
        {
            var root = CanonicalRoot();
            var extra = new JArray();
            for (var index = 0; index < 6; index++)
            {
                extra.Add(new JObject
                {
                    ["speaker"] = "旁白",
                    ["text"] = "Line " + index
                });
            }

            root["introLines"] = extra;

            var content = Day1ContentLoader.Load(
                root.ToString(),
                DayContentShape.Undeclared(2));

            Assert.That(content.introLines.Length, Is.EqualTo(6));
        }

        [Test]
        public void UndeclaredRow_DoesNotPinTheCustomerId()
        {
            var root = CanonicalRoot();
            root["customer"]["id"] = "eri";

            var content = Day1ContentLoader.Load(
                root.ToString(),
                DayContentShape.Undeclared(2));

            Assert.That(content.customer.id, Is.EqualTo("eri"));
        }

        [Test]
        public void Day1Row_StillRejectsAnotherCustomersId()
        {
            var root = CanonicalRoot();
            root["customer"]["id"] = "eri";

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("customer.id must be suyo."));
        }

        [Test]
        public void Day1Row_StillRejectsAnUnknownChoiceId()
        {
            var root = CanonicalRoot();
            root["conversation"]["choices"][0]["id"] = "unknown_choice";

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("unknown choice id"));
        }

        [Test]
        public void ForAssetName_ReadsTheDayOutOfTheFileName()
        {
            Assert.That(DayContentShape.ForAssetName("day1").Day, Is.EqualTo(1));
            Assert.That(DayContentShape.ForAssetName("day3").Day, Is.EqualTo(3));
            Assert.That(DayContentShape.ForAssetName("day3").PrologueCount, Is.Null);
            Assert.That(DayContentShape.ForAssetName("tea").Day, Is.EqualTo(0));
        }
    }
}
