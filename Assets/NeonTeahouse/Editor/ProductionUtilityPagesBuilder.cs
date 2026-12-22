using System.Collections.Generic;
using System.IO;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    public static class ProductionUtilityPagesBuilder
    {
        public const string MenuPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalMainMenuPage.prefab";
        public const string SettingsPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalSettingsPage.prefab";

        [MenuItem("Neon Teahouse/Production UI/Build Main Menu And Settings Prefabs")]
        public static void Build()
        {
            BuildOne(FormalUtilityPageKind.MainMenu, MenuPath);
            BuildOne(FormalUtilityPageKind.Settings, SettingsPath);
        }

        private static void BuildOne(FormalUtilityPageKind kind, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<FormalUtilityPage>(path);
            if (existing != null)
            {
                if (!existing.Validate(out var reason)) throw new System.InvalidOperationException(reason);
                return; // Never replace manual positions in an already authored page.
            }
            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme == null || theme.font == null) throw new System.InvalidOperationException("请先配置正式 GameUITheme。");
            var root = Rect(kind == FormalUtilityPageKind.MainMenu ? "FormalMainMenuPage" : "FormalSettingsPage", null, 0, 0, 640, 360);
            try
            {
                root.localScale = Vector3.one * 3;
                var page = root.gameObject.AddComponent<FormalUtilityPage>(); page.kind = kind; page.theme = theme;
                var slots = new List<FormalUtilitySlot>();
                if (kind == FormalUtilityPageKind.MainMenu) Menu(page, slots);
                else Settings(page, slots);
                page.slots = slots.ToArray();
                if (!page.Validate(out var error)) throw new System.InvalidOperationException(error);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Neon Teahouse/Production UI/Attach Main Menu And Settings To Loaded Scene")]
        public static void AttachToLoadedScene()
        {
            Build();
            var view = Object.FindAnyObjectByType<Day1View>(FindObjectsInactive.Include);
            if (view == null || view.MenuPanel == null || view.SettingsPanel == null)
                throw new System.InvalidOperationException("当前场景缺少主菜单或设置页。");
            Attach(view.MenuPanel.transform, MenuPath);
            Attach(view.SettingsPanel.transform, SettingsPath);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            // Binding happens at the normal view lifecycle, preserving all serialized originals.
        }

        private static void Attach(Transform parent, string path)
        {
            if (parent.GetComponentInChildren<FormalUtilityPage>(true) != null) return;
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
        }

        private static void Menu(FormalUtilityPage page, List<FormalUtilitySlot> slots)
        {
            var background = Rect("Teahouse", page.transform, 0, 0, 640, 360).gameObject.AddComponent<UnityEngine.UI.Image>();
            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/NeonTeahouse/Resources/NarrativeBackgrounds/bg-teahouse-current.png");
            background.color = Color.white; background.raycastTarget = false;
            Panel("TitlePanel", page.transform, page.theme, 24, 24, 300, 92);
            Panel("MenuPanel", page.transform, page.theme, 356, 32, 260, 308);
            Add(slots, "title", page.transform, 36, 36, 276, 28, 16);
            Add(slots, "tagline", page.transform, 36, 72, 276, 32);
            Add(slots, "newGame", page.transform, 372, 46, 228, 34);
            Add(slots, "continue", page.transform, 372, 88, 228, 34);
            Add(slots, "saveHint", page.transform, 372, 126, 228, 26);
            Add(slots, "story", page.transform, 372, 162, 228, 30);
            Add(slots, "cabinet", page.transform, 372, 200, 228, 30);
            Add(slots, "settings", page.transform, 372, 238, 228, 30);
            Add(slots, "quit", page.transform, 372, 292, 228, 32);
        }

        private static void Settings(FormalUtilityPage page, List<FormalUtilitySlot> slots)
        {
            Panel("SettingsSurface", page.transform, page.theme, 12, 12, 616, 336);
            Add(slots, "title", page.transform, 28, 24, 240, 28, 16);
            Add(slots, "close", page.transform, 520, 24, 96, 28);
            Label("AudioHeading", page.transform, page.theme, "声音", 28, 58, 278, 20);
            Label("PreferencesHeading", page.transform, page.theme, "阅读与显示", 336, 58, 276, 20);
            page.audioArea = Rect("AudioArea", page.transform, 28, 84, 278, 248);
            page.audioLayout = Rect("AudioLayout", page.transform, 28, 84, 278, 248);
            for (var i = 0; i < 4; i++)
            {
                Rect("AudioLabel" + i, page.audioLayout, 0, i * 32, 84, 24);
                Rect("AudioSlider" + i, page.audioLayout, 90, i * 32 + 3, 136, 18);
                Rect("AudioValue" + i, page.audioLayout, 232, i * 32, 46, 24);
            }
            Rect("AudioMute", page.audioLayout, 0, 136, 278, 26);
            Rect("AudioBackgroundMute", page.audioLayout, 0, 170, 278, 26);
            Rect("AudioSaveState", page.audioLayout, 0, 204, 278, 28);
            Add(slots, "legacyVolumeLabel", page.transform, 28, 84, 84, 24);
            Add(slots, "legacyVolume", page.transform, 118, 87, 136, 18);
            Add(slots, "legacyVolumeValue", page.transform, 260, 84, 46, 24);
            Add(slots, "autoLabel", page.transform, 336, 80, 234, 20);
            Add(slots, "autoToggle", page.transform, 592, 80, 20, 20);
            Add(slots, "tipsLabel", page.transform, 336, 104, 234, 20);
            Add(slots, "tipsToggle", page.transform, 592, 104, 20, 20);
            Add(slots, "motionLabel", page.transform, 336, 128, 234, 20);
            Add(slots, "motionToggle", page.transform, 592, 128, 20, 20);
            Add(slots, "displayLabel", page.transform, 336, 154, 62, 22);
            Add(slots, "displayMode", page.transform, 402, 154, 54, 22);
            Add(slots, "displayModeBorderless", page.transform, 460, 154, 94, 22);
            Add(slots, "displayModeWindowed", page.transform, 558, 154, 54, 22);
            Add(slots, "scaleLabel", page.transform, 336, 180, 62, 22);
            Add(slots, "scaleMode", page.transform, 402, 180, 102, 22);
            Add(slots, "scaleModePixel", page.transform, 510, 180, 102, 22);
            Add(slots, "speedLabel", page.transform, 336, 206, 136, 22);
            Add(slots, "textSpeed", page.transform, 478, 206, 134, 22);
            Add(slots, "modeCaption", page.transform, 336, 232, 276, 16);
            Add(slots, "modeFrame", page.transform, 336, 250, 88, 24);
            Add(slots, "modeCubism", page.transform, 430, 250, 88, 24);
            Add(slots, "modeStatic", page.transform, 524, 250, 88, 24);
            Add(slots, "danger", page.transform, 336, 282, 276, 18);
            Add(slots, "clear", page.transform, 336, 304, 276, 26);
        }

        [MenuItem("Neon Teahouse/Production UI/Migrate Settings Page (2026-12-22)")]
        public static void MigrateSettingsPage20261222()
        {
            var root = PrefabUtility.LoadPrefabContents(SettingsPath);
            try
            {
                var page = root.GetComponent<FormalUtilityPage>();
                if (page == null) throw new System.InvalidOperationException("FormalSettingsPage missing FormalUtilityPage component.");

                // 1. Update AudioLayout: remove AudioLabel4/Slider4/Value4, space 4 rows evenly.
                foreach (var oldName in new[] { "AudioLabel4", "AudioSlider4", "AudioValue4" })
                {
                    var oldChild = page.audioLayout.Find(oldName);
                    if (oldChild != null) Object.DestroyImmediate(oldChild.gameObject);
                }
                for (var i = 0; i < 4; i++)
                {
                    SetAudioRect(page.audioLayout, "AudioLabel" + i, 0, i * 32, 84, 24);
                    SetAudioRect(page.audioLayout, "AudioSlider" + i, 90, i * 32 + 3, 136, 18);
                    SetAudioRect(page.audioLayout, "AudioValue" + i, 232, i * 32, 46, 24);
                }
                SetAudioRect(page.audioLayout, "AudioMute", 0, 136, 278, 26);
                SetAudioRect(page.audioLayout, "AudioBackgroundMute", 0, 170, 278, 26);
                SetAudioRect(page.audioLayout, "AudioSaveState", 0, 204, 278, 28);

                // 2. Update right-column display & scale mode slots.
                var slots = new List<FormalUtilitySlot>(page.slots);
                UpsertSlot(slots, page.transform, "displayLabel", 336, 154, 62, 22);
                UpsertSlot(slots, page.transform, "displayMode", 402, 154, 54, 22);
                UpsertSlot(slots, page.transform, "displayModeBorderless", 460, 154, 94, 22);
                UpsertSlot(slots, page.transform, "displayModeWindowed", 558, 154, 54, 22);
                UpsertSlot(slots, page.transform, "scaleLabel", 336, 180, 62, 22);
                UpsertSlot(slots, page.transform, "scaleMode", 402, 180, 102, 22);
                UpsertSlot(slots, page.transform, "scaleModePixel", 510, 180, 102, 22);
                page.slots = slots.ToArray();

                if (!page.Validate(out var error)) throw new System.InvalidOperationException(error);
                PrefabUtility.SaveAsPrefabAsset(root, SettingsPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Migrated FormalSettingsPage.prefab (4 audio sliders, 3 display mode slots, 2 scale mode slots).");
        }

        public static void ImportStaticPortraits20261222()
        {
            const string folder = "Assets/NeonTeahouse/Resources/StaticPortraits";
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            var updated = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                var changed = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
                if (!importer.sRGBTexture) { importer.sRGBTexture = true; changed = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (importer.maxTextureSize != 256) { importer.maxTextureSize = 256; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (changed) { importer.SaveAndReimport(); updated++; }
            }
            Debug.Log("StaticPortraits import check complete: total=" + guids.Length + " updated=" + updated);
        }

        private static void SetAudioRect(RectTransform layout, string name, int x, int y, int w, int h)
        {
            var rect = layout.Find(name) as RectTransform;
            if (rect == null) rect = Rect(name, layout, x, y, w, h);
            else
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(x, -y);
                rect.sizeDelta = new Vector2(w, h);
            }
        }

        private static void UpsertSlot(List<FormalUtilitySlot> slots, Transform parent, string id, int x, int y, int w, int h, int fontSize = 12)
        {
            for (var i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].id == id)
                {
                    var r = slots[i].rect;
                    if (r == null) r = Rect(id, parent, x, y, w, h);
                    else
                    {
                        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
                        r.anchoredPosition = new Vector2(x, -y);
                        r.sizeDelta = new Vector2(w, h);
                    }
                    slots[i].rect = r;
                    slots[i].fontSize = fontSize;
                    return;
                }
            }
            var existing = parent.Find(id) as RectTransform;
            if (existing == null) existing = Rect(id, parent, x, y, w, h);
            else
            {
                existing.anchorMin = existing.anchorMax = existing.pivot = new Vector2(0, 1);
                existing.anchoredPosition = new Vector2(x, -y);
                existing.sizeDelta = new Vector2(w, h);
            }
            slots.Add(new FormalUtilitySlot { id = id, rect = existing, fontSize = fontSize, alignment = TextAnchor.MiddleLeft });
        }

        private static void Add(List<FormalUtilitySlot> slots, string id, Transform parent, int x, int y, int w, int h, int fontSize = 12)
        { slots.Add(new FormalUtilitySlot { id = id, rect = Rect(id, parent, x, y, w, h), fontSize = fontSize }); }

        private static void Label(string name, Transform parent, GameUITheme theme, string caption, int x, int y, int w, int h)
        {
            var text = Rect(name, parent, x, y, w, h).gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = theme.font; text.fontSize = 12; text.text = caption; text.color = theme.gold;
            text.lineSpacing = theme.lineSpacing; text.raycastTarget = false; text.supportRichText = false;
        }

        private static void Panel(string name, Transform parent, GameUITheme theme, int x, int y, int w, int h)
        {
            var node = Rect(name, parent, x, y, w, h);
            var image = node.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = theme.ink; image.raycastTarget = false;
            var borderRect = Rect("Border", node, 0, 0, w, h);
            var border = borderRect.gameObject.AddComponent<FormalPixelBorder>(); border.theme = theme; border.color = theme.border;
            border.raycastTarget = false;
            borderRect.anchorMin = Vector2.zero; borderRect.anchorMax = Vector2.one; borderRect.offsetMin = borderRect.offsetMax = Vector2.zero;
        }

        private static RectTransform Rect(string name, Transform parent, int x, int y, int width, int height)
        {
            var node = new GameObject(name, typeof(RectTransform)); if (parent != null) node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); return rect;
        }
    }
}
