using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// Uses the existing campaign's committed read IDs; completed visible text may also be
    /// revisited in this view session. Does not write snapshots or manufacture past choices.
    /// </summary>
    public sealed class DialogueReadHistory
    {
        private string campaign;
        private readonly HashSet<string> imported = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> seenHere = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> excluded = new HashSet<string>(StringComparer.Ordinal);

        public void Import(Day1Snapshot state, Day1Content content, CinematicCatalog media)
        {
            var id = state?.CampaignId;
            if (!string.Equals(id, campaign, StringComparison.Ordinal))
            { imported.Clear(); seenHere.Clear(); campaign = id; }
            excluded.Clear();
            if (string.IsNullOrEmpty(campaign)) return;
            // A skipped replacement movie records its entire prose range for recap compatibility.
            // That is not proof the player read the prose. Unknown skipped media fail closed.
            var unknownReplacement = false;
            foreach (var skipped in state.skippedCinematics ?? new List<string>())
            {
                CinematicCue cue = null;
                foreach (var item in media?.cues ?? Array.Empty<CinematicCue>())
                    if (item != null && item.id == skipped) { cue = item; break; }
                if (cue == null) { unknownReplacement = true; continue; }
                if (cue.boundaryMode != "replace") continue;
                var sequence = content?.narrative?.Find(cue.sequenceId);
                if (sequence == null) { unknownReplacement = true; continue; }
                var first = Array.FindIndex(sequence.nodes, n => n.id == cue.startNodeId);
                var last = Array.FindIndex(sequence.nodes, n => n.id == cue.endNodeId);
                if (first < 0 || last < first) { unknownReplacement = true; continue; }
                for (var i = first; i <= last; i++) excluded.Add(sequence.nodes[i].id);
            }
            if (unknownReplacement)
                foreach (var node in content?.narrative?.Find("day1.opening")?.nodes ?? Array.Empty<NarrativeNode>())
                    excluded.Add(node.id);
            // Previously imported records can become excluded when the actual media catalog arrives.
            imported.ExceptWith(excluded);
            foreach (var node in state.readNarrativeNodes ?? new List<string>())
                if (!string.IsNullOrEmpty(node) && !excluded.Contains(node)) imported.Add(node);
        }

        public bool Contains(string id) => !string.IsNullOrEmpty(campaign) && !string.IsNullOrEmpty(id) &&
            (seenHere.Contains(id) || imported.Contains(id));

        public void ObserveComplete(string campaignId, string id)
        {
            if (!string.IsNullOrEmpty(campaign) && campaign == campaignId && !string.IsNullOrEmpty(id)) seenHere.Add(id);
        }
    }
}
