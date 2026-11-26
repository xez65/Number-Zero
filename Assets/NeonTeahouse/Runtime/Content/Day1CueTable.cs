using System;
using System.Collections.Generic;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.Content
{
    /// <summary>
    /// One row of a dayN.cues.json table: the tags to play while one script line is on screen.
    /// Fields are public and lower-case because JsonUtility fills them by name, the same way
    /// Day1Content's DTOs do; the two Has* reads exist because "this row carries no gesture" has to
    /// be answered without each caller writing its own null-and-empty test - and because the loader
    /// refuses a row where both are false, so a row that reached a presenter always has one.
    /// </summary>
    [Serializable]
    public sealed class DayCueEntry
    {
        public string lineKey;
        public string gestureTag;
        public string expressionTag;
        public string note;

        public bool HasGesture
        {
            get { return !string.IsNullOrEmpty(gestureTag); }
        }

        public bool HasExpression
        {
            get { return !string.IsNullOrEmpty(expressionTag); }
        }
    }

    /// <summary>
    /// The annotation layer's reader (spec 3.8 ruling 1): one text file per night, each row naming a
    /// script line by key and saying which gesture and which expression that line asks for.
    ///
    /// The key is the contract - "&lt;day&gt;.
    /// &lt;block&gt;.&lt;index&gt;", with departureVariant carrying a variant slot - and the reason it
    /// has to be a key rather than a line number is that spec 3.1's conditional blocks change how many
    /// lines survive to the screen: a cue bound to a position after filtering would annotate the wrong
    /// sentence as soon as one flag is set. The writing position is therefore what the key holds, and
    /// ValidateAgainst is what checks that position against the content file's array lengths.
    ///
    /// KNOWN GAP, registered rather than fixed: the six block names below are the ones spec 3.8
    /// approves, and prologue[] is not among them - even though the web's opening sequence is
    /// [prologue] + matchingEntries(supportingBeatLines) + introLines (main_extended.js:152-156).
    /// So the four narration lines at the start of a night have no legal cue key today. Adding a
    /// seventh block means changing an approved ruling, which is not this batch's call; the refusal
    /// message names all six so the gap shows up as a decision someone can see, and Stage 13 has one
    /// line to change (BlockNames plus one length rule in BlockLength) if that ruling comes back yes.
    /// </summary>
    public sealed class Day1CueTable
    {
        public const int SupportedSchemaVersion = 1;

        /// <summary>
        /// The six block names, spelled exactly as spec 3.8 ruling 1 spells them. Public because the
        /// refusal test and the Stage 13 extraction tool both have to enumerate them rather than copy
        /// them out of a comment.
        /// </summary>
        public static readonly string[] BlockNames =
        {
            "intro", "supportingBeat", "departure", "departureVariant",
            "postConversation", "identityReveal"
        };

        private const string DepartureVariantBlock = "departureVariant";

        private readonly Dictionary<string, DayCueEntry> byKey =
            new Dictionary<string, DayCueEntry>(StringComparer.Ordinal);
        private readonly List<DayCueEntry> rows = new List<DayCueEntry>();

        private Day1CueTable(string assetName, int day)
        {
            AssetName = assetName;
            Day = day;
        }

        public string AssetName { get; private set; }

        public int Day { get; private set; }

        public int Count
        {
            get { return rows.Count; }
        }

        /// <summary>
        /// Every row, in file order, including conditional branches hidden from the current view.
        /// </summary>
        public IReadOnlyList<DayCueEntry> Entries
        {
            get { return rows; }
        }

        public static Day1CueTable Load(string assetName, string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ContentValidationException(
                    "Cue table JSON must not be blank.");
            }

            // The three keys that would be silently 0, null or "no rows" if they were missing,
            // checked on the raw shape before JsonUtility gets the text.
            var root = ReadJsonShape(assetName, json);
            RequireJsonChild(root, "schemaVersion", "number", "schemaVersion");
            RequireJsonChild(root, "day", "number", "day");
            RequireJsonChild(root, "cues", "array", "cues");

            var data = new CueTableData();
            try
            {
                JsonUtility.FromJsonOverwrite(json, data);
            }
            catch (Exception exception)
            {
                throw new ContentValidationException(
                    "Cue table " + assetName + " JSON is invalid.", exception);
            }

            if (data.schemaVersion != SupportedSchemaVersion)
            {
                throw new ContentValidationException(
                    "cue table schemaVersion must be " + SupportedSchemaVersion +
                    ", got " + data.schemaVersion + ".");
            }

            if (data.day < Day1Nights.FirstNight || data.day > Day1Nights.LastNight)
            {
                throw new ContentValidationException(
                    "cue table day must be between " + Day1Nights.FirstNight + " and " +
                    Day1Nights.LastNight + ", got " + data.day + ".");
            }

            // Spec 3.1's wiring rule, second reading: the night a table claims and the night its file
            // name says have to agree, or a file renamed during the extraction leg would annotate
            // another night's lines and look fine doing it.
            int fileDay;
            try
            {
                fileDay = DayContentShape.ForAssetName(assetName).Day;
            }
            catch (ArgumentException exception)
            {
                throw new ContentValidationException(
                    "Cue table " + assetName + " file name is invalid.", exception);
            }

            if (fileDay != data.day)
            {
                throw new ContentValidationException(
                    assetName + " declares day " + data.day + " but its file name says day " +
                    fileDay + "; the two readings of which night this table belongs to must agree.");
            }

            var table = new Day1CueTable(assetName, data.day);
            var cues = data.cues;
            for (var position = 0; position < cues.Length; position++)
            {
                table.Add(cues[position], position);
            }

            return table;
        }

        public bool TryGet(string lineKey, out DayCueEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(lineKey))
            {
                return false;
            }

            return byKey.TryGetValue(lineKey, out entry);
        }

        /// <summary>
        /// Every key the table holds has to point at a line the content file actually has. Returning
        /// the list instead of throwing is deliberate: the extraction leg lands dayN.json and
        /// dayN.cues.json in one commit, and "which three rows are stale" is a report the author can
        /// act on, while "throw on the first one" would hide how big the drift is.
        /// </summary>
        public IReadOnlyList<string> ValidateAgainst(Day1Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            var errors = new List<string>();
            for (var position = 0; position < rows.Count; position++)
            {
                var entry = rows[position];
                int day;
                string block;
                int variant;
                int index;

                // Load parsed this key already, so the bool is not worth branching on again.
                TryParseLineKey(entry.lineKey, out day, out block, out variant, out index);

                if (block == DepartureVariantBlock)
                {
                    AddVariantErrors(errors, entry.lineKey, content, variant, index);
                    continue;
                }

                var length = BlockLength(block, content);
                if (length < 0)
                {
                    errors.Add(entry.lineKey + " annotates a " + block + " line, but the content " +
                        "file has no " + block + " block.");
                    continue;
                }

                if (index >= length)
                {
                    errors.Add(entry.lineKey + " is past the end of " + block + ", which has " +
                        length + " line(s).");
                }
            }

            return errors;
        }

        /// <summary>
        /// The one lexical rule the rest of the class reads through. Case-sensitive against BlockNames
        /// on purpose: the key is written into a JSON file by hand during extraction and the six names
        /// are the vocabulary, so an upper-case spelling is a typo to refuse, not a variant to accept.
        /// </summary>
        public static bool TryParseLineKey(
            string key,
            out int day,
            out string block,
            out int variant,
            out int index)
        {
            day = 0;
            block = null;
            variant = -1;
            index = -1;

            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            var parts = key.Split('.');
            if (parts.Length != 3 && parts.Length != 4)
            {
                return false;
            }

            if (!TryUnsigned(parts[0], out day))
            {
                return false;
            }

            if (!IsBlockName(parts[1]))
            {
                return false;
            }

            block = parts[1];

            if (parts.Length == 3)
            {
                // A three-part key under departureVariant is a half-written position: that block's
                // rows are only addressable as variant + line, and guessing the variant would put a
                // cue on whichever branch the player did not take.
                if (parts[1] == DepartureVariantBlock)
                {
                    return false;
                }

                return TryUnsigned(parts[2], out index);
            }

            if (parts[1] != DepartureVariantBlock)
            {
                return false;
            }

            if (!TryUnsigned(parts[2], out variant))
            {
                return false;
            }

            return TryUnsigned(parts[3], out index);
        }

        private static bool IsBlockName(string candidate)
        {
            for (var position = 0; position < BlockNames.Length; position++)
            {
                if (string.Equals(BlockNames[position], candidate, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// ASCII digits only, at least one. int.TryParse is not used because it accepts " 12", "+12"
        /// and culture-dependent spellings, all of which are keys a later reader would not recognise.
        /// </summary>
        private static bool TryUnsigned(string text, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(text) || text.Length > 9)
            {
                return false;
            }

            var accumulated = 0;
            for (var position = 0; position < text.Length; position++)
            {
                if (text[position] < '0' || text[position] > '9')
                {
                    return false;
                }

                accumulated = (accumulated * 10) + (text[position] - '0');
            }

            value = accumulated;
            return true;
        }

        private void Add(DayCueEntry entry, int position)
        {
            var lineKey = entry == null ? null : entry.lineKey;
            int day;
            string block;
            int variant;
            int index;
            if (!TryParseLineKey(lineKey, out day, out block, out variant, out index))
            {
                throw new ContentValidationException(DescribeKeyFailure(lineKey, position));
            }

            if (day != Day)
            {
                throw new ContentValidationException(
                    "cue " + lineKey + " belongs to day " + day + ", but " + AssetName +
                    " is a day " + Day + " table.");
            }

            if (!entry.HasGesture && !entry.HasExpression)
            {
                throw new ContentValidationException(
                    "cue " + lineKey + " carries neither gestureTag nor expressionTag. A row with " +
                    "nothing to play is a comment; put the comment in note and keep a tag, because " +
                    "note alone changes nothing on screen.");
            }

            if (byKey.ContainsKey(lineKey))
            {
                throw new ContentValidationException(
                    "duplicate lineKey " + lineKey + ": one line cannot be told to play two " +
                    "different gestures, and the second row would silently win.");
            }

            byKey.Add(lineKey, entry);
            rows.Add(entry);
        }

        /// <summary>
        /// The refusal doubles as the lesson: an unknown block name gets the full approved vocabulary
        /// back, because the person writing the file is the one person who has never seen it written
        /// down anywhere else.
        /// </summary>
        private static string DescribeKeyFailure(string key, int position)
        {
            var approved = string.Join(", ", BlockNames);
            if (string.IsNullOrWhiteSpace(key))
            {
                return "cues[" + position + "] has no lineKey; a cue names its line as " +
                    "\"<day>.<block>.<index>\", or \"<day>.departureVariant.<variant>.<index>\". " +
                    "Legal blocks: " + approved + ".";
            }

            var parts = key.Split('.');
            if ((parts.Length == 3 || parts.Length == 4) && !string.IsNullOrEmpty(parts[1]) &&
                !IsBlockName(parts[1]))
            {
                return "cue " + key + " names block \"" + parts[1] + "\", which is not one of the " +
                    BlockNames.Length + " blocks this build reads: " + approved + ". A cue whose " +
                    "block is not in that list cannot be checked against the content file, so it is " +
                    "refused here rather than carried as a comment.";
            }

            return "cue " + key + " is not a legal lineKey; expected " +
                "\"<day>.<block>.<index>\" or \"<day>.departureVariant.<variant>.<index>\" with " +
                "block one of " + approved + ".";
        }

        private static void AddVariantErrors(
            List<string> errors,
            string lineKey,
            Day1Content content,
            int variant,
            int index)
        {
            var variants = content.departureVariants;
            if (variants == null)
            {
                errors.Add(lineKey + " annotates a departureVariant line, but the content file has " +
                    "no departureVariants block.");
                return;
            }

            if (variant >= variants.Length)
            {
                errors.Add(lineKey + " names departureVariant " + variant + ", but the content file " +
                    "has " + variants.Length + " variant(s).");
                return;
            }

            var lines = variants[variant] == null ? null : variants[variant].lines;
            var length = LengthOf(lines);
            if (length < 0)
            {
                errors.Add(lineKey + " annotates a line of departureVariant " + variant +
                    ", which has no lines array.");
                return;
            }

            if (index >= length)
            {
                errors.Add(lineKey + " is past the end of departureVariant " + variant + ", which " +
                    "has " + length + " line(s).");
            }
        }

        /// <summary>
        /// -1 for "this night has no such block", which is a different complaint from "the index is
        /// past the end" and has to stay a different message in the report.
        /// </summary>
        private static int BlockLength(string block, Day1Content content)
        {
            switch (block)
            {
                case "intro":
                    return LengthOf(content.introLines);
                case "supportingBeat":
                    return LengthOf(content.supportingBeatLines);
                case "departure":
                    return LengthOf(content.departureLines);
                case "postConversation":
                    return LengthOf(content.postConversationLines);
                case "identityReveal":
                    return LengthOf(content.identityRevealLines);
                default:
                    return -1;
            }
        }

        private static int LengthOf<T>(T[] items)
        {
            return items == null ? -1 : items.Length;
        }

        [Serializable]
        private class CueTableData
        {
            public int schemaVersion;
            public int day;
            public DayCueEntry[] cues;
        }

        /// <summary>
        /// Independent refusal contracts keep this reader separate from Day1ContentLoader and
        /// CubismTagTable without refactoring their parsers.
        /// Day1RequiredGlyphCorpus makes the same trade.
        /// </summary>
        private static XmlElement ReadJsonShape(string assetName, string json)
        {
            XmlDocument document;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(json);
                using (var reader = JsonReaderWriterFactory.CreateJsonReader(
                           bytes,
                           XmlDictionaryReaderQuotas.Max))
                {
                    document = new XmlDocument();
                    document.Load(reader);
                }
            }
            catch (Exception exception)
            {
                throw new ContentValidationException(
                    "Cue table " + assetName + " JSON is invalid.", exception);
            }

            var root = document.DocumentElement;
            if (root == null ||
                !string.Equals(root.GetAttribute("type"), "object", StringComparison.Ordinal))
            {
                throw new ContentValidationException(
                    "Cue table " + assetName + " JSON must describe an object.");
            }

            return root;
        }

        private static XmlElement RequireJsonChild(
            XmlElement parent,
            string childName,
            string expectedType,
            string fieldName)
        {
            foreach (XmlNode child in parent.ChildNodes)
            {
                var element = child as XmlElement;
                if (element == null ||
                    !string.Equals(element.LocalName, childName, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(element.GetAttribute("type"), expectedType,
                        StringComparison.Ordinal))
                {
                    break;
                }

                return element;
            }

            throw new ContentValidationException(
                fieldName + " is required and must be a JSON " + expectedType + ".");
        }
    }
}
