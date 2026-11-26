using NeonTeahouse.UI.Production;
using System;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace NeonTeahouse.ReleaseReadiness.Editor
{
    /// <summary>Builds only the isolated sample; never rebuilds or saves the formal game scene.</summary>
    public static class ServiceComparisonBuilder
    {
        public const string Root = "Assets/NeonTeahouse/ReleaseReadiness";
        public const string ScenePath = Root + "/Scenes/SoyoServiceComparison.unity";
        public const string PrefabPath = Root + "/Prefabs/SoyoServiceComparison.prefab";
        private static GameUITheme theme;
        private static Sprite teaVessel;

        [MenuItem("Neon Teahouse/Release Readiness/Build Soyo Comparison")]
        public static void BuildMenu() { Debug.Log(Build()); }

        public static string Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before building the sample.");
            var originalScene = SceneManager.GetActiveScene();
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Prefabs");
            Directory.CreateDirectory(Root + "/Generated");
            AssetDatabase.Refresh();
            theme = AssetDatabase.LoadAssetAtPath<GameUITheme>("Assets/NeonTeahouse/Resources/UI/Production/GameUITheme.asset");
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<GameUITheme>();
                AssetDatabase.CreateAsset(theme, "Assets/NeonTeahouse/Resources/UI/Production/GameUITheme.asset");
            }
            theme.font = Required<Font>("Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
            EditorUtility.SetDirty(theme);
            var background = PixelCopy("Assets/NeonTeahouse/Resources/NarrativeBackgrounds/bg-teahouse-current.png",
                "teahouse-current-640", 640, 360);
            // The formal PNG is imported as one sprite, with no per-object sprite metadata.
            // Keep a documented crop of its lower-left bound repair booklet, not the sheet.
            var evidenceRegion = new RectInt(17, 448, 454, 613);
            var evidence = PixelCopy("Assets/NeonTeahouse/Art/Day1/evidence/day1-evidence.png",
                "day1-repair-book", 78, 105, evidenceRegion);
            File.WriteAllText(Root + "/Generated/day1-repair-book-source.json", JsonUtility.ToJson(new CropProvenance
            {
                source = "Assets/NeonTeahouse/Art/Day1/evidence/day1-evidence.png",
                sourceWidth = 1246, sourceHeight = 1085, rectangleFromTopLeft = evidenceRegion,
                selectedObject = "lower-left bound repair booklet", outputWidth = 78, outputHeight = 105
            }, true));
            teaVessel = PixelCopy("Assets/NeonTeahouse/PageArt/Sprites/operating/icon-brew.png",
                "tea-vessel-32", 32, 32);
            foreach (var name in new[] { "neutral", "blink", "talk", "hurt-soft" })
                ConfigurePixelSprite(Root + "/Art/soyo-pixel-" + name + ".png");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var all = new GameObject("SoyoServiceComparison");
                var sample = all.AddComponent<ServiceComparisonSample>();
                sample.dayJson = Required<TextAsset>("Assets/NeonTeahouse/Data/day1.json");
                sample.teaJson = Required<TextAsset>("Assets/NeonTeahouse/Data/tea.json");
                sample.narrativeJson = Required<TextAsset>("Assets/NeonTeahouse/Data/four-day-narrative.json");
                sample.theme = theme;
                var backgroundCamera = new GameObject("BackgroundCamera", typeof(Camera));
                backgroundCamera.transform.SetParent(all.transform, false);
                var camera = backgroundCamera.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.cullingMask = 0;
                camera.allowHDR = false;
                camera.allowMSAA = false;

                var canvasObject = new GameObject("PixelCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
                canvasObject.transform.SetParent(all.transform, false);
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.pixelPerfect = true;
                var pixel = canvasObject.AddComponent<IntegerPixelCanvas>();
                var root = Rect("Content640x360", canvasObject.transform, 0, 0, 640, 360);
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
                pixel.contentRoot = root;
                sample.pixelCanvas = pixel;
                sample.gameplayInteractions = root.gameObject.AddComponent<CanvasGroup>();
                Image("Background", root, 0, 0, 640, 360, Color.white, background);
                Image("HeaderShade", root, 0, 0, 640, 33, new Color32(21, 22, 25, 210));
                Text("ChapterTitle", root, 16, 9, 330, 16, "第一日 · 慈恩寺的异稿", theme.gold);
                Text("EveningTime", root, 430, 9, 106, 16, "霓虹茶舍 · 夜", theme.body);
                var toolsButton = Button("ReviewTools", root, 562, 5, 62, 23, "对照");
                UnityEventTools.AddBoolPersistentListener(toolsButton.onClick, sample.SetReviewControlsVisible, true);

                var portraitObject = new GameObject("PortraitAdapter");
                portraitObject.transform.SetParent(all.transform, false);
                var portrait = portraitObject.AddComponent<SoyoPixelComparisonPortrait>();
                sample.portrait = portrait;
                portrait.profile = Required<CharacterModelProfile>("Assets/NeonTeahouse/ProductionCharacters/soyo-casual/CharacterModelProfile.asset");
                var live = Rect("Live2DPortrait", root, 76, 36, 256, 224).gameObject.AddComponent<UnityEngine.UI.RawImage>();
                live.raycastTarget = false;
                var pixelPortrait = Image("PixelPortrait", root, 76, 36, 256, 224, Color.white,
                    Required<Sprite>(Root + "/Art/soyo-pixel-neutral.png"));
                portrait.liveImage = live;
                portrait.pixelImage = pixelPortrait;
                portrait.neutral = Required<Sprite>(Root + "/Art/soyo-pixel-neutral.png");
                portrait.blink = Required<Sprite>(Root + "/Art/soyo-pixel-blink.png");
                portrait.talk = Required<Sprite>(Root + "/Art/soyo-pixel-talk.png");
                portrait.hurtSoft = Required<Sprite>(Root + "/Art/soyo-pixel-hurt-soft.png");
                var liveStatus = Panel("LivePortraitStatus", root, 70, 110, 268, 74);
                portrait.liveStatusPanel = liveStatus.gameObject;
                portrait.liveStatus = Text("Status", liveStatus, 12, 12, 244, 50,
                    "正在载入实时角色…", theme.gold, TextAnchor.MiddleCenter);

                // The front edge belongs in front of both characters, not behind their waists.
                Image("CounterTop", root, 0, 253, 416, 7, new Color32(111, 67, 36, 255));
                Image("CounterEdge", root, 0, 260, 416, 4, new Color32(50, 34, 28, 255));
                var right = Panel("TeaStation", root, 416, 42, 208, 212);
                sample.teaTitle = Text("TeaTitle", right, 12, 9, 184, 16, "茶台", theme.gold);
                sample.teaHint = Text("TeaHint", right, 12, 30, 184, 30, "", theme.secondary);
                var quiet = Rect("QuietTeaStation", right, 12, 68, 184, 132);
                sample.quietTea = quiet.gameObject;
                DrawCup(quiet, 60, 4, 64, 64);
                Text("RequestSummary", quiet, 12, 72, 160, 48, "甜一点，温暖一点。\n香气不要太重。", theme.body, TextAnchor.MiddleCenter);

                var controlRoot = Rect("TeaControls", right, 10, 36, 188, 164);
                sample.teaControls = controlRoot.gameObject;
                var catalog = TeaCatalog.Load(sample.teaJson.text);
                sample.baseButtons = new UnityEngine.UI.Button[catalog.Bases.Count];
                sample.addonButtons = new UnityEngine.UI.Button[catalog.Addons.Count];
                for (var i = 0; i < catalog.Bases.Count; i++)
                    sample.baseButtons[i] = IngredientButton(controlRoot, catalog.Bases[i], i * 48, 0, false);
                for (var i = 0; i < catalog.Addons.Count; i++)
                    sample.addonButtons[i] = IngredientButton(controlRoot, catalog.Addons[i], i * 48, 24, true);
                sample.temperatureText = Text("TemperatureLabel", controlRoot, 0, 51, 100, 15, "水温  80°C", theme.body);
                sample.temperatureSlider = Slider("Temperature", controlRoot, 99, 54, 85, 10, true);
                var cup = Panel("CupDropTarget", controlRoot, 0, 73, 64, 36);
                sample.cupDropTarget = cup;
                DrawCup(cup, 16, 2, 32, 32);
                sample.selectionText = Text("TeaSelection", controlRoot, 72, 78, 116, 32, "把茶叶放入茶盏", theme.body);
                sample.progressSlider = Slider("SteepingProgress", controlRoot, 0, 114, 188, 5, false);
                sample.progressText = Text("SteepingHint", controlRoot, 0, 121, 188, 15, "", theme.gold);
                sample.resetTeaButton = Button("ClearTea", controlRoot, 0, 139, 64, 22, "清空");
                sample.teaActionButton = Button("TeaAction", controlRoot, 72, 139, 116, 22, "注水");

                var evidenceRoot = Rect("EvidenceCloseup", right, 12, 64, 184, 141);
                sample.evidencePanel = evidenceRoot.gameObject;
                var ev = Image("Evidence", evidenceRoot, 4, 0, 176, 105, Color.white, evidence);
                ev.preserveAspect = true;
                sample.returnObservationButton = Button("ReturnToConversation", evidenceRoot, 0, 113, 184, 24, "看完了 · 返回交谈");
                var choiceRoot = Rect("ConversationChoices", right, 12, 67, 184, 138);
                sample.choicesPanel = choiceRoot.gameObject;
                sample.choiceButtons = new UnityEngine.UI.Button[4];
                for (var i = 0; i < 4; i++)
                    sample.choiceButtons[i] = Button("Choice" + (i + 1), choiceRoot, 0, i * 33, 184, 29, "");

                var dialogue = Panel("Dialogue", root, 16, 254, 608, 100);
                sample.speakerText = Text("Speaker", dialogue, 12, 6, 420, 16, "长崎素世", theme.gold);
                sample.bodyText = Text("Body", dialogue, 12, 24, 584, 48, "", theme.body);
                // All controls live below the body, so the longest supplied paragraph gets its own height.
                sample.mainButton = Button("Continue", root, 514, 330, 98, 20, "继续  ›");
                sample.observeButton = Button("Observe", root, 28, 330, 90, 20, "查看异稿");
                sample.detailsButton = Button("FeedbackDetails", root, 28, 330, 104, 20, "看看这盏茶");
                sample.noticeText = Text("Notice", root, 136, 331, 360, 18, "", theme.gold);

                var feedback = Panel("TeaFeedbackDetails", root, 330, 57, 280, 190);
                sample.feedbackDetails = feedback.gameObject;
                sample.feedbackDetailText = Text("FeedbackText", feedback, 14, 14, 252, 146, "", theme.body);
                var closeFeedback = Button("CloseFeedback", feedback, 164, 156, 102, 24, "收起");
                UnityEventTools.AddBoolPersistentListener(closeFeedback.onClick, feedback.gameObject.SetActive, false);
                feedback.gameObject.SetActive(false);

                BuildReviewPanel(root, sample);
                var smallNotice = Text("SmallWindowNotice", canvasObject.transform, 0, 0, 640, 20,
                    "请将游戏窗口调整到至少 1280 × 720，以便清楚阅读。", theme.gold, TextAnchor.MiddleCenter);
                smallNotice.rectTransform.anchorMin = smallNotice.rectTransform.anchorMax = new Vector2(.5f, 1);
                smallNotice.rectTransform.pivot = new Vector2(.5f, 1);
                pixel.smallWindowNotice = smallNotice;
                pixel.Refresh(true);

                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(TeaSampleInputModule));
                events.transform.SetParent(all.transform, false);
                events.GetComponent<TeaSampleInputModule>().owner = sample;
                events.GetComponent<EventSystem>().firstSelectedGameObject = sample.mainButton.gameObject;
                PrefabUtility.SaveAsPrefabAssetAndConnect(all, PrefabPath, InteractionMode.AutomatedAction);
                EditorSceneManager.SaveScene(scene, ScenePath);
                // Never flush unrelated dirty assets while constructing an isolated sample.
                AssetDatabase.SaveAssetIfDirty(theme);
                return ScenePath + "\n" + PrefabPath;
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
            }
        }

        private static void BuildReviewPanel(RectTransform parent, ServiceComparisonSample sample)
        {
            var dim = Image("ReviewControls", parent, 0, 0, 640, 360, new Color32(8, 11, 17, 220));
            dim.raycastTarget = true;
            sample.reviewPanel = dim.gameObject;
            var modalGroup = dim.gameObject.AddComponent<CanvasGroup>();
            modalGroup.ignoreParentGroups = true;
            var panel = Panel("ReviewToolsPanel", dim.transform, 90, 64, 460, 230);
            Text("Title", panel, 16, 14, 428, 18, "素世 · 营业页视觉对照", theme.gold);
            sample.reviewStatus = Text("Status", panel, 16, 42, 428, 40, "", theme.body);
            var v1 = Button("Live2DVariant", panel, 16, 91, 208, 28, "V1 · 实时 Live2D");
            var v2 = Button("PixelVariant", panel, 236, 91, 208, 28, "V2 · 像素胸像");
            UnityEventTools.AddIntPersistentListener(v1.onClick, sample.SelectCandidate, 0);
            UnityEventTools.AddIntPersistentListener(v2.onClick, sample.SelectCandidate, 1);
            var names = new[] { "交谈", "观察", "调茶", "反馈" };
            for (var i = 0; i < 4; i++)
            {
                var button = Button("State" + i, panel, 16 + i * 110, 130, 98, 26, names[i]);
                UnityEventTools.AddIntPersistentListener(button.onClick, sample.SelectState, i);
            }
            Text("Scope", panel, 16, 167, 428, 31, "切换场景会重置样板茶；对照不读写玩家存档。\nV2 当前仅含眨眼、口型与局部表情差分。", theme.secondary);
            var close = Button("Return", panel, 324, 200, 120, 24, "回到画面");
            UnityEventTools.AddBoolPersistentListener(close.onClick, sample.SetReviewControlsVisible, false);
            sample.reviewPanel.SetActive(false);
        }

        private static UnityEngine.UI.Button IngredientButton(Transform parent, TeaCatalogEntry entry, float x, float y, bool addon)
        {
            var button = Button((addon ? "Addon_" : "Base_") + entry.Id, parent, x, y, 44, 21, entry.Name);
            var file = (addon ? "addon-" : "base-") + entry.Id.Replace('_', '-') + ".png";
            var sprite = PixelCopy("Assets/NeonTeahouse/Art/Day1/tea/" + file, file.Replace(".png", "-16"), 16, 16);
            Image("Icon", button.transform, 3, 4, 12, 12, Color.white, sprite);
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>();
            Position(label.rectTransform, 16, 2, 27, 17);
            button.gameObject.AddComponent<TeaIngredientDrag>();
            return button;
        }

        private static void DrawCup(Transform parent, float x, float y, float w, float h)
        {
            var image = Image("TeaVessel", parent, x, y, w, h, Color.white, teaVessel);
            image.preserveAspect = true;
        }

        private static UnityEngine.UI.Slider Slider(string name, Transform parent, float x, float y, float w, float h, bool handle)
        {
            var rect = Rect(name, parent, x, y, w, h);
            var slider = rect.gameObject.AddComponent<UnityEngine.UI.Slider>();
            Image("Track", rect, 0, 0, w, h, new Color32(68, 64, 56, 255));
            var fill = Image("Fill", rect, 0, 0, w, h, theme.gold);
            // Slider drives the fill's anchors. Zero the offsets so its width is not
            // added a second time when normalizedValue changes those anchors.
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.pivot = new Vector2(.5f, .5f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            slider.fillRect = fill.rectTransform;
            slider.minValue = 0; slider.maxValue = 1;
            if (handle)
            {
                var thumb = Image("Handle", rect, 0, -3, 5, h + 6, theme.body);
                thumb.raycastTarget = true;
                thumb.rectTransform.anchorMin = new Vector2(0, 0);
                thumb.rectTransform.anchorMax = new Vector2(0, 1);
                thumb.rectTransform.pivot = new Vector2(.5f, .5f);
                thumb.rectTransform.anchoredPosition = Vector2.zero;
                thumb.rectTransform.sizeDelta = new Vector2(5, 6);
                slider.handleRect = thumb.rectTransform;
                slider.targetGraphic = thumb;
                rect.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
            }
            else slider.interactable = false;
            return slider;
        }

        private static RectTransform Panel(string name, Transform parent, float x, float y, float w, float h)
        {
            var image = Image(name, parent, x, y, w, h, theme.panel);
            Image("TopBorder", image.transform, 0, 0, w, 1, theme.border);
            Image("BottomBorder", image.transform, 0, h - 1, w, 1, theme.border);
            Image("LeftBorder", image.transform, 0, 0, 1, h, theme.border);
            Image("RightBorder", image.transform, w - 1, 0, 1, h, theme.border);
            return image.rectTransform;
        }

        private static UnityEngine.UI.Button Button(string name, Transform parent, float x, float y, float w, float h, string label)
        {
            var image = Image(name, parent, x, y, w, h, theme.button);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.23f, 1.18f, 1.05f, 1);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.76f, .74f, .65f, 1);
            colors.disabledColor = new Color(.65f, .65f, .65f, .65f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            Text("Label", image.transform, 4, 2, w - 8, h - 4, label, theme.body, TextAnchor.MiddleCenter);
            return button;
        }

        private static UnityEngine.UI.Text Text(string name, Transform parent, float x, float y, float w, float h,
            string value, Color color, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var text = Rect(name, parent, x, y, w, h).gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = theme.font;
            text.fontSize = theme.bodySize;
            text.lineSpacing = theme.lineSpacing;
            text.supportRichText = false;
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = alignment;
            text.text = value;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static UnityEngine.UI.Image Image(string name, Transform parent, float x, float y, float w, float h, Color color, Sprite sprite = null)
        {
            var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Position(rect, x, y, w, h);
            return rect;
        }

        private static void Position(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static T Required<T>(string path) where T : UnityEngine.Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (value == null) throw new FileNotFoundException("Required comparison asset is missing: " + path);
            return value;
        }

        [Serializable] private sealed class CropProvenance
        {
            public string source, selectedObject;
            public int sourceWidth, sourceHeight, outputWidth, outputHeight;
            public RectInt rectangleFromTopLeft;
        }

        private static Sprite PixelCopy(string sourcePath, string outputName, int width, int height, RectInt? topLeftRegion = null)
        {
            var path = Root + "/Generated/" + outputName + ".png";
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(sourcePath))) throw new InvalidDataException(sourcePath);
                var region = topLeftRegion ?? new RectInt(0, 0, source.width, source.height);
                if (region.x < 0 || region.y < 0 || region.width <= 0 || region.height <= 0 ||
                    region.xMax > source.width || region.yMax > source.height)
                    throw new InvalidDataException("Source crop is outside image: " + sourcePath);
                var sourceBottom = source.height - region.yMax;
                var from = source.GetPixels32();
                var to = new Color32[width * height];
                for (var y = 0; y < height; y++)
                    for (var x = 0; x < width; x++)
                        to[y * width + x] = from[(sourceBottom + Mathf.Min(region.height - 1, (int)((y + .5f) * region.height / height))) * source.width +
                            region.x + Mathf.Min(region.width - 1, (int)((x + .5f) * region.width / width))];
                copy.SetPixels32(to); copy.Apply();
                File.WriteAllBytes(path, copy.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(source); UnityEngine.Object.DestroyImmediate(copy); }
            ConfigurePixelSprite(path);
            return Required<Sprite>(path);
        }

        private static void ConfigurePixelSprite(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 1;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
    }
}
