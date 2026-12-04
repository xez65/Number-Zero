using NeonTeahouse.Audio;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse
{
    public sealed partial class Day1Bootstrap
    {
        private AudioPreferencesService deviceAudioPreferences;
        private AudioDirector audioDirector;
        private AudioSettingsPanel deviceAudioPanel;
        public AudioDirector ProductionAudio => audioDirector;
        public AudioPreferencesService DeviceAudioPreferences => deviceAudioPreferences;

        private void InitializeProductionAudio(string explicitSaveDirectory)
        {
            var audioCatalog = Resources.Load<AudioCueCatalog>("ProductionAudioCueCatalog");
            if (audioCatalog == null) return; // The existing loop remains a compatible fallback until installation.
            if (deviceAudioPreferences == null)
            {
                deviceAudioPreferences = new AudioPreferencesService(new JsonAudioPreferencesStore(explicitSaveDirectory));
                deviceAudioPreferences.Initialize(flow.Snapshot.Settings.VolumeForAudio);
            }
            audioDirector = GetComponent<AudioDirector>();
            if (audioDirector == null) audioDirector = gameObject.AddComponent<AudioDirector>();
            if (!audioDirector.Configure(audioCatalog, deviceAudioPreferences, ambienceSource))
            { Destroy(audioDirector); audioDirector = null; return; }
            if (view != null)
            {
                // Recreating a destroyed panel must not subscribe the same live view twice.
                view.UiAudioRequested -= OnUiAudioRequested;
                view.UiAudioRequested += OnUiAudioRequested;
            }
            if (view != null && view.SettingsPanel != null && deviceAudioPanel == null)
            {
                var fontSource = view.VolumeValueText != null ? view.VolumeValueText : view.SettingsPanel.GetComponentInChildren<Text>(true);
                var font = fontSource != null ? fontSource.font : null;
                if (font != null)
                {
                    deviceAudioPanel = AudioSettingsPanel.Create(view.SettingsPanel.transform, font, deviceAudioPreferences,
                        notice => { if (view != null) view.ShowNotice(notice); });
                    foreach (var name in new[] { "VolumeLabel", "VolumeSlider", "VolumeValueText" })
                    {
                        var old = view.SettingsPanel.transform.Find(name);
                        if (old != null) old.gameObject.SetActive(false);
                    }
                }
                else Debug.LogWarning("NeonTeahouse audio settings need the formal page font; existing controls were retained.", this);
            }
            if (view != null && !string.IsNullOrEmpty(deviceAudioPreferences.LastError))
                view.ShowNotice("音量设置暂时未能读取或保存，本次先使用当前音量。");
        }
        private bool HasProductionAudio => audioDirector != null && audioDirector.IsConfigured;
        private void RefreshProductionAudio(Day1Snapshot state) { if (HasProductionAudio) audioDirector.Observe(content, state, view != null && view.MenuVisible); }
        private void NotifyProductionAudio(Day1Command command, Day1TransitionResult result)
        { if (HasProductionAudio) audioDirector.NotifyAcceptedCommand(command, result); }
        private void OnUiAudioRequested(string cue) { if (HasProductionAudio) audioDirector.PlayEffect(cue); }
        private void FlushDeviceAudioPreferences() { if (deviceAudioPanel != null) deviceAudioPanel.Flush(); }
    }
}
