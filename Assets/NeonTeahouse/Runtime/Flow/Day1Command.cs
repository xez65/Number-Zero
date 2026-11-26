using NeonTeahouse.Tea;

namespace NeonTeahouse.Flow
{
    public enum Day1CommandType
    {
        AdvanceOpening,
        Observe,
        ReturnToReady,
        OpenConversation,
        AdvanceConversation,
        ChooseConversation,
        OpenBrewing,
        Brew,
        ContinueFeedback,
        AdvanceDeparture,
        OpenBackroom,
        SaveJournal,
        UpdateSettings,

        /// <summary>
        /// The gate row's door: commit the night that has just been written up and move to the
        /// next one. Task 10 gave it the handler at Day1Flow.cs:497 and the <c>Day1Command</c>
        /// factory below, reached through the Dispatch case at Day1Flow.cs:148-149; until then the
        /// flow's default branch rejected it with its 未知命令。 message. The value landed here
        /// first so that task 10 only had to add a behaviour to an enumeration that was already
        /// closed: outside those two files the only other mention in Runtime is a comment,
        /// Day1Nights.cs:13.
        /// </summary>
        CommitDayAndAdvance,
        ChoosePostTea,
        AdvanceIdentityReveal,
        AdvanceNarrative,
        ChooseNarrative,
        BeginFinale,
        ChooseEnding,
        PrepareTea,
        EndNight
    }

    public sealed class Day1Command
    {
        private Day1Command(
            Day1CommandType type,
            string choiceId = null,
            string journalText = null,
            TeaSelection? teaSelection = null,
            Day1Settings settings = null,
            string teaAction = null,
            float teaValue = 0)
        {
            Type = type;
            ChoiceId = choiceId;
            JournalText = journalText;
            TeaSelection = teaSelection;
            Settings = settings;
            TeaAction = teaAction;
            TeaValue = teaValue;
        }

        public Day1CommandType Type { get; }

        public string ChoiceId { get; }

        public string JournalText { get; }

        public TeaSelection? TeaSelection { get; }
        public string TeaAction { get; }
        public float TeaValue { get; }
        public static Day1Command PrepareTea(string action, string ingredientId = null, float value = 0) =>
            new Day1Command(Day1CommandType.PrepareTea, choiceId: ingredientId, teaAction: action, teaValue: value);

        /// <summary>
        /// The block an <see cref="Day1CommandType.UpdateSettings"/> carries. It is a
        /// value object the command made, never a snapshot's own instance, so the flow
        /// stays the only owner of the stored settings.
        /// </summary>
        public Day1Settings Settings { get; }

        public static Day1Command AdvanceOpening()
        {
            return new Day1Command(Day1CommandType.AdvanceOpening);
        }

        public static Day1Command AdvanceNarrative() => new Day1Command(Day1CommandType.AdvanceNarrative);
        public static Day1Command ChooseNarrative(string id) => new Day1Command(Day1CommandType.ChooseNarrative, choiceId: id);
        public static Day1Command BeginFinale() => new Day1Command(Day1CommandType.BeginFinale);
        public static Day1Command ChooseEnding(string id) => new Day1Command(Day1CommandType.ChooseEnding, choiceId: id);

        public static Day1Command Observe()
        {
            return new Day1Command(Day1CommandType.Observe);
        }

        public static Day1Command ReturnToReady()
        {
            return new Day1Command(Day1CommandType.ReturnToReady);
        }

        public static Day1Command OpenConversation()
        {
            return new Day1Command(Day1CommandType.OpenConversation);
        }

        public static Day1Command AdvanceConversation()
        {
            return new Day1Command(Day1CommandType.AdvanceConversation);
        }

        public static Day1Command Choose(string choiceId)
        {
            return new Day1Command(Day1CommandType.ChooseConversation, choiceId: choiceId);
        }

        public static Day1Command OpenBrewing()
        {
            return new Day1Command(Day1CommandType.OpenBrewing);
        }

        public static Day1Command Brew(TeaSelection selection)
        {
            return new Day1Command(Day1CommandType.Brew, teaSelection: selection);
        }

        public static Day1Command ContinueFeedback()
        {
            return new Day1Command(Day1CommandType.ContinueFeedback);
        }

        public static Day1Command ChoosePostTea(string choiceId)
        {
            return new Day1Command(Day1CommandType.ChoosePostTea, choiceId: choiceId);
        }

        public static Day1Command AdvanceIdentityReveal()
        {
            return new Day1Command(Day1CommandType.AdvanceIdentityReveal);
        }

        public static Day1Command AdvanceDeparture()
        {
            return new Day1Command(Day1CommandType.AdvanceDeparture);
        }

        public static Day1Command OpenBackroom()
        {
            return new Day1Command(Day1CommandType.OpenBackroom);
        }

        public static Day1Command EndNight(string journalText = null) =>
            new Day1Command(Day1CommandType.EndNight, journalText: journalText);

        public static Day1Command SaveJournal(string journalText)
        {
            return new Day1Command(
                Day1CommandType.SaveJournal,
                journalText: journalText);
        }

        /// <summary>
        /// The web has the first two switches on its settings page
        /// (main_extended.js:1249-1250); the volume is this build's own, because the
        /// demo has no audio to turn down.
        ///
        /// It carries no route, so the block it builds lands presenterMode on its default, and
        /// Day1Flow.UpdateSettings replaces the stored block with what a command brings. Nothing
        /// observes that while the settings page has no route control. A control that does pick a
        /// route belongs on the four-argument form below.
        /// </summary>
        public static Day1Command UpdateSettings(bool autosave, bool tips, float volume)
        {
            return new Day1Command(
                Day1CommandType.UpdateSettings,
                settings: new Day1Settings
                {
                    autosave = autosave,
                    tips = tips,
                    volume = volume
                });
        }

        /// <summary>
        /// The route the settings page hands along with the three switches. spec 3.8 puts the
        /// presenter switch on the D8 channel rather than in the day's state, so the mode a player
        /// picks is the mode the next boot uses - and it is not a story fact, so it never needed a
        /// save-schema bump.
        /// </summary>
        public static Day1Command UpdateSettings(
            bool autosave,
            bool tips,
            float volume,
            PresenterMode presenterMode)
        {
            return new Day1Command(
                Day1CommandType.UpdateSettings,
                settings: new Day1Settings
                {
                    autosave = autosave,
                    tips = tips,
                    volume = volume,
                    presenterMode = presenterMode
                });
        }

        /// <summary>
        /// The 经营 door's command: finish this night and open the next one (spec 3.2). The view
        /// reports the click through GateAdvanceRequested (Day1View.cs:1082, invoked at :3813), and
        /// the bootstrap will raise this once Task 21b subscribes that event. The flow is the only
        /// writer of the night counter - which is why the row can be built and hidden by content
        /// alone.
        /// </summary>
        public static Day1Command CommitDayAndAdvance()
        {
            return new Day1Command(Day1CommandType.CommitDayAndAdvance);
        }
    }
}
