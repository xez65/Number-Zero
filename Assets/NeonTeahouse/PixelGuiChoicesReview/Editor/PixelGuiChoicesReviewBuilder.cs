#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using AIToUGUI.Lite;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Physics;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    public static class PixelGuiChoicesReviewBuilder
    {
        public const string Root = "Assets/NeonTeahouse/PixelGuiChoicesReview";
        public const string ScenePath = Root + "/Scenes/PixelGuiChoicesReview.unity";
        public const string PrefabPath = Root + "/Prefabs/PixelGuiChoices_choices.prefab";
        public sealed class Configuration { public string pageId, evidenceDirectory, approvedSnapshot, htmlApproval; public int generatedPageCount; }
        public static string ProjectPath(string path) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
        public static Configuration Config()
        {
            var config = JsonConvert.DeserializeObject<Configuration>(File.ReadAllText(ProjectPath(Root + "/Data/current-page.json")));
            if (config.pageId != "choices" || config.htmlApproval != "approved" || config.generatedPageCount != 1)
                throw new InvalidOperationException("Only the approved choices page is authorized.");
            var evidence = ProjectPath(config.evidenceDirectory);
            if (!evidence.StartsWith(ProjectPath("Design/PixelGuiNext/review/choices") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Evidence must remain within the choices review directory.");
            return config;
        }
        public static void WriteReport(string name, object report) => WriteNew(name, System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(report, Formatting.Indented)));
        public static void WriteNew(string name, byte[] bytes)
        {
            var path = Path.Combine(ProjectPath(Config().evidenceDirectory), name);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) stream.Write(bytes, 0, bytes.Length);
        }
        public static object Invocation()
        {
            var arguments = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(arguments, "-executeMethod");
            return new { arguments, projectPath = ProjectPath(""), executeMethod = index >= 0 ? arguments[index + 1] : "EditMode generation test" };
        }
        [MenuItem("Neon Teahouse/Choices/Open Review")]
        public static void OpenReview()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        public static void BuildAndVerify()
        {
            try
            {
                var evidence = ProjectPath(Config().evidenceDirectory);
                if (Directory.Exists(evidence) && Directory.GetFiles(evidence, "unity-*").Any())
                    throw new IOException("Choose a fresh evidence round before generating Unity outputs.");
                PixelGuiChoicesReviewVerification.Arm();
                Build();
                PixelGuiChoicesReviewVerification.Begin();
            }
            catch (Exception e) { Debug.LogException(e); PixelGuiChoicesReviewVerification.Fail(e); }
        }
        public static void Build()
        {
            var config = Config();
            foreach (var folder in new[] { "Fonts", "Prefabs", "Scenes", "Rendering" }) Directory.CreateDirectory(ProjectPath(Root + "/" + folder));
            AssetDatabase.Refresh();
            var parsed = AIToUGUILiteBundleParser.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/compiled-site.json"));
            if (!parsed.IsValid || parsed.Warnings.Count != 0 || parsed.Bundle.pages.Length != 1 || parsed.Bundle.pages[0].pageId != "choices" || parsed.Bundle.pages[0].root.children.Length != 14)
                throw new InvalidOperationException("Lite must parse exactly the approved 14-node choices page without warnings.");
            var font = CreateFont(parsed.Bundle);
            var scene = EditorSceneManager.OpenScene(PixelGuiNextReviewBuilder.ScenePath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not create independent scene.");
            var navigation = UnityEngine.Object.FindAnyObjectByType<PixelGuiNextReviewController>();
            var index = Array.IndexOf(navigation.pageIds, "choices");
            UnityEngine.Object.DestroyImmediate(navigation.pages[index]);
            var mount = navigation.GetComponentInChildren<AIToUGUILitePreviewMount>();
            var clear = mount.clearBeforePreview;
            mount.clearBeforePreview = false;
            var built = AIToUGUILitePreviewBuilder.BuildAll(parsed, mount, new AIToUGUILitePreviewBuildOptions { defaultFontOverride = font });
            mount.clearBeforePreview = clear;
            if (built.builtPageCount != 1 || built.warnings.Count != 0) throw new InvalidOperationException("Lite BuildAll rejected choices: " + string.Join(";", built.warnings));
            var page = built.builtRoots.Single();
            page.name = "PixelGuiChoices_choices";
            foreach (var node in parsed.Bundle.pages[0].root.children) Skin(page.transform.Find(node.name).gameObject, node, font);
            var nodes = page.GetComponentsInChildren<PixelGuiReviewNode>(true).ToDictionary(n => n.nodeId);
            Background((RectTransform)nodes["choices.background"].transform);
            Shade(nodes["choices.sceneShade"].gameObject);
            var uiCamera = Camera.main;
            ConfigurePipeline(uiCamera);
            var player = BuildModels(page);
            var surface = (RectTransform)player.surface.transform;
            surface.SetSiblingIndex(nodes["choices.sceneShade"].transform.GetSiblingIndex() + 1);
            navigation.pages[index] = page;
            var controller = page.AddComponent<PixelGuiChoicesReviewController>();
            var host = navigation.gameObject.AddComponent<PixelGuiChoicesReviewHost>();
            host.navigation = navigation;
            host.choices = controller;
            host.receptionBody = ResponseLabel(navigation);
            host.receptionBody.font = font;
            controller.player = player;
            controller.options = nodes["choices.options"].GetComponent<ScrollRect>();
            controller.options.horizontal = false;
            controller.options.vertical = true;
            controller.options.movementType = ScrollRect.MovementType.Clamped;
            controller.options.scrollSensitivity = 60;
            var viewportImage = controller.options.viewport.GetComponent<Image>();
            viewportImage.color = Color.white;
            var optionImage = controller.options.GetComponent<Image>();
            if (optionImage) optionImage.enabled = false;
            controller.speaker = nodes["choices.speaker"].GetComponentInChildren<TMP_Text>();
            controller.question = nodes["choices.question"].GetComponentInChildren<TMP_Text>();
            controller.font = font;
            controller.sampleData = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/choices-states.json");
            controller.normal = Sprite("button-choice-normal"); controller.hover = Sprite("button-choice-hover");
            controller.pressed = Sprite("button-choice-pressed"); controller.selected = Sprite("button-choice-selected"); controller.disabled = Sprite("button-choice-disabled");
            SampleToolbar(controller);
            controller.Initialize(navigation, host.receptionBody);
            controller.ApplySample("two");
            navigation.ShowPage("choices");
            var savedPage = PrefabUtility.SaveAsPrefabAsset(page, PrefabPath);
            foreach (var model in savedPage.GetComponentsInChildren<CubismModel>(true))
                CubismModel.ResetNonSerializedFields(model);
            var parent = page.transform.parent;
            var sibling = page.transform.GetSiblingIndex();
            UnityEngine.Object.DestroyImmediate(page);
            page = (GameObject)PrefabUtility.InstantiatePrefab(savedPage, parent);
            page.transform.SetSiblingIndex(sibling);
            navigation.pages[index] = page;
            host.choices = page.GetComponent<PixelGuiChoicesReviewController>();
            host.choices.Initialize(navigation, host.receptionBody);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save choices scene.");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            WriteReport("unity-build.json", new {
                generatedAt = DateTime.UtcNow.ToString("O"), unity = Application.unityVersion, pageId = "choices",
                parser = "AIToUGUILiteBundleParser.Parse", builder = "AIToUGUILitePreviewBuilder.BuildAll",
                generatedPageCount = built.builtPageCount, generatedNodeCount = 14, pageCount = 10, supportPageCount = 9,
                warnings = built.warnings, scene = ScenePath, prefab = PrefabPath, invocation = Invocation(),
                approvedSnapshot = config.approvedSnapshot, htmlApproval = config.htmlApproval,
                integration = "Independent preview with two native models; no formal story or save system"
            });
        }
        static TMP_Text ResponseLabel(PixelGuiNextReviewController navigation)
        {
            var source = navigation.guestBody.GetComponentInChildren<TMP_Text>(true);
            var label = UnityEngine.Object.Instantiate(source, source.transform.parent, false);
            label.name = "ChoicesPreviewResponse";
            var size = source.rectTransform.rect.size;
            label.rectTransform.SetParent(navigation.guestBody.transform.parent, true);
            // Preserve the guest label's rendered rectangle without its visibility dependency.
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0, 1);
            label.rectTransform.sizeDelta = size;
            label.rectTransform.position = source.rectTransform.position;
            var fitter = label.GetComponent<ContentSizeFitter>();
            if (fitter) UnityEngine.Object.DestroyImmediate(fitter);
            label.text = "";
            label.raycastTarget = false;
            label.gameObject.SetActive(false);
            return label;
        }
        static string Attr(LiteCompiledNodeDto node, string key) => node.attributes.FirstOrDefault(a => a.name == key)?.value ?? "";
        static Sprite Sprite(string id)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PixelGuiReviewBuilder.Root + "/Sprites/" + id + ".png");
            if (!sprite) throw new FileNotFoundException("Approved sprite missing: " + id);
            return sprite;
        }
        static void Skin(GameObject obj, LiteCompiledNodeDto node, TMP_FontAsset font)
        {
            obj.name = Attr(node, "data-source-name");
            var meta = obj.AddComponent<PixelGuiReviewNode>();
            meta.nodeId = node.elementId; meta.sourceName = obj.name;
            meta.bindingKey = Attr(node, "data-binding-key"); meta.previewTarget = Attr(node, "data-preview-target");
            var image = obj.GetComponent<Image>();
            var spritePath = Attr(node, "data-pixel-sprite");
            if (!string.IsNullOrEmpty(spritePath))
            {
                if (!image) image = obj.AddComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (!image.sprite) throw new FileNotFoundException(spritePath);
                image.color = Color.white; image.type = image.sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f / 3f;
            }
            else if (image) image.color = Color.clear;
            if (image) image.raycastTarget = node.controlType == "Button";
            foreach (var label in obj.GetComponentsInChildren<TMP_Text>(true))
            {
                label.font = font; label.richText = false; label.enableAutoSizing = false;
                label.textWrappingMode = TextWrappingModes.Normal; label.overflowMode = TextOverflowModes.Overflow; label.raycastTarget = false;
                label.alignment = node.textStyle.textAlign == "center" ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
                if (node.controlType == "Button") label.margin = new Vector4(32, 18, 32, 18);
            }
            var button = obj.GetComponent<Button>();
            if (button)
            {
                var family = Attr(node, "data-button-family");
                button.transition = Selectable.Transition.SpriteSwap; button.targetGraphic = image;
                button.spriteState = new SpriteState { highlightedSprite = Sprite("button-" + family + "-hover"), pressedSprite = Sprite("button-" + family + "-pressed"), selectedSprite = Sprite("button-" + family + "-selected"), disabledSprite = Sprite("button-" + family + "-disabled") };
            }
        }
        static TMP_FontAsset CreateFont(LiteCompiledSiteBundle bundle)
        {
            var path = Root + "/Fonts/TeaPixel_choices.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (!font)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
                font = TMP_FontAsset.CreateFontAsset(source, 12, 1, GlyphRenderMode.RASTER_HINTED, 2048, 2048, AtlasPopulationMode.Dynamic);
                font.name = "TeaPixel_choices"; font.material.name = "TeaPixel_choices Material";
                AssetDatabase.CreateAsset(font, path); AssetDatabase.AddObjectToAsset(font.material, font);
                foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
            }
            var serialized = new SerializedObject(font);
            serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo();
            var text = string.Concat(bundle.pages[0].root.children.Select(n => n.text)) + File.ReadAllText(ProjectPath(Root + "/Data/choices-states.json")) + "本次预览回应：两项回应多项回应长句与滚动包含禁用回应";
            var requested = new string(text.Where(c => !char.IsControl(c)).Distinct().ToArray());
            var absent = new string(requested.Where(c => !font.HasCharacter(c)).ToArray());
            if (absent.Length != 0 && !font.TryAddCharacters(absent, out var missing)) throw new InvalidOperationException("Choices font missing glyphs: " + missing);
            foreach (var atlas in font.atlasTextures) { atlas.filterMode = FilterMode.Point; EditorUtility.SetDirty(atlas); }
            EditorUtility.SetDirty(font); return font;
        }
        static void Background(RectTransform rect)
        {
            var image = rect.GetComponent<Image>(); var sprite = image.sprite; image.enabled = false;
            rect.gameObject.AddComponent<RectMask2D>();
            var scale = Mathf.Max(1920 / sprite.rect.width, 1080 / sprite.rect.height);
            var art = PixelGuiChoicesReviewController.Rect(rect, "SceneArt", (1920 - sprite.rect.width * scale) / 2, 0, sprite.rect.width * scale, sprite.rect.height * scale);
            var graphic = art.gameObject.AddComponent<Image>(); graphic.sprite = sprite; graphic.raycastTarget = false;
        }
        static float Ramp(float position, float[] stops, float[] values)
        {
            for (var i = 1; i < stops.Length; i++) if (position <= stops[i]) return Mathf.Lerp(values[i - 1], values[i], Mathf.InverseLerp(stops[i - 1], stops[i], position));
            return values[values.Length - 1];
        }
        static void Shade(GameObject obj)
        {
            var image = obj.GetComponent<Image>(); if (image) UnityEngine.Object.DestroyImmediate(image);
            var path = Root + "/Rendering/ChoicesShade.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                texture = new Texture2D(192, 108, TextureFormat.RGBA32, false); texture.name = "ChoicesShade"; texture.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color[192 * 108];
                for (var y = 0; y < 108; y++) for (var x = 0; x < 192; x++)
                {
                    var a = Ramp(x / 191f, new[] { 0f, .42f, 1f }, new[] { 107 / 255f, 16 / 255f, 64 / 255f });
                    var b = Ramp(1 - y / 107f, new[] { 0f, .3f, .64f, 1f }, new[] { 56 / 255f, 0f, 80 / 255f, 217 / 255f });
                    pixels[y * 192 + x] = new Color(23 / 255f, 28 / 255f, 39 / 255f, 1 - (1 - a) * (1 - b));
                }
                texture.SetPixels(pixels); texture.Apply(); AssetDatabase.CreateAsset(texture, path);
            }
            var raw = obj.AddComponent<RawImage>(); raw.texture = texture; raw.raycastTarget = false;
        }
        static void ConfigurePipeline(Camera uiCamera)
        {
            var uiPath = Root + "/Rendering/ChoicesUIRenderer.asset";
            var ui = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(uiPath);
            if (!ui) { ui = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(ui, uiPath); }
            var modelPath = Root + "/Rendering/ChoicesModelRenderer.asset";
            if (!AssetDatabase.LoadAssetAtPath<UniversalRendererData>(modelPath) && !AssetDatabase.CopyAsset("Assets/Live2D/Cubism/Rendering/URP/CubismURPRenderer.asset", modelPath)) throw new IOException("Could not copy Cubism renderer.");
            var pipelinePath = Root + "/Rendering/ChoicesPipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (!pipeline) { pipeline = UniversalRenderPipelineAsset.Create(ui); AssetDatabase.CreateAsset(pipeline, pipelinePath); }
            var serialized = new SerializedObject(pipeline);
            var renderers = serialized.FindProperty("m_RendererDataList"); renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = ui;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(modelPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            pipeline.supportsHDR = false; pipeline.msaaSampleCount = 1;
            // An independent preview must not change the formal game's saved quality or
            // default pipeline. The preview host owns a temporary runtime override instead.
            var scope = uiCamera.gameObject.GetComponent<PixelGuiChoicesPipelineScope>() ??
                uiCamera.gameObject.AddComponent<PixelGuiChoicesPipelineScope>();
            scope.pipeline = pipeline;
            uiCamera.GetUniversalAdditionalCameraData().SetRenderer(0);
            uiCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            uiCamera.cullingMask = ~(1 << 30);
        }
        static PixelGuiChoicesModelPlayer BuildModels(GameObject page)
        {
            var player = page.AddComponent<PixelGuiChoicesModelPlayer>();
            var stage = new GameObject("ChoicesNativeStage").transform; stage.SetParent(page.transform, false);
            player.stage = stage;
            var camera = new GameObject("ChoicesModelCamera", typeof(Camera)).GetComponent<Camera>(); camera.transform.SetParent(stage, false);
            camera.transform.position = new Vector3(0, 0, -10); camera.orthographic = true; camera.orthographicSize = 5.4f; camera.aspect = 1920f / 1080;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear; camera.allowHDR = false; camera.allowMSAA = false; camera.cullingMask = 1 << 30;
            camera.GetUniversalAdditionalCameraData().SetRenderer(1); camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var path = Root + "/Rendering/ChoicesModels.renderTexture";
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (!rt) { rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { name = "ChoicesModels", antiAliasing = 1 }; AssetDatabase.CreateAsset(rt, path); }
            camera.targetTexture = rt; player.modelCamera = camera; player.template = rt;
            var surface = PixelGuiChoicesReviewController.Rect(page.transform, "Live2D", 0, 0, 1920, 1080).gameObject.AddComponent<RawImage>();
            surface.texture = rt; surface.raycastTarget = false;
            var materialPath = Root + "/Rendering/ChoicesComposite.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material) { material = new Material(Shader.Find("NeonTeahouse/ChoicesPremultipliedUI")); AssetDatabase.CreateAsset(material, materialPath); }
            surface.material = material; player.surface = surface;
            player.actors = new[] { Actor(stage, "taki", "Taki_01", "0003", 30), Actor(stage, "soyo", "FireSoyo_01", "0378", 456) };
            return player;
        }
        static PixelGuiChoicesModelPlayer.Actor Actor(Transform parent, string key, string name, string motion, float x)
        {
            var path = Root + "/Models/" + key;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path + "/" + name + ".prefab");
            if (!prefab) throw new FileNotFoundException("Imported model Prefab missing: " + name);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            var model = obj.GetComponent<CubismModel>(); var info = model.CanvasInformation;
            var fit = Mathf.Min(420 / info.CanvasWidth, 920 / info.CanvasHeight);
            var width = fit * info.CanvasWidth; var height = fit * info.CanvasHeight; var scale = .01f * fit * info.PixelsPerUnit;
            obj.transform.localScale = new Vector3(scale, scale, 1);
            obj.transform.localPosition = new Vector3(.01f * (x + 210 - 960) - scale * (info.CanvasWidth / 2 - info.CanvasOriginX) / info.PixelsPerUnit, .01f * (540 - 1040 + height / 2) - scale * (info.CanvasHeight / 2 - info.CanvasOriginY) / info.PixelsPerUnit, 0);
            foreach (var transform in obj.GetComponentsInChildren<Transform>(true)) transform.gameObject.layer = 30;
            var animator = obj.GetComponent<Animator>(); if (animator) animator.enabled = false;
            foreach (var component in obj.GetComponents<MonoBehaviour>())
                if (new[] { "CubismFadeController", "CubismPoseController", "CubismExpressionController", "CubismParametersInspector", "CubismPartsInspector" }.Contains(component.GetType().Name)) component.enabled = false;
            return new PixelGuiChoicesModelPlayer.Actor { key = key, model = model, clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path + "/motions/" + motion + ".anim"), store = obj.GetComponent<CubismParameterStore>(), physics = obj.GetComponent<CubismPhysicsController>() };
        }
        static void SampleToolbar(PixelGuiChoicesReviewController controller)
        {
            var bar = PixelGuiChoicesReviewController.Rect(controller.transform, "ChoicesSamples", 20, 54, 850, 42);
            controller.sampleToolbar = bar.gameObject;
            var samples = JsonConvert.DeserializeObject<PixelGuiChoicesReviewController.SampleSet>(controller.sampleData.text).samples;
            for (var i = 0; i < samples.Length; i++)
            {
                var rect = PixelGuiChoicesReviewController.Rect(bar, samples[i].id, i * 210, 0, 200, 38);
                var image = rect.gameObject.AddComponent<Image>(); image.color = new Color32(30, 44, 49, 255);
                var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
                var text = PixelGuiChoicesReviewController.Rect(rect, "Label", 0, 0, 200, 38).gameObject.AddComponent<TextMeshProUGUI>();
                text.font = controller.font; text.fontSize = 20; text.text = samples[i].label; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; text.richText = false;
                UnityEventTools.AddStringPersistentListener(button.onClick, controller.ApplySample, samples[i].id);
            }
        }
    }
}
#endif
