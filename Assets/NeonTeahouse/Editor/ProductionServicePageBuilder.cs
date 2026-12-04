using System.IO;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>Builds the editable view only. No private flow, campaign snapshot, or sample jump controls.</summary>
    public static class ProductionServicePageBuilder
    {
        public const string PrefabPath = "Assets/NeonTeahouse/Resources/UI/Production/FormalServicePage.prefab";
        public const string ThemePath = "Assets/NeonTeahouse/Resources/UI/Production/GameUITheme.asset";
        private const string FontPath = "Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf";
        private static GameUITheme theme;

        [MenuItem("Neon Teahouse/Production UI/Build Formal Service Prefab")]
        public static void Build()
        {
            // Re-running the menu must never erase the user's manual RectTransform edits.
            var existing = AssetDatabase.LoadAssetAtPath<FormalServicePage>(PrefabPath);
            if (existing != null)
            {
                ProductionServiceToolbarBuilder.UpgradePrefab();
                existing = AssetDatabase.LoadAssetAtPath<FormalServicePage>(PrefabPath);
                if (!existing.ValidateBindings(out var reason)) throw new System.InvalidOperationException(reason);
                Selection.activeObject = existing; return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ThemePath);
            if (theme == null) throw new System.InvalidOperationException("请先迁移唯一的 GameUITheme 资产，再建立正式营业页。\n" + ThemePath);
            theme.font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            EditorUtility.SetDirty(theme);
            var root = new GameObject("FormalServicePage", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                Place((RectTransform)root.transform, 0, 0, 640, 360);
                root.transform.localScale = Vector3.one * 3;
                var page = root.AddComponent<FormalServicePage>(); page.theme = theme;
                page.header = Panel("ServiceHeading", root.transform, 12, 6, 412, 32, false);
                page.title = Label("Title", page.header.transform, "", 0, 0, 240, 20, 16);
                page.subtitle = Label("Location", page.header.transform, "", 244, 3, 168, 18);
                page.subtitle.alignment = TextAnchor.MiddleRight;
                page.meta = Label("Chapter", page.header.transform, "", 0, 22, 412, 14); page.meta.gameObject.SetActive(false);
                page.description = Label("Description", page.header.transform, "", 0, 0, 1, 1); page.description.gameObject.SetActive(false);
                page.task = Label("CurrentTask", root.transform, "", 432, 23, 196, 18);
                // Outer frame around the customer stage without a redundant floating slab counter.
                var stageFrame = Panel("CounterTop", root.transform, 12, 28, 412, 224, false);
                stageFrame.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                Border(stageFrame.transform);
                page.characterViewport = Rect("CustomerPortrait", root.transform, 84, 28, 256, 224);
                var counter = Panel("Counter", root.transform, 12, 248, 412, 4, true);
                counter.GetComponent<UnityEngine.UI.Image>().color = theme.button;
                counter.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                page.observationPanel = Panel("ObservationCloseup", root.transform, 432, 44, 196, 304, true);
                Border(page.observationPanel.transform);
                page.observationTitle = Label("ObjectTitle", page.observationPanel.transform, "", 8, 8, 180, 44);
                page.observationArt = Art("ObservedObject", page.observationPanel.transform, 8, 68, 180, 200);
                page.observationPanel.SetActive(false);
                BuildDialogue(page, root.transform);
                BuildTea(page, root.transform);
                ProductionServiceToolbarBuilder.InstallOnPage(page);
                page.ApplyTheme();
                if (!page.ValidateBindings(out var reason)) throw new System.InvalidOperationException(reason);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [MenuItem("Neon Teahouse/Production UI/Attach Formal Service To Loaded Scene")]
        public static void AttachToLoadedScene()
        {
            Build();
            var view = Object.FindAnyObjectByType<Day1View>(FindObjectsInactive.Include);
            if (view == null) throw new System.InvalidOperationException("当前场景没有 Day1View。");
            var page = view.GetComponentInChildren<FormalServicePage>(true);
            if (page == null)
                page = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), view.transform))
                    .GetComponent<FormalServicePage>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("formalServicePage").objectReferenceValue = page;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            Selection.activeGameObject = page.gameObject;
        }

        [MenuItem("Neon Teahouse/Production UI/Install Integer Canvas In Loaded Scene")]
        public static void InstallIntegerCanvasForLoadedScene()
        {
            var view = Object.FindAnyObjectByType<Day1View>(FindObjectsInactive.Include);
            if (view == null) throw new System.InvalidOperationException("当前场景没有 Day1View。");
            var parentCanvas = view.GetComponentInParent<Canvas>();
            var canvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
            if (canvas == null) throw new System.InvalidOperationException("Day1View 不在 Canvas 内。");
            var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler != null) { scaler.enabled = false; EditorUtility.SetDirty(scaler); }
            var pixels = canvas.GetComponent<IntegerPixelCanvas>();
            if (pixels == null) pixels = canvas.gameObject.AddComponent<IntegerPixelCanvas>();
            pixels.contentRoot = (RectTransform)view.transform;
            pixels.logicalSize = new Vector2Int(640, 360);
            pixels.unitsPerLogicalPixel = 3;
            if (pixels.worldCamera == null)
            {
                Camera mainCamera = null;
                foreach (var root in view.gameObject.scene.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                {
                    if (!candidate.CompareTag("MainCamera")) continue;
                    if (mainCamera != null) throw new System.InvalidOperationException("正式场景包含多台 MainCamera，请在 IntegerPixelCanvas 明确指定 worldCamera。");
                    mainCamera = candidate;
                }
                if (mainCamera == null) throw new System.InvalidOperationException("正式场景没有 MainCamera，请在 IntegerPixelCanvas 明确指定 worldCamera。");
                pixels.worldCamera = mainCamera;
            }
            pixels.Refresh(true);
            EditorUtility.SetDirty(pixels); EditorUtility.SetDirty(canvas); EditorUtility.SetDirty(view.transform);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        }

        private static void BuildDialogue(FormalServicePage page, Transform root)
        {
            page.dialoguePanel = Panel("Dialogue", root, 12, 252, 412, 96, true); Border(page.dialoguePanel.transform);
            var name = Panel("Nameplate", page.dialoguePanel.transform, 8, 5, 272, 18, false);
            page.nameplate = name.GetComponent<UnityEngine.UI.Image>();
            page.speaker = Label("Speaker", name.transform, "", 0, 0, 272, 18);
            page.progress = Label("ReadingProgress", page.dialoguePanel.transform, "", 288, 5, 116, 18);
            page.progress.gameObject.SetActive(false);
            page.dialogueScroll = ScrollText("DialogueReading", page.dialoguePanel.transform, 8, 27, 396, 44, out page.body);
            page.advance = Button("Advance", page.dialoguePanel.transform, "继续", 320, 72, 84, 24);
            page.information = Button("Information", page.dialoguePanel.transform, "查看线索", 8, 72, 88, 24);
            page.actionPanel = Panel("ServiceActions", root, 12, 324, 302, 24, false);
            page.observe = Button("Observe", page.actionPanel.transform, "观察", 0, 0, 88, 24);
            page.converse = Button("Converse", page.actionPanel.transform, "交谈", 96, 0, 88, 24);
            page.brew = Button("Brew", page.actionPanel.transform, "开始备茶", 192, 0, 104, 24);
            page.actionPanel.SetActive(false);
            // Choices use the same reading band; both the prompt and options have their own scroll area.
            page.choicesPanel = Panel("Responses", root, 12, 252, 412, 96, true); Border(page.choicesPanel.transform);
            page.choicePromptScroll = ScrollText("Prompt", page.choicesPanel.transform, 8, 4, 338, 28, out page.choicePrompt);
            page.choiceInformation = Button("ChoiceInformation", page.choicesPanel.transform, "线索", 352, 4, 52, 20);
            var choicesViewport = Panel("OptionsViewport", page.choicesPanel.transform, 8, 34, 396, 58, false);
            choicesViewport.AddComponent<UnityEngine.UI.RectMask2D>();
            page.choiceContent = Rect("Options", choicesViewport.transform, 0, 0, 396, 62);
            page.choiceContent.anchorMin = new Vector2(0, 1); page.choiceContent.anchorMax = Vector2.one;
            page.choiceContent.sizeDelta = new Vector2(0, 62);
            var layout = page.choiceContent.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 4; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            page.choiceContent.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            page.choiceScroll = Scroll(choicesViewport, page.choiceContent);
            for (var i = 0; i < 4; i++)
            {
                page.choices[i] = Button("Response" + i, page.choiceContent, "", 0, 0, 396, 24);
                page.choices[i].gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 24;
                page.choiceLabels[i] = page.choices[i].GetComponentInChildren<UnityEngine.UI.Text>();
                page.choiceLabels[i].alignment = TextAnchor.MiddleLeft;
                page.choices[i].gameObject.SetActive(false);
            }
            page.choicesPanel.SetActive(false);
            page.feedbackPanel = Panel("CustomerFeedback", root, 12, 252, 412, 96, true); Border(page.feedbackPanel.transform);
            page.feedbackTitle = Label("FeedbackTitle", page.feedbackPanel.transform, "", 8, 5, 396, 18);
            page.feedbackScroll = ScrollText("FeedbackReading", page.feedbackPanel.transform, 8, 27, 396, 44, out page.feedbackBody);
            page.feedbackDetails = Label("TeaDetails", page.feedbackPanel.transform, "", 0, 0, 1, 1); page.feedbackDetails.gameObject.SetActive(false);
            page.feedbackDetailsButton = Button("TeaRecord", page.feedbackPanel.transform, "查看茶记", 8, 72, 88, 24);
            page.feedbackContinue = Button("ContinueFeedback", page.feedbackPanel.transform, "继续交谈", 300, 72, 104, 24);
            page.feedbackPanel.SetActive(false);
        }

        private static void BuildTea(FormalServicePage page, Transform root)
        {
            page.teaPanel = Panel("TeaWorkspace", root, 432, 48, 196, 300, true); Border(page.teaPanel.transform);
            page.teaControls = page.teaPanel.AddComponent<CanvasGroup>();
            page.preparationTitle = Label("PreparationTitle", page.teaPanel.transform, "备一盏茶", 8, 6, 92, 20, 16);
            Button("TeaGuidanceButton", page.teaPanel.transform, "调茶手记", 108, 4, 80, 22);
            page.preparationStatus = Label("PreparationStatus", page.teaPanel.transform, "", 8, 28, 180, 30);
            page.preparationTemperature = Label("TemperatureValue", page.teaPanel.transform, "", 8, 60, 180, 16);
            page.temperatureSlider = Slider("Temperature", page.teaPanel.transform, 8, 78, 180, 14, 70, 90, 80);
            page.temperatureSlider.wholeNumbers = true;
            var ticks = Rect("TempTicks", page.teaPanel.transform, 8, 92, 180, 16);
            Label("Tick70", ticks, "70°", 0, 0, 36, 16, 12).color = theme.secondary;
            var tick80 = Label("Tick80", ticks, "80°", 72, 0, 36, 16, 12); tick80.alignment = TextAnchor.UpperCenter; tick80.color = theme.gold;
            var tick90 = Label("Tick90", ticks, "90°", 144, 0, 36, 16, 12); tick90.alignment = TextAnchor.UpperRight; tick90.color = theme.neonCrimson;
            var baseNames = new[] { "白茶", "龙井", "乌龙", "红茶" };
            var addonNames = new[] { "桂花", "蜂蜜", "薄荷", "陈皮" };
            var addonIds = new[] { "osmanthus", "honey", "mint", "aged-peel" };
            page.addonIcons = new UnityEngine.UI.Image[4];
            for (var i = 0; i < 4; i++)
            {
                page.leaves[i] = Button("Leaf" + i, page.teaPanel.transform, baseNames[i], 8 + i * 46, 108, 42, 40);
                var label = page.leaves[i].GetComponentInChildren<UnityEngine.UI.Text>();
                Place(label.rectTransform, 3, 22, 36, 16); label.alignment = TextAnchor.MiddleCenter;
                page.leafIcons[i] = Art("Ingredient", page.leaves[i].transform, 13, 3, 16, 16);

                page.addons[i] = Button("Addon" + i, page.teaPanel.transform, addonNames[i], 8 + i * 46, 152, 42, 38);
                var addonLabel = page.addons[i].GetComponentInChildren<UnityEngine.UI.Text>();
                Place(addonLabel.rectTransform, 3, 20, 36, 16); addonLabel.alignment = TextAnchor.MiddleCenter;
                page.addonIcons[i] = Art("AddonIcon", page.addons[i].transform, 13, 3, 16, 16);
                page.addonIcons[i].sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProductionTeaArtImporter.Destination + "/addon-" + addonIds[i] + ".png");
            }
            page.cup = Rect("TeaCup", page.teaPanel.transform, 108, 192, 76, 60);
            page.cupArt = Art("CupArt", page.cup, 8, 4, 60, 50);
            page.cupArt.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProductionTeaArtImporter.Destination + "/cup-empty.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/NeonTeahouse/PageArt/Sprites/operating/icon-brew.png");
            page.leavesInCup = Art("LeavesInCup", page.cup, 30, 17, 16, 16);
            page.lid = Art("Lid", page.cup, 8, 4, 60, 50);
            FormalTeaLidArt.Bind(page, AssetDatabase.LoadAssetAtPath<Sprite>(ProductionVisualFixInstaller.LidPath));
            page.lid.gameObject.SetActive(false);
            page.cupSteamArt = Art("CupSteam", page.cup, 30, -3, 16, 16);
            page.cupSteamArt.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProductionTeaArtImporter.Destination + "/cup-steam.png");
            page.cupSteamArt.gameObject.SetActive(false);
            page.preparationSelection = Label("TeaSelection", page.teaPanel.transform, "", 8, 194, 96, 50);
            page.preparationReset = Button("ResetTea", page.teaPanel.transform, "清空", 8, 270, 56, 24);
            page.preparationAction = Button("PrepareTea", page.teaPanel.transform, "开始备茶", 100, 270, 88, 24);
            page.infusionProgress = Slider("InfusionProgress", page.teaPanel.transform, 8, 254, 98, 6, 0, 1, 0);
            page.infusionProgress.interactable = false;
            page.infusionProgress.handleRect.gameObject.SetActive(false);
            page.infusionTime = Label("InfusionTime", page.teaPanel.transform, "", 110, 248, 78, 16);
            page.infusionTime.fontSize = 12;
        }

        private static FormalScrollableText ScrollText(string name, Transform parent, int x, int y, int w, int h, out UnityEngine.UI.Text text)
        {
            var viewport = Panel(name, parent, x, y, w, h, false);
            viewport.AddComponent<UnityEngine.UI.RectMask2D>();
            text = Label("Text", viewport.transform, "", 0, 0, w, h);
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.anchorMin = new Vector2(0, 1); text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = new Vector2(0, h);
            var scroll = Scroll(viewport, text.rectTransform);
            var fitting = viewport.AddComponent<FormalScrollableText>(); fitting.scroll = scroll; fitting.text = text;
            return fitting;
        }

        private static UnityEngine.UI.ScrollRect Scroll(GameObject viewport, RectTransform content)
        {
            var scroll = viewport.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = (RectTransform)viewport.transform; scroll.content = content;
            scroll.horizontal = false; scroll.vertical = true; scroll.inertia = false;
            scroll.scrollSensitivity = 16; scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            return scroll;
        }
        private static UnityEngine.UI.Slider Slider(string name, Transform parent, int x, int y, int w, int h, float min, float max, float value)
        {
            var node = Panel(name, parent, x, y, w, h, false);
            var slider = node.AddComponent<UnityEngine.UI.Slider>();
            var track = Panel("Track", node.transform, 0, h / 2 - 1, w, 3, true);
            track.GetComponent<UnityEngine.UI.Image>().color = theme.secondary;
            var fill = Panel("Fill", track.transform, 0, 0, w, 3, true);
            fill.GetComponent<UnityEngine.UI.Image>().color = theme.gold;
            slider.fillRect = (RectTransform)fill.transform;
            slider.fillRect.anchorMin = Vector2.zero; slider.fillRect.anchorMax = Vector2.one;
            slider.fillRect.offsetMin = slider.fillRect.offsetMax = Vector2.zero;
            var handleArea = Rect("HandleArea", node.transform, 3, 0, w - 6, h);
            var handle = Panel("Handle", handleArea, 0, 0, 6, h, true);
            handle.GetComponent<UnityEngine.UI.Image>().color = theme.gold;
            slider.handleRect = (RectTransform)handle.transform; slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            slider.handleRect.anchorMin = slider.handleRect.anchorMax = new Vector2(0, .5f);
            slider.handleRect.pivot = new Vector2(.5f, .5f); slider.handleRect.anchoredPosition = Vector2.zero;
            slider.minValue = min; slider.maxValue = max; slider.SetValueWithoutNotify(value);
            slider.transition = UnityEngine.UI.Selectable.Transition.None; return slider;
        }
        private static UnityEngine.UI.Button Button(string name, Transform parent, string caption, int x, int y, int w, int h)
        {
            var node = Panel(name, parent, x, y, w, h, true);
            var button = node.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = node.GetComponent<UnityEngine.UI.Image>();
            Border(node.transform);
            var label = Label("Label", node.transform, caption, 8, 4, w - 16, h - 8);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(8, 4); label.rectTransform.offsetMax = new Vector2(-8, -4);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }
        private static void Border(Transform parent)
        {
            var rect = Rect("Border", parent, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var border = rect.gameObject.AddComponent<FormalPixelBorder>(); border.theme = theme; border.color = theme.border; border.raycastTarget = false;
        }
        private static UnityEngine.UI.Image Art(string name, Transform parent, int x, int y, int w, int h)
        {
            var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.preserveAspect = true; image.raycastTarget = false; return image;
        }
        private static UnityEngine.UI.Text Label(string name, Transform parent, string caption, int x, int y, int w, int h, int size = 12)
        {
            var text = Rect(name, parent, x, y, w, h).gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = theme.font; text.fontSize = size; text.text = caption; text.color = theme.body;
            text.alignment = TextAnchor.UpperLeft; text.lineSpacing = theme.lineSpacing; text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = false; text.raycastTarget = false; return text;
        }
        private static GameObject Panel(string name, Transform parent, int x, int y, int w, int h, bool opaque)
        {
            var rect = Rect(name, parent, x, y, w, h);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = opaque ? theme.ink : Color.clear;
            image.raycastTarget = true; return rect.gameObject;
        }
        private static RectTransform Rect(string name, Transform parent, int x, int y, int w, int h)
        {
            var node = new GameObject(name, typeof(RectTransform)); node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform; Place(rect, x, y, w, h); return rect;
        }
        private static void Place(RectTransform rect, int x, int y, int w, int h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h);
        }
    }
}
