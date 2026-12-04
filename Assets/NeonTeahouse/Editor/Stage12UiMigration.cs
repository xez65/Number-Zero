using System;
using System.Collections.Generic;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    public static class Stage12UiMigration
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        [MenuItem("Neon Teahouse/Production UI/Apply Stage 1+2 UI Migration")]
        public static void ApplyAll()
        {
            MigrateMenuPrefab();
            MigrateSettingsPrefab();
            MigrateServicePrefab();
            MigrateNarrativePrefab();
            MigrateArchivePrefab(ProductionArchivePagesBuilder.CabinetPath);
            MigrateArchivePrefab(ProductionArchivePagesBuilder.RecapPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            MigrateScene();
            Debug.Log("Stage12UiMigration completed cleanly.");
        }

        private static void MigrateMenuPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionUtilityPagesBuilder.MenuPath);
            try
            {
                var page = root.GetComponent<FormalUtilityPage>();
                if (page == null) throw new InvalidOperationException("Missing FormalUtilityPage on Menu prefab.");
                var menuPanel = root.transform.Find("MenuPanel") as RectTransform;
                if (menuPanel != null) Place(menuPanel, 356, 32, 260, 308);
                var slots = new List<FormalUtilitySlot>(page.slots ?? Array.Empty<FormalUtilitySlot>());
                SetOrAddSlot(slots, root.transform, "title", 36, 36, 276, 28, 16);
                SetOrAddSlot(slots, root.transform, "tagline", 36, 72, 276, 32, 12);
                SetOrAddSlot(slots, root.transform, "newGame", 372, 46, 228, 34, 12);
                SetOrAddSlot(slots, root.transform, "continue", 372, 88, 228, 34, 12);
                SetOrAddSlot(slots, root.transform, "saveHint", 372, 126, 228, 26, 12);
                SetOrAddSlot(slots, root.transform, "story", 372, 162, 228, 30, 12);
                SetOrAddSlot(slots, root.transform, "cabinet", 372, 200, 228, 30, 12);
                SetOrAddSlot(slots, root.transform, "settings", 372, 238, 228, 30, 12);
                SetOrAddSlot(slots, root.transform, "quit", 372, 292, 228, 32, 12);
                page.slots = slots.ToArray();
                if (!page.Validate(out var error)) throw new InvalidOperationException(error);
                EditorUtility.SetDirty(page);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionUtilityPagesBuilder.MenuPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateSettingsPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionUtilityPagesBuilder.SettingsPath);
            try
            {
                var page = root.GetComponent<FormalUtilityPage>();
                if (page == null) throw new InvalidOperationException("Missing FormalUtilityPage on Settings prefab.");
                var slots = new List<FormalUtilitySlot>(page.slots ?? Array.Empty<FormalUtilitySlot>());
                SetOrAddSlot(slots, root.transform, "autoLabel", 336, 80, 234, 20, 12);
                SetOrAddSlot(slots, root.transform, "autoToggle", 592, 80, 20, 20, 12);
                SetOrAddSlot(slots, root.transform, "tipsLabel", 336, 104, 234, 20, 12);
                SetOrAddSlot(slots, root.transform, "tipsToggle", 592, 104, 20, 20, 12);
                SetOrAddSlot(slots, root.transform, "motionLabel", 336, 128, 234, 20, 12);
                SetOrAddSlot(slots, root.transform, "motionToggle", 592, 128, 20, 20, 12);
                SetOrAddSlot(slots, root.transform, "displayLabel", 336, 154, 136, 22, 12);
                SetOrAddSlot(slots, root.transform, "displayMode", 478, 154, 134, 22, 12);
                SetOrAddSlot(slots, root.transform, "scaleLabel", 336, 180, 136, 22, 12);
                SetOrAddSlot(slots, root.transform, "scaleMode", 478, 180, 134, 22, 12);
                SetOrAddSlot(slots, root.transform, "speedLabel", 336, 206, 136, 22, 12);
                SetOrAddSlot(slots, root.transform, "textSpeed", 478, 206, 134, 22, 12);
                SetOrAddSlot(slots, root.transform, "modeCaption", 336, 232, 276, 16, 12);
                SetOrAddSlot(slots, root.transform, "modeFrame", 336, 250, 88, 24, 12);
                SetOrAddSlot(slots, root.transform, "modeCubism", 430, 250, 88, 24, 12);
                SetOrAddSlot(slots, root.transform, "modeStatic", 524, 250, 88, 24, 12);
                SetOrAddSlot(slots, root.transform, "danger", 336, 282, 276, 18, 12);
                SetOrAddSlot(slots, root.transform, "clear", 336, 304, 276, 26, 12);
                page.slots = slots.ToArray();
                if (!page.Validate(out var error)) throw new InvalidOperationException(error);
                EditorUtility.SetDirty(page);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionUtilityPagesBuilder.SettingsPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateServicePrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionServicePageBuilder.PrefabPath);
            try
            {
                var page = root.GetComponent<FormalServicePage>();
                if (page == null) throw new InvalidOperationException("Missing FormalServicePage on Service prefab.");
                ProductionServiceToolbarBuilder.InstallOnPage(page);
                if (!page.ValidateBindings(out var error)) throw new InvalidOperationException(error);
                EditorUtility.SetDirty(page);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionServicePageBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateNarrativePrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionNarrativePageBuilder.PrefabPath);
            try
            {
                var page = root.GetComponent<FormalNarrativePage>();
                if (page == null) throw new InvalidOperationException("Missing FormalNarrativePage on Narrative prefab.");
                var header = page.Find("header");
                if (header?.rect != null) Place(header.rect, 20, 8, 368, 52);
                var title = page.Find("title");
                if (title?.rect != null) Place(title.rect, 10, 4, 348, 22);
                var subtitle = page.Find("subtitle");
                if (subtitle?.rect != null) Place(subtitle.rect, 10, 28, 286, 18);
                var meta = page.Find("meta");
                if (meta?.rect != null) Place(meta.rect, 300, 28, 58, 18);
                if (page.saveStatusBounds != null)
                {
                    var scrim = page.saveStatusBounds.GetComponent<Image>();
                    if (scrim == null) scrim = page.saveStatusBounds.gameObject.AddComponent<Image>();
                    var tint = page.theme.ink; tint.a = 0.86f;
                    scrim.color = tint; scrim.raycastTarget = false;
                }
                if (!page.Validate(out var error)) throw new InvalidOperationException(error);
                EditorUtility.SetDirty(page);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionNarrativePageBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateArchivePrefab(string prefabPath)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var page = root.GetComponent<FormalArchivePage>();
                if (page?.scroll != null)
                {
                    page.scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
                    page.scroll.verticalScrollbarSpacing = 6;
                    EditorUtility.SetDirty(page.scroll);
                    EditorUtility.SetDirty(page);
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var changed = false;
            var view = Object.FindAnyObjectByType<NeonTeahouse.UI.Day1View>(FindObjectsInactive.Include);
            if (view != null)
            {
                var blocker = view.transform.Find("ModalBlocker");
                if (blocker != null)
                {
                    var image = blocker.GetComponent<Image>();
                    if (image != null && image.color.a < 0.82f)
                    {
                        var c = image.color; c.a = 0.82f;
                        image.color = c;
                        EditorUtility.SetDirty(image);
                        changed = true;
                    }
                }
            }

            foreach (var comp in Object.FindObjectsByType<FormalUtilityPage>(FindObjectsInactive.Include))
            {
                if (comp.gameObject.scene != scene) continue;
                changed |= StripRectOverridesForNames(comp.gameObject, new HashSet<string>(StringComparer.Ordinal)
                {
                    "MenuPanel", "TitlePanel", "title", "tagline", "newGame", "continue", "saveHint",
                    "story", "cabinet", "settings", "quit",
                    "autoLabel", "autoToggle", "tipsLabel", "tipsToggle", "motionLabel", "motionToggle",
                    "displayLabel", "displayMode", "scaleLabel", "scaleMode", "speedLabel", "textSpeed",
                    "modeCaption", "modeFrame", "modeCubism", "modeStatic", "danger", "clear"
                });
            }

            foreach (var page in Object.FindObjectsByType<FormalServicePage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene) continue;
                changed |= StripRectOverridesForNames(page.gameObject, new HashSet<string>(StringComparer.Ordinal)
                {
                    "ServiceHeading", "Title", "Location", "LocationPlate", "SaveStatusBounds", "CurrentTask", "TaskScrim", "SaveStatusScrim"
                });
                var plate = page.header != null ? page.header.transform.Find("LocationPlate") : null;
                if (plate != null && plate.gameObject.activeSelf)
                {
                    plate.gameObject.SetActive(false);
                    EditorUtility.SetDirty(plate.gameObject);
                    changed = true;
                }
            }

            foreach (var page in Object.FindObjectsByType<FormalNarrativePage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene) continue;
                changed |= StripRectOverridesForNames(page.gameObject, new HashSet<string>(StringComparer.Ordinal)
                {
                    "header", "title", "subtitle", "meta", "SaveStatusBounds"
                });
            }

            foreach (var page in Object.FindObjectsByType<FormalArchivePage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene || page.scroll == null) continue;
                if (page.scroll.verticalScrollbarVisibility != ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport ||
                    !Mathf.Approximately(page.scroll.verticalScrollbarSpacing, 6f))
                {
                    page.scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
                    page.scroll.verticalScrollbarSpacing = 6;
                    EditorUtility.SetDirty(page.scroll);
                    changed = true;
                }
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static bool StripRectOverridesForNames(GameObject instanceRoot, HashSet<string> names)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(instanceRoot)) return false;
            var root = PrefabUtility.GetNearestPrefabInstanceRoot(instanceRoot);
            if (root == null) return false;
            var mods = PrefabUtility.GetPropertyModifications(root);
            if (mods == null || mods.Length == 0) return false;
            var kept = new List<PropertyModification>(mods.Length);
            var changed = false;
            foreach (var mod in mods)
            {
                var targetName = mod?.target != null ? mod.target.name : null;
                if ((mod.target is FormalUtilityPage || mod.target is FormalNarrativePage) &&
                    mod.propertyPath != null && mod.propertyPath.StartsWith("slots", StringComparison.Ordinal))
                {
                    changed = true;
                    continue;
                }
                if (!string.IsNullOrEmpty(targetName) && names.Contains(targetName) && mod.target is RectTransform)
                {
                    changed = true;
                    continue;
                }
                kept.Add(mod);
            }
            if (!changed) return false;
            PrefabUtility.SetPropertyModifications(root, kept.ToArray());
            EditorUtility.SetDirty(root);
            return true;
        }

        private static void SetOrAddSlot(List<FormalUtilitySlot> slots, Transform parent, string id, int x, int y, int w, int h, int fontSize)
        {
            var found = slots.Find(s => s != null && s.id == id);
            if (found != null && found.rect != null)
            {
                Place(found.rect, x, y, w, h);
                found.fontSize = fontSize;
                return;
            }
            var node = new GameObject(id, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            Place(rect, x, y, w, h);
            slots.Add(new FormalUtilitySlot { id = id, rect = rect, fontSize = fontSize, alignment = TextAnchor.MiddleLeft });
        }

        private static void Place(RectTransform rect, int x, int y, int w, int h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }
    }
}
