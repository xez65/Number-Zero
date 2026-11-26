#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using AIToUGUI.Lite;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGuiJournal
{
    public static class JournalUnityBuilder
    {
        public const string Root = "Assets/NeonTeahouse/PixelGuiJournalReview";
        public const string ScenePath = Root + "/Scenes/JournalPreview.unity";
        public const string PrefabPath = Root + "/Prefabs/JournalPage.prefab";
        [Serializable] private sealed class PageConfig { public string pageId; public string evidenceDirectory; public string approvedSnapshot; public string htmlApproval; public string approvalRevision; public int generatedPageCount; public int generatedNodeCount; }
        private static TMP_FontAsset font;
        private static string Absolute(string p) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", p));
        private static Color ColorOf(string value) { ColorUtility.TryParseHtmlString(value, out var c); return c; }
        private static string Attribute(LiteCompiledNodeDto node, string key) => node.attributes.FirstOrDefault(a => a.name == key)?.value ?? "";
        private static void NewReport(string name, object value)
        {
            var current = ReadPageConfig();
            var file = Path.Combine(Absolute(current.evidenceDirectory), name);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream)) writer.Write(JsonConvert.SerializeObject(value, Formatting.Indented));
        }
        private static PageConfig ReadPageConfig()
        {
            var current = JsonConvert.DeserializeObject<PageConfig>(File.ReadAllText(Absolute(Root + "/Data/current-page.json")));
            if (current == null || current.pageId != "journal" || current.htmlApproval != "approved" || current.generatedPageCount != 1 || current.generatedNodeCount != 22)
                throw new InvalidOperationException("Only the approved 22-node journal page is authorized.");
            var evidence = Absolute(current.evidenceDirectory ?? string.Empty);
            var prefix = Absolute("Design/PixelGuiNext/review/journal") + Path.DirectorySeparatorChar;
            if (!evidence.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Journal evidence must remain under Design/PixelGuiNext/review/journal.");
            return current;
        }
        private static Dictionary<string, string> InputHashes()
        {
            var paths = new[]
            {
                "Design/PixelGuiNext/pages/journal.json",
                "Design/PixelGuiNext/states/journal.json",
                "Design/PixelGuiNext/html/journal.html",
                "Design/PixelGuiNext/html/journal.css",
                "Design/PixelGuiNext/html/journal-data.js",
                "Design/PixelGuiNext/html/journal-editor.js",
                Root + "/Data/compiled-site.json"
            };
            return paths.ToDictionary(path => path, path => Sha256(Absolute(path)));
        }
        private static string Sha256(string path)
        {
            using (var algorithm = SHA256.Create())
            using (var stream = File.OpenRead(path)) return BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
        }
        public static void Build()
        {
            if (!Application.isBatchMode)
            {
                Debug.LogError("Journal building is restricted to an explicitly configured batch editor.");
                return;
            }
            try
            {
                var args = Environment.GetCommandLineArgs();
                var index = Array.IndexOf(args, "--journal-build-round");
                var current = ReadPageConfig();
                if (index < 0 || index + 1 >= args.Length || !System.Text.RegularExpressions.Regex.IsMatch(args[index + 1], @"\Aunity-r[1-9][0-9]*\z") ||
                    Path.GetFileName(Absolute(current.evidenceDirectory)) != args[index + 1])
                    throw new InvalidOperationException("Specify --journal-build-round matching the prepared evidence round.");
                BuildInternal();
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static void BuildInternal()
        {
            var current = ReadPageConfig();
            var evidence = Absolute(current.evidenceDirectory);
            if (File.Exists(Path.Combine(evidence, "unity-build.json"))) throw new IOException("Refusing to overwrite Unity build evidence.");
            foreach (var output in new[] { ScenePath, PrefabPath, Root + "/Fonts/TeaPixel_journal.asset" })
                if (File.Exists(Absolute(output)) || File.Exists(Absolute(output + ".meta")))
                    throw new IOException("Refusing to overwrite generated journal output: " + output);
            var inputHashes = InputHashes();
            var audit = JObject.Parse(File.ReadAllText(Absolute(Root + "/Data/input-audit.json")));
            if ((string)audit["approval"]?["status"] != "user-approved" || (string)audit["approval"]?["pageId"] != "journal") throw new InvalidOperationException("Missing journal HTML approval.");
            foreach (var input in audit["inputs"])
            {
                var path = "Design/PixelGuiNext/" + (string)input["file"];
                if (inputHashes[path] != (string)input["sha256"]) throw new InvalidOperationException("Approved journal input changed: " + path);
            }
            if (inputHashes[Root + "/Data/compiled-site.json"] != (string)audit["generatedInput"]?["sha256"]) throw new InvalidOperationException("Journal compiled input hash changed.");
            foreach (var asset in audit["assets"])
                if (Sha256(Absolute((string)asset["unityPath"])) != (string)asset["sha256"]) throw new InvalidOperationException("Journal sprite hash changed: " + (string)asset["unityPath"]);
            NewReport("unity-build-started.json", new { startedAt = DateTime.UtcNow.ToString("O"), evidenceDirectory = current.evidenceDirectory, inputSha256 = inputHashes });
            AssetDatabase.Refresh();
            ImportSprites();
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/compiled-site.json");
            var parsed = AIToUGUILiteBundleParser.Parse(source);
            if (!parsed.IsValid || parsed.Warnings.Count != 0 || parsed.Bundle.pages.Length != 1 || parsed.Bundle.pages[0].pageId != "journal" || parsed.Bundle.pages[0].root.children.Length != 22)
                throw new InvalidOperationException("Lite must parse exactly the approved 22-node journal page without warnings.");
            font = CreateFont(parsed.Bundle.pages[0].root.children);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var canvas = new GameObject("JournalPreviewCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var mountObject = new GameObject("JournalMount", typeof(RectTransform), typeof(AIToUGUILitePreviewMount));
            mountObject.transform.SetParent(canvas.transform, false); var mountRect = (RectTransform)mountObject.transform; mountRect.anchorMin=Vector2.zero; mountRect.anchorMax=Vector2.one; mountRect.offsetMin=Vector2.zero; mountRect.offsetMax=Vector2.zero;
            var mount = mountObject.GetComponent<AIToUGUILitePreviewMount>();
            var built = AIToUGUILitePreviewBuilder.BuildAll(parsed, mount, new AIToUGUILitePreviewBuildOptions { defaultFontOverride = font });
            if (built.builtPageCount != 1 || built.warnings.Count != 0) throw new InvalidOperationException("Lite BuildAll rejected journal: " + string.Join(";", built.warnings));
            var page = built.builtRoots.Single(); page.name = "JournalPage"; Stretch((RectTransform)page.transform);
            foreach (var node in parsed.Bundle.pages[0].root.children)
            {
                var child = page.transform.Find(node.name); if (!child) throw new InvalidOperationException("Missing Lite node: " + node.elementId);
                Skin(child.gameObject, node);
            }
            var rootImage = page.GetComponent<Image>() ?? page.AddComponent<Image>(); rootImage.color = ColorOf("#171c27"); rootImage.raycastTarget = false;
            page.transform.SetParent(canvas.transform, false);
            UnityEngine.Object.DestroyImmediate(mountObject);
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            var camera = new GameObject("JournalPreviewCamera", typeof(Camera)).GetComponent<Camera>(); camera.tag = "MainCamera"; camera.transform.position = new Vector3(0,0,-10); camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = ColorOf("#171c27");
            PrefabUtility.SaveAsPrefabAssetAndConnect(page, PrefabPath, InteractionMode.AutomatedAction);
            if (!EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath)) throw new IOException("Journal scene save failed.");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath); if (!prefab || prefab.GetComponentsInChildren<MonoBehaviour>(true).Any(m => m == null)) throw new InvalidOperationException("Saved journal prefab has missing components.");
            var dependencies = AssetDatabase.GetDependencies(new[] { ScenePath, PrefabPath }, true);
            var allowedDependencies = new[] { Root + "/", "Assets/AI_UGUI_Creator/AIToUGUI_LITE/", "Assets/AIToUGUI_LITE/", "Assets/NeonTeahouse/PixelGuiSettingsReview/TmpEssentials/" };
            var escaped = dependencies.Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) && !allowedDependencies.Any(prefix => p.StartsWith(prefix, StringComparison.Ordinal))).ToArray(); if (escaped.Length != 0) throw new InvalidOperationException("Journal package references escaped isolated root: " + string.Join(";", escaped));
            NewReport("unity-build.json", new { generatedAt=DateTime.UtcNow.ToString("O"), unity=Application.unityVersion, pageId="journal", parser="AIToUGUILiteBundleParser.Parse", builder="AIToUGUILitePreviewBuilder.BuildAll", parse=new { isValid=parsed.IsValid, warningCount=parsed.Warnings.Count, warnings=parsed.Warnings.ToArray() }, build=new { builtPageCount=built.builtPageCount, clearedCount=built.clearedCount, warningCount=built.warnings.Count, warnings=built.warnings.ToArray() }, generatedPageCount=built.builtPageCount, generatedNodeCount=parsed.Bundle.pages[0].root.children.Length, inputSha256=InputHashes(), scene=ScenePath, prefab=PrefabPath, evidenceDirectory=current.evidenceDirectory, approvedSnapshot=current.approvedSnapshot, htmlApproval=current.htmlApproval, approvalRevision=current.approvalRevision, integration="previewOnly; no formal game save or navigation" });
            Debug.Log("JOURNAL_BUILD_COMPLETE " + PrefabPath);
        }
        private static void ImportSprites()
        {
            var catalog = JObject.Parse(File.ReadAllText(Absolute(Root + "/Data/sprite-catalog.json")))["assets"]
                .ToDictionary(asset => (string)asset["unityPath"]);
            foreach (var file in Directory.GetFiles(Absolute(Root + "/Sprites"), "*.png"))
            {
                var path = Root + "/Sprites/" + Path.GetFileName(file);
                var slice = catalog[path]["slice"].Values<float>().ToArray();
                if (slice.Length != 4 || slice.Any(value => float.IsNaN(value) || float.IsInfinity(value) || value < 0))
                    throw new InvalidOperationException("Invalid journal sprite border: " + path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer) throw new InvalidOperationException("Missing journal sprite importer: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new Vector4(slice[0], slice[3], slice[2], slice[1]);
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }
        private static TMP_FontAsset CreateFont(LiteCompiledNodeDto[] nodes)
        {
            var path = Root + "/Fonts/TeaPixel_journal.asset"; var result = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (!result)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/fusion-pixel-12px-mono-zh_hans.ttf"); result = TMP_FontAsset.CreateFontAsset(source,12,1,GlyphRenderMode.RASTER_HINTED,2048,2048,AtlasPopulationMode.Dynamic); result.name="TeaPixel_journal"; AssetDatabase.CreateAsset(result,path); AssetDatabase.AddObjectToAsset(result.material,result); foreach(var atlas in result.atlasTextures) AssetDatabase.AddObjectToAsset(atlas,result);
            }
            var text = string.Concat(nodes.Select(n => n.text + Attribute(n, "data-placeholder"))) + File.ReadAllText(Absolute(Root + "/Data/journal-states.json")); var chars = new string(text.Where(c => !char.IsControl(c)).Distinct().ToArray()); if(!result.TryAddCharacters(chars,out var missing) && !string.IsNullOrEmpty(missing)) throw new InvalidOperationException("Missing journal font glyphs: "+missing); foreach(var atlas in result.atlasTextures) atlas.filterMode=FilterMode.Point; EditorUtility.SetDirty(result); return result;
        }
        private static void Skin(GameObject obj, LiteCompiledNodeDto node)
        {
            var image = obj.GetComponent<Image>();
            var spritePath = Attribute(node, "data-pixel-sprite");
            if (!string.IsNullOrEmpty(spritePath))
            {
                if (!image) image = obj.AddComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (!image.sprite) throw new FileNotFoundException(spritePath);
                image.color = Color.white;
                image.type = image.sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f / 3f;
            }
            else if (image) image.color = Color.clear;
            if (node.controlType == "Input")
            {
                if (!image) image = obj.AddComponent<Image>();
                image.color = new Color(1f, 1f, 1f, 0.001f);
                var input = obj.GetComponent<TMP_InputField>();
                if (!input) throw new InvalidOperationException("Lite input missing: " + node.elementId);
                input.targetGraphic = image;
                input.characterLimit = int.Parse(Attribute(node, "data-max-length"));
                input.lineType = Attribute(node, "data-input-mode") == "multiline" ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
                var placeholder = input.placeholder as TMP_Text;
                if (placeholder) placeholder.text = Attribute(node, "data-placeholder");
                if (!input.textViewport.GetComponent<RectMask2D>()) input.textViewport.gameObject.AddComponent<RectMask2D>();
            }
            if (image) image.raycastTarget = node.controlType == "Button" || node.controlType == "Input";
            foreach (var label in obj.GetComponentsInChildren<TMP_Text>(true))
            {
                label.font = font; label.richText = false; label.enableAutoSizing = false;
                label.overflowMode = TextOverflowModes.Overflow; label.raycastTarget = false;
                label.alignment = node.textStyle.textAlign == "center" ? TextAlignmentOptions.Center : node.textStyle.textAlign == "right" ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            }
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=Vector2.zero; rect.offsetMax=Vector2.zero; }
    }
}
#endif
