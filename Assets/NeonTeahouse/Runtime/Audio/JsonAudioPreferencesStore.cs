using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonTeahouse.Audio
{
    public class JsonAudioPreferencesStore : IAudioPreferencesStore
    {
        public const string FileName = "neon-teahouse-audio-preferences.json";
        public string PathOnDisk { get; }
        public JsonAudioPreferencesStore(string explicitDirectory)
        {
            if (string.IsNullOrWhiteSpace(explicitDirectory) || !Path.IsPathRooted(explicitDirectory))
                throw new ArgumentException("Audio preferences require an explicit absolute device/test directory.", nameof(explicitDirectory));
            PathOnDisk = Path.Combine(Path.GetFullPath(explicitDirectory), FileName);
        }
        public AudioPreferencesLoadStatus Load(out AudioPreferences preferences, out string error)
        {
            preferences = null; error = null;
            if (!File.Exists(PathOnDisk))
            {
                if (!File.Exists(PathOnDisk + ".bak")) return AudioPreferencesLoadStatus.Missing;
                if (TryRead(PathOnDisk + ".bak", out preferences, out error))
                { error = "Recovered previous device audio preferences after the primary file was missing."; return AudioPreferencesLoadStatus.Loaded; }
                return AudioPreferencesLoadStatus.Failed;
            }
            if (TryRead(PathOnDisk, out preferences, out error)) return AudioPreferencesLoadStatus.Loaded;
            var primaryError = error;
            if (File.Exists(PathOnDisk + ".bak") && TryRead(PathOnDisk + ".bak", out preferences, out _))
            {
                error = "Recovered previous device audio preferences: " + primaryError;
                return AudioPreferencesLoadStatus.Loaded;
            }
            preferences = null;
            return AudioPreferencesLoadStatus.Failed;
        }
        private static bool TryRead(string path, out AudioPreferences value, out string error)
        {
            value = null; error = null;
            try
            {
                value = JsonUtility.FromJson<AudioPreferences>(File.ReadAllText(path, Encoding.UTF8));
                if (value == null || !value.Validate(out error)) { value = null; return false; }
                return true;
            }
            catch (Exception failure) { error = failure.Message; return false; }
        }
        public void Save(AudioPreferences preferences)
        {
            if (preferences == null || !preferences.Validate(out _)) throw new ArgumentException("Invalid device audio preferences.");
            Directory.CreateDirectory(Path.GetDirectoryName(PathOnDisk));
            var temporary = PathOnDisk + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                var bytes = new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(preferences));
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(PathOnDisk)) ReplaceExistingFile(temporary, PathOnDisk, PathOnDisk + ".bak");
                else File.Move(temporary, PathOnDisk);
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    try { File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
        protected virtual void ReplaceExistingFile(string temporary, string path, string backup) => File.Replace(temporary, path, backup);
    }
}
