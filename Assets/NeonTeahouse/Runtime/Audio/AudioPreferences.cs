using System;

namespace NeonTeahouse.Audio
{
    public enum GameAudioBus { Master, Music, Ambience, Sfx, Voice }

    [Serializable]
    public sealed class AudioPreferences
    {
        public int version = 1;
        public float master = 1f;
        public float music = .65f;
        public float ambience = .45f;
        public float sfx = .75f;
        public float voice = .9f;
        public bool muted;
        public bool muteInBackground = true;
        public bool migratedLegacyVolume;
        public AudioPreferences Clone() => (AudioPreferences)MemberwiseClone();
        public float Volume(GameAudioBus bus) => bus == GameAudioBus.Master ? master : bus == GameAudioBus.Music ? music :
            bus == GameAudioBus.Ambience ? ambience : bus == GameAudioBus.Sfx ? sfx : voice;
        public bool Validate(out string error)
        {
            error = null;
            if (version != 1) { error = "Unsupported device audio preferences version."; return false; }
            foreach (var value in new[] { master, music, ambience, sfx, voice })
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0 || value > 1)
                { error = "Audio gain must be finite and between zero and one."; return false; }
            return true;
        }
    }

    public static class AudioGain
    {
        public const float SilenceDb = -80f;
        public static float ToDb(float linear) => linear <= 0 ? SilenceDb : Math.Max(SilenceDb, (float)(20 * Math.Log10(linear)));
        public static float CombinedDb(float master, float channel, float duckDb = 0) =>
            master <= 0 || channel <= 0 ? SilenceDb : Math.Max(SilenceDb, ToDb(master) + ToDb(channel) + duckDb);
    }

    public enum AudioPreferencesLoadStatus { Missing, Loaded, Failed }
    public interface IAudioPreferencesStore
    {
        AudioPreferencesLoadStatus Load(out AudioPreferences preferences, out string error);
        void Save(AudioPreferences preferences);
    }

    /// <summary>Device preferences are initialized once, independently from campaign restores.</summary>
    public sealed class AudioPreferencesService
    {
        private readonly IAudioPreferencesStore store;
        private AudioPreferences current;
        public AudioPreferencesService(IAudioPreferencesStore store) { this.store = store ?? throw new ArgumentNullException(nameof(store)); }
        public bool Initialized => current != null;
        public AudioPreferences Current => current?.Clone();
        public bool HasUnsavedChanges { get; private set; }
        public string LastError { get; private set; }
        public uint Revision { get; private set; }
        public event Action Changed;

        public void Initialize(float legacyVolume)
        {
            if (Initialized) return;
            var status = store.Load(out var saved, out var error);
            if (status == AudioPreferencesLoadStatus.Loaded && saved != null && saved.Validate(out var validation))
            {
                current = saved.Clone(); LastError = error;
            }
            else if (status == AudioPreferencesLoadStatus.Missing)
            {
                current = new AudioPreferences { master = float.IsNaN(legacyVolume) || float.IsInfinity(legacyVolume) ? 1f :
                    Math.Max(0, Math.Min(1, legacyVolume)), migratedLegacyVolume = true };
                HasUnsavedChanges = true;
                TryPersist(out _);
            }
            else
            {
                current = new AudioPreferences();
                LastError = error ?? "Device audio preferences could not be read; defaults are active temporarily.";
                // A corrupt/newer file is not silently overwritten with a campaign's old volume.
            }
            Revision++; Changed?.Invoke();
        }

        public bool Preview(AudioPreferences requested, out string error)
        {
            if (!Initialized) throw new InvalidOperationException("Initialize device audio preferences first.");
            if (requested == null) { error = "Audio preferences are missing."; return false; }
            if (!requested.Validate(out error)) return false;
            current = requested.Clone(); current.migratedLegacyVolume = true;
            HasUnsavedChanges = true; Revision++; Changed?.Invoke();
            return true;
        }

        public bool TryApply(AudioPreferences requested, out string error)
        {
            return Preview(requested, out error) && TryPersist(out error);
        }

        public bool TryPersist(out string error)
        {
            error = null;
            if (current == null) { error = "Audio preferences are not initialized."; return false; }
            try
            {
                store.Save(current.Clone()); HasUnsavedChanges = false; LastError = null; return true;
            }
            catch (Exception failure)
            {
                LastError = error = failure.Message;
                HasUnsavedChanges = true;
                return false;
            }
        }
    }
}
