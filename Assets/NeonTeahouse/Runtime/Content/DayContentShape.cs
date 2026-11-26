using System;

namespace NeonTeahouse.Content
{
    /// <summary>
    /// Production rows are selected explicitly with ForDay. They pin the shipped customer,
    /// choices, dialogue counts, grading counts and required target attributes to story.js.
    /// Later nights declare zero prologue lines; Undeclared still rejects empty required arrays.
    /// ForAssetName retains its legacy unpinned-row behavior for cue and synthetic-content callers.
    /// </summary>
    public sealed class DayContentShape
    {
        public int Day { get; private set; }

        public string CustomerId { get; private set; }

        public string[] ChoiceIds { get; private set; }

        public int? PrologueCount { get; private set; }

        public int? IntroLineCount { get; private set; }

        public int? DepartureLineCount { get; private set; }

        public int? PreviewLineCount { get; private set; }

        public int? ChoiceCount { get; private set; }
        public int? CRuleCount { get; private set; }
        public int? BRuleCount { get; private set; }
        public string[] TargetAttributeIds { get; private set; }

        // Explicit production rows; Undeclared remains strict about arbitrary empty arrays.
        public static DayContentShape ForDay(int day)
        {
            if (day == 1) return Day1;
            if (day < 2 || day > 4) throw new ArgumentOutOfRangeException(nameof(day));
            return new DayContentShape
            {
                Day = day,
                CustomerId = day == 2 ? "eri" : day == 3 ? "tomori" : "sakiko",
                ChoiceIds = day == 2 ? new[] { "keep_without_signing", "wait_under_lamp" } :
                    day == 3 ? new[] { "separate_fact_inference", "ask_for_consent" } :
                    new[] { "triangulate_evidence", "harm_before_control" },
                PrologueCount = 0,
                IntroLineCount = 5,
                DepartureLineCount = 2,
                PreviewLineCount = 3,
                ChoiceCount = 2,
                CRuleCount = day == 2 ? 2 : 3,
                BRuleCount = day == 4 ? 3 : 2,
                TargetAttributeIds = day == 2 ? new[] { "warm", "comfort", "sweet", "bitter" } :
                    day == 3 ? new[] { "memory", "bitter", "calm", "sweet" } :
                    new[] { "balance", "warm", "memory", "bitter" }
            };
        }

        public static DayContentShape Day1
        {
            get
            {
                return new DayContentShape
                {
                    Day = 1,
                    CustomerId = "suyo",
                    ChoiceIds = new[] { "preserve_variants", "ask_witnesses" },
                    PrologueCount = 4,
                    IntroLineCount = 5,
                    DepartureLineCount = 2,
                    PreviewLineCount = 3,
                    ChoiceCount = 2,
                    CRuleCount = 4,
                    BRuleCount = 2,
                    TargetAttributeIds = new[] { "warm", "calm", "memory", "bitter" }
                };
            }
        }

        public static DayContentShape Undeclared(int day)
        {
            if (day <= 0)
            {
                throw new ArgumentException(
                    "A day shape needs a positive day.",
                    nameof(day));
            }

            return new DayContentShape { Day = day };
        }

        /// <summary>
        /// The wiring rule spec 3.1 asks for ("日号必须与文件名一致"): a content asset named dayN.json
        /// is read as day N. The other half of that check - a file that claims to be Day 3 from
        /// inside itself - cannot be made yet, because day1.json carries no id key (the four-key
        /// debt registered in spec 3.7). A name that is not a day file yields a Day 0 row.
        /// Day1ContentLoader does not consult Day. Day1CueTable.Load compares ForAssetName's Day
        /// with the table's declared day and rejects disagreement, including a Day 0 result.
        /// For non-Day-1 names ForAssetName calls Undeclared. Two inherited boundaries remain:
        /// a name that parses to day 0 ("day0", "day00") reaches Undeclared and throws
        /// ArgumentException instead of yielding 0, and the test is a prefix test, so
        /// "day1backup" reads as the pinned Day 1 row.
        /// </summary>
        public static DayContentShape ForAssetName(string assetName)
        {
            if (string.IsNullOrEmpty(assetName) ||
                !assetName.StartsWith("day", StringComparison.OrdinalIgnoreCase) ||
                assetName.Length < 4 ||
                !char.IsDigit(assetName[3]))
            {
                return new DayContentShape { Day = 0 };
            }

            var day = 0;
            for (var index = 3;
                 index < assetName.Length && char.IsDigit(assetName[index]);
                 index++)
            {
                day = (day * 10) + (assetName[index] - '0');
            }

            return day == 1 ? Day1 : Undeclared(day);
        }
    }
}
