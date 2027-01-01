using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    public enum TextSpeedPreset
    {
        Slow = 0,
        Normal = 1,
        Fast = 2,
        Instant = 3
    }

    public enum DisplayWindowMode
    {
        Windowed = 0,
        FullScreenWindow = 1,
        ExclusiveFullScreen = 2
    }

    [Serializable]
    public sealed class DisplayPreferences
    {
        public bool fullScreen;
        public bool fillScreen;
        public int textSpeed = (int)TextSpeedPreset.Normal;
        public int windowMode = -1;
        // 0 = SkipAll (default for fresh installs & legacy prefs), 1 = ReadOnly
        public int skipMode = 0;

        public bool SkipUnreadDialogue
        {
            get => skipMode == 0;
            set => skipMode = value ? 0 : 1;
        }

        public TextSpeedPreset Preset
        {
            get => (TextSpeedPreset)Mathf.Clamp(textSpeed, 0, (int)TextSpeedPreset.Instant);
            set => textSpeed = Mathf.Clamp((int)value, 0, (int)TextSpeedPreset.Instant);
        }

        public DisplayWindowMode WindowMode
        {
            get
            {
                if (windowMode >= (int)DisplayWindowMode.Windowed && windowMode <= (int)DisplayWindowMode.ExclusiveFullScreen)
                    return (DisplayWindowMode)windowMode;
                return fullScreen ? DisplayWindowMode.FullScreenWindow : DisplayWindowMode.Windowed;
            }
            set
            {
                var clamped = Mathf.Clamp((int)value, (int)DisplayWindowMode.Windowed, (int)DisplayWindowMode.ExclusiveFullScreen);
                windowMode = clamped;
                fullScreen = clamped != (int)DisplayWindowMode.Windowed;
            }
        }

        public DisplayPreferences Clone() => (DisplayPreferences)MemberwiseClone();

        public bool Validate(out string error)
        {
            if (textSpeed < (int)TextSpeedPreset.Slow || textSpeed > (int)TextSpeedPreset.Instant)
            {
                error = "Unsupported text speed preset.";
                return false;
            }
            if (windowMode < -1 || windowMode > (int)DisplayWindowMode.ExclusiveFullScreen)
            {
                error = "Unsupported display window mode.";
                return false;
            }
            if (skipMode < 0 || skipMode > 1)
            {
                error = "Unsupported dialogue skip mode.";
                return false;
            }
            error = null;
            return true;
        }
    }

    public enum DisplayPreferencesLoadStatus
    {
        Missing,
        Loaded,
        Failed
    }

    public interface IDisplayPreferencesStore
    {
        DisplayPreferencesLoadStatus Load(out DisplayPreferences preferences, out string error);
        void Save(DisplayPreferences preferences);
    }

    public class JsonDisplayPreferencesStore : IDisplayPreferencesStore
    {
        public const string FileName = "device-display-preferences.json";
        public string PathOnDisk { get; }

        public JsonDisplayPreferencesStore(string explicitDirectory)
        {
            if (string.IsNullOrWhiteSpace(explicitDirectory) || !Path.IsPathRooted(explicitDirectory))
                throw new ArgumentException("Display preferences require an explicit absolute directory.", nameof(explicitDirectory));
            PathOnDisk = Path.Combine(Path.GetFullPath(explicitDirectory), FileName);
        }

        public DisplayPreferencesLoadStatus Load(out DisplayPreferences preferences, out string error)
        {
            preferences = null;
            error = null;
            if (!File.Exists(PathOnDisk))
            {
                if (!File.Exists(PathOnDisk + ".bak")) return DisplayPreferencesLoadStatus.Missing;
                if (TryRead(PathOnDisk + ".bak", out preferences, out error))
                {
                    error = "Recovered previous display preferences after the primary file was missing.";
                    return DisplayPreferencesLoadStatus.Loaded;
                }
                return DisplayPreferencesLoadStatus.Failed;
            }
            if (TryRead(PathOnDisk, out preferences, out error)) return DisplayPreferencesLoadStatus.Loaded;
            var primaryError = error;
            if (File.Exists(PathOnDisk + ".bak") && TryRead(PathOnDisk + ".bak", out preferences, out _))
            {
                error = "Recovered previous display preferences: " + primaryError;
                return DisplayPreferencesLoadStatus.Loaded;
            }
            preferences = null;
            return DisplayPreferencesLoadStatus.Failed;
        }

        private static bool TryRead(string path, out DisplayPreferences value, out string error)
        {
            value = null;
            error = null;
            try
            {
                value = JsonUtility.FromJson<DisplayPreferences>(File.ReadAllText(path, Encoding.UTF8));
                if (value == null || !value.Validate(out error))
                {
                    value = null;
                    return false;
                }
                return true;
            }
            catch (Exception failure)
            {
                error = failure.Message;
                return false;
            }
        }

        public void Save(DisplayPreferences preferences)
        {
            if (preferences == null || !preferences.Validate(out _))
                throw new ArgumentException("Invalid display preferences.");
            Directory.CreateDirectory(Path.GetDirectoryName(PathOnDisk));
            var temporary = PathOnDisk + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                var bytes = new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(preferences));
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(PathOnDisk)) File.Replace(temporary, PathOnDisk, PathOnDisk + ".bak");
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
    }

    public sealed class DisplayPreferencesService
    {
        private readonly IDisplayPreferencesStore store;
        private DisplayPreferences current;

        public event Action<DisplayPreferences> Changed;

        public DisplayPreferencesService(IDisplayPreferencesStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public DisplayPreferences Current => current?.Clone();
        public string LastError { get; private set; }

        public DisplayPreferences Initialize()
        {
            var status = store.Load(out var saved, out var loadError);
            LastError = loadError;
            if (status == DisplayPreferencesLoadStatus.Loaded && saved != null && saved.Validate(out _))
                current = saved.Clone();
            else
                current = new DisplayPreferences();
            return Current;
        }

        public bool TryApply(DisplayPreferences requested, out string error)
        {
            if (requested == null || !requested.Validate(out error))
            {
                error = "Display preferences are invalid.";
                return false;
            }
            var next = requested.Clone();
            try
            {
                store.Save(next);
                current = next;
                LastError = null;
                error = null;
                Changed?.Invoke(Current);
                return true;
            }
            catch (Exception failure)
            {
                current = next;
                LastError = failure.Message;
                error = failure.Message;
                Changed?.Invoke(Current);
                return false;
            }
        }
    }
}
