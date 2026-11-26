#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Auto9Slicer;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonTeahouse.ToolTrials.Editor
{
    /// <summary>
    /// Runs the installed Auto9Slicer against original art bytes, writing only trial copies.
    /// Formal PageArt source PNGs and their TextureImporter settings are never changed.
    /// </summary>
    public static class AutoSliceTrialBuilder
    {
        public const string SourceFolder = "Assets/NeonTeahouse/PageArt/Sprites/operating";
        public const string OutputFolder = "Assets/NeonTeahouse/ToolTrials/Generated";
        public const string DialogueSpritePath = OutputFolder + "/panel-dialogue-auto9.png";
        public const string NameplateSpritePath = OutputFolder + "/panel-name-auto9.png";
        public const string ButtonSpritePath = OutputFolder + "/button-primary-normal-auto9.png";
        public const string ReportPath = "Work/UGUIToolTrial20261026/auto-slice-report.json";

        [Serializable] public sealed class SliceRecord
        {
            public string sourcePath, outputPath, sourceSha256Before, sourceSha256After, outputSha256;
            public int sourceWidth, sourceHeight, outputWidth, outputHeight;
            public long sourceBytes, outputBytes;
            public Vector4 border;
            public bool repeatRegionDetected, originalUnchanged, outputImportedAsSprite;
        }

        [Serializable] public sealed class SliceReport
        {
            public string generatedAt, unityVersion, libraryVersion;
            public string displaySprite;
            public string limitation;
            public List<SliceRecord> materials = new List<SliceRecord>();
        }

        [MenuItem("Neon Teahouse/Tool Trials/Generate Auto9Slicer Copies")]
        public static void Generate()
        {
            Directory.CreateDirectory(OutputFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            var report = new SliceReport {
                generatedAt = DateTimeOffset.Now.ToString("o"),
                unityVersion = Application.unityVersion,
                libraryVersion = "Auto9Slicer 1.1.1",
                limitation = "Only copies are processed. The source contains decorative center motifs, so some side borders can be wide. Auto detection does not approve the visual result or replace the formal importer's fixed border configuration."
            };
            foreach (var name in new[] { "panel-dialogue", "panel-name", "button-primary-normal" })
                report.materials.Add(Process(name));
            report.displaySprite = ChooseDisplaySpritePath();
            File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
            AssetDatabase.SaveAssets();
            Debug.Log("Auto9Slicer trial generated " + report.materials.Count +
                      " copies. Original PNG hashes remain unchanged. Report: " + ReportPath);
        }

        public static string ChooseDisplaySpritePath()
        {
            // The real primary button has a long repeatable center strip, unlike the
            // decorative dialogue panel. It is the clearest wide-button comparison.
            return ButtonSpritePath;
        }

        private static SliceRecord Process(string name)
        {
            var sourcePath = SourceFolder + "/" + name + ".png";
            var outputPath = OutputFolder + "/" + name + "-auto9.png";
            var input = File.ReadAllBytes(sourcePath);
            var hashBefore = Hash(input);
            var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            SlicedTexture sliced = null;
            try
            {
                if (!ImageConversion.LoadImage(raw, input, false))
                    throw new InvalidOperationException("Cannot decode " + sourcePath);
                raw.filterMode = FilterMode.Point;
                raw.wrapMode = TextureWrapMode.Clamp;
                // Actual library invocation; do not substitute a local detection algorithm.
                sliced = Slicer.Slice(raw, SliceOptions.Default);
                sliced.Texture.filterMode = FilterMode.Point;
                var output = sliced.Texture.EncodeToPNG();
                File.WriteAllBytes(outputPath, output);
                AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(outputPath) as TextureImporter;
                if (importer == null)
                    throw new InvalidOperationException("Missing importer for " + outputPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = sliced.Border.ToVector4();
                importer.spritePixelsPerUnit = 100;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
                var hashAfter = Hash(File.ReadAllBytes(sourcePath));
                if (hashAfter != hashBefore)
                    throw new InvalidOperationException("Source art changed while slicing: " + sourcePath);
                return new SliceRecord {
                    sourcePath = sourcePath, outputPath = outputPath,
                    sourceSha256Before = hashBefore, sourceSha256After = hashAfter,
                    outputSha256 = Hash(output),
                    sourceWidth = raw.width, sourceHeight = raw.height,
                    outputWidth = sliced.Texture.width, outputHeight = sliced.Texture.height,
                    sourceBytes = input.LongLength, outputBytes = output.LongLength,
                    border = sliced.Border.ToVector4(),
                    repeatRegionDetected = sliced.Texture.width < raw.width || sliced.Texture.height < raw.height,
                    originalUnchanged = hashAfter == hashBefore,
                    outputImportedAsSprite = AssetDatabase.LoadAssetAtPath<Sprite>(outputPath) != null
                };
            }
            finally
            {
                if (sliced != null && sliced.Texture != null) Object.DestroyImmediate(sliced.Texture);
                Object.DestroyImmediate(raw);
            }
        }

        private static string Hash(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }
    }
}
#endif

