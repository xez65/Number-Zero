#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.PixelGui
{
    /// <summary>Exports the existing independent review without rebuilding or loading its scene.</summary>
    public static class PixelGuiReviewExporter
    {
        private const string Review = "Assets/NeonTeahouse/PixelGuiReview";
        private const string Lite = "Assets/AI_UGUI_Creator/AIToUGUI_LITE";
        private const string Font = "Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf";
        private const string License = "Assets/NeonTeahouse/Fonts/LICENSES/fusion-pixel-OFL.txt";
        private const string Output = "Design/PixelGui/packages/茶馆经营页.unitypackage";
        private const string Report = "Design/PixelGui/review/operating-page-export.json";
        private static readonly string[] LiteEditor = {
            Lite + "/Editor/AIToUGUILitePreviewBuilder.cs",
            Lite + "/Editor/AIToUGUILitePreviewBuildOptions.cs",
            Lite + "/Editor/AIToUGUILiteFontUtility.cs",
            Lite + "/Editor/AIToUGUI.Lite.Editor.asmdef"
        };
        private static readonly string[] Pages = {
            "dialogue", "choices", "brewing", "feedback", "backroom", "journal", "cabinet", "backlog", "settings"
        };
        private static readonly SortedDictionary<string, string> RequiredVersions = new SortedDictionary<string, string>(StringComparer.Ordinal) {
            { "com.unity.ugui", "2.5.0" }, { "com.unity.textmeshpro", "5.0.0" },
            { "com.unity.inputsystem", "1.20.0" }, { "com.unity.nuget.newtonsoft-json", "3.2.2" }
        };
        private static readonly HashSet<string> Extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            ".cs", ".asmdef", ".unity", ".prefab", ".asset", ".json", ".png", ".ttf", ".otf", ".txt",
            ".shader", ".shadergraph", ".shadersubgraph", ".hlsl", ".cginc", ".mat"
        };

        [MenuItem("Neon Teahouse/Pixel GUI/Export Review Package")]
        public static void Export()
        {
            try
            {
                ExportExistingReview();
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static void ExportExistingReview()
        {
            var startedAt = DateTime.UtcNow.ToString("O");
            var project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            AssetDatabase.Refresh();
            var assets = new SortedSet<string>(StringComparer.Ordinal);
            AddTree(project, Review, assets);
            AddTree(project, Lite + "/Runtime", assets);
            foreach (var path in LiteEditor.Concat(new[] { Font, License })) AddAsset(project, path, assets);
            var required = new[] {
                Review + "/Scenes/PixelGuiReview.unity", Review + "/Runtime/PixelGuiReviewController.cs",
                Review + "/Runtime/PixelGuiReviewNode.cs", Review + "/Editor/PixelGuiReviewBuilder.cs",
                Review + "/Editor/PixelGuiReviewVerification.cs", Review + "/Editor/PixelGuiReviewExporter.cs",
                Review + "/Fonts/TeaPixel.asset", Review + "/Fonts/FusionPixel-OFL.txt",
                Review + "/Data/compiled-site.json", Review + "/Data/approved-layout.json",
                Review + "/Data/sprite-catalog.json", Review + "/TmpEssentials/Resources/TMP Settings.asset",
                Lite + "/Runtime/AIToUGUI.Lite.Runtime.asmdef"
            }.Concat(Pages.Select(page => Review + "/Prefabs/PixelGui_" + page + ".prefab"));
            foreach (var path in required)
                if (!assets.Contains(path)) throw new InvalidOperationException("Required review asset absent: " + path);
            foreach (var group in new[] { "Sprites", "Fonts", "Data", "TmpEssentials/Shaders" })
                if (!assets.Any(path => path.StartsWith(Review + "/" + group + "/", StringComparison.Ordinal)))
                    throw new InvalidOperationException("Required resource group absent: " + group);

            var packagePaths = new SortedSet<string>(StringComparer.Ordinal);
            var builtInPaths = new SortedSet<string>(StringComparer.Ordinal);
            var addedDependencies = new SortedSet<string>(StringComparer.Ordinal);
            var missingDependencies = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var path in AssetDatabase.GetDependencies(assets.ToArray(), true))
            {
                if (path.StartsWith("Assets/", StringComparison.Ordinal))
                {
                    if (AssetDatabase.IsValidFolder(path)) continue;
                    if (!assets.Contains(path))
                    {
                        // Only a dependency within the already approved scope may be added.
                        // Unknown Assets (including game/Locus code) stop export for explicit review.
                        if (!IsAllowedAsset(path)) missingDependencies.Add(path);
                        else { AddAsset(project, path, assets); addedDependencies.Add(path); }
                    }
                }
                else if (path.StartsWith("Packages/", StringComparison.Ordinal)) packagePaths.Add(path);
                else if (path == "Resources/unity_builtin_extra" || path == "Library/unity default resources")
                    builtInPaths.Add(path);
                else throw new InvalidOperationException("Unclassified Unity dependency: " + path);
            }
            if (missingDependencies.Count != 0)
                throw new InvalidOperationException("Dependencies outside the explicit approved asset scope; export stopped:\n" +
                                                    string.Join("\n", missingDependencies));

            var lockPath = CheckedPath(project, "Packages/packages-lock.json");
            var lockBytes = File.ReadAllBytes(lockPath);
            var locked = (JObject)JObject.Parse(System.Text.Encoding.UTF8.GetString(lockBytes))["dependencies"];
            if (locked == null) throw new InvalidOperationException("packages-lock.json lacks resolved dependencies");
            var versions = ResolveVersions(locked, packagePaths);
            var assetHashes = HashFiles(project, assets);
            var files = new SortedSet<string>(assets, StringComparer.Ordinal);
            foreach (var asset in assets)
            {
                files.Add(asset + ".meta");
                var parent = Path.GetDirectoryName(asset)?.Replace('\\', '/');
                while (!string.IsNullOrEmpty(parent))
                {
                    if (File.Exists(CheckedPath(project, parent + ".meta"))) files.Add(parent + ".meta");
                    parent = Path.GetDirectoryName(parent)?.Replace('\\', '/');
                }
            }
            var fileHashes = HashFiles(project, files);
            var folders = files.Where(path => path.EndsWith(".meta", StringComparison.Ordinal))
                .Select(path => path.Substring(0, path.Length - 5))
                .Where(path => path != "Assets" && Directory.Exists(CheckedPath(project, path)))
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();
            var output = CheckedPath(project, Output);
            var report = CheckedPath(project, Report);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            Directory.CreateDirectory(Path.GetDirectoryName(report));
            // An interrupted export must not leave a success report paired with a new payload.
            if (File.Exists(report)) File.Delete(report);
            AssetDatabase.ExportPackage(assets.Concat(folders).ToArray(), output, ExportPackageOptions.Default);
            if (!File.Exists(output) || new FileInfo(output).Length == 0)
                throw new InvalidOperationException("Unity did not create the package");
            foreach (var entry in fileHashes)
                if (Hash(CheckedPath(project, entry.Key)) != entry.Value)
                    throw new InvalidOperationException("Input changed during export: " + entry.Key);
            if (!File.ReadAllBytes(lockPath).SequenceEqual(lockBytes))
                throw new InvalidOperationException("Package lock changed during export");
            var assemblyReferences = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
            foreach (var path in assets.Where(path => path.EndsWith(".asmdef", StringComparison.Ordinal)))
            {
                var definition = JObject.Parse(File.ReadAllText(CheckedPath(project, path)));
                assemblyReferences[path] = definition["references"]?.Values<string>().ToArray() ?? Array.Empty<string>();
            }
            var audit = new {
                startedAt, generatedAt = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
                environment = SystemInfo.operatingSystem, succeeded = true,
                unitypackage = Output, sha256 = Hash(output), bytes = new FileInfo(output).Length,
                assetPaths = assets.ToArray(), folderPaths = folders, assetSha256 = assetHashes, fileSha256 = fileHashes,
                packagePaths = packagePaths.ToArray(), packageVersions = versions,
                packagesLockSha256 = Hash(lockPath), assemblyReferences,
                builtInPaths = builtInPaths.ToArray(), addedRequiredDependencies = addedDependencies.ToArray(),
                exportOptions = "Default: explicit files; no IncludeDependencies or Recurse",
                scope = "existing independent review scene, nine linked prefabs and supporting resources; no game wiring",
                importVerification = "not yet tested", userApproval = "pending review"
            };
            File.WriteAllText(report, JsonConvert.SerializeObject(audit, Formatting.Indented), new System.Text.UTF8Encoding(false));
            Debug.Log("PIXEL_GUI_EXPORT: " + assets.Count + " explicit assets; " + Output + "; SHA256 " + Hash(output));
        }

        private static SortedDictionary<string, string> ResolveVersions(JObject locked, IEnumerable<string> packagePaths)
        {
            var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var pending = new Stack<string>(RequiredVersions.Keys);
            foreach (var path in packagePaths)
            {
                var pieces = path.Split('/');
                if (pieces.Length < 2 || !pieces[1].StartsWith("com.", StringComparison.Ordinal))
                    throw new InvalidOperationException("Invalid UPM path: " + path);
                pending.Push(pieces[1]);
            }
            while (pending.Count > 0)
            {
                var name = pending.Pop();
                if (result.ContainsKey(name)) continue;
                var entry = locked[name] as JObject;
                var source = entry?["source"]?.Value<string>();
                if (entry == null || (source != "registry" && source != "builtin"))
                    throw new InvalidOperationException("Nonportable or missing UPM dependency: " + name);
                var version = entry["version"]?.Value<string>();
                if (string.IsNullOrEmpty(version) || version.StartsWith("file:", StringComparison.Ordinal))
                    throw new InvalidOperationException("Missing resolved UPM version: " + name);
                result[name] = version;
                var dependencies = entry["dependencies"] as JObject;
                if (dependencies != null) foreach (var dependency in dependencies.Properties()) pending.Push(dependency.Name);
            }
            foreach (var entry in RequiredVersions)
                if (result[entry.Key] != entry.Value)
                    throw new InvalidOperationException("Resolved version differs from approved package: " + entry.Key + " " + result[entry.Key]);
            return result;
        }

        private static void AddTree(string project, string relative, ISet<string> assets)
        {
            var full = CheckedPath(project, relative);
            if (!Directory.Exists(full)) throw new FileNotFoundException("Required directory absent", relative);
            // Walk without following directory links; inspect every entry before descending.
            foreach (var entry in Directory.GetFileSystemEntries(full).OrderBy(path => path, StringComparer.Ordinal))
            {
                var path = relative + "/" + Path.GetFileName(entry);
                CheckedPath(project, path);
                if (Directory.Exists(entry)) AddTree(project, path, assets);
                else if (!path.EndsWith(".meta", StringComparison.Ordinal)) AddAsset(project, path, assets);
            }
        }

        private static bool IsAllowedAsset(string path)
        {
            return Extensions.Contains(Path.GetExtension(path)) &&
                   (path.StartsWith(Review + "/", StringComparison.Ordinal) ||
                    path.StartsWith(Lite + "/Runtime/", StringComparison.Ordinal) ||
                    LiteEditor.Contains(path) || path == Font || path == License);
        }

        private static void AddAsset(string project, string path, ISet<string> assets)
        {
            if (!IsAllowedAsset(path)) throw new InvalidOperationException("Unapproved asset: " + path);
            if (!File.Exists(CheckedPath(project, path)) || !File.Exists(CheckedPath(project, path + ".meta")))
                throw new FileNotFoundException("Required asset or metadata absent", path);
            assets.Add(path);
        }

        private static string CheckedPath(string project, string relative)
        {
            if (string.IsNullOrEmpty(relative) || relative.Contains("\\") || relative.Contains(":") || relative.StartsWith("/", StringComparison.Ordinal))
                throw new InvalidOperationException("Invalid project-relative path: " + relative);
            var current = project;
            foreach (var part in relative.Split('/'))
            {
                var lower = part.ToLowerInvariant();
                if (part == "" || part == "." || part == ".." || lower.StartsWith(".env", StringComparison.Ordinal) ||
                    new[] { ".git", "library", "temp", "cache", "__pycache__", "node_modules", "locus" }.Contains(lower) ||
                    lower.Contains("credentials") || lower.Contains("api_key") || lower.Contains("api-key") || lower.Contains("apikey") || lower.Contains("secret"))
                    throw new InvalidOperationException("Forbidden package input path: " + relative);
                current = Path.Combine(current, part);
                if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Linked package input: " + relative);
            }
            return Path.GetFullPath(current);
        }

        private static SortedDictionary<string, string> HashFiles(string project, IEnumerable<string> paths)
        {
            var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var path in paths) result[path] = Hash(CheckedPath(project, path));
            return result;
        }

        private static string Hash(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var algorithm = SHA256.Create())
                return BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
    }
}
#endif
