using System;
using System.Collections.Generic;
using System.Globalization;

namespace NeonTeahouse.UI
{
    public readonly struct DialogueRevealState
    {
        public readonly long Generation;
        public readonly string LineId, SpeakerId;
        public readonly int VisibleGraphemeCount, TotalGraphemeCount, VisibleUtf16Length;
        public readonly double NextGraphemeProgress, NormalizedProgress;
        public readonly bool IsComplete, IsPaused, WasCancelled, MouthOpen;
        public bool IsRevealing => !IsComplete && !IsPaused && !WasCancelled;

        internal DialogueRevealState(long generation, string lineId, string speakerId, int visible,
            int total, int utf16Length, double fraction, double normalized,
            bool complete, bool paused, bool cancelled, bool mouthOpen)
        {
            Generation = generation; LineId = lineId; SpeakerId = speakerId;
            VisibleGraphemeCount = visible; TotalGraphemeCount = total; VisibleUtf16Length = utf16Length;
            NextGraphemeProgress = fraction; NormalizedProgress = normalized;
            IsComplete = complete; IsPaused = paused; WasCancelled = cancelled; MouthOpen = mouthOpen;
        }
    }

    /// <summary>
    /// The one clock for text reveal and its mouth pose. No Unity Time, coroutine, or
    /// independent mouth timer. Call Advance OR supply external visible/normalized progress.
    /// Every event is synchronous, including the final closed-mouth frame.
    /// </summary>
    public sealed class DialogueRevealSession
    {
        public event Action<DialogueRevealState> Changed;
        public string Text { get; private set; } = "";
        public long Generation { get; private set; }
        public double GraphemesPerSecond { get; private set; } = 22;
        private string lineId = "", speakerId = "";
        private int[] ends = Array.Empty<int>();
        private bool[] voiced = Array.Empty<bool>();
        private int[] spokenPrefix = new int[1];
        private double[] prefix = new double[1];
        private double elapsedWeight, fraction;
        private int visible, lastSpokenIndex = -1;
        private bool paused, cancelled, canSpeak;

        public DialogueRevealState State
        {
            get
            {
                var complete = visible == ends.Length;
                var open = false;
                if (canSpeak && !cancelled && !paused && !complete && voiced[visible])
                {
                    var phase = ((spokenPrefix[visible] + fraction) / 3d) % 1d;
                    // The final spoken glyph closes exactly at its reveal boundary.
                    open = visible == lastSpokenIndex ? fraction > 0 : phase >= .12 && phase < .76;
                }
                return new DialogueRevealState(Generation, lineId, speakerId, visible, ends.Length,
                    visible == 0 ? 0 : ends[visible - 1], fraction,
                    prefix[ends.Length] <= 0 ? 1 : Math.Min(1, elapsedWeight / prefix[ends.Length]),
                    complete, paused, cancelled, open);
            }
        }

        public long Begin(string line, string speaker, string text, double graphemesPerSecond = 22, bool animateMouth = true)
        {
            if (!Finite(graphemesPerSecond) || graphemesPerSecond <= 0)
                throw new ArgumentOutOfRangeException(nameof(graphemesPerSecond));
            Generation++;
            lineId = line ?? "";
            speakerId = speaker ?? "";
            Text = text ?? "";
            GraphemesPerSecond = graphemesPerSecond;
            canSpeak = animateMouth && !string.IsNullOrEmpty(speakerId);
            ends = DialogueTextElements.EndOffsets(Text);
            prefix = new double[ends.Length + 1];
            voiced = new bool[ends.Length];
            spokenPrefix = new int[ends.Length + 1];
            lastSpokenIndex = -1;
            for (var i = 0; i < ends.Length; i++)
            {
                var start = i == 0 ? 0 : ends[i - 1];
                voiced[i] = IsSpoken(Text, start);
                if (voiced[i]) lastSpokenIndex = i;
                spokenPrefix[i + 1] = spokenPrefix[i] + (voiced[i] ? 1 : 0);
                prefix[i + 1] = prefix[i] + RevealWeight(Text, start);
            }
            paused = cancelled = false;
            elapsedWeight = 0;
            Recompute();
            Publish();
            return Generation;
        }

        public void Advance(double seconds)
        {
            if (!Finite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (paused || cancelled || visible == ends.Length || seconds == 0) return;
            elapsedWeight = Math.Min(prefix[ends.Length], elapsedWeight + seconds * GraphemesPerSecond);
            Recompute();
            Publish();
        }

        public bool SetVisibleProgress(int visibleGraphemeCount, double nextGraphemeFraction = 0, long? expectedGeneration = null)
        {
            if (expectedGeneration.HasValue && expectedGeneration.Value != Generation) return false;
            if (visibleGraphemeCount < 0 || visibleGraphemeCount > ends.Length)
                throw new ArgumentOutOfRangeException(nameof(visibleGraphemeCount));
            if (!Finite(nextGraphemeFraction) || nextGraphemeFraction < 0 || nextGraphemeFraction > 1)
                throw new ArgumentOutOfRangeException(nameof(nextGraphemeFraction));
            var weight = prefix[visibleGraphemeCount];
            if (visibleGraphemeCount < ends.Length)
                weight += nextGraphemeFraction * (prefix[visibleGraphemeCount + 1] - prefix[visibleGraphemeCount]);
            return ApplyWeight(weight);
        }

        public bool SetNormalizedProgress(double normalized, long? expectedGeneration = null)
        {
            if (expectedGeneration.HasValue && expectedGeneration.Value != Generation) return false;
            if (!Finite(normalized) || normalized < 0 || normalized > 1)
                throw new ArgumentOutOfRangeException(nameof(normalized));
            return ApplyWeight(normalized * prefix[ends.Length]);
        }

        private bool ApplyWeight(double weight)
        {
            // Never let an old same-line callback rewind completed text and reopen its mouth.
            if (cancelled || paused || weight + 1e-9 < elapsedWeight) return false;
            elapsedWeight = Math.Min(prefix[ends.Length], Math.Max(elapsedWeight, weight));
            Recompute();
            Publish();
            return true;
        }

        public void Complete()
        {
            if (cancelled) return;
            elapsedWeight = prefix[ends.Length];
            Recompute();
            Publish();
        }

        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            Publish();
        }

        public void Cancel()
        {
            if (cancelled) return;
            cancelled = true;
            Publish();
        }

        private void Recompute()
        {
            var lower = 0;
            var upper = ends.Length;
            while (lower < upper)
            {
                var middle = (lower + upper + 1) / 2;
                if (prefix[middle] <= elapsedWeight + 1e-9) lower = middle;
                else upper = middle - 1;
            }
            visible = lower;
            fraction = visible == ends.Length ? 1 : Math.Max(0, Math.Min(1,
                (elapsedWeight - prefix[visible]) / (prefix[visible + 1] - prefix[visible])));
        }

        private void Publish() { Changed?.Invoke(State); }
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private static bool IsSpoken(string text, int start)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(text, start);
            return category == UnicodeCategory.UppercaseLetter || category == UnicodeCategory.LowercaseLetter ||
                category == UnicodeCategory.TitlecaseLetter || category == UnicodeCategory.ModifierLetter ||
                category == UnicodeCategory.OtherLetter || category == UnicodeCategory.DecimalDigitNumber ||
                category == UnicodeCategory.LetterNumber || category == UnicodeCategory.OtherNumber;
        }

        private static double RevealWeight(string text, int start)
        {
            var c = text[start];
            if (char.IsWhiteSpace(c) || "“”‘’\"'（）()【】[]《》〈〉「」『』".IndexOf(c) >= 0) return 0;
            if ("，、；：,;:".IndexOf(c) >= 0) return 2;
            if ("。？！.!?…".IndexOf(c) >= 0) return 3;
            return 1;
        }

    }

    /// <summary>Shared Unicode boundaries for reveal timing and layout-only line breaks.</summary>
    public static class DialogueTextElements
    {
        public static int BoundaryAtOrBefore(string text, int utf16Offset)
        {
            text = text ?? "";
            if (utf16Offset < 0 || utf16Offset > text.Length)
                throw new ArgumentOutOfRangeException(nameof(utf16Offset));
            if (utf16Offset == 0) return 0;
            var ends = EndOffsets(text);
            var index = Array.BinarySearch(ends, utf16Offset);
            if (index >= 0) return ends[index];
            var previous = ~index - 1;
            return previous >= 0 ? ends[previous] : 0;
        }

        public static int[] EndOffsets(string text)
        {
            text = text ?? "";
            var starts = StringInfo.ParseCombiningCharacters(text);
            var result = new List<int>(starts.Length);
            var regionalRun = 0;
            for (var i = 0; i < starts.Length; i++)
            {
                var start = starts[i];
                var end = i + 1 < starts.Length ? starts[i + 1] : text.Length;
                var cp = char.ConvertToUtf32(text, start);
                var previousCp = start > 0 ? char.ConvertToUtf32(text,
                    start >= 2 && char.IsLowSurrogate(text[start - 1]) ? start - 2 : start - 1) : -1;
                var regionalCount = RegionalCount(text, start, end);
                var attach = result.Count > 0 && (cp == 0x200D || previousCp == 0x200D ||
                    IsExtender(cp) || (previousCp == '\r' && cp == '\n') ||
                    (regionalCount > 0 && regionalRun % 2 == 1));
                if (attach) result[result.Count - 1] = end;
                else result.Add(end);
                regionalRun = regionalCount == 0 ? 0 : attach ? regionalRun + regionalCount : regionalCount;
            }
            return result.ToArray();
        }

        private static bool IsExtender(int cp) => (cp >= 0x1F3FB && cp <= 0x1F3FF) ||
            (cp >= 0xFE00 && cp <= 0xFE0F) || (cp >= 0xE0100 && cp <= 0xE01EF) ||
            (cp >= 0xE0020 && cp <= 0xE007F);

        private static int RegionalCount(string text, int start, int end)
        {
            var count = 0;
            while (start < end)
            {
                var cp = char.ConvertToUtf32(text, start);
                if (cp < 0x1F1E6 || cp > 0x1F1FF) return 0;
                count++;
                start += cp > 0xFFFF ? 2 : 1;
            }
            return count;
        }
    }
}
