using System;
using System.IO;
using System.Linq;
using NeonTeahouse.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    public static class PageArtInstaller
    {
        public const string CatalogPath = "Assets/NeonTeahouse/PageArt/PageArtCatalog.asset";
        [Serializable] private sealed class Manifest { public Record[] sprites; }
        [Serializable] private sealed class Record { public string page, name, path; }

        [MenuItem("Neon Teahouse/Install Generated Page Art")]
        public static void Install()
        {
            AssetDatabase.Refresh();
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/NeonTeahouse/PageArt/import-manifest.json"));
            foreach (var path in manifest.sprites.Select(x => x.path).Distinct())
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing page texture: " + path);
                var name = Path.GetFileNameWithoutExtension(path);
                var borderSize = name.StartsWith("panel-") || name.StartsWith("button-") || name.StartsWith("tab-") ? 10f : 0f;
                var border = Vector4.one * borderSize;
                var changed = importer.textureType != TextureImporterType.Sprite || importer.filterMode != FilterMode.Point ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled ||
                    !importer.alphaIsTransparency || importer.spriteBorder != border || importer.npotScale != TextureImporterNPOTScale.None;
                if (!changed) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
            var catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PageArtCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.entries = manifest.sprites.Select(x => new PageArtCatalog.Entry {
                page = x.page, name = x.name, sprite = AssetDatabase.LoadAssetAtPath<Sprite>(x.path)
            }).ToArray();
            catalog.backroomLayout = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NeonTeahouse/PageArt/BackroomLayout.json");
            catalog.streetForum = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NeonTeahouse/Data/street-forum.json");
            catalog.cinematics = CinematicCatalogInstaller.Install();
            if (catalog.streetForum == null) throw new InvalidOperationException("Missing street forum content.");
            NeonTeahouse.Content.StreetForumContent.Parse(catalog.streetForum.text);
            if (catalog.entries.Any(x => x.sprite == null)) throw new InvalidOperationException("Unimported page sprite.");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("Page art installed: " + catalog.entries.Length + " page mappings.");
        }

        public static void InstallAndBindCurrentScene()
        {
            Install();
            var scene = EditorSceneManager.OpenScene("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            var view = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Day1View>(true)).Single();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("pageArt").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PageArtCatalog>(CatalogPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Page art bound to existing four-day scene.");
        }

        public static void BuildWindowsPlayer()
        {
            var folder = Path.GetFullPath(Environment.GetEnvironmentVariable("NEON_PLAYER_OUTPUT") ?? "Work/PageIntegration20261021/player");
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity" },
                locationPathName = Path.Combine(folder, "NeonTeahouse.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            var summary = report.summary;
            File.WriteAllText(Path.Combine(folder, "build-summary.json"),
                "{\"result\":\"" + summary.result + "\",\"warnings\":" + summary.totalWarnings +
                ",\"errors\":" + summary.totalErrors + ",\"bytes\":" + summary.totalSize + "}");
            if (summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Player build failed.");
        }
    }
}
