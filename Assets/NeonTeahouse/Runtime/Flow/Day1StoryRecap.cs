using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    /// <summary>
    /// One night in the recap timeline, already in the form the view can lay out. The web builds the
    /// same four values inside <c>STORY_RECAP</c> (main_extended.js:36-41) and swaps two of them per
    /// row while rendering (renderStoryRecap, :369-374); the swap happens here so the view never has
    /// to know what an unlocked night means.
    /// </summary>
    public sealed class Day1StoryRow
    {
        /// <summary>The entry's day number, which is what the row's <c>DAY n</c> column prints.</summary>
        public int Day { get; set; }

        /// <summary>
        /// The night's own heading (<c>backroom.recapTitle</c>). It is deliberately not gated:
        /// :373 prints <c>${entry.title}</c> in both states, so a locked row shows its title and
        /// hides only the paragraph and the clue line.
        /// </summary>
        public string Title { get; set; }

        public string Body { get; set; }

        public string Clue { get; set; }
        public bool Transcript { get; set; }

        /// <summary>
        /// Whether this night has been lived through yet - the web's <c>completed</c> (:371), which
        /// picks the two strings above and, on the view side, the row's opacity.
        /// </summary>
        public bool Completed { get; set; }
    }

    /// <summary>
    /// The recap's data side: <see cref="Rows"/> walks the days this slice has and resolves each
    /// one's unlocked state from the grade that day left behind. Pure over content + snapshot, so
    /// the web's two fixed fallback strings and its truthiness rule can be asserted without a
    /// canvas; <c>Day1View.OpenStoryRecap</c> only ever lays out what this returns, which is the
    /// same split Stage 7 set up for the tea cabinet.
    /// </summary>
    public static class Day1StoryRecap
    {
        private static string NarrativeTranscript(IEnumerable<NarrativeNode> nodes)
        {
            var paragraphs = new List<string>();
            string previousContext = null, previousTitle = null;
            foreach (var node in nodes)
            {
                if (node.context != previousContext || node.title != previousTitle)
                {
                    paragraphs.Add(node.context + "\n" + node.title);
                    previousContext = node.context;
                    previousTitle = node.title;
                }
                paragraphs.Add(NarrativeIdentity.Speaker(node.id, node.speakerId, node.speaker) + "：" + node.text);
            }
            return string.Join("\n\n", paragraphs);
        }

        /// <summary>
        /// :372's fallback paragraph, verbatim. A paraphrase here would be the same class of error
        /// the 7.16 audit caught in the thesis, which is why it is a constant rather than a string
        /// written at the call site.
        /// </summary>
        public const string LockedBodyText = "这一晚尚未被点亮。继续营业后，新的记录会出现在这里。";

        public const string EndingBoundary = "这一夜的记录到这里。";

        public static string FourNightSummary(Day1Content currentContent, Day1Snapshot snapshot)
        {
            if (currentContent == null) throw new ArgumentNullException(nameof(currentContent));
            if (snapshot == null || snapshot.Day != 4 || snapshot.Phase != Day1Phase.SliceComplete ||
                !snapshot.NightClosed || snapshot.CompletedNights.Count != 3)
                throw new ArgumentException("Four-night summary requires three completed nights and the closed fourth night.");

            if (currentContent.narrative != null)
                return string.Join("\n", new[] { "四日的来客已经送别。" }
                    .Concat(snapshot.CompletedNights.Select(x => x.title + " · 已记录"))
                    .Concat(new[] { currentContent.title + " · 已记录", "接下来面对天亮，选择能够承担的方向。" }));

            var lines = new List<string> { "四夜回顾" };
            for (var index = 0; index < 3; index++)
            {
                var night = snapshot.CompletedNights[index];
                if (night == null || night.day != index + 1)
                    throw new ArgumentException("Completed nights must be ordered from Day 1 to Day 3.");
                lines.Add("第 " + night.day + " 夜 · " + night.title + " · 评级 " + night.grade +
                    " · 茶谱：" + night.unlockedRecipe);
            }
            lines.Add("第 4 夜 · " + currentContent.title + " · 评级 " + snapshot.Grade +
                " · 茶谱：" + currentContent.backroom?.unlockedRecipe);
            var labels = new[] { "异稿保存", "书信状态", "灯的责任判断", "灯的同意边界", "灯的行动决意", "祥子的证据判断", "祥子的关系立场" };
            for (var index = 0; index < ChoiceFlagState.Names.Count; index++)
                lines.Add(labels[index] + "：" + (snapshot.Flags?.Get(ChoiceFlagState.Names[index]) ?? "未记录"));
            lines.Add(currentContent.narrative == null ? EndingBoundary : "四日已记录。接下来面对天亮，选择能够承担的方向。");
            return string.Join("\n", lines);
        }

        public const string LockedClueText = "尚无记录";

        /// <summary>
        /// The timeline. The web maps over <c>Object.values(STORY_DAYS)</c>, which is four entries
        /// because the web is a four-day game; this build has one day of content and, under this
        /// batch's scope ruling, one row. The other three rows are a registered boundary in the same
        /// family as G7's 多日交接超范围, not four entries with three of them invented.
        /// </summary>
        public static IReadOnlyList<Day1StoryRow> Rows(
            Day1Content content,
            Day1Snapshot snapshot)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (content.narrative != null && snapshot != null)
            {
                var read = new HashSet<string>(snapshot.readNarrativeNodes);
                var rows = new List<Day1StoryRow>();
                for (var day = 1; day <= 4; day++)
                {
                    var nodes = content.narrative.sequences.Where(x => x.id.StartsWith("day" + day + ".", StringComparison.Ordinal))
                        .SelectMany(x => x.nodes).Where(x => x.kind == "line" && read.Contains(x.id)).ToArray();
                    rows.Add(new Day1StoryRow { Day = day, Title = content.narrative.days[day - 1].title, Completed = nodes.Length > 0, Transcript = true,
                        Body = nodes.Length == 0 ? LockedBodyText : NarrativeTranscript(nodes),
                        Clue = nodes.Length == 0 ? LockedClueText : "仅包含本次存档实际读过的片段。" });
                }
                if (!string.IsNullOrEmpty(snapshot.endingChoice))
                {
                    var nodes = content.narrative.sequences.Where(x => x.id.StartsWith("epilogue.", StringComparison.Ordinal) || x.id.StartsWith("ending.", StringComparison.Ordinal))
                        .SelectMany(x => x.nodes).Where(x => x.kind == "line" && read.Contains(x.id)).ToArray();
                    if (nodes.Length > 0) rows.Add(new Day1StoryRow { Day = 4, Title = "尾声与结局 · 已读记录", Completed = true, Transcript = true,
                        Body = NarrativeTranscript(nodes), Clue = "回看不改变正式进度。" });
                }
                return rows;
            }

            // :371 reads `state.day > entry.day || !!state.dayGrades[String(entry.day)]`. With one
            // day in the slice both sides of the first term are 1, so that term is always false and
            // the whole rule reduces to the second term's truthiness - a grade of C unlocks, which
            // is exactly how Day1Cabinet.cs:96-103 reads the same line for the unlocked recipe.
            var completed = snapshot != null && !string.IsNullOrEmpty(snapshot.Grade);

            return new[]
            {
                new Day1StoryRow
                {
                    Day = Day1Nights.Of(snapshot),
                    Title = content.backroom?.recapTitle,
                    Body = completed ? content.backroom?.recap : LockedBodyText,
                    Clue = completed ? content.backroom?.clue : LockedClueText,
                    Completed = completed,
                }
            };
        }
    }
}
