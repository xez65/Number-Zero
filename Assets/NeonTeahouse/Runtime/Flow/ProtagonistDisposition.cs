using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    /// <summary>Hidden Taki state. Guest trust/stress and individual understanding remain separate.</summary>
    public static class ProtagonistDisposition
    {
        public const int Version = 1;
        public const int InitialObsession = 40;

        public static void Initialize(Day1Snapshot state)
        {
            state.protagonistStatsVersion = Version;
            state.empathy = 0;
            state.obsession = InitialObsession;
        }

        public static void ApplyChoice(Day1Snapshot state, string optionId, string nodeId = null)
        {
            var empathy = 0;
            var obsession = 0;
            switch (optionId)
            {
                case "preserve_variants": empathy = 4; obsession = 6; break;
                case "ask_witnesses": empathy = 12; obsession = -4; break;
                case "keep_without_signing": empathy = 4; obsession = 4; break;
                case "wait_under_lamp": empathy = 12; obsession = -6; break;
                case "separate_fact_inference": empathy = 3; obsession = 4; break;
                case "ask_for_consent": empathy = 14; obsession = -5; break;
                case "triangulate_evidence": empathy = 3; obsession = 4; break;
                case "harm_before_control": empathy = 4; obsession = 6; break;
                case "not_yet_forgiven": empathy = 2; obsession = 6; break;
                case "try_to_forgive": empathy = 12; obsession = -8; break;
            }
            // Old opening choices can still exist in saves made before cinematic replacement.
            if (nodeId == "prologue.cup") obsession = optionId == "a" ? 4 : optionId == "b" ? -4 : 0;
            Change(ref state.empathy, empathy);
            Change(ref state.obsession, obsession);
        }

        public static void ApplyTeaFeedback(Day1Snapshot state, string grade)
        {
            // Memory is awarded by the existing authored feedback.memoryGain in Day1Flow.
            Change(ref state.empathy, grade == "A" ? 8 : grade == "B" ? 4 : 1);
            Change(ref state.obsession, grade == "A" ? -2 : grade == "B" ? 1 : 4);
        }

        public static void RestoreOrMigrate(Day1Snapshot state, Day1Content content)
        {
            if (state.protagonistStatsVersion == Version)
            {
                if (state.empathy < 0 || state.empathy > 100 || state.obsession < 0 || state.obsession > 100)
                    throw new ContentValidationException("Hidden protagonist state is out of range.");
                return;
            }
            if (state.protagonistStatsVersion != 0)
                throw new ContentValidationException("Unsupported hidden protagonist state version.");

            Initialize(state);
            var applied = new HashSet<string>(StringComparer.Ordinal);
            foreach (var record in state.narrativeChoices ?? new List<NarrativeChoiceRecord>())
            {
                if (record == null || string.IsNullOrEmpty(record.optionId)) continue;
                ApplyChoice(state, record.optionId, record.nodeId);
                applied.Add(record.optionId);
            }
            var days = content.narrative?.days ?? new[] { new NarrativeLegacyDay {
                day = state.Day, choices = content.conversation.choices } };
            foreach (var day in days.Where(x => x.day <= state.Day))
            {
                // Only recover a choice evidenced by its ID or a complete set of matching flags.
                var choice = day.choices?.FirstOrDefault(x =>
                    (day.day == state.Day && x.id == state.conversationChoiceId) ||
                    (x.flags != null && ChoiceFlagState.Names.Any(n => x.flags.Get(n) != null) &&
                     ChoiceFlagState.Names.All(n => x.flags.Get(n) == null || state.Flags.Matches(n, x.flags.Get(n)))));
                if (choice != null && applied.Add(choice.id)) ApplyChoice(state, choice.id);
                var completed = state.completedNights.Find(x => x.day == day.day);
                var grade = completed?.grade ?? (day.day == state.Day && state.brewed ? state.grade : null);
                if (grade == "A" || grade == "B" || grade == "C") ApplyTeaFeedback(state, grade);
            }
            if (!string.IsNullOrEmpty(state.postTeaChoiceId) && applied.Add(state.postTeaChoiceId))
                ApplyChoice(state, state.postTeaChoiceId);
            // No memory/understanding rewards are replayed during migration.
        }

        private static void Change(ref int value, int delta) => value = Math.Max(0, Math.Min(100, value + delta));
    }
}
