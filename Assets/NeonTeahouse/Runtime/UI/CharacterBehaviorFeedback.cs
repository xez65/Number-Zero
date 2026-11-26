using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;

namespace NeonTeahouse.UI
{
    /// <summary>Presentation of accepted results; no evaluation of player morality or modification of the flow.</summary>
    public static class CharacterBehaviorFeedback
    {
        public static CharacterBehaviorCue ForAcceptedCommand(Day1Command command, Day1Snapshot before,
            Day1Snapshot after, Day1Content content)
        {
            if (command == null || before == null || after == null || content == null) return null;
            switch (command.Type)
            {
                case Day1CommandType.Observe: return Cue("taki", "think");
                case Day1CommandType.ChooseNarrative:
                    return NarrativeSequencePlayer.Current(content, before)?.options?.FirstOrDefault(x => x.id == command.ChoiceId)?.behavior;
                case Day1CommandType.Brew:
                case Day1CommandType.PrepareTea:
                    return IsTeaServiceTransition(command,before,after) ? Cue(content.customer?.id,TeaGradeTag(after.Grade)) : null;
                case Day1CommandType.ChooseConversation:
                case Day1CommandType.ChoosePostTea: return Cue(content.customer?.id, "listen");
                case Day1CommandType.SaveJournal: return Cue("taki", "resolve");
                default: return null;
            }
        }

        public static bool IsTeaServiceTransition(Day1Command command,Day1Snapshot before,Day1Snapshot after) =>
            command!=null && before!=null && after!=null &&
            (command.Type==Day1CommandType.Brew || command.Type==Day1CommandType.PrepareTea && command.TeaAction=="serve") &&
            before.Phase==Day1Phase.Brewing && !before.Brewed && after.Phase==Day1Phase.Feedback && after.Brewed && TeaGradeTag(after.Grade)!=null;

        public static string TeaGradeTag(string grade)=>grade=="A"?"warm":grade=="B"?"think":grade=="C"?"hesitate":null;

        // Only delivered actions are used. These project the customer's part, not missing shared staging.
        public static string NativeTeaAction(string character,string grade)
        {
            if(TeaGradeTag(grade)==null)return null;
            switch(character)
            {
                case "suyo":return grade=="A"?"Script_cup_hold":grade=="B"?"Script_inhale_aroma":"Script_cup_tremble";
                case "eri":return "Script_cup_hold";
                case "tomori":return grade=="C"?"PutCup":"PickCup";
                // Day 4's feedback is Taki's response. Do not invent a successful drink for Sakiko.
                case "sakiko":return "CupTableIdle";
                default:return null;
            }
        }

        private static CharacterBehaviorCue Cue(string target, string tag) => string.IsNullOrEmpty(target) ? null :
            new CharacterBehaviorCue { targetId = target, tag = tag };
    }
}
