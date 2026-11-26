using System.IO;

namespace NeonTeahouse.Save
{
    /// <summary>
    /// Where the day's save lives, in the two-file shape spec 3.2 asks for.
    ///
    /// The web keeps one campaign under STORY.saveKey (data/story.js:4,
    /// neon-teahouse-changan-v1) and the slice has kept one day under
    /// neon-teahouse-day1-save.json since Stage 4. Both stay: the campaign file wins only once it
    /// exists, and it exists as soon as a committed night has been written - which is the leg the
    /// gate row reaches once the content declares one, while the shipped day1.json still declares
    /// none. That ordering is the whole reason the Vertical
    /// Slice and Settings suites survive this change untouched - and it is why Resolve reads the
    /// disk instead of remembering: the in-game 清除本地存档 has to keep answering truthfully
    /// after either slot is taken away behind the game's back.
    /// </summary>
    public static class Day1SaveSlots
    {
        public const string LegacyFileName = "neon-teahouse-day1-save.json";
        public const string CampaignFileName = "neon-teahouse-changan-save.json";
        public const string SaveDirectoryArgument = "--neon-save-directory";

        /// <summary>Explicit local profiles/testing; absent argument preserves the player's directory.</summary>
        public static string ResolveDirectory(string defaultDirectory, string[] arguments)
        {
            if (arguments == null) return defaultDirectory;
            for (var i = 0; i < arguments.Length; i++)
            {
                if (arguments[i] != SaveDirectoryArgument) continue;
                if (i + 1 >= arguments.Length || string.IsNullOrWhiteSpace(arguments[i + 1]) ||
                    !Path.IsPathRooted(arguments[i + 1]))
                    throw new System.ArgumentException("The save directory override must be an absolute path.");
                return Path.GetFullPath(arguments[i + 1]);
            }
            return defaultDirectory;
        }

        /// <summary>
        /// The marker a snapshot carries once a night has been committed, and the number the
        /// campaign slot is written under.
        ///
        /// Why the slot owns it rather than <c>Day1Snapshot</c>: the number is a claim about the
        /// file on disk - "this save is a campaign, not a single night" - which is the same claim
        /// <see cref="Resolve"/> answers, while the snapshot is only the bytes that carry it. The
        /// writer is the side that needed taking over: until task 10's landed state
        /// Day1Flow.CommitDayAndAdvance wrote the marker as a bare 1, and this constant is what
        /// task 11 replaced it with. On the Runtime side there was never a second literal for it
        /// to drift from - the two readers, <c>Day1Flow.cs:524</c> and
        /// <c>JsonDay1SaveStore.cs:66</c>, both name this constant, and the copy leg this batch
        /// added read the number from here on its first day - though the plan text still writes
        /// both sides as bare 1s. The test side keeps seven bare 1s on purpose
        /// (<c>Day1CampaignSnapshotTests.cs:64</c> and :79, <c>Day1CommitDayTests.cs:166</c>,
        /// :210 and :237, <c>Day1SaveSlotsTests.cs:107</c> and :150): those cases pin the value
        /// the marker has on the wire, not who owns it, so bumping this constant is meant to turn
        /// them red rather than be followed silently. The writer and the reader of the migration
        /// leg now name the same owner, and on the Runtime side spec 3.2's
        /// "战役档自己带一个新字段" has one place to be bumped from.
        /// </summary>
        public const int CampaignSchemaVersion = 1;

        public sealed class Resolved
        {
            public Resolved(string readPath, string writePath)
            {
                ReadPath = readPath;
                WritePath = writePath;
            }

            public string ReadPath { get; }

            public string WritePath { get; }

            public bool IsCampaign => string.Equals(
                Path.GetFileName(WritePath),
                CampaignFileName,
                System.StringComparison.Ordinal);
        }

        public static Resolved Resolve(string legacyPath, string campaignPath)
        {
            if (string.IsNullOrWhiteSpace(legacyPath))
            {
                throw new System.ArgumentNullException(nameof(legacyPath));
            }

            if (string.IsNullOrWhiteSpace(campaignPath))
            {
                return new Resolved(legacyPath, legacyPath);
            }

            return File.Exists(campaignPath)
                ? new Resolved(campaignPath, campaignPath)
                : new Resolved(legacyPath, legacyPath);
        }
    }
}
