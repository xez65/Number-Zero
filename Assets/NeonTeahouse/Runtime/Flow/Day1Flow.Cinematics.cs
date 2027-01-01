using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    public sealed partial class Day1Flow
    {
        /// <summary>Complete a film boundary atomically with its story destination. No choice or tea reward is replayed.</summary>
        public bool CompleteBoundaryCinematic(CinematicCue cue, bool skipped)
        {
            if (cue == null || !cue.IsBoundary || !cue.Matches(content, snapshot) ||
                snapshot.pendingCinematic != cue.id || snapshot.completedCinematics.Contains(cue.id)) return false;
            var sequence = content.narrative.Find(cue.sequenceId);
            var first = Array.FindIndex(sequence.nodes, x => x.id == cue.startNodeId);
            var last = Array.FindIndex(sequence.nodes, x => x.id == cue.endNodeId);
            var rangeNodes = sequence.nodes.Skip(first).Take(last - first + 1);
            var isProloguePrefix = cue.sequenceId == "day1.opening" && first == 0;
            var hasForbiddenChoice = isProloguePrefix
                ? rangeNodes.Any(n => n.kind == "choice" && n.options.Any(o => o.scope != "local"))
                : rangeNodes.Any(n => n.kind != "line");
            if ((cue.boundaryMode == "replace" && hasForbiddenChoice) ||
                (cue.boundaryMode == "transition" && first != last)) return false;
            RecordCinematicEnd(cue.id, skipped, false);
            if (cue.boundaryMode == "replace")
            {
                // Only the unconditioned prose was shown by the film. Skipped choices are not
                // fabricated in saves, and their mutually exclusive consequences stay unread.
                foreach (var node in sequence.nodes.Skip(first).Take(last - first + 1))
                    if (node.kind == "line" && NarrativeSequencePlayer.IsVisible(node, snapshot)) MarkNarrativeRead(node.id);
                MoveNarrative(sequence, last);
            }
            return true;
        }

        public void RecordCinematicStart(string id, bool hasVideo)
        {
            if (string.IsNullOrWhiteSpace(id) || snapshot.Phase != Day1Phase.Narrative) return;
            if (!snapshot.unlockedCinematics.Contains(id)) snapshot.unlockedCinematics.Add(id);
            if (hasVideo && !snapshot.completedCinematics.Contains(id)) snapshot.pendingCinematic = id;
        }

        public void RecordCinematicEnd(string id, bool skipped, bool failed)
        {
            if (snapshot.pendingCinematic != id) return;
            snapshot.pendingCinematic = null;
            if (failed) return;
            if (!snapshot.completedCinematics.Contains(id)) snapshot.completedCinematics.Add(id);
            if (skipped && !snapshot.skippedCinematics.Contains(id)) snapshot.skippedCinematics.Add(id);
        }

        private static void ValidateCinematics(Day1Snapshot state)
        {
            foreach (var list in new[] { state.unlockedCinematics, state.completedCinematics, state.skippedCinematics })
                if (list.Count > 512 || list.Any(string.IsNullOrWhiteSpace) || list.Distinct(StringComparer.Ordinal).Count() != list.Count)
                    throw new Content.ContentValidationException("Invalid cinematic progress records.");
            if (state.completedCinematics.Any(x => !state.unlockedCinematics.Contains(x)) ||
                state.skippedCinematics.Any(x => !state.completedCinematics.Contains(x)) ||
                (!string.IsNullOrEmpty(state.pendingCinematic) &&
                 (state.Phase != Day1Phase.Narrative || !state.unlockedCinematics.Contains(state.pendingCinematic) || state.completedCinematics.Contains(state.pendingCinematic))))
                throw new Content.ContentValidationException("Inconsistent cinematic progress.");
        }
    }
}
