using NeonTeahouse.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class AudioSettingsPanelTests
    {
        private GameObject owner;
        [TearDown] public void TearDown() { if (owner != null) Object.DestroyImmediate(owner); }
        [Test]
        public void FourControlsPreviewImmediatelySyncSfxAndAmbienceAndPersistOnlyOnCommit()
        {
            var store = new MemoryAudioPreferencesStore(); var service = new AudioPreferencesService(store); service.Initialize(.4f);
            owner = new GameObject("Owned audio settings", typeof(RectTransform), typeof(Canvas));
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
            Assert.That(font, Is.Not.Null);
            var panel = AudioSettingsPanel.Create(owner.transform, font, service, _ => { });
            var sliders = panel.GetComponentsInChildren<Slider>(); Assert.That(sliders, Has.Length.EqualTo(4));
            sliders[0].value = .7f; sliders[2].value = .2f; sliders[3].value = .55f;
            Assert.That(service.Current.master, Is.EqualTo(.7f));
            Assert.That(service.Current.sfx, Is.EqualTo(.2f));
            Assert.That(service.Current.ambience, Is.EqualTo(.2f));
            Assert.That(service.Current.voice, Is.EqualTo(.55f));
            Assert.That(store.Saved.master, Is.EqualTo(.4f)); Assert.That(store.Writes, Is.EqualTo(1));
            Assert.That(panel.Flush(), Is.True);
            Assert.That(store.Saved.master, Is.EqualTo(.7f));
            Assert.That(store.Saved.sfx, Is.EqualTo(.2f));
            Assert.That(store.Saved.ambience, Is.EqualTo(.2f));
            Assert.That(store.Saved.voice, Is.EqualTo(.55f));
            service.Initialize(.01f); Assert.That(sliders[0].value, Is.EqualTo(.7f));
        }
    }
}
