using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.Content;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace NeonTeahouse.Editor
{
    /// <summary>Import and bind the hash-verified 18-video formal cutscene set (all 19 film/boundary cues) while keeping all CGs and voices intact.</summary>
    public static class ProductionVideoInstaller
    {
        public const string ManifestPath = "Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/import-manifest.json";
        private const string VideoDirectory = "Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/";
        private const string TransitionCardsDirectory = "Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/TransitionCards/";

        [Serializable] private sealed class Manifest
        {
            public string narrativeRevision;
            public Item[] items;
        }

        [Serializable] private sealed class Item
        {
            public string id, sourceFile, assetPath, sha256, sourceSha256;
            public int width, height;
            public double durationSeconds;
            public string[] cueIds;
        }

        [Serializable] private sealed class Report
        {
            public int videos, boundCues, illustratedCues, voices;
            public string narrativeRevision;
        }

        [MenuItem("Neon Teahouse/Cinematics/Install Production Videos 20261129")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请先退出播放模式。");

            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if (manifest?.items == null || manifest.items.Length != 18 ||
                manifest.items.Select(x => x.id).Distinct().Count() != 18)
                throw new InvalidOperationException("Expected 18 distinct production videos in import-manifest.json.");

            var distinctCueIds = manifest.items
                .SelectMany(x => x.cueIds ?? Array.Empty<string>())
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (distinctCueIds.Length != 19)
                throw new InvalidOperationException("Expected 19 distinct cueIds across the 18 production videos.");

            foreach (var item in manifest.items)
            {
                if (string.IsNullOrEmpty(item.assetPath) ||
                    !item.assetPath.StartsWith(VideoDirectory, StringComparison.Ordinal) ||
                    item.assetPath.Contains("..") ||
                    !item.assetPath.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Invalid video asset path: " + item.assetPath);

                if (!File.Exists(item.assetPath))
                    throw new FileNotFoundException("Missing video file: " + item.assetPath, item.assetPath);

                using (var sha = SHA256.Create())
                {
                    var actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(item.assetPath)))
                        .Replace("-", "").ToLowerInvariant();
                    if (!string.Equals(actual, item.sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Video checksum changed: " + item.id);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (Directory.Exists(TransitionCardsDirectory))
            {
                foreach (var cardFile in Directory.GetFiles(TransitionCardsDirectory, "*.png", SearchOption.TopDirectoryOnly))
                {
                    var assetPath = cardFile.Replace('\\', '/');
                    var texImporter = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (texImporter == null) continue;
                    var needsCardReimport = texImporter.textureType != TextureImporterType.Sprite ||
                        texImporter.spriteImportMode != SpriteImportMode.Single ||
                        texImporter.mipmapEnabled ||
                        texImporter.npotScale != TextureImporterNPOTScale.None ||
                        texImporter.maxTextureSize < 2048 ||
                        texImporter.filterMode != FilterMode.Bilinear;
                    if (needsCardReimport)
                    {
                        texImporter.textureType = TextureImporterType.Sprite;
                        texImporter.spriteImportMode = SpriteImportMode.Single;
                        texImporter.mipmapEnabled = false;
                        texImporter.npotScale = TextureImporterNPOTScale.None;
                        texImporter.maxTextureSize = 2048;
                        texImporter.filterMode = FilterMode.Bilinear;
                        texImporter.textureCompression = TextureImporterCompression.Uncompressed;
                        texImporter.SaveAndReimport();
                    }
                }
            }

            var clips = new List<(Item item, VideoClip clip)>();
            foreach (var item in manifest.items)
            {
                var importer = AssetImporter.GetAtPath(item.assetPath) as VideoClipImporter;
                if (importer == null)
                    throw new InvalidOperationException("Missing VideoClipImporter for: " + item.assetPath);
                if (!importer.importAudio)
                {
                    importer.importAudio = true;
                    importer.SaveAndReimport();
                }

                var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(item.assetPath);
                if (clip == null || clip.width != 1920 || clip.height != 1080 ||
                    clip.audioTrackCount < 1 || clip.length <= 3.0)
                    throw new InvalidOperationException(
                        $"Invalid imported VideoClip for {item.id}: clip={(clip != null)}, size={clip?.width}x{clip?.height}, audio={clip?.audioTrackCount}, length={clip?.length}");

                clips.Add((item, clip));
            }

            var media = CinematicCatalogInstaller.Install();
            if (!string.Equals(media.narrativeRevision, manifest.narrativeRevision, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"Narrative revision mismatch: catalog={media.narrativeRevision}, manifest={manifest.narrativeRevision}");

            foreach (var (item, clip) in clips)
            {
                foreach (var cueId in item.cueIds)
                {
                    var cue = media.cues.SingleOrDefault(x => x.id == cueId);
                    if (cue == null)
                        throw new InvalidOperationException("Missing target cue in CinematicCatalog: " + cueId);
                    cue.video = clip;
                }
            }

            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var errors = media.Validate(narrative);
            if (errors.Length != 0)
                throw new InvalidOperationException(string.Join("; ", errors));

            var pages = AssetDatabase.LoadAssetAtPath<NeonTeahouse.UI.PageArtCatalog>(PageArtInstaller.CatalogPath);
            if (pages == null || pages.cinematics != media)
                throw new InvalidOperationException("Production PageArtCatalog does not reference the formal CinematicCatalog.");

            var boundCues = media.cues.Count(x => x.video != null);
            var illustratedCues = media.cues.Count(x => x.id.StartsWith("cg-", StringComparison.Ordinal) && x.illustration != null);
            if (boundCues != 19 || illustratedCues != 19)
                throw new InvalidOperationException($"Unexpected counts after video install: boundCues={boundCues}, illustratedCues={illustratedCues}");

            EditorUtility.SetDirty(media);
            AssetDatabase.SaveAssets();

            var report = new Report
            {
                videos = clips.Count,
                boundCues = boundCues,
                illustratedCues = illustratedCues,
                voices = media.voices.Count(x => x.audio != null),
                narrativeRevision = media.narrativeRevision
            };
            var directory = Environment.GetEnvironmentVariable("NEON_VIDEO_EVIDENCE_DIR");
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "import-result.json"), JsonUtility.ToJson(report, true));
            }
            Debug.Log("Production videos installed: " + JsonUtility.ToJson(report));
        }
    }
}
