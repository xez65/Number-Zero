using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.Content
{
    /// <summary>Unity-only literary prose overlay for day1-day4 runtime text, keeping browser-demo baseline exports untouched.</summary>
    [Serializable]
    public sealed class DayProseOverlay
    {
        public const string ResourcePath = "Data/day-prose-overlay";
        public int schemaVersion;
        public string revision;
        public DayEntry[] days;

        [Serializable]
        public sealed class DayEntry
        {
            public int day;
            public string subtitle;
            public string description;
            public string clue;
            public string[] prologueTexts;
            public string[] introLineTexts;
            public string observationClue;
            public string observationText;
            public string observationInterpretation;
            public string conversationPrompt;
            public string[] previewLineTexts;
            public string[] choiceResponses;
            public string postTeaPrompt;
            public string[] postTeaChoiceResponses;
            public string teaHint;
            public string[] feedbackVariantTexts;
            public string[] departureLineTexts;
            public string[] supportingBeatTexts;
            public string[] postConversationTexts;
            public VariantLines[] departureVariantTexts;
            public string[] identityRevealTexts;
            public string journalPrompt;
            public string backroomRecap;
            public string backroomClue;
            public string recipeNote;
            public string gateDescription;
        }

        [Serializable]
        public sealed class VariantLines
        {
            public string[] texts;
        }

        private static DayProseOverlay cached;
        private static bool loaded;

        public static void ClearCache()
        {
            cached = null;
            loaded = false;
        }

        public static void Apply(Day1Content content, int day)
        {
            if (content == null || day < 1 || day > 4) return;
            var overlay = Load();
            if (overlay == null || overlay.days == null) return;
            DayEntry entry = null;
            for (var i = 0; i < overlay.days.Length; i++)
            {
                if (overlay.days[i] != null && overlay.days[i].day == day)
                {
                    entry = overlay.days[i];
                    break;
                }
            }
            if (entry == null) return;

            if (!string.IsNullOrEmpty(entry.subtitle)) content.subtitle = entry.subtitle;
            if (!string.IsNullOrEmpty(entry.description)) content.description = entry.description;
            if (!string.IsNullOrEmpty(entry.clue)) content.clue = entry.clue;

            ApplyLineTexts(content.prologue, entry.prologueTexts);
            ApplyLineTexts(content.introLines, entry.introLineTexts);
            ApplyLineTexts(content.departureLines, entry.departureLineTexts);
            ApplyLineTexts(content.supportingBeatLines, entry.supportingBeatTexts);
            ApplyLineTexts(content.postConversationLines, entry.postConversationTexts);
            ApplyLineTexts(content.identityRevealLines, entry.identityRevealTexts);

            if (content.observation != null)
            {
                if (!string.IsNullOrEmpty(entry.observationClue)) content.observation.clue = entry.observationClue;
                if (!string.IsNullOrEmpty(entry.observationText)) content.observation.text = entry.observationText;
                if (!string.IsNullOrEmpty(entry.observationInterpretation)) content.observation.interpretation = entry.observationInterpretation;
            }

            if (content.conversation != null)
            {
                if (!string.IsNullOrEmpty(entry.conversationPrompt)) content.conversation.prompt = entry.conversationPrompt;
                ApplyLineTexts(content.conversation.previewLines, entry.previewLineTexts);
                ApplyChoiceResponses(content.conversation.choices, entry.choiceResponses);
                if (!string.IsNullOrEmpty(entry.postTeaPrompt)) content.conversation.postTeaPrompt = entry.postTeaPrompt;
                ApplyChoiceResponses(content.conversation.postTeaChoices, entry.postTeaChoiceResponses);
            }

            if (content.teaProfile != null)
            {
                if (!string.IsNullOrEmpty(entry.teaHint)) content.teaProfile.hint = entry.teaHint;
                if (content.teaProfile.feedbackVariants != null && entry.feedbackVariantTexts != null)
                {
                    var count = Math.Min(content.teaProfile.feedbackVariants.Length, entry.feedbackVariantTexts.Length);
                    for (var i = 0; i < count; i++)
                    {
                        if (content.teaProfile.feedbackVariants[i] != null && !string.IsNullOrEmpty(entry.feedbackVariantTexts[i]))
                            content.teaProfile.feedbackVariants[i].text = entry.feedbackVariantTexts[i];
                    }
                }
            }

            if (content.departureVariants != null && entry.departureVariantTexts != null)
            {
                var count = Math.Min(content.departureVariants.Length, entry.departureVariantTexts.Length);
                for (var i = 0; i < count; i++)
                {
                    if (content.departureVariants[i] != null && entry.departureVariantTexts[i] != null)
                        ApplyLineTexts(content.departureVariants[i].lines, entry.departureVariantTexts[i].texts);
                }
            }

            if (content.backroom != null)
            {
                if (!string.IsNullOrEmpty(entry.journalPrompt)) content.backroom.journalPrompt = entry.journalPrompt;
                if (!string.IsNullOrEmpty(entry.backroomRecap)) content.backroom.recap = entry.backroomRecap;
                if (!string.IsNullOrEmpty(entry.backroomClue)) content.backroom.clue = entry.backroomClue;
                if (!string.IsNullOrEmpty(entry.recipeNote)) content.backroom.recipeNote = entry.recipeNote;
            }

            if (content.gate != null && !string.IsNullOrEmpty(entry.gateDescription))
                content.gate.description = entry.gateDescription;
        }

        private static DayProseOverlay Load()
        {
            if (loaded) return cached;
            loaded = true;
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text)) return null;
            try { cached = JsonUtility.FromJson<DayProseOverlay>(asset.text); }
            catch { cached = null; }
            return cached;
        }

        private static void ApplyLineTexts(DialogueLine[] lines, string[] texts)
        {
            if (lines == null || texts == null) return;
            var count = Math.Min(lines.Length, texts.Length);
            for (var i = 0; i < count; i++)
            {
                if (lines[i] != null && !string.IsNullOrEmpty(texts[i]))
                    lines[i].text = texts[i];
            }
        }

        private static void ApplyLineTexts(ConditionalDialogueLine[] lines, string[] texts)
        {
            if (lines == null || texts == null) return;
            var count = Math.Min(lines.Length, texts.Length);
            for (var i = 0; i < count; i++)
            {
                if (lines[i] != null && !string.IsNullOrEmpty(texts[i]))
                    lines[i].text = texts[i];
            }
        }

        private static void ApplyChoiceResponses(ConversationChoice[] choices, string[] responses)
        {
            if (choices == null || responses == null) return;
            var count = Math.Min(choices.Length, responses.Length);
            for (var i = 0; i < count; i++)
            {
                if (choices[i] != null && !string.IsNullOrEmpty(responses[i]))
                    choices[i].response = responses[i];
            }
        }
    }
}
