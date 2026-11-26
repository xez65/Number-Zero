using System.IO;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.ReleaseReadiness.Editor
{
    public static class NativePixelAssetInstaller
    {
        private const string Destination = "Assets/NeonTeahouse/PixelCharacters/Resources/PixelCharacters";

        public static void ImportStaging()
        {
            ImportDirectory("Work/PixelCharacters20261113/native-staging");
        }

        public static void ImportDirectory(string stagingDirectory)
        {
            var root = Path.GetFullPath(stagingDirectory);
            var work = Path.GetFullPath("Work") + Path.DirectorySeparatorChar;
            if (!root.StartsWith(work, System.StringComparison.OrdinalIgnoreCase))
                throw new System.ArgumentException("Only reviewed exports inside the project's Work directory can be imported.");
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
            var importedTextures = new System.Collections.Generic.List<string>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var outfit in Directory.GetDirectories(root))
                {
                    if (!File.Exists(Path.Combine(outfit, "catalog.json"))) continue;
                    foreach (var source in Directory.GetFiles(outfit, "*", SearchOption.AllDirectories))
                    {
                        if (Path.GetFileName(source) == "source-provenance.json") continue;
                        var extension = Path.GetExtension(source);
                        if (extension != ".png" && extension != ".json") continue;
                        var relative = source.Substring(root.Length + 1).Replace('\\', '/');
                        var target = Destination + "/" + relative;
                        if (extension == ".png") importedTextures.Add(target);
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        if (!SameBytes(source, target)) File.Copy(source, target, true);
                    }
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
              foreach (var path in importedTextures)
              {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 4096;
                importer.isReadable = false;
                if (AssetDatabase.WriteImportSettingsIfDirty(path)) AssetDatabase.ImportAsset(path);
              }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
        }

        private static bool SameBytes(string source, string target)
        {
            if (!File.Exists(target) || new FileInfo(source).Length != new FileInfo(target).Length) return false;
            using (var algorithm = System.Security.Cryptography.SHA256.Create())
            using (var first = File.OpenRead(source))
            using (var second = File.OpenRead(target))
                return System.Convert.ToBase64String(algorithm.ComputeHash(first)) ==
                    System.Convert.ToBase64String(algorithm.ComputeHash(second));
        }
    }
}
