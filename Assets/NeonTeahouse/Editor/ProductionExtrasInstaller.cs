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
    /// <summary>
    /// Builds and installs the Item 3 production extras:
    /// 1) FormalQujiangAmbientLoop attached to FormalNarrativePage prefab and formal scene;
    /// 2) FormalStaffRollPage prefab with user-approved credits and closing words;
    /// 3) FormalGalleryCard &amp; FormalGalleryPage prefabs for unlocked CG &amp; cutscene replay;
    /// 4) FormalCampaignSummary updated with 4 navigation buttons (回到主菜单 / 画廊鉴赏 / 演职员表 / 剧情回顾);
    /// 5) FormalMainMenuPage updated with optional gallery slot (画廊鉴赏) without overlap;
    /// 6) FormalStaffRollPage &amp; FormalGalleryPage wired cleanly into Day1VerticalSlice.unity.
    /// </summary>
    public static class ProductionExtrasInstaller
    {
        public const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        public const string StaffRollPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalStaffRollPage.prefab";
        public const string GalleryCardPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalGalleryCard.prefab";
        public const string GalleryPagePath = "Assets/NeonTeahouse/Resources/UI/Production/FormalGalleryPage.prefab";

        [MenuItem("Neon Teahouse/Production UI/Install Qujiang Ambient, Staff Roll And Gallery")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请先退出播放模式再执行安装。");

            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme == null || theme.font == null)
                throw new InvalidOperationException("缺少正式主题或字体：" + ProductionServicePageBuilder.ThemePath);

            BuildStaffRollPrefab(theme);
            var cardPrefab = BuildGalleryCardPrefab(theme);
            BuildGalleryPagePrefab(theme, cardPrefab);
            UpdateCampaignSummaryPrefab(theme);
            UpdateMainMenuPrefab();
            UpdateNarrativePagePrefab();
            AttachToFormalScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("ProductionExtrasInstaller.Install completed: FormalQujiangAmbientLoop, FormalStaffRollPage, FormalGalleryPage, and 4-button FormalCampaignSummary installed cleanly.");
        }

        private static void BuildStaffRollPrefab(GameUITheme theme)
        {
            var root = Rect("FormalStaffRollPage", null, 0, 0, 640, 360);
            root.localScale = Vector3.one * 3f;
            try
            {
                var page = root.gameObject.AddComponent<FormalStaffRollPage>();
                page.theme = theme;

                // Full-screen ink-lacquer surface with 16-bit copper stepped border
                var backdrop = Rect("Surface", root, 0, 0, 640, 360);
                FormalUtilityPage.Fill(backdrop);
                var bgImg = backdrop.gameObject.AddComponent<Image>();
                bgImg.color = theme.ink;
                bgImg.raycastTarget = true;
                AddBorder(backdrop, theme, FormalButtonTier.Secondary);

                // Inner frame panel (12px margin)
                var frame = Rect("InnerFrame", root, 12, 12, 616, 336);
                var frameImg = frame.gameObject.AddComponent<Image>();
                frameImg.color = theme.panel;
                frameImg.raycastTarget = false;
                AddBorder(frame, theme, FormalButtonTier.Secondary);

                // Top header bar (single-line boxed title <= 13px)
                page.headingText = CreateText("Heading", root, theme, "演职人员表", 28, 18, 420, 24, 13, TextAnchor.MiddleLeft, theme.gold);
                page.backButton = CreateButton("BackButton", root, theme, "返回汇总", 504, 18, 108, 24, FormalButtonTier.UtilityChip, out _);

                // Subtle copper header divider
                AddDivider(root, theme, 28, 46, 584, 1);

                // Scrollable credits viewport
                page.scroll = CreateScroll(root, theme, "CreditsScroll", 28, 52, 584, 258);
                var content = Rect("CreditsContent", page.scroll.viewport, 0, 0, 568, 258);
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;
                page.scroll.content = content;

                var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(24, 24, 34, 48);
                vlg.spacing = 10;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
                var csf = content.gameObject.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                // Title block
                AddCreditLine(content, theme, "GameTitle", "代号零  长安茶忆录", 16, theme.gold, 26);
                AddCreditLine(content, theme, "GameSubtitle", "灯火长安", 12, theme.neonCyan, 20);
                AddCreditDivider(content, theme, 180);

                // Verbatim user-approved credits
                AddCreditLine(content, theme, "SectionCast", "演职人员表", 13, theme.gold, 24);
                AddCreditLine(content, theme, "CreditProducer", "总制作人：无影手爱音，Kirarin，Gemini4 Neon", 12, theme.body, 22);
                AddCreditLine(content, theme, "CreditCreative", "创意指导：sioo，Kirarin，哈吉拉克上的岸古", 12, theme.body, 22);
                AddCreditLine(content, theme, "CreditTech", "技术指导：Kirarin", 12, theme.body, 22);
                AddCreditLine(content, theme, "CreditVoice", "配音素材：北风的猫", 12, theme.body, 22);
                AddCreditLine(content, theme, "CreditFeedback", "意见指导：八十八幡海铃铃，Kirarin，奈绪绪 Sama 等若干位群友", 12, theme.body, 24);

                AddCreditDivider(content, theme, 140);

                // Technical & tool acknowledgments
                AddCreditLine(content, theme, "SectionTools", "技术与工具致谢", 12, theme.gold, 22);
                AddCreditLine(content, theme, "ToolUnity", "引擎与渲染：Unity 6000.5.8f1 · Universal Render Pipeline", 11, theme.secondary, 18);
                AddCreditLine(content, theme, "ToolLive2D", "立绘与过场：Live2D Cubism SDK · Remotion", 11, theme.secondary, 18);
                AddCreditLine(content, theme, "ToolVoice", "本地语音合成：GPT-SoVITS v4", 11, theme.secondary, 18);
                AddCreditLine(content, theme, "ToolFonts", "字体支持：Noto Serif SC · 像素点阵字库", 11, theme.secondary, 18);

                AddCreditDivider(content, theme, 140);

                // Dynamic ending epigraph
                page.endingNoteText = AddCreditLine(content, theme, "EndingNote", "四日之后 · 终南茶舍的灯火依旧长明。", 12, theme.gold, 38);

                // Spacer before final thanks
                AddSpacer(content, 10);

                // Verbatim user closing message
                AddCreditLine(content, theme, "ClosingZh", "谢谢你游玩我的游戏，愿意给我宝贵的时间", 13, theme.IvoryColor, 26);
                AddCreditLine(content, theme, "ClosingEn", "Thanks for playing!", 13, theme.gold, 26);

                // Bottom controls bar
                AddDivider(root, theme, 28, 314, 584, 1);
                page.pauseButton = CreateButton("PauseCredits", root, theme, "暂停", 28, 320, 88, 22, FormalButtonTier.UtilityChip, out page.pauseLabelText);
                page.speedButton = CreateButton("SpeedCredits", root, theme, "常速", 124, 320, 88, 22, FormalButtonTier.UtilityChip, out page.speedLabelText);
                CreateText("CreditsHint", root, theme, "滚轮可手动翻阅 · Esc 返回", 360, 320, 252, 22, 11, TextAnchor.MiddleRight, theme.secondary);

                if (!page.Validate(out var err))
                    throw new InvalidOperationException(err);

                root.gameObject.SetActive(false);
                Directory.CreateDirectory(Path.GetDirectoryName(StaffRollPath));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, StaffRollPath);
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
            }
        }

        private static FormalGalleryCard BuildGalleryCardPrefab(GameUITheme theme)
        {
            var root = Rect("FormalGalleryCard", null, 0, 0, 276, 84);
            try
            {
                var card = root.gameObject.AddComponent<FormalGalleryCard>();
                var bg = root.gameObject.AddComponent<Image>();
                bg.color = Color.white;
                var btn = root.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.transition = Selectable.Transition.ColorTint;
                var colors = btn.colors;
                colors.normalColor = theme.ButtonIdleColor;
                colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
                colors.disabledColor = theme.panel;
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.08f;
                btn.colors = colors;
                card.button = btn;

                // Left 16:9 thumbnail box (112x63)
                var thumbBox = Rect("ThumbFrame", root, 8, 10, 112, 64);
                var thumbBg = thumbBox.gameObject.AddComponent<Image>();
                thumbBg.color = theme.ink;
                thumbBg.raycastTarget = false;

                var thumbRect = Rect("Thumbnail", thumbBox, 2, 2, 108, 60);
                var thumbImg = thumbRect.gameObject.AddComponent<Image>();
                thumbImg.color = Color.white;
                thumbImg.preserveAspect = true;
                thumbImg.raycastTarget = false;
                card.thumbnail = thumbImg;

                card.lockBadge = CreateText("LockBadge", thumbBox, theme, "未解锁", 4, 20, 104, 24, 11, TextAnchor.MiddleCenter, theme.secondary);
                AddBorder(thumbBox, theme, FormalButtonTier.UtilityChip);

                // Right text column
                card.categoryLabel = CreateText("Category", root, theme, "过场动画", 128, 9, 140, 16, 11, TextAnchor.MiddleLeft, theme.gold);
                card.titleLabel = CreateText("Title", root, theme, "标题", 128, 27, 140, 32, 12, TextAnchor.UpperLeft, theme.body);
                card.titleLabel.verticalOverflow = VerticalWrapMode.Truncate;
                card.statusLabel = CreateText("Status", root, theme, "点击全屏播放动画", 128, 61, 140, 16, 11, TextAnchor.MiddleLeft, theme.secondary);

                card.border = AddBorder(root, theme, FormalButtonTier.Secondary);

                if (!card.Validate())
                    throw new InvalidOperationException("FormalGalleryCard 预制体引用不完整。");

                Directory.CreateDirectory(Path.GetDirectoryName(GalleryCardPath));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, GalleryCardPath);
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
            }
            return AssetDatabase.LoadAssetAtPath<FormalGalleryCard>(GalleryCardPath);
        }

        private static void BuildGalleryPagePrefab(GameUITheme theme, FormalGalleryCard cardTemplate)
        {
            var root = Rect("FormalGalleryPage", null, 0, 0, 640, 360);
            root.localScale = Vector3.one * 3f;
            try
            {
                var page = root.gameObject.AddComponent<FormalGalleryPage>();
                page.theme = theme;
                page.cardTemplate = cardTemplate;

                var backdrop = Rect("Surface", root, 0, 0, 640, 360);
                FormalUtilityPage.Fill(backdrop);
                var bgImg = backdrop.gameObject.AddComponent<Image>();
                bgImg.color = theme.ink;
                bgImg.raycastTarget = true;
                AddBorder(backdrop, theme, FormalButtonTier.Secondary);

                var frame = Rect("InnerFrame", root, 12, 12, 616, 336);
                var frameImg = frame.gameObject.AddComponent<Image>();
                frameImg.color = theme.panel;
                frameImg.raycastTarget = false;
                AddBorder(frame, theme, FormalButtonTier.Secondary);

                // Top bar
                page.headingText = CreateText("Heading", root, theme, "画廊鉴赏", 28, 18, 210, 24, 13, TextAnchor.MiddleLeft, theme.gold);
                page.progressText = CreateText("Progress", root, theme, "已解锁 0 / 0", 244, 18, 244, 24, 12, TextAnchor.MiddleRight, theme.neonCyan);
                page.backButton = CreateButton("BackButton", root, theme, "返回", 500, 18, 112, 24, FormalButtonTier.UtilityChip, out _);

                // Filter tabs
                page.tabAllButton = CreateButton("TabAll", root, theme, "全部", 28, 48, 86, 22, FormalButtonTier.Secondary, out _);
                page.tabVideosButton = CreateButton("TabVideos", root, theme, "过场动画", 122, 48, 96, 22, FormalButtonTier.Secondary, out _);
                page.tabIllustrationsButton = CreateButton("TabIllustrations", root, theme, "事件插画", 226, 48, 96, 22, FormalButtonTier.Secondary, out _);
                CreateText("GalleryHint", root, theme, "点击已解锁条目全屏回看 · Esc 返回", 334, 48, 278, 22, 11, TextAnchor.MiddleRight, theme.secondary);

                // 2-column scrollable grid
                page.scroll = CreateScroll(root, theme, "GalleryScroll", 28, 76, 584, 264);
                var gridRect = Rect("GalleryGrid", page.scroll.viewport, 0, 0, 568, 264);
                gridRect.anchorMin = new Vector2(0f, 1f);
                gridRect.anchorMax = new Vector2(1f, 1f);
                gridRect.pivot = new Vector2(0.5f, 1f);
                gridRect.anchoredPosition = Vector2.zero;
                gridRect.sizeDelta = Vector2.zero;
                page.scroll.content = gridRect;
                page.gridContent = gridRect;

                var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
                grid.padding = new RectOffset(2, 2, 2, 8);
                grid.cellSize = new Vector2(276f, 84f);
                grid.spacing = new Vector2(10f, 8f);
                grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                grid.childAlignment = TextAnchor.UpperLeft;
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 2;

                var fitter = gridRect.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                page.emptyHintText = CreateText("EmptyHint", root, theme, "", 28, 176, 584, 28, 12, TextAnchor.MiddleCenter, theme.secondary);
                page.emptyHintText.gameObject.SetActive(false);

                if (!page.Validate(out var err))
                    throw new InvalidOperationException(err);

                root.gameObject.SetActive(false);
                Directory.CreateDirectory(Path.GetDirectoryName(GalleryPagePath));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, GalleryPagePath);
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
            }
        }

        private static void UpdateCampaignSummaryPrefab(GameUITheme theme)
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionFinalUiBuilder.SummaryPath);
            try
            {
                var page = root.GetComponent<FormalFinalUiPage>();
                if (page == null) throw new InvalidOperationException("FormalCampaignSummary 缺少 FormalFinalUiPage。");

                // 4 evenly spaced bottom navigation buttons across x=28..612 (584px):
                // [回到主菜单 28..166] [画廊鉴赏 176..314] [演职员表 324..462] [剧情回顾 472..612]
                SetButtonRect(page.menu, 28, 310, 138, 28);
                SetButtonRect(page.recap, 472, 310, 140, 28);

                var existingGallery = root.transform.Find("SummaryGallery");
                if (existingGallery != null)
                {
                    page.gallery = existingGallery.GetComponent<Button>();
                    SetButtonRect(page.gallery, 176, 310, 138, 28);
                }
                else
                {
                    page.gallery = CreateButton("SummaryGallery", root.transform, theme, "画廊鉴赏", 176, 310, 138, 28, FormalButtonTier.Secondary, out _);
                }

                var existingCredits = root.transform.Find("SummaryCredits");
                if (existingCredits != null)
                {
                    page.credits = existingCredits.GetComponent<Button>();
                    SetButtonRect(page.credits, 324, 310, 138, 28);
                }
                else
                {
                    page.credits = CreateButton("SummaryCredits", root.transform, theme, "演职员表", 324, 310, 138, 28, FormalButtonTier.Secondary, out _);
                }

                if (!page.Validate(out var err))
                    throw new InvalidOperationException(err);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionFinalUiBuilder.SummaryPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateMainMenuPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionUtilityPagesBuilder.MenuPath);
            try
            {
                var page = root.GetComponent<FormalUtilityPage>();
                if (page == null) throw new InvalidOperationException("FormalMainMenuPage 缺少 FormalUtilityPage。");

                // Match the authored MenuPanel inner column (newGame x=394, w=208 inside MenuPanel x=380..616, y=42..318)
                var refSlot = page.Find("newGame");
                var colX = refSlot != null && refSlot.rect != null ? Mathf.RoundToInt(refSlot.rect.anchoredPosition.x) : 394;
                var colW = refSlot != null && refSlot.rect != null ? Mathf.RoundToInt(refSlot.rect.sizeDelta.x) : 208;

                // Cleanly space the 5 lower buttons below MenuDivider (y=150) inside MenuPanel (y<=318) without overhang or overlap
                SetSlotRect(page, "story", colX, 156, colW, 25);
                SetSlotRect(page, "cabinet", colX, 216, colW, 25);
                SetSlotRect(page, "settings", colX, 246, colW, 25);
                SetSlotRect(page, "quit", colX, 280, colW, 26);

                var gallerySlot = page.Find("gallery");
                if (gallerySlot == null)
                {
                    var rect = Rect("gallery", page.transform, colX, 186, colW, 25);
                    var list = new List<FormalUtilitySlot>(page.slots);
                    list.Add(new FormalUtilitySlot { id = "gallery", rect = rect, fontSize = 12, alignment = TextAnchor.MiddleCenter });
                    page.slots = list.ToArray();
                }
                else
                {
                    SetSlotRect(page, "gallery", colX, 186, colW, 25);
                    gallerySlot.alignment = TextAnchor.MiddleCenter;
                }

                if (!page.Validate(out var err))
                    throw new InvalidOperationException(err);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionUtilityPagesBuilder.MenuPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateNarrativePagePrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionNarrativePageBuilder.PrefabPath);
            try
            {
                var page = root.GetComponent<FormalNarrativePage>();
                if (page == null) throw new InvalidOperationException("FormalNarrativePage 缺少组件。");
                FormalQujiangAmbientLoop.AttachToNarrativePage(page);
                PrefabUtility.SaveAsPrefabAsset(root, ProductionNarrativePageBuilder.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AttachToFormalScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var view = Object.FindAnyObjectByType<Day1View>(FindObjectsInactive.Include);
            if (view == null) throw new InvalidOperationException("正式场景缺少 Day1View：" + ScenePath);

            // 1. Attach FormalQujiangAmbientLoop on scene's FormalNarrativePage instance if needed
            var narrativePage = view.GetComponentInChildren<FormalNarrativePage>(true);
            if (narrativePage != null)
                FormalQujiangAmbientLoop.AttachToNarrativePage(narrativePage);

            // 2. Attach FormalStaffRollPage & FormalGalleryPage prefabs under Day1View
            var staffRoll = view.GetComponentInChildren<FormalStaffRollPage>(true);
            if (staffRoll == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StaffRollPath);
                staffRoll = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, view.transform)).GetComponent<FormalStaffRollPage>();
            }
            staffRoll.gameObject.SetActive(false);

            var gallery = view.GetComponentInChildren<FormalGalleryPage>(true);
            if (gallery == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GalleryPagePath);
                gallery = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, view.transform)).GetComponent<FormalGalleryPage>();
            }
            gallery.gameObject.SetActive(false);

            // Keep NoticePanel last
            if (view.NoticePanel != null)
                view.NoticePanel.transform.SetAsLastSibling();

            var serialized = new SerializedObject(view);
            serialized.FindProperty("formalStaffRollPage").objectReferenceValue = staffRoll;
            serialized.FindProperty("formalGalleryPage").objectReferenceValue = gallery;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("保存正式场景失败：" + ScenePath);
        }

        private static void SetButtonRect(Button button, int x, int y, int w, int h)
        {
            if (button == null) return;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static void SetSlotRect(FormalUtilityPage page, string id, int x, int y, int w, int h)
        {
            var slot = page.Find(id);
            if (slot == null || slot.rect == null) return;
            slot.rect.anchorMin = slot.rect.anchorMax = slot.rect.pivot = new Vector2(0f, 1f);
            slot.rect.anchoredPosition = new Vector2(x, -y);
            slot.rect.sizeDelta = new Vector2(w, h);
        }

        private static ScrollRect CreateScroll(Transform parent, GameUITheme theme, string name, int x, int y, int w, int h)
        {
            var root = Rect(name, parent, x, y, w, h);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", root, 0, 0, w - 12, h);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = new Vector2(-12f, 0f);
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = theme.ink;
            vpImg.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 24f;
            scroll.inertia = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var barRect = Rect("Scrollbar", root, w - 6, 0, 6, h);
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = Vector2.one;
            barRect.pivot = Vector2.one;
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(6f, 0f);
            var track = barRect.gameObject.AddComponent<Image>();
            track.color = theme.button;
            var bar = barRect.gameObject.AddComponent<Scrollbar>();
            var sliding = Rect("SlidingArea", barRect, 0, 0, 6, h);
            FormalUtilityPage.Fill(sliding);
            var handle = Rect("Handle", sliding, 0, 0, 6, 32);
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = theme.gold;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.targetGraphic = handleImg;
            bar.transition = Selectable.Transition.None;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = 6f;
            return scroll;
        }

        private static Text CreateText(string name, Transform parent, GameUITheme theme, string value, int x, int y, int w, int h, int size, TextAnchor align, Color color)
        {
            var rect = Rect(name, parent, x, y, w, h);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = theme.font;
            text.fontSize = size;
            text.text = value;
            text.color = color;
            text.lineSpacing = theme.lineSpacing;
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = align;
            return text;
        }

        private static Text AddCreditLine(Transform parent, GameUITheme theme, string name, string value, int size, Color color, int minHeight)
        {
            var rect = Rect(name, parent, 0, 0, 520, minHeight);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = theme.font;
            text.fontSize = size;
            text.text = value;
            text.color = color;
            text.lineSpacing = 1.25f;
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = TextAnchor.MiddleCenter;
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = minHeight;
            return text;
        }

        private static void AddCreditDivider(Transform parent, GameUITheme theme, int width)
        {
            var holder = Rect("Divider", parent, 0, 0, width, 8);
            var le = holder.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 8f;
            le.preferredHeight = 8f;
            var line = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            line.transform.SetParent(holder, false);
            var lr = (RectTransform)line.transform;
            lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0.5f, 0.5f);
            lr.sizeDelta = new Vector2(width, 1f);
            var img = line.GetComponent<Image>();
            img.color = theme.border;
            img.raycastTarget = false;
        }

        private static void AddSpacer(Transform parent, int height)
        {
            var sp = Rect("Spacer", parent, 0, 0, 10, height);
            var le = sp.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
        }

        private static void AddDivider(Transform parent, GameUITheme theme, int x, int y, int w, int h)
        {
            var rect = Rect("Rule", parent, x, y, w, h);
            var img = rect.gameObject.AddComponent<Image>();
            img.color = theme.border;
            img.raycastTarget = false;
        }

        private static Button CreateButton(string name, Transform parent, GameUITheme theme, string label, int x, int y, int w, int h, FormalButtonTier tier, out Text labelText)
        {
            var rect = Rect(name, parent, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var btn = rect.gameObject.AddComponent<Button>();
            btn.targetGraphic = image;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = tier == FormalButtonTier.UtilityChip ? theme.UtilityIdleColor : theme.ButtonIdleColor;
            colors.disabledColor = theme.panel;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
            colors.fadeDuration = 0.08f;
            colors.colorMultiplier = 1f;
            btn.colors = colors;
            labelText = CreateText("Label", rect, theme, label, 6, 2, w - 12, h - 4, 12, TextAnchor.MiddleCenter, theme.body);
            AddBorder(rect, theme, tier);
            return btn;
        }

        private static FormalPixelBorder AddBorder(Transform parent, GameUITheme theme, FormalButtonTier tier)
        {
            var node = Rect("Border", parent, 0, 0, 1, 1);
            FormalUtilityPage.Fill(node);
            var ignore = node.gameObject.AddComponent<LayoutElement>();
            ignore.ignoreLayout = true;
            var border = node.gameObject.AddComponent<FormalPixelBorder>();
            border.theme = theme;
            border.color = theme.border;
            border.tier = tier;
            border.raycastTarget = false;
            return border;
        }

        private static RectTransform Rect(string name, Transform parent, int x, int y, int w, int h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }
    }
}
