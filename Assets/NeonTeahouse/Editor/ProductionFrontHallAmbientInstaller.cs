using System;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Idempotent installer configuring pixel-perfect import settings for the cleaned front-hall background
    /// and exterior rain occluder, and installing FormalTeahouseAmbientLoop (MainMenu + Service) plus
    /// FormalServiceCharacterBreathing (Service) across prefabs and Day1VerticalSlice.unity.
    /// </summary>
    public static class ProductionFrontHallAmbientInstaller
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string FrontBgPath = "Assets/NeonTeahouse/Resources/NarrativeBackgrounds/bg-teahouse-current.png";
        private const string RainOccluderPath = "Assets/NeonTeahouse/Resources/UI/Production/teahouse-front-rain-occluder.png";

        [MenuItem("Neon Teahouse/Production UI/Install Front-Hall & Main Menu Ambient Loop + Breathing")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before running ProductionFrontHallAmbientInstaller.");

            ConfigurePixelSprite(FrontBgPath);
            ConfigurePixelSprite(RainOccluderPath);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var occluderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RainOccluderPath);
            if (occluderSprite == null)
                throw new InvalidOperationException("Failed to load Sprite at " + RainOccluderPath);

            // 1. Update FormalMainMenuPage.prefab
            UpdatePrefab(ProductionUtilityPagesBuilder.MenuPath, root =>
            {
                var page = root.GetComponent<FormalUtilityPage>();
                if (page == null || page.kind != FormalUtilityPageKind.MainMenu)
                    throw new InvalidOperationException("FormalMainMenuPage missing FormalUtilityPage(MainMenu).");
                StripNamedChild(page.transform, FormalTeahouseAmbientLoop.StageName, false);
                var loop = FormalTeahouseAmbientLoop.AttachToMainMenu(page, occluderSprite);
                EditorUtility.SetDirty(loop);
                if (loop.AmbientStage != null) EditorUtility.SetDirty(loop.AmbientStage.gameObject);
            });

            // 2. Update FormalServicePage.prefab
            UpdatePrefab(ProductionServicePageBuilder.PrefabPath, root =>
            {
                var page = root.GetComponent<FormalServicePage>();
                if (page == null)
                    throw new InvalidOperationException("FormalServicePage component missing on prefab.");
                StripNamedChild(page.transform, FormalTeahouseAmbientLoop.StageName, false);
                var loop = FormalTeahouseAmbientLoop.AttachToServicePage(page, occluderSprite);
                var breathing = FormalServiceCharacterBreathing.Attach(page);
                EditorUtility.SetDirty(loop);
                if (loop.AmbientStage != null) EditorUtility.SetDirty(loop.AmbientStage.gameObject);
                EditorUtility.SetDirty(breathing);
            });
            AssetDatabase.SaveAssets();

            // 3. Update Day1VerticalSlice.unity scene instances cleanly
            var previousScene = SceneManager.GetActiveScene().path;
            var scene = SceneManager.GetActiveScene();
            var opened = false;
            if (!scene.isLoaded || !string.Equals(scene.path, ScenePath, StringComparison.Ordinal))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                opened = true;
            }

            var updatedMenus = 0;
            foreach (var page in Object.FindObjectsByType<FormalUtilityPage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene || page.kind != FormalUtilityPageKind.MainMenu) continue;
                CleanSceneOverrides(page.transform);
                var loop = FormalTeahouseAmbientLoop.AttachToMainMenu(page, occluderSprite);
                EditorUtility.SetDirty(loop);
                EditorUtility.SetDirty(page.gameObject);
                updatedMenus++;
            }

            var updatedServices = 0;
            foreach (var page in Object.FindObjectsByType<FormalServicePage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene) continue;
                CleanSceneOverrides(page.transform);
                var loop = FormalTeahouseAmbientLoop.AttachToServicePage(page, occluderSprite);
                var breathing = FormalServiceCharacterBreathing.Attach(page);
                EditorUtility.SetDirty(loop);
                EditorUtility.SetDirty(breathing);
                EditorUtility.SetDirty(page.gameObject);
                updatedServices++;
            }

            if (updatedMenus == 0 || updatedServices == 0)
                throw new InvalidOperationException($"Expected MainMenu and Service pages in {ScenePath}, got menus={updatedMenus}, services={updatedServices}.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            if (!opened && !string.IsNullOrEmpty(previousScene) && previousScene != ScenePath)
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);

            Debug.Log($"ProductionFrontHallAmbientInstaller.ApplyAll completed cleanly (menus={updatedMenus}, services={updatedServices}).");
        }

        private static void UpdatePrefab(string path, Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ConfigurePixelSprite(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing TextureImporter for " + assetPath);

            var changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f)) { importer.spritePixelsPerUnit = 100f; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }

            if (changed) importer.SaveAndReimport();
        }

        private static void StripNamedChild(Transform parent, string name, bool onlyAddedOverrides)
        {
            var isPrefabInst = PrefabUtility.IsPartOfPrefabInstance(parent.gameObject);
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                if (!string.Equals(child.name, name, StringComparison.Ordinal)) continue;
                if (!onlyAddedOverrides || !isPrefabInst || PrefabUtility.IsAddedGameObjectOverride(child.gameObject))
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void CleanSceneOverrides(Transform root)
        {
            StripNamedChild(root, FormalTeahouseAmbientLoop.StageName, onlyAddedOverrides: true);
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
        }
    }
}
