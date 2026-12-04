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
    public static class CyberChanganUiMigration
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        [MenuItem("Neon Teahouse/Production UI/Apply Cyber Changan UI Migration")]
        public static void ApplyAll()
        {
            var theme = ApplyThemeAsset();
            MigrateMenuPrefab(theme);
            MigrateSettingsPrefab(theme);
            MigrateServicePrefab(theme);
            MigrateNarrativePrefab(theme);
            MigrateBackroomPrefab(ProductionBackroomPagesBuilder.RoomPath, theme, false);
            MigrateBackroomPrefab(ProductionBackroomPagesBuilder.PhonePath, theme, true);
            MigrateBackroomPrefab(ProductionBackroomPagesBuilder.NightPath, theme, false);
            MigrateArchivePrefab(ProductionArchivePagesBuilder.JournalPath, theme);
            MigrateArchivePrefab(ProductionArchivePagesBuilder.CabinetPath, theme);
            MigrateArchivePrefab(ProductionArchivePagesBuilder.RecapPath, theme);
            MigrateArchiveEntryPrefab(ProductionArchivePagesBuilder.RecipePath, theme);
            MigrateArchiveEntryPrefab(ProductionArchivePagesBuilder.TranscriptPath, theme);
            MigrateTeaGuidancePrefab(theme);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            MigrateScene();
            Debug.Log("CyberChanganUiMigration completed cleanly.");
        }

        private static GameUITheme ApplyThemeAsset()
        {
            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme == null) throw new InvalidOperationException("Missing GameUITheme at " + ProductionServicePageBuilder.ThemePath);
            theme.ink = new Color32(19, 23, 36, 255);
            theme.body = new Color32(234, 224, 200, 255);
            theme.gold = new Color32(229, 174, 88, 255);
            theme.secondary = new Color32(92, 138, 146, 255);
            theme.panel = new Color32(18, 22, 34, 235);
            theme.button = new Color32(76, 58, 54, 255);
            theme.selected = new Color32(76, 58, 54, 255);
            theme.border = new Color32(57, 110, 120, 255);
            theme.neonCyan = new Color32(66, 212, 206, 255);
            theme.neonCrimson = new Color32(232, 82, 88, 255);
            theme.woodBronze = new Color32(140, 107, 75, 255);
            theme.panelTranslucent = new Color32(18, 22, 34, 232);
            EditorUtility.SetDirty(theme);
            return theme;
        }

        private static void MigrateMenuPrefab(GameUITheme theme)
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionUtilityPagesBuilder.MenuPath);
            try
            {
                var page = root.GetComponent<FormalUtilityPage>();
                if (page == null) throw new InvalidOperationException("Missing FormalUtilityPage on Menu prefab.");
                var titlePanel = root.transform.Find("TitlePanel") as RectTransform;
                if (titlePanel != null)
                {
                    Place(titlePanel, 24, 20, 268, 76);
                    SetPanelColor(titlePanel.gameObject, theme.panelTranslucent);
                    var border = EnsureFormalBorder(titlePanel, theme);
                    border.plaque = true;
                }
                var menuPanel = root.transform.Find("MenuPanel") as RectTransform;
                if (menuPanel != null)
                {
                    SetPanelColor(menuPanel.gameObject, new Color32(16, 20, 32, 226));
                    EnsureFormalBorder(menuPanel, theme);
                }
                var slots = new List<FormalUtilitySlot>(page.slots ?? Array.Empty<FormalUtilitySlot>());
                SetOrAddSlot(slots, root.transform, "title", 36, 30, 244, 24, 16);
                SetOrAddSlot(slots, root.transform, "tagline", 36, 58, 244, 24, 12);
                page.slots = slots.ToArray();
                if (!page.Validate(out var error)) throw new InvalidOperationException(error);
                EditorUtility.SetDirty(page);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionUtilityPagesBuilder.MenuPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateSettingsPrefab(GameUITheme theme)
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionUtilityPagesBuilder.SettingsPath);
            try
            {
                var surface = root.transform.Find("SettingsSurface");
                if (surface != null)
                {
                    SetPanelColor(surface.gameObject, new Color32(18, 22, 34, 240));
                    EnsureFormalBorder(surface, theme);
                }
                foreach (var border in root.GetComponentsInChildren<FormalPixelBorder>(true))
                {
                    border.theme = theme;
                    EditorUtility.SetDirty(border);
                }
                PrefabUtility.SaveAsPrefabAsset(root, ProductionUtilityPagesBuilder.SettingsPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateServicePrefab(GameUITheme theme)
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionServicePageBuilder.PrefabPath);
            try
            {
                var page = root.GetComponent<FormalServicePage>();
                if (page == null) throw new InvalidOperationException("Missing FormalServicePage on Service prefab.");
                ProductionServiceToolbarBuilder.InstallOnPage(page);

                if (page.header != null)
                {
                    SetPanelColor(page.header, theme.panelTranslucent, false);
                    var headerBorder = EnsureFormalBorder(page.header.transform, theme);
                    headerBorder.color = theme.border;
                    Place(page.title.rectTransform, 6, 0, 304, 20);
                    Place(page.subtitle.rectTransform, 312, 0, 94, 20);
                }
                foreach (var panel in new[] { page.dialoguePanel, page.choicesPanel, page.feedbackPanel, page.teaPanel, page.observationPanel })
                {
                    if (panel == null) continue;
                    SetPanelColor(panel, theme.panelTranslucent);
                }
                if (page.observationPanel != null)
                {
                    var obsBorder = EnsureFormalBorder(page.observationPanel.transform, theme);
                    obsBorder.viewfinder = true;
                }
                var counterTop = root.transform.Find("CounterTop") as RectTransform;
                if (counterTop != null)
                {
                    SetPanelColor(counterTop.gameObject, new Color32(62, 46, 42, 255));
                    EnsureCounterAccent(counterTop, theme);
                }
                var counter = root.transform.Find("Counter") as RectTransform;
                if (counter != null) SetPanelColor(counter.gameObject, new Color32(46, 35, 34, 255));

                if (page.saveStatusBounds != null)
                {
                    var scrim = page.saveStatusBounds.Find("SaveStatusScrim");
                    if (scrim != null) SetPanelColor(scrim.gameObject, theme.panelTranslucent, false);
                }
                var taskScrim = root.transform.Find("TaskScrim");
                if (taskScrim != null) SetPanelColor(taskScrim.gameObject, theme.panelTranslucent, false);

                if (!page.ValidateBindings(out var error)) throw new InvalidOperationException(error);
                EditorUtility.SetDirty(page);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionServicePageBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateNarrativePrefab(GameUITheme theme)
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionNarrativePageBuilder.PrefabPath);
            try
            {
                var page = root.GetComponent<FormalNarrativePage>();
                if (page == null) throw new InvalidOperationException("Missing FormalNarrativePage on Narrative prefab.");
                foreach (var node in new[] { page.normalGroup, page.promptGroup })
                {
                    if (node == null) continue;
                    SetPanelColor(node, theme.panelTranslucent, false);
                }
                if (page.saveStatusBounds != null)
                    SetPanelColor(page.saveStatusBounds.gameObject, theme.panelTranslucent, false);
                if (!page.Validate(out var error)) throw new InvalidOperationException(error);
                EditorUtility.SetDirty(page);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionNarrativePageBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateBackroomPrefab(string path, GameUITheme theme, bool isPhone)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var panelColor = isPhone ? (Color)new Color32(14, 22, 32, 238) : (Color)theme.panelTranslucent;
                foreach (var name in new[] { "RoomHeader", "NightDesk", "PhoneShell", "QuietTeahouse", "monologue" })
                {
                    var child = root.transform.Find(name);
                    if (child == null) continue;
                    SetPanelColor(child.gameObject, panelColor);
                }
                foreach (var border in root.GetComponentsInChildren<FormalBackroomBorder>(true))
                {
                    border.theme = theme;
                    border.phone = isPhone;
                    EditorUtility.SetDirty(border);
                }
                if (isPhone)
                {
                    var page = root.GetComponent<FormalBackroomPage>();
                    if (page?.phoneScrollbar != null)
                    {
                        var track = page.phoneScrollbar.GetComponent<Image>();
                        if (track != null) track.color = new Color32(30, 56, 66, 255);
                        var handle = page.phoneScrollbar.targetGraphic as Image;
                        if (handle != null) handle.color = theme.neonCyan;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateArchivePrefab(string path, GameUITheme theme)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var surface = root.transform.Find("PageSurface");
                if (surface != null) SetPanelColor(surface.gameObject, new Color32(18, 22, 34, 240), false);
                foreach (var scroll in root.GetComponentsInChildren<ScrollRect>(true))
                {
                    if (scroll.viewport != null)
                        SetPanelColor(scroll.viewport.gameObject, theme.panelTranslucent, true);
                    if (scroll.verticalScrollbar != null)
                    {
                        var track = scroll.verticalScrollbar.GetComponent<Image>();
                        if (track != null) track.color = new Color32(30, 56, 66, 255);
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateArchiveEntryPrefab(string path, GameUITheme theme)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                SetPanelColor(root, theme.panelTranslucent, false);
                foreach (var border in root.GetComponentsInChildren<FormalPixelBorder>(true))
                    border.theme = theme;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateTeaGuidancePrefab(GameUITheme theme)
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionTeaGuidanceBuilder.Path);
            try
            {
                var surface = root.transform.Find("Surface");
                if (surface != null)
                {
                    SetPanelColor(surface.gameObject, new Color32(18, 22, 34, 240), true);
                    EnsureFormalBorder(surface, theme);
                }
                var viewport = surface != null ? surface.Find("Viewport") : null;
                if (viewport != null) SetPanelColor(viewport.gameObject, theme.panelTranslucent, true);
                var scrollbar = surface != null ? surface.Find("GuidanceScrollbar") : null;
                if (scrollbar != null)
                {
                    var img = scrollbar.GetComponent<Image>();
                    if (img != null) img.color = new Color32(30, 56, 66, 255);
                }
                PrefabUtility.SaveAsPrefabAsset(root, ProductionTeaGuidanceBuilder.Path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void MigrateScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var targetNames = new HashSet<string>(StringComparer.Ordinal)
            {
                "TitlePanel", "MenuPanel", "title", "tagline",
                "ServiceHeading", "Title", "Location", "Dialogue", "Responses", "CustomerFeedback",
                "TeaWorkspace", "ObservationCloseup", "CounterTop", "Counter", "CounterAccent",
                "SaveStatusScrim", "TaskScrim", "SettingsSurface", "RoomHeader", "NightDesk",
                "PhoneShell", "QuietTeahouse", "PageSurface", "Surface", "NormalDialogue", "ChoicePrompt", "monologue"
            };
            var rectTargetNames = new HashSet<string>(StringComparer.Ordinal)
            {
                "TitlePanel", "title", "tagline", "Title", "Location", "CounterAccent"
            };
            var changed = false;
            foreach (var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (comp == null || comp.gameObject.scene != scene) continue;
                if (!(comp is FormalUtilityPage || comp is FormalServicePage || comp is FormalNarrativePage ||
                      comp is FormalBackroomPage || comp is FormalArchivePage || comp is TeaGuidancePanel)) continue;
                changed |= StripOverrides(comp.gameObject, targetNames, rectTargetNames);
            }
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static bool StripOverrides(GameObject instanceRoot, HashSet<string> targetNames, HashSet<string> rectTargetNames)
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
                if (mod.target is FormalUtilityPage && mod.propertyPath != null && mod.propertyPath.StartsWith("slots", StringComparison.Ordinal))
                { changed = true; continue; }
                if (!string.IsNullOrEmpty(targetName) && targetNames.Contains(targetName) &&
                    (mod.target is Image || mod.target is FormalPixelBorder || mod.target is FormalBackroomBorder))
                { changed = true; continue; }
                if (!string.IsNullOrEmpty(targetName) && rectTargetNames.Contains(targetName) && mod.target is RectTransform)
                { changed = true; continue; }
                kept.Add(mod);
            }
            if (!changed) return false;
            PrefabUtility.SetPropertyModifications(root, kept.ToArray());
            EditorUtility.SetDirty(root);
            return true;
        }

        private static void EnsureCounterAccent(RectTransform counterTop, GameUITheme theme)
        {
            var topLine = counterTop.Find("CounterAccent") as RectTransform;
            if (topLine == null)
            {
                var node = new GameObject("CounterAccent", typeof(RectTransform), typeof(Image));
                node.transform.SetParent(counterTop, false);
                topLine = (RectTransform)node.transform;
            }
            topLine.anchorMin = new Vector2(0, 1); topLine.anchorMax = Vector2.one; topLine.pivot = new Vector2(0.5f, 1);
            topLine.anchoredPosition = Vector2.zero; topLine.sizeDelta = new Vector2(0, 1);
            var topImg = topLine.GetComponent<Image>();
            topImg.color = new Color32(156, 120, 83, 255); topImg.raycastTarget = false;

            var cyanFiber = counterTop.Find("CounterCyberFiber") as RectTransform;
            if (cyanFiber == null)
            {
                var node = new GameObject("CounterCyberFiber", typeof(RectTransform), typeof(Image));
                node.transform.SetParent(counterTop, false);
                cyanFiber = (RectTransform)node.transform;
            }
            cyanFiber.anchorMin = new Vector2(0, 1); cyanFiber.anchorMax = Vector2.one; cyanFiber.pivot = new Vector2(0.5f, 1);
            cyanFiber.anchoredPosition = new Vector2(0, -1); cyanFiber.sizeDelta = new Vector2(-12, 1);
            var cyanImg = cyanFiber.GetComponent<Image>();
            var c = (Color)theme.neonCyan; c.a = 0.34f;
            cyanImg.color = c; cyanImg.raycastTarget = false;
        }

        private static FormalPixelBorder EnsureFormalBorder(Transform parent, GameUITheme theme)
        {
            var border = parent.GetComponentInChildren<FormalPixelBorder>(true);
            if (border == null)
            {
                var node = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(FormalPixelBorder));
                node.transform.SetParent(parent, false);
                FormalUtilityPage.Fill((RectTransform)node.transform);
                border = node.GetComponent<FormalPixelBorder>();
            }
            border.theme = theme;
            border.color = theme.border;
            border.raycastTarget = false;
            EditorUtility.SetDirty(border);
            return border;
        }

        private static void SetPanelColor(GameObject node, Color tint, bool? raycastTarget = null)
        {
            var image = node.GetComponent<Image>();
            if (image == null) return;
            image.color = tint;
            if (raycastTarget.HasValue) image.raycastTarget = raycastTarget.Value;
            EditorUtility.SetDirty(image);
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
