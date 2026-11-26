#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIToUGUI.Lite;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    public static class PixelGuiReviewBuilder
    {
        public const string Root = "Assets/NeonTeahouse/PixelGuiReview";
        public const string ScenePath = Root + "/Scenes/PixelGuiReview.unity";
        private sealed class Catalog { public List<SpriteEntry> assets; }
        private sealed class SpriteEntry { public string id; public int[] slice; }

        [MenuItem("Neon Teahouse/Pixel GUI/Build Review Scene")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.Refresh();
            EnsureTextResources();
            ImportSprites();
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/compiled-site.json");
            var parsed = AIToUGUILiteBundleParser.Parse(source);
            if (!parsed.IsValid) throw new InvalidOperationException(string.Join("\n", parsed.Warnings));
            var font = CreatePixelFont(parsed.Bundle);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("ReviewCamera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(23, 28, 39, 255);
            camera.orthographic = true;
            camera.transform.position = new Vector3(0, 0, -10);
            var canvasObject = new GameObject("PixelGuiReview", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var mountRect = Child(canvasObject.transform, "Pages", Vector2.zero, new Vector2(1920, 1080));
            mountRect.anchorMin = Vector2.zero;
            mountRect.anchorMax = Vector2.one;
            mountRect.offsetMin = mountRect.offsetMax = Vector2.zero;
            var mount = mountRect.gameObject.AddComponent<AIToUGUILitePreviewMount>();
            Canvas.ForceUpdateCanvases();
            var result = AIToUGUILitePreviewBuilder.BuildAll(parsed, mount, new AIToUGUILitePreviewBuildOptions { defaultFontOverride = font });
            if (result.builtPageCount != 9 || result.warnings.Count != 0)
                throw new InvalidOperationException("Lite build failed: " + string.Join("\n", result.warnings));
            var controller = canvasObject.AddComponent<PixelGuiReviewController>();
            controller.pages = result.builtRoots.ToArray();
            controller.pageIds = parsed.Bundle.pages.Select(p => p.pageId).ToArray();
            for (var i = 0; i < result.builtRoots.Count; i++)
            {
                var page = result.builtRoots[i];
                page.GetComponent<Image>().sprite = LoadSprite("canvas-background");
                page.GetComponent<Image>().color = Color.white;
                foreach (var node in parsed.Bundle.pages[i].root.children)
                {
                    var child = page.transform.Find(node.name).gameObject;
                    SkinNode(child, node, font);
                }
            }
            var nodes = canvasObject.GetComponentsInChildren<PixelGuiReviewNode>(true).ToDictionary(n => n.nodeId);
            controller.tea = nodes["dialogue.tea"].gameObject;
            controller.teaLabel = nodes["dialogue.teaLabel"].gameObject;
            controller.guestBody = nodes["dialogue.guestBody"].gameObject;
            controller.actorSlots = new[] { nodes["dialogue.actor1"].gameObject, nodes["dialogue.actor2"].gameObject };
            controller.SetTeaReady(false);
            controller.SetActorGuides(true);
            BuildToolbar(controller, font);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            for (var i = 0; i < controller.pages.Length; i++)
            {
                controller.pages[i].SetActive(true);
                PrefabUtility.SaveAsPrefabAssetAndConnect(controller.pages[i], Root + "/Prefabs/PixelGui_" + controller.pageIds[i] + ".prefab", InteractionMode.AutomatedAction);
                controller.pages[i].SetActive(i == 0);
            }
            var prefabLinks = controller.pages.All(p => PrefabUtility.IsPartOfPrefabInstance(p));
            if (!prefabLinks) throw new InvalidOperationException("Review pages did not connect to their prefabs.");
            SessionState.SetBool("PixelGuiReview.PrefabLinks", prefabLinks);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            File.WriteAllText(EvidencePath("unity-build.json"), JsonConvert.SerializeObject(new {
                generatedAt = DateTime.UtcNow.ToString("O"), unity = Application.unityVersion,
                builder = "AIToUGUILitePreviewBuilder.BuildAll", pageCount = result.builtPageCount,
                nodeCount = nodes.Count, prefabLinks, warnings = result.warnings, scene = ScenePath,
                integration = "independent review scene; game runtime not connected"
            }, Formatting.Indented));
            Debug.Log("PIXEL_GUI_BUILD: 9 pages generated by AIToUGUILitePreviewBuilder.BuildAll.");
        }

        [MenuItem("Neon Teahouse/Pixel GUI/Build and Verify Review")]
        public static void BuildAndVerify()
        {
            try { Build(); PixelGuiReviewVerification.Begin(); }
            catch (Exception exception) { Debug.LogException(exception); if (Application.isBatchMode) EditorApplication.Exit(1); }
        }

        public static string EvidencePath(string file) => Path.GetFullPath(Path.Combine(Application.dataPath, "../Design/PixelGui/review", file));

        private static void EnsureTextResources()
        {
            if (TMP_Settings.GetSettings() == null)
                throw new InvalidOperationException("Run Design/PixelGui/source/import-tmp-resources.py before starting Unity.");
        }

        private static void ImportSprites()
        {
            var catalog = JsonConvert.DeserializeObject<Catalog>(File.ReadAllText(Root + "/Data/sprite-catalog.json"));
            var slices = catalog.assets.ToDictionary(a => a.id, a => a.slice);
            foreach (var file in Directory.GetFiles(Root + "/Sprites", "*.png"))
            {
                var path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.spritePixelsPerUnit = 100;
                if (slices.TryGetValue(Path.GetFileNameWithoutExtension(file), out var s))
                    importer.spriteBorder = new Vector4(s[0], s[3], s[2], s[1]);
                importer.SaveAndReimport();
            }
        }

        private static TMP_FontAsset CreatePixelFont(LiteCompiledSiteBundle bundle)
        {
            const string fontPath = Root + "/Fonts/TeaPixel.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
                font = TMP_FontAsset.CreateFontAsset(source, 12, 1, GlyphRenderMode.RASTER_HINTED, 2048, 2048, AtlasPopulationMode.Dynamic);
                font.name = "TeaPixel";
                AssetDatabase.CreateAsset(font, fontPath);
                AssetDatabase.AddObjectToAsset(font.material, font);
                foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
            }
            var characters = string.Concat(bundle.pages.SelectMany(p => p.root.children).Select(n => n.text));
            characters += "茶馆交谈调茶茶后后室手账茶柜回顾设置切换茶态角色位预览未已响应连接游戏数据角色左右Live2D预留 ·0123456789";
            characters = new string(characters.Where(c => !char.IsControl(c)).Distinct().ToArray());
            if (!font.TryAddCharacters(characters, out var missing)) throw new InvalidOperationException("Pixel font missing characters: " + missing);
            foreach (var atlas in font.atlasTextures) { atlas.filterMode = FilterMode.Point; EditorUtility.SetDirty(atlas); }
            EditorUtility.SetDirty(font);
            return font;
        }

        private static string Attribute(LiteCompiledNodeDto node, string key) => node.attributes.First(a => a.name == key).value;
        private static Sprite LoadSprite(string id) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/" + id + ".png");

        private static void SkinNode(GameObject obj, LiteCompiledNodeDto node, TMP_FontAsset font)
        {
            obj.name = Attribute(node, "data-source-name");
            var metadata = obj.AddComponent<PixelGuiReviewNode>();
            metadata.nodeId = node.elementId;
            metadata.sourceName = obj.name;
            metadata.bindingKey = Attribute(node, "data-binding-key");
            metadata.previewTarget = Attribute(node, "data-preview-target");
            var spritePath = Attribute(node, "data-pixel-sprite");
            if (!string.IsNullOrEmpty(spritePath))
            {
                var image = obj.GetComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                image.color = Color.white;
                image.type = image.sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f / 3f;
                image.preserveAspect = node.controlType == "Image";
                image.raycastTarget = node.controlType == "Button";
            }
            var label = obj.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.enableAutoSizing = false;
                label.maxVisibleLines = 9999;
                label.overflowMode = TextOverflowModes.Masking;
                var height = float.Parse(node.layout.height.Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture);
                label.alignment = node.textStyle.textAlign == "center" ? TextAlignmentOptions.Center : node.textStyle.textAlign == "right" ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
                if (node.controlType == "Button")
                {
                    label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                    label.margin = new Vector4(32, 18, 32, 18);
                }
                else if (height >= 100) MakeScrollable(obj, label, height);
            }
            if (node.controlType == "Button")
            {
                var button = obj.GetComponent<Button>();
                var family = Attribute(node, "data-button-family");
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState {
                    highlightedSprite = LoadSprite("button-" + family + "-hover"),
                    pressedSprite = LoadSprite("button-" + family + "-pressed"),
                    selectedSprite = LoadSprite("button-" + family + "-selected"),
                    disabledSprite = LoadSprite("button-" + family + "-disabled")
                };
            }
            if (node.controlType == "Slider") ConfigureSlider(obj, float.Parse(Attribute(node, "data-preview-value")));
            if (node.elementId == "dialogue.background") ConfigureBackground(obj);
            if (node.elementId == "dialogue.actor1" || node.elementId == "dialogue.actor2") CreateGuide(obj, font, node.elementId.EndsWith("1") ? "角色 1 · Live2D 预留" : "角色 2 · Live2D 预留");
            if (Attribute(node, "data-initial-hidden") == "true") obj.SetActive(false);
        }

        private static void MakeScrollable(GameObject obj, TMP_Text original, float height)
        {
            var value = original.text;
            var font = original.font;
            var size = original.fontSize;
            var color = original.color;
            var align = original.alignment;
            var lineSpacing = original.lineSpacing;
            UnityEngine.Object.DestroyImmediate(original);
            var rootRect = (RectTransform)obj.transform;
            var image = obj.GetComponent<Image>() ?? obj.AddComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            var viewport = Child(rootRect, "TextViewport", Vector2.zero, rootRect.sizeDelta);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Child(viewport, "TextContent", Vector2.zero, new Vector2(rootRect.sizeDelta.x, height));
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.sizeDelta = new Vector2(0, height);
            var text = content.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.lineSpacing = lineSpacing;
            text.richText = false;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = align == TextAlignmentOptions.Center ? TextAlignmentOptions.Top : align == TextAlignmentOptions.Right ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            content.gameObject.AddComponent<LayoutElement>().minHeight = height;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = obj.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36;
        }

        private static void ConfigureSlider(GameObject obj, float value)
        {
            var slider = obj.GetComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.value = value;
            var track = obj.transform.Find("Track").GetComponent<Image>();
            track.sprite = LoadSprite("slider-track");
            track.color = Color.white;
            track.type = Image.Type.Sliced;
            track.pixelsPerUnitMultiplier = 1f / 3f;
            var fill = slider.fillRect.GetComponent<Image>();
            fill.sprite = LoadSprite("progress-fill");
            fill.color = Color.white;
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 1f / 3f;
            var handleArea = Child(obj.transform, "HandleArea", Vector2.zero, Vector2.zero);
            Stretch(handleArea);
            var handle = Child(handleArea, "Handle", Vector2.zero, new Vector2(54, 54));
            handle.anchorMin = handle.anchorMax = new Vector2(.5f, .5f);
            handle.pivot = new Vector2(.5f, .5f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = LoadSprite("slider-thumb");
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.value = value;
        }

        private static void ConfigureBackground(GameObject obj)
        {
            var rootRect = (RectTransform)obj.transform;
            obj.GetComponent<Image>().enabled = false;
            obj.AddComponent<RectMask2D>();
            var sprite = LoadSprite("tearoom");
            var width = rootRect.sizeDelta.y * sprite.rect.width / sprite.rect.height;
            var art = Child(rootRect, "TeaRoomArt", new Vector2((rootRect.sizeDelta.x - width) / 2, 0), new Vector2(width, rootRect.sizeDelta.y));
            art.gameObject.AddComponent<Image>().sprite = sprite;
            art.GetComponent<Image>().raycastTarget = false;
            var mask = Child(rootRect, "ForegroundFade", Vector2.zero, rootRect.sizeDelta);
            mask.gameObject.AddComponent<Image>().sprite = LoadSprite("tearoom-mask");
            mask.GetComponent<Image>().raycastTarget = false;
            rootRect.SetAsFirstSibling();
        }

        private static void CreateGuide(GameObject obj, TMP_FontAsset font, string text)
        {
            var guide = Child(obj.transform, "PlacementGuide", Vector2.zero, new Vector2(430, 345));
            foreach (var edge in new[] { new Rect(0,0,430,2), new Rect(0,343,430,2), new Rect(0,0,2,345), new Rect(428,0,2,345) })
            {
                var line = Child(guide, "GuideEdge", new Vector2(edge.x,edge.y), new Vector2(edge.width,edge.height));
                var image = line.gameObject.AddComponent<Image>();
                image.color = new Color32(212,180,119,95);
                image.raycastTarget = false;
            }
            var label = Child(guide, "GuideLabel", new Vector2(0,285), new Vector2(430,45));
            AddText(label, font, text, 24, new Color32(233,222,195,255));
        }

        private static void BuildToolbar(PixelGuiReviewController controller, TMP_FontAsset font)
        {
            var bar = Child(controller.transform, "ReviewToolbar", Vector2.zero, new Vector2(1920, 42));
            controller.reviewToolbar = bar.gameObject;
            var labels = new[] { "茶馆","交谈","调茶","茶后","后室","手账","茶柜","回顾","设置" };
            for (var i = 0; i < controller.pageIds.Length; i++)
            {
                var button = ToolbarButton(bar, font, labels[i], 12 + i * 106, 100);
                var id = controller.pageIds[i];
                UnityEventTools.AddStringPersistentListener(button.onClick, controller.ShowPage, id);
            }
            UnityEventTools.AddPersistentListener(ToolbarButton(bar,font,"切换茶态",980,180).onClick,controller.ToggleTeaReady);
            UnityEventTools.AddPersistentListener(ToolbarButton(bar,font,"角色位",1170,150).onClick,controller.ToggleActorGuides);
            var status = Child(bar,"PreviewStatus",new Vector2(1340,5),new Vector2(560,32));
            controller.status = AddText(status,font,"预览：未调茶",20,new Color32(149,171,160,255));
        }

        private static Button ToolbarButton(Transform parent, TMP_FontAsset font, string title, float x, float width)
        {
            var rect = Child(parent,title,new Vector2(x,4),new Vector2(width,34));
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color32(30,44,49,255);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = AddText(Child(rect,"Label",Vector2.zero,new Vector2(width,34)),font,title,20,new Color32(212,180,119,255));
            text.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private static TMP_Text AddText(RectTransform rect, TMP_FontAsset font, string value, float size, Color color)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.richText = false;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        private static RectTransform Child(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = new Vector2(0,1);
            rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(position.x,-position.y);
            rect.sizeDelta = size;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
#endif
