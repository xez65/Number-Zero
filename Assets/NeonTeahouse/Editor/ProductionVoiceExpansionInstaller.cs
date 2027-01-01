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
    /// <summary>
    /// Imports and binds the 189 v2.0 GPT-SoVITS v4 Ogg Vorbis dialogue voices alongside the
    /// existing 36 voices (225 total) in both cinematic-bindings.json and CinematicCatalog.asset.
    /// </summary>
    public static class ProductionVoiceExpansionInstaller
    {
        public const string ManifestPath = "Assets/NeonTeahouse/Cinematics/ProductionVoices20261229/import-manifest.json";
        private const string VoiceDirectory = "Assets/NeonTeahouse/Cinematics/ProductionVoices20261229/";

        [Serializable] private sealed class Manifest
        {
            public string narrativeRevision;
            public Item[] items;
        }

        [Serializable] private sealed class Item
        {
            public string id, nodeId, speakerId, expectedText, japaneseText, sourceKind, assetPath, sha256;
            public int sampleRate, channels;
            public double durationSeconds, rmsDbfs;
        }

        [Serializable] private sealed class BindingsFile
        {
            public string narrativeRevision;
            public CinematicCue[] cues;
            public CinematicVoiceCue[] voices;
        }

        [MenuItem("Neon Teahouse/Cinematics/Install Production Voices Expansion 20261229")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请先退出播放模式。");
            if (!File.Exists(ManifestPath))
                throw new FileNotFoundException("Missing v2.0 voice manifest: " + ManifestPath, ManifestPath);

            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if (manifest == null || manifest.items == null || manifest.items.Length == 0)
                throw new InvalidOperationException("Voice expansion manifest is empty.");
            if (manifest.items.Select(x => x.id).Distinct(StringComparer.Ordinal).Count() != manifest.items.Length ||
                manifest.items.Select(x => x.nodeId).Distinct(StringComparer.Ordinal).Count() != manifest.items.Length)
                throw new InvalidOperationException("Duplicate voice id or nodeId in v2.0 voice manifest.");

            foreach (var item in manifest.items)
            {
                if (string.IsNullOrEmpty(item.assetPath) ||
                    !item.assetPath.StartsWith(VoiceDirectory, StringComparison.Ordinal) ||
                    item.assetPath.Contains("..") ||
                    !item.assetPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Invalid v2.0 voice asset path: " + item.assetPath);
                if (!File.Exists(item.assetPath))
                    throw new FileNotFoundException("Missing voice OGG: " + item.assetPath, item.assetPath);
                using (var sha = SHA256.Create())
                {
                    var actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(item.assetPath)))
                        .Replace("-", "").ToLowerInvariant();
                    if (!string.Equals(actual, item.sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Voice checksum mismatch: " + item.id);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var imported = new List<(Item item, AudioClip clip)>();
            foreach (var item in manifest.items)
            {
                var importer = AssetImporter.GetAtPath(item.assetPath) as AudioImporter;
                if (importer == null)
                    throw new InvalidOperationException("Missing AudioImporter for: " + item.assetPath);
                var desired = new AudioImporterSampleSettings
                {
                    loadType = AudioClipLoadType.CompressedInMemory,
                    compressionFormat = AudioCompressionFormat.Vorbis,
                    quality = 0.70f,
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
                if (clip == null || clip.channels != 1 || clip.length < 0.35f)
                    throw new InvalidOperationException(
                        $"Invalid AudioClip {item.id}: loaded={(clip != null)}, ch={(clip != null ? clip.channels : 0)}, len={(clip != null ? clip.length : 0f)}");
                imported.Add((item, clip));
            }

            var media = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath);
            if (media == null)
                throw new InvalidOperationException("Missing CinematicCatalog at " + CinematicCatalogInstaller.CatalogPath);
            if (!string.Equals(media.narrativeRevision, manifest.narrativeRevision, StringComparison.Ordinal))
                throw new InvalidOperationException($"Narrative revision mismatch: catalog={media.narrativeRevision}, manifest={manifest.narrativeRevision}");

            var voiceList = new List<CinematicVoiceCue>();
            var existingByNode = new Dictionary<string, CinematicVoiceCue>(StringComparer.Ordinal);
            foreach (var existing in media.voices ?? Array.Empty<CinematicVoiceCue>())
            {
                if (existing == null) continue;
                voiceList.Add(existing);
                existingByNode[existing.nodeId] = existing;
            }

            foreach (var (item, clip) in imported)
            {
                if (existingByNode.TryGetValue(item.nodeId, out var slot))
                {
                    slot.speakerId = item.speakerId;
                    slot.expectedText = item.expectedText;
                    slot.audio = clip;
                }
                else
                {
                    var created = new CinematicVoiceCue
                    {
                        id = item.id,
                        nodeId = item.nodeId,
                        speakerId = item.speakerId,
                        expectedText = item.expectedText,
                        audio = clip,
                    };
                    voiceList.Add(created);
                    existingByNode[item.nodeId] = created;
                }
            }

            media.voices = voiceList.ToArray();
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var errors = media.Validate(narrative);
            if (errors.Length != 0)
                throw new InvalidOperationException(string.Join("; ", errors));

            EditorUtility.SetDirty(media);
            AssetDatabase.SaveAssets();

            // Sync cinematic-bindings.json metadata so future installs stay consistent
            if (File.Exists(CinematicCatalogInstaller.ManifestPath))
            {
                var bindings = JsonUtility.FromJson<BindingsFile>(File.ReadAllText(CinematicCatalogInstaller.ManifestPath));
                if (bindings != null)
                {
                    bindings.voices = media.voices.Select(v => new CinematicVoiceCue
                    {
                        id = v.id,
                        nodeId = v.nodeId,
                        speakerId = v.speakerId,
                        expectedText = v.expectedText,
                    }).ToArray();
                    File.WriteAllText(CinematicCatalogInstaller.ManifestPath, JsonUtility.ToJson(bindings, true));
                }
            }

            var bound = media.voices.Count(x => x != null && x.audio != null);
            Debug.Log($"Production voices v2.0 installed: totalVoices={media.voices.Length}, boundVoices={bound}, expansionAdded={imported.Count}");
        }
    }
}
