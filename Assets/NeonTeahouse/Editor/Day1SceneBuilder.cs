using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Live2D.Cubism.Editor.OriginalWorkflow;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Framework.MotionFade;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Generates the playable Day 1 vertical-slice scene from canonical data,
    /// art, and the FengChuanXiang Live2D model. The build is deterministic
    /// and idempotent: every call replaces the scene with the same content
    /// and registers it exactly once in EditorBuildSettings.
    /// </summary>
    public static class Day1SceneBuilder
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string Day1JsonPath = "Assets/NeonTeahouse/Data/day1.json";
        private const string TeaJsonPath = "Assets/NeonTeahouse/Data/tea.json";
        private const string BackgroundMaterialPath =
            "Assets/NeonTeahouse/Art/Day1/background/day1-background-opaque.mat";
        private const string StaticSuyoPath = "Assets/NeonTeahouse/Art/Day1/character/suyo.png";
        private const string UiArtRoot = "Assets/NeonTeahouse/Art/Day1/ui/";
        private const string IconArtRoot = "Assets/NeonTeahouse/Art/Day1/icons/actions/";
        private const int BuildNight = Day1Nights.FirstNight;
        private const string FengPrefabPath =
            "Assets/Live2D/Models/FengChuanXiang/FengChuanXiang.prefab";
        private const string FengModelJsonPath =
            "Assets/Live2D/Models/FengChuanXiang/FengChuanXiang.model3.json";
        private const string IdleClipPath =
            "Assets/Live2D/Models/FengChuanXiang/Motions/soyo/idle01.anim";
        private const string ListenClipPath =
            "Assets/Live2D/Models/FengChuanXiang/Motions/soyo/thinking01.anim";
        private const string PressureClipPath =
            "Assets/Live2D/Models/FengChuanXiang/Motions/soyo/odoodo01.anim";
        private const string ResolveClipPath =
            "Assets/Live2D/Models/FengChuanXiang/Motions/soyo/bye01.anim";

        // Day 1 looping ambience bed (竹涧忘忧, 黑耀耀的素材小屋, 免费可商用).
        // Stored under an ASCII path so the scene reference and the .meta stay free of
        // non-ASCII escaping; the human-readable title lives in the evidence manifest.
        private const string AmbienceClipPath =
            "Assets/NeonTeahouse/Audio/ambience_zhujian.mp3";

        // UI 字体（Fusion Pixel 12px Mono zh_hans，OFL-1.1，版权行已填）。同样走 ASCII
        // 路径，字体的人读名称与许可证原文留在 Assets/NeonTeahouse/Fonts/LICENSES/。
        // 同目录里的 LanaPixel.ttf 只是「Unity 旧 Text 到底用不用内嵌点阵」这一问的对照
        // 素材，不参与界面渲染，别把它接进任何字段。
        private const string UIFontPath =
            "Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf";

        // FengChuanXiang.expressionList.asset holds 218 entries: 216 restored
        // originals plus the two defense expressions appended at the end.
        // Neutral (-1) makes Cubism clear the active expression; Concerned
        // uses defense_surprise (index 217) and Relieved uses defense_smile
        // (index 216). Indices resolved from the .asset GUID order and the
        // expression .meta files on 2026-09-02.
        private const int NeutralExpressionIndex = -1;
        private const int ConcernedExpressionIndex = 217;
        private const int RelievedExpressionIndex = 216;

        // Semantic gesture mapping after inspecting preview stills of the
        // soyo motion group: thinking01 reads as an attentive sway (Listen),
        // odoodo01 carries the strong emotional pressure beat, bye01 is a
        // decisive farewell gesture (Resolve).
        private const string ListenMotion = "thinking01";
        private const string PressureMotion = "odoodo01";
        private const string ResolveMotion = "bye01";

        [MenuItem("Neon Teahouse/Build Day 1 Vertical Slice")]
        public static void BuildFromMenu()
        {
            Build();
        }

        public static void Build()
        {
            BuildScene(ScenePath, false);
        }

        /// <summary>
        /// Builds current production wiring in an owned test asset. Existing editor scenes,
        /// formal assets, import settings and build settings are never saved or rewritten.
        /// The caller owns closing the returned scene and deleting its generated folder.
        /// </summary>
        public static Scene BuildIsolated(string outputScenePath)
        {
            const string testRoot = "Assets/NeonTeahouse/Tests/Generated/";
            var path = (outputScenePath ?? "").Replace('\\', '/');
            if (!path.StartsWith(testRoot, StringComparison.Ordinal) ||
                !path.EndsWith(".unity", StringComparison.Ordinal) ||
                path.Split('/').Any(part => string.IsNullOrEmpty(part) || part == "." || part == "..") ||
                path.IndexOf(':') >= 0 || EditorBuildSettings.scenes.Any(entry => entry.path == path))
                throw new ArgumentException("Isolated scenes must use an unregistered path under " + testRoot,
                    nameof(outputScenePath));

            EnsureAssetFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var previous = SceneManager.GetActiveScene();
            var existing = SceneManager.GetSceneByPath(path);
            if (existing.IsValid() && existing.isLoaded)
                EditorSceneManager.CloseScene(existing, true);
            var loaded = new HashSet<Scene>();
            for (var index = 0; index < SceneManager.sceneCount; index++)
                loaded.Add(SceneManager.GetSceneAt(index));
            try
            {
                return BuildScene(path, true);
            }
            catch
            {
                // Only scenes introduced by this synchronous build are owned here.
                for (var index = SceneManager.sceneCount - 1; index >= 0; index--)
                {
                    var scene = SceneManager.GetSceneAt(index);
                    if (!loaded.Contains(scene)) EditorSceneManager.CloseScene(scene, true);
                }
                throw;
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }

        private static void EnsureAssetFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static Scene BuildScene(string outputPath, bool isolated)
        {
            RequireOriginalWorkflow();

            var content = LoadBuildContent();
            var backgroundPath = ArtAssetPath(content.art.background, "art.background");
            var evidencePath = ArtAssetPath(content.art.evidence, "art.evidence");
            var journalPath = ArtAssetPath(content.art.journal, "art.journal");

            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                isolated ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            scene.name = "Day1VerticalSlice";

            CreateCamera();
            var world = new GameObject("World");
            var characterSlot = CreateCharacterSlot(world.transform, backgroundPath, isolated ?
                Path.ChangeExtension(outputPath, ".background.mat").Replace('\\', '/') : BackgroundMaterialPath);

            var canvas = CreateCanvas();
            var view = Day1View.Create(canvas.transform);
            WireViewArt(view, evidencePath, journalPath, !isolated);
            var pageArt = AssetDatabase.LoadAssetAtPath<PageArtCatalog>(PageArtInstaller.CatalogPath);
            if (pageArt != null) view.ConfigurePageArt(pageArt);

            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(CharacterModelImporter.RegistryPath);
            StaticCharacterPresenter staticPresenter = null;
            CubismCharacterPresenter cubismPresenter = null;
            CharacterStagePresenter stage = null;
            if (registry != null)
            {
                if (registry.Validate().Count != 0)
                    throw new InvalidOperationException("Character registry is invalid.");
                stage = characterSlot.gameObject.AddComponent<CharacterStagePresenter>();
            }
            else
            {
                staticPresenter = CreateStaticSuyo(characterSlot);
                cubismPresenter = CreateCubismModel(characterSlot);
            }

            var systems = new GameObject("Systems");
            var bootstrapObject = new GameObject("Day1Bootstrap");
            bootstrapObject.transform.SetParent(systems.transform, false);
            var bootstrap = bootstrapObject.AddComponent<Day1Bootstrap>();
            WireBootstrap(bootstrap, view, staticPresenter, cubismPresenter, !isolated);
            var serializedBootstrap = new SerializedObject(bootstrap);
            serializedBootstrap.FindProperty("characterRegistry").objectReferenceValue = registry;
            serializedBootstrap.FindProperty("characterStage").objectReferenceValue = stage;
            serializedBootstrap.ApplyModifiedPropertiesWithoutUndo();

            CreateEventSystem();

            if (!isolated) EnsureScenesFolder();
            if (!EditorSceneManager.SaveScene(scene, outputPath))
                throw new InvalidOperationException("Failed to save built scene: " + outputPath);
            if (!isolated)
            {
                AssetDatabase.SaveAssets();
                RegisterInBuildSettings();
            }
            Debug.Log("Day 1 vertical slice scene built: " + outputPath);
            return scene;
        }

        private static Day1Content LoadBuildContent()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Day1JsonPath);
            if (asset == null)
            {
                throw new InvalidOperationException(
                    "Day1SceneBuilder: no TextAsset at " + Day1JsonPath +
                    ". Import the project's Data folder before building the scene.");
            }

            return Day1ContentLoader.Load(asset.text);
        }

        public static string ArtAssetPath(string contentPath, string fieldName)
        {
            string assetPath;
            if (!DayArtPaths.TryMapWebPath(BuildNight, contentPath, out assetPath))
            {
                throw new InvalidOperationException(
                    "Day1SceneBuilder: " + fieldName + " is \"" + contentPath + "\", which is not a "
                    + DayArtPaths.WebPrefix + "<slot>/<file> path DayArtPaths knows. Known slots: "
                    + string.Join(", ", DayArtPaths.PerNightSlots) + ", tea.");
            }

            return assetPath;
        }

        private static void WireViewArt(
            Day1View view,
            string evidencePath,
            string journalPath,
            bool allowAssetImport)
        {
            var serialized = new SerializedObject(view);
            serialized.FindProperty("actionButtonSprite").objectReferenceValue =
                LoadSprite(UiArtRoot + "action-button-normal.png");
            serialized.FindProperty("actionButtonHoverSprite").objectReferenceValue =
                LoadSprite(UiArtRoot + "action-button-hover.png");
            serialized.FindProperty("actionButtonPressedSprite").objectReferenceValue =
                LoadSprite(UiArtRoot + "action-button-pressed.png");
            serialized.FindProperty("actionButtonDisabledSprite").objectReferenceValue =
                LoadSprite(UiArtRoot + "action-button-disabled.png");
            serialized.FindProperty("observeIcon").objectReferenceValue =
                LoadSprite(IconArtRoot + "observe.png");
            serialized.FindProperty("talkIcon").objectReferenceValue =
                LoadSprite(IconArtRoot + "talk.png");
            serialized.FindProperty("brewIcon").objectReferenceValue =
                LoadSprite(IconArtRoot + "brew.png");
            serialized.FindProperty("primaryButtonSprite").objectReferenceValue =
                LoadSprite(UiArtRoot + "primary-confirm-button.png");
            serialized.FindProperty("choiceButtonSprite").objectReferenceValue =
                LoadSprite(UiArtRoot + "dialogue-option-button.png");

            var baseIds = new[] { "white", "longjing", "oolong", "black" };
            var addonIds = new[]
            {
                "osmanthus", "honey", "mint", "aged_peel"
            };
            serialized.FindProperty("baseSprites").arraySize = baseIds.Length;
            serialized.FindProperty("addonSprites").arraySize = addonIds.Length;
            for (var index = 0; index < baseIds.Length; index++)
            {
                serialized.FindProperty("baseSprites")
                    .GetArrayElementAtIndex(index).objectReferenceValue =
                    LoadSprite(DayArtPaths.SharedTeaRoot + "base-" + AssetSlug(baseIds[index]) + ".png");
                serialized.FindProperty("addonSprites")
                    .GetArrayElementAtIndex(index).objectReferenceValue =
                    LoadSprite(DayArtPaths.SharedTeaRoot + "addon-" + AssetSlug(addonIds[index]) + ".png");
            }

            // Rows B4 / B16: the two narrative figures, same injection path as the icons.
            serialized.FindProperty("evidenceSprite").objectReferenceValue =
                LoadSprite(evidencePath);
            serialized.FindProperty("journalArtSprite").objectReferenceValue =
                LoadSprite(journalPath);

            // Rows C5 / C6 / G3: the shelf's card pictures, keyed by the exact string the data
            // uses so the view never has to guess a filename.
            WireCabinetArt(serialized);

            // 字体与贴图不同：层级在 Day1View.Create 里建好时，那些 Text.font 已经写着
            // 系统字体，所以赋完字段还必须再 ApplyUIFont 一次，否则存进场景的还是 YaHei。
            serialized.FindProperty("uiFont").objectReferenceValue = LoadUIFont(allowAssetImport);

            serialized.ApplyModifiedPropertiesWithoutUndo();
            view.ApplyArt();
            view.ApplyUIFont();
        }

        /// <summary>
        /// Rows C5/C6's art table. <see cref="NeonTeahouse.Flow.Day1Cabinet"/> hands the view the
        /// <c>image</c> string from tea.json verbatim - it is the same string the web drops into an
        /// <c>&lt;img src&gt;</c> - so the key has to be that string too and only the value is this
        /// project's asset path. Walking the parsed catalog rather than listing files is what keeps
        /// a recipe added to tea.json from arriving as a blank frame nobody noticed.
        /// </summary>
        private static void WireCabinetArt(SerializedObject serialized)
        {
            var paths = new List<string>();
            var sprites = new List<Sprite>();

            var teaJson = AssetDatabase.LoadAssetAtPath<TextAsset>(TeaJsonPath);
            if (teaJson == null)
            {
                Debug.LogWarning("Day1SceneBuilder: no TextAsset at " + TeaJsonPath +
                    ". The tea cabinet will draw every card without a picture.");
            }
            else
            {
                TeaCatalog catalog = null;
                try
                {
                    catalog = TeaCatalog.Load(teaJson.text);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Day1SceneBuilder could not read " + TeaJsonPath +
                        " for the cabinet's art: " + ex.Message);
                }

                if (catalog != null)
                {
                    // All three lists, not just the recipes: a card the player brewed has no art of
                    // its own and falls back to its tea leaf's picture, exactly as the web's
                    // renderRecipeCard does (main_extended.js:1008).
                    foreach (var entry in catalog.Bases)
                    {
                        AddCabinetArt(paths, sprites, entry.ImagePath);
                    }

                    foreach (var entry in catalog.Addons)
                    {
                        AddCabinetArt(paths, sprites, entry.ImagePath);
                    }

                    foreach (var recipe in catalog.Recipes)
                    {
                        AddCabinetArt(paths, sprites, recipe.ImagePath);
                    }
                }
            }

            var pathArray = serialized.FindProperty("cabinetArtPaths");
            var spriteArray = serialized.FindProperty("cabinetArtSprites");
            pathArray.arraySize = paths.Count;
            spriteArray.arraySize = sprites.Count;
            for (var index = 0; index < paths.Count; index++)
            {
                pathArray.GetArrayElementAtIndex(index).stringValue = paths[index];
                spriteArray.GetArrayElementAtIndex(index).objectReferenceValue = sprites[index];
            }
        }

        private static void AddCabinetArt(
            List<string> paths,
            List<Sprite> sprites,
            string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath) || paths.Contains(imagePath))
            {
                return;
            }

            string assetPath;
            if (!DayArtPaths.TryMapWebPath(BuildNight, imagePath, out assetPath))
            {
                Debug.LogWarning("Day1SceneBuilder: tea image \"" + imagePath + "\" is not a " +
                    DayArtPaths.WebPrefix + "<slot>/<file> path DayArtPaths can map; the cabinet "
                    + "has no rule to key it to a sprite.");
                return;
            }

            paths.Add(imagePath);
            sprites.Add(LoadSprite(assetPath));
        }

        /// <summary>
        /// Loads the UI font asset, importing the file first when a clone has the asset on
        /// disk but no imported version yet - the same gap that made the ambience bed save
        /// as a null reference. A null return is not fatal: Day1View.LoadFont falls back
        /// to the OS font chain, so the UI stays readable instead of blank.
        /// </summary>
        private static Font LoadUIFont(bool allowAssetImport)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(UIFontPath);
            if (font == null && allowAssetImport)
            {
                AssetDatabase.ImportAsset(
                    UIFontPath,
                    ImportAssetOptions.ForceSynchronousImport);
                font = AssetDatabase.LoadAssetAtPath<Font>(UIFontPath);
            }

            if (font == null)
            {
                Debug.LogWarning(
                    "Day1SceneBuilder: no Font imported at " + UIFontPath +
                    ". The UI will fall back to the system font chain.");
            }

            return font;
        }

        /// <summary>
        /// Content ids use underscores (aged_peel) while the delivered tea art
        /// files use hyphens (addon-aged-peel.png). The 2026-09-20 parity audit
        /// traced the empty 陈皮 slot to this mismatch plus a silent load failure.
        /// </summary>
        private static string AssetSlug(string id)
        {
            return id == null ? string.Empty : id.Replace('_', '-');
        }

        private static Sprite LoadSprite(string assetPath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                Debug.LogWarning(
                    "Day1SceneBuilder: no Sprite imported at " + assetPath +
                    ". Check the file exists and is tagged as a Sprite texture type.");
            }

            return sprite;
        }

        private static void RequireOriginalWorkflow()
        {
            var workflow = CubismOriginalWorkflowSettings.OriginalWorkflowSettings;
            if (workflow == null || !workflow.ShouldImportAsOriginalWorkflow)
            {
                throw new InvalidOperationException(
                    "Live2D original workflow import is disabled. Enable " +
                    "ShouldImportAsOriginalWorkflow before building the scene.");
            }
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.04f, 0.08f);
            camera.transform.position = new Vector3(0f, 0f, -10f);

            // An AudioListener is the other half of Unity's audio path: without one every
            // playing AudioSource is mixed into nothing, and the engine says so once per
            // frame. Stage 4 batch 4 found this only after a real clip was wired - while the
            // bed was a silent stub nothing played, so the missing listener never fired.
            cameraObject.AddComponent<AudioListener>();
        }

        private static Transform CreateCharacterSlot(Transform world, string backgroundPath, string materialPath)
        {
            var background = CreateSpriteObject(
                "Day1Background",
                world,
                backgroundPath,
                0);
            background.GetComponent<SpriteRenderer>().sharedMaterial =
                EnsureOpaqueBackgroundMaterial(backgroundPath, materialPath);
            FitRendererHeight(background.transform, 10.8f);
            PlaceAtBottom(background.transform, -5.4f);

            var slot = new GameObject("CharacterSlot");
            slot.transform.SetParent(world, false);
            return slot.transform;
        }

        // The Cubism URP pass blits the model before the transparent queue,
        // so a default (transparent) background sprite would draw over the
        // model. Rendering the background as opaque geometry keeps it behind.
        private static Material EnsureOpaqueBackgroundMaterial(string backgroundPath, string materialPath)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                materialPath);
            if (material == null)
            {
                var original = AssetDatabase.LoadAssetAtPath<Material>(BackgroundMaterialPath);
                material = original != null ? new Material(original) :
                    new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(backgroundPath);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", texture);
            }

            EditorUtility.SetDirty(material);
            if (materialPath != BackgroundMaterialPath) AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static GameObject CreateSpriteObject(
            string name,
            Transform parent,
            string assetPath,
            int sortingOrder)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                throw new InvalidOperationException("Missing sprite: " + assetPath);
            }

            var renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return gameObject;
        }

        private static StaticCharacterPresenter CreateStaticSuyo(
            Transform characterSlot)
        {
            var suyo = CreateSpriteObject(
                "StaticSuyo",
                characterSlot,
                StaticSuyoPath,
                1);
            FitRendererHeight(suyo.transform, 8f);
            PlaceAtBottom(suyo.transform, -5.4f);

            var presenter = suyo.AddComponent<StaticCharacterPresenter>();
            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("spriteRenderer").objectReferenceValue =
                suyo.GetComponent<SpriteRenderer>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return presenter;
        }

        private static CubismCharacterPresenter CreateCubismModel(
            Transform characterSlot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FengPrefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "Missing FengChuanXiang prefab: " + FengPrefabPath);
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "FengChuanXiang";
            model.transform.SetParent(characterSlot, false);

            var animator = model.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.runtimeAnimatorController = null;
            }

            var motionController =
                model.GetComponentInChildren<CubismMotionController>();
            if (motionController == null)
            {
                motionController = model.AddComponent<CubismMotionController>();
            }

            var expressionController =
                model.GetComponentInChildren<CubismExpressionController>();
            if (expressionController == null)
            {
                throw new InvalidOperationException(
                    "FengChuanXiang prefab is missing CubismExpressionController.");
            }

            var fadeController = model.GetComponentInChildren<CubismFadeController>();
            if (fadeController == null ||
                fadeController.CubismFadeMotionList == null)
            {
                throw new InvalidOperationException(
                    "FengChuanXiang prefab requires a CubismFadeController with a non-null CubismFadeMotionList.");
            }

            FitRendererHeight(model.transform, 8f);
            PlaceAtBottom(model.transform, -5.4f);

            var presenter = model.AddComponent<CubismCharacterPresenter>();
            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("modelRoot").objectReferenceValue = model;
            serialized.FindProperty("motionController").objectReferenceValue =
                motionController;
            serialized.FindProperty("expressionController").objectReferenceValue =
                expressionController;
            serialized.FindProperty("idleClip").objectReferenceValue =
                LoadClip(IdleClipPath);
            serialized.FindProperty("listenClip").objectReferenceValue =
                LoadClip(ListenClipPath);
            serialized.FindProperty("pressureClip").objectReferenceValue =
                LoadClip(PressureClipPath);
            serialized.FindProperty("resolveClip").objectReferenceValue =
                LoadClip(ResolveClipPath);
            serialized.FindProperty("neutralExpressionIndex").intValue =
                NeutralExpressionIndex;
            serialized.FindProperty("concernedExpressionIndex").intValue =
                ConcernedExpressionIndex;
            serialized.FindProperty("relievedExpressionIndex").intValue =
                RelievedExpressionIndex;
            // Wire the model declaration for tag inspection.
            serialized.FindProperty("model3Json").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<TextAsset>(FengModelJsonPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log(
                "Day1SceneBuilder mapped gestures: Listen=" + ListenMotion +
                ", Pressure=" + PressureMotion + ", Resolve=" + ResolveMotion);
            return presenter;
        }

        private static AnimationClip LoadClip(string assetPath)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (clip == null)
            {
                throw new InvalidOperationException("Missing animation clip: " + assetPath);
            }

            return clip;
        }

        private static GameObject CreateCanvas()
        {
            var canvasObject = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            // Row F1. MatchWidthOrHeight at match 0.5 takes the geometric mean of the two
            // screen ratios, so on a tall screen it scales to the width and throws the sides
            // away: the Stage 8 red round measured 941 and 1033 design px of the 1920 span
            // cropped out of view at 390x844 and 320x844, which put the menu's three wide
            // buttons off screen entirely (viewport-fit-web-viewports-playmode.txt).
            // Expand scales by min(w/1920, h/1080) instead, so the visible span always
            // contains the whole reference layout and no control can be cropped. At 16:9 the
            // two modes coincide (geometric mean of (s, s) is s), which is why this change
            // cannot move the 1920x1080 reference readings the earlier stages archived.
            // What Expand does cost is hit-target size on small screens, and that debt is
            // recorded in the same round rather than hidden here.
            // scaler.matchWidthOrHeight is left unset on purpose: it only means anything in
            // ScreenMatchMode.MatchWidthOrHeight, and writing 0.5f next to Expand would read
            // as if a match value still selected between the two edges.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return canvasObject;
        }

        private static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static void WireBootstrap(
            Day1Bootstrap bootstrap,
            Day1View view,
            StaticCharacterPresenter staticPresenter,
            CubismCharacterPresenter cubismPresenter,
            bool allowAssetImport)
        {
            var serialized = new SerializedObject(bootstrap);
            serialized.FindProperty("day1Json").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<TextAsset>(Day1JsonPath);
            serialized.FindProperty("narrativeJson").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NeonTeahouse/Data/four-day-narrative.json");
            serialized.FindProperty("teaJson").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<TextAsset>(TeaJsonPath);

            // Stage 12's later-night slots, wired positionally: index 0 is night 2, so night d lives
            // at d - 2 and DayNightContentResolver can read the same rule back. A night with no
            // deployed file stays null in place - the array is never compacted and nothing here
            // invents content for a night that has not shipped, so Day 3 cannot be handed to the
            // player as Day 2's guest.
            var nightSlots = serialized.FindProperty("nightJson");
            nightSlots.arraySize = Day1Nights.LastNight - Day1Nights.FirstNight;
            for (var slot = 0; slot < nightSlots.arraySize; slot++)
            {
                nightSlots.GetArrayElementAtIndex(slot).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<TextAsset>(
                        "Assets/NeonTeahouse/Data/day" +
                        DayNightContentResolver.NightOfSlotIndex(slot) + ".json");
            }

            var cueSlots = serialized.FindProperty("nightCueJson");
            cueSlots.arraySize = Day1Nights.LastNight - Day1Nights.FirstNight + 1;
            for (var day = Day1Nights.FirstNight; day <= Day1Nights.LastNight; day++)
            {
                cueSlots.GetArrayElementAtIndex(day - Day1Nights.FirstNight).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<TextAsset>(
                        "Assets/NeonTeahouse/Data/day" + day + ".cues.json");
            }

            WireNightArt(serialized);
            serialized.FindProperty("view").objectReferenceValue = view;
            serialized.FindProperty("staticPresenter").objectReferenceValue =
                staticPresenter;
            serialized.FindProperty("cubismPresenter").objectReferenceValue =
                cubismPresenter;

            // Re-wire the looping ambience bed on every build so a rebuild never clears it
            // back to null (the exact defect registered in the Stage 4 third-batch addendum).
            // DecompressOnLoad is what lets the PlayMode test read the decoded samples, and
            // it does persist: the .meta carries loadType: 0. Looping is carried by the runtime
            // AudioSource.loop that Day1Bootstrap.EnsureAmbienceSource sets.
            // A clone that has never opened this project in the editor has the file but no
            // imported asset, and importing it here is what keeps the build from saving a
            // null reference and calling that success.
            if (allowAssetImport && AssetImporter.GetAtPath(AmbienceClipPath) == null)
            {
                AssetDatabase.ImportAsset(
                    AmbienceClipPath,
                    ImportAssetOptions.ForceSynchronousImport);
            }

            var ambienceImporter =
                AssetImporter.GetAtPath(AmbienceClipPath) as AudioImporter;
            if (allowAssetImport && ambienceImporter != null &&
                ambienceImporter.defaultSampleSettings.loadType != AudioClipLoadType.DecompressOnLoad)
            {
                var settings = ambienceImporter.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                ambienceImporter.defaultSampleSettings = settings;
                ambienceImporter.SaveAndReimport();
            }

            serialized.FindProperty("ambienceClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>(AmbienceClipPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireNightArt(SerializedObject serialized)
        {
            var evidence = serialized.FindProperty("nightEvidenceSprites");
            var journal = serialized.FindProperty("nightJournalSprites");
            evidence.arraySize = journal.arraySize =
                Day1Nights.LastNight - Day1Nights.FirstNight + 1;
            for (var day = Day1Nights.FirstNight; day <= Day1Nights.LastNight; day++)
            {
                var index = day - Day1Nights.FirstNight;
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/NeonTeahouse/Data/day" + day + ".json");
                // Explicit nulls keep missing deployments positional across repeated builds.
                evidence.GetArrayElementAtIndex(index).objectReferenceValue = null;
                journal.GetArrayElementAtIndex(index).objectReferenceValue = null;
                if (asset == null) continue;
                var daily = day == Day1Nights.FirstNight
                    ? Day1ContentLoader.Load(asset.text)
                    : Day1ContentLoader.Load(asset.text, DayContentShape.ForDay(day));
                evidence.GetArrayElementAtIndex(index).objectReferenceValue =
                    LoadNightSprite(day, daily.art.evidence);
                journal.GetArrayElementAtIndex(index).objectReferenceValue =
                    LoadNightSprite(day, daily.art.journal);
            }
        }

        private static Sprite LoadNightSprite(int day, string webPath)
        {
            string path;
            if (!DayArtPaths.TryMapWebPath(day, webPath, out path))
            {
                throw new InvalidOperationException(
                    "Day1SceneBuilder: invalid Day " + day + " narrative art path: " + webPath);
            }

            return LoadSprite(path);
        }

        private static void FitRendererHeight(Transform target, float targetHeight)
        {
            var renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            var bounds = renderers[0].bounds;
            for (var index = 1; index < renderers.Length; index++)
            {
                bounds.Encapsulate(renderers[index].bounds);
            }

            if (bounds.size.y <= 0.001f)
            {
                return;
            }

            var scale = targetHeight / bounds.size.y;
            target.localScale = new Vector3(scale, scale, 1f);
        }

        private static void PlaceAtBottom(Transform target, float bottomY)
        {
            var renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            var bounds = renderers[0].bounds;
            for (var index = 1; index < renderers.Length; index++)
            {
                bounds.Encapsulate(renderers[index].bounds);
            }

            var position = target.position;
            position.x = 0f;
            position.y = bottomY + bounds.size.y * 0.5f;
            target.position = position;
        }

        private static void EnsureScenesFolder()
        {
            const string parent = "Assets/NeonTeahouse";
            const string scenes = parent + "/Scenes";
            if (!AssetDatabase.IsValidFolder(scenes))
            {
                AssetDatabase.CreateFolder(parent, "Scenes");
            }
        }

        private static void RegisterInBuildSettings()
        {
            var guid = AssetDatabase.AssetPathToGUID(ScenePath);
            if (string.IsNullOrEmpty(guid))
            {
                throw new InvalidOperationException(
                    "Failed to resolve scene GUID: " + ScenePath);
            }

            EditorBuildSettings.scenes = WithGameAsStartupScene(EditorBuildSettings.scenes);
        }

        public static EditorBuildSettingsScene[] WithGameAsStartupScene(IEnumerable<EditorBuildSettingsScene> scenes)
        {
            return new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(scenes.Where(x => !string.Equals(x.path, ScenePath, StringComparison.Ordinal))).ToArray();
        }
    }
}
