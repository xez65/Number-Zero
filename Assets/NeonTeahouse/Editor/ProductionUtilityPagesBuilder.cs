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
            for (var i = 0; i < 5; i++)
            {
                Rect("AudioLabel" + i, page.audioLayout, 0, i * 29, 84, 24);
                Rect("AudioSlider" + i, page.audioLayout, 90, i * 29 + 3, 136, 18);
                Rect("AudioValue" + i, page.audioLayout, 232, i * 29, 46, 24);
            }
            Rect("AudioMute", page.audioLayout, 0, 152, 278, 26);
            Rect("AudioBackgroundMute", page.audioLayout, 0, 186, 278, 26);
            Rect("AudioSaveState", page.audioLayout, 0, 220, 278, 28);
            Add(slots, "legacyVolumeLabel", page.transform, 28, 84, 84, 24);
            Add(slots, "legacyVolume", page.transform, 118, 87, 136, 18);
            Add(slots, "legacyVolumeValue", page.transform, 260, 84, 46, 24);
            Add(slots, "autoLabel", page.transform, 336, 80, 234, 20);
            Add(slots, "autoToggle", page.transform, 592, 80, 20, 20);
            Add(slots, "tipsLabel", page.transform, 336, 104, 234, 20);
            Add(slots, "tipsToggle", page.transform, 592, 104, 20, 20);
            Add(slots, "motionLabel", page.transform, 336, 128, 234, 20);
            Add(slots, "motionToggle", page.transform, 592, 128, 20, 20);
            Add(slots, "displayLabel", page.transform, 336, 154, 136, 22);
            Add(slots, "displayMode", page.transform, 478, 154, 134, 22);
            Add(slots, "scaleLabel", page.transform, 336, 180, 136, 22);
            Add(slots, "scaleMode", page.transform, 478, 180, 134, 22);
            Add(slots, "speedLabel", page.transform, 336, 206, 136, 22);
            Add(slots, "textSpeed", page.transform, 478, 206, 134, 22);
            Add(slots, "modeCaption", page.transform, 336, 232, 276, 16);
            Add(slots, "modeFrame", page.transform, 336, 250, 88, 24);
            Add(slots, "modeCubism", page.transform, 430, 250, 88, 24);
            Add(slots, "modeStatic", page.transform, 524, 250, 88, 24);
            Add(slots, "danger", page.transform, 336, 282, 276, 18);
            Add(slots, "clear", page.transform, 336, 304, 276, 26);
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
