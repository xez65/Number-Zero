using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.Content
{
    [Serializable] public sealed class NarrativeOption
    {
        public string id;
        public string label;
        public string scope;
        public CharacterBehaviorCue behavior;
    }

    [Serializable] public sealed class NarrativeNode
    {
        public string id;
        public string kind;
        public string speaker;
        public string speakerId;
        public string guestId;
        public string text;
        public string context;
        public string title;
        public string grades;
        public string whenFlag;
        public string whenEquals;
        public string whenChoice;
        public string whenOption;
        public string outcome;
        public int minFinaleFlowVersion;
        public int maxFinaleFlowVersion;
        public string[] missingAny;
        public NarrativeOption[] options;
        public CharacterBehaviorCue behavior;
    }

    [Serializable] public sealed class NarrativeSequence
    {
        public string id;
        public NarrativeNode[] nodes;
    }

    [Serializable] public sealed class NarrativeLegacyDay
    {
        public int day;
        public string title;
        public string customerId;
        public ConversationChoice[] choices;
        public FeedbackSet feedback;
    }

    [Serializable] public sealed class NarrativeEnding
    {
        public string id;
        public string label;
    }

    /// <summary>Validated supplement to the existing tea/flow content, not another state machine.</summary>
    [Serializable] public sealed class FourDayNarrativeContent
    {
        public int schemaVersion;
        public string revision;
        public string sourceSha256;
        public NarrativeLegacyDay[] days;
        public NarrativeEnding[] endings;
        public NarrativeSequence[] sequences;

        public NarrativeSequence Find(string id) => sequences?.FirstOrDefault(x => x.id == id);

        public static FourDayNarrativeContent Load(string json)
        {
            FourDayNarrativeContent result;
            try { result = JsonUtility.FromJson<FourDayNarrativeContent>(json); }
            catch (Exception ex) { throw new ContentValidationException("Invalid narrative JSON.", ex); }
            if (result == null || result.schemaVersion != 1 || string.IsNullOrWhiteSpace(result.revision) ||
                result.days == null || result.days.Length != 4 || result.sequences == null ||
                result.endings == null || result.endings.Length != 3)
                throw new ContentValidationException("Invalid four-day narrative shape.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var choices = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var seq in result.sequences)
            {
                if (seq == null || string.IsNullOrWhiteSpace(seq.id) || !ids.Add(seq.id) ||
                    seq.nodes == null || seq.nodes.Length == 0)
                    throw new ContentValidationException("Narrative sequences must be unique and nonempty.");
                foreach (var node in seq.nodes)
                {
                    if (node == null || string.IsNullOrWhiteSpace(node.id) || !ids.Add(node.id) ||
                        (node.kind != "line" && node.kind != "choice") || string.IsNullOrWhiteSpace(node.text))
                        throw new ContentValidationException("Invalid narrative node.");
                    if (!string.IsNullOrEmpty(node.grades) && node.grades.Any(x => x != 'A' && x != 'B' && x != 'C'))
                        throw new ContentValidationException("Unknown narrative grade.");
                    if (!string.IsNullOrEmpty(node.whenFlag) &&
                        (!ChoiceFlagState.IsKnownName(node.whenFlag) || string.IsNullOrEmpty(node.whenEquals)))
                        throw new ContentValidationException("Unknown narrative flag condition.");
                    if (!string.IsNullOrEmpty(node.outcome) && !CampaignFinale.IsKnownOutcome(node.outcome))
                        throw new ContentValidationException("Unknown epilogue condition.");
                    if (node.minFinaleFlowVersion < 0 || node.maxFinaleFlowVersion < 0 ||
                        (node.maxFinaleFlowVersion != 0 && node.minFinaleFlowVersion > node.maxFinaleFlowVersion))
                        throw new ContentValidationException("Invalid finale flow version bounds.");
                    node.behavior = CharacterBehaviorCue.Normalize(node.behavior);
                    if (node.kind != "choice") continue;
                    if (node.options == null || node.options.Length < 2 || node.options.Length > 4)
                        throw new ContentValidationException("Narrative choices need two to four options.");
                    var options = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var option in node.options)
                        if (option == null || string.IsNullOrWhiteSpace(option.id) ||
                            string.IsNullOrWhiteSpace(option.label) || !options.Add(option.id) ||
                            (option.scope != "local" && option.scope != "conversation" && option.scope != "post-tea"))
                            throw new ContentValidationException("Invalid narrative option.");
                    choices.Add(node.id, options);
                    foreach (var option in node.options) option.behavior = CharacterBehaviorCue.Normalize(option.behavior);
                }
            }
            foreach (var node in result.sequences.SelectMany(x => x.nodes))
                if (!string.IsNullOrEmpty(node.whenChoice) &&
                    (!choices.TryGetValue(node.whenChoice, out var options) || !options.Contains(node.whenOption)))
                    throw new ContentValidationException("Unresolved narrative choice reference.");
            for (var day = 1; day <= 4; day++)
            {
                var legacy = result.days[day - 1];
                if (legacy == null || legacy.day != day || string.IsNullOrWhiteSpace(legacy.customerId) ||
                    legacy.choices == null || legacy.feedback?.A == null || legacy.feedback.B == null || legacy.feedback.C == null)
                    throw new ContentValidationException("Invalid narrative migration metadata.");
                foreach (var stage in new[] { "opening", "observation", "conversation", "pre-brew", "post-tea", "departure", "before-journal", "after-journal" })
                    if (result.Find("day" + day + "." + stage) == null)
                        throw new ContentValidationException("Missing narrative stage: " + stage);
            }
            var endingIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var ending in result.endings)
                if (ending == null || !endingIds.Add(ending.id) || string.IsNullOrWhiteSpace(ending.label) ||
                    result.Find("ending." + ending.id) == null || result.Find("decision." + ending.id) == null)
                    throw new ContentValidationException("Invalid ending content.");
            foreach (var name in new[] { "common", "rescued", "missing" })
                if (result.Find("epilogue." + name) == null)
                    throw new ContentValidationException("Missing epilogue content.");
            if (result.Find("epilogue.fire") != null || result.sequences.Any(x =>
                x.id == "epilogue.partner" || x.id == "epilogue.sheltered" || x.id == "epilogue.fox" || x.id == "epilogue.ashes"))
                foreach (var name in new[] { "fire", "partner", "sheltered", "fox", "ashes" })
                    if (result.Find("epilogue." + name) == null)
                        throw new ContentValidationException("Incomplete four-outcome epilogue content: " + name);
            return result;
        }

        public void Attach(Day1Content content, int day)
        {
            content.narrative = this;
            content.narrativeDay = day;
            DayProseOverlay.Apply(content, day);
            if (day == 2) RenameDisplayText(content);
            content.title = days[day - 1].title;
            content.location = "终南山北麓 · 茶舍";
            content.clock = "第 " + day + " 日";
            content.backroom.recapTitle = content.title;
            var reactions = Find("day" + day + ".post-tea").nodes;
            var feedbacks = new[] { content.teaProfile.gradeFeedback.A, content.teaProfile.gradeFeedback.B, content.teaProfile.gradeFeedback.C };
            for (var index = 0; index < feedbacks.Length; index++)
            {
                // Show the opening reaction from the approved grade branch, without
                // revealing its later memories or changing read flags/cursor position.
                var grade = "ABC"[index].ToString();
                var reaction = reactions.FirstOrDefault(x => x.kind == "line" &&
                    (string.IsNullOrEmpty(x.grades) || x.grades.Contains(grade)) &&
                    string.IsNullOrEmpty(x.whenFlag) && string.IsNullOrEmpty(x.whenChoice));
                feedbacks[index].text = reaction?.text ?? string.Empty;
                feedbacks[index].quote = string.Empty;
            }
        }

        private static void RenameDisplayText(object value)
        {
            if (value == null) return;
            if (value is Array array)
            {
                for (var i = 0; i < array.Length; i++)
                    if (array.GetValue(i) is string text) array.SetValue(text.Replace("绘里", "乐奈"), i);
                    else RenameDisplayText(array.GetValue(i));
                return;
            }
            foreach (var field in value.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
            {
                if (Attribute.IsDefined(field, typeof(NonSerializedAttribute))) continue;
                var item = field.GetValue(value);
                if (item is string text) field.SetValue(value, text.Replace("绘里", "乐奈"));
                else if (!field.FieldType.IsPrimitive && !field.FieldType.IsEnum) RenameDisplayText(item);
            }
        }
    }
}
