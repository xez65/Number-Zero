using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NeonTeahouse.Content;
using UnityEngine;

namespace NeonTeahouse.Flow
{
    public enum NightClosureState { Open, Closing, Complete }

    /// <summary>Optional writing and required night completion have independent state.</summary>
    public static class Day1JournalState
    {
        public const int CurrentVersion = 1;

        public static void Initialize(Day1Snapshot state)
        {
            state.journalFlowVersion = CurrentVersion;
            state.campaignId = Guid.NewGuid().ToString("N");
            state.nightClosure = NightClosureState.Open;
        }

        public static bool IsClosed(Day1Snapshot state)
        {
            if (state == null) return false;
            if (state.journalFlowVersion != 0)
                return state.journalFlowVersion == CurrentVersion && state.nightClosure == NightClosureState.Complete;
            // Compatibility readers may inspect a legacy snapshot before constructing a Flow.
            // journalSaved is NOT enough while the after-journal cursor is still active.
            return state.JournalSaved && (state.Phase == Day1Phase.SliceComplete || IsInFinale(state));
        }

        private static bool IsInFinale(Day1Snapshot state) => state.Phase == Day1Phase.FinalChoice ||
            state.Phase == Day1Phase.CampaignComplete || CampaignFinale.IsFinaleSequence(state.narrativeCursor?.sequenceId);

        public static bool IsCampaignId(string value)
        {
            return !string.IsNullOrEmpty(value) && value.Length <= 80 &&
                value.All(c => c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_');
        }

        public static string StableLegacyCampaignId(Day1Snapshot original)
        {
            if (original == null) throw new ArgumentNullException(nameof(original));
            if (!string.IsNullOrEmpty(original.campaignId)) return original.campaignId;
            // Hash the original load input, BEFORE the Flow migrates any mutable field.
            // With autosave off, reloading the same bytes yields the same identity. Once
            // migrated in memory, the id is retained across commands and ordinary saves.
            using (var hash = SHA256.Create())
                return "legacy-" + BitConverter.ToString(hash.ComputeHash(
                    Encoding.UTF8.GetBytes(JsonUtility.ToJson(original)))).Replace("-", "").ToLowerInvariant();
        }

        public static void RestoreOrMigrate(Day1Snapshot state, Day1Snapshot original, Day1Content content)
        {
            if (state.journalFlowVersion < 0 || state.journalFlowVersion > CurrentVersion)
                throw new ContentValidationException("Unsupported journal flow version.");
            if (state.journalFlowVersion == 0)
            {
                state.campaignId = StableLegacyCampaignId(original);
                var closing = state.Phase == Day1Phase.Narrative &&
                    state.narrativeCursor?.sequenceId == "day" + state.Day + ".after-journal";
                var closed = state.Phase == Day1Phase.SliceComplete || IsInFinale(state);
                state.nightClosure = closing ? NightClosureState.Closing : closed ? NightClosureState.Complete : NightClosureState.Open;
                state.journalSaved = closing || closed;
                state.nightSummary = closing || closed ? BuildSummary(content, state) : null;
                state.journalFlowVersion = CurrentVersion;
            }
            if (!IsCampaignId(state.campaignId) || !Enum.IsDefined(typeof(NightClosureState), state.nightClosure))
                throw new ContentValidationException("Invalid journal campaign identity or night state.");
            var afterJournal = state.Phase == Day1Phase.Narrative &&
                state.narrativeCursor?.sequenceId == "day" + state.Day + ".after-journal";
            switch (state.nightClosure)
            {
                case NightClosureState.Open:
                    if (state.JournalSaved || afterJournal || state.Phase == Day1Phase.SliceComplete || IsInFinale(state))
                        throw new ContentValidationException("An open night cannot claim completion.");
                    break;
                case NightClosureState.Closing:
                    if (!afterJournal || !state.JournalSaved || string.IsNullOrWhiteSpace(state.nightSummary))
                        throw new ContentValidationException("Night closure must retain its after-journal cursor.");
                    break;
                case NightClosureState.Complete:
                    if (!state.JournalSaved || string.IsNullOrWhiteSpace(state.nightSummary) ||
                        !(state.Phase == Day1Phase.SliceComplete || IsInFinale(state)))
                        throw new ContentValidationException("A closed night must have completed its narrative.");
                    break;
            }
        }

        public static string BuildSummary(Day1Content content, Day1Snapshot state)
        {
            var lines = new List<string> { "第 " + state.Day + " 日 · " + content.title,
                "茶已经奉过，今日的客人也已离店。" };
            if (content.narrative == null) return string.Join("\n", lines);
            var read = new HashSet<string>(state.readNarrativeNodes ?? new List<string>());
            // Quote actual read lines only. Never use the unrestricted legacy recap/clue
            // paragraph, which may assume a better memory grade than the player received.
            var excerpts = content.narrative.sequences
                .Where(sequence => sequence.id.StartsWith("day" + state.Day + ".", StringComparison.Ordinal))
                .Select(sequence => sequence.nodes.LastOrDefault(node => node.kind == "line" && read.Contains(node.id) &&
                    !string.IsNullOrWhiteSpace(node.text) && !node.text.Contains("{{")))
                .Where(node => node != null).ToArray();
            foreach (var node in excerpts.Skip(Math.Max(0, excerpts.Length - 3)))
                lines.Add(NarrativeIdentity.Speaker(node.id, node.speakerId, node.speaker) + "：" + node.text);
            return string.Join("\n\n", lines);
        }
    }
}
