using NeonTeahouse.Content;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The five content keys Unity does not have yet (spec 3.1: gate, supportingBeatLines,
    /// departureVariants, postConversationLines, identityRevealLines) and the loader's promise
    /// about them: absent is legal, present is checked, and day1.json - which carries none of them -
    /// still loads exactly as it does today.
    /// </summary>
    public sealed class Day1ConditionalContentTests
    {
        private static JObject CanonicalRoot()
        {
            return JObject.Parse(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
        }

        [Test]
        public void CanonicalFile_CarriesNoneOfTheFiveBlocks_AllAreNull()
        {
            var content = Day1ContentLoader.Load(CanonicalRoot().ToString());

            Assert.That(content.supportingBeatLines, Is.Null);
            Assert.That(content.departureVariants, Is.Null);
            Assert.That(content.postConversationLines, Is.Null);
            Assert.That(content.identityRevealLines, Is.Null);
            Assert.That(content.gate, Is.Null);
        }

        [Test]
        public void SupportingBeatLines_StringCondition_IsReadIntoTwoFields()
        {
            var root = CanonicalRoot();
            root["supportingBeatLines"] = new JArray(new JObject
            {
                ["speaker"] = "旁白",
                ["text"] = "B",
                ["when"] = new JObject
                {
                    ["flag"] = "day1_preservation",
                    ["equals"] = "variants"
                }
            });

            var content = Day1ContentLoader.Load(root.ToString());

            Assert.That(content.supportingBeatLines.Length, Is.EqualTo(1));
            Assert.That(
                content.supportingBeatLines[0].whenFlag,
                Is.EqualTo("day1_preservation"));
            Assert.That(content.supportingBeatLines[0].whenEquals, Is.EqualTo("variants"));
        }

        [Test]
        public void SupportingBeatLines_BooleanCondition_IsNormalisedToTheWord()
        {
            var root = CanonicalRoot();
            root["supportingBeatLines"] = new JArray(new JObject
            {
                ["speaker"] = "旁白",
                ["text"] = "B",
                ["when"] = new JObject
                {
                    ["flag"] = "tomori_resolved",
                    ["equals"] = true
                }
            });

            var content = Day1ContentLoader.Load(root.ToString());

            Assert.That(content.supportingBeatLines[0].whenEquals, Is.EqualTo("true"));
        }

        [Test]
        public void ConditionWithOnlyAFlag_IsRejected()
        {
            var root = CanonicalRoot();
            root["supportingBeatLines"] = new JArray(new JObject
            {
                ["speaker"] = "旁白",
                ["text"] = "B",
                ["when"] = new JObject { ["flag"] = "day1_preservation" }
            });

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("supportingBeatLines[0].when.equals"));
        }

        [Test]
        public void ConditionOnAnUnknownFlag_IsRejected()
        {
            var root = CanonicalRoot();
            root["postConversationLines"] = new JArray(new JObject
            {
                ["speaker"] = "旁白",
                ["text"] = "B",
                ["when"] = new JObject
                {
                    ["flag"] = "day9_whatever",
                    ["equals"] = "x"
                }
            });

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("postConversationLines[0].when.flag"));
        }

        [Test]
        public void DepartureVariants_KeepTheirOwnLinesArray()
        {
            var root = CanonicalRoot();
            root["departureVariants"] = new JArray(new JObject
            {
                ["when"] = new JObject
                {
                    ["flag"] = "letter_status",
                    ["equals"] = "kept"
                },
                ["lines"] = new JArray(
                    new JObject { ["speaker"] = "绘里", ["text"] = "A" },
                    new JObject { ["speaker"] = "绘里", ["text"] = "B" })
            });

            var content = Day1ContentLoader.Load(root.ToString());

            Assert.That(content.departureVariants.Length, Is.EqualTo(1));
            Assert.That(content.departureVariants[0].whenEquals, Is.EqualTo("kept"));
            Assert.That(content.departureVariants[0].lines.Length, Is.EqualTo(2));
        }

        [Test]
        public void IdentityRevealLines_ArePlainUnconditionalLines()
        {
            var root = CanonicalRoot();
            root["identityRevealLines"] = new JArray(
                new JObject { ["speaker"] = "旁白", ["text"] = "A" },
                new JObject { ["speaker"] = "旁白", ["text"] = "B" },
                new JObject { ["speaker"] = "旁白", ["text"] = "C" });

            var content = Day1ContentLoader.Load(root.ToString());

            Assert.That(content.identityRevealLines.Length, Is.EqualTo(3));
        }

        [Test]
        public void Gate_IsRequiredToCarryAllThreeStrings()
        {
            var root = CanonicalRoot();
            root["gate"] = new JObject { ["title"] = "过渡" };

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("gate.description"));
        }

        // The five cases below are the two debts plan-drift-stage12.txt entry 1 handed to this task.
        // Erratum 1: ValidateWhen's ChoiceFlagState.IsKnownName check is the only defence against a
        // misspelt when.flag, because ChoiceFlagState.Matches still reads through Get
        // (ChoiceFlagState.cs:76 default: return null) and would silently match nothing forever.
        // Item I: the two value-shape gates NormaliseChoiceFlags gained in task 1 (C item) had zero
        // test coverage, and Day1ContentLoaderTests.cs is not to be touched this batch.

        [Test]
        public void ConditionOnAMisspeltFlag_NamesTheFlagInTheMessage()
        {
            var root = CanonicalRoot();
            root["departureVariants"] = new JArray(new JObject
            {
                ["when"] = new JObject
                {
                    ["flag"] = "day1_preservashun",
                    ["equals"] = "variants"
                },
                ["lines"] = new JArray(
                    new JObject { ["speaker"] = "旁白", ["text"] = "A" })
            });

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains(
                        ".when.flag names an unknown choice flag: day1_preservashun"));
        }

        [Test]
        public void ChoiceFlagBoolean_IsNormalisedToLowercaseWordAndReachedByTheCondition()
        {
            // The write side (NormaliseChoiceFlags boolean branch, Day1ContentLoader.cs:812-815)
            // and the read side (ValidateWhen flattening when.equals) have to land on the same
            // word, otherwise a boolean condition could never be matched by a boolean flag.
            var root = CanonicalRoot();
            root["conversation"]["choices"][0]["flags"]["tomori_resolved"] = true;
            root["supportingBeatLines"] = new JArray(new JObject
            {
                ["speaker"] = "旁白",
                ["text"] = "B",
                ["when"] = new JObject
                {
                    ["flag"] = "tomori_resolved",
                    ["equals"] = true
                }
            });

            var content = Day1ContentLoader.Load(root.ToString());

            Assert.That(
                content.conversation.choices[0].flags.Get("tomori_resolved"),
                Is.EqualTo("true"));
            Assert.That(content.supportingBeatLines[0].whenEquals, Is.EqualTo("true"));

            var flags = new ChoiceFlagState();
            flags.Apply(content.conversation.choices[0].flags);

            Assert.That(
                flags.Matches(
                    content.supportingBeatLines[0].whenFlag,
                    content.supportingBeatLines[0].whenEquals),
                Is.True);
        }

        [Test]
        public void ChoiceFlagNumber_IsRejected()
        {
            var root = CanonicalRoot();
            root["conversation"]["choices"][0]["flags"]["letter_status"] = 3;

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains(
                        "letter_status must be a string or a boolean, found type: number"));
        }

        [Test]
        public void ChoiceFlagArray_IsRejected()
        {
            var root = CanonicalRoot();
            root["conversation"]["choices"][0]["flags"]["tomori_accountability"] =
                new JArray("x");

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains(
                        "tomori_accountability must be a string or a boolean, found type: array"));
        }

        [Test]
        public void ChoiceFlagBlankString_IsRejected()
        {
            var root = CanonicalRoot();
            root["conversation"]["choices"][0]["flags"]["sakiko_stance"] = " ";

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("sakiko_stance must not be blank"));
        }

        // The nine cases below are the adjudicated Stage 12 task 2 fix pass
        // (plan-drift-stage12.txt entry 4, section C). Only the first is expected to fail against
        // the pre-fix loader; the rest pin behaviour the loader already has and that this batch
        // must not regress while I2/I4/I5 are landed.

        [Test]
        public void DepartureVariant_TopLevelConditionWithoutWhenBlock_IsRejected()
        {
            // Finding I2. A departure variant carries the same top-level whenFlag/whenEquals
            // grammar as a beat row, so the "carries a condition without a when block" guard has to
            // fire on the variant path exactly as it does on the beat path (:910-920). Before the
            // fix the variant path validated a throwaway empty carrier, so a content-authored
            // top-level whenFlag on a variant was silently overwritten instead of rejected.
            var root = CanonicalRoot();
            root["departureVariants"] = new JArray(new JObject
            {
                ["whenFlag"] = "letter_status",
                ["lines"] = new JArray(
                    new JObject { ["speaker"] = "旁白", ["text"] = "A" })
            });

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains(
                        "departureVariants[0] carries a condition without a when block"));
        }

        [Test]
        public void DepartureVariant_EmptyLines_IsAccepted()
        {
            // Finding I3, pinned not changed. The web flat-maps a variant's lines as
            // `variant.lines || []` (长安夜话demo/js/main_extended.js:687), so a variant whose lines
            // is [] is a legal "this branch contributes no dialogue" shape. A missing lines key is
            // still rejected (:1059 RequireJsonChild), which is the plan-authorised stricter side.
            var root = CanonicalRoot();
            root["departureVariants"] = new JArray(new JObject
            {
                ["when"] = new JObject
                {
                    ["flag"] = "letter_status",
                    ["equals"] = "kept"
                },
                ["lines"] = new JArray()
            });

            var content = Day1ContentLoader.Load(root.ToString());

            Assert.That(content.departureVariants.Length, Is.EqualTo(1));
            Assert.That(content.departureVariants[0].lines, Is.Not.Null);
            Assert.That(content.departureVariants[0].lines.Length, Is.EqualTo(0));
        }

        [Test]
        public void Gate_WithAllThreeStrings_IsLoadedIntoEveryField()
        {
            // Finding T1(a). The only existing gate case is negative; this proves a complete legal
            // gate block materialises all three strings rather than only surviving presence checks.
            var root = CanonicalRoot();
            root["gate"] = new JObject
            {
                ["title"] = "过渡",
                ["description"] = "第二夜开始前的一屏",
                ["next"] = "进入下一夜"
            };

            var content = Day1ContentLoader.Load(root.ToString());

            Assert.That(content.gate, Is.Not.Null);
            Assert.That(content.gate.title, Is.EqualTo("过渡"));
            Assert.That(content.gate.description, Is.EqualTo("第二夜开始前的一屏"));
            Assert.That(content.gate.next, Is.EqualTo("进入下一夜"));
        }

        [Test]
        public void SupportingBeatLine_TopLevelConditionWithoutWhenBlock_IsRejected()
        {
            // Finding T2, branch :910-920 (reverse guard on the beat path). A top-level whenFlag
            // with no when block is a condition that cannot be read, so it is rejected.
            var root = CanonicalRoot();
            root["supportingBeatLines"] = new JArray(new JObject
            {
                ["speaker"] = "旁白",
                ["text"] = "B",
                ["whenFlag"] = "letter_status"
            });

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains(
                        "supportingBeatLines[0] carries a condition without a when block"));
        }

        [Test]
        public void Condition_WhenBlockNotAnObject_IsRejected()
        {
            // Finding T2, branch :922-926. A when that is not a JSON object is rejected before the
            // flag/equals shape is ever read.
            var root = CanonicalRoot();
            root["supportingBeatLines"] = new JArray(new JObject
            {
                ["speaker"] = "旁白",
                ["text"] = "B",
                ["when"] = "not-an-object"
            });

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("supportingBeatLines[0].when must be a JSON object"));
        }

        [Test]
        public void SupportingBeatLines_PresentButEmpty_IsRejected()
        {
            // Finding T2, branch :996-1000 (the extracted RequireOptionalJsonArray "must not be
            // empty" case). The block being present as an empty array is rejected.
            var root = CanonicalRoot();
            root["supportingBeatLines"] = new JArray();

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("supportingBeatLines must not be empty"));
        }

        [Test]
        public void Gate_NotAnObject_IsRejected()
        {
            // Finding T2, branch :1135-1139. A gate whose raw shape is not an object is rejected.
            var root = CanonicalRoot();
            root["gate"] = new JArray(new JObject { ["title"] = "过渡" });

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("gate must be a JSON object"));
        }

        [Test]
        public void Gate_MissingTitle_IsRejected()
        {
            // Finding T2, branch :1146. The existing gate negative only reaches the description
            // check; this one pins the title line by omitting title.
            var root = CanonicalRoot();
            root["gate"] = new JObject
            {
                ["description"] = "第二夜开始前的一屏",
                ["next"] = "进入下一夜"
            };

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("gate.title"));
        }

        [Test]
        public void Gate_MissingNext_IsRejected()
        {
            // Finding T2, branch :1152. next is the only Chinese the gate row ever shows, so a
            // missing next has to be caught on the raw shape.
            var root = CanonicalRoot();
            root["gate"] = new JObject
            {
                ["title"] = "过渡",
                ["description"] = "第二夜开始前的一屏"
            };

            Assert.That(
                () => Day1ContentLoader.Load(root.ToString()),
                Throws.TypeOf<ContentValidationException>().
                    With.Message.Contains("gate.next"));
        }
    }
}
