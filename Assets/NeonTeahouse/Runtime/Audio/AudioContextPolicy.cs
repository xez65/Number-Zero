using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;

namespace NeonTeahouse.Audio
{
    public readonly struct AudioSceneCue
    {
        public AudioSceneCue(string music, string ambience) { Music = music; Ambience = ambience; }
        public string Music { get; }
        public string Ambience { get; }
    }

    public static class AudioContextPolicy
    {
        public static readonly AudioSceneCue TitleCue = new AudioSceneCue("music.title", "ambience.rain");

        public static AudioSceneCue Select(Day1Content content, Day1Snapshot state, bool menuVisible = false)
        {
            if (menuVisible) return TitleCue;
            if (state == null) return new AudioSceneCue("music.warm", "ambience.room");
            var node = state.Phase == Day1Phase.Narrative ? NarrativeSequencePlayer.Current(content, state) : null;
            var sequence = state.narrativeCursor?.sequenceId ?? "";
            if (sequence == "epilogue.common") return new AudioSceneCue("music.undertow", "ambience.room");
            if (sequence == "epilogue.fire" || sequence == "epilogue.partner" || sequence == "epilogue.sheltered" || sequence == "epilogue.fox" || sequence == "epilogue.ashes")
            {
                var threshold = sequence == "epilogue.partner" ? 22 : sequence == "epilogue.sheltered" ? 19 : sequence == "epilogue.fox" ? 18 : 12;
                var suffix = node?.id == null ? "" : node.id.Substring(node.id.LastIndexOf('.') + 1);
                if (!int.TryParse(suffix, out var index)) return new AudioSceneCue("music.fire", "ambience.room");
                var music = sequence == "epilogue.fire" || index < threshold ? "music.fire" : Aftermath(state.tomoriOutcome);
                return new AudioSceneCue(music, EpilogueAmbience(sequence, index));
            }
            if (sequence.StartsWith("ending.", StringComparison.Ordinal) || state.Phase == Day1Phase.CampaignComplete)
                return new AudioSceneCue("music.ending", "ambience.room");
            if (CampaignFinale.IsFinaleSequence(sequence) || state.Phase == Day1Phase.CampaignComplete || state.Phase == Day1Phase.FinalChoice)
                return new AudioSceneCue(Aftermath(state.tomoriOutcome), "ambience.room");
            if (node?.context != null && node.context.StartsWith("过去", StringComparison.Ordinal))
            {
                var recollection = node.context.Contains("白灯") ? "music.undertow" :
                    node.context.Contains("丹凤门") || node.context.Contains("裂隙") || node.context.Contains("被捕") ? "music.revelation" : "music.memory";
                var rain = node.context == "过去 · 西市至城南旧路" || node.context == "过去 · 子午道旧支线";
                return new AudioSceneCue(recollection, rain ? "ambience.rain" : "ambience.room");
            }
            if (state.Phase == Day1Phase.Backroom || state.Phase == Day1Phase.SliceComplete ||
                sequence.EndsWith(".before-journal", StringComparison.Ordinal) || sequence.EndsWith(".after-journal", StringComparison.Ordinal))
                return new AudioSceneCue("music.backroom", "ambience.room");
            if (state.Phase == Day1Phase.Brewing) return new AudioSceneCue("music.brewing", "ambience.room");
            if (state.Day == 4) return new AudioSceneCue("music.revelation", "ambience.room");
            if (state.Day == 3) return new AudioSceneCue("music.undertow", "ambience.room");
            if (state.Day == 2) return new AudioSceneCue("music.day2-mist", node?.context != null && node.context.Contains("山路") ? "ambience.rain" : "ambience.room");
            return new AudioSceneCue("music.warm", node?.context != null && node.context.Contains("山路") ? "ambience.rain" : "ambience.room");
        }

        private static string EpilogueAmbience(string sequence, int index)
        {
            // The authored "曲江地下" label also covers perimeter, exits and the
            // extinguished site. Sound follows the actual action: underground cooling
            // corridor nodes now play the reviewed ambience.cooling-tunnel loop.
            switch (sequence)
            {
                case "epilogue.fire":
                    return index == 1 ? "ambience.rain" : index == 8 ? "ambience.fire" : "ambience.room";
                case "epilogue.partner":
                    return index < 6 || index >= 24 ? "ambience.room" : index >= 22 ? "ambience.rain" : "ambience.cooling-tunnel";
                case "epilogue.sheltered":
                    return index < 2 || index >= 22 ? "ambience.room" : index < 5 || index >= 18 ? "ambience.rain" : "ambience.cooling-tunnel";
                case "epilogue.fox":
                    return index < 4 || index >= 21 ? "ambience.room" : index == 4 || index >= 18 ? "ambience.rain" : "ambience.cooling-tunnel";
                case "epilogue.ashes":
                    if (index < 2 || index >= 20) return "ambience.room";
                    if (index < 5) return "ambience.rain";
                    return index >= 7 && index <= 11 ? "ambience.fire" : "ambience.cooling-tunnel";
                default: return "ambience.room";
            }
        }

        public static string Aftermath(string outcome) => outcome == "sheltered" ? "music.aftermath-sheltered" :
            outcome == "fox" || outcome == "missing" ? "music.aftermath-fox" : outcome == "ashes" ? "music.aftermath-ashes" : "music.aftermath";

        public static string AcceptedCommandCue(Day1Command command, bool accepted)
        {
            if (!accepted || command == null) return null;
            if (command.Type == Day1CommandType.PrepareTea)
            {
                switch (command.TeaAction)
                {
                    case "base": case "addon": return "sfx.tea-leaf";
                    case "pour": return "sfx.pour-water";
                    case "lid": return "sfx.lid";
                    case "stop": return "sfx.pour-out";
                    case "serve": return "sfx.cup-set";
                    case "reset": return "sfx.confirm";
                    // Slider movement and every animation tick intentionally remain silent.
                    default: return null;
                }
            }
            switch (command.Type)
            {
                case Day1CommandType.Observe: return "sfx.paper";
                case Day1CommandType.Brew: return "sfx.cup-set";
                case Day1CommandType.ChooseConversation: case Day1CommandType.ChoosePostTea:
                case Day1CommandType.ChooseNarrative: case Day1CommandType.ChooseEnding: return "sfx.confirm";
                case Day1CommandType.OpenBackroom: return "sfx.door-open";
                case Day1CommandType.EndNight: case Day1CommandType.SaveJournal: return "sfx.paper";
                default: return null;
            }
        }
    }
}
