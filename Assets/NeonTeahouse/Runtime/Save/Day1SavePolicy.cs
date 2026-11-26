using NeonTeahouse.Flow;

namespace NeonTeahouse.Save
{
    /// <summary>
    /// Decides which transitions count as a milestone the Day 1 prototype writes to
    /// disk. Matches the web prototype, which saves when a beat of the day is
    /// completed (main_extended.js:431, 560, 587, 640, 647, 725, 740, 923, 960, 979,
    /// 1103) but never while a dialogue sequence is still being clicked through.
    ///
    /// From Stage 4 batch 3 the other half of the web's rule lives here too: each of
    /// those calls goes through saveGame(), which returns before writing anything
    /// while state.settings.autosave is off (:163-166) - unless the caller forced it,
    /// which is what the two settings toggles do (:1249-1250).
    /// </summary>
    public static class Day1SavePolicy
    {
        /// <summary>
        /// A write is due when the phase moved on or a one-shot fact of the day
        /// flipped. Line indices are excluded on purpose: advancing one line inside
        /// a sequence is not progress the web persists, so restoring after a quit
        /// resumes at the start of the current beat rather than mid-dialogue.
        /// </summary>
        public static bool ShouldPersist(Day1Snapshot before, Day1Snapshot after)
        {
            if (before == null || after == null)
            {
                return false;
            }

            if (before.Phase != after.Phase || before.nightClosure != after.nightClosure)
            {
                return true;
            }
            // Persist irreversible physical steps, but do not write a file for every animation frame.
            if (before.teaPreparation?.stage != after.teaPreparation?.stage) return true;

            // Choices/scene boundaries persist immediately; longer scenes use five-paragraph checkpoints.
            // Manual saves still write the exact cursor through the existing forced path.
            if (after.Phase == Day1Phase.Narrative)
                return before.narrativeCursor?.sequenceId != after.narrativeCursor?.sequenceId ||
                    before.narrativeChoices.Count != after.narrativeChoices.Count ||
                    before.readNarrativeNodes.Count / 5 != after.readNarrativeNodes.Count / 5;

            return before.Observed != after.Observed ||
                   before.ConversationResolved != after.ConversationResolved ||
                   before.Brewed != after.Brewed ||
                   before.JournalSaved != after.JournalSaved;
        }

        /// <summary>
        /// The milestone rule with the player's switch applied on top. A settings block
        /// that does not exist yet counts as on, so the boot write of a fresh session
        /// and every earlier caller keep working unchanged.
        /// </summary>
        public static bool ShouldPersist(
            Day1Snapshot before,
            Day1Snapshot after,
            Day1Settings settings,
            bool forced = false)
        {
            if (forced)
            {
                return true;
            }

            return ShouldPersist(before, after) && ShouldAutoPersist(settings);
        }

        /// <summary>
        /// Whether a write the player did not ask for out of band may happen at all.
        /// </summary>
        public static bool ShouldAutoPersist(Day1Settings settings)
        {
            return settings == null || settings.AutoSave;
        }
    }
}
