#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIToUGUI.Lite;
using NeonTeahouse.PixelGui;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    // Written before the builder/runtime. Run only with a graphics-enabled Editor.
    [InitializeOnLoad]
    public static class PixelGuiNextReviewVerification
    {
        const string Key = "PixelGuiNext.Verify.";
        static PixelGuiNextReviewController controller;
        static double deadline, next;
        static int step;
        static readonly List<object> Checks = new List<object>();
        static readonly List<string> Errors = new List<string>();
        static readonly List<string> RawLogs = new List<string>();
        static readonly List<string> IntegrationErrors = new List<string>();
        static int failed;
        static float phase;
        static byte[] firstFrame;
        sealed class DustSample { public float elapsed, x, y; }
        static readonly List<DustSample> DustSamples = new List<DustSample>();
        static PixelGuiNextReviewVerification()
        {
            if (!string.IsNullOrEmpty(SessionState.GetString(Key + "pending", "")))
            {
                Errors.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "errors", "[]")));
                RawLogs.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "logs", "[]")));
                IntegrationErrors.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "integration", "[]")));
                Application.logMessageReceived += Log;
                EditorApplication.update += Complete;
            }
            else if (SessionState.GetBool(Key + "active", false)) Subscribe();
        }
        public static void Arm()
        {
            foreach (var suffix in new[] { "errors", "logs", "integration" }) SessionState.SetString(Key + suffix, "[]");
            SessionState.SetBool(Key + "active", true);
            Subscribe();
        }
        public static void Begin() { EditorApplication.isPlaying = true; }
        static void Subscribe()
        {
            Checks.Clear(); failed = 0; step = 0;
            Errors.Clear(); Errors.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "errors", "[]")));
            RawLogs.Clear(); RawLogs.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "logs", "[]")));
            IntegrationErrors.Clear(); IntegrationErrors.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "integration", "[]")));
            deadline = EditorApplication.timeSinceStartup + 120; next = EditorApplication.timeSinceStartup + 1;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
        }
        static void Log(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            var raw = type + ": " + message + "\n" + stack;
            RawLogs.Add(raw);
            if (message == "[Locus] Native broker bridge is required but did not start." && stack.Contains("Locus.LocusBridge") && stack.Contains("LocusBridge.cs")) IntegrationErrors.Add(raw);
            else Errors.Add(raw);
            SessionState.SetString(Key + "errors", JsonConvert.SerializeObject(Errors));
            SessionState.SetString(Key + "logs", JsonConvert.SerializeObject(RawLogs));
            SessionState.SetString(Key + "integration", JsonConvert.SerializeObject(IntegrationErrors));
        }
        static void Check(string name, bool ok)
        {
            Checks.Add(new { name, passed = ok }); if (!ok) failed++;
            Debug.Log("PIXEL_GUI_NEXT_CHECK: " + name + " = " + ok);
        }
        public static void Fail(Exception error) { Finish(error); }
        static void Tick()
        {
            if (EditorApplication.isCompiling || !EditorApplication.isPlaying)
            {
                if (EditorApplication.timeSinceStartup > deadline) Finish(new Exception("Play mode startup exceeded 120 seconds."));
                return;
            }
            if (controller && step == 8)
            {
                var dust=controller.effects.motions.First(m => m.kind == 1);
                var elapsed=controller.effects.Elapsed;
                if (DustSamples.Count == 0 || elapsed != DustSamples.Last().elapsed)
                    DustSamples.Add(new DustSample {elapsed=elapsed,x=dust.rect.anchoredPosition.x,y=dust.rect.anchoredPosition.y});
            }
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .5;
            try
            {
                if (step == 0)
                {
                    controller = UnityEngine.Object.FindAnyObjectByType<PixelGuiNextReviewController>();
                    if (controller == null) throw new Exception("Missing isolated menu runtime controller.");
                    Check("graphics device enabled", SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null);
                    Check("ten Lite roots", controller.pages.Length == 10 && controller.pages.All(p => p.GetComponent<AIToUGUILitePageRoot>() != null));
                    Check("default menu only", controller.CurrentPage == "menu" && controller.pages.Count(p => p.activeSelf) == 1);
                    Check("keyboard focus starts on new game", EventSystem.current.currentSelectedGameObject == Node("menu.start").gameObject);
                    Canvas.ForceUpdateCanvases();
                    var selected = EventSystem.current.currentSelectedGameObject;
                    ExecuteEvents.Execute(selected, new AxisEventData(EventSystem.current) { moveDir=MoveDirection.Down, moveVector=Vector2.down }, ExecuteEvents.moveHandler);
                    Check("keyboard move selects continue", EventSystem.current.currentSelectedGameObject == Node("menu.continue").gameObject);
                    EventSystem.current.SetSelectedGameObject(selected);
                    ExecuteEvents.Execute(selected, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                    Check("keyboard submit opens confirmation", controller.ConfirmationOpen && EventSystem.current.currentSelectedGameObject == Node("menu.confirmCancel").gameObject);
                    ExecuteEvents.Execute(EventSystem.current.currentSelectedGameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                    Check("keyboard cancel restores focus", !controller.ConfirmationOpen && EventSystem.current.currentSelectedGameObject == selected);
#if ENABLE_INPUT_SYSTEM
                    Check("input backend supports UI module", true);
#else
                    Check("input backend supports UI module", false);
#endif
                    Check("no missing scripts", controller.GetComponentsInChildren<Transform>(true).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0));
                    Check("menu metadata exactly 21 nodes", controller.pages[0].GetComponentsInChildren<PixelGuiReviewNode>(true).Length == 21);
                    Check("old controller absent", controller.GetComponentsInChildren<PixelGuiReviewController>(true).Length == 0);
                    Check("prefab connections validated before play", SessionState.GetBool("PixelGuiNext.PrefabLinks", false));
                    var scaler = controller.GetComponent<CanvasScaler>();
                    Check("1920x1080 Expand", scaler.referenceResolution == new Vector2(1920,1080) && scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand);
                    Check("independent menu font", controller.pages[0].GetComponentsInChildren<TMP_Text>(true).All(t => t.font.name == "TeaPixel_menu" && t.text.Where(c => !char.IsControl(c)).All(c => t.font.HasCharacter(c))));
                    var menuFont=controller.pages[0].GetComponentInChildren<TMP_Text>(true).font;
                    Check("dynamic font atlas survives Editor shutdown", menuFont.atlasPopulationMode == AtlasPopulationMode.Dynamic && !new SerializedObject(menuFont).FindProperty("m_ClearDynamicDataOnBuild").boolValue && menuFont.atlasTextures.All(atlas => atlas && atlas.width > 1 && atlas.height > 1));
                    Check("menu text not truncated", controller.pages[0].GetComponentsInChildren<TMP_Text>(true).All(t => t.overflowMode == TextOverflowModes.Overflow));
                    Check("five button sprite states", controller.pages[0].GetComponentsInChildren<Button>(true).All(b => b.transition == Selectable.Transition.SpriteSwap && b.image.sprite && b.spriteState.highlightedSprite && b.spriteState.pressedSprite && b.spriteState.selectedSprite && b.spriteState.disabledSprite && Mathf.Approximately(b.image.pixelsPerUnitMultiplier,1f/3f)));
                    Check("persistent animation frames", controller.effects.strips.Length == 2 && controller.effects.strips.All(s => s.frames.Length == 8 && s.frames.All(f => f != null && AssetDatabase.Contains(f))));
                    Check("flame and steam frame rates", controller.effects.strips[0].fps == 8 && controller.effects.strips[1].fps == 5);
                    Check("atmosphere counts", controller.effects.CountKind(0) == 7 && controller.effects.CountKind(1) == 14 && controller.effects.CountKind(2) == 22 && controller.effects.CountKind(3) == 4 && controller.effects.CountKind(4) == 3);
                    Check("atmosphere never intercepts pointer", controller.effects.atmosphere.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget));
                    Check("source exterior mask", controller.effects.exterior.anchoredPosition == new Vector2(578,-428) && controller.effects.exterior.sizeDelta == new Vector2(126,127) && controller.effects.exterior.GetComponent<RectMask2D>() != null);
                    controller.reviewToolbar.SetActive(false);
                    var canvas = controller.GetComponent<Canvas>(); canvas.enabled = false;
                    try { Capture("unity-blank-control", false); } finally { canvas.enabled = true; }
                    Capture("unity-menu-has-save");
                    controller.SetTeaReady(true); controller.SetHasSave(false);
                }
                else if (step == 1)
                {
                    var b = Node("menu.continue").GetComponent<Button>();
                    Check("no-save continue is disabled and raycastable", !b.IsInteractable() && Hit(b));
                    Click("menu.continue"); Check("disabled continue cannot navigate", controller.CurrentPage == "menu");
                    Capture("unity-menu-no-save"); Click("menu.start");
                    Check("no-save new game opens modal", controller.ConfirmationOpen);
                    Check("modal disables underlying controls", !Node("menu.start").GetComponent<Button>().IsInteractable() && !Hit(Node("menu.continue").GetComponent<Button>()));
                    controller.ShowPage("settings"); controller.ToggleHasSave(); controller.ToggleTeaReady();
                    Check("modal blocks toolbar actions", controller.CurrentPage == "menu" && !controller.hasSave && controller.teaReady);
                    Check("modal cancel receives pointer", Hit(Node("menu.confirmCancel").GetComponent<Button>()));
                    Capture("unity-menu-confirm-no-save"); Click("menu.confirmCancel");
                    Check("cancel preserves tea and no-save", controller.teaReady && !controller.hasSave && !controller.ConfirmationOpen);
                    controller.SetHasSave(true); Click("menu.start");
                }
                else if (step == 2)
                {
                    Capture("unity-menu-confirm"); Click("menu.confirmCancel");
                    Check("cancel preserves has-save", controller.hasSave && controller.teaReady);
                    Click("menu.start"); Click("menu.confirmAccept");
                    Check("accept resets tea and enters dialogue", controller.CurrentPage == "dialogue" && !controller.teaReady && controller.hasSave);
                    Check("support tea invariants", !controller.tea.activeSelf && !controller.teaLabel.activeSelf && controller.guestBody.activeSelf);
                    Click("dialogue.talk"); Check("conversation opens choices", controller.CurrentPage == "choices");
                    Click("choices.choice0"); Click("dialogue.brew"); Check("brew opens brewing", controller.CurrentPage == "brewing");
                    Click("brewing.confirm"); Check("brewing confirms tea", controller.CurrentPage == "feedback" && controller.teaReady && controller.tea.activeSelf && !controller.guestBody.activeSelf);
                    Capture("unity-feedback-brewed"); Click("feedback.continue");
                    Check("feedback opens backroom", controller.CurrentPage == "backroom");
                    controller.ShowPage("menu"); Click("menu.continue"); Check("continue retains tea", controller.CurrentPage == "dialogue" && controller.teaReady);
                    Capture("unity-dialogue-brewed"); controller.ShowPage("menu"); Click("menu.cabinet");
                }
                else if (step >= 3 && step <= 5)
                {
                    var id = new[] { "cabinet", "backlog", "settings" }[step-3];
                    Check("menu opens " + id, controller.CurrentPage == id); Capture("unity-" + id);
                    Click(id + ".back"); Check(id + " returns to menu", controller.CurrentPage == "menu");
                    if (step < 5) Click("menu." + new[] { "backlog", "settings" }[step-3]);
                    else { controller.reviewToolbar.SetActive(true); controller.ShowPage("journal"); }
                }
                else if (step == 6)
                {
                    Check("support toolbar has return to menu", controller.returnToMenu != null && Hit(controller.returnToMenu));
                    ExecuteEvents.Execute(controller.returnToMenu.gameObject, new PointerEventData(EventSystem.current) { button=PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
                    Check("toolbar return click", controller.CurrentPage == "menu");
                    foreach (var id in controller.pageIds) { controller.ShowPage(id); Check("support selection " + id, controller.CurrentPage == id && controller.pages.Count(p => p.activeSelf) == 1); Check("keyboard focus on active page " + id, EventSystem.current.currentSelectedGameObject && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(controller.pages[Array.IndexOf(controller.pageIds,id)].transform)); }
                    controller.ShowPage("menu"); controller.reviewToolbar.SetActive(false);
                    controller.effects.SetPaused(true); phase = controller.effects.Elapsed;
                }
                else if (step == 7)
                {
                    Check("pause preserves phase", controller.effects.Elapsed == phase);
                    controller.effects.SetPaused(false); firstFrame = Capture("unity-menu-effects-a");
                }
                else if (step == 8)
                {
                    var second = Capture("unity-menu-effects-b");
                    Check("effects advance between real renders", !firstFrame.SequenceEqual(second));
                    Check("continuous dust sampled on runtime updates", DustSamples.Count >= 10 && DustSamples.Zip(DustSamples.Skip(1),(a,b) => b.x != a.x && b.y != a.y).All(changed => changed));
                    Check("sprite selection follows elapsed time", controller.effects.strips.All(s => s.target.sprite == s.frames[Mathf.FloorToInt(controller.effects.Elapsed*s.fps)%8]));
                    controller.effects.SetReducedMotion(true); phase = controller.effects.Elapsed;
                }
                else if (step == 9)
                {
                    Check("reduced motion hides atmosphere and holds frames", !controller.effects.atmosphere.activeSelf && controller.effects.Elapsed == phase && controller.effects.strips.All(s => s.target.sprite == s.frames[0]));
                    Capture("unity-menu-reduced-motion"); Finish(null); return;
                }
                step++;
            }
            catch (Exception e) { Finish(e); }
        }
        static PixelGuiReviewNode Node(string id) => controller.GetComponentsInChildren<PixelGuiReviewNode>(true).Single(n => n.nodeId == id);
        static void Click(string id)
        {
            var b = Node(id).GetComponent<Button>();
            if (b.IsInteractable()) Check("pointer reaches " + id, Hit(b));
            ExecuteEvents.Execute(b.gameObject, new PointerEventData(EventSystem.current) { button=PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        }
        static bool Hit(Button b)
        {
            Canvas.ForceUpdateCanvases();
            var canvas = controller.GetComponent<Canvas>();
            var mode = canvas.renderMode; var camera = canvas.worldCamera; var distance = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = Camera.main; canvas.planeDistance = 5;
            Camera.main.Render();
            canvas.renderMode = mode; canvas.worldCamera = camera; canvas.planeDistance = distance;
            Canvas.ForceUpdateCanvases(); var rect = (RectTransform)b.transform;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)) },hits);
            return hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == b.gameObject;
        }
        static byte[] Capture(string name, bool expected = true)
        {
            var canvas = controller.GetComponent<Canvas>(); var camera = Camera.main;
            var mode=canvas.renderMode; var cam=canvas.worldCamera; var distance=canvas.planeDistance;
            var oldTarget=camera.targetTexture; var oldActive=RenderTexture.active;
            var rt = new RenderTexture(1920,1080,24); var texture = new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=5;
                camera.targetTexture=rt; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active=rt;
                texture.ReadPixels(new Rect(0,0,1920,1080),0,0); texture.Apply();
                var png=texture.EncodeToPNG(); PixelGuiNextReviewBuilder.WriteNew(name + ".png",png);
                var distinct=texture.GetPixels32().Select(c => (c.r<<16)|(c.g<<8)|c.b).Distinct().Count();
                Check("actual 1920x1080 capture " + name, (distinct >= 32) == expected);
                return png;
            }
            finally
            {
                camera.targetTexture=oldTarget; RenderTexture.active=oldActive; canvas.renderMode=mode; canvas.worldCamera=cam; canvas.planeDistance=distance;
                UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(rt); Canvas.ForceUpdateCanvases();
            }
        }
        static Dictionary<string,string> AssetHashes()
        {
            var root=PixelGuiNextReviewBuilder.ProjectPath(PixelGuiNextReviewBuilder.Root);
            using (var algorithm=System.Security.Cryptography.SHA256.Create())
                return Directory.GetFiles(root,"*",SearchOption.AllDirectories).OrderBy(p => p,StringComparer.Ordinal).ToDictionary(
                    p => PixelGuiNextReviewBuilder.Root + "/" + p.Substring(root.Length+1).Replace('\\','/'),
                    p => BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(p))).Replace("-","").ToLowerInvariant());
        }
        static void Finish(Exception error)
        {
            SessionState.SetBool(Key + "active",false); EditorApplication.update -= Tick;
            if (error != null) { Errors.Add(error.ToString()); Check("verification completed",false); Debug.LogException(error); }
            SessionState.SetString(Key + "errors",JsonConvert.SerializeObject(Errors));
            SessionState.SetString(Key + "pending",JsonConvert.SerializeObject(new {
                verifiedAt=DateTime.UtcNow.ToString("O"), environment="Windows Unity " + Application.unityVersion + " graphics PlayMode", viewport=new[]{1920,1080},
                passed=Checks.Count-failed, failed, checks=Checks, errors=Errors, rawLogs=RawLogs, editorIntegrationErrors=IntegrationErrors, dustSamples=DustSamples,
                timing="0.5 second Editor update intervals, 120 second startup deadline; frame timing not a performance measurement",
                scope="Isolated preview only; formal gameplay, save files and Live2D not exercised"
            }));
            SessionState.SetFloat(Key + "finishDeadline",(float)EditorApplication.timeSinceStartup+60);
            EditorApplication.update -= Complete; EditorApplication.update += Complete;
            EditorApplication.isPlaying=false;
        }
        static void Complete()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + "finishDeadline",0)) EditorApplication.Exit(1);
                return;
            }
            EditorApplication.update -= Complete;
            try
            {
                var report=Newtonsoft.Json.Linq.JObject.Parse(SessionState.GetString(Key + "pending",""));
                AssetDatabase.SaveAssets();
                var finalErrors=JsonConvert.DeserializeObject<List<string>>(SessionState.GetString(Key + "errors","[]"));
                var noErrors=finalErrors.Count == 0;
                ((Newtonsoft.Json.Linq.JArray)report["checks"]).Add(Newtonsoft.Json.Linq.JObject.FromObject(new {name="no unclassified Editor or runtime errors",passed=noErrors}));
                report["passed"]=(int)report["passed"]+(noErrors ? 1 : 0);
                report["failed"]=(int)report["failed"]+(noErrors ? 0 : 1);
                report["errors"]=Newtonsoft.Json.Linq.JArray.FromObject(finalErrors);
                report["rawLogs"]=Newtonsoft.Json.Linq.JArray.Parse(SessionState.GetString(Key + "logs","[]"));
                report["editorIntegrationErrors"]=Newtonsoft.Json.Linq.JArray.Parse(SessionState.GetString(Key + "integration","[]"));
                report["assetSha256"]=Newtonsoft.Json.Linq.JObject.FromObject(AssetHashes());
                Application.logMessageReceived -= Log;
                PixelGuiNextReviewBuilder.WriteReport("unity-verification.json",report);
                SessionState.SetString(Key + "pending","");
                var failures=(int)report["failed"];
                Debug.Log("PIXEL_GUI_NEXT_VERIFICATION: " + report["passed"] + " passed / " + failures + " failed");
                EditorApplication.Exit(failures == 0 ? 0 : 1);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
#endif
