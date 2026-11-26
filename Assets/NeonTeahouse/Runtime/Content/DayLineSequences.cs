using System.Collections.Generic;

namespace NeonTeahouse.Content
{
    public readonly struct DayLineCue
    {
        public DialogueLine Line { get; }
        public string LineKey { get; }

        internal DayLineCue(DialogueLine line, string lineKey)
        {
            Line = line;
            LineKey = lineKey;
        }
    }

    public static class DayLineSequences
    {
        public static IReadOnlyList<DialogueLine> Opening(
            Day1Content content,
            ChoiceFlagState flags,
            int day)
        {
            var lines = new List<DialogueLine>();
            if (content == null)
            {
                return lines;
            }

            // day <= 1 and not day == 1: a save written before the day field existed restores as
            // zero, and the first night is the only thing zero can honestly mean.
            if (day <= 1)
            {
                AddAll(lines, content.prologue);
            }

            AddAll(lines, DayLineSelector.Select(content.supportingBeatLines, flags));
            AddAll(lines, content.introLines);
            return lines;
        }

        public static IReadOnlyList<DialogueLine> Departure(
            Day1Content content,
            ChoiceFlagState flags)
        {
            var lines = new List<DialogueLine>();
            if (content == null)
            {
                return lines;
            }

            AddAll(lines, DayLineSelector.FlattenVariants(content.departureVariants, flags));
            AddAll(lines, content.departureLines);
            return lines;
        }

        public static IReadOnlyList<DialogueLine> PostConversation(
            Day1Content content,
            ChoiceFlagState flags)
        {
            return content == null
                ? DayLineSelector.Select(null, flags)
                : DayLineSelector.Select(content.postConversationLines, flags);
        }

        /// <summary>
        /// Unconditional by construction: story.js:678-681 writes these rows without a when block
        /// and main_extended.js:682 spreads them in without matchingEntries, so the flag container
        /// is taken only to keep the four entry points shaped alike.
        /// </summary>
        public static IReadOnlyList<DialogueLine> IdentityReveal(
            Day1Content content,
            ChoiceFlagState flags)
        {
            var lines = new List<DialogueLine>();
            AddAll(lines, content == null ? null : content.identityRevealLines);
            return lines;
        }

        public static IReadOnlyList<DialogueLine> IdentityReveal(
            Day1Content content,
            ChoiceFlagState flags,
            string choiceId)
        {
            var lines = new List<DialogueLine>();
            var choices = content?.conversation?.postTeaChoices;
            if (choices != null)
            {
                foreach (var choice in choices)
                {
                    if (choice != null && choice.id == choiceId)
                    {
                        lines.Add(new DialogueLine { speaker = "回应", text = choice.response });
                        break;
                    }
                }
            }
            AddAll(lines, IdentityReveal(content, flags));
            return lines;
        }

        public static IReadOnlyList<DayLineCue> OpeningWithCueKeys(
            Day1Content content,
            ChoiceFlagState flags,
            int day)
        {
            var lines = new List<DayLineCue>();
            if (content == null)
            {
                return lines;
            }

            if (day <= 1)
            {
                AddKeyedLines(lines, content.prologue, null);
            }

            var prefix = (day <= 1 ? 1 : day) + ".";
            AddConditionalLines(lines, content.supportingBeatLines, flags, prefix + "supportingBeat.");
            AddKeyedLines(lines, content.introLines, prefix + "intro.");
            return lines;
        }

        public static IReadOnlyList<DayLineCue> DepartureWithCueKeys(
            Day1Content content,
            ChoiceFlagState flags,
            int day)
        {
            var lines = new List<DayLineCue>();
            if (content == null)
            {
                return lines;
            }

            var prefix = (day <= 1 ? 1 : day) + ".";
            foreach (var row in DayLineSelector.FlattenVariantsWithSource(content.departureVariants, flags))
            {
                lines.Add(new DayLineCue(row.Line,
                    prefix + "departureVariant." + row.VariantIndex + "." + row.LineIndex));
            }
            AddKeyedLines(lines, content.departureLines, prefix + "departure.");
            return lines;
        }

        public static IReadOnlyList<DayLineCue> PostConversationWithCueKeys(
            Day1Content content,
            ChoiceFlagState flags,
            int day)
        {
            var lines = new List<DayLineCue>();
            AddConditionalLines(lines, content?.postConversationLines, flags,
                (day <= 1 ? 1 : day) + ".postConversation.");
            return lines;
        }

        public static IReadOnlyList<DayLineCue> IdentityRevealWithCueKeys(
            Day1Content content,
            ChoiceFlagState flags,
            string choiceId,
            int day)
        {
            var lines = new List<DayLineCue>();
            var choices = content?.conversation?.postTeaChoices;
            if (choices != null)
            {
                foreach (var choice in choices)
                {
                    if (choice != null && choice.id == choiceId)
                    {
                        lines.Add(new DayLineCue(
                            new DialogueLine { speaker = "回应", text = choice.response }, null));
                        break;
                    }
                }
            }
            AddKeyedLines(lines, content?.identityRevealLines,
                (day <= 1 ? 1 : day) + ".identityReveal.");
            return lines;
        }

        private static void AddConditionalLines(
            List<DayLineCue> target,
            IReadOnlyList<ConditionalDialogueLine> source,
            ChoiceFlagState flags,
            string prefix)
        {
            foreach (var row in DayLineSelector.SelectWithSource(source, flags))
            {
                target.Add(new DayLineCue(row.Line, prefix + row.SourceIndex));
            }
        }

        private static void AddKeyedLines(
            List<DayLineCue> target,
            IReadOnlyList<DialogueLine> source,
            string prefix)
        {
            if (source == null)
            {
                return;
            }

            for (var index = 0; index < source.Count; index++)
            {
                if (source[index] != null)
                {
                    target.Add(new DayLineCue(source[index], prefix == null ? null : prefix + index));
                }
            }
        }

        public static int OpeningCount(Day1Content content, ChoiceFlagState flags, int day)
        {
            return Opening(content, flags, day).Count;
        }

        public static int DepartureCount(Day1Content content, ChoiceFlagState flags)
        {
            return Departure(content, flags).Count;
        }

        public static int PostConversationCount(Day1Content content, ChoiceFlagState flags)
        {
            return PostConversation(content, flags).Count;
        }

        public static int IdentityRevealCount(Day1Content content)
        {
            return IdentityReveal(content, null).Count;
        }

        private static void AddAll(
            List<DialogueLine> target,
            IReadOnlyList<DialogueLine> source)
        {
            if (source == null)
            {
                return;
            }

            for (var index = 0; index < source.Count; index++)
            {
                var line = source[index];
                if (line != null)
                {
                    target.Add(line);
                }
            }
        }
    }
}
