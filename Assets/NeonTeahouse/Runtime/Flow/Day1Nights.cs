namespace NeonTeahouse.Flow
{
    /// <summary>
    /// The one reading of "which night is it", shared by the two surfaces that print a night number
    /// (Day1Cabinet's 今日搭配 marker and Day1StoryRecap's row header) and by the flow.
    ///
    /// Both of those used Day1Flow.DayNumber, a constant, and a constant cannot answer for a save
    /// that is on its second night - which is the whole of spec 3.1's second layer. The helper
    /// keeps the pre-multi-day reading honest: a snapshot that never carried a day says one, the
    /// same default the web's normalizeLoadedState gives an unparsable state.day
    /// (main_extended.js:268, `clamp(Number(state.day) || 1, 1, 4)`).
    ///
    /// It clamps low and not high on purpose. Five would be a bug in CommitDayAndAdvance, and a
    /// silent clamp to four would hide it as a playable fifth loop of the fourth night.
    /// </summary>
    public static class Day1Nights
    {
        public const int FirstNight = 1;
        public const int LastNight = 4;

        public static int Of(Day1Snapshot snapshot)
        {
            if (snapshot == null || snapshot.day < FirstNight)
            {
                return FirstNight;
            }

            return snapshot.day;
        }

        public static bool IsFirstNight(Day1Snapshot snapshot)
        {
            return Of(snapshot) == FirstNight;
        }

        public static bool IsLastNight(Day1Snapshot snapshot)
        {
            return Of(snapshot) >= LastNight;
        }
    }
}
