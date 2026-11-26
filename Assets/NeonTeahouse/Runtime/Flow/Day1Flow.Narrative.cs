using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    public sealed partial class Day1Flow
    {
        private bool StartNarrative(string stage, Day1Phase returnPhase)
        {
            if (content.narrative == null) return false;
            var id = stage.Contains(".") ? stage : "day" + snapshot.Day + "." + stage;
            var sequence = content.narrative.Find(id);
            if (sequence == null) throw new ContentValidationException("Missing narrative sequence: " + id);
            // Old saves already made these choices. Preserve the choice without applying rewards again.
            foreach (var node in sequence.nodes.Where(x => x.kind == "choice"))
            {
                if (snapshot.narrativeChoices.Any(x => x.nodeId == node.id)) continue;
                var old = node.options.FirstOrDefault(x =>
                    (x.scope == "conversation" && x.id == snapshot.conversationChoiceId) ||
                    (x.scope == "post-tea" && x.id == snapshot.postTeaChoiceId));
                if (old != null) snapshot.narrativeChoices.Add(new NarrativeChoiceRecord { nodeId = node.id, optionId = old.id });
            }
            snapshot.narrativeRevision = content.narrative.revision;
            snapshot.narrativeCursor = new NarrativeCursor { sequenceId = id, returnPhase = returnPhase };
            snapshot.phase = Day1Phase.Narrative;
            MoveNarrative(sequence, -1);
            return true;
        }

        private Day1TransitionResult AdvanceNarrative()
        {
            var node = NarrativeSequencePlayer.Current(content, snapshot);
            if (snapshot.phase != Day1Phase.Narrative || node == null || node.kind != "line")
                return Day1TransitionResult.Reject("请先完成当前选择。");
            // If a pending movie was removed from a later build, ordinary text can
            // still advance without leaving a stale in-progress record in the save.
            snapshot.pendingCinematic = null;
            MarkNarrativeRead(node.id);
            var sequence = content.narrative.Find(snapshot.narrativeCursor.sequenceId);
            MoveNarrative(sequence, Array.IndexOf(sequence.nodes, node));
            return Day1TransitionResult.Accept("剧情已推进。");
        }

        private Day1TransitionResult ChooseNarrative(string optionId)
        {
            var node = NarrativeSequencePlayer.Current(content, snapshot);
            if (snapshot.phase != Day1Phase.Narrative || node?.kind != "choice" ||
                snapshot.narrativeChoices.Any(x => x.nodeId == node.id))
                return Day1TransitionResult.Reject("当前没有可作出的选择。");
            var option = node.options.FirstOrDefault(x => x.id == optionId);
            if (option == null) return Day1TransitionResult.Reject("未知剧情选项。");
            var legacy = option.scope == "conversation"
                ? content.conversation.choices.FirstOrDefault(x => x.id == option.id)
                : option.scope == "post-tea" ? FindPostTeaChoice(option.id) : null;
            if (option.scope != "local" && legacy == null)
                return Day1TransitionResult.Reject("选项与当日内容不一致。");
            snapshot.narrativeChoices.Add(new NarrativeChoiceRecord { nodeId = node.id, optionId = option.id });
            if (legacy != null)
            {
                if (option.scope == "conversation")
                {
                    ApplyConversationChoiceEffects(legacy);
                    snapshot.conversationChoiceId = option.id;
                    snapshot.conversationResolved = true;
                }
                else
                {
                    snapshot.flags.Apply(legacy.flags);
                    AddFacts(legacy.facts);
                    snapshot.understanding = Math.Max(0, snapshot.understanding + legacy.understandingGain);
                    AddCharacterUnderstanding(legacy.understandingGain);
                    snapshot.preservationFlag = snapshot.flags.Get("day1_preservation");
                    snapshot.postTeaChoiceId = option.id;
                    ProtagonistDisposition.ApplyChoice(snapshot, option.id);
                    snapshot.identityRevealLineIndex = DayLineSequences.IdentityReveal(content, snapshot.flags, option.id).Count;
                }
            }
            else ProtagonistDisposition.ApplyChoice(snapshot, option.id, node.id);
            MarkNarrativeRead(node.id);
            var sequence = content.narrative.Find(snapshot.narrativeCursor.sequenceId);
            MoveNarrative(sequence, Array.IndexOf(sequence.nodes, node));
            return Day1TransitionResult.Accept("选择已记录。");
        }

        private void MoveNarrative(NarrativeSequence sequence, int afterIndex)
        {
            for (var i = afterIndex + 1; i < sequence.nodes.Length; i++)
            {
                var candidate = sequence.nodes[i];
                if (!NarrativeSequencePlayer.IsVisible(candidate, snapshot)) continue;
                snapshot.narrativeCursor.nodeId = candidate.id;
                return;
            }
            var returnPhase = snapshot.narrativeCursor.returnPhase;
            snapshot.narrativeCursor = null;
            if (sequence.id == "day" + snapshot.Day + ".after-journal")
            {
                snapshot.nightClosure = NightClosureState.Complete;
                snapshot.nightSummary = Day1JournalState.BuildSummary(content, snapshot);
            }
            if (sequence.id.EndsWith(".conversation", StringComparison.Ordinal)) snapshot.conversationResolved = true;
            if (CampaignFinale.IsAutomaticFlow(snapshot) &&
                sequence.id == "epilogue." + snapshot.tomoriOutcome)
            {
                snapshot.epilogueCompleted = true;
                snapshot.endingChoice = CampaignFinale.ResolveEnding(snapshot);
            }
            var next = CampaignFinale.NextSequence(snapshot, sequence.id);
            if (next != null)
            {
                StartNarrative(next, CampaignFinale.ReturnPhase(snapshot, next));
                return;
            }
            snapshot.phase = returnPhase;
            if (returnPhase == Day1Phase.Departure) StartNarrative("departure", Day1Phase.DayComplete);
        }

        private void MarkNarrativeRead(string id)
        {
            if (!snapshot.readNarrativeNodes.Contains(id)) snapshot.readNarrativeNodes.Add(id);
        }

        private Day1TransitionResult BeginFinale()
        {
            if (content.narrative == null || snapshot.phase != Day1Phase.SliceComplete ||
                snapshot.Day != 4 || !snapshot.NightClosed || snapshot.CompletedNights.Count != 3)
                return Day1TransitionResult.Reject("先读完本夜的收束，再面对天亮。");
            snapshot.finaleFlowVersion = CampaignFinale.CurrentFlowVersion;
            snapshot.epilogueCompleted = false;
            snapshot.tomoriOutcome = CampaignFinale.Outcome(snapshot);
            snapshot.finaleMissingRequirements = CampaignFinale.MissingRequirements(snapshot);
            StartNarrative(CampaignFinale.CommonSequence(snapshot), Day1Phase.CampaignComplete);
            return Day1TransitionResult.Accept("面对天亮。");
        }

        private Day1TransitionResult ChooseEnding(string id)
        {
            if (CampaignFinale.IsAutomaticFlow(snapshot) ||
                snapshot.phase != Day1Phase.FinalChoice || content.narrative == null ||
                !content.narrative.endings.Any(x => x.id == id) || !CampaignFinale.CanChooseEnding(snapshot, id))
                return Day1TransitionResult.Reject("当前不能确认这个方向。");
            snapshot.endingChoice = id;
            if (!CampaignFinale.IsAutomaticFlow(snapshot))
            {
                snapshot.tomoriOutcome = CampaignFinale.LegacyOutcome(snapshot);
                snapshot.finaleMissingRequirements = CampaignFinale.LegacyMissingRequirements(snapshot);
            }
            StartNarrative("decision." + id, Day1Phase.CampaignComplete);
            return Day1TransitionResult.Accept("方向已确认。");
        }

        private void AddCharacterUnderstanding(int amount)
        {
            var id = content.customer.id;
            var record = snapshot.characterUnderstanding.Find(x => x.characterId == id);
            if (record == null)
            {
                record = new CharacterUnderstandingRecord { characterId = id };
                snapshot.characterUnderstanding.Add(record);
            }
            record.value = Math.Max(0, record.value + amount);
        }

        private void RecoverCharacterUnderstanding(Day1Snapshot state)
        {
            if (state.characterProgressVersion != 0) return;
            // Never attribute the global total to Tomori. Recover only choices/grades the save proves.
            var days = content.narrative?.days ?? new[] { new NarrativeLegacyDay {
                day = state.Day, customerId = content.customer.id, choices = content.conversation.choices,
                feedback = content.teaProfile.gradeFeedback } };
            foreach (var day in days)
            {
                if (day.day > state.Day) continue;
                var completed = state.completedNights.Find(x => x.day == day.day);
                if (day.day != state.Day && completed == null) continue;
                var choice = day.choices.FirstOrDefault(x =>
                    (day.day == state.Day && x.id == state.conversationChoiceId) ||
                    (x.flags != null && ChoiceFlagState.Names.Any(n => x.flags.Get(n) != null) &&
                     ChoiceFlagState.Names.All(n => x.flags.Get(n) == null || state.flags.Matches(n, x.flags.Get(n)))));
                var grade = completed?.grade ?? (day.day == state.Day && state.brewed ? state.grade : null);
                var feedback = grade == "A" ? day.feedback.A : grade == "B" ? day.feedback.B : grade == "C" ? day.feedback.C : null;
                var amount = (choice?.understandingGain ?? 0) + (feedback?.understandingGain ?? 0);
                if (amount > 0) state.characterUnderstanding.Add(new CharacterUnderstandingRecord { characterId = day.customerId, value = amount });
            }
            state.characterProgressVersion = 1;
        }
    }
}
