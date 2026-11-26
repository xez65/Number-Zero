using System;

namespace NeonTeahouse.Flow
{
    /// <summary>
    /// One night the player has finished, as the campaign save remembers it.
    ///
    /// Spec 3.1's DayState lists five members (phase／grade／journalText／recipeRecordId／
    /// observationDone). Three of them survive a night ending and are kept here - grade,
    /// journalText and recipeRecordId, the last spelled unlockedRecipe because that is what the
    /// cabinet and the recap print. day and title are not DayState members: they are what the
    /// four-night recap card needs in order to name the row it is drawing (spec 3.4).
    /// phase／observationDone are deliberately absent: they describe the night being played, and
    /// the current night keeps them in the surrounding snapshot (spec 3.1's "只有当前日存完整日内
    /// 状态"). What a finished night owes the next one is a grade, a journal, the recipe it
    /// unlocked and the title the recap card prints - the web's dayGrades and journals keyed by day
    /// (main_extended.js:276-277) plus the day's own title.
    ///
    /// The flag contributions do not appear here either, because they are one shared container for
    /// the whole campaign (Day1Snapshot.flags), not a per-night record: the web writes
    /// state.choiceFlags once per choice and reads it from any later day.
    /// </summary>
    [Serializable]
    public sealed class Day1CompletedNight
    {
        public int day;
        public string title;
        public string grade;
        public string journalText;
        public string unlockedRecipe;
        public Day1RecipeRecord recipe;
        public string nightSummary;
        public string RecordText => string.IsNullOrWhiteSpace(journalText) ? nightSummary ?? string.Empty : journalText;

        public int Day => day;

        public string Title => title;

        public string Grade => grade;

        public string JournalText => journalText;

        public string UnlockedRecipe => unlockedRecipe;

        internal Day1CompletedNight Clone()
        {
            return new Day1CompletedNight
            {
                day = day,
                title = title,
                grade = grade,
                journalText = journalText,
                unlockedRecipe = unlockedRecipe,
                recipe = recipe?.Clone(),
                nightSummary = nightSummary
            };
        }
    }
}
