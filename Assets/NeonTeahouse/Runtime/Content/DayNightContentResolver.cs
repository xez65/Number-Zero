using System;
using System.Globalization;
using System.Text;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.Content
{
    /// <summary>
    /// The only route from a night number to the content that night plays.
    ///
    /// Night 1 is the cached first-night content the bootstrap already loaded; every later night is
    /// read positionally from the deployed slot array, so night d lives at index d - 2 and a hole in
    /// the middle stays a hole rather than quietly shifting Day 3 into Day 2's place. Trailing slots
    /// are absent by design until later content ships, which this reports as a missing slot.
    ///
    /// Diagnostics stay ASCII because they are handed to the caller's log line, and a parser's own
    /// sentence arrives in the operating system's locale. They are developer text: the player hears
    /// the flow's refusal, not this.
    /// </summary>
    public static class DayNightContentResolver
    {
        /// <summary>
        /// The slot a night's content sits in, and its inverse. One pair of doors owns the rule the
        /// bootstrap reads, the scene builder writes and the hole diagnostic reports, so a night
        /// cannot be positionally at index 2 in one file and index 1 in another.
        /// </summary>
        public static int SlotIndexOfNight(int targetNight)
        {
            return targetNight - (Day1Nights.FirstNight + 1);
        }

        public static int NightOfSlotIndex(int slotIndex)
        {
            return slotIndex + Day1Nights.FirstNight + 1;
        }

        public static bool TryResolve(
            Day1Content firstNight,
            TextAsset[] nightJson,
            int targetNight,
            int sessionSaveSchemaVersion,
            out Day1Content resolved,
            out string error)
        {
            resolved = null;
            error = null;

            if (firstNight == null)
            {
                return Fail(out error, targetNight, "the cached first-night content is missing.");
            }

            if (targetNight < Day1Nights.FirstNight || targetNight > Day1Nights.LastNight)
            {
                return Fail(out error, targetNight,
                    "no night is playable outside " + Day1Nights.FirstNight + "-" +
                    Day1Nights.LastNight + ".");
            }

            if (targetNight == Day1Nights.FirstNight)
            {
                if (firstNight.saveSchemaVersion != sessionSaveSchemaVersion)
                {
                    return Fail(out error, targetNight,
                        "the cached first-night content declares save schema " +
                        firstNight.saveSchemaVersion + " but this session fixed " +
                        sessionSaveSchemaVersion + ".");
                }

                resolved = firstNight;
                return true;
            }

            var index = SlotIndexOfNight(targetNight);
            if (nightJson == null || index >= nightJson.Length)
            {
                return Fail(out error, targetNight, "no slot is deployed for this night.");
            }

            var slot = nightJson[index];
            if (slot == null)
            {
                return Fail(out error, targetNight,
                    "the slot at position " + index + " is empty.");
            }

            var expectedName = "day" + targetNight.ToString(CultureInfo.InvariantCulture);
            if (!string.Equals(slot.name, expectedName, StringComparison.Ordinal))
            {
                return Fail(out error, targetNight,
                    "the slot at position " + index + " is named '" + Ascii(slot.name) +
                    "' instead of '" + expectedName + "'.");
            }

            Day1Content candidate;
            try
            {
                candidate = Day1ContentLoader.Load(slot.text, DayContentShape.ForDay(targetNight));
            }
            // The loader's own failures are ContentValidationException, but the JSON reader beneath
            // it can surface its own type, and this door's contract is to answer "not this night"
            // rather than to throw at a boot or a button press. The inner exception is carried
            // because the loader wraps the parse error and the outer sentence alone names nothing.
            catch (Exception exception)
            {
                return Fail(out error, targetNight, Describe(exception));
            }

            if (candidate.saveSchemaVersion != sessionSaveSchemaVersion)
            {
                return Fail(out error, targetNight,
                    "the deployed content declares save schema " + candidate.saveSchemaVersion +
                    " but this session fixed " + sessionSaveSchemaVersion + ".");
            }

            firstNight.narrative?.Attach(candidate, targetNight);
            resolved = candidate;
            return true;
        }

        private static bool Fail(out string error, int targetNight, string reason)
        {
            error = "Night " + targetNight.ToString(CultureInfo.InvariantCulture) + ": " + reason;
            return false;
        }

        private static string Describe(Exception exception)
        {
            var builder = new StringBuilder();
            for (var current = exception;
                 current != null;
                 current = current.InnerException)
            {
                if (builder.Length > 0)
                {
                    builder.Append(" <- ");
                }

                builder.Append(current.GetType().Name).Append(": ").Append(current.Message);
            }

            return Ascii(builder.ToString());
        }

        private static string Ascii(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length);
            foreach (var character in value)
            {
                if (character >= ' ' && character <= '~')
                {
                    builder.Append(character);
                }
                else
                {
                    builder.Append("\\u")
                        .Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                }
            }

            return builder.ToString();
        }
    }
}
