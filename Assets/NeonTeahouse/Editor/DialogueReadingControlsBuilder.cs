using System.IO;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>Creates an editable, shared reading-control prefab without rebuilding any page.</summary>
    public static class DialogueReadingControlsBuilder
    {
        public const string PrefabPath = "Assets/NeonTeahouse/Resources/UI/Production/DialogueReadingControls.prefab";

        [MenuItem("Neon Teahouse/Production UI/Build Dialogue Reading Controls")]
        public static void Build()
        {
            var existing = AssetDatabase.LoadAssetAtPath<DialogueReadingControlsBar>(PrefabPath);
            if (existing != null) { Selection.activeObject = existing; return; }
            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme == null || theme.font == null) throw new System.InvalidOperationException("请先配置正式 GUI 主题和字体。");
            var root = new GameObject("DialogueReadingControls", typeof(RectTransform), typeof(DialogueReadingControlsBar));
            try
            {
                var rect = (RectTransform)root.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                rect.sizeDelta = new Vector2(200, 24);
                var bar = root.GetComponent<DialogueReadingControlsBar>();
                bar.automatic = Button(root.transform, theme, "AutomaticReading", "自动阅读", 0, 80, out bar.automaticLabel, out bar.automaticBorder);
                bar.readSkip = Button(root.transform, theme, "SkipReadText", "已读快进", 88, 112, out bar.readSkipLabel, out bar.readSkipBorder);
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root); }
        }

        [MenuItem("Neon Teahouse/Production UI/Attach Reading Controls To Formal Prefab")]
        public static void AttachToFormalPrefab()
        {
            Build();
            var root = PrefabUtility.LoadPrefabContents(ProductionServicePageBuilder.PrefabPath);
            try
            {
                var page = root.GetComponent<FormalServicePage>();
                if (page == null) throw new System.InvalidOperationException("正式营业 Prefab 缺少组件。");
                if (page.dialoguePanel.GetComponentInChildren<DialogueReadingControlsBar>(true) != null) return;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, page.dialoguePanel.transform);
                var rect = (RectTransform)instance.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                rect.anchoredPosition = new Vector2(104, 0); rect.localScale = Vector3.one;
                PrefabUtility.SaveAsPrefabAsset(root, ProductionServicePageBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static UnityEngine.UI.Button Button(Transform parent, GameUITheme theme, string name,
            string label, float left, float width, out UnityEngine.UI.Text text, out FormalPixelBorder border)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(left, 0); rect.sizeDelta = new Vector2(width, 24);
            var image = node.GetComponent<UnityEngine.UI.Image>(); image.color = Color.white;
            var button = node.GetComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = theme.ink;
            colors.disabledColor = new Color(theme.panel.r * 0.65f, theme.panel.g * 0.65f, theme.panel.b * 0.65f, 0.55f);
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
            colors.fadeDuration = .1f; button.colors = colors;
            var textNode = new GameObject("Label", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            textNode.transform.SetParent(node.transform, false);
            var textRect = (RectTransform)textNode.transform;
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(4, 2); textRect.offsetMax = new Vector2(-4, -2);
            text = textNode.GetComponent<UnityEngine.UI.Text>();
            text.text = label; text.font = theme.font; text.fontSize = theme.bodySize; text.color = theme.body;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.resizeTextForBestFit = false; text.supportRichText = false;
            var borderNode = new GameObject("Border", typeof(RectTransform), typeof(FormalPixelBorder));
            borderNode.transform.SetParent(node.transform, false);
            var borderRect = (RectTransform)borderNode.transform;
            borderRect.anchorMin = Vector2.zero; borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = borderRect.offsetMax = Vector2.zero;
            border = borderNode.GetComponent<FormalPixelBorder>(); border.theme = theme; border.raycastTarget = false;
            return button;
        }
    }
}
