using System;
using System.IO;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    public static class ProductionTeaGuidanceBuilder
    {
        public const string Path = "Assets/NeonTeahouse/Resources/UI/Production/TeaGuidancePanel.prefab";
        [MenuItem("Neon Teahouse/Production UI/Build Tea Guidance Prefab")]
        public static void Build()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TeaGuidancePanel>(Path);
            if (existing != null)
            {
                if (!existing.Validate(out var reason)) throw new InvalidOperationException(reason);
                return;
            }
            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme?.font == null) throw new InvalidOperationException("请先配置正式 GameUITheme。");
            var root = Rect("TeaGuidancePanel", null, 0, 0, 640, 360);
            root.localScale = Vector3.one * 3;
            try
            {
                var panel = root.gameObject.AddComponent<TeaGuidancePanel>(); panel.theme = theme;
                var surface = Rect("Surface", root, 20, 20, 600, 320);
                var image = surface.gameObject.AddComponent<Image>(); image.color = theme.ink;
                Border(surface, theme);
                panel.title = Label("Title", surface, theme, "调茶手记", 16, 12, 400, 24, 16);
                panel.closeSlot = Rect("CloseSlot", surface, 504, 12, 80, 24);
                panel.tabs = new Button[3];
                var names = new[] { "当前动作", "茶材与口味", "今日线索" };
                for (var i = 0; i < 3; i++) panel.tabs[i] = Button("Tab" + i, surface, theme, names[i], 16 + i * 192, 48, 184, 28);
                var viewport = Rect("Viewport", surface, 16, 88, 568, 216);
                viewport.gameObject.AddComponent<RectMask2D>();
                var hit = viewport.gameObject.AddComponent<Image>(); hit.color = theme.ink;
                var scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = viewport; scroll.horizontal = false; scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 32;
                var content = Rect("Content", viewport, 0, 0, 556, 216);
                content.anchorMax = new Vector2(1, 1); content.sizeDelta = new Vector2(-12, 216);
                var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
                content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                panel.body = Label("Body", content, theme, "", 0, 0, 556, 216, 12);
                panel.body.horizontalOverflow = HorizontalWrapMode.Wrap; panel.body.verticalOverflow = VerticalWrapMode.Overflow;
                scroll.content = content; panel.scroll = scroll;
                panel.EnsureScrollAffordance();
                if (!panel.Validate(out var reason)) throw new InvalidOperationException(reason);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, Path);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Neon Teahouse/Production UI/Attach Tea Guidance To Loaded Scene")]
        public static void AttachToLoadedScene()
        {
            Build();
            var view = Object.FindAnyObjectByType<Day1View>(FindObjectsInactive.Include);
            var info = view != null ? view.transform.Find("InfoPanel") : null;
            if (info == null) throw new InvalidOperationException("当前场景缺少 InfoPanel。");
            if (info.GetComponentInChildren<TeaGuidancePanel>(true) == null)
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Path), info);
            var page = view.GetComponentInChildren<FormalServicePage>(true);
            if (page != null && page.teaPanel.transform.Find("TeaGuidanceButton") == null)
            {
                // Append one authored control without rebuilding the user's service layout.
                var title = page.preparationTitle.rectTransform;
                title.sizeDelta = new Vector2(92, title.sizeDelta.y);
                Button("TeaGuidanceButton", page.teaPanel.transform, page.theme, "调茶手记", 108, 4, 80, 24);
            }
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        }

        private static Button Button(string name, Transform parent, GameUITheme theme, string caption, int x, int y, int w, int h)
        {
            var node = Rect(name, parent, x, y, w, h);
            var image = node.gameObject.AddComponent<Image>(); image.color = theme.button;
            var button = node.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = colors.selectedColor = theme.gold;
            colors.pressedColor = theme.body; colors.disabledColor = theme.secondary; button.colors = colors;
            Border(node, theme);
            var label = Label("Label", node, theme, caption, 4, 2, w - 8, h - 4, 12); label.alignment = TextAnchor.MiddleCenter;
            return button;
        }
        private static Text Label(string name, Transform parent, GameUITheme theme, string caption, int x, int y, int w, int h, int size)
        {
            var label = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
            label.text = caption; label.font = theme.font; label.fontSize = size; label.color = theme.body;
            label.lineSpacing = theme.lineSpacing; label.supportRichText = false; label.raycastTarget = false;
            label.resizeTextForBestFit = false; return label;
        }
        private static void Border(RectTransform rect, GameUITheme theme)
        {
            var node = Rect("Border", rect, 0, 0, (int)rect.sizeDelta.x, (int)rect.sizeDelta.y);
            var border = node.gameObject.AddComponent<FormalPixelBorder>(); border.theme = theme; border.color = theme.border; border.raycastTarget = false;
        }
        private static RectTransform Rect(string name, Transform parent, int x, int y, int w, int h)
        {
            var node = new GameObject(name, typeof(RectTransform)); node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
    }
}
