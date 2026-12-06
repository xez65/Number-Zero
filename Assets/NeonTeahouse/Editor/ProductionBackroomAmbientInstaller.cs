using System;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Idempotent installer configuring pixel-perfect sprite import settings for the updated Cyber-Chang'an
    /// backroom sprites (night narrative, dawn narrative, sitting-Taki hub, window occluder) and wiring
    /// FormalBackroomAmbientLoop onto FormalBackroomPage.prefab and Day1VerticalSlice.unity.
    /// </summary>
    public static class ProductionBackroomAmbientInstaller
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string NightNarrativePath = "Assets/NeonTeahouse/Resources/NarrativeBackgrounds/teahouse-backroom-night.png";
        private const string DawnNarrativePath = "Assets/NeonTeahouse/Resources/NarrativeBackgrounds/bg-teahouse-backroom-dawn.png";
        private const string HubNightPath = "Assets/NeonTeahouse/Resources/UI/Production/teahouse-backroom-hub-night.png";
        private const string HubOccluderPath = "Assets/NeonTeahouse/Resources/UI/Production/teahouse-backroom-hub-occluder.png";

        [MenuItem("Neon Teahouse/Production UI/Install Backroom Cyber-Chang'an Art & Ambient Loop")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before running ProductionBackroomAmbientInstaller.");

            ConfigurePixelSprite(NightNarrativePath);
            ConfigurePixelSprite(DawnNarrativePath);
            ConfigurePixelSprite(HubNightPath);
            ConfigurePixelSprite(HubOccluderPath);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var hubSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HubNightPath);
            var occluderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HubOccluderPath);
            if (hubSprite == null) throw new InvalidOperationException("Failed to load Sprite at " + HubNightPath);
            if (occluderSprite == null) throw new InvalidOperationException("Failed to load Sprite at " + HubOccluderPath);

            // 1. Update FormalBackroomPage.prefab (strip any stale missing-script stage cleanly)
            var prefabRoot = PrefabUtility.LoadPrefabContents(ProductionBackroomPagesBuilder.RoomPath);
            try
            {
                var page = prefabRoot.GetComponent<FormalBackroomPage>();
                if (page == null) throw new InvalidOperationException("FormalBackroomPage component missing on prefab.");
                for (var i = page.transform.childCount - 1; i >= 0; i--)
                {
                    var child = page.transform.GetChild(i);
                    if (string.Equals(child.name, FormalBackroomAmbientLoop.StageName, StringComparison.Ordinal))
                        Object.DestroyImmediate(child.gameObject);
                }
                ApplyToBackroomRoomPage(page, hubSprite, occluderSprite);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, ProductionBackroomPagesBuilder.RoomPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
            AssetDatabase.SaveAssets();

            // 2. Update Day1VerticalSlice.unity scene instance cleanly
            var previousScene = SceneManager.GetActiveScene().path;
            var scene = SceneManager.GetActiveScene();
            var opened = false;
            if (!scene.isLoaded || !string.Equals(scene.path, ScenePath, StringComparison.Ordinal))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                opened = true;
            }

            var updatedPages = 0;
            foreach (var page in Object.FindObjectsByType<FormalBackroomPage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene || page.kind != FormalBackroomPageKind.Room) continue;
                CleanSceneBackroomOverrides(page);
                ApplyToBackroomRoomPage(page, hubSprite, occluderSprite);
                EditorUtility.SetDirty(page.gameObject);
                updatedPages++;
            }

            if (updatedPages == 0)
                throw new InvalidOperationException("No FormalBackroomPage (Room) found in " + ScenePath);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            if (!opened && !string.IsNullOrEmpty(previousScene) && previousScene != ScenePath)
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);

            Debug.Log($"ProductionBackroomAmbientInstaller.ApplyAll completed cleanly (updated {updatedPages} scene FormalBackroomPage room instance(s)).");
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

        private static void ApplyToBackroomRoomPage(FormalBackroomPage page, Sprite hubSprite, Sprite occluderSprite)
        {
            var bgTransform = page.transform.Find("Background");
            if (bgTransform == null) throw new InvalidOperationException("FormalBackroomPage missing Background child.");
            var bgImage = bgTransform.GetComponent<Image>();
            if (bgImage == null) throw new InvalidOperationException("FormalBackroomPage Background missing Image.");

            bgImage.sprite = hubSprite;
            bgImage.color = Color.white;
            bgImage.preserveAspect = true;
            bgImage.raycastTarget = false;
            EditorUtility.SetDirty(bgImage);

            // Rebuild ambient stage cleanly only when not restricted by a prefab instance
            if (!PrefabUtility.IsPartOfPrefabInstance(page.gameObject))
            {
                var existingStage = page.transform.Find(FormalBackroomAmbientLoop.StageName);
                if (existingStage != null)
                    Object.DestroyImmediate(existingStage.gameObject);
            }

            var loop = FormalBackroomAmbientLoop.Attach(page, occluderSprite);
            if (loop == null) throw new InvalidOperationException("Failed to attach FormalBackroomAmbientLoop.");
            EditorUtility.SetDirty(loop);
            if (loop.AmbientStage != null) EditorUtility.SetDirty(loop.AmbientStage.gameObject);
        }

        private static void CleanSceneBackroomOverrides(FormalBackroomPage page)
        {
            var isPrefabInst = PrefabUtility.IsPartOfPrefabInstance(page.gameObject);
            for (var i = page.transform.childCount - 1; i >= 0; i--)
            {
                var child = page.transform.GetChild(i);
                if (!string.Equals(child.name, FormalBackroomAmbientLoop.StageName, StringComparison.Ordinal)) continue;
                if (!isPrefabInst || PrefabUtility.IsAddedGameObjectOverride(child.gameObject))
                    Object.DestroyImmediate(child.gameObject);
            }
            foreach (var tr in page.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
        }
    }
}
