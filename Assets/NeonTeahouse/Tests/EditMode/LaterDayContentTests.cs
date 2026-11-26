using NeonTeahouse.Content;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class LaterDayContentTests
    {
        private static JObject Root(int day) => JObject.Parse(
            TestFiles.Read("Assets/NeonTeahouse/Data/day" + day + ".json"));

        private static Day1Content Load(int day, JObject root = null) =>
            Day1ContentLoader.Load((root ?? Root(day)).ToString(), DayContentShape.ForDay(day));

        [TestCase(1, "suyo", 4, 4, 2)]
        [TestCase(2, "eri", 0, 2, 2)]
        [TestCase(3, "tomori", 0, 3, 2)]
        [TestCase(4, "sakiko", 0, 3, 3)]
        public void ProductionContent_LoadsItsDeclaredShape(int day, string customer, int prologue, int c, int b)
        {
            var content = Load(day);
            Assert.That(content.customer.id, Is.EqualTo(customer));
            Assert.That(content.prologue.Length, Is.EqualTo(prologue));
            Assert.That(content.teaProfile.grading.cRules.Length, Is.EqualTo(c));
            Assert.That(content.teaProfile.grading.bRules.Length, Is.EqualTo(b));
        }

        [Test]
        public void Undeclared_StillRejectsEmptyPrologue()
        {
            Assert.Throws<ContentValidationException>(() =>
                Day1ContentLoader.Load(Root(2).ToString(), DayContentShape.Undeclared(2)));
        }

        [Test]
        public void Day3_NormalisesBooleanChoiceFeedbackAndCondition()
        {
            var content = Load(3);
            Assert.That(content.conversation.choices[0].flags.tomori_accountability, Is.EqualTo("true"));
            Assert.That(content.conversation.choices[1].flags.tomori_consent_focus, Is.EqualTo("true"));
            Assert.That(content.teaProfile.gradeFeedback.A.flags.tomori_resolved, Is.EqualTo("true"));
            Assert.That(content.teaProfile.gradeFeedback.B.flags, Is.Null);
            Assert.That(content.postConversationLines[0].whenEquals, Is.EqualTo("true"));
        }

        [Test]
        public void Day4_PostTeaDefaultsAndOptionalBlocksAreLoaded()
        {
            var root = Root(4);
            foreach (JObject choice in root["conversation"]["postTeaChoices"])
            {
                choice.Remove("understandingGain");
                choice.Remove("facts");
            }
            var content = Load(4, root);
            Assert.That(content.conversation.postTeaPrompt, Is.Not.Empty);
            Assert.That(content.conversation.postTeaChoices.Length, Is.EqualTo(2));
            Assert.That(content.conversation.postTeaChoices[0].facts, Is.Empty);
            Assert.That(content.conversation.postTeaChoices[0].understandingGain, Is.Zero);
            Assert.That(content.conversation.postTeaChoices[0].flags.sakiko_stance, Is.EqualTo("not_yet"));
            Assert.That(content.teaProfile.feedbackVariants[0].whenFlag, Is.EqualTo("sakiko_evidence_stance"));
            Assert.That(content.departureVariants[0].whenEquals, Is.EqualTo("kept"));
            Assert.That(content.identityRevealLines.Length, Is.EqualTo(3));
            Assert.That(content.gate.next, Is.Not.Empty);
            Assert.That(Load(2).conversation.postTeaChoices, Is.Null);
            Assert.That(Load(3).conversation.postTeaChoices, Is.Null);
        }

        [TestCase("understandingGain")]
        [TestCase("facts")]
        public void OrdinaryChoices_StillRequireGainsAndFacts(string key)
        {
            var root = Root(4);
            ((JObject)root["conversation"]["choices"][0]).Remove(key);
            Assert.Throws<ContentValidationException>(() => Load(4, root));
        }

        [TestCase(1, "warm")]
        [TestCase(2, "comfort")]
        [TestCase(3, "sweet")]
        [TestCase(4, "balance")]
        public void TargetAttributes_RejectWrongTypes(int day, string key)
        {
            var root = Root(day);
            root["teaProfile"]["targetAttributes"][key] = "bad";
            Assert.Throws<ContentValidationException>(() => Load(day, root));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void ProductionShape_RejectsWrongCustomerAndGradeCount(int day)
        {
            var root = Root(day);
            root["customer"]["id"] = "suyo";
            Assert.Throws<ContentValidationException>(() => Load(day, root));
            root = Root(day);
            ((JArray)root["teaProfile"]["grading"]["cRules"]).RemoveAt(0);
            Assert.Throws<ContentValidationException>(() => Load(day, root));
        }

        [TestCase("tomori_resolved", 1)]
        [TestCase("unknown_flag", true)]
        [TestCase("tomori_resolved", " ")]
        public void FeedbackFlags_RejectInvalidWrites(string key, object value)
        {
            var root = Root(3);
            root["teaProfile"]["gradeFeedback"]["A"]["flags"] = new JObject { [key] = JToken.FromObject(value) };
            Assert.Throws<ContentValidationException>(() => Load(3, root));
        }

        [TestCase("day1_preservation")]
        [TestCase("letter_status")]
        [TestCase("tomori_accountability")]
        [TestCase("tomori_consent_focus")]
        [TestCase("tomori_resolved")]
        [TestCase("sakiko_evidence_stance")]
        [TestCase("sakiko_stance")]
        public void LaterChoices_NormaliseAllKnownFlags(string key)
        {
            var root = Root(2);
            root["conversation"]["choices"][0]["flags"] = new JObject { [key] = false };
            Assert.That(Load(2, root).conversation.choices[0].flags.Get(key), Is.EqualTo("false"));
            root["conversation"]["choices"][0]["flags"][key] = "verbatim value";
            Assert.That(Load(2, root).conversation.choices[0].flags.Get(key), Is.EqualTo("verbatim value"));
        }

        [Test]
        public void Day1_StillRequiresPreservationAndItsOriginalTargetMembers()
        {
            var root = Root(1);
            ((JObject)root["conversation"]["choices"][0]["flags"]).Remove("day1_preservation");
            Assert.Throws<ContentValidationException>(() => Load(1, root));
            foreach (var key in new[] { "warm", "calm", "memory", "bitter" })
            {
                root = Root(1);
                ((JObject)root["teaProfile"]["targetAttributes"]).Remove(key);
                Assert.Throws<ContentValidationException>(() => Load(1, root));
            }
        }

        [Test]
        public void NewBlocks_RejectMalformedFields()
        {
            var root = Root(4);
            root["conversation"]["postTeaChoices"][0]["facts"] = JValue.CreateNull();
            Assert.Throws<ContentValidationException>(() => Load(4, root));
            root = Root(4);
            root["teaProfile"]["feedbackVariants"][0]["when"]["equals"] = 1;
            Assert.Throws<ContentValidationException>(() => Load(4, root));
            root = Root(4);
            root["conversation"]["postTeaChoices"][1]["id"] = root["conversation"]["postTeaChoices"][0]["id"].DeepClone();
            Assert.Throws<ContentValidationException>(() => Load(4, root));
        }
    }
}
