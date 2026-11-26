using System;
using System.Collections.Generic;

namespace NeonTeahouse.Tea
{
    /// <summary>
    /// The one place the accumulated attributes become the text a player reads.
    ///
    /// Stage 7 is what forced this module to exist. Until the 茶柜 card, the accumulated numbers
    /// were only ever compared against thresholds (<c>TeaEvaluator.cs</c>), so nothing had to turn
    /// <c>comfort = 3.5</c> into <c>安慰 +4</c>. The moment that becomes a product surface, three
    /// rules from the browser have an owner, and all three were measured over the whole reachable
    /// space rather than reasoned about (see
    /// tmp/day1-stage7-tea-cabinet-20260922/web-effects-truth-fullspace-stage7.txt):
    ///
    ///   - the chips walk <see cref="TeaAttributes.KeyOrder"/>, i.e. the JSON member order of the
    ///     four sources as <c>calculateTea</c> accumulated them (main_extended.js:856-857), not the
    ///     order the nine fields are declared in. Walking the declaration reorders 20,308 of the
    ///     20,496 combinations.
    ///   - the rounding is JavaScript's <c>Math.round</c>, which rounds half up;
    ///     <see cref="Math.Round(double)"/> defaults to half-to-even and would move 1,124 readings.
    ///   - the filter is on the rounded value, and the cut is the first six survivors by position
    ///     (<c>main_extended.js:991</c>), so an attribute that accumulates 0.1333 is never shown and
    ///     a twelfth that would rank third is dropped for being twelfth.
    /// </summary>
    public static class TeaEffects
    {
        /// <summary>
        /// <c>.slice(0, 6)</c> in the record builder (main_extended.js:991).
        /// </summary>
        public const int MaximumChipCount = 6;

        /// <summary>
        /// The browser's label table (main_extended.js:983), in its own member order. An id the
        /// table does not carry is written as itself, which is what
        /// <c>labels[key] || key</c> does, and the tea catalog's validation makes that path
        /// unreachable for content.
        /// </summary>
        public static string LabelFor(string attributeId)
        {
            switch (attributeId)
            {
                case "warm":
                    return "温暖";
                case "comfort":
                    return "安慰";
                case "calm":
                    return "冷静";
                case "balance":
                    return "平衡";
                case "memory":
                    return "记忆";
                case "focus":
                    return "专注";
                case "energy":
                    return "能量";
                case "sweet":
                    return "甜味";
                case "bitter":
                    return "苦味";
                default:
                    return attributeId ?? string.Empty;
            }
        }

        /// <summary>
        /// JavaScript's <c>Math.round</c>: half up, so -0.5 becomes 0 and 2.5 becomes 3. Written out
        /// rather than reached for <see cref="Math.Round(double)"/>, whose default midpoint rule is
        /// half-to-even and would disagree with the browser on a quarter of the half-valued
        /// readings in the space - and 2,312 of those readings exist here.
        /// </summary>
        public static int Round(double value)
        {
            return (int)Math.Floor(value + 0.5d);
        }

        /// <summary>
        /// The chip row: every attribute the accumulation actually carries, in the order it carries
        /// it, with the rounded reading dropped when it rounds to nothing and the row cut at
        /// <see cref="MaximumChipCount"/>.
        /// </summary>
        public static IReadOnlyList<TeaEffectChip> Read(TeaAttributes attributes)
        {
            if (attributes == null)
            {
                throw new ArgumentNullException(nameof(attributes));
            }

            var chips = new List<TeaEffectChip>();
            for (var index = 0;
                index < attributes.KeyOrder.Count && chips.Count < MaximumChipCount;
                index++)
            {
                var attributeId = attributes.KeyOrder[index];
                var rawValue = attributes.Get(attributeId);
                var roundedValue = Round(rawValue);
                if (roundedValue == 0)
                {
                    continue;
                }

                chips.Add(new TeaEffectChip(attributeId, rawValue, roundedValue));
            }

            return chips;
        }

        /// <summary>
        /// The same row as the strings the card writes into its <c>&lt;span&gt;</c>s, which is also
        /// exactly what <c>createRecipeRecord</c> stores on the record
        /// (main_extended.js:991) - the chip texts are saved, not recomputed on the next visit.
        /// </summary>
        public static IEnumerable<string> Describe(TeaAttributes attributes)
        {
            var chips = Read(attributes);
            var texts = new List<string>(chips.Count);
            for (var index = 0; index < chips.Count; index++)
            {
                texts.Add(chips[index].Text);
            }

            return texts;
        }
    }

    /// <summary>
    /// One effect chip. The unrounded reading travels with the displayed one so a later change of
    /// display rule can be measured against the data instead of re-derived from it, and so
    /// <c>Read</c>'s three decisions (kept, hidden, cut) are all auditable from one object.
    /// </summary>
    public sealed class TeaEffectChip
    {
        internal TeaEffectChip(string attributeId, double rawValue, int roundedValue)
        {
            AttributeId = attributeId;
            RawValue = rawValue;
            RoundedValue = roundedValue;
            Label = TeaEffects.LabelFor(attributeId);
            // main_extended.js:991 - the plus is added by hand and only for a positive reading;
            // a negative one already carries its own minus, which is why there is no space rule.
            Text = Label + (roundedValue > 0 ? " +" : " ") + roundedValue;
        }

        public string AttributeId { get; }

        public double RawValue { get; }

        public int RoundedValue { get; }

        public string Label { get; }

        public string Text { get; }
    }
}
