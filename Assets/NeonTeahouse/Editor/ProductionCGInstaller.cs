using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.Content;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>Import the user-supplied, hash-verified static CG set without touching voices or videos.</summary>
    public static class ProductionCGInstaller
    {
        private const string ManifestPath = "Assets/NeonTeahouse/Cinematics/ProductionCG20261024/import-manifest.json";
        [Serializable] private sealed class Manifest { public Item[] items; }
        [Serializable] private sealed class Item { public string id, assetPath, sha256; }
        [Serializable] private sealed class Report
        {
            public int images, illustratedCues, conditionalImages, videos, voices;
            public string narrativeRevision;
        }

        [MenuItem("Neon Teahouse/Cinematics/Install Production CG 20261024")]
        public static void Install()
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if (manifest?.items == null || manifest.items.Length != 16 || manifest.items.Select(x => x.id).Distinct().Count() != 16)
                throw new InvalidOperationException("Expected 16 distinct production CG images.");
            foreach (var item in manifest.items)
            {
                if (!item.assetPath.StartsWith("Assets/NeonTeahouse/Cinematics/ProductionCG20261024/", StringComparison.Ordinal) ||
                    item.assetPath.Contains("..")) throw new InvalidOperationException("Invalid CG asset path.");
                using (var sha = SHA256.Create())
                {
                    var actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(item.assetPath))).Replace("-", "").ToLowerInvariant();
                    if (actual != item.sha256) throw new InvalidOperationException("CG checksum changed: " + item.id);
                }
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var media = CinematicCatalogInstaller.Install();
            foreach (var item in manifest.items)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(item.assetPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false; importer.sRGBTexture = true;
                importer.maxTextureSize = 2048; importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
                var image = AssetDatabase.LoadAssetAtPath<Sprite>(item.assetPath);
                if (image == null || image.rect.width != 1920 || image.rect.height != 1080)
                    throw new InvalidOperationException("Invalid imported CG dimensions: " + item.id);
                if (item.id == "cg-ending-old-aroma-held" || item.id == "cg-ending-old-aroma" || item.id == "cg-ending-quiet-light")
                    continue; // Retain old artwork on disk; its staging contradicts the current endings.
                media.cues.Single(x => x.id == item.id).illustration = image;
            }
            CinematicCatalogInstaller.ApplyCurrentStoryIllustrations(media);
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var errors = media.Validate(narrative);
            if (errors.Length != 0) throw new InvalidOperationException(string.Join("; ", errors));
            var pages = AssetDatabase.LoadAssetAtPath<NeonTeahouse.UI.PageArtCatalog>(PageArtInstaller.CatalogPath);
            if (pages.cinematics != media) throw new InvalidOperationException("Production scene catalog does not reference the CG catalog.");
            EditorUtility.SetDirty(media); AssetDatabase.SaveAssets();
            var report = new Report {
                images = manifest.items.Length, illustratedCues = media.cues.Count(x => x.illustration != null),
                conditionalImages = media.cues.Sum(x => x.illustrationVariants?.Count(v => v.illustration != null) ?? 0),
                videos = media.cues.Count(x => x.video != null), voices = media.voices.Count(x => x.audio != null),
                narrativeRevision = media.narrativeRevision
            };
            var directory = Environment.GetEnvironmentVariable("NEON_CG_EVIDENCE_DIR");
            if (!string.IsNullOrEmpty(directory)) {
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "import-result.json"), JsonUtility.ToJson(report, true));
            }
            Debug.Log("Production CG installed: " + JsonUtility.ToJson(report));
        }
    }
}
