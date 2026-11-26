using System;
using System.Collections.Generic;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using UnityEngine;

namespace NeonTeahouse.Content
{
    public sealed class ContentValidationException : Exception
    {
        public ContentValidationException(string message)
            : base(message)
        {
        }

        public ContentValidationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    public static class Day1ContentLoader
    {
        private const int SupportedSchemaVersion = 1;

        public static Day1Content Load(string json)
        {
            return Load(json, DayContentShape.Day1);
        }

        public static Day1Content Load(string json, DayContentShape shape)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ContentValidationException("Day 1 content JSON must not be blank.");
            }

            if (shape == null)
            {
                throw new ArgumentNullException(nameof(shape));
            }

            // JsonUtility materializes missing numbers as zero, so preserve raw shape for
            // presence checks. Same reason it keeps the strings: this file is the only place
            // the two sides of a content bug can be told apart.
            var jsonRoot = ReadJsonShape(json);
            var content = new Day1Content();
            try
            {
                JsonUtility.FromJsonOverwrite(json, content);
            }
            catch (Exception exception)
            {
                throw new ContentValidationException("Day 1 content JSON is invalid.", exception);
            }

            Validate(content, jsonRoot, shape);
            return content;
        }

        private static void Validate(
            Day1Content content,
            XmlElement jsonRoot,
            DayContentShape shape)
        {
            if (content.schemaVersion != SupportedSchemaVersion)
            {
                throw new ContentValidationException("schemaVersion must be 1.");
            }

            // D3: the number a save is stamped with is declared by the content file,
            // the way data/story.js:3 declares saveSchemaVersion for the web build.
            // A save whose stamp differs from this declaration is incompatible, so the
            // declaration itself has to be trusted: JsonUtility would silently turn a
            // missing or garbled number into 0, hence the raw shape check first.
            RequireJsonChild(jsonRoot, "storyVersion", "number", "storyVersion");
            RequireJsonChild(jsonRoot, "saveSchemaVersion", "number", "saveSchemaVersion");
            if (content.storyVersion <= 0)
            {
                throw new ContentValidationException("storyVersion must be a positive number.");
            }

            if (content.saveSchemaVersion <= 0)
            {
                throw new ContentValidationException(
                    "saveSchemaVersion must be a positive number.");
            }

            var customerJson = RequireJsonChild(jsonRoot, "customer", "object", "customer");
            ValidateCustomer(content.customer, customerJson, shape);

            var prologueJson = RequireJsonChild(jsonRoot, "prologue", "array", "prologue");
            ValidateDialogueLines(
                content.prologue,
                prologueJson,
                ResolveCount(shape.PrologueCount, content.prologue, "prologue"),
                "prologue");

            var introLinesJson = RequireJsonChild(jsonRoot, "introLines", "array", "introLines");
            ValidateDialogueLines(
                content.introLines,
                introLinesJson,
                ResolveCount(shape.IntroLineCount, content.introLines, "introLines"),
                "introLines");

            RequireJsonChild(jsonRoot, "art", "object", "art");
            if (content.art == null)
            {
                throw new ContentValidationException("art is required.");
            }

            var historicalAnchorJson = RequireJsonChild(
                jsonRoot,
                "historicalAnchor",
                "object",
                "historicalAnchor");
            ValidateHistoricalAnchor(content.historicalAnchor, historicalAnchorJson);

            var observationJson = RequireJsonChild(
                jsonRoot,
                "observation",
                "object",
                "observation");
            ValidateObservation(content.observation, observationJson);

            var conversationJson = RequireJsonChild(
                jsonRoot,
                "conversation",
                "object",
                "conversation");
            ValidateConversation(content.conversation, conversationJson, shape);

            var teaProfileJson = RequireJsonChild(
                jsonRoot,
                "teaProfile",
                "object",
                "teaProfile");
            ValidateTeaProfile(content.teaProfile, teaProfileJson, shape);

            var departureLinesJson = RequireJsonChild(
                jsonRoot,
                "departureLines",
                "array",
                "departureLines");
            ValidateDialogueLines(
                content.departureLines,
                departureLinesJson,
                ResolveCount(shape.DepartureLineCount, content.departureLines, "departureLines"),
                "departureLines");

            RequireJsonChild(jsonRoot, "backroom", "object", "backroom");
            if (content.backroom == null)
            {
                throw new ContentValidationException("backroom is required.");
            }

            ValidateOptionalConditionalLines(
                content.supportingBeatLines,
                jsonRoot,
                "supportingBeatLines");
            ValidateOptionalConditionalLines(
                content.postConversationLines,
                jsonRoot,
                "postConversationLines");
            ValidateOptionalDepartureVariants(
                content.departureVariants,
                jsonRoot,
                "departureVariants");
            ValidateOptionalIdentityRevealLines(
                content.identityRevealLines,
                jsonRoot,
                "identityRevealLines");
            // JsonUtility in 6000.5.8f1 hands back a fresh empty GateContent for a gate key the file
            // never mentions (the four array-typed blocks above do come back null, an object-typed
            // field does not), so "absent" is written back to null from the raw shape before the
            // optional checks read it. Day1ConditionalContentTests
            // .CanonicalFile_CarriesNoneOfTheFiveBlocks_AllAreNull is the evidence for this line.
            if (FindJsonChild(jsonRoot, "gate") == null)
            {
                content.gate = null;
            }

            ValidateOptionalGate(content.gate, jsonRoot, "gate");
        }

        private static void ValidateCustomer(
            CharacterContent customer,
            XmlElement customerJson,
            DayContentShape shape)
        {
            if (customer == null)
            {
                throw new ContentValidationException("customer is required.");
            }

            RequireJsonChild(customerJson, "id", "string", "customer.id");
            if (shape.CustomerId != null &&
                !string.Equals(customer.id, shape.CustomerId, StringComparison.Ordinal))
            {
                throw new ContentValidationException(
                    "customer.id must be " + shape.CustomerId + ".");
            }

            var initialJson = RequireJsonChild(
                customerJson,
                "initial",
                "object",
                "customer.initial");
            if (customer.initial == null)
            {
                throw new ContentValidationException("customer.initial is required.");
            }

            ValidateStat(customer.initial.trust, initialJson, "trust", "customer.initial.trust");
            ValidateStat(customer.initial.stress, initialJson, "stress", "customer.initial.stress");
            ValidateStat(
                customer.initial.nostalgia,
                initialJson,
                "nostalgia",
                "customer.initial.nostalgia");
        }

        private static void ValidateStat(
            int value,
            XmlElement statsJson,
            string jsonName,
            string fieldName)
        {
            RequireJsonChild(statsJson, jsonName, "number", fieldName);
            if (value < 0 || value > 100)
            {
                throw new ContentValidationException(fieldName + " must be between 0 and 100.");
            }
        }

        private static void ValidateDialogueLines(
            DialogueLine[] lines,
            XmlElement linesJson,
            int expectedCount,
            string fieldName)
        {
            RequireCount(lines, expectedCount, fieldName);
            var lineJson = RequireJsonArrayElements(
                linesJson,
                expectedCount,
                "object",
                fieldName);

            for (var index = 0; index < lines.Length; index++)
            {
                var indexedField = fieldName + "[" + index + "]";
                var line = lines[index];
                if (line == null)
                {
                    throw new ContentValidationException(indexedField + " must be a dialogue object.");
                }

                ValidateRequiredString(
                    line.speaker,
                    lineJson[index],
                    "speaker",
                    indexedField + ".speaker");
                ValidateRequiredString(
                    line.text,
                    lineJson[index],
                    "text",
                    indexedField + ".text");
            }
        }

        private static void ValidateHistoricalAnchor(
            HistoricalAnchorContent historicalAnchor,
            XmlElement historicalAnchorJson)
        {
            if (historicalAnchor == null)
            {
                throw new ContentValidationException("historicalAnchor is required.");
            }

            var factsJson = RequireJsonChild(
                historicalAnchorJson,
                "facts",
                "array",
                "historicalAnchor.facts");
            ValidateStringArray(
                historicalAnchor.facts,
                factsJson,
                "historicalAnchor.facts",
                true);
        }

        private static void ValidateObservation(
            ObservationContent observation,
            XmlElement observationJson)
        {
            if (observation == null)
            {
                throw new ContentValidationException("observation is required.");
            }

            var factsJson = RequireJsonChild(
                observationJson,
                "facts",
                "array",
                "observation.facts");
            ValidateStringArray(observation.facts, factsJson, "observation.facts", true);
            RequireJsonChild(
                observationJson,
                "stressDelta",
                "number",
                "observation.stressDelta");
            RequireJsonChild(
                observationJson,
                "nostalgiaDelta",
                "number",
                "observation.nostalgiaDelta");
        }

        private static void ValidateConversation(
            ConversationContent conversation,
            XmlElement conversationJson,
            DayContentShape shape)
        {
            if (conversation == null)
            {
                throw new ContentValidationException("conversation is required.");
            }

            var previewLinesJson = RequireJsonChild(
                conversationJson,
                "previewLines",
                "array",
                "conversation.previewLines");
            ValidateDialogueLines(
                conversation.previewLines,
                previewLinesJson,
                ResolveCount(
                    shape.PreviewLineCount,
                    conversation.previewLines,
                    "conversation.previewLines"),
                "conversation.previewLines");

            var choicesJson = RequireJsonChild(
                conversationJson,
                "choices",
                "array",
                "conversation.choices");
            ValidateChoices(conversation.choices, choicesJson, shape);

            var postChoicesJson = FindJsonChild(conversationJson, "postTeaChoices");
            var postPromptJson = FindJsonChild(conversationJson, "postTeaPrompt");
            if (postChoicesJson == null && postPromptJson == null)
            {
                conversation.postTeaChoices = null;
                conversation.postTeaPrompt = null;
                return;
            }

            ValidateRequiredString(conversation.postTeaPrompt, conversationJson,
                "postTeaPrompt", "conversation.postTeaPrompt");
            postChoicesJson = RequireJsonChild(conversationJson, "postTeaChoices", "array",
                "conversation.postTeaChoices");
            ValidateChoices(conversation.postTeaChoices, postChoicesJson, shape, true);
        }

        private static void ValidateChoices(
            ConversationChoice[] choices,
            XmlElement choicesJson,
            DayContentShape shape,
            bool postTea = false)
        {
            var fieldName = postTea ? "conversation.postTeaChoices" : "conversation.choices";
            var declaredIds = postTea ? new[] { "not_yet_forgiven", "try_to_forgive" } : shape.ChoiceIds;
            if (postTea && shape.Day != 4)
                throw new ContentValidationException("postTeaChoices are only declared for Day 4.");
            var expectedChoiceCount = ResolveCount(
                postTea ? 2 : shape.ChoiceCount,
                choices,
                fieldName);
            RequireCount(choices, expectedChoiceCount, fieldName);
            var choiceJson = RequireJsonArrayElements(
                choicesJson,
                expectedChoiceCount,
                "object",
                "conversation.choices");

            var choiceIds = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < choices.Length; index++)
            {
                var indexedField = fieldName + "[" + index + "]";
                var choice = choices[index];
                if (choice == null)
                {
                    throw new ContentValidationException(indexedField + " must be a choice object.");
                }

                RequireJsonChild(choiceJson[index], "id", "string", indexedField + ".id");
                if (declaredIds != null && !IsDeclaredChoiceId(choice.id, declaredIds))
                {
                    throw new ContentValidationException(
                        "conversation.choices contains an unknown choice id: " + choice.id + ".");
                }

                if (!choiceIds.Add(choice.id))
                {
                    throw new ContentValidationException(
                        "conversation.choices contains a duplicate choice id: " + choice.id + ".");
                }

                ValidateRequiredString(
                    choice.label,
                    choiceJson[index],
                    "label",
                    indexedField + ".label");
                ValidateRequiredString(
                    choice.response,
                    choiceJson[index],
                    "response",
                    indexedField + ".response");
                if (postTea && FindJsonChild(choiceJson[index], "understandingGain") == null)
                    choice.understandingGain = 0;
                else
                    RequireJsonChild(choiceJson[index], "understandingGain", "number",
                        indexedField + ".understandingGain");

                if (postTea && FindJsonChild(choiceJson[index], "facts") == null)
                    choice.facts = new string[0];
                else
                {
                    var factsJson = RequireJsonChild(choiceJson[index], "facts", "array", indexedField + ".facts");
                    ValidateStringArray(choice.facts, factsJson, indexedField + ".facts", !postTea);
                }

                var flagsJson = RequireJsonChild(
                    choiceJson[index],
                    "flags",
                    "object",
                    indexedField + ".flags");
                if (choice.flags == null)
                {
                    throw new ContentValidationException(indexedField + ".flags is required.");
                }

                if (!postTea && shape.Day == 1)
                {
                    ValidateRequiredString(
                        choice.flags.day1_preservation,
                        flagsJson,
                        "day1_preservation",
                        indexedField + ".flags.day1_preservation");
                }

                NormaliseChoiceFlags(
                    choice.flags,
                    flagsJson,
                    indexedField + ".flags");
            }

            if (declaredIds != null)
            {
                for (var index = 0; index < declaredIds.Length; index++)
                {
                    if (!choiceIds.Contains(declaredIds[index]))
                    {
                        throw new ContentValidationException(
                            fieldName + " must contain " +
                            string.Join(" and ", declaredIds) + ".");
                    }
                }
            }
        }

        private static bool IsDeclaredChoiceId(string choiceId, string[] declaredChoiceIds)
        {
            for (var index = 0; index < declaredChoiceIds.Length; index++)
            {
                if (string.Equals(choiceId, declaredChoiceIds[index], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static void ValidateTeaProfile(
            TeaProfileContent teaProfile,
            XmlElement teaProfileJson,
            DayContentShape shape)
        {
            if (teaProfile == null)
            {
                throw new ContentValidationException("teaProfile is required.");
            }

            var idealJson = RequireJsonChild(
                teaProfileJson,
                "ideal",
                "object",
                "teaProfile.ideal");
            ValidateIdealTea(teaProfile.ideal, idealJson);

            var targetAttributesJson = RequireJsonChild(
                teaProfileJson,
                "targetAttributes",
                "object",
                "teaProfile.targetAttributes");
            ValidateTargetAttributes(teaProfile.targetAttributes, targetAttributesJson, shape);

            var gradingJson = RequireJsonChild(
                teaProfileJson,
                "grading",
                "object",
                "teaProfile.grading");
            ValidateGrading(teaProfile.grading, gradingJson, shape);

            var gradeFeedbackJson = RequireJsonChild(
                teaProfileJson,
                "gradeFeedback",
                "object",
                "teaProfile.gradeFeedback");
            ValidateGradeFeedback(teaProfile.gradeFeedback, gradeFeedbackJson);
            ValidateOptionalConditionalLines(teaProfile.feedbackVariants, teaProfileJson, "feedbackVariants");
        }

        private static void ValidateIdealTea(IdealTea ideal, XmlElement idealJson)
        {
            if (ideal == null)
            {
                throw new ContentValidationException("teaProfile.ideal is required.");
            }

            ValidateRequiredString(ideal.@base, idealJson, "base", "teaProfile.ideal.base");
            ValidateRequiredString(ideal.addon, idealJson, "addon", "teaProfile.ideal.addon");

            var temperatureJson = RequireJsonChild(
                idealJson,
                "temperature",
                "array",
                "teaProfile.ideal.temperature");
            ValidateNumericRange(
                ideal.temperature,
                temperatureJson,
                "teaProfile.ideal.temperature");

            var steepJson = RequireJsonChild(
                idealJson,
                "steep",
                "array",
                "teaProfile.ideal.steep");
            ValidateNumericRange(ideal.steep, steepJson, "teaProfile.ideal.steep");
        }

        private static void ValidateNumericRange(
            int[] values,
            XmlElement valuesJson,
            string fieldName)
        {
            RequireCount(values, 2, fieldName);
            RequireJsonArrayElements(valuesJson, 2, "number", fieldName);
            if (values[0] > values[1])
            {
                throw new ContentValidationException(
                    fieldName + " lower bound must not exceed its upper bound.");
            }
        }

        private static void ValidateTargetAttributes(
            TeaAttributeContent targetAttributes,
            XmlElement targetAttributesJson,
            DayContentShape shape)
        {
            if (targetAttributes == null)
                throw new ContentValidationException("teaProfile.targetAttributes is required.");

            var required = shape.TargetAttributeIds;
            if (required != null)
                foreach (var id in required)
                    RequireJsonChild(targetAttributesJson, id, "number", "teaProfile.targetAttributes." + id);

            var count = 0;
            foreach (XmlNode node in targetAttributesJson.ChildNodes)
            {
                var element = node as XmlElement;
                if (element == null) continue;
                count++;
                var field = typeof(TeaAttributeContent).GetField(element.LocalName);
                if (field == null || !IsJsonType(element, "number"))
                    throw new ContentValidationException("teaProfile.targetAttributes contains an unknown or nonnumeric member: " + element.LocalName);
                var value = (float)field.GetValue(targetAttributes);
                if (float.IsNaN(value) || float.IsInfinity(value))
                    throw new ContentValidationException("teaProfile.targetAttributes must contain finite numbers.");
            }
            if (count == 0) throw new ContentValidationException("teaProfile.targetAttributes must not be empty.");
        }

        private static void ValidateGrading(TeaGrading grading, XmlElement gradingJson, DayContentShape shape)
        {
            if (grading == null)
            {
                throw new ContentValidationException("teaProfile.grading is required.");
            }

            var cRulesJson = RequireJsonChild(
                gradingJson,
                "cRules",
                "array",
                "teaProfile.grading.cRules");
            ValidateRules(grading.cRules, cRulesJson,
                ResolveCount(shape.CRuleCount, grading.cRules, "teaProfile.grading.cRules"), "teaProfile.grading.cRules");

            var bRulesJson = RequireJsonChild(
                gradingJson,
                "bRules",
                "array",
                "teaProfile.grading.bRules");
            ValidateRules(grading.bRules, bRulesJson,
                ResolveCount(shape.BRuleCount, grading.bRules, "teaProfile.grading.bRules"), "teaProfile.grading.bRules");
        }

        private static void ValidateRules(
            TeaRule[] rules,
            XmlElement rulesJson,
            int expectedCount,
            string fieldName)
        {
            RequireCount(rules, expectedCount, fieldName);
            var ruleJson = RequireJsonArrayElements(
                rulesJson,
                expectedCount,
                "object",
                fieldName);

            for (var index = 0; index < rules.Length; index++)
            {
                var indexedField = fieldName + "[" + index + "]";
                var rule = rules[index];
                if (rule == null)
                {
                    throw new ContentValidationException(indexedField + " must be a rule object.");
                }

                var basesJson = RequireJsonChild(
                    ruleJson[index],
                    "bases",
                    "array",
                    indexedField + ".bases");
                ValidateStringArray(rule.bases, basesJson, indexedField + ".bases", false);

                var addonsJson = RequireJsonChild(
                    ruleJson[index],
                    "addons",
                    "array",
                    indexedField + ".addons");
                ValidateStringArray(rule.addons, addonsJson, indexedField + ".addons", false);

                RequireJsonChild(
                    ruleJson[index],
                    "minTemperature",
                    "number",
                    indexedField + ".minTemperature");
                RequireJsonChild(
                    ruleJson[index],
                    "minSteep",
                    "number",
                    indexedField + ".minSteep");

                var minAttributesJson = RequireJsonChild(
                    ruleJson[index],
                    "minAttributes",
                    "array",
                    indexedField + ".minAttributes");
                ValidateThresholds(
                    rule.minAttributes,
                    minAttributesJson,
                    indexedField + ".minAttributes");

                var maxAttributesJson = RequireJsonChild(
                    ruleJson[index],
                    "maxAttributes",
                    "array",
                    indexedField + ".maxAttributes");
                ValidateThresholds(
                    rule.maxAttributes,
                    maxAttributesJson,
                    indexedField + ".maxAttributes");
            }
        }

        private static void ValidateThresholds(
            AttributeThreshold[] thresholds,
            XmlElement thresholdsJson,
            string fieldName)
        {
            if (thresholds == null)
            {
                throw new ContentValidationException(fieldName + " is required.");
            }

            var thresholdJson = RequireJsonArrayElements(thresholdsJson, "object", fieldName);
            if (thresholds.Length != thresholdJson.Length)
            {
                throw new ContentValidationException(fieldName + " contains invalid entries.");
            }

            for (var index = 0; index < thresholds.Length; index++)
            {
                var indexedField = fieldName + "[" + index + "]";
                var threshold = thresholds[index];
                if (threshold == null)
                {
                    throw new ContentValidationException(indexedField + " must be a threshold object.");
                }

                ValidateRequiredString(
                    threshold.id,
                    thresholdJson[index],
                    "id",
                    indexedField + ".id");
                RequireJsonChild(
                    thresholdJson[index],
                    "value",
                    "number",
                    indexedField + ".value");
            }
        }

        private static void ValidateGradeFeedback(
            FeedbackSet feedback,
            XmlElement feedbackJson)
        {
            if (feedback == null)
            {
                throw new ContentValidationException("teaProfile.gradeFeedback is required.");
            }

            var gradeAJson = RequireJsonChild(
                feedbackJson,
                "A",
                "object",
                "teaProfile.gradeFeedback.A");
            ValidateFeedback(feedback.A, gradeAJson, "teaProfile.gradeFeedback.A");

            var gradeBJson = RequireJsonChild(
                feedbackJson,
                "B",
                "object",
                "teaProfile.gradeFeedback.B");
            ValidateFeedback(feedback.B, gradeBJson, "teaProfile.gradeFeedback.B");

            var gradeCJson = RequireJsonChild(
                feedbackJson,
                "C",
                "object",
                "teaProfile.gradeFeedback.C");
            ValidateFeedback(feedback.C, gradeCJson, "teaProfile.gradeFeedback.C");
        }

        private static void ValidateFeedback(
            FeedbackContent feedback,
            XmlElement feedbackJson,
            string fieldName)
        {
            if (feedback == null)
            {
                throw new ContentValidationException(fieldName + " is required.");
            }

            ValidateRequiredString(feedback.title, feedbackJson, "title", fieldName + ".title");
            ValidateRequiredString(feedback.text, feedbackJson, "text", fieldName + ".text");
            ValidateRequiredString(feedback.quote, feedbackJson, "quote", fieldName + ".quote");
            RequireJsonChild(feedbackJson, "memoryGain", "number", fieldName + ".memoryGain");
            RequireJsonChild(
                feedbackJson,
                "understandingGain",
                "number",
                fieldName + ".understandingGain");

            var factsJson = RequireJsonChild(feedbackJson, "facts", "array", fieldName + ".facts");
            ValidateStringArray(feedback.facts, factsJson, fieldName + ".facts", true);
            if (FindJsonChild(feedbackJson, "flags") == null)
            {
                feedback.flags = null;
            }
            else
            {
                var flagsJson = RequireJsonChild(feedbackJson, "flags", "object", fieldName + ".flags");
                feedback.flags = new ChoiceFlags();
                NormaliseChoiceFlags(feedback.flags, flagsJson, fieldName + ".flags");
            }
        }

        /// <summary>
        /// Three jobs, all driven off the raw shape rather than the materialised object, because
        /// JsonUtility is silent about a type it cannot place: a flag name this build does not
        /// declare, a value that is neither a JSON string nor a JSON boolean (a number or an array
        /// would land in the string field as null, which is exactly the invisible flag this method
        /// exists to stop), and a string value that carries nothing but blanks.
        ///
        /// The raw shape is also the single source of the stored value, the same rule the when.equals
        /// flattening below establishes (:947-961): a string flag is written back verbatim and a JSON
        /// boolean - the one non-string it accepts - is rewritten into the lowercase word, so the
        /// read side has a single representation to compare against and the value that ends up live
        /// is, by construction, the exact text that passed the type and blank gates. That is why
        /// there is no separate "does the materialised field match the raw text" check: once this
        /// method writes from the raw text the two cannot diverge, and a gate nobody can trigger
        /// would only add a branch no test covers.
        ///
        /// Restricting the names to the seven the web writes is what keeps a typo in a later day's
        /// content from becoming an invisible flag nobody reads. day1.json carries only
        /// day1_preservation, so this is a no-op for the shipped file - the green run of
        /// Day1ContentLoaderTests for this batch (plan-drift-stage12.txt entry 1, round green-t1d)
        /// is the proof of that, not an assumption. The three gates themselves are covered by
        /// Day1ConditionalContentTests, which is the coverage task 1's review handed to task 2.
        /// </summary>
        private static void NormaliseChoiceFlags(
            ChoiceFlags flags,
            XmlElement flagsJson,
            string fieldName)
        {
            foreach (XmlNode child in flagsJson.ChildNodes)
            {
                var element = child as XmlElement;
                if (element == null)
                {
                    continue;
                }

                var name = element.LocalName;
                if (!ChoiceFlagState.IsKnownName(name))
                {
                    throw new ContentValidationException(
                        fieldName + " contains an unknown flag: " + name + ".");
                }

                var type = element.GetAttribute("type");
                if (!string.Equals(type, "string", StringComparison.Ordinal) &&
                    !string.Equals(type, "boolean", StringComparison.Ordinal))
                {
                    throw new ContentValidationException(
                        fieldName + "." + name +
                        " must be a string or a boolean, found type: " + type + ".");
                }

                if (string.Equals(type, "string", StringComparison.Ordinal))
                {
                    if (string.IsNullOrWhiteSpace(element.InnerText))
                    {
                        throw new ContentValidationException(
                            fieldName + "." + name + " must not be blank.");
                    }

                    flags.Set(name, element.InnerText);
                }
                else
                {
                    // The type gate above already narrowed this to "boolean".
                    flags.Set(name, element.InnerText.ToLowerInvariant());
                }
            }
        }

        private static XmlElement FindJsonChild(
            XmlElement parent,
            string childName)
        {
            foreach (XmlNode child in parent.ChildNodes)
            {
                var element = child as XmlElement;
                if (element != null &&
                    string.Equals(
                        element.LocalName,
                        childName,
                        StringComparison.Ordinal))
                {
                    return element;
                }
            }

            return null;
        }

        private static bool IsJsonType(XmlElement element, string expectedType)
        {
            return element != null &&
                string.Equals(
                    element.GetAttribute("type"),
                    expectedType,
                    StringComparison.Ordinal);
        }

        /// <summary>
        /// One element of a conditional block: a speaker/text pair plus an optional when. Shared by
        /// supportingBeatLines and postConversationLines because story.js gives them the same shape
        /// (:236-241 and :440-445) and the web renders both by the same matchingEntries call.
        /// </summary>
        private static void ValidateConditionalLine(
            ConditionalDialogueLine line,
            XmlElement lineJson,
            string fieldName)
        {
            if (line == null)
            {
                throw new ContentValidationException(
                    fieldName + " must be a JSON object.");
            }

            ValidateRequiredString(
                line.speaker,
                lineJson,
                "speaker",
                fieldName + ".speaker");
            ValidateRequiredString(line.text, lineJson, "text", fieldName + ".text");
            ValidateWhen(
                lineJson,
                fieldName,
                line.whenFlag,
                line.whenEquals,
                out line.whenFlag,
                out line.whenEquals);
        }

        /// <summary>
        /// The when block, flattened. equals may be a string or a boolean and nothing else - a
        /// nested object or a number there would be a content bug this build cannot read, so it is
        /// rejected rather than guessed at (spec 2.2 lists exactly these two shapes, 32 conditions).
        ///
        /// The reverse guard reads the caller's own existing whenFlag/whenEquals (inFlag/inEquals)
        /// rather than a fresh value, so a content-authored top-level condition with no when block
        /// is rejected identically on the beat-row path and the departure-variant path (finding I2).
        /// The pair lands on each caller's own entity because the callers pass its fields as the
        /// flag/equals out targets; this method still mutates no entity it was not given, which is
        /// exactly what let the old variant path silently overwrite a real top-level condition with
        /// a throwaway carrier's blanks.
        ///
        /// Flattening is why the write side reads the raw shape and not the entity: JsonUtility
        /// cannot place a nested when object into a pair of string fields, so the raw flag/equals
        /// text is the only source for them (the plan's ConditionalDialogueLine doc promises exactly
        /// this - "the loader flattens the nested object into this pair of fields").
        /// </summary>
        private static void ValidateWhen(
            XmlElement entryJson,
            string fieldName,
            string inFlag,
            string inEquals,
            out string flag,
            out string equals)
        {
            flag = null;
            equals = null;

            var whenJson = FindJsonChild(entryJson, "when");
            if (whenJson == null)
            {
                if (!string.IsNullOrEmpty(inFlag) ||
                    !string.IsNullOrEmpty(inEquals))
                {
                    throw new ContentValidationException(
                        fieldName + " carries a condition without a when block.");
                }

                return;
            }

            if (!IsJsonType(whenJson, "object"))
            {
                throw new ContentValidationException(
                    fieldName + ".when must be a JSON object.");
            }

            var flagJson = RequireJsonChild(
                whenJson,
                "flag",
                "string",
                fieldName + ".when.flag");
            flag = flagJson.InnerText;
            if (string.IsNullOrWhiteSpace(flag))
            {
                throw new ContentValidationException(
                    fieldName + ".when.flag must not be blank.");
            }

            if (!ChoiceFlagState.IsKnownName(flag))
            {
                throw new ContentValidationException(
                    fieldName + ".when.flag names an unknown choice flag: " +
                    flag + ".");
            }

            var equalsJson = FindJsonChild(whenJson, "equals");
            if (equalsJson == null ||
                (!IsJsonType(equalsJson, "string") && !IsJsonType(equalsJson, "boolean")))
            {
                throw new ContentValidationException(
                    fieldName + ".when.equals must be a JSON string or boolean.");
            }

            if (IsJsonType(equalsJson, "boolean"))
            {
                equals = equalsJson.InnerText.ToLowerInvariant();
                return;
            }

            equals = equalsJson.InnerText;
            ValidateRequiredString(
                equals,
                whenJson,
                "equals",
                fieldName + ".when.equals");
        }

        /// <summary>
        /// The shared preamble of the three optional array blocks (supportingBeatLines /
        /// postConversationLines, departureVariants and identityRevealLines). A block the file never
        /// mentions reads as null and the caller returns; a value that is not a JSON array, a block
        /// with nothing in it, and a block whose element count disagrees with the array JsonUtility
        /// built are each rejected with the same three messages this used to spell out three times
        /// over. Per-element object typing stays with RequireJsonArrayElements. entityCount is the
        /// caller's deserialized array length (0 when it is null), because "missing entity array" and
        /// "empty entity array" were already reported with a single "must not be empty".
        /// </summary>
        private static XmlElement[] RequireOptionalJsonArray(
            XmlElement jsonRoot,
            string blockName,
            int entityCount)
        {
            var arrayJson = FindJsonChild(jsonRoot, blockName);
            if (arrayJson == null)
            {
                return null;
            }

            if (!IsJsonType(arrayJson, "array"))
            {
                throw new ContentValidationException(
                    blockName + " must be a JSON array.");
            }

            if (entityCount == 0)
            {
                throw new ContentValidationException(
                    blockName + " must not be empty.");
            }

            var entries = RequireJsonArrayElements(arrayJson, "object", blockName);
            if (entityCount != entries.Length)
            {
                throw new ContentValidationException(
                    blockName + " contains invalid entries.");
            }

            return entries;
        }

        private static void ValidateOptionalConditionalLines(
            ConditionalDialogueLine[] lines,
            XmlElement jsonRoot,
            string blockName)
        {
            var entries = RequireOptionalJsonArray(
                jsonRoot,
                blockName,
                lines == null ? 0 : lines.Length);
            if (entries == null)
            {
                return;
            }

            for (var index = 0; index < lines.Length; index++)
            {
                ValidateConditionalLine(
                    lines[index],
                    entries[index],
                    blockName + "[" + index + "]");
            }
        }

        private static void ValidateOptionalDepartureVariants(
            DepartureVariant[] variants,
            XmlElement jsonRoot,
            string blockName)
        {
            var entries = RequireOptionalJsonArray(
                jsonRoot,
                blockName,
                variants == null ? 0 : variants.Length);
            if (entries == null)
            {
                return;
            }

            for (var index = 0; index < variants.Length; index++)
            {
                var indexedField = blockName + "[" + index + "]";
                var variant = variants[index];
                if (variant == null)
                {
                    throw new ContentValidationException(
                        indexedField + " must be a JSON object.");
                }

                var linesJson = RequireJsonChild(
                    entries[index],
                    "lines",
                    "array",
                    indexedField + ".lines");
                // ValidateDialogueLines takes a fixed expectedCount, which Day 1's own blocks use to
                // pin their shape. A departure variant owns no such pin (plan 0.1 conflict A: the
                // unpinned blocks fall back to "content's own length + raw shape matches the
                // entity"), so the count handed over is the content's own and a missing lines key
                // still reads as a ContentValidationException rather than a NullReference.
                ValidateDialogueLines(
                    variant.lines,
                    linesJson,
                    variant.lines == null ? 0 : variant.lines.Length,
                    indexedField + ".lines");

                // Same grammar as a beat row: the flag name and the equals shape are checked by the
                // same ValidateWhen, which now reads this variant's own top-level whenFlag/whenEquals
                // for the reverse guard instead of a throwaway carrier (finding I2).
                ValidateWhen(
                    entries[index],
                    indexedField,
                    variant.whenFlag,
                    variant.whenEquals,
                    out variant.whenFlag,
                    out variant.whenEquals);
            }
        }

        private static void ValidateOptionalIdentityRevealLines(
            DialogueLine[] lines,
            XmlElement jsonRoot,
            string blockName)
        {
            var entries = RequireOptionalJsonArray(
                jsonRoot,
                blockName,
                lines == null ? 0 : lines.Length);
            if (entries == null)
            {
                return;
            }

            for (var index = 0; index < lines.Length; index++)
            {
                var indexedField = blockName + "[" + index + "]";
                if (lines[index] == null)
                {
                    throw new ContentValidationException(
                        indexedField + " must be a JSON object.");
                }

                ValidateRequiredString(
                    lines[index].speaker,
                    entries[index],
                    "speaker",
                    indexedField + ".speaker");
                ValidateRequiredString(
                    lines[index].text,
                    entries[index],
                    "text",
                    indexedField + ".text");
            }
        }

        private static void ValidateOptionalGate(
            GateContent gate,
            XmlElement jsonRoot,
            string blockName)
        {
            var gateJson = FindJsonChild(jsonRoot, blockName);
            if (gateJson == null)
            {
                return;
            }

            if (!IsJsonType(gateJson, "object"))
            {
                throw new ContentValidationException(
                    blockName + " must be a JSON object.");
            }

            if (gate == null)
            {
                throw new ContentValidationException(blockName + " is required.");
            }

            ValidateRequiredString(gate.title, gateJson, "title", blockName + ".title");
            ValidateRequiredString(
                gate.description,
                gateJson,
                "description",
                blockName + ".description");
            ValidateRequiredString(gate.next, gateJson, "next", blockName + ".next");
        }

        private static void ValidateRequiredString(
            string value,
            XmlElement parentJson,
            string jsonName,
            string fieldName)
        {
            RequireJsonChild(parentJson, jsonName, "string", fieldName);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ContentValidationException(fieldName + " must not be blank.");
            }
        }

        private static void ValidateStringArray(
            string[] values,
            XmlElement valuesJson,
            string fieldName,
            bool requireNonEmpty)
        {
            if (values == null)
            {
                throw new ContentValidationException(fieldName + " is required.");
            }

            var valueJson = RequireJsonArrayElements(valuesJson, "string", fieldName);
            if (values.Length != valueJson.Length)
            {
                throw new ContentValidationException(fieldName + " contains invalid entries.");
            }

            if (requireNonEmpty && values.Length == 0)
            {
                throw new ContentValidationException(fieldName + " must not be empty.");
            }

            for (var index = 0; index < values.Length; index++)
            {
                if (string.IsNullOrWhiteSpace(values[index]))
                {
                    throw new ContentValidationException(
                        fieldName + "[" + index + "] must not be blank.");
                }
            }
        }

        private static XmlElement ReadJsonShape(string json)
        {
            XmlDocument document;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(json);
                using (var reader = JsonReaderWriterFactory.CreateJsonReader(
                           bytes,
                           XmlDictionaryReaderQuotas.Max))
                {
                    document = new XmlDocument();
                    document.Load(reader);
                }
            }
            catch (Exception exception)
            {
                throw new ContentValidationException("Day 1 content JSON is invalid.", exception);
            }

            var root = document.DocumentElement;
            if (root == null || !string.Equals(root.GetAttribute("type"), "object", StringComparison.Ordinal))
            {
                throw new ContentValidationException("Day 1 content JSON must describe an object.");
            }

            return root;
        }

        private static XmlElement RequireJsonChild(
            XmlElement parent,
            string childName,
            string expectedType,
            string fieldName)
        {
            foreach (XmlNode child in parent.ChildNodes)
            {
                var element = child as XmlElement;
                if (element == null || !string.Equals(element.LocalName, childName, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(element.GetAttribute("type"), expectedType, StringComparison.Ordinal))
                {
                    break;
                }

                return element;
            }

            throw new ContentValidationException(
                fieldName + " is required and must be a JSON " + expectedType + ".");
        }

        private static XmlElement[] RequireJsonArrayElements(
            XmlElement array,
            int expectedCount,
            string expectedType,
            string fieldName)
        {
            var elements = RequireJsonArrayElements(array, expectedType, fieldName);
            if (elements.Length != expectedCount)
            {
                throw new ContentValidationException(
                    fieldName + " must contain exactly " + expectedCount + " entries.");
            }

            return elements;
        }

        private static XmlElement[] RequireJsonArrayElements(
            XmlElement array,
            string expectedType,
            string fieldName)
        {
            var elements = new List<XmlElement>();
            foreach (XmlNode child in array.ChildNodes)
            {
                var element = child as XmlElement;
                if (element != null)
                {
                    elements.Add(element);
                }
            }

            for (var index = 0; index < elements.Count; index++)
            {
                if (!string.Equals(
                        elements[index].GetAttribute("type"),
                        expectedType,
                        StringComparison.Ordinal))
                {
                    throw new ContentValidationException(
                        fieldName + "[" + index + "] must be a JSON " + expectedType + ".");
                }
            }

            return elements.ToArray();
        }

        /// <summary>
        /// The count a block is checked against: the day row's declared number when it declares
        /// one, otherwise the length the content itself brings. Plan 0.1's undeclared rule is
        /// "content's own length, non-empty, raw shape still matching", so the fallback cannot be
        /// a plain "declared ?? actual": an empty array would then resolve to 0 and RequireCount
        /// would call it a match. DayContentShapeTests.UndeclaredRow_RejectsTheSameBrokenFile is
        /// the evidence for this branch (measured in probe-t4inline: with the plain form that case
        /// reads "Expected: ContentValidationException But was: no exception thrown"). The message
        /// reuses the sentence ValidateStringArray already throws for an empty array, so the two
        /// block kinds read the same way to whoever hits it in a log.
        /// </summary>
        private static int ResolveCount<T>(int? declaredCount, T[] values, string fieldName)
        {
            if (declaredCount != null)
            {
                return declaredCount.Value;
            }

            if (values == null || values.Length == 0)
            {
                throw new ContentValidationException(fieldName + " must not be empty.");
            }

            return values.Length;
        }

        private static void RequireCount<T>(T[] values, int expectedCount, string fieldName)
        {
            if (values == null || values.Length != expectedCount)
            {
                throw new ContentValidationException(
                    fieldName + " must contain exactly " + expectedCount + " entries.");
            }
        }
    }
}
