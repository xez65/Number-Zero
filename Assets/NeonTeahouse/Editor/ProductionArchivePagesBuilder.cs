using System.Collections.Generic;
using System.IO;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    public static class ProductionArchivePagesBuilder
    {
        public const string JournalPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalJournalPage.prefab";
        public const string CabinetPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalCabinetPage.prefab";
        public const string RecapPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalRecapPage.prefab";
        public const string RecipePath = "Assets/NeonTeahouse/Resources/UI/Production/FormalRecipeEntry.prefab";
        public const string TranscriptPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalTranscriptEntry.prefab";

        [MenuItem("Neon Teahouse/Production UI/Build Journal Cabinet And Recap Prefabs")]
        public static void Build()
        {
            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme == null || theme.font == null) throw new System.InvalidOperationException("请先配置正式 GameUITheme。");
            BuildEntry(RecipePath, theme, true); BuildEntry(TranscriptPath, theme, false);
            BuildPage(JournalPath, theme, FormalArchivePageKind.Journal);
            BuildPage(CabinetPath, theme, FormalArchivePageKind.Cabinet);
            BuildPage(RecapPath, theme, FormalArchivePageKind.Recap);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Neon Teahouse/Production UI/Attach Journal Cabinet And Recap To Loaded Scene")]
        public static void AttachToLoadedScene()
        {
            Build();
            var view = Object.FindAnyObjectByType<Day1View>(FindObjectsInactive.Include);
            if (view == null) throw new System.InvalidOperationException("当前场景缺少 Day1View。");
            Attach(view.BackroomPanel.transform, JournalPath); Attach(view.CabinetPanel.transform, CabinetPath); Attach(view.StoryPanel.transform, RecapPath);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        }

        private static void Attach(Transform parent, string path)
        {
            if (parent.GetComponentInChildren<FormalArchivePage>(true) != null) return;
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
        }

        private static void BuildPage(string path, GameUITheme theme, FormalArchivePageKind kind)
        {
            var existing = AssetDatabase.LoadAssetAtPath<FormalArchivePage>(path);
            if (existing != null) { if (!existing.Validate(out var reason)) throw new System.InvalidOperationException(reason); return; }
            var root = Rect("Formal" + kind + "Page", null, 0, 0, 640, 360);
            try
            {
                root.localScale = Vector3.one * 3;
                var page = root.gameObject.AddComponent<FormalArchivePage>(); page.kind = kind; page.theme = theme;
                Surface("PageSurface", root, theme, 12, 12, 616, 336);
                var slots = new List<FormalUtilitySlot>();
                Slot(slots, "title", root, 28, 22, 464, 28, 16);
                Slot(slots, "back", root, 516, 24, 100, 28);
                if (kind == FormalArchivePageKind.Journal)
                {
                    var notes = Scroll("NightNotes", root, theme, 28, 62, 180, 232);
                    page.notesContent = Rect("NightNotesContent", notes.viewport, 0, 0, 168, 232);
                    TopStretch(page.notesContent); notes.content = page.notesContent;
                    Stack(page.notesContent, 0, 12);
                    notes.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
                    notes.verticalScrollbarSpacing = 6;
                    page.scroll = Scroll("JournalWriting", root, theme, 224, 62, 392, 232);
                    Border(page.scroll.transform, theme);
                    Slot(slots, "status", root, 28, 298, 456, 18);
                    Slot(slots, "count", root, 496, 298, 120, 18, 12, TextAnchor.MiddleRight);
                    Slot(slots, "cabinet", root, 28, 320, 180, 24);
                    Slot(slots, "save", root, 224, 320, 180, 24);
                    Slot(slots, "end", root, 416, 320, 200, 24);
                    Slot(slots, "gate", root, 416, 320, 200, 24);
                }
                else
                {
                    if (kind == FormalArchivePageKind.Cabinet) Slot(slots, "summary", root, 28, 58, 588, 32);
                    page.scroll = Scroll(kind + "Scroll", root, theme, 28, kind == FormalArchivePageKind.Cabinet ? 96 : 64, 588, kind == FormalArchivePageKind.Cabinet ? 232 : 264);
                    page.entryTemplate = AssetDatabase.LoadAssetAtPath<FormalArchiveEntry>(kind == FormalArchivePageKind.Cabinet ? RecipePath : TranscriptPath);
                }
                page.slots = slots.ToArray();
                if (!page.Validate(out var error)) throw new System.InvalidOperationException(error);
                Directory.CreateDirectory(Path.GetDirectoryName(path)); PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static void BuildEntry(string path, GameUITheme theme, bool recipe)
        {
            var existing = AssetDatabase.LoadAssetAtPath<FormalArchiveEntry>(path);
            if (existing != null) { if (!existing.Validate()) throw new System.InvalidOperationException("列表条目引用不完整：" + path); return; }
            var root = Rect(recipe ? "FormalRecipeEntry" : "FormalTranscriptEntry", null, 0, 0, 576, 100);
            try
            {
                var page = root.gameObject.AddComponent<FormalArchiveEntry>();
                var image = root.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = theme.ink; image.raycastTarget = false;
                var row = root.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                row.padding = new RectOffset(10, 10, 10, 10); row.spacing = 12;
                row.childAlignment = TextAnchor.UpperLeft; row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = false; row.childForceExpandHeight = false;
                if (recipe)
                {
                    var art = Rect("RecipeArt", root, 0, 0, 64, 64);
                    page.art = art.gameObject.AddComponent<UnityEngine.UI.Image>(); page.art.raycastTarget = false; page.art.preserveAspect = true;
                    var artLayout = art.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                    artLayout.minWidth = artLayout.preferredWidth = 64; artLayout.minHeight = artLayout.preferredHeight = 64;
                }
                var textArea = Rect("Text", root, 0, 0, recipe ? 480 : 556, 100);
                var layout = textArea.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                layout.spacing = 6; layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
                var flexible = textArea.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); flexible.minWidth = 0; flexible.flexibleWidth = 1;
                page.title = Label(recipe ? "RecipeTitle" : "TranscriptTitle", textArea, theme, 16);
                page.body = Label(recipe ? "RecipeDesc" : "TranscriptBody", textArea, theme, 12);
                page.ingredients = Label(recipe ? "RecipeIngredient" : "StoryEntryClue", textArea, theme, 12);
                page.brewMeta = Label("RecipeBrewMeta", textArea, theme, 12);
                page.effects = Label("RecipeEffectChip", textArea, theme, 12);
                Border(root, theme);
                Directory.CreateDirectory(Path.GetDirectoryName(path)); PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static UnityEngine.UI.ScrollRect Scroll(string name, Transform parent, GameUITheme theme, int x, int y, int w, int h)
        {
            var root = Rect(name, parent, x, y, w, h);
            var scroll = root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            var viewport = Rect("Viewport", root, 0, 0, w - 12, h);
            viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero; viewport.offsetMax = new Vector2(-12, 0);
            var surface = viewport.gameObject.AddComponent<UnityEngine.UI.Image>(); surface.color = theme.ink; surface.raycastTarget = true;
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            scroll.viewport = viewport; scroll.horizontal = false; scroll.vertical = true;
            scroll.scrollSensitivity = 24; scroll.inertia = false; scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            var barRect = Rect("Scrollbar", root, w - 6, 0, 6, h);
            barRect.anchorMin = new Vector2(1, 0); barRect.anchorMax = Vector2.one; barRect.pivot = Vector2.one;
            barRect.anchoredPosition = Vector2.zero; barRect.sizeDelta = new Vector2(6, 0);
            var track = barRect.gameObject.AddComponent<UnityEngine.UI.Image>(); track.color = theme.button;
            var bar = barRect.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
            var sliding = Rect("SlidingArea", barRect, 0, 0, 6, h); FormalUtilityPage.Fill(sliding);
            var handle = Rect("Handle", sliding, 0, 0, 6, 32);
            var handleImage = handle.gameObject.AddComponent<UnityEngine.UI.Image>(); handleImage.color = theme.gold;
            bar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop; bar.handleRect = handle; bar.targetGraphic = handleImage;
            bar.transition = UnityEngine.UI.Selectable.Transition.None;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = 6;
            return scroll;
        }

        private static void Stack(RectTransform rect, int padding, int gap)
        {
            var layout = rect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding); layout.spacing = gap;
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fitter = rect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>(); fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        }

        private static UnityEngine.UI.Text Label(string name, Transform parent, GameUITheme theme, int size)
        {
            var rect = Rect(name, parent, 0, 0, 400, 16);
            var text = rect.gameObject.AddComponent<UnityEngine.UI.Text>(); text.font = theme.font; text.fontSize = size;
            text.color = theme.body; text.lineSpacing = theme.lineSpacing; text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false; text.alignment = TextAnchor.UpperLeft; return text;
        }

        private static void Surface(string name, Transform parent, GameUITheme theme, int x, int y, int w, int h)
        {
            var root = Rect(name, parent, x, y, w, h);
            var image = root.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = theme.ink; image.raycastTarget = false;
            Border(root, theme);
        }

        private static void Border(Transform parent, GameUITheme theme)
        {
            var node = Rect("Border", parent, 0, 0, 1, 1); FormalUtilityPage.Fill(node);
            var ignore = node.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); ignore.ignoreLayout = true;
            var border = node.gameObject.AddComponent<FormalPixelBorder>(); border.theme = theme; border.raycastTarget = false;
        }

        private static void Slot(List<FormalUtilitySlot> slots, string id, Transform parent, int x, int y, int w, int h, int size = 12, TextAnchor align = TextAnchor.MiddleLeft)
        { slots.Add(new FormalUtilitySlot { id = id, rect = Rect(id, parent, x, y, w, h), fontSize = size, alignment = align }); }
        private static void TopStretch(RectTransform rect)
        { rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1); rect.anchoredPosition = Vector2.zero; rect.sizeDelta = Vector2.zero; }
        private static RectTransform Rect(string name, Transform parent, int x, int y, int w, int h)
        {
            var root = new GameObject(name, typeof(RectTransform)); if (parent != null) root.transform.SetParent(parent, false);
            var rect = (RectTransform)root.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
    }
}
