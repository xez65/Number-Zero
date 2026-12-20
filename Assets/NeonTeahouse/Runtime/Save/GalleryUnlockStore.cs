using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.Save
{
    /// <summary>
    /// Lightweight cross-playthrough record of unlocked CG and cutscene cue IDs stored alongside
    /// the player's save directory. Never modifies Day1Snapshot or save schema versions.
    /// </summary>
    public sealed class GalleryUnlockStore
    {
        public const string FileName = "neon-teahouse-gallery-unlocks.json";
        public const int CurrentSchemaVersion = 1;

        [Serializable]
        private sealed class Payload
        {
            public int schemaVersion = CurrentSchemaVersion;
            public List<string> unlockedIds = new List<string>();
        }

        private readonly string filePath;
        private readonly HashSet<string> cached = new HashSet<string>(StringComparer.Ordinal);
        private bool loaded;

        public string FilePath => filePath;

        public GalleryUnlockStore(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory))
                throw new ArgumentNullException(nameof(saveDirectory));
            filePath = Path.Combine(saveDirectory, FileName);
        }

        public HashSet<string> Load()
        {
            EnsureLoaded();
            return new HashSet<string>(cached, StringComparer.Ordinal);
        }

        public bool RecordOne(string cueId)
        {
            if (string.IsNullOrWhiteSpace(cueId)) return false;
            EnsureLoaded();
            if (!cached.Add(cueId.Trim())) return false;
            Persist();
            return true;
        }

        public bool RecordMany(IEnumerable<string> cueIds)
        {
            if (cueIds == null) return false;
            EnsureLoaded();
            var changed = false;
            foreach (var id in cueIds)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;
                if (cached.Add(id.Trim())) changed = true;
            }
            if (changed) Persist();
            return changed;
        }

        public bool RecordFromSnapshot(Day1Snapshot snapshot)
        {
            if (snapshot == null) return false;
            EnsureLoaded();
            var changed = false;
            if (snapshot.unlockedCinematics != null)
            {
                foreach (var id in snapshot.unlockedCinematics)
                    if (!string.IsNullOrWhiteSpace(id) && cached.Add(id.Trim())) changed = true;
            }
            if (snapshot.completedCinematics != null)
            {
                foreach (var id in snapshot.completedCinematics)
                    if (!string.IsNullOrWhiteSpace(id) && cached.Add(id.Trim())) changed = true;
            }
            if (changed) Persist();
            return changed;
        }

        public HashSet<string> MergeWith(Day1Snapshot snapshot)
        {
            EnsureLoaded();
            var merged = new HashSet<string>(cached, StringComparer.Ordinal);
            if (snapshot != null)
            {
                if (snapshot.unlockedCinematics != null)
                {
                    foreach (var id in snapshot.unlockedCinematics)
                        if (!string.IsNullOrWhiteSpace(id)) merged.Add(id.Trim());
                }
                if (snapshot.completedCinematics != null)
                {
                    foreach (var id in snapshot.completedCinematics)
                        if (!string.IsNullOrWhiteSpace(id)) merged.Add(id.Trim());
                }
            }
            return merged;
        }

        private void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            cached.Clear();
            if (!File.Exists(filePath)) return;
            try
            {
                var json = File.ReadAllText(filePath, Encoding.UTF8);
                var payload = JsonUtility.FromJson<Payload>(json);
                if (payload == null || payload.unlockedIds == null) return;
                foreach (var id in payload.unlockedIds)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        cached.Add(id.Trim());
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("GalleryUnlockStore could not read existing unlocks; starting empty: " + ex.Message);
            }
        }

        private void Persist()
        {
            try
            {
                var dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var payload = new Payload
                {
                    schemaVersion = CurrentSchemaVersion,
                    unlockedIds = cached.OrderBy(x => x, StringComparer.Ordinal).ToList(),
                };
                var json = JsonUtility.ToJson(payload, true);
                var tempPath = filePath + ".tmp";
                File.WriteAllText(tempPath, json, new UTF8Encoding(false));
                if (File.Exists(filePath))
                    File.Replace(tempPath, filePath, null);
                else
                    File.Move(tempPath, filePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("GalleryUnlockStore failed to write unlocks: " + ex.Message);
            }
        }
    }
}
