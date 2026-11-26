using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonTeahouse.Save
{
    /// <summary>Receives the session's resolved save directory, including test overrides.</summary>
    public class JsonJournalDraftStore : IJournalDraftStore
    {
        private readonly string directory;
        public JsonJournalDraftStore(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory) || !Path.IsPathRooted(saveDirectory))
                throw new ArgumentException("Journal drafts require an explicit absolute save directory.", nameof(saveDirectory));
            directory = Path.Combine(Path.GetFullPath(saveDirectory), "journal-drafts");
        }

        public string PathFor(JournalDraftKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            return Path.Combine(directory, key.Slot, key.CampaignId, "day-" + key.Day + ".json");
        }

        public bool TryLoad(JournalDraftKey key, out JournalDraftRecord record, out string error)
        {
            record = null; error = null;
            try
            {
                var path = PathFor(key);
                if (!File.Exists(path)) return false;
                var found = JsonUtility.FromJson<JournalDraftRecord>(File.ReadAllText(path, Encoding.UTF8));
                if (found == null || found.version != 1 || found.slot != key.Slot ||
                    found.campaignId != key.CampaignId || found.day != key.Day || found.text == null)
                    throw new InvalidDataException("Journal draft does not match its version, campaign or day.");
                record = found;
                return true;
            }
            catch (Exception failure)
            {
                error = failure.Message;
                return false;
            }
        }

        public void Save(JournalDraftKey key, string text)
        {
            var path = PathFor(key);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temporary = path + ".tmp-" + Guid.NewGuid().ToString("N");
            var record = new JournalDraftRecord { slot = key.Slot, campaignId = key.CampaignId,
                day = key.Day, text = text ?? string.Empty };
            try
            {
                var bytes = new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(record));
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path)) ReplaceExistingFile(temporary, path);
                else File.Move(temporary, path);
            }
            finally
            {
                // Never remove the destination on a failed write or replacement.
                if (File.Exists(temporary))
                {
                    try { File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        protected virtual void ReplaceExistingFile(string temporary, string destination) =>
            File.Replace(temporary, destination, null);
    }
}
