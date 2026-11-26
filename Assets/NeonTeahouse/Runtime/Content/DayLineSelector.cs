using System.Collections.Generic;

namespace NeonTeahouse.Content
{
    public readonly struct DialogueLineSource
    {
        public DialogueLine Line { get; }
        public int SourceIndex { get; }

        internal DialogueLineSource(DialogueLine line, int sourceIndex)
        {
            Line = line;
            SourceIndex = sourceIndex;
        }
    }

    public readonly struct DepartureLineSource
    {
        public DialogueLine Line { get; }
        public int VariantIndex { get; }
        public int LineIndex { get; }

        internal DepartureLineSource(DialogueLine line, int variantIndex, int lineIndex)
        {
            Line = line;
            VariantIndex = variantIndex;
            LineIndex = lineIndex;
        }
    }

    public static class DayLineSelector
    {
        public static IReadOnlyList<DialogueLine> Select(
            IReadOnlyList<ConditionalDialogueLine> rows,
            ChoiceFlagState flags)
        {
            var selected = SelectWithSource(rows, flags);
            var lines = new List<DialogueLine>(selected.Count);
            for (var index = 0; index < selected.Count; index++)
            {
                lines.Add(selected[index].Line);
            }

            return lines;
        }

        public static IReadOnlyList<DialogueLineSource> SelectWithSource(
            IReadOnlyList<ConditionalDialogueLine> rows,
            ChoiceFlagState flags)
        {
            var kept = new List<DialogueLineSource>();
            if (rows == null)
            {
                return kept;
            }

            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                if (row == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(row.whenFlag) ||
                    (flags != null && flags.Matches(row.whenFlag, row.whenEquals)))
                {
                    kept.Add(new DialogueLineSource(new DialogueLine
                    {
                        speaker = row.speaker,
                        text = row.text
                    }, index));
                }
            }

            return kept;
        }

        /// <summary>
        /// departureVariants are selected at variant level and then flattened, because that is how
        /// the web writes it (main_extended.js:685-689): a variant owns several lines and the web's
        /// matchingEntries(content.departureVariants).flatMap((variant) => variant.lines || [])
        /// (:687) drops whole variants, never single lines inside one.
        /// </summary>
        public static IReadOnlyList<DialogueLine> FlattenVariants(
            IReadOnlyList<DepartureVariant> variants,
            ChoiceFlagState flags)
        {
            var selected = FlattenVariantsWithSource(variants, flags);
            var lines = new List<DialogueLine>(selected.Count);
            for (var index = 0; index < selected.Count; index++)
            {
                lines.Add(selected[index].Line);
            }

            return lines;
        }

        public static IReadOnlyList<DepartureLineSource> FlattenVariantsWithSource(
            IReadOnlyList<DepartureVariant> variants,
            ChoiceFlagState flags)
        {
            var kept = new List<DepartureLineSource>();
            if (variants == null)
            {
                return kept;
            }

            for (var variantIndex = 0; variantIndex < variants.Count; variantIndex++)
            {
                var variant = variants[variantIndex];
                if (variant == null || variant.lines == null)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(variant.whenFlag) &&
                    (flags == null || !flags.Matches(variant.whenFlag, variant.whenEquals)))
                {
                    continue;
                }

                for (var lineIndex = 0; lineIndex < variant.lines.Length; lineIndex++)
                {
                    var line = variant.lines[lineIndex];
                    if (line != null)
                    {
                        kept.Add(new DepartureLineSource(line, variantIndex, lineIndex));
                    }
                }
            }

            return kept;
        }
    }
}
