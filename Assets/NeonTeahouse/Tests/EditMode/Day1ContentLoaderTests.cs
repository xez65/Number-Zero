using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class Day1ContentLoaderTests
    {
        private const string CanonicalContentPath = "Assets/NeonTeahouse/Data/day1.json";
        private const string JsonNull = "null";
        private const string JsonBlankString = "\" \"";
        private const string JsonNotNumber = "\"not-a-number\"";

        [Test]
        public void Load_CanonicalContent_ProvidesRequiredDayOneSections()
        {
            var content = Day1ContentLoader.Load(TestFiles.Read(CanonicalContentPath));

            Assert.That(content.Prologue.Count, Is.EqualTo(4));
            Assert.That(content.IntroLines.Count, Is.EqualTo(5));
            Assert.That(content.Conversation.previewLines, Has.Length.EqualTo(3));
            Assert.That(content.Conversation.Choices.Count, Is.EqualTo(2));
            Assert.That(content.Customer.Id, Is.EqualTo("suyo"));
        }

        [Test]
        public void Load_UnsupportedSchema_IdentifiesSchemaVersion()
        {
            var json = Mutate("schemaVersion", MutationKind.Replace, "2");

            AssertInvalid(json, "schemaVersion");
        }

        // D3 parity: data/story.js:3 declares saveSchemaVersion and the web
        // prototype refuses a save whose stamp differs from it
        // (main_extended.js:205). For that to work the declaration itself has to
        // be trusted, so a content file that omits or garbles it is invalid.
        [Test]
        public void Load_MissingSaveSchemaVersion_IdentifiesSaveSchemaVersion()
        {
            var json = Mutate("saveSchemaVersion", MutationKind.Remove);

            AssertInvalid(json, "saveSchemaVersion");
        }

        [Test]
        public void Load_MissingStoryVersion_IdentifiesStoryVersion()
        {
            var json = Mutate("storyVersion", MutationKind.Remove);

            AssertInvalid(json, "storyVersion");
        }

        [TestCase("0")]
        [TestCase("-2")]
        [TestCase(JsonNull)]
        [TestCase(JsonNotNumber)]
        public void Load_InvalidSaveSchemaVersion_IdentifiesSaveSchemaVersion(string replacement)
        {
            var json = Mutate("saveSchemaVersion", MutationKind.Replace, replacement);

            AssertInvalid(json, "saveSchemaVersion");
        }

        [TestCase("0")]
        [TestCase(JsonNotNumber)]
        public void Load_InvalidStoryVersion_IdentifiesStoryVersion(string replacement)
        {
            var json = Mutate("storyVersion", MutationKind.Replace, replacement);

            AssertInvalid(json, "storyVersion");
        }

        [Test]
        public void Load_CanonicalContent_DeclaresTheWebSaveSchemaVersion()
        {
            var content = Day1ContentLoader.Load(TestFiles.Read(CanonicalContentPath));

            Assert.That(content.saveSchemaVersion, Is.EqualTo(2),
                "the web content file declares saveSchemaVersion 2 (data/story.js:3); " +
                "the Unity content must declare the number its saves carry.");
            Assert.That(content.storyVersion, Is.EqualTo(2));
        }

        [TestCase((string)null)]
        [TestCase("")]
        [TestCase(" \r\n\t")]
        [TestCase("{")]
        [TestCase("not-json")]
        public void Load_BlankOrInvalidJson_ThrowsContentValidationException(string json)
        {
            AssertInvalid(json, "JSON");
        }

        [TestCaseSource(nameof(InvalidContentCases))]
        public void Load_InvalidNestedContent_IdentifiesInvalidField(
            string path,
            MutationKind mutation,
            string replacementJson,
            string expectedField)
        {
            AssertInvalid(Mutate(path, mutation, replacementJson), expectedField);
        }

        [Test]
        public void Load_UnknownThresholdId_DefersValidationToEvaluator()
        {
            var json = Mutate(
                "teaProfile.grading.cRules[2].minAttributes[0].id",
                MutationKind.Replace,
                "\"future_attribute\"");

            var content = Day1ContentLoader.Load(json);

            Assert.That(
                content.teaProfile.grading.cRules[2].minAttributes[0].id,
                Is.EqualTo("future_attribute"));
        }

        private static IEnumerable<TestCaseData> InvalidContentCases()
        {
            // Existing top-level, container, and exact-count contracts.
            yield return RemoveCase("Load_MissingCustomer_Rejects", "customer", "customer");
            yield return ReplaceCase("Load_NullCustomer_Rejects", "customer", JsonNull, "customer");
            yield return ReplaceCase(
                "Load_WrongCustomer_Rejects",
                "customer.id",
                "\"not-suyo\"",
                "customer");
            yield return ReplaceCase("Load_NullPrologue_Rejects", "prologue", JsonNull, "prologue");
            yield return RemoveCase(
                "Load_WrongPrologueCount_Rejects",
                "prologue[3]",
                "prologue");
            yield return RemoveCase("Load_MissingIntroLines_Rejects", "introLines", "introLines");
            yield return RemoveCase(
                "Load_WrongIntroLineCount_Rejects",
                "introLines[4]",
                "introLines");
            yield return RemoveCase("Load_MissingArt_Rejects", "art", "art");
            yield return RemoveCase(
                "Load_MissingHistoricalAnchor_Rejects",
                "historicalAnchor",
                "historicalAnchor");
            yield return RemoveCase(
                "Load_MissingHistoricalFacts_Rejects",
                "historicalAnchor.facts",
                "historicalAnchor.facts");
            yield return ReplaceCase(
                "Load_EmptyHistoricalFacts_Rejects",
                "historicalAnchor.facts",
                "[]",
                "historicalAnchor.facts");
            yield return ReplaceCase(
                "Load_NullHistoricalFact_Rejects",
                "historicalAnchor.facts[0]",
                JsonNull,
                "historicalAnchor.facts[0]");
            yield return ReplaceCase(
                "Load_BlankHistoricalFact_Rejects",
                "historicalAnchor.facts[0]",
                JsonBlankString,
                "historicalAnchor.facts[0]");
            yield return ReplaceCase(
                "Load_WrongHistoricalFactType_Rejects",
                "historicalAnchor.facts[0]",
                "123",
                "historicalAnchor.facts[0]");
            yield return RemoveCase("Load_MissingObservation_Rejects", "observation", "observation");
            yield return RemoveCase(
                "Load_MissingObservationFacts_Rejects",
                "observation.facts",
                "observation.facts");
            yield return RemoveCase(
                "Load_MissingConversation_Rejects",
                "conversation",
                "conversation");
            yield return ReplaceCase(
                "Load_NullConversationPreview_Rejects",
                "conversation.previewLines",
                JsonNull,
                "conversation.previewLines");
            yield return RemoveCase(
                "Load_WrongConversationPreviewCount_Rejects",
                "conversation.previewLines[2]",
                "conversation.previewLines");
            yield return RemoveCase("Load_MissingTeaProfile_Rejects", "teaProfile", "teaProfile");
            yield return ReplaceCase(
                "Load_MissingTeaGrading_Rejects",
                "teaProfile.grading",
                JsonNull,
                "teaProfile.grading");
            yield return RemoveCase(
                "Load_MissingCRules_Rejects",
                "teaProfile.grading.cRules",
                "teaProfile.grading.cRules");
            yield return ReplaceCase(
                "Load_NullBRules_Rejects",
                "teaProfile.grading.bRules",
                JsonNull,
                "teaProfile.grading.bRules");
            yield return ReplaceCase(
                "Load_MissingGradeFeedback_Rejects",
                "teaProfile.gradeFeedback",
                JsonNull,
                "teaProfile.gradeFeedback");
            yield return RemoveCase(
                "Load_MissingGradeAFeedback_Rejects",
                "teaProfile.gradeFeedback.A",
                "teaProfile.gradeFeedback.A");
            yield return ReplaceCase(
                "Load_MissingGradeBFeedback_Rejects",
                "teaProfile.gradeFeedback.B",
                JsonNull,
                "teaProfile.gradeFeedback.B");
            yield return RemoveCase(
                "Load_MissingGradeCFeedback_Rejects",
                "teaProfile.gradeFeedback.C",
                "teaProfile.gradeFeedback.C");
            yield return ReplaceCase(
                "Load_NullDepartureLines_Rejects",
                "departureLines",
                JsonNull,
                "departureLines");
            yield return RemoveCase(
                "Load_WrongDepartureLineCount_Rejects",
                "departureLines[1]",
                "departureLines");
            yield return RemoveCase("Load_MissingBackroom_Rejects", "backroom", "backroom");

            // Customer state must not inherit JsonUtility's missing-number defaults.
            yield return RemoveCase(
                "Load_MissingCustomerInitial_Rejects",
                "customer.initial",
                "customer.initial");
            yield return RemoveCase(
                "Load_MissingCustomerTrust_Rejects",
                "customer.initial.trust",
                "customer.initial.trust");
            yield return RemoveCase(
                "Load_MissingCustomerStress_Rejects",
                "customer.initial.stress",
                "customer.initial.stress");
            yield return RemoveCase(
                "Load_MissingCustomerNostalgia_Rejects",
                "customer.initial.nostalgia",
                "customer.initial.nostalgia");
            yield return ReplaceCase(
                "Load_WrongCustomerStatType_Rejects",
                "customer.initial.stress",
                JsonNotNumber,
                "customer.initial.stress");
            yield return ReplaceCase(
                "Load_CustomerStatBelowRange_Rejects",
                "customer.initial.trust",
                "-1",
                "customer.initial.trust");
            yield return ReplaceCase(
                "Load_CustomerStatAboveRange_Rejects",
                "customer.initial.nostalgia",
                "101",
                "customer.initial.nostalgia");

            // Every downstream dialogue dereference must be safe.
            yield return ReplaceCase(
                "Load_NullPrologueEntry_Rejects",
                "prologue[0]",
                JsonNull,
                "prologue[0]");
            yield return ReplaceCase(
                "Load_BlankPrologueSpeaker_Rejects",
                "prologue[0].speaker",
                JsonBlankString,
                "prologue[0].speaker");
            yield return ReplaceCase(
                "Load_NullIntroEntry_Rejects",
                "introLines[0]",
                JsonNull,
                "introLines[0]");
            yield return ReplaceCase(
                "Load_BlankIntroText_Rejects",
                "introLines[0].text",
                JsonBlankString,
                "introLines[0].text");
            yield return ReplaceCase(
                "Load_NullPreviewEntry_Rejects",
                "conversation.previewLines[0]",
                JsonNull,
                "conversation.previewLines[0]");
            yield return ReplaceCase(
                "Load_BlankPreviewSpeaker_Rejects",
                "conversation.previewLines[0].speaker",
                JsonBlankString,
                "conversation.previewLines[0].speaker");
            yield return ReplaceCase(
                "Load_NullDepartureEntry_Rejects",
                "departureLines[0]",
                JsonNull,
                "departureLines[0]");
            yield return ReplaceCase(
                "Load_BlankDepartureText_Rejects",
                "departureLines[0].text",
                JsonBlankString,
                "departureLines[0].text");

            // Observation state is applied directly to the flow.
            yield return ReplaceCase(
                "Load_BlankObservationFact_Rejects",
                "observation.facts[0]",
                JsonBlankString,
                "observation.facts[0]");
            yield return RemoveCase(
                "Load_MissingObservationStressDelta_Rejects",
                "observation.stressDelta",
                "observation.stressDelta");
            yield return RemoveCase(
                "Load_MissingObservationNostalgiaDelta_Rejects",
                "observation.nostalgiaDelta",
                "observation.nostalgiaDelta");
            yield return ReplaceCase(
                "Load_WrongObservationDeltaType_Rejects",
                "observation.nostalgiaDelta",
                JsonNotNumber,
                "observation.nostalgiaDelta");

            // Choice IDs retain their exact-set contract and choice effects are complete.
            yield return ReplaceCase(
                "Load_NullChoices_Rejects",
                "conversation.choices",
                JsonNull,
                "conversation.choices");
            yield return RemoveCase(
                "Load_WrongChoiceCount_Rejects",
                "conversation.choices[1]",
                "conversation.choices");
            yield return ReplaceCase(
                "Load_DuplicateChoiceIds_Rejects",
                "conversation.choices[1].id",
                "\"preserve_variants\"",
                "conversation.choices");
            yield return ReplaceCase(
                "Load_UnknownChoiceId_Rejects",
                "conversation.choices[1].id",
                "\"unknown\"",
                "conversation.choices");
            yield return ReplaceCase(
                "Load_NullChoice_Rejects",
                "conversation.choices[1]",
                JsonNull,
                "conversation.choices[1]");
            yield return ReplaceCase(
                "Load_BlankChoiceLabel_Rejects",
                "conversation.choices[0].label",
                JsonBlankString,
                "conversation.choices[0].label");
            yield return ReplaceCase(
                "Load_BlankChoiceResponse_Rejects",
                "conversation.choices[0].response",
                JsonBlankString,
                "conversation.choices[0].response");
            yield return RemoveCase(
                "Load_MissingChoiceUnderstandingGain_Rejects",
                "conversation.choices[0].understandingGain",
                "conversation.choices[0].understandingGain");
            yield return ReplaceCase(
                "Load_WrongChoiceUnderstandingGainType_Rejects",
                "conversation.choices[0].understandingGain",
                JsonNotNumber,
                "conversation.choices[0].understandingGain");
            yield return ReplaceCase(
                "Load_EmptyChoiceFacts_Rejects",
                "conversation.choices[0].facts",
                "[]",
                "conversation.choices[0].facts");
            yield return ReplaceCase(
                "Load_BlankChoiceFact_Rejects",
                "conversation.choices[0].facts[0]",
                JsonBlankString,
                "conversation.choices[0].facts[0]");
            yield return RemoveCase(
                "Load_MissingChoiceFlags_Rejects",
                "conversation.choices[0].flags",
                "conversation.choices[0].flags");
            yield return ReplaceCase(
                "Load_NullChoiceFlags_Rejects",
                "conversation.choices[0].flags",
                JsonNull,
                "conversation.choices[0].flags");
            yield return RemoveCase(
                "Load_MissingPreservationFlag_Rejects",
                "conversation.choices[0].flags.day1_preservation",
                "conversation.choices[0].flags.day1_preservation");
            yield return ReplaceCase(
                "Load_BlankPreservationFlag_Rejects",
                "conversation.choices[0].flags.day1_preservation",
                JsonBlankString,
                "conversation.choices[0].flags.day1_preservation");

            // Ideal recipe and target values are read directly by tea grading.
            yield return RemoveCase("Load_MissingIdealTea_Rejects", "teaProfile.ideal", "teaProfile.ideal");
            yield return ReplaceCase(
                "Load_BlankIdealBase_Rejects",
                "teaProfile.ideal.base",
                JsonBlankString,
                "teaProfile.ideal.base");
            yield return ReplaceCase(
                "Load_BlankIdealAddon_Rejects",
                "teaProfile.ideal.addon",
                JsonBlankString,
                "teaProfile.ideal.addon");
            yield return RemoveCase(
                "Load_MissingIdealTemperature_Rejects",
                "teaProfile.ideal.temperature",
                "teaProfile.ideal.temperature");
            yield return ReplaceCase(
                "Load_WrongIdealTemperatureCount_Rejects",
                "teaProfile.ideal.temperature",
                "[70]",
                "teaProfile.ideal.temperature");
            yield return ReplaceCase(
                "Load_WrongIdealTemperatureType_Rejects",
                "teaProfile.ideal.temperature[0]",
                JsonNotNumber,
                "teaProfile.ideal.temperature[0]");
            yield return ReplaceCase(
                "Load_DescendingIdealTemperature_Rejects",
                "teaProfile.ideal.temperature",
                "[82,70]",
                "teaProfile.ideal.temperature");
            yield return RemoveCase(
                "Load_MissingIdealSteep_Rejects",
                "teaProfile.ideal.steep",
                "teaProfile.ideal.steep");
            yield return ReplaceCase(
                "Load_WrongIdealSteepCount_Rejects",
                "teaProfile.ideal.steep",
                "[30]",
                "teaProfile.ideal.steep");
            yield return ReplaceCase(
                "Load_NullIdealSteepValue_Rejects",
                "teaProfile.ideal.steep[1]",
                JsonNull,
                "teaProfile.ideal.steep[1]");
            yield return ReplaceCase(
                "Load_DescendingIdealSteep_Rejects",
                "teaProfile.ideal.steep",
                "[55,30]",
                "teaProfile.ideal.steep");
            yield return RemoveCase(
                "Load_MissingTargetAttributes_Rejects",
                "teaProfile.targetAttributes",
                "teaProfile.targetAttributes");
            yield return RemoveCase(
                "Load_MissingTargetWarm_Rejects",
                "teaProfile.targetAttributes.warm",
                "teaProfile.targetAttributes.warm");
            yield return RemoveCase(
                "Load_MissingTargetCalm_Rejects",
                "teaProfile.targetAttributes.calm",
                "teaProfile.targetAttributes.calm");
            yield return RemoveCase(
                "Load_MissingTargetMemory_Rejects",
                "teaProfile.targetAttributes.memory",
                "teaProfile.targetAttributes.memory");
            yield return RemoveCase(
                "Load_MissingTargetBitter_Rejects",
                "teaProfile.targetAttributes.bitter",
                "teaProfile.targetAttributes.bitter");
            yield return ReplaceCase(
                "Load_WrongTargetAttributeType_Rejects",
                "teaProfile.targetAttributes.calm",
                JsonNotNumber,
                "teaProfile.targetAttributes.calm");

            // Rule arrays are a fixed Day 1 decision table with explicit fields.
            yield return RemoveCase(
                "Load_WrongCRuleCount_Rejects",
                "teaProfile.grading.cRules[3]",
                "teaProfile.grading.cRules");
            yield return RemoveCase(
                "Load_WrongBRuleCount_Rejects",
                "teaProfile.grading.bRules[1]",
                "teaProfile.grading.bRules");
            yield return ReplaceCase(
                "Load_NullCRule_Rejects",
                "teaProfile.grading.cRules[0]",
                JsonNull,
                "teaProfile.grading.cRules[0]");
            yield return ReplaceCase(
                "Load_NullBRule_Rejects",
                "teaProfile.grading.bRules[0]",
                JsonNull,
                "teaProfile.grading.bRules[0]");
            yield return RemoveCase(
                "Load_MissingRuleBases_Rejects",
                "teaProfile.grading.cRules[0].bases",
                "teaProfile.grading.cRules[0].bases");
            yield return RemoveCase(
                "Load_MissingRuleAddons_Rejects",
                "teaProfile.grading.cRules[0].addons",
                "teaProfile.grading.cRules[0].addons");
            yield return RemoveCase(
                "Load_MissingRuleMinAttributes_Rejects",
                "teaProfile.grading.cRules[0].minAttributes",
                "teaProfile.grading.cRules[0].minAttributes");
            yield return RemoveCase(
                "Load_MissingRuleMaxAttributes_Rejects",
                "teaProfile.grading.cRules[0].maxAttributes",
                "teaProfile.grading.cRules[0].maxAttributes");
            yield return ReplaceCase(
                "Load_BlankRuleBaseFilter_Rejects",
                "teaProfile.grading.cRules[0].bases",
                "[\" \"]",
                "teaProfile.grading.cRules[0].bases[0]");
            yield return ReplaceCase(
                "Load_BlankRuleAddonFilter_Rejects",
                "teaProfile.grading.cRules[0].addons",
                "[\" \"]",
                "teaProfile.grading.cRules[0].addons[0]");
            yield return RemoveCase(
                "Load_MissingRuleMinTemperature_Rejects",
                "teaProfile.grading.cRules[0].minTemperature",
                "teaProfile.grading.cRules[0].minTemperature");
            yield return RemoveCase(
                "Load_MissingRuleMinSteep_Rejects",
                "teaProfile.grading.cRules[0].minSteep",
                "teaProfile.grading.cRules[0].minSteep");
            yield return ReplaceCase(
                "Load_WrongRuleScalarType_Rejects",
                "teaProfile.grading.cRules[0].minSteep",
                JsonNotNumber,
                "teaProfile.grading.cRules[0].minSteep");
            yield return ReplaceCase(
                "Load_NullMinThreshold_Rejects",
                "teaProfile.grading.cRules[2].minAttributes[0]",
                JsonNull,
                "teaProfile.grading.cRules[2].minAttributes[0]");
            yield return ReplaceCase(
                "Load_NullMaxThreshold_Rejects",
                "teaProfile.grading.bRules[0].maxAttributes[0]",
                JsonNull,
                "teaProfile.grading.bRules[0].maxAttributes[0]");
            yield return ReplaceCase(
                "Load_BlankThresholdId_Rejects",
                "teaProfile.grading.cRules[2].minAttributes[0].id",
                JsonBlankString,
                "teaProfile.grading.cRules[2].minAttributes[0].id");
            yield return RemoveCase(
                "Load_MissingThresholdValue_Rejects",
                "teaProfile.grading.cRules[2].minAttributes[0].value",
                "teaProfile.grading.cRules[2].minAttributes[0].value");
            yield return ReplaceCase(
                "Load_WrongThresholdValueType_Rejects",
                "teaProfile.grading.bRules[0].maxAttributes[0].value",
                JsonNotNumber,
                "teaProfile.grading.bRules[0].maxAttributes[0].value");

            // All three grade outcomes are safe to render and apply to flow state.
            yield return ReplaceCase(
                "Load_BlankGradeATitle_Rejects",
                "teaProfile.gradeFeedback.A.title",
                JsonBlankString,
                "teaProfile.gradeFeedback.A.title");
            yield return ReplaceCase(
                "Load_BlankGradeAText_Rejects",
                "teaProfile.gradeFeedback.A.text",
                JsonBlankString,
                "teaProfile.gradeFeedback.A.text");
            yield return ReplaceCase(
                "Load_BlankGradeAQuote_Rejects",
                "teaProfile.gradeFeedback.A.quote",
                JsonBlankString,
                "teaProfile.gradeFeedback.A.quote");
            yield return RemoveCase(
                "Load_MissingGradeAMemoryGain_Rejects",
                "teaProfile.gradeFeedback.A.memoryGain",
                "teaProfile.gradeFeedback.A.memoryGain");
            yield return RemoveCase(
                "Load_MissingGradeAUnderstandingGain_Rejects",
                "teaProfile.gradeFeedback.A.understandingGain",
                "teaProfile.gradeFeedback.A.understandingGain");
            yield return ReplaceCase(
                "Load_WrongGradeGainType_Rejects",
                "teaProfile.gradeFeedback.A.memoryGain",
                JsonNotNumber,
                "teaProfile.gradeFeedback.A.memoryGain");
            yield return ReplaceCase(
                "Load_EmptyGradeAFacts_Rejects",
                "teaProfile.gradeFeedback.A.facts",
                "[]",
                "teaProfile.gradeFeedback.A.facts");
            yield return ReplaceCase(
                "Load_BlankGradeAFact_Rejects",
                "teaProfile.gradeFeedback.A.facts[0]",
                JsonBlankString,
                "teaProfile.gradeFeedback.A.facts[0]");
            yield return ReplaceCase(
                "Load_BlankGradeBTitle_Rejects",
                "teaProfile.gradeFeedback.B.title",
                JsonBlankString,
                "teaProfile.gradeFeedback.B.title");
            yield return ReplaceCase(
                "Load_BlankGradeBText_Rejects",
                "teaProfile.gradeFeedback.B.text",
                JsonBlankString,
                "teaProfile.gradeFeedback.B.text");
            yield return RemoveCase(
                "Load_MissingGradeBMemoryGain_Rejects",
                "teaProfile.gradeFeedback.B.memoryGain",
                "teaProfile.gradeFeedback.B.memoryGain");
            yield return RemoveCase(
                "Load_MissingGradeBUnderstandingGain_Rejects",
                "teaProfile.gradeFeedback.B.understandingGain",
                "teaProfile.gradeFeedback.B.understandingGain");
            yield return ReplaceCase(
                "Load_BlankGradeBFact_Rejects",
                "teaProfile.gradeFeedback.B.facts[0]",
                JsonBlankString,
                "teaProfile.gradeFeedback.B.facts[0]");
            yield return ReplaceCase(
                "Load_BlankGradeCQuote_Rejects",
                "teaProfile.gradeFeedback.C.quote",
                JsonBlankString,
                "teaProfile.gradeFeedback.C.quote");
            yield return RemoveCase(
                "Load_MissingGradeCMemoryGain_Rejects",
                "teaProfile.gradeFeedback.C.memoryGain",
                "teaProfile.gradeFeedback.C.memoryGain");
            yield return RemoveCase(
                "Load_MissingGradeCUnderstandingGain_Rejects",
                "teaProfile.gradeFeedback.C.understandingGain",
                "teaProfile.gradeFeedback.C.understandingGain");
            yield return ReplaceCase(
                "Load_EmptyGradeCFacts_Rejects",
                "teaProfile.gradeFeedback.C.facts",
                "[]",
                "teaProfile.gradeFeedback.C.facts");
        }

        private static TestCaseData RemoveCase(string name, string path, string expectedField)
        {
            return InvalidCase(name, path, MutationKind.Remove, null, expectedField);
        }

        private static TestCaseData ReplaceCase(
            string name,
            string path,
            string replacementJson,
            string expectedField)
        {
            return InvalidCase(name, path, MutationKind.Replace, replacementJson, expectedField);
        }

        private static TestCaseData InvalidCase(
            string name,
            string path,
            MutationKind mutation,
            string replacementJson,
            string expectedField)
        {
            return new TestCaseData(path, mutation, replacementJson, expectedField).SetName(name);
        }

        private static string Mutate(
            string path,
            MutationKind mutation,
            string replacementJson = null)
        {
            var root = JObject.Parse(TestFiles.Read(CanonicalContentPath));
            var token = root.SelectToken(path);
            if (token == null)
            {
                throw new InvalidOperationException("Canonical content path was not found: " + path);
            }

            if (mutation == MutationKind.Remove)
            {
                var property = token.Parent as JProperty;
                if (property != null)
                {
                    property.Remove();
                }
                else
                {
                    token.Remove();
                }
            }
            else
            {
                token.Replace(JToken.Parse(replacementJson));
            }

            return root.ToString(Formatting.None);
        }

        private static void AssertInvalid(string json, string expectedField)
        {
            var exception = Assert.Throws<ContentValidationException>(() => Day1ContentLoader.Load(json));
            Assert.That(exception.Message, Does.Contain(expectedField));
        }

        public enum MutationKind
        {
            Remove,
            Replace
        }
    }
}
