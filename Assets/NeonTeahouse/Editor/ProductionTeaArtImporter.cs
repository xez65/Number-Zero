using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    /// <summary>Explicit, validated migration of existing tea artwork references. Never opens or installs a scene.</summary>
    public static class ProductionTeaArtImporter
    {
        public const string StagePath = "Work/ReleaseReadiness20261113/tea-art";
        public const string Destination = "Assets/NeonTeahouse/Resources/UI/Production/TeaArt";
        public const string CatalogPath = "Assets/NeonTeahouse/PageArt/PageArtCatalog.asset";
        private static readonly string[] LeafIds = { "white", "longjing", "oolong", "black" }; // Day1View.BaseIds order.
        private static readonly HashSet<string> Palette = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "171A24", "55413B", "E6D7B4", "D6A257", "5E7D82", "C6DADD", "719B7B", "96516E" };

        [Serializable] private sealed class AssetSpec
        { public string id = "", file = "", sha256 = ""; public int[] size = Array.Empty<int>(); }
        [Serializable] private sealed class Manifest { public AssetSpec[] assets = Array.Empty<AssetSpec>(); }
        [Serializable] private sealed class PageBinding
        { public string page = "", name = "", current_guid = "", source_png = ""; public string Key => page + "/" + name; }
        [Serializable] private sealed class CabinetBinding
        { public string data_image = "", current_guid = "", source_png = ""; }
        [Serializable] private sealed class BindingMap
        { public PageBinding[] page_art_mappings = Array.Empty<PageBinding>(); public CabinetBinding[] cabinet_mappings = Array.Empty<CabinetBinding>(); }
        private sealed class Plan
        {
            public string Root, Stage;
            public Scene Scene;
            public Day1View View;
            public FormalServicePage ScenePage;
            public PageArtCatalog Catalog;
            public Manifest Manifest;
            public BindingMap Map;
            public Dictionary<string, AssetSpec> Files;
            public Dictionary<string, int> CatalogIndices, CabinetIndices;
        }

        [MenuItem("Neon Teahouse/Production UI/Validate Tea Art For Active Scene")]
        public static void ValidateActiveScene() => Debug.Log(Describe(Preflight(), "Ready; no assets or scene changed."));

        [MenuItem("Neon Teahouse/Production UI/Import Tea Art And Bind Active Scene")]
        public static void ImportAndBindActiveScene()
        {
            var plan = Preflight(); // All paths, keys, source files and both page hierarchies are checked before writes.
            var imported = ImportSprites(plan);
            var prefabPath = ProductionServicePageBuilder.PrefabPath;
            var prefabBytes = File.ReadAllBytes(Path.Combine(plan.Root, prefabPath));
            var catalogBytes = File.ReadAllBytes(Path.Combine(plan.Root, CatalogPath));
            var catalogBefore = EditorJsonUtility.ToJson(plan.Catalog);
            var catalogWasDirty = EditorUtility.IsDirty(plan.Catalog);
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Bind formal tea artwork");
            var prefabWritten = false; var catalogWritten = false;
            var sceneGeometry = new GeometryGuard(plan.ScenePage);
            GameObject contents = null;
            try
            {
                foreach (var target in PageTargets(plan.ScenePage)) Undo.RecordObject(target, "Bind formal tea page image");
                contents = PrefabUtility.LoadPrefabContents(prefabPath);
                var prefabPage = RequireSinglePage(contents);
                var prefabGeometry = new GeometryGuard(prefabPage);
                BindPage(prefabPage, imported);
                prefabGeometry.Verify();
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath, out var saved);
                Require(saved, "Formal service prefab could not be saved."); prefabWritten = true;

                Undo.RecordObject(plan.Catalog, "Bind formal tea catalog");
                var catalog = new SerializedObject(plan.Catalog);
                foreach (var item in plan.Map.page_art_mappings)
                    catalog.FindProperty("entries").GetArrayElementAtIndex(plan.CatalogIndices[item.Key])
                        .FindPropertyRelative("sprite").objectReferenceValue = imported[item.source_png];
                catalog.ApplyModifiedProperties(); plan.Catalog.InvalidateLookup();

                BindPage(plan.ScenePage, imported); sceneGeometry.RestoreLeafCenters(); sceneGeometry.Verify();
                Undo.RecordObject(plan.View, "Bind formal cabinet artwork");
                var view = new SerializedObject(plan.View);
                var sprites = view.FindProperty("cabinetArtSprites");
                foreach (var item in plan.Map.cabinet_mappings)
                    sprites.GetArrayElementAtIndex(plan.CabinetIndices[item.data_image]).objectReferenceValue = imported[item.source_png];
                view.ApplyModifiedProperties();
                foreach (var target in PageTargets(plan.ScenePage).Concat(new Object[] { plan.View }))
                {
                    EditorUtility.SetDirty(target);
                    if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                }
                VerifyBindings(plan, imported);
                EditorSceneManager.MarkSceneDirty(plan.Scene); // Caller chooses when to save the explicitly selected scene.
                EditorUtility.SetDirty(plan.Catalog); catalogWritten = true; AssetDatabase.SaveAssetIfDirty(plan.Catalog);
                Undo.CollapseUndoOperations(undoGroup);
                Debug.Log(Describe(plan, "Imported and verified. Active scene is dirty and has not been saved automatically."));
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                if (catalogWritten)
                {
                    File.WriteAllBytes(Path.Combine(plan.Root, CatalogPath), catalogBytes);
                    AssetDatabase.ImportAsset(CatalogPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                    EditorJsonUtility.FromJsonOverwrite(catalogBefore, plan.Catalog);
                    if (catalogWasDirty) EditorUtility.SetDirty(plan.Catalog);
                }
                if (prefabWritten)
                {
                    File.WriteAllBytes(Path.Combine(plan.Root, prefabPath), prefabBytes);
                    AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                }
                // Successfully imported image files are retained; no potentially shared file is deleted on failure.
                throw;
            }
            finally { if (contents != null) PrefabUtility.UnloadPrefabContents(contents); }
        }

        private static Plan Preflight()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Leave Play Mode before importing tea artwork.");
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var scene = SceneManager.GetActiveScene();
            Require(scene.IsValid() && scene.isLoaded && !string.IsNullOrEmpty(scene.path) && scene.path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase),
                "Select one already loaded, saved Unity scene. This command never opens or installs another scene.");
            Require(scene.path.StartsWith("Assets/", StringComparison.Ordinal), "Only an explicitly loaded project scene under Assets can be bound.");
            Require(File.Exists(ResolveUnder(root, scene.path)), "The active scene has not been saved to its project path.");
            var views = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Day1View>(true)).ToArray();
            Require(views.Length == 1, "The active scene must contain exactly one Day1View.");
            var plan = new Plan { Root = root, Stage = ResolveUnder(root, StagePath), Scene = scene, View = views[0] };
            var scenePages = plan.View.GetComponentsInChildren<FormalServicePage>(true);
            Require(scenePages.Length == 1, "The active view must already contain exactly one installed FormalServicePage.");
            plan.ScenePage = scenePages[0]; ValidatePage(plan.ScenePage);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionServicePageBuilder.PrefabPath);
            Require(prefab != null, "The authored FormalServicePage prefab is missing; it will not be rebuilt.");
            ValidatePage(RequireSinglePage(prefab));
            ResolveUnder(root, ProductionServicePageBuilder.PrefabPath); ResolveUnder(root, CatalogPath); ResolveUnder(root, Destination);
            plan.Catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>(CatalogPath);
            Require(plan.Catalog != null, "The explicit PageArtCatalog asset is missing.");
            var viewObject = new SerializedObject(plan.View);
            Require(viewObject.FindProperty("pageArt")?.objectReferenceValue == plan.Catalog,
                "The active view uses a different PageArtCatalog. No ambiguous catalog will be changed.");
            plan.Manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ResolveUnder(plan.Stage, "art-manifest.json")));
            plan.Map = JsonUtility.FromJson<BindingMap>(File.ReadAllText(ResolveUnder(plan.Stage, "binding-map.json")));
            Require(plan.Manifest?.assets?.Length == 19 && plan.Map?.page_art_mappings?.Length == 90 && plan.Map.cabinet_mappings?.Length == 13,
                "The reviewed pack must have 19 images, 90 PageArt keys and 13 cabinet keys.");
            plan.Files = Unique(plan.Manifest.assets, item => item.file, "source file");
            Unique(plan.Manifest.assets, item => item.id, "asset id");
            foreach (var asset in plan.Manifest.assets)
            {
                Require(asset.file == "sprites/" + asset.id + ".png" && asset.id.All(c => char.IsLetterOrDigit(c) || c == '-') && asset.sha256.Length == 64,
                    "Unexpected source path or hash: " + asset.file);
                var source = ResolveUnder(plan.Stage, asset.file);
                Require(File.Exists(source) && Hash(File.ReadAllBytes(source)) == asset.sha256, "Source image changed or is missing: " + asset.file);
                ValidatePixels(source, asset);
                var target = ResolveUnder(root, Destination + "/" + asset.id + ".png");
                Require(!Directory.Exists(target), "A directory occupies the target image path: " + target);
                Require(!File.Exists(target) || Hash(File.ReadAllBytes(target)) == asset.sha256,
                    "Refusing to overwrite a different existing image: " + target);
            }
            Require(Directory.GetFiles(ResolveUnder(plan.Stage, "sprites"), "*.png").Length == 19, "The source sprite folder contains unexpected PNG files.");
            var entries = plan.Catalog.entries;
            Require(entries != null && entries.All(x => x != null), "PageArt contains missing entries.");
            var catalogByKey = Unique(entries.Select((item, index) => new KeyValuePair<string, int>(item.page + "/" + item.name, index)), x => x.Key, "PageArt key");
            plan.CatalogIndices = catalogByKey.ToDictionary(x => x.Key, x => x.Value.Value, StringComparer.Ordinal);
            Unique(plan.Map.page_art_mappings, x => x.Key, "mapping PageArt key");
            foreach (var item in plan.Map.page_art_mappings)
            {
                Require(plan.CatalogIndices.TryGetValue(item.Key, out var index), "Missing PageArt key: " + item.Key);
                CheckCurrent(entries[index].sprite, item.current_guid, item.source_png, plan);
            }
            var cabinetPaths = viewObject.FindProperty("cabinetArtPaths"); var cabinetSprites = viewObject.FindProperty("cabinetArtSprites");
            Require(cabinetPaths != null && cabinetSprites != null && cabinetPaths.arraySize == 13 && cabinetSprites.arraySize == 13, "Cabinet arrays must both contain the 13 reviewed bindings.");
            plan.CabinetIndices = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < cabinetPaths.arraySize; i++)
                Require(plan.CabinetIndices.TryAdd(cabinetPaths.GetArrayElementAtIndex(i).stringValue, i), "Duplicate cabinet image path.");
            Unique(plan.Map.cabinet_mappings, x => x.data_image, "mapping cabinet key");
            foreach (var item in plan.Map.cabinet_mappings)
            {
                Require(plan.CabinetIndices.TryGetValue(item.data_image, out var index), "Missing cabinet key: " + item.data_image);
                CheckCurrent(cabinetSprites.GetArrayElementAtIndex(index).objectReferenceValue as Sprite, item.current_guid, item.source_png, plan);
            }
            foreach (var id in LeafIds) Require(plan.Files.ContainsKey("sprites/base-" + id + "-small.png"), "Missing 16px leaf " + id);
            Require(plan.Files.ContainsKey("sprites/cup-empty.png"), "Missing the empty tea bowl.");
            return plan;
        }

        private static Dictionary<string, Sprite> ImportSprites(Plan plan)
        {
            EnsureImportFolder(plan.Root);
            var sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (var asset in plan.Manifest.assets)
            {
                var path = Destination + "/" + asset.id + ".png";
                var target = ResolveUnder(plan.Root, path);
                if (!File.Exists(target)) File.Copy(ResolveUnder(plan.Stage, asset.file), target, false);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Require(importer != null, "Texture importer missing: " + path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.crunchedCompression = false;
                importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 64; importer.spritePixelsPerUnit = 64;
                importer.spriteBorder = Vector4.zero;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(.5f, .5f); importer.SetTextureSettings(settings);
                foreach (var platform in new[] { "Standalone", "WebGL", "Android", "iPhone" }) importer.ClearPlatformTextureSettings(platform);
                importer.SaveAndReimport();
                var loaded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                Require(loaded.Length == 1 && loaded[0].rect.width == asset.size[0] && loaded[0].rect.height == asset.size[1], "Unexpected imported sprite geometry: " + path);
                Require(loaded[0].texture.width == asset.size[0] && loaded[0].texture.height == asset.size[1] &&
                    loaded[0].texture.filterMode == FilterMode.Point && loaded[0].texture.mipmapCount == 1,
                    "Imported texture filtering, mipmaps or dimensions disagree with the source: " + path);
                sprites.Add(asset.file, loaded[0]);
            }
            return sprites;
        }

        private static void EnsureImportFolder(string projectRoot)
        {
            var parts = Destination.Split('/'); var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    if (Directory.Exists(ResolveUnder(projectRoot, next)))
                        AssetDatabase.ImportAsset(next, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                    else Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(current, parts[i])), "Cannot create import folder: " + next);
                    Require(AssetDatabase.IsValidFolder(next), "Import folder is not registered in Unity: " + next);
                }
                current = next;
            }
        }

        private static void BindPage(FormalServicePage page, Dictionary<string, Sprite> sprites)
        {
            page.cupArt.sprite = sprites["sprites/cup-empty.png"]; page.cupArt.overrideSprite = null; page.cupArt.preserveAspect = true;
            for (var i = 0; i < LeafIds.Length; i++)
            {
                var image = page.leafIcons[i]; image.sprite = sprites["sprites/base-" + LeafIds[i] + "-small.png"];
                image.overrideSprite = null; image.preserveAspect = true; ResizeLeafPreservingCenter(image.rectTransform);
            }
            page.leavesInCup.preserveAspect = true; ResizeLeafPreservingCenter(page.leavesInCup.rectTransform);
        }

        public static void ResizeLeafPreservingCenter(RectTransform rect)
        {
            var center = rect.TransformPoint(rect.rect.center);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 16);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 16);
            rect.position += center - rect.TransformPoint(rect.rect.center);
        }

        private static void VerifyBindings(Plan plan, Dictionary<string, Sprite> imported)
        {
            foreach (var item in plan.Map.page_art_mappings)
                Require(plan.Catalog.Find(item.page, item.name) == imported[item.source_png], "PageArt verification failed: " + item.Key);
            var view = new SerializedObject(plan.View);
            foreach (var item in plan.Map.cabinet_mappings)
            {
                var index = plan.CabinetIndices[item.data_image];
                Require(view.FindProperty("cabinetArtPaths").GetArrayElementAtIndex(index).stringValue == item.data_image &&
                    view.FindProperty("cabinetArtSprites").GetArrayElementAtIndex(index).objectReferenceValue == imported[item.source_png], "Cabinet verification failed: " + item.data_image);
            }
            ValidatePage(plan.ScenePage);
            VerifyPageSprites(plan.ScenePage, imported);
            var savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionServicePageBuilder.PrefabPath);
            VerifyPageSprites(RequireSinglePage(savedPrefab), imported);
        }

        private static void VerifyPageSprites(FormalServicePage page, Dictionary<string, Sprite> sprites)
        {
            Require(page.cupArt.sprite == sprites["sprites/cup-empty.png"] && page.cupArt.preserveAspect, "The empty bowl reference or aspect policy was not applied.");
            for (var i = 0; i < LeafIds.Length; i++)
                Require(page.leafIcons[i].sprite == sprites["sprites/base-" + LeafIds[i] + "-small.png"] &&
                    page.leafIcons[i].preserveAspect && page.leafIcons[i].rectTransform.rect.size == new Vector2(16,16),
                    "Leaf mapping, aspect policy or native size was not applied: " + LeafIds[i]);
            Require(page.leavesInCup.preserveAspect && page.leavesInCup.rectTransform.rect.size == new Vector2(16,16), "Leaves-in-cup geometry was not applied.");
        }

        private static IEnumerable<Object> PageTargets(FormalServicePage page) =>
            new Object[] { page.cupArt, page.leavesInCup, page.leavesInCup.rectTransform }
                .Concat(page.leafIcons.SelectMany(image => new Object[] { image, image.rectTransform }));

        private static FormalServicePage RequireSinglePage(GameObject root)
        {
            var pages = root.GetComponentsInChildren<FormalServicePage>(true);
            Require(pages.Length == 1, "Formal service prefab must contain exactly one page."); return pages[0];
        }
        private static void ValidatePage(FormalServicePage page)
        {
            Require(page.ValidateBindings(out var reason), reason);
            var leaves = page.leafIcons.Select(x => x.rectTransform).Concat(new[] { page.leavesInCup.rectTransform }).ToArray();
            Require(leaves.Distinct().Count() == 5 && leaves.All(x => x.IsChildOf(page.transform)), "Leaf images must be five distinct children of this page.");
            Require(page.cupArt.transform.IsChildOf(page.transform), "CupArt is outside its formal page.");
            foreach (var rect in leaves)
                Require(rect.GetComponent<ContentSizeFitter>() == null && !(rect.parent.GetComponent<LayoutGroup>()?.enabled ?? false),
                    "An automatic layout controls a leaf image; resolve its layout before migration.");
        }
        private static void CheckCurrent(Sprite current, string oldGuid, string source, Plan plan)
        {
            Require(current != null && plan.Files.ContainsKey(source), "A target sprite or source mapping is missing: " + source);
            var currentPath = AssetDatabase.GetAssetPath(current);
            var expectedPath = Destination + "/" + plan.Files[source].id + ".png";
            Require(AssetDatabase.AssetPathToGUID(currentPath) == oldGuid || currentPath == expectedPath,
                "A reviewed sprite reference has changed. Review the mapping before continuing: " + currentPath);
        }
        private static Dictionary<string, T> Unique<T>(IEnumerable<T> items, Func<T, string> key, string label)
        {
            var result = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                Require(item != null && !string.IsNullOrEmpty(key(item)) && result.TryAdd(key(item), item), "Missing or duplicate " + label + ".");
            }
            return result;
        }
        public static string ResolveUnder(string parent, string relative)
        {
            Require(!string.IsNullOrWhiteSpace(relative) && !Path.IsPathRooted(relative), "Only project-relative paths are allowed.");
            var root = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var result = Path.GetFullPath(Path.Combine(root, relative));
            Require(result.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Path leaves its reviewed directory: " + relative);
            var check = result;
            while (check.Length > root.Length)
            {
                if (File.Exists(check) || Directory.Exists(check)) Require((File.GetAttributes(check) & FileAttributes.ReparsePoint) == 0, "A source or destination path is redirected: " + check);
                check = Path.GetDirectoryName(check);
            }
            return result;
        }
        private static void ValidatePixels(string path, AssetSpec spec)
        {
            Require(spec.size?.Length == 2 && spec.size[0] > 0 && spec.size[1] > 0 && spec.size[0] <= 64 && spec.size[1] <= 64, "Invalid source dimensions: " + spec.file);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Require(ImageConversion.LoadImage(texture, File.ReadAllBytes(path)) && texture.width == spec.size[0] && texture.height == spec.size[1], "PNG dimensions disagree with manifest: " + spec.file);
                var pixels = texture.GetPixels32(); var transparent = false;
                for (var i = 0; i < pixels.Length; i++)
                {
                    var pixel = pixels[i]; transparent |= pixel.a == 0;
                    Require(pixel.a == 0 || pixel.a == 255 && Palette.Contains(pixel.r.ToString("X2") + pixel.g.ToString("X2") + pixel.b.ToString("X2")), "Unexpected alpha or palette: " + spec.file);
                    var x = i % texture.width; var y = i / texture.width;
                    if (x == 0 || y == 0 || x == texture.width - 1 || y == texture.height - 1) Require(pixel.a == 0, "Sprite touches a canvas edge: " + spec.file);
                }
                Require(transparent, "Sprite has no true transparent background: " + spec.file);
            }
            finally { Object.DestroyImmediate(texture); }
        }
        private static string Hash(byte[] bytes)
        { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static string Describe(Plan plan, string state) => "Tea art: " + state + " Scene=" + plan.Scene.path + "; images=19; PageArt=90; cabinet=13; prefab=" + ProductionServicePageBuilder.PrefabPath;

        private sealed class GeometryGuard
        {
            private sealed class Record
            {
                public RectTransform Rect;
                public Vector2 Min, Max, Pivot, Size;
                public Vector3 Position, Scale, Center;
                public Quaternion Rotation;
                public bool Leaf;
            }
            private readonly Record[] records;
            public GeometryGuard(FormalServicePage page)
            {
                var leaves = new HashSet<RectTransform>(page.leafIcons.Select(x => x.rectTransform)) { page.leavesInCup.rectTransform };
                records = page.GetComponentsInChildren<RectTransform>(true).Select(rect => new Record { Rect = rect,
                    Min = rect.anchorMin, Max = rect.anchorMax, Pivot = rect.pivot, Size = rect.sizeDelta,
                    Position = rect.anchoredPosition3D, Scale = rect.localScale, Rotation = rect.localRotation,
                    Center = rect.TransformPoint(rect.rect.center), Leaf = leaves.Contains(rect) }).ToArray();
            }
            public void Verify()
            {
                foreach (var item in records)
                {
                    var rect = item.Rect;
                    Require(rect != null && rect.anchorMin == item.Min && rect.anchorMax == item.Max && rect.pivot == item.Pivot && rect.localScale == item.Scale && rect.localRotation == item.Rotation,
                        "A manual transform property was changed: " + (rect != null ? rect.name : "removed object"));
                    Require(item.Leaf ? Vector3.Distance(rect.TransformPoint(rect.rect.center), item.Center) < .001f &&
                        Mathf.Abs(rect.rect.width - 16) < .001f && Mathf.Abs(rect.rect.height - 16) < .001f
                        : rect.sizeDelta == item.Size && rect.anchoredPosition3D == item.Position,
                        "Artwork migration changed an unrelated position or did not preserve the leaf center: " + rect.name);
                }
            }
            public void RestoreLeafCenters()
            {
                foreach (var item in records)
                    if (item.Leaf) item.Rect.position += item.Center - item.Rect.TransformPoint(item.Rect.rect.center);
            }
        }
    }
}
