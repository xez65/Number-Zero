using NeonTeahouse.Flow;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// Row E4's decision table: which expression the character is asked to wear for the phase the
    /// day is now in. Pure on purpose - one static function, no library and no clock - so the
    /// PlayMode suite can be about playback and this file's own test can be about the mapping
    /// (Day1ExpressionCueTests).
    ///
    /// <see cref="Day1Bootstrap"/> calls this once per accepted command and hands the result to
    /// <see cref="ICharacterPresenter.SetExpression"/>, which is the seam: a presenter that can
    /// play baked expression frames (the sequence route) shows an accent, the Cubism route swaps
    /// its expression controller's index, and the static fallback ignores it. Nothing here knows
    /// which of the three it is feeding.
    ///
    /// This is this build's own reading rather than parity with the browser demo: the web page has
    /// no expression concept to be at parity with - its character never changes face at all, and the
    /// matrix's own Web column for row E4 reads 「无表情概念」. The Unity side of that row was 缺失
    /// until this batch, which is what put a caller in front of SetExpression. The table is
    /// therefore judged against the intent written up in 论文 7.31 - composed during ordinary work,
    /// guarded while being asked, pleased when the tea lands well, warm on the way out - not against
    /// a web behaviour.
    /// </summary>
    public static class Day1ExpressionCue
    {
        /// <summary>
        /// <paramref name="grade"/> is the snapshot's grade string, which TeaEvaluator only ever
        /// fills at the feedback phase; it is read here rather than being decided upstream so the
        /// whole table stays legible in one place. Anything that is not A or B - including the
        /// empty grade a pre-pour snapshot carries - counts as the tea not landing, and keeps the
        /// concerned face on.
        /// </summary>
        public static CharacterExpression ForPhase(Day1Phase phase, string grade)
        {
            switch (phase)
            {
                case Day1Phase.Conversation:
                    return CharacterExpression.Concerned;
                case Day1Phase.Feedback:
                    return IsGoodCup(grade)
                        ? CharacterExpression.Relieved
                        : CharacterExpression.Concerned;
                case Day1Phase.Departure:
                case Day1Phase.DayComplete:
                case Day1Phase.Backroom:
                case Day1Phase.SliceComplete:
                    // The day ends warm whatever the grade said. Recorded as a deliberate choice,
                    // not an oversight: a leaving guest wearing the tense brow would read as the
                    // shop holding a grudge about a C, which is not the ending this slice has.
                    return CharacterExpression.Relieved;
                default:
                    // Intro, Ready, Observation, Brewing: the gestures do the acting, so the
                    // expression layer stays out of it.
                    return CharacterExpression.Neutral;
            }
        }

        private static bool IsGoodCup(string grade)
        {
            return string.Equals(grade, "A", System.StringComparison.Ordinal) ||
                   string.Equals(grade, "B", System.StringComparison.Ordinal);
        }
    }
}
