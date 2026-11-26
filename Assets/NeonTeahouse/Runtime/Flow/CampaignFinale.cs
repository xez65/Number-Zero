using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    public static class CampaignFinale
    {
        public const int CurrentFlowVersion = 3;
        public const int TwoOutcomeFlowVersion = 2;
        public const int QuietLightMaximumObsession = 29;
        public const int KeepLightMaximumObsession = 69;
        public const int RescuedMinimumMemory = 80;
        public const int RescuedMinimumEmpathy = 50;

        public static string ResolveEnding(Day1Snapshot state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return state.Obsession <= QuietLightMaximumObsession ? "quiet-light" :
                state.Obsession <= KeepLightMaximumObsession ? "keep-light" : "old-aroma";
        }

        public static bool CanChooseEnding(Day1Snapshot state, string id)
        {
            if (state == null) return false;
            // Existing final-choice saves retain the three directions they were promised.
            if (state.finaleFlowVersion == 0) return id == "keep-light" || id == "old-aroma" || id == "quiet-light";
            return ResolveEnding(state) == id;
        }

        public static string[] AvailableEndings(Day1Snapshot state)
        {
            var result = new List<string>();
            foreach (var id in new[] { "keep-light", "old-aroma", "quiet-light" })
                if (CanChooseEnding(state, id)) result.Add(id);
            return result.ToArray();
        }

        public static string[] MissingRequirements(Day1Snapshot state)
        {
            var missing = new List<string>();
            if (state.Memory < RescuedMinimumMemory) missing.Add("memory");
            if (state.Empathy < RescuedMinimumEmpathy) missing.Add("empathy");
            return missing.ToArray();
        }

        public static string Outcome(Day1Snapshot state)
        {
            if (state.finaleFlowVersion == 0) return LegacyOutcome(state);
            if (state.finaleFlowVersion == TwoOutcomeFlowVersion) return TwoOutcome(state);
            var memory = state.Memory >= RescuedMinimumMemory;
            var empathy = state.Empathy >= RescuedMinimumEmpathy;
            return memory ? empathy ? "partner" : "fox" : empathy ? "sheltered" : "ashes";
        }

        public static string TwoOutcome(Day1Snapshot state) => MissingRequirements(state).Length == 0 ? "rescued" : "missing";
        public static bool IsAutomaticFlow(Day1Snapshot state) => state.finaleFlowVersion >= TwoOutcomeFlowVersion;
        public static string CommonSequence(Day1Snapshot state) => state.finaleFlowVersion == CurrentFlowVersion ? "epilogue.fire" : "epilogue.common";
        public static bool IsKnownOutcome(string id) => id == "rescued" || id == "missing" ||
            id == "partner" || id == "sheltered" || id == "fox" || id == "ashes";
        public static bool IsFourOutcome(string id) => id == "partner" || id == "sheltered" || id == "fox" || id == "ashes";
        public static bool IsTomoriSaved(string id) => id == "rescued" || id == "partner" || id == "sheltered";
        public static string OutcomeSummary(string id)
        {
            switch (id)
            {
                case "partner": return "高松灯已回到茶馆，成为立希的伙伴。";
                case "sheltered": return "高松灯已获救，正在茶馆休养。立希留下了温水与干净的被褥。";
                case "fox": return "立希救回了高松灯带出的小狐狸。高松灯未能被带回，生死仍未确认。";
                case "ashes": return "高松灯焚毁了一切。立希赶到时，已经无法挽回她的死亡。";
                case "rescued": return "高松灯已获救，后续询问与责任仍在继续。";
                case "missing": return "高松灯仍然失联，寻找与核对没有结束。";
                default: return string.Empty;
            }
        }
        public static string SummaryText(string id) => OutcomeSummary(id);

        public static string NextSequence(Day1Snapshot state, string current)
        {
            if (IsAutomaticFlow(state))
            {
                if (current == CommonSequence(state)) return "epilogue." + state.tomoriOutcome;
                if (current == "epilogue." + state.tomoriOutcome) return "decision." + state.endingChoice;
                if (current == "decision." + state.endingChoice) return "ending." + state.endingChoice;
                return null;
            }
            if (current == "decision." + state.endingChoice) return "epilogue.common";
            if (current == "epilogue.common") return "epilogue." + state.tomoriOutcome;
            if (current == "epilogue.rescued" || current == "epilogue.missing") return "ending." + state.endingChoice;
            return null;
        }

        public static bool IsFinaleSequence(string id) => id != null &&
            (id.StartsWith("epilogue.", StringComparison.Ordinal) || id.StartsWith("decision.", StringComparison.Ordinal) ||
             id.StartsWith("ending.", StringComparison.Ordinal));

        public static Day1Phase ReturnPhase(Day1Snapshot state, string sequenceId) => Day1Phase.CampaignComplete;

        public static void MigrateFlowVersion(Day1Snapshot state)
        {
            if (state.finaleFlowVersion != 0 && state.finaleFlowVersion != TwoOutcomeFlowVersion && state.finaleFlowVersion != CurrentFlowVersion)
                throw new ContentValidationException("Unsupported finale flow version.");
            // A legacy finale already has a meaningful position/order; never replay its epilogue.
            if (state.finaleFlowVersion != CurrentFlowVersion && state.phase != Day1Phase.FinalChoice &&
                state.phase != Day1Phase.CampaignComplete && !IsFinaleSequence(state.narrativeCursor?.sequenceId) &&
                string.IsNullOrEmpty(state.endingChoice)) state.finaleFlowVersion = CurrentFlowVersion;
        }

        public static string LegacyOutcome(Day1Snapshot state) => state.MemoryProgress >= 80 &&
            state.UnderstandingFor("tomori") >= 6 && state.Flags.Matches("tomori_resolved", "true") ? "rescued" : "missing";

        public static string[] LegacyMissingRequirements(Day1Snapshot state)
        {
            var missing = new List<string>();
            if (state.MemoryProgress < 80) missing.Add("memory");
            if (state.UnderstandingFor("tomori") < 6) missing.Add("understanding");
            if (!state.Flags.Matches("tomori_resolved", "true")) missing.Add("agreement");
            return missing.ToArray();
        }

        public static void ValidateState(Day1Content content, Day1Snapshot state)
        {
            if (state.Day != 4 || !state.NightClosed || state.CompletedNights.Count != 3)
                throw new ContentValidationException("Finale requires all four nights to be closed.");
            var endingExists = content.narrative.endings.Any(x => x.id == state.endingChoice);
            if (state.finaleFlowVersion == 0)
            {
                if (state.phase == Day1Phase.FinalChoice) return;
                if (!endingExists || (state.tomoriOutcome != "rescued" && state.tomoriOutcome != "missing"))
                    throw new ContentValidationException("Invalid saved legacy finale selection.");
                if (state.tomoriOutcome != LegacyOutcome(state))
                    throw new ContentValidationException("Saved legacy epilogue disagrees with its prerequisites.");
                return;
            }
            if (!IsAutomaticFlow(state) || state.phase == Day1Phase.FinalChoice)
                throw new ContentValidationException("Invalid finale flow stage.");
            if ((state.finaleFlowVersion == CurrentFlowVersion ? !IsFourOutcome(state.tomoriOutcome) :
                    state.tomoriOutcome != "rescued" && state.tomoriOutcome != "missing") ||
                content.narrative.Find("epilogue." + state.tomoriOutcome) == null || state.tomoriOutcome != Outcome(state))
                throw new ContentValidationException("Saved epilogue disagrees with Taki's recorded disposition.");
            var stage = state.narrativeCursor?.sequenceId;
            var inEpilogue = stage != null && stage.StartsWith("epilogue.", StringComparison.Ordinal);
            if (inEpilogue)
            {
                if (state.epilogueCompleted || !string.IsNullOrEmpty(state.endingChoice) ||
                    (stage != CommonSequence(state) && stage != "epilogue." + state.tomoriOutcome))
                    throw new ContentValidationException("Ending cannot precede the epilogue.");
            }
            else if (!state.epilogueCompleted || !endingExists || state.endingChoice != ResolveEnding(state) ||
                (stage != null && stage != "decision." + state.endingChoice && stage != "ending." + state.endingChoice))
                throw new ContentValidationException("Saved ending disagrees with Taki's obsession or epilogue progress.");
        }
    }
}
