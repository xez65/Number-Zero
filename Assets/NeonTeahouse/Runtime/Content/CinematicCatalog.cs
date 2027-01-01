using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.Video;

namespace NeonTeahouse.Content
{
    [Serializable] public sealed class CinematicIllustrationVariant
    {
        public string flag, equals;
        public Sprite illustration;
    }

    [Serializable] public sealed class CinematicCue
    {
        public string id, title, sequenceId, startNodeId, endNodeId;
        [Tooltip("Empty matches all grades; otherwise one of A, B, C.")] public string grade;
        [Tooltip("Empty, partner, sheltered, fox, ashes; rescued/missing are retained for legacy saves.")] public string outcome;
        public Sprite illustration;
        public CinematicIllustrationVariant[] illustrationVariants = Array.Empty<CinematicIllustrationVariant>();
        [Tooltip("Show this still once before the node, then reveal the unchanged original dialogue.")]
        public bool transitionBeforeDialogue;
        public string presentationContext;
        public VideoClip video;
        public string productionNotes;
        [Tooltip("Empty preserves ordinary CG playback. transition plays before this node; replace replaces the covered prologue range.")]
        public string boundaryMode;
        [Tooltip("Delivered text/image fallback when a boundary film is not assigned or cannot decode.")]
        public string[] fallbackCaptions = Array.Empty<string>();
        [Tooltip("Optional NarrativeBackgrounds resource IDs, one per fallback caption. Empty keeps the cue illustration.")]
        public string[] fallbackBackgroundIds = Array.Empty<string>();
        public bool IsBoundary => boundaryMode == "transition" || boundaryMode == "replace";

        public Sprite ResolveIllustration(Day1Snapshot state)
        {
            var variant = illustrationVariants?.FirstOrDefault(x => x != null &&
                !string.IsNullOrEmpty(x.equals) && state.flags?.Get(x.flag) == x.equals);
            return variant?.illustration != null ? variant.illustration : illustration;
        }

        public bool Matches(Day1Content content, Day1Snapshot state)
        {
            if (state.Phase != Day1Phase.Narrative || state.narrativeCursor?.sequenceId != sequenceId ||
                (!string.IsNullOrEmpty(grade) && grade != state.Grade) ||
                (!string.IsNullOrEmpty(outcome) && outcome != state.tomoriOutcome)) return false;
            var seq = content?.narrative?.Find(sequenceId);
            if (seq == null) return false;
            var current = Array.FindIndex(seq.nodes, x => x.id == state.narrativeCursor.nodeId);
            var first = Array.FindIndex(seq.nodes, x => x.id == startNodeId);
            var last = Array.FindIndex(seq.nodes, x => x.id == endNodeId);
            if (first < 0 || last < first) return false;
            if (boundaryMode == "replace")
                return current == first || state.pendingCinematic == id;
            return current >= first && current <= last;
        }
    }

    [Serializable] public sealed class CinematicVoiceCue
    {
        public string id, nodeId, speakerId;
        [TextArea] public string expectedText;
        public AudioClip audio;
    }

    [CreateAssetMenu(menuName = "Neon Teahouse/Cinematic Catalog")]
    public sealed class CinematicCatalog : ScriptableObject
    {
        public string narrativeRevision;
        public CinematicCue[] cues = Array.Empty<CinematicCue>();
        public CinematicVoiceCue[] voices = Array.Empty<CinematicVoiceCue>();

        public CinematicCue Find(Day1Content content, Day1Snapshot state) =>
            cues.FirstOrDefault(x => x != null && x.Matches(content, state) &&
                (!x.IsBoundary || !state.completedCinematics.Contains(x.id)));

        /// <summary>Optional stale media must not disable valid story boundaries.</summary>
        public CinematicCatalog CreatePlayableCopy(FourDayNarrativeContent narrative, out string[] rejected)
        {
            var result = CreateInstance<CinematicCatalog>();
            result.narrativeRevision = narrative?.revision;
            var problems = new List<string>();
            if (narrative == null)
            {
                rejected = new[] { "Cinematic narrative revision does not match." };
                return result;
            }
            var nodes = narrative.sequences.SelectMany(x => x.nodes).ToDictionary(x => x.id);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var acceptedCues = new List<CinematicCue>();
            foreach (var cue in cues ?? Array.Empty<CinematicCue>())
            {
                var err = ValidateSingleCue(cue, narrative, ids, acceptedCues);
                if (err != null) { problems.Add(err); continue; }
                ids.Add(cue.id);
                acceptedCues.Add(cue);
            }
            var voiceNodes = new HashSet<string>(StringComparer.Ordinal);
            var acceptedVoices = new List<CinematicVoiceCue>();
            foreach (var voice in voices ?? Array.Empty<CinematicVoiceCue>())
            {
                if (voice == null || string.IsNullOrWhiteSpace(voice.id) || ids.Contains(voice.id) ||
                    string.IsNullOrEmpty(voice.nodeId) || voiceNodes.Contains(voice.nodeId))
                { problems.Add("Null or duplicate voice binding."); continue; }
                if (!nodes.TryGetValue(voice.nodeId, out var node) || node.kind != "line" || node.text != voice.expectedText)
                { problems.Add(voice.id + ": voice text no longer matches its node."); continue; }
                if (node.speakerId != voice.speakerId && !(voice.speakerId == "taki" && node.speaker == "过去的椎名立希"))
                { problems.Add(voice.id + ": speaker mismatch."); continue; }
                ids.Add(voice.id);
                voiceNodes.Add(voice.nodeId);
                acceptedVoices.Add(voice);
            }
            result.cues = acceptedCues.ToArray();
            result.voices = acceptedVoices.ToArray();
            rejected = problems.Distinct().ToArray();
            return result;
        }

        private static string ValidateSingleCue(CinematicCue cue, FourDayNarrativeContent narrative,
            HashSet<string> ids, List<CinematicCue> existingCues)
        {
            if (cue == null || string.IsNullOrWhiteSpace(cue.id) || ids.Contains(cue.id))
                return "Null or duplicate cinematic id.";
            var sequence = narrative.Find(cue.sequenceId);
            var first = sequence == null ? -1 : Array.FindIndex(sequence.nodes, x => x.id == cue.startNodeId);
            var last = sequence == null ? -1 : Array.FindIndex(sequence.nodes, x => x.id == cue.endNodeId);
            if (first < 0 || last < first) return cue.id + ": invalid node range.";
            if (!string.IsNullOrEmpty(cue.boundaryMode) && !cue.IsBoundary) return cue.id + ": unknown cinematic boundary mode.";
            if (cue.IsBoundary && (cue.transitionBeforeDialogue || cue.fallbackCaptions == null ||
                cue.fallbackCaptions.Length == 0 || cue.fallbackCaptions.Any(string.IsNullOrWhiteSpace)))
                return cue.id + ": a boundary needs nonempty fallback captions and cannot be a still transition.";
            var backgrounds = cue.fallbackBackgroundIds;
            if (backgrounds != null && backgrounds.Length > 0 && (!cue.IsBoundary || cue.fallbackCaptions == null ||
                backgrounds.Length != cue.fallbackCaptions.Length))
                return cue.id + ": fallback background IDs must match the boundary captions.";
            if (cue.boundaryMode == "transition" && first != last)
                return cue.id + ": a transition must be anchored to one node.";
            var rangeNodes = sequence.nodes.Skip(first).Take(last - first + 1);
            var isProloguePrefix = cue.sequenceId == "day1.opening" && first == 0;
            var hasForbiddenChoice = isProloguePrefix
                ? rangeNodes.Any(n => n.kind == "choice" && n.options.Any(o => o.scope != "local"))
                : rangeNodes.Any(n => n.kind != "line");
            if (cue.boundaryMode == "replace" && hasForbiddenChoice)
                return cue.id + ": replacement is restricted to line-only ranges or the prologue prefix with local choices.";
            if (!string.IsNullOrEmpty(cue.grade) && !new[] { "A", "B", "C" }.Contains(cue.grade)) return cue.id + ": unknown grade.";
            if (!string.IsNullOrEmpty(cue.outcome) && !CampaignFinale.IsKnownOutcome(cue.outcome)) return cue.id + ": unknown outcome.";
            if (cue.transitionBeforeDialogue && (first != last || cue.video != null || string.IsNullOrWhiteSpace(cue.presentationContext)))
                return cue.id + ": a still transition requires one node, a context, and no video.";
            var variants = cue.illustrationVariants ?? Array.Empty<CinematicIllustrationVariant>();
            if (variants.Any(x => x == null || !ChoiceFlagState.IsKnownName(x.flag) || string.IsNullOrWhiteSpace(x.equals)))
                return cue.id + ": invalid illustration condition.";
            if (variants.Where(x => x != null).GroupBy(x => x.flag).Any(x => x.Select(v => v.equals).Distinct().Count() != x.Count()) ||
                variants.Where(x => x != null).Select(x => x.flag).Distinct().Count() > 1)
                return cue.id + ": ambiguous illustration conditions.";
            foreach (var node in sequence.nodes.Skip(first).Take(last - first + 1))
            {
                if (node.kind != "line" && cue.boundaryMode != "replace") return cue.id + ": a presentation cannot cover a choice.";
                if (!string.IsNullOrEmpty(node.grades) && (string.IsNullOrEmpty(cue.grade) || !node.grades.Contains(cue.grade)))
                    return cue.id + ": grade range exposes another memory version.";
                if (!string.IsNullOrEmpty(node.outcome) && node.outcome != cue.outcome) return cue.id + ": outcome mismatch.";
            }
            foreach (var other in existingCues)
            {
                if (other == null || other.sequenceId != cue.sequenceId) continue;
                if (cue.boundaryMode == "transition" || other.boundaryMode == "transition") continue;
                if ((cue.boundaryMode == "replace" && other.id.StartsWith("cg-", StringComparison.Ordinal) && string.IsNullOrEmpty(other.boundaryMode) && other.video == null) ||
                    (other.boundaryMode == "replace" && cue.id.StartsWith("cg-", StringComparison.Ordinal) && string.IsNullOrEmpty(cue.boundaryMode) && cue.video == null))
                    continue;
                if (!string.IsNullOrEmpty(cue.grade) && !string.IsNullOrEmpty(other.grade) && cue.grade != other.grade) continue;
                if (!string.IsNullOrEmpty(cue.outcome) && !string.IsNullOrEmpty(other.outcome) && cue.outcome != other.outcome) continue;
                var a = Array.FindIndex(sequence.nodes, x => x.id == other.startNodeId);
                var b = Array.FindIndex(sequence.nodes, x => x.id == other.endNodeId);
                if (a >= 0 && b >= a && first <= b && last >= a) return cue.id + ": overlaps " + other.id;
            }
            return null;
        }

        public string[] Validate(FourDayNarrativeContent narrative)
        {
            var errors = new List<string>();
            if (narrative == null || narrativeRevision != narrative.revision)
            { errors.Add("Cinematic narrative revision does not match."); return errors.ToArray(); }
            if (cues == null || voices == null) return new[] { "Missing cinematic arrays." };
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cue in cues)
            {
                if (cue == null || string.IsNullOrWhiteSpace(cue.id) || !ids.Add(cue.id))
                { errors.Add("Null or duplicate cinematic id."); continue; }
                var sequence = narrative.Find(cue.sequenceId);
                var first = sequence == null ? -1 : Array.FindIndex(sequence.nodes, x => x.id == cue.startNodeId);
                var last = sequence == null ? -1 : Array.FindIndex(sequence.nodes, x => x.id == cue.endNodeId);
                if (first < 0 || last < first) { errors.Add(cue.id + ": invalid node range."); continue; }
                if (!string.IsNullOrEmpty(cue.boundaryMode) && !cue.IsBoundary)
                    errors.Add(cue.id + ": unknown cinematic boundary mode.");
                if (cue.IsBoundary && (cue.transitionBeforeDialogue || cue.fallbackCaptions == null ||
                    cue.fallbackCaptions.Length == 0 || cue.fallbackCaptions.Any(string.IsNullOrWhiteSpace)))
                    errors.Add(cue.id + ": a boundary needs nonempty fallback captions and cannot be a still transition.");
                var backgrounds = cue.fallbackBackgroundIds;
                if (backgrounds != null && backgrounds.Length > 0 && (!cue.IsBoundary || cue.fallbackCaptions == null ||
                    backgrounds.Length != cue.fallbackCaptions.Length))
                    errors.Add(cue.id + ": fallback background IDs must match the boundary captions.");
                if (cue.boundaryMode == "transition" && first != last)
                    errors.Add(cue.id + ": a transition must be anchored to one node.");
                // Line-only cutscene ranges and the prologue prefix (local choices only) may be replaced.
                // Non-local story decisions must remain owned by the player and the flow.
                var rangeNodes = sequence.nodes.Skip(first).Take(last - first + 1);
                var isProloguePrefix = cue.sequenceId == "day1.opening" && first == 0;
                var hasForbiddenChoice = isProloguePrefix
                    ? rangeNodes.Any(n => n.kind == "choice" && n.options.Any(o => o.scope != "local"))
                    : rangeNodes.Any(n => n.kind != "line");
                if (cue.boundaryMode == "replace" && hasForbiddenChoice)
                    errors.Add(cue.id + ": replacement is restricted to line-only ranges or the prologue prefix with local choices.");
                if (!string.IsNullOrEmpty(cue.grade) && !new[] { "A", "B", "C" }.Contains(cue.grade)) errors.Add(cue.id + ": unknown grade.");
                if (!string.IsNullOrEmpty(cue.outcome) && !CampaignFinale.IsKnownOutcome(cue.outcome)) errors.Add(cue.id + ": unknown outcome.");
                if (cue.transitionBeforeDialogue && (first != last || cue.video != null || string.IsNullOrWhiteSpace(cue.presentationContext)))
                    errors.Add(cue.id + ": a still transition requires one node, a context, and no video.");
                var variants = cue.illustrationVariants ?? Array.Empty<CinematicIllustrationVariant>();
                if (variants.Any(x => x == null || !ChoiceFlagState.IsKnownName(x.flag) || string.IsNullOrWhiteSpace(x.equals)))
                    errors.Add(cue.id + ": invalid illustration condition.");
                if (variants.Where(x => x != null).GroupBy(x => x.flag).Any(x => x.Select(v => v.equals).Distinct().Count() != x.Count()) ||
                    variants.Where(x => x != null).Select(x => x.flag).Distinct().Count() > 1)
                    errors.Add(cue.id + ": ambiguous illustration conditions.");
                foreach (var node in sequence.nodes.Skip(first).Take(last - first + 1))
                {
                    if (node.kind != "line" && cue.boundaryMode != "replace") errors.Add(cue.id + ": a presentation cannot cover a choice.");
                    if (!string.IsNullOrEmpty(node.grades) && (string.IsNullOrEmpty(cue.grade) || !node.grades.Contains(cue.grade)))
                        errors.Add(cue.id + ": grade range exposes another memory version.");
                    if (!string.IsNullOrEmpty(node.outcome) && node.outcome != cue.outcome) errors.Add(cue.id + ": outcome mismatch.");
                }
                foreach (var other in cues.Where(x => x != null && !ReferenceEquals(x, cue) && x.sequenceId == cue.sequenceId))
                {
                    if (cue.boundaryMode == "transition" || other.boundaryMode == "transition") continue;
                    if ((cue.boundaryMode == "replace" && other.id.StartsWith("cg-", StringComparison.Ordinal) && string.IsNullOrEmpty(other.boundaryMode) && other.video == null) ||
                        (other.boundaryMode == "replace" && cue.id.StartsWith("cg-", StringComparison.Ordinal) && string.IsNullOrEmpty(cue.boundaryMode) && cue.video == null))
                        continue;
                    if (!string.IsNullOrEmpty(cue.grade) && !string.IsNullOrEmpty(other.grade) && cue.grade != other.grade) continue;
                    if (!string.IsNullOrEmpty(cue.outcome) && !string.IsNullOrEmpty(other.outcome) && cue.outcome != other.outcome) continue;
                    var a = Array.FindIndex(sequence.nodes, x => x.id == other.startNodeId);
                    var b = Array.FindIndex(sequence.nodes, x => x.id == other.endNodeId);
                    if (a >= 0 && b >= a && first <= b && last >= a) errors.Add(cue.id + ": overlaps " + other.id);
                }
            }
            var nodes = narrative.sequences.SelectMany(x => x.nodes).ToDictionary(x => x.id);
            var voiceNodes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var voice in voices)
            {
                if (voice == null || string.IsNullOrWhiteSpace(voice.id) || !ids.Add(voice.id) || string.IsNullOrEmpty(voice.nodeId) || !voiceNodes.Add(voice.nodeId))
                { errors.Add("Null or duplicate voice binding."); continue; }
                if (!nodes.TryGetValue(voice.nodeId, out var node) || node.kind != "line" || node.text != voice.expectedText)
                    errors.Add(voice.id + ": voice text no longer matches its node.");
                else if (node.speakerId != voice.speakerId && !(voice.speakerId == "taki" && node.speaker == "过去的椎名立希"))
                    errors.Add(voice.id + ": speaker mismatch.");
            }
            return errors.Distinct().ToArray();
        }
    }
}
