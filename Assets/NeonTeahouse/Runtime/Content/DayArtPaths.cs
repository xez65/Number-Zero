using System;
using NeonTeahouse.Flow;

namespace NeonTeahouse.Content
{
    /// <summary>
    /// The only rule in this build that turns a content file's picture path into the asset path the
    /// editor and the importer both need.
    ///
    /// Two families of slots, and the difference between them is deliberate:
    ///
    /// - Per-night (background, evidence, journal, transition - the four string keys of
    ///   DayArtContent that do not end in Alt): one folder per night, Assets/NeonTeahouse/Art/DayN/.
    /// - Shared (tea): the shop's own furniture, which stays in the Day1 folder it was delivered in.
    ///   Nobody moved it, and nobody should in this stage: relocating 13 pngs rewrites paths the tea
    ///   cabinet and the scene file both point at, in exchange for nothing a gate can observe. The
    ///   import scope in task 20 covers Day1..Day4 either way.
    ///
    /// What this class does NOT own: ui/ and icons/actions/ and character/. No content file names
    /// those, so there is nothing to map - they are the scene's furniture and stay builder
    /// constants. In particular the static fallback portrait (Art/Day1/character/suyo.png) is named
    /// by nobody but the builder today, and whether a later night's portrait lives under its own
    /// DayN folder or beside suyo.png is a question the extraction leg has to answer once it has a
    /// second customer, not one this batch guesses an answer to.
    /// </summary>
    public static class DayArtPaths
    {
        /// <summary>
        /// The web prototype's prefix, kept in day1.json and tea.json verbatim so the content files
        /// stay diffable against data/story.js and assets/.
        /// </summary>
        public const string WebPrefix = "assets/";

        private const string UnityRoot = "Assets/NeonTeahouse/Art/";
        private const string TeaSlot = "tea";

        public static readonly string[] PerNightSlots =
        {
            "background", "evidence", "journal", "transition"
        };

        public static string NightRoot(int day)
        {
            if (day < Day1Nights.FirstNight || day > Day1Nights.LastNight)
            {
                throw new ArgumentException(
                    "Day art folders exist only for the nights the campaign can reach (" +
                    Day1Nights.FirstNight + ".." + Day1Nights.LastNight + "), got " + day + ".",
                    nameof(day));
            }

            return UnityRoot + "Day" + day + "/";
        }

        public static bool IsPerNightSlot(string slot)
        {
            for (var index = 0; index < PerNightSlots.Length; index++)
            {
                if (string.Equals(PerNightSlots[index], slot, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The tea shelf's folder, spelled as the constant the builder used before this class
        /// existed, so the equality rows in task 21 have something to pin against.
        /// </summary>
        public static string SharedTeaRoot
        {
            get { return UnityRoot + "Day1/" + TeaSlot + "/"; }
        }

        /// <summary>
        /// Returns false, never throws: a content file that names a slot this rule does not know is a
        /// data mistake to report, and the caller (task 21's builder, or the cabinet's art table) has
        /// a message of its own to write about it.
        /// </summary>
        public static bool TryMapWebPath(int day, string webPath, out string localPath)
        {
            localPath = null;
            if (string.IsNullOrEmpty(webPath) ||
                !webPath.StartsWith(WebPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            var rest = webPath.Substring(WebPrefix.Length);
            var separator = rest.IndexOf('/');
            if (separator <= 0 || separator == rest.Length - 1)
            {
                return false;
            }

            var slot = rest.Substring(0, separator);
            var file = rest.Substring(separator + 1);

            // One folder deep, and nothing that looks like a step sideways: this method's only job is
            // to rename a prefix, and a rule that would hand back "../../Day2/..." is not a rename.
            if (file.IndexOf('/') >= 0 || file.IndexOf('\\') >= 0 || file.IndexOf(':') >= 0 ||
                ContainsTraversal(slot) || ContainsTraversal(file))
            {
                return false;
            }

            if (string.Equals(slot, TeaSlot, StringComparison.Ordinal))
            {
                localPath = SharedTeaRoot + file;
                return true;
            }

            if (!IsPerNightSlot(slot) ||
                day < Day1Nights.FirstNight || day > Day1Nights.LastNight)
            {
                return false;
            }

            localPath = NightRoot(day) + slot + "/" + file;
            return true;
        }

        private static bool ContainsTraversal(string segment)
        {
            return segment.IndexOf("..", StringComparison.Ordinal) >= 0 ||
                segment.IndexOf('~') >= 0;
        }
    }
}
