using System;
using System.IO;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    public static class ProductionVisualFixInstaller
    {
        public const string LidPath = "Assets/NeonTeahouse/Resources/UI/Production/TeaArt/cup-lid.png";
        private const string Source = "Work/ReleaseReadiness20261113/visual-fixes/sprites/cup-lid.png";

        [MenuItem("Neon Teahouse/Production UI/Apply Cup Lid And Reading Fixes")]
        public static void ApplyToLoadedScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave Play Mode before applying UI assets.");
            if (!File.Exists(Source)) throw new FileNotFoundException("Missing authored lid sprite.", Source);
            Directory.CreateDirectory(Path.GetDirectoryName(LidPath));
            File.Copy(Source, LidPath, true);
            AssetDatabase.ImportAsset(LidPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(LidPath);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64; importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 64;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
            var lid = AssetDatabase.LoadAssetAtPath<Sprite>(LidPath);
            if (lid == null || lid.rect.size != new Vector2(60,50)) throw new InvalidOperationException("The lid must keep its complete 60 x 50 canvas.");
            EditPrefab(ProductionServicePageBuilder.PrefabPath, root => ApplyService(root.GetComponent<FormalServicePage>(), lid));
            EditPrefab(ProductionTeaGuidanceBuilder.Path, root => ApplyGuide(root.GetComponent<TeaGuidancePanel>()));
            EditPrefab(ProductionArchivePagesBuilder.JournalPath, root => ApplyJournal(root.GetComponent<FormalArchivePage>()));
            var view = Object.FindAnyObjectByType<Day1View>(FindObjectsInactive.Include);
            if (view != null)
            {
                foreach (var page in view.GetComponentsInChildren<FormalServicePage>(true)) ApplyService(page, lid);
                foreach (var page in view.GetComponentsInChildren<TeaGuidancePanel>(true)) ApplyGuide(page);
                foreach (var page in view.GetComponentsInChildren<FormalArchivePage>(true)) ApplyJournal(page);
                EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Cup lid, guidance scrollbar and journal prompt space updated. The loaded scene is dirty; save it after inspection.");
        }

        private static void ApplyService(FormalServicePage page, Sprite lid)
        {
            if (!FormalTeaLidArt.Bind(page, lid)) throw new InvalidOperationException("The formal tea page is missing its bowl or lid binding.");
            page.lid.gameObject.SetActive(false);
            Record(page.lid); Record(page.lid.rectTransform); Record(page.lid.gameObject);
        }
        private static void ApplyGuide(TeaGuidancePanel page)
        {
            if (page == null) throw new InvalidOperationException("Missing installed guidance panel.");
            page.EnsureScrollAffordance();
            Record(page); Record(page.scroll); Record(page.scroll.viewport);
        }
        private static void ApplyJournal(FormalArchivePage page)
        {
            if (page == null || page.kind != FormalArchivePageKind.Journal || page.notesContent == null) return;
            var notes = page.notesContent.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            if (notes == null) return;
            notes.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            notes.verticalScrollbarSpacing = 6;
            Record(notes);
        }
        private static void Record(Object value)
        {
            EditorUtility.SetDirty(value);
            if (PrefabUtility.IsPartOfPrefabInstance(value)) PrefabUtility.RecordPrefabInstancePropertyModifications(value);
        }
        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
