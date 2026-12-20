using System;
using System.IO;
using UnityEngine;

namespace NeonTeahouse.Save
{
    /// <summary>
    /// Non-destructive one-time Windows save migration when productName/companyName transitions
    /// from the historical "DefaultCompany/My project (2)" directory to "NeonTeahouse/代号零 长安茶忆录".
    /// Never overwrites existing files in the target directory and never runs when an explicit
    /// --neon-save-directory override is supplied.
    /// </summary>
    public static class LegacyWindowsSaveMigrator
    {
        private static readonly string[] KnownFiles =
        {
            Day1SaveSlots.CampaignFileName,
            Day1SaveSlots.LegacyFileName,
            GalleryUnlockStore.FileName,
            "neon-teahouse-display-prefs.json",
            "neon-teahouse-audio-prefs.json",
            "neon-teahouse-audio-settings.json",
        };

        public static bool HasExplicitSaveDirectoryOverride(string[] arguments)
        {
            if (arguments == null) return false;
            for (var i = 0; i < arguments.Length; i++)
            {
                if (string.Equals(arguments[i], Day1SaveSlots.SaveDirectoryArgument, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public static int TryMigrateDefaultWindowsSave(string currentSaveDirectory, string[] arguments)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (HasExplicitSaveDirectoryOverride(arguments) || string.IsNullOrWhiteSpace(currentSaveDirectory))
                return 0;
            try
            {
                var currentFull = Path.GetFullPath(currentSaveDirectory);
                var productDir = new DirectoryInfo(currentFull);
                var companyDir = productDir.Parent;
                var localLowDir = companyDir != null ? companyDir.Parent : null;
                if (localLowDir == null || !localLowDir.Exists) return 0;
                var legacyDir = Path.Combine(localLowDir.FullName, "DefaultCompany", "My project (2)");
                return TryMigrateDirectory(legacyDir, currentFull);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Legacy Windows save migration skipped: " + ex.Message);
                return 0;
            }
#else
            return 0;
#endif
        }

        public static int TryMigrateDirectory(string legacyDirectory, string targetDirectory)
        {
            if (string.IsNullOrWhiteSpace(legacyDirectory) || string.IsNullOrWhiteSpace(targetDirectory))
                return 0;
            var legacyFull = Path.GetFullPath(legacyDirectory);
            var targetFull = Path.GetFullPath(targetDirectory);
            if (string.Equals(legacyFull, targetFull, StringComparison.OrdinalIgnoreCase))
                return 0;
            if (!Directory.Exists(legacyFull))
                return 0;

            // Only migrate if the target directory does not already have an active game save
            if (File.Exists(Path.Combine(targetFull, Day1SaveSlots.CampaignFileName)) ||
                File.Exists(Path.Combine(targetFull, Day1SaveSlots.LegacyFileName)))
                return 0;

            Directory.CreateDirectory(targetFull);
            var copied = 0;
            for (var i = 0; i < KnownFiles.Length; i++)
            {
                var src = Path.Combine(legacyFull, KnownFiles[i]);
                var dst = Path.Combine(targetFull, KnownFiles[i]);
                if (!File.Exists(src) || File.Exists(dst)) continue;
                File.Copy(src, dst, overwrite: false);
                copied++;
            }

            var legacyDrafts = Path.Combine(legacyFull, "journal-drafts");
            if (Directory.Exists(legacyDrafts))
            {
                var dstDrafts = Path.Combine(targetFull, "journal-drafts");
                Directory.CreateDirectory(dstDrafts);
                foreach (var file in Directory.GetFiles(legacyDrafts))
                {
                    var dstFile = Path.Combine(dstDrafts, Path.GetFileName(file));
                    if (File.Exists(dstFile)) continue;
                    File.Copy(file, dstFile, overwrite: false);
                    copied++;
                }
            }

            return copied;
        }
    }
}
