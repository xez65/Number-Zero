using System;
using System.Collections.Generic;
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
    public static class ProductionBackroomPagesBuilder
    {
        public const string RoomPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalBackroomPage.prefab";
        public const string PhonePath = "Assets/NeonTeahouse/Resources/UI/Production/FormalPhonePage.prefab";
        public const string NightPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalNightTeahousePage.prefab";

        [MenuItem("Neon Teahouse/Production UI/Build Backroom Phone And Night Prefabs")]
        public static void Build()
        {
            BuildOne(FormalBackroomPageKind.Room, RoomPath);
            BuildOne(FormalBackroomPageKind.Phone, PhonePath);
            BuildOne(FormalBackroomPageKind.NightTeahouse, NightPath);
        }

        private static void BuildOne(FormalBackroomPageKind kind, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<FormalBackroomPage>(path);
            if (existing != null)
            {
                if (!existing.Validate(out var reason)) throw new InvalidOperationException(reason);
                return;
            }
            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme?.font == null) throw new InvalidOperationException("请先配置正式 GameUITheme。");
            var root = Rect(System.IO.Path.GetFileNameWithoutExtension(path), null, 0, 0, 640, 360);
            root.localScale = Vector3.one * 3;
            try
            {
                var page = root.gameObject.AddComponent<FormalBackroomPage>(); page.kind = kind; page.theme = theme;
                var slots = new List<FormalUtilitySlot>();
                if (kind == FormalBackroomPageKind.Room) Room(page, slots);
                else if (kind == FormalBackroomPageKind.Phone) Phone(page, slots);
                else Night(page, slots);
                page.slots = slots.ToArray();
                if (!page.Validate(out var reason)) throw new InvalidOperationException(reason);
                // The runtime attaches this explicit scene instance only after the retained page exists.
                root.gameObject.SetActive(false);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Neon Teahouse/Production UI/Attach Backroom Phone And Night To Loaded Scene")]
        public static void AttachToLoadedScene()
        {
            Build();
            var view = Object.FindAnyObjectByType<Day1View>(FindObjectsInactive.Include);
            if (view == null) throw new InvalidOperationException("当前场景没有 Day1View。");
            Install(view, RoomPath, FormalBackroomPageKind.Room, "formalBackroomPage");
            Install(view, PhonePath, FormalBackroomPageKind.Phone, "formalPhonePage");
            Install(view, NightPath, FormalBackroomPageKind.NightTeahouse, "formalNightPage");
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        }

        private static void Install(Day1View view, string path, FormalBackroomPageKind kind, string field)
        {
            var page = Array.Find(view.GetComponentsInChildren<FormalBackroomPage>(true), item => item.kind == kind);
            if (page == null) page = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), view.transform)).GetComponent<FormalBackroomPage>();
            var serialized = new SerializedObject(view); serialized.FindProperty(field).objectReferenceValue = page; serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Room(FormalBackroomPage page, List<FormalUtilitySlot> slots)
        {
            Background(page, "Assets/NeonTeahouse/Resources/UI/Production/teahouse-backroom-hub-night.png");
            FormalBackroomAmbientLoop.Attach(page);
            Panel("RoomHeader", page.transform, page.theme, 16, 12, 262, 56);
            Add(slots, "heading", page.transform, 28, 20, 40, 24, 16);
            Add(slots, "chapter", page.transform, 28, 46, 238, 18);
            Add(slots, "save", page.transform, 74, 20, 46, 24);
            Add(slots, "restart", page.transform, 126, 20, 80, 24);
            Add(slots, "menu", page.transform, 212, 20, 54, 24);
            Panel("NightDesk", page.transform, page.theme, 16, 76, 262, 256);
            Add(slots, "monologueSpeaker", page.transform, 28, 86, 230, 18);
            var viewport = Add(slots, "monologue", page.transform, 28, 110, 230, 62);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>(); hit.color = page.theme.ink;
            page.monologueScroll = viewport.gameObject.AddComponent<ScrollRect>();
            page.monologueScroll.viewport = viewport; page.monologueScroll.horizontal = false;
            page.monologueScroll.movementType = ScrollRect.MovementType.Clamped; page.monologueScroll.scrollSensitivity = 24;
            Add(slots, "journal", page.transform, 28, 184, 110, 28);
            Add(slots, "cabinet", page.transform, 148, 184, 118, 28);
            Add(slots, "backlog", page.transform, 28, 220, 110, 28);
            Add(slots, "phoneEntry", page.transform, 148, 220, 118, 28);
            Add(slots, "settings", page.transform, 28, 256, 110, 28);
            Add(slots, "back", page.transform, 148, 256, 118, 28);
            Add(slots, "next", page.transform, 28, 294, 238, 28);
        }

        private static void Phone(FormalBackroomPage page, List<FormalUtilitySlot> slots)
        {
            Panel("PhoneShell", page.transform, page.theme, 344, 12, 280, 336);
            Add(slots, "phoneStatus", page.transform, 356, 22, 256, 18);
            Add(slots, "phoneTitle", page.transform, 356, 44, 256, 24, 16);
            Add(slots, "phoneHomeHeading", page.transform, 356, 86, 256, 22);
            Add(slots, "phoneMessages", page.transform, 368, 122, 232, 36);
            Add(slots, "phoneForum", page.transform, 368, 178, 232, 36);
            Add(slots, "phoneNotes", page.transform, 368, 234, 232, 36);
            var feed = Add(slots, "phoneFeed", page.transform, 356, 80, 256, 220);
            page.phoneScrollbar = Scrollbar(feed, page.theme, 250, 0, 6, 220);
            Add(slots, "phoneBack", page.transform, 356, 312, 80, 26);
            Add(slots, "phoneHome", page.transform, 444, 312, 80, 26);
            Add(slots, "phoneClose", page.transform, 532, 312, 80, 26);
            var bar = Add(slots, "replyBar", page.transform, 356, 272, 256, 28);
            Add(slots, "ForumReplyBarStatus", bar, 0, 2, 152, 24);
            Add(slots, "ForumCompose", bar, 160, 0, 96, 28);
            var composer = Add(slots, "composer", page.transform, 356, 156, 256, 144);
            Add(slots, "ForumComposerHeading", composer, 6, 0, 244, 18);
            Add(slots, "ForumReplyInput", composer, 6, 22, 244, 48);
            Add(slots, "ForumReplyCounter", composer, 168, 76, 82, 18, 12, TextAnchor.UpperRight);
            Add(slots, "ForumReplyStatus", composer, 6, 76, 156, 34);
            Add(slots, "ForumReplyCancel", composer, 6, 116, 118, 24);
            Add(slots, "ForumReplySend", composer, 132, 116, 118, 24);
        }

        private static void Night(FormalBackroomPage page, List<FormalUtilitySlot> slots)
        {
            Background(page, "Assets/NeonTeahouse/Resources/NarrativeBackgrounds/bg-teahouse-current.png");
            var bg = page.transform.Find("Background")?.GetComponent<Image>();
            if (bg != null) bg.color = new Color(0.56f, 0.64f, 0.78f, 1f);
            Panel("QuietTeahouse", page.transform, page.theme, 20, 248, 600, 92);
            Add(slots, "note", page.transform, 36, 260, 440, 44, 16);
            Add(slots, "return", page.transform, 480, 302, 124, 26);
        }

        private static void Background(FormalBackroomPage page, string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Missing background: " + path);
            var image = Rect("Background", page.transform, 0, 0, 640, 360).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = Color.white; image.preserveAspect = true; image.raycastTarget = false;
        }
        private static RectTransform Add(List<FormalUtilitySlot> slots, string id, Transform parent, int x, int y, int w, int h,
            int size = 12, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var rect = Rect(id, parent, x, y, w, h);
            slots.Add(new FormalUtilitySlot { id = id, rect = rect, fontSize = size, alignment = alignment }); return rect;
        }
        private static void Panel(string name, Transform parent, GameUITheme theme, int x, int y, int w, int h)
        {
            var rect = Rect(name, parent, x, y, w, h); rect.gameObject.AddComponent<Image>().color = theme.ink;
            var border = Rect("Border", rect, 0, 0, w, h).gameObject.AddComponent<FormalBackroomBorder>();
            border.theme = theme; border.color = theme.border; border.raycastTarget = false;
        }
        private static Scrollbar Scrollbar(Transform parent, GameUITheme theme, int x, int y, int w, int h)
        {
            var root = Rect("PhoneScrollbar", parent, x, y, w, h);
            root.gameObject.AddComponent<Image>().color = theme.button;
            var handle = Rect("Handle", root, 0, 0, w, h).gameObject.AddComponent<Image>(); handle.color = theme.secondary;
            FormalUtilityPage.Fill(handle.rectTransform);
            var bar = root.gameObject.AddComponent<Scrollbar>(); bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle; bar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            bar.transition = Selectable.Transition.None; return bar;
        }
        private static RectTransform Rect(string name, Transform parent, int x, int y, int w, int h)
        {
            var node = new GameObject(name, typeof(RectTransform)); node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
    }
}
