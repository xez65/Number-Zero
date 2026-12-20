using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.Content;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>Import and bind all 36 hash-verified local GPT-SoVITS v4 dialogue voice WAVs into CinematicCatalog.</summary>
    public static class ProductionVoiceInstaller
    {
        public const string ManifestPath = "Assets/NeonTeahouse/Cinematics/ProductionVoices20261217/import-manifest.json";
        private const string VoiceDirectory = "Assets/NeonTeahouse/Cinematics/ProductionVoices20261217/";

        [Serializable] private sealed class Manifest
        {
            public string narrativeRevision;
            public Item[] items;
        }

        [Serializable] private sealed class Item
        {
            public string id, nodeId, speakerId, expectedText, japaneseText, sourceKind, assetPath, sha256;
            public int sampleRate, channels;
            public double durationSeconds;
        }

        [Serializable] private sealed class Report
        {
            public int voices, boundVoices, totalCues, boundVideos;
            public string narrativeRevision;
        }

        [MenuItem("Neon Teahouse/Cinematics/Install Production Voices 20261217")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请先退出播放模式。");

            if (!File.Exists(ManifestPath))
                throw new FileNotFoundException("Missing voice manifest: " + ManifestPath, ManifestPath);

            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if (manifest == null || manifest.items == null || manifest.items.Length != 36 ||
                manifest.items.Select(x => x.id).Distinct(StringComparer.Ordinal).Count() != 36)
                throw new InvalidOperationException("Expected 36 distinct production voices in import-manifest.json.");

            foreach (var item in manifest.items)
            {
                if (string.IsNullOrEmpty(item.assetPath) ||
                    !item.assetPath.StartsWith(VoiceDirectory, StringComparison.Ordinal) ||
                    item.assetPath.Contains("..") ||
                    !item.assetPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Invalid voice asset path: " + item.assetPath);

                if (!File.Exists(item.assetPath))
                    throw new FileNotFoundException("Missing voice file: " + item.assetPath, item.assetPath);

                using (var sha = SHA256.Create())
                {
                    var actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(item.assetPath)))
                        .Replace("-", "").ToLowerInvariant();
                    if (!string.Equals(actual, item.sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Voice checksum changed: " + item.id);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var clips = new List<(Item item, AudioClip clip)>();
            foreach (var item in manifest.items)
            {
                var importer = AssetImporter.GetAtPath(item.assetPath) as AudioImporter;
                if (importer == null)
                    throw new InvalidOperationException("Missing AudioImporter for: " + item.assetPath);

                var desired = new AudioImporterSampleSettings
                {
                    loadType = AudioClipLoadType.DecompressOnLoad,
                    compressionFormat = AudioCompressionFormat.Vorbis,
                    quality = 0.85f,
                    sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                };
                var current = importer.defaultSampleSettings;
                var needsReimport = !importer.forceToMono ||
                    current.loadType != desired.loadType ||
                    current.compressionFormat != desired.compressionFormat ||
                    Math.Abs(current.quality - desired.quality) > 0.01f ||
                    current.sampleRateSetting != desired.sampleRateSetting;
                if (needsReimport)
                {
                    importer.forceToMono = true;
                    importer.defaultSampleSettings = desired;
                    importer.SaveAndReimport();
                }

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(item.assetPath);
                if (clip == null || clip.channels != 1 || clip.frequency != 48000 || clip.length < 0.4f)
                    throw new InvalidOperationException(
                        $"Invalid imported AudioClip for {item.id}: loaded={(clip != null)}, ch={(clip != null ? clip.channels : 0)}, hz={(clip != null ? clip.frequency : 0)}, len={(clip != null ? clip.length : 0f)}");

                clips.Add((item, clip));
            }

            var media = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath);
            if (media == null)
                throw new InvalidOperationException("Missing CinematicCatalog at " + CinematicCatalogInstaller.CatalogPath);

            if (!string.Equals(media.narrativeRevision, manifest.narrativeRevision, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"Narrative revision mismatch: catalog={media.narrativeRevision}, manifest={manifest.narrativeRevision}");

            foreach (var (item, clip) in clips)
            {
                var slot = media.voices.SingleOrDefault(x => x != null && x.id == item.id);
                if (slot == null)
                    throw new InvalidOperationException("Missing target voice slot in CinematicCatalog: " + item.id);
                if (!string.Equals(slot.nodeId, item.nodeId, StringComparison.Ordinal) ||
                    !string.Equals(slot.speakerId, item.speakerId, StringComparison.Ordinal) ||
                    !string.Equals(slot.expectedText, item.expectedText, StringComparison.Ordinal))
                    throw new InvalidOperationException("Voice metadata mismatch for slot: " + item.id);

                slot.audio = clip;
            }

            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var errors = media.Validate(narrative);
            if (errors.Length != 0)
                throw new InvalidOperationException(string.Join("; ", errors));

            var boundVoices = media.voices.Count(x => x != null && x.audio != null);
            if (boundVoices != 36)
                throw new InvalidOperationException($"Unexpected bound voice count: {boundVoices}");

            EditorUtility.SetDirty(media);
            AssetDatabase.SaveAssets();

            var report = new Report
            {
                voices = clips.Count,
                boundVoices = boundVoices,
                totalCues = media.cues.Length,
                boundVideos = media.cues.Count(x => x != null && x.video != null),
                narrativeRevision = media.narrativeRevision,
            };
            var directory = Environment.GetEnvironmentVariable("NEON_VOICE_EVIDENCE_DIR");
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "import-result.json"), JsonUtility.ToJson(report, true));
            }
            Debug.Log("Production voices installed: " + JsonUtility.ToJson(report));
        }
    }
}
