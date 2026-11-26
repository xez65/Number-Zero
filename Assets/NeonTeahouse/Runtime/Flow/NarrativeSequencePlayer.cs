using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    [Serializable] public sealed class NarrativeCursor
    {
        public string sequenceId;
        public string nodeId;
        public Day1Phase returnPhase;
        public NarrativeCursor Clone() => (NarrativeCursor)MemberwiseClone();
    }

    [Serializable] public sealed class NarrativeChoiceRecord
    {
        public string nodeId;
        public string optionId;
        public NarrativeChoiceRecord Clone() => (NarrativeChoiceRecord)MemberwiseClone();
    }

    [Serializable] public sealed class CharacterUnderstandingRecord
    {
        public string characterId;
        public int value;
        public CharacterUnderstandingRecord Clone() => (CharacterUnderstandingRecord)MemberwiseClone();
    }

    /// <summary>Read-only selection; all mutation belongs to Day1Flow.</summary>
    public static class NarrativeSequencePlayer
    {
        public static bool IsVisible(NarrativeNode node, Day1Snapshot state)
        {
            if ((node.minFinaleFlowVersion != 0 && state.finaleFlowVersion < node.minFinaleFlowVersion) ||
                (node.maxFinaleFlowVersion != 0 && state.finaleFlowVersion > node.maxFinaleFlowVersion)) return false;
            // Preserve authored paragraph IDs and old-save tags while the new finale uses Taki's empathy.
            if (node.missingAny != null && node.missingAny.Length > 0 &&
                !node.missingAny.Any(x => state.finaleMissingRequirements != null &&
                    state.finaleMissingRequirements.Contains(CampaignFinale.IsAutomaticFlow(state) &&
                        x == "understanding" ? "empathy" : x))) return false;
            if (node.kind == "choice" && state.narrativeChoices.Any(x => x.nodeId == node.id)) return false;
            if (!string.IsNullOrEmpty(node.grades) &&
                (string.IsNullOrEmpty(state.Grade) || node.grades.IndexOf(state.Grade, StringComparison.Ordinal) < 0)) return false;
            if (!string.IsNullOrEmpty(node.whenFlag) && !state.Flags.Matches(node.whenFlag, node.whenEquals)) return false;
            if (!string.IsNullOrEmpty(node.whenChoice) &&
                !state.narrativeChoices.Any(x => x.nodeId == node.whenChoice && x.optionId == node.whenOption)) return false;
            return string.IsNullOrEmpty(node.outcome) || node.outcome == state.tomoriOutcome;
        }

        public static NarrativeNode Current(Day1Content content, Day1Snapshot state)
        {
            if (state?.narrativeCursor == null) return null;
            var seq = content?.narrative?.Find(state.narrativeCursor.sequenceId);
            return seq?.nodes.FirstOrDefault(x => x.id == state.narrativeCursor.nodeId && IsVisible(x, state));
        }

        public static IReadOnlyList<NarrativeNode> Visible(Day1Content content, Day1Snapshot state, string sequenceId)
        {
            var sequence = content.narrative.Find(sequenceId);
            if (sequence == null) throw new ContentValidationException("Missing narrative sequence: " + sequenceId);
            return sequence.nodes.Where(x => IsVisible(x, state)).ToArray();
        }

        public static void Validate(Day1Content content, Day1Snapshot state)
        {
            if (state.characterProgressVersion < 0 || state.characterProgressVersion > 1)
                throw new ContentValidationException("Unknown character progress version.");
            if (state.characterUnderstanding.Any(x => x == null || string.IsNullOrWhiteSpace(x.characterId) || x.value < 0) ||
                state.characterUnderstanding.Select(x => x.characterId).Distinct().Count() != state.characterUnderstanding.Count)
                throw new ContentValidationException("Invalid per-character understanding.");
            if (state.narrativeChoices.Any(x => x == null || string.IsNullOrWhiteSpace(x.nodeId) || string.IsNullOrWhiteSpace(x.optionId)) ||
                state.narrativeChoices.Select(x => x.nodeId).Distinct().Count() != state.narrativeChoices.Count)
                throw new ContentValidationException("Invalid narrative choice history.");
            var inNarrative = state.phase == Day1Phase.Narrative;
            var final = state.phase == Day1Phase.FinalChoice || state.phase == Day1Phase.CampaignComplete;
            if (content.narrative == null)
            {
                if (inNarrative || final || !string.IsNullOrEmpty(state.narrativeRevision))
                    throw new ContentValidationException("This save requires the narrative supplement.");
                return;
            }
            if (!string.IsNullOrEmpty(state.narrativeRevision) && state.narrativeRevision != content.narrative.revision)
                throw new ContentValidationException("Narrative revision changed; the old save must be migrated, not overwritten.");
            if ((inNarrative || final) && string.IsNullOrEmpty(state.narrativeRevision))
                throw new ContentValidationException("Narrative playback needs a content revision.");
            var knownNodes = new HashSet<string>(content.narrative.sequences.SelectMany(x => x.nodes).Select(x => x.id));
            if (state.readNarrativeNodes.Any(x => !knownNodes.Contains(x)) ||
                state.readNarrativeNodes.Distinct().Count() != state.readNarrativeNodes.Count)
                throw new ContentValidationException("Unknown or duplicate read paragraph.");
            foreach (var choice in state.narrativeChoices)
            {
                var node = content.narrative.sequences.SelectMany(x => x.nodes).FirstOrDefault(x => x.id == choice.nodeId);
                if (node?.kind != "choice" || !node.options.Any(x => x.id == choice.optionId))
                    throw new ContentValidationException("Unknown narrative choice in save.");
            }
            if (inNarrative && Current(content, state) == null)
                throw new ContentValidationException("The narrative cursor does not identify a visible paragraph.");
            if (!inNarrative && state.narrativeCursor != null)
                throw new ContentValidationException("Unexpected narrative cursor outside playback.");
            if (state.narrativeCursor != null)
            {
                var stage = state.narrativeCursor.sequenceId;
                if (stage.StartsWith("day", StringComparison.Ordinal) &&
                    !stage.StartsWith("day" + state.Day + ".", StringComparison.Ordinal))
                    throw new ContentValidationException("Narrative cursor belongs to another day.");
                if (!Enum.IsDefined(typeof(Day1Phase), state.narrativeCursor.returnPhase) ||
                    state.narrativeCursor.returnPhase == Day1Phase.Narrative)
                    throw new ContentValidationException("Invalid narrative return phase.");
                var suffix = stage.Substring(stage.IndexOf('.') + 1);
                var expected = stage.StartsWith("day", StringComparison.Ordinal)
                    ? suffix == "pre-brew" ? Day1Phase.Brewing : suffix == "post-tea" ? Day1Phase.Departure :
                      suffix == "departure" ? Day1Phase.DayComplete : suffix == "before-journal" ? Day1Phase.Backroom :
                      suffix == "after-journal" ? Day1Phase.SliceComplete : Day1Phase.Ready
                    : Day1Phase.CampaignComplete;
                if (state.narrativeCursor.returnPhase != expected)
                    throw new ContentValidationException("Narrative return phase disagrees with its stage.");
                if ((suffix == "post-tea" || suffix == "departure" || suffix == "before-journal" || suffix == "after-journal") &&
                    (!state.Brewed || !state.Observed || !state.ConversationResolved || string.IsNullOrEmpty(state.Grade)))
                    throw new ContentValidationException("Post-tea narrative requires a completed tea.");
                if (suffix == "after-journal" && (state.journalFlowVersion == 0
                    ? !state.JournalSaved || string.IsNullOrWhiteSpace(state.JournalText)
                    : state.nightClosure != NightClosureState.Closing || !state.JournalSaved || string.IsNullOrWhiteSpace(state.nightSummary)))
                    throw new ContentValidationException("After-journal narrative requires a started night closure.");
            }
            if (final || !string.IsNullOrEmpty(state.endingChoice) || CampaignFinale.IsFinaleSequence(state.narrativeCursor?.sequenceId))
            {
                CampaignFinale.ValidateState(content, state);
            }
        }
    }
}
