#if UNITY_EDITOR
using System.Collections;
using NeonTeahouse.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class AudioSettingsPanelLifecycleTests
    {
        private GameObject owner;

        private sealed class MemoryStore : IAudioPreferencesStore
        {
            public AudioPreferences Saved { get; private set; }
            public int Writes { get; private set; }

            public AudioPreferencesLoadStatus Load(out AudioPreferences value, out string error)
            {
                value = Saved?.Clone(); error = null;
                return value == null ? AudioPreferencesLoadStatus.Missing : AudioPreferencesLoadStatus.Loaded;
            }

            public void Save(AudioPreferences value) { Saved = value.Clone(); Writes++; }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (owner != null) Object.Destroy(owner);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClosingThePanelFlushesOnceAndReopeningDoesNotReplayOldCampaignVolume()
        {
            var store = new MemoryStore();
            var service = new AudioPreferencesService(store); service.Initialize(.4f);
            owner = new GameObject("Owned audio settings lifecycle", typeof(RectTransform), typeof(Canvas));
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
            Assert.That(font, Is.Not.Null);
            var panel = AudioSettingsPanel.Create(owner.transform, font, service, _ => { });
            yield return null;

            var master = panel.GetComponentsInChildren<Slider>()[0];
            master.value = .8f;
            Assert.That(service.Current.master, Is.EqualTo(.8f));
            Assert.That(service.HasUnsavedChanges, Is.True);
            Assert.That(store.Saved.master, Is.EqualTo(.4f));
            Assert.That(store.Writes, Is.EqualTo(1));

            // Exercise Unity's real OnDisable before the .5-second debounce expires.
            panel.gameObject.SetActive(false);
            yield return null;
            Assert.That(store.Saved.master, Is.EqualTo(.8f));
            Assert.That(store.Writes, Is.EqualTo(2));
            Assert.That(service.HasUnsavedChanges, Is.False);

            panel.gameObject.SetActive(true);
            yield return null;
            service.Initialize(.01f); // Loading an older campaign cannot reset device preferences.
            Assert.That(master.value, Is.EqualTo(.8f));
            Assert.That(service.Current.master, Is.EqualTo(.8f));
            Assert.That(store.Writes, Is.EqualTo(2));

            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(store.Saved.master, Is.EqualTo(.8f));
            Assert.That(store.Writes, Is.EqualTo(2), "Reopening must not leave a duplicate delayed save pending.");
        }
    }
}
#endif
