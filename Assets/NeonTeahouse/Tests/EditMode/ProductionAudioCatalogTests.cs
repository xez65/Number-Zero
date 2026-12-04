using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.Audio;
using NeonTeahouse.Editor;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionAudioCatalogTests
    {
        [Test]
        public void CatalogRoutesAllFourChannelsToTheReviewedMixer()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalog>(ProductionAudioBuilder.CatalogPath);
            Assert.That(catalog, Is.Not.Null, "Install reviewed production audio before this integration test.");
            Assert.That(catalog.Validate(), Is.Empty);
            Assert.That(AssetDatabase.GetAssetPath(catalog.mixer), Is.EqualTo(ProductionAudioBuilder.MixerPath));
            Assert.That(catalog.mixer.FindMatchingGroups("").Select(group => group.name),
                Is.EquivalentTo(new[] { "Master", "Music", "LobbyMusic", "Sfx", "Voice" }));
            Assert.That(catalog.musicGroup.name, Is.EqualTo("Music")); Assert.That(catalog.ambienceGroup.name, Is.EqualTo("LobbyMusic"));
            Assert.That(catalog.sfxGroup.name, Is.EqualTo("Sfx")); Assert.That(catalog.voiceGroup.name, Is.EqualTo("Voice"));
            Assert.That(catalog.masterParameter, Is.Empty);
            foreach (var parameter in new[] { catalog.musicParameter, catalog.ambienceParameter, catalog.sfxParameter, catalog.voiceParameter })
                Assert.That(catalog.mixer.GetFloat(parameter, out _), Is.True, parameter);
        }
        [Test]
        public void EveryImportedClipMatchesReviewedBytesAndImportParameters()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalog>(ProductionAudioBuilder.CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            var manifest = JObject.Parse(File.ReadAllText(ProductionAudioBuilder.CandidateRoot + "/production-audio-manifest.json"));
            Assert.That(catalog.clips.Select(cue => cue.id), Is.EquivalentTo(manifest["clips"].Select(entry => (string)entry["id"])));
            foreach (var entry in manifest["clips"])
            {
                var cue = catalog.Find((string)entry["id"]); Assert.That(cue, Is.Not.Null);
                var path = AssetDatabase.GetAssetPath(cue.clip);
                Assert.That(path, Is.EqualTo(ProductionAudioBuilder.ClipRoot + "/" + (string)entry["file"]));
                using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path))
                    Assert.That(System.BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant(), Is.EqualTo((string)entry["measurement"]["sha256"]));
                Assert.That(cue.clip.frequency, Is.EqualTo(48000));
                Assert.That(cue.clip.channels, Is.EqualTo((int)entry["measurement"]["channels"]));
                Assert.That(cue.loop, Is.EqualTo((bool)entry["loop"]));
                Assert.That(cue.clip.length, Is.EqualTo((float)entry["measurement"]["durationSeconds"]).Within(.05f));
                Assert.That(cue.clip.loadType, Is.EqualTo((string)entry["kind"] == "sfx" ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming));
            }
            foreach (var id in new[] { "music.title", "music.brewing", "music.day2-mist", "music.ending" })
            {
                var cue = catalog.Find(id);
                Assert.That(cue, Is.Not.Null, id);
                Assert.That(cue.loop, Is.True, id);
                Assert.That(cue.clip.frequency, Is.EqualTo(48000), id);
                Assert.That(cue.clip.channels, Is.EqualTo(2), id);
                Assert.That(cue.clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming), id);
            }
        }
    }
}
