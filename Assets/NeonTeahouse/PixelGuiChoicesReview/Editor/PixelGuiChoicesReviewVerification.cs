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
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    [InitializeOnLoad]
    public static class PixelGuiChoicesReviewVerification
    {
        const string Key = "PixelGuiChoices.Verify.";
        static readonly string[] PageIds = { "menu", "dialogue", "choices", "brewing", "feedback", "backroom", "journal", "cabinet", "backlog", "settings" };
        static readonly string[] NodeIds = {
            "choices.background", "choices.sceneShade", "choices.actorTaki", "choices.actorSoyo",
            "choices.conversation", "choices.section", "choices.speakerPlate", "choices.speaker",
            "choices.questionPanel", "choices.question", "choices.responseLabel", "choices.options",
            "choices.hint", "choices.back"
        };
        static readonly List<JObject> Checks = new List<JObject>();
        static readonly List<string> Errors = new List<string>();
        static readonly List<string> Logs = new List<string>();
        static PixelGuiChoicesReviewController controller;
        static GameObject frozenInstanceRoot;
        static PixelGuiChoicesModelPlayer initiallyFrozenPlayer;
        static float[][] initiallyFrozenParameters;
        static Color32[] initiallyFrozenPixels;
        static PixelGuiNextReviewController Navigation => controller.navigation;
        static PixelGuiChoicesModelPlayer Player => controller.player;
        static double next, stageDeadline;
        static int step, frame, motionFrames;
        static float elapsed;
        static float[][] parameters;
        static Color32[] modelPixels, canvasPixels;
        static bool sequenceDone, finishing;

        static PixelGuiChoicesReviewVerification()
        {
            if (!string.IsNullOrEmpty(SessionState.GetString(Key + "pending", "")))
            {
                Restore();
                HookLogs();
                EditorApplication.update += Complete;
            }
            else if (SessionState.GetBool(Key + "active", false))
            {
                Restore();
                HookLogs();
                if (SessionState.GetInt(Key + "step", 0) != 0)
                    Finish(new InvalidOperationException("Unexpected domain reload interrupted the verification sequence."));
                else Subscribe();
            }
        }

        public static void Arm()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Arm must run in EditMode.");
            Checks.Clear(); Errors.Clear(); Logs.Clear();
            controller = null; step = 0; frame = -1; motionFrames = 0; sequenceDone = false; finishing = false;
            SessionState.SetString(Key + "pending", "");
            SessionState.SetInt(Key + "step", 0);
            SessionState.SetFloat(Key + "startupDeadline", (float)EditorApplication.timeSinceStartup + 120);
            SessionState.SetBool(Key + "active", true);
            Persist(); HookLogs();
        }

        public static void Begin()
        {
            if (!SessionState.GetBool(Key + "active", false)) throw new InvalidOperationException("Arm must precede Begin.");
            try
            {
                ValidateSavedAssets();
                Subscribe();
                EditorApplication.isPlaying = true;
            }
            catch (Exception error) { Finish(error); }
        }

        public static void Fail(Exception error)
        {
            if (!SessionState.GetBool(Key + "active", false) && string.IsNullOrEmpty(SessionState.GetString(Key + "pending", "")))
            {
                Checks.Clear(); Errors.Clear(); Logs.Clear(); HookLogs();
            }
            Finish(error);
        }

        static void Restore()
        {
            Checks.Clear(); Checks.AddRange(JsonConvert.DeserializeObject<List<JObject>>(SessionState.GetString(Key + "checks", "[]")));
            Errors.Clear(); Errors.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "errors", "[]")));
            Logs.Clear(); Logs.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "logs", "[]")));
        }
        static void Persist()
        {
            SessionState.SetString(Key + "checks", JsonConvert.SerializeObject(Checks));
            SessionState.SetString(Key + "errors", JsonConvert.SerializeObject(Errors));
            SessionState.SetString(Key + "logs", JsonConvert.SerializeObject(Logs));
        }
        static void HookLogs() { Application.logMessageReceived -= Log; Application.logMessageReceived += Log; }
        static void Log(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            var raw = type + ": " + message + "\n" + stack;
            Logs.Add(raw); Errors.Add(raw); Persist();
        }
        static void Check(string name, bool passed)
        {
            Checks.Add(JObject.FromObject(new { name, passed })); Persist();
            Debug.Log("PIXEL_GUI_CHOICES_CHECK: " + name + " = " + passed);
        }
        static void Subscribe()
        {
            frame = -1; next = EditorApplication.timeSinceStartup + .5;
            stageDeadline = SessionState.GetFloat(Key + "startupDeadline", 0);
            EditorApplication.update -= Tick; EditorApplication.update += Tick; HookLogs();
        }

        static bool ExactNodes(GameObject page)
        {
            var ids = page.GetComponentsInChildren<PixelGuiReviewNode>(true).Select(n => n.nodeId).ToArray();
            return ids.Length == 14 && ids.Distinct().Count() == 14 && ids.OrderBy(s => s).SequenceEqual(NodeIds.OrderBy(s => s));
        }
        static void ValidateSavedAssets()
        {
            AssetDatabase.SaveAssets();
            var scene = SceneManager.GetActiveScene();
            var host = UnityEngine.Object.FindAnyObjectByType<PixelGuiChoicesReviewHost>();
            if (!host || !host.choices || !host.navigation || !host.receptionBody) throw new InvalidOperationException("Choices scene binding absent before PlayMode.");
            var runtime = host.choices;
            var navigation = host.navigation;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelGuiChoicesReviewBuilder.PrefabPath);
            var page = navigation.pages[Array.IndexOf(navigation.pageIds, "choices")];
            var parsed = AIToUGUILiteBundleParser.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(PixelGuiChoicesReviewBuilder.Root + "/Data/compiled-site.json"));
            Check("saved independent scene", scene.path == PixelGuiChoicesReviewBuilder.ScenePath && !scene.isDirty);
            Check("approved Lite input has exactly fourteen nodes", parsed.IsValid && parsed.Warnings.Count == 0 && parsed.Bundle.pages.Length == 1 && parsed.Bundle.pages[0].pageId == "choices" && parsed.Bundle.pages[0].root.children.Length == 14);
            Check("saved prefab and scene contain exact fourteen metadata nodes", prefab && ExactNodes(prefab) && ExactNodes(page));
            Check("ten saved Lite pages and prefab links", navigation.pages.Length == 10 && navigation.pageIds.Length == 10 && navigation.pageIds.OrderBy(s => s).SequenceEqual(PageIds.OrderBy(s => s)) && navigation.pages.Select((p, i) => p && p.GetComponent<AIToUGUILitePageRoot>() && p.GetComponent<AIToUGUILitePageRoot>().pageId == navigation.pageIds[i] && PrefabUtility.GetCorrespondingObjectFromSource(p) != null).All(v => v));
            Check("choices scene links saved choices prefab", prefab && PrefabUtility.GetCorrespondingObjectFromSource(page) == prefab);
            var savedController = prefab ? prefab.GetComponent<PixelGuiChoicesReviewController>() : null;
            Check("saved choices prefab owns controller and local bindings", savedController && runtime.gameObject == page && savedController.player && savedController.options && savedController.speaker && savedController.question && savedController.font && savedController.sampleData && savedController.sampleToolbar && savedController.sampleToolbar.transform.IsChildOf(prefab.transform) && savedController.responses.Length == 2 && savedController.responses.All(b => b && b.transform.IsChildOf(prefab.transform)));
            Check("saved explicit scene binding and independent dialogue response label", host.choices == runtime && !host.receptionBody.transform.IsChildOf(navigation.guestBody.transform) && host.receptionBody.transform.IsChildOf(navigation.pages[Array.IndexOf(navigation.pageIds, "dialogue")].transform) && typeof(PixelGuiChoicesReviewController).GetMethod("Initialize", new[] { typeof(PixelGuiNextReviewController), typeof(TMP_Text) }) != null);
            Check("saved actor prefab links", runtime.player.actors.Length == 2 && runtime.player.actors.All(a => a.model && PrefabUtility.GetCorrespondingObjectFromSource(a.model.gameObject) != null));
            var dependencies = AssetDatabase.GetDependencies(scene.path, true);
            Check("saved native motion dependencies", dependencies.Contains(PixelGuiChoicesReviewBuilder.Root + "/Models/taki/motions/0003.anim") && dependencies.Contains(PixelGuiChoicesReviewBuilder.Root + "/Models/soyo/motions/0378.anim") && !dependencies.Any(p => p.StartsWith("Assets/NeonTeahouse/Characters/", StringComparison.Ordinal)));
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!pipeline) throw new InvalidOperationException("Choices URP pipeline absent.");
            var data = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
            var ui = data.GetArrayElementAtIndex(0).objectReferenceValue as UniversalRendererData;
            var model = data.GetArrayElementAtIndex(1).objectReferenceValue as UniversalRendererData;
            Check("UI renderer zero excludes Cubism and model renderer one includes it", ui && model && !ui.rendererFeatures.Any(f => f && f.GetType().Name.Contains("Cubism")) && model.rendererFeatures.Any(f => f && f.GetType().Name.Contains("Cubism")));
            Check("UI and model cameras select separate renderers", new SerializedObject(Camera.main.GetUniversalAdditionalCameraData()).FindProperty("m_RendererIndex").intValue == 0 && new SerializedObject(runtime.player.modelCamera.GetUniversalAdditionalCameraData()).FindProperty("m_RendererIndex").intValue == 1);
        }

        static void Tick()
        {
            try
            {
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling)
                {
                    if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + "startupDeadline", 0))
                        throw new TimeoutException("PlayMode startup exceeded 120 seconds or PlayMode ended unexpectedly.");
                    return;
                }
                if (EditorApplication.timeSinceStartup > stageDeadline) throw new TimeoutException("Verification stage " + step + " did not receive runtime frames within its deadline.");
                if (Time.frameCount == frame) return;
                frame = Time.frameCount;
                if (step == 2 || step == 9) motionFrames++;
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + .6;
                switch (step)
                {
                    case 0:
                        controller = UnityEngine.Object.FindAnyObjectByType<PixelGuiChoicesReviewController>();
                        if (!controller || !EventSystem.current) throw new InvalidOperationException("Choices runtime or EventSystem absent.");
                        Check("graphics device available", SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null);
                        Check("default choices and two literal responses", Navigation.CurrentPage == "choices" && controller.CurrentSample == "two" && controller.responses.Length == 2 && Text(controller.responses[0]) == "保留这份差异，让它成为一份见证。" && Text(controller.responses[1]) == "去问问其他见证者，也许有人记得。" && controller.speaker.text == "椎名立希" && controller.question.text == "如果文字与记忆不一样，\n你会相信眼前的纸，还是相信自己？");
                        Check("native stage detached from canvas", Player.stage.parent == null && Player.surface.transform.IsChildOf(Navigation.pages[Array.IndexOf(Navigation.pageIds, "choices")].transform));
                        Check("two independent native models with parameters and drawables", Player.actors.Length == 2 && Player.actors.Select(a => a.model).Distinct().Count() == 2 && Player.actors.All(a => a.model && a.model.Parameters.Length > 0 && a.model.Drawables.Length > 0 && a.store && a.physics));
                        Check("independent exact native clip assignments", Player.actors.Length == 2 && Player.actors[0].key == "taki" && Player.actors[1].key == "soyo" && Player.actors[0].clip != Player.actors[1].clip && Player.actors.All(a => a.clip && a.clip.length > 0 && AssetDatabase.GetAssetPath(a.clip) == PixelGuiChoicesReviewBuilder.Root + "/Models/" + a.key + "/motions/" + (a.key == "taki" ? "0003" : "0378") + ".anim"));
                        Check("runtime model render target independent of saved template", Player.modelCamera.targetTexture && Player.modelCamera.targetTexture != Player.template && Player.surface.texture == Player.modelCamera.targetTexture);
                        Check("no missing scripts including detached models", SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0));
                        Navigation.reviewToolbar.SetActive(false); Navigation.SetActorGuides(false);
                        var canvas = Navigation.GetComponent<Canvas>(); canvas.enabled = false;
                        try { Capture("unity-blank-control", false); } finally { canvas.enabled = true; }
                        var defaultPixels = Capture("unity-choices-two"); AuditChoices("two");
                        AuditResponseRendering(defaultPixels);
                        break;
                    case 1:
                        canvasPixels = Capture("unity-choices-actors-a");
                        modelPixels = ReadTarget(Player.modelCamera.targetTexture);
                        parameters = Parameters(); elapsed = Player.Elapsed; motionFrames = 0;
                        break;
                    case 2:
                        var secondCanvas = Capture("unity-choices-actors-b");
                        var secondModel = ReadTarget(Player.modelCamera.targetTexture);
                        Check("motion advances for at least half a second and ten frames", Player.Elapsed - elapsed >= .5f && motionFrames >= 10);
                        for (var i = 0; i < Player.actors.Length; i++)
                        {
                            Check(Player.actors[i].key + " native parameter motion", Changed(parameters[i], Parameters()[i]));
                            Check(Player.actors[i].key + " actual model RT crop changes", CropChanged(modelPixels, secondModel, i));
                            Check(Player.actors[i].key + " actual composited camera crop changes", CropChanged(canvasPixels, secondCanvas, i));
                            Check(Player.actors[i].key + " model crop contains rendered colors", CropColors(secondModel, i) >= 16);
                        }
                        Navigation.effects.SetPaused(true);
                        break;
                    case 3:
                        CheckFrozen("pause"); elapsed = Player.Elapsed; parameters = Parameters(); modelPixels = ReadTarget(Player.modelCamera.targetTexture);
                        Capture("unity-choices-paused-a");
                        break;
                    case 4:
                        CheckStill("pause"); Capture("unity-choices-paused-b");
                        Navigation.effects.SetPaused(false);
                        break;
                    case 5:
                        Check("resume restores clock physics camera and parameter motion", Player.Elapsed > elapsed && !Player.Frozen && Player.modelCamera.enabled && Player.actors.All(a => a.store.enabled && a.physics.enabled) && Parameters().Select((p, i) => Changed(parameters[i], p)).All(v => v));
                        Capture("unity-choices-resumed");
                        Check("resume updates actual RT pixels", !modelPixels.SequenceEqual(ReadTarget(Player.modelCamera.targetTexture)));
                        Navigation.effects.SetReducedMotion(true);
                        break;
                    case 6:
                        CheckFrozen("reduced motion"); elapsed = Player.Elapsed; parameters = Parameters(); modelPixels = ReadTarget(Player.modelCamera.targetTexture);
                        break;
                    case 7:
                        CheckStill("reduced motion"); Capture("unity-choices-reduced-motion");
                        Navigation.effects.SetReducedMotion(false);
                        break;
                    case 8:
                        elapsed = Player.Elapsed; motionFrames = 0; parameters = Parameters();
                        Capture("unity-choices-reduced-resume-a"); modelPixels = ReadTarget(Player.modelCamera.targetTexture);
                        break;
                    case 9:
                        Capture("unity-choices-reduced-resume-b");
                        Check("reduced motion resumes across multiple runtime frames", !Player.Frozen && Player.Elapsed - elapsed >= .5f && motionFrames >= 10 && Player.modelCamera.enabled && Player.actors.All(a => a.physics.enabled && a.store.enabled));
                        for (var i = 0; i < Player.actors.Length; i++)
                            Check(Player.actors[i].key + " resumes parameters and cropped RT pixels", Changed(parameters[i], Parameters()[i]) && CropChanged(modelPixels, ReadTarget(Player.modelCamera.targetTexture), i));
                        controller.ApplySample("multiple");
                        break;
                    case 10:
                        AuditChoices("multiple"); Capture("unity-choices-multiple");
                        controller.ApplySample("long");
                        break;
                    case 11:
                        AuditChoices("long"); Capture("unity-choices-long-top");
                        Check("long response wraps to several lines", controller.responses[0].GetComponentInChildren<TMP_Text>().textInfo.lineCount >= 3);
                        Check("vertical response overflow", controller.options.vertical && !controller.options.horizontal && controller.options.content.rect.height > controller.options.viewport.rect.height);
                        ScrollLong();
                        break;
                    case 12:
                        Canvas.ForceUpdateCanvases();
                        Check("scroll and drag reveal accessible bottom response", controller.options.verticalNormalizedPosition < .03f && VisibleInViewport(controller.responses.Last()) && Hit(controller.responses.Last()));
                        Capture("unity-choices-long-bottom");
                        var bottomText = Text(controller.responses.Last());
                        Navigation.SetTeaReady(true); Click(controller.responses.Last());
                        Check("bottom option callback reaches visible dialogue response preserving tea", Navigation.CurrentPage == "dialogue" && controller.LastResponse == bottomText && controller.receptionBody.text == "本次预览回应：\n" + bottomText && controller.receptionBody.gameObject.activeInHierarchy && !controller.receptionBody.transform.IsChildOf(Navigation.guestBody.transform) && Navigation.teaReady && Navigation.tea.activeSelf && Navigation.teaLabel.activeSelf && !Navigation.guestBody.activeSelf);
                        Check("leaving choices immediately hides sample toolbar", !controller.sampleToolbar.activeInHierarchy && !controller.sampleToolbar.activeSelf);
                        Navigation.ShowPage("choices"); controller.ApplySample("disabled");
                        break;
                    case 13:
                        AuditChoices("disabled");
                        var disabled = controller.responses.Single(b => !b.IsInteractable());
                        var reason = disabled.transform.Find("DisabledReason").GetComponent<TMP_Text>();
                        Check("disabled reason rendered inside visible viewport", reason.text == "尚未听完这位来客的讲述" && reason.gameObject.activeInHierarchy && VisibleInViewport(reason.rectTransform));
                        var responseBefore = controller.LastResponse;
                        EventSystem.current.SetSelectedGameObject(disabled.gameObject);
                        ExecuteEvents.Execute(disabled.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                        ExecuteEvents.Execute(disabled.gameObject, Pointer(), ExecuteEvents.pointerClickHandler);
                        Check("disabled submit and click do not navigate or respond", Navigation.CurrentPage == "choices" && controller.LastResponse == responseBefore && Navigation.teaReady);
                        Capture("unity-choices-disabled");
                        Navigation.SetTeaReady(false);
                        var enabled = controller.responses.First(b => b.IsInteractable()); var response = Text(enabled);
                        Click(enabled);
                        Check("enabled actual Button callback returns visible response and preserves unbrewed state", Navigation.CurrentPage == "dialogue" && controller.LastResponse == response && controller.receptionBody.text == "本次预览回应：\n" + response && controller.receptionBody.gameObject.activeInHierarchy && !Navigation.teaReady && !Navigation.tea.activeSelf && !Navigation.teaLabel.activeSelf && Navigation.guestBody.activeSelf);
                        Navigation.ShowPage("choices"); Navigation.SetTeaReady(true); Click(Node("choices.back").GetComponent<Button>());
                        Check("choices back preserves brewed tea and response", Navigation.CurrentPage == "dialogue" && Navigation.teaReady && Navigation.tea.activeSelf && controller.LastResponse == response);
                        Navigation.ShowPage("choices"); Navigation.SetTeaReady(false); Click(Node("choices.back").GetComponent<Button>());
                        Check("choices back preserves unbrewed tea", Navigation.CurrentPage == "dialogue" && !Navigation.teaReady && !Navigation.tea.activeSelf && Navigation.guestBody.activeSelf);
                        break;
                    case 14:
                        foreach (var id in PageIds)
                        {
                            Navigation.SelectPage(id);
                            var page = Navigation.pages[Array.IndexOf(Navigation.pageIds, id)];
                            var selected = EventSystem.current.currentSelectedGameObject;
                            Check("page navigation and focus " + id, Navigation.CurrentPage == id && Navigation.pages.Count(p => p.activeSelf) == 1 && page.activeSelf && selected && selected.transform.IsChildOf(page.transform) && selected.GetComponent<Button>() && selected.GetComponent<Button>().IsInteractable());
                            WithCanvas(() => { AuditText(page, "page " + id); return 0; });
                        }
                        Navigation.ShowPage("menu"); Navigation.SetTeaReady(true); Navigation.SetHasSave(false);
                        break;
                    case 15:
                        Click(Node("menu.continue").GetComponent<Button>());
                        Check("menu disabled continue remains menu", Navigation.CurrentPage == "menu" && !Node("menu.continue").GetComponent<Button>().IsInteractable());
                        Click(Node("menu.start").GetComponent<Button>());
                        Check("menu confirmation focuses cancel", Navigation.ConfirmationOpen && EventSystem.current.currentSelectedGameObject == Node("menu.confirmCancel").gameObject);
                        break;
                    case 16:
                        Click(Node("menu.confirmCancel").GetComponent<Button>());
                        Check("menu cancel preserves tea and restores focus", !Navigation.ConfirmationOpen && Navigation.teaReady && EventSystem.current.currentSelectedGameObject == Node("menu.start").gameObject);
                        Navigation.SetHasSave(true);
                        break;
                    case 17:
                        Click(Node("menu.continue").GetComponent<Button>());
                        Check("menu continue preserves tea", Navigation.CurrentPage == "dialogue" && Navigation.teaReady);
                        Navigation.ShowPage("menu");
                        break;
                    case 18:
                        Click(Node("menu.start").GetComponent<Button>());
                        break;
                    case 19:
                        Click(Node("menu.confirmAccept").GetComponent<Button>());
                        Check("menu confirmation accept resets tea", Navigation.CurrentPage == "dialogue" && !Navigation.teaReady && !Navigation.ConfirmationOpen);
                        Navigation.ShowPage("choices"); controller.ApplySample("two");
                        break;
                    case 20:
                        var toolbarParent = controller.sampleToolbar.transform.parent;
                        controller.sampleToolbar.transform.SetParent(Navigation.transform, true);
                        Navigation.reviewToolbar.SetActive(true);
                        Navigation.ShowPage("menu");
                        Check("external sample toolbar hidden synchronously on page exit", !controller.sampleToolbar.activeSelf);
                        Navigation.effects.SetPaused(true);
                        elapsed = Player.Elapsed;
                        Navigation.ShowPage("choices");
                        Check("reentry synchronizes pause before model LateUpdate and restores toolbar", Player.Frozen && Player.Elapsed == elapsed && !Player.modelCamera.enabled && Player.actors.All(a => !a.store.enabled && !a.physics.enabled) && controller.sampleToolbar.activeInHierarchy);
                        Navigation.ShowPage("menu");
                        Navigation.effects.SetPaused(false);
                        Navigation.ShowPage("choices");
                        Check("reentry synchronizes resume and external toolbar", !Player.Frozen && Player.modelCamera.enabled && Player.actors.All(a => a.store.enabled && a.physics.enabled) && controller.sampleToolbar.activeInHierarchy);
                        controller.sampleToolbar.transform.SetParent(toolbarParent, true);
                        Navigation.ShowPage("menu");
                        CreateInitiallyFrozenInstance();
                        break;
                    case 21:
                        Check("initially frozen fresh target receives first sampled native frame", initiallyFrozenPlayer.Frozen && initiallyFrozenPlayer.HasRenderedFrame && initiallyFrozenPlayer.Elapsed == 0 && !initiallyFrozenPlayer.modelCamera.enabled && initiallyFrozenPlayer.actors.All(a => !a.store.enabled && !a.physics.enabled));
                        initiallyFrozenPixels = ReadTarget(initiallyFrozenPlayer.modelCamera.targetTexture);
                        for (var i = 0; i < initiallyFrozenPlayer.actors.Length; i++)
                            Check(initiallyFrozenPlayer.actors[i].key + " initially frozen new target contains rendered model colors", CropColors(initiallyFrozenPixels, i) >= 16);
                        initiallyFrozenParameters = Parameters(initiallyFrozenPlayer);
                        break;
                    case 22:
                        Check("initially frozen instance retains first frame clock parameters and physics", initiallyFrozenPlayer.Frozen && initiallyFrozenPlayer.Elapsed == 0 && !initiallyFrozenPlayer.modelCamera.enabled && initiallyFrozenPlayer.actors.All(a => !a.store.enabled && !a.physics.enabled) && Parameters(initiallyFrozenPlayer).Select((p, i) => p.SequenceEqual(initiallyFrozenParameters[i])).All(v => v) && initiallyFrozenPixels.SequenceEqual(ReadTarget(initiallyFrozenPlayer.modelCamera.targetTexture)));
                        UnityEngine.Object.Destroy(frozenInstanceRoot);
                        frozenInstanceRoot = null;
                        Navigation.ShowPage("choices");
                        controller.ApplySample("two");
                        break;
                    case 23:
                        Check("final default sample restored", Navigation.CurrentPage == "choices" && controller.CurrentSample == "two" && controller.responses.Length == 2);
                        sequenceDone = true; Finish(null); return;
                }
                step++; SessionState.SetInt(Key + "step", step);
                // The first render can trigger URP's material-upgrade import pass.
                stageDeadline = EditorApplication.timeSinceStartup + (step == 1 ? 120 : 10);
            }
            catch (Exception error) { Finish(error); }
        }

        static void CreateInitiallyFrozenInstance()
        {
            frozenInstanceRoot = new GameObject("InitiallyFrozenChoicesVerification");
            frozenInstanceRoot.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelGuiChoicesReviewBuilder.PrefabPath);
            var instance = UnityEngine.Object.Instantiate(prefab, frozenInstanceRoot.transform, false);
            instance.GetComponent<PixelGuiChoicesReviewController>().enabled = false;
            initiallyFrozenPlayer = instance.GetComponent<PixelGuiChoicesModelPlayer>();
            initiallyFrozenPlayer.SetFrozen(true);
            Check("new instance frozen before Awake and first render", initiallyFrozenPlayer.Frozen && !initiallyFrozenPlayer.HasRenderedFrame && initiallyFrozenPlayer.Elapsed == 0);
            frozenInstanceRoot.SetActive(true);
            Check("initial freeze permits camera only until first sampled render", initiallyFrozenPlayer.Frozen && !initiallyFrozenPlayer.HasRenderedFrame && initiallyFrozenPlayer.Elapsed == 0 && initiallyFrozenPlayer.modelCamera.enabled && initiallyFrozenPlayer.actors.All(a => !a.store.enabled && !a.physics.enabled));
        }
        static float[][] Parameters() => Parameters(Player);
        static float[][] Parameters(PixelGuiChoicesModelPlayer player) => player.actors.Select(a => a.model.Parameters.Select(p => p.Value).ToArray()).ToArray();
        static bool Changed(float[] a, float[] b) => a.Length == b.Length && a.Where((v, i) => Mathf.Abs(v - b[i]) > .00001f).Any();
        static void CheckFrozen(string name)
        {
            Check(name + " freezes player camera physics and parameter stores", Player.Frozen && !Player.modelCamera.enabled && Player.actors.All(a => a.physics && !a.physics.enabled && !a.store.enabled));
        }
        static void CheckStill(string name)
        {
            CheckFrozen(name);
            Check(name + " holds clock and every parameter", Player.Elapsed == elapsed && Parameters().Select((p, i) => p.SequenceEqual(parameters[i])).All(v => v));
            Check(name + " holds actual model RT bytes", modelPixels.SequenceEqual(ReadTarget(Player.modelCamera.targetTexture)));
        }
        static string Text(Button button) => button.transform.Find("ResponseText").GetComponent<TMP_Text>().text;
        static PixelGuiReviewNode Node(string id) => Navigation.GetComponentsInChildren<PixelGuiReviewNode>(true).Single(n => n.nodeId == id);
        static PointerEventData Pointer() => new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        static void Click(Button button)
        {
            if (button.IsInteractable()) Check("pointer reaches " + button.name, Hit(button));
            ExecuteEvents.Execute(button.gameObject, Pointer(), ExecuteEvents.pointerClickHandler);
        }
        static bool Hit(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var rect = (RectTransform)button.transform;
            var position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
            var reached = hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
            if (!reached) Debug.Log("CHOICES_POINTER_DIAGNOSTIC: " + JsonConvert.SerializeObject(new { target = button.name, position = position.ToString(), screen = new[] { Screen.width, Screen.height }, mode = canvas.renderMode.ToString(), hits = hits.Select(h => new { name = h.gameObject.name, handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(h.gameObject)?.name, depth = h.depth, distance = h.distance, module = h.module.name }).ToArray() }));
            return reached;
        }
        static bool VisibleInViewport(Button button) => VisibleInViewport((RectTransform)button.transform);
        static bool VisibleInViewport(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return corners.All(c => controller.options.viewport.rect.Contains(controller.options.viewport.InverseTransformPoint(c)));
        }
        static void ScrollLong()
        {
            Canvas.ForceUpdateCanvases();
            var scroll = controller.options; var before = scroll.verticalNormalizedPosition;
            var canvas = scroll.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var position = RectTransformUtility.WorldToScreenPoint(camera, scroll.viewport.TransformPoint(scroll.viewport.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = position, scrollDelta = new Vector2(0, -3) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Check("pointer reaches response scroll and drag handlers", hits.Count > 0 && ExecuteEvents.GetEventHandler<IScrollHandler>(hits[0].gameObject) == scroll.gameObject && ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject) == scroll.gameObject);
            ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.scrollHandler);
            Canvas.ForceUpdateCanvases();
            Check("actual scroll event moves content", scroll.verticalNormalizedPosition < before);
            var afterScroll = scroll.verticalNormalizedPosition;
            var drag = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = position, pressPosition = position, pointerPressRaycast = hits.Count > 0 ? hits[0] : default };
            ExecuteEvents.Execute(scroll.gameObject, drag, ExecuteEvents.initializePotentialDrag);
            ExecuteEvents.Execute(scroll.gameObject, drag, ExecuteEvents.beginDragHandler);
            drag.position = position + Vector2.up * (scroll.content.rect.height + 1080) * canvas.scaleFactor;
            drag.delta = drag.position - position;
            ExecuteEvents.Execute(scroll.gameObject, drag, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(scroll.gameObject, drag, ExecuteEvents.endDragHandler);
            scroll.StopMovement(); Canvas.ForceUpdateCanvases();
            Check("actual drag event moves to bottom", scroll.verticalNormalizedPosition < afterScroll && scroll.verticalNormalizedPosition < .03f);
        }
        static void AuditResponseRendering(Color32[] visible)
        {
            Color32[] hidden;
            foreach (var response in controller.responses) response.gameObject.SetActive(false);
            try { hidden = Capture("unity-choices-hidden-responses-control"); }
            finally { foreach (var response in controller.responses) response.gameObject.SetActive(true); }
            var rendered = true;
            for (var i = 0; i < 2; i++)
            {
                var changed = 0;
                for (var y = 560 + i * 134; y < 676 + i * 134; y++)
                    for (var x = 976; x < 1784; x++)
                        if (!visible[(1079 - y) * 1920 + x].Equals(hidden[(1079 - y) * 1920 + x])) changed++;
                var passed = changed >= 1000;
                Check("default response " + i + " visibly changes at least 1000 pixels in its approved rectangle", passed);
                rendered &= passed;
            }
            if (!rendered) throw new InvalidOperationException("Default response artwork and text are absent from the actual rendered response rectangles.");
        }
        static void AuditChoices(string id)
        {
            var sample = controller.Samples.samples.Single(s => s.id == id);
            var count = id == "two" ? 2 : id == "multiple" ? 5 : id == "long" ? 6 : 3;
            Check("sample count and literal text " + id, controller.CurrentSample == id && controller.responses.Length == count && controller.responses.Select(Text).SequenceEqual(sample.options.Select(o => o.text)) && controller.responses.Select(b => b.IsInteractable()).SequenceEqual(sample.options.Select(o => o.enabled)));
            Check("five distinct approved sprite states " + id, controller.responses.All(b => b.transition == Selectable.Transition.SpriteSwap && b.image.sprite == controller.normal && b.spriteState.highlightedSprite == controller.hover && b.spriteState.pressedSprite == controller.pressed && b.spriteState.selectedSprite == controller.selected && b.spriteState.disabledSprite == controller.disabled && new[] { b.image.sprite, b.spriteState.highlightedSprite, b.spriteState.pressedSprite, b.spriteState.selectedSprite, b.spriteState.disabledSprite }.All(s => s && AssetDatabase.Contains(s)) && new[] { b.image.sprite, b.spriteState.highlightedSprite, b.spriteState.pressedSprite, b.spriteState.selectedSprite, b.spriteState.disabledSprite }.Distinct().Count() == 5));
            WithCanvas(() => { AuditText(Navigation.pages[Array.IndexOf(Navigation.pageIds, "choices")], "choices " + id); return 0; });
        }
        static void AuditText(GameObject root, string name)
        {
            var labels = root.GetComponentsInChildren<TMP_Text>(true).Where(t => t.isActiveAndEnabled && !string.IsNullOrEmpty(t.text)).ToArray();
            foreach (var label in labels)
            {
                label.ForceMeshUpdate();
                var missing = label.text.Where(c => !char.IsWhiteSpace(c) && (!label.font || !label.font.HasCharacter(c, true))).Distinct().ToArray();
                if (missing.Length > 0 || label.isTextTruncated || label.textInfo.characterCount != label.text.Length || label.preferredHeight > label.rectTransform.rect.height + 2 || label.textInfo.lineInfo.Take(label.textInfo.lineCount).Any(l => l.maxAdvance > label.rectTransform.rect.width - label.margin.x - label.margin.z + 2))
                    Debug.Log("CHOICES_TEXT_DIAGNOSTIC: " + JsonConvert.SerializeObject(new { page = name, label = label.name, text = label.text, enabled = label.enabled, missing = new string(missing), preferredHeight = label.preferredHeight, rect = label.rectTransform.rect.ToString(), characterCount = label.textInfo.characterCount, textLength = label.text.Length, truncated = label.isTextTruncated, advances = label.textInfo.lineInfo.Take(label.textInfo.lineCount).Select(l => l.maxAdvance).ToArray() }));
            }
            Check("all glyphs available " + name, labels.Length > 0 && labels.All(t => t.font && t.text.Where(c => !char.IsWhiteSpace(c)).All(c => t.font.HasCharacter(c, true))));
            Check("no truncated text or undersized label rectangles " + name, labels.Length > 0 && labels.All(t => !t.isTextTruncated && t.textInfo.characterCount == t.text.Length && t.preferredHeight <= t.rectTransform.rect.height + 2 && t.textInfo.lineInfo.Take(t.textInfo.lineCount).All(l => l.maxAdvance <= t.rectTransform.rect.width - t.margin.x - t.margin.z + 2)));
        }

        static T WithCanvas<T>(Func<T> action)
        {
            var canvas = Navigation.GetComponent<Canvas>(); var scaler = Navigation.GetComponent<CanvasScaler>(); var camera = Camera.main;
            var mode = canvas.renderMode; var oldCamera = canvas.worldCamera; var distance = canvas.planeDistance;
            var scale = canvas.scaleFactor; var scalerEnabled = scaler.enabled; var aspect = camera.aspect;
            try
            {
                scaler.enabled = false; canvas.scaleFactor = 1; camera.aspect = 1920f / 1080;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
                canvas.scaleFactor = 1; Canvas.ForceUpdateCanvases();
                foreach (var text in Navigation.GetComponentsInChildren<TMP_Text>(false)) { text.SetVerticesDirty(); text.ForceMeshUpdate(); }
                Canvas.ForceUpdateCanvases();
                return action();
            }
            finally
            {
                canvas.renderMode = mode; canvas.worldCamera = oldCamera; canvas.planeDistance = distance;
                camera.aspect = aspect; canvas.scaleFactor = scale; scaler.enabled = scalerEnabled; Canvas.ForceUpdateCanvases();
            }
        }
        static Color32[] Capture(string name, bool expected = true)
        {
            var camera = Camera.main; var oldTarget = camera.targetTexture;
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            try
            {
                target.Create(); camera.targetTexture = target;
                return WithCanvas(() =>
                {
                    if (Player.modelCamera.enabled && Player.stage.gameObject.activeInHierarchy)
                        RenderPipeline.SubmitRenderRequest(Player.modelCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = Player.modelCamera.targetTexture });
                    RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                    var pixels = ReadTarget(target);
                    var distinct = pixels.Select(c => (c.r << 16) | (c.g << 8) | c.b).Distinct().Count();
                    Check("actual 1920x1080 capture " + name, pixels.Length == 1920 * 1080 && (expected ? distinct >= 32 : distinct < 32));
                    var image = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
                    try { image.SetPixels32(pixels); image.Apply(); PixelGuiChoicesReviewBuilder.WriteNew(name + ".png", image.EncodeToPNG()); }
                    finally { UnityEngine.Object.DestroyImmediate(image); }
                    return pixels;
                });
            }
            finally { camera.targetTexture = oldTarget; target.Release(); UnityEngine.Object.DestroyImmediate(target); }
        }
        static Color32[] ReadTarget(RenderTexture target)
        {
            if (!target || target.width != 1920 || target.height != 1080) throw new InvalidOperationException("Expected a real 1920x1080 render target.");
            var previous = RenderTexture.active;
            var image = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
            try { RenderTexture.active = target; image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply(); return image.GetPixels32(); }
            finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(image); }
        }
        static IEnumerable<Color32> Crop(Color32[] pixels, int actor)
        {
            var x0 = actor == 0 ? 30 : 456; var x1 = actor == 0 ? 450 : 876;
            for (var y = 1080 - 1040; y < 1080 - 515; y += 2)
                for (var x = x0; x < x1; x += 2) yield return pixels[y * 1920 + x];
        }
        static bool CropChanged(Color32[] a, Color32[] b, int actor) => Crop(a, actor).Zip(Crop(b, actor), (x, y) => !x.Equals(y)).Count(v => v) >= 8;
        static int CropColors(Color32[] pixels, int actor) => Crop(pixels, actor).Where(c => c.a > 0).Select(c => (c.r << 16) | (c.g << 8) | c.b).Distinct().Count();

        static Dictionary<string, string> AssetHashes()
        {
            var root = PixelGuiChoicesReviewBuilder.ProjectPath(PixelGuiChoicesReviewBuilder.Root);
            var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories).Concat(new[] { root + ".meta" }).OrderBy(p => p, StringComparer.Ordinal);
            using (var algorithm = SHA256.Create())
                return files.ToDictionary(p => p == root + ".meta" ? PixelGuiChoicesReviewBuilder.Root + ".meta" : PixelGuiChoicesReviewBuilder.Root + "/" + p.Substring(root.Length + 1).Replace('\\', '/'), p => BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(p))).Replace("-", "").ToLowerInvariant());
        }
        static void Finish(Exception error)
        {
            if (finishing || !string.IsNullOrEmpty(SessionState.GetString(Key + "pending", "")))
            {
                if (error != null) { Errors.Add(error.ToString()); Persist(); }
                return;
            }
            finishing = true; SessionState.SetBool(Key + "active", false); EditorApplication.update -= Tick;
            if (frozenInstanceRoot) { UnityEngine.Object.Destroy(frozenInstanceRoot); frozenInstanceRoot = null; }
            if (error != null) { Errors.Add(error.ToString()); Debug.LogException(error); }
            Check("full verification sequence completed", sequenceDone);
            Persist();
            SessionState.SetString(Key + "pending", JsonConvert.SerializeObject(new {
                completed = sequenceDone, verifiedAt = DateTime.UtcNow.ToString("O"), unity = Application.unityVersion,
                environment = Application.platform + " graphics PlayMode", graphicsDevice = SystemInfo.graphicsDeviceType.ToString(),
                viewport = new[] { 1920, 1080 }, checks = Checks,
                timing = "120 second startup deadline; first sampled-render stage allows 120 seconds for URP material import, other stages allow 10 seconds; stages wait 0.6 seconds and a new runtime frame; motion requires at least 0.5 seconds and ten frames. Pointer checks use the actual Game view canvas and screen dimensions. Editor scheduling can fail these thresholds; no performance measurement.",
                cropCoordinates = "Full canvas top origin: taki x30..450, soyo x456..876, y515..1040. GetPixels32 bottom origin: y40..565; every second pixel compared as RGBA bytes.",
                scope = "Independent preview; formal story, save file persistence, external process exit code and user research are not verified."
            }));
            SessionState.SetFloat(Key + "finishDeadline", (float)EditorApplication.timeSinceStartup + 60);
            EditorApplication.update -= Complete; EditorApplication.update += Complete;
            EditorApplication.isPlaying = false;
        }
        static void Complete()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + "finishDeadline", 0)) EditorApplication.Exit(1);
                return;
            }
            EditorApplication.update -= Complete;
            try
            {
                var report = JObject.Parse(SessionState.GetString(Key + "pending", ""));
                AssetDatabase.SaveAssets();
                report["assetSha256"] = JObject.FromObject(AssetHashes());
                var finalErrors = JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "errors", "[]"));
                var rawLogs = JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "logs", "[]"));
                var checks = (JArray)report["checks"];
                checks.Add(JObject.FromObject(new { name = "all Editor and runtime error logs absent", passed = finalErrors.Count == 0 && rawLogs.Count == 0 }));
                checks.Add(JObject.FromObject(new { name = "PlayMode ended before final report", passed = !EditorApplication.isPlayingOrWillChangePlaymode }));
                report["playModeEnded"] = true;
                report["finalizedAt"] = DateTime.UtcNow.ToString("O");
                report["errors"] = JArray.FromObject(finalErrors); report["rawLogs"] = JArray.FromObject(rawLogs); report["runtimeErrors"] = rawLogs.Count;
                report["passed"] = checks.Count(c => (bool)c["passed"]);
                report["failed"] = checks.Count(c => !(bool)c["passed"]);
                PixelGuiChoicesReviewBuilder.WriteReport("unity-verification.json", report);
                Application.logMessageReceived -= Log; SessionState.SetString(Key + "pending", "");
                var success = (bool)report["completed"] && (bool)report["playModeEnded"] && checks.Count > 0 && (int)report["failed"] == 0 && finalErrors.Count == 0 && rawLogs.Count == 0;
                Debug.Log("PIXEL_GUI_CHOICES_VERIFICATION: " + report["passed"] + " passed / " + report["failed"] + " failed");
                EditorApplication.Exit(success ? 0 : 1);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
#endif
