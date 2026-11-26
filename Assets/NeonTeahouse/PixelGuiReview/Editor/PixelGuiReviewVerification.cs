#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIToUGUI.Lite;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    public static class PixelGuiReviewVerification
    {
        private sealed class Check { public string name; public bool passed; }
        private static readonly List<Check> Checks = new List<Check>();
        private static readonly List<string> Errors = new List<string>();
        private static readonly List<string> EditorIntegrationErrors = new List<string>();
        private static PixelGuiReviewController controller;
        private static Dictionary<string, PixelGuiReviewNode> nodes;
        private static double nextTick;
        private static double deadline;
        private static int step;

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            if (!SessionState.GetBool("PixelGuiReview.Verify", false)) return;
            Subscribe();
        }

        public static void Begin()
        {
            SessionState.SetString("PixelGuiReview.Errors", "[]");
            SessionState.SetString("PixelGuiReview.EditorIntegrationErrors", "[]");
            SessionState.SetBool("PixelGuiReview.Verify", true);
            Subscribe();
            EditorApplication.isPlaying = true;
        }

        private static void Subscribe()
        {
            Checks.Clear();
            Errors.Clear();
            Errors.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString("PixelGuiReview.Errors", "[]")));
            EditorIntegrationErrors.Clear();
            EditorIntegrationErrors.AddRange(JsonConvert.DeserializeObject<List<string>>(SessionState.GetString("PixelGuiReview.EditorIntegrationErrors", "[]")));
            step = 0;
            deadline = EditorApplication.timeSinceStartup + 90;
            nextTick = EditorApplication.timeSinceStartup + 1;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Application.logMessageReceived -= Log;
            Application.logMessageReceived += Log;
        }

        private static void Log(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                var entry = type + ": " + message + "\n" + stack;
                if (message == "[Locus] Native broker bridge is required but did not start."
                    && stack.Contains("Locus.LocusBridge") && stack.Contains("LocusBridge.cs"))
                {
                    EditorIntegrationErrors.Add(entry);
                    SessionState.SetString("PixelGuiReview.EditorIntegrationErrors", JsonConvert.SerializeObject(EditorIntegrationErrors));
                }
                else
                {
                    Errors.Add(entry);
                    SessionState.SetString("PixelGuiReview.Errors", JsonConvert.SerializeObject(Errors));
                }
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                if (EditorApplication.timeSinceStartup > deadline) Finish(new Exception("Play mode did not start within 90 seconds."));
                return;
            }
            if (EditorApplication.timeSinceStartup < nextTick) return;
            nextTick = EditorApplication.timeSinceStartup + .4;
            try
            {
                if (step == 0)
                {
                    controller = UnityEngine.Object.FindAnyObjectByType<PixelGuiReviewController>();
                    if (controller == null) throw new Exception("Review controller missing.");
                    nodes = controller.GetComponentsInChildren<PixelGuiReviewNode>(true).ToDictionary(n => n.nodeId);
                    VerifyBehavior();
                    controller.reviewToolbar.SetActive(false);
                    controller.SetActorGuides(true);
                    controller.SetTeaReady(false);
                    controller.ShowPage("dialogue");
                    var canvas = controller.GetComponent<Canvas>();
                    canvas.enabled = false;
                    try { Capture("unity-blank-control", false); }
                    finally { canvas.enabled = true; }
                }
                else if (step <= controller.pageIds.Length)
                {
                    Capture("unity-" + controller.pageIds[step - 1]);
                    if (step < controller.pageIds.Length) controller.ShowPage(controller.pageIds[step]);
                    else { controller.ShowPage("dialogue"); controller.SetTeaReady(true); controller.SetActorGuides(false); }
                }
                else if (step == controller.pageIds.Length + 1)
                {
                    Capture("unity-dialogue-brewed");
                    controller.ShowPage("journal");
                    nodes["journal.entry"].GetComponentInChildren<TMP_Text>().text = string.Join("\n", Enumerable.Repeat("长中文边界预览：旧纸留下笔迹，茶汤仍温着。", 35));
                    Canvas.ForceUpdateCanvases();
                }
                else if (step == controller.pageIds.Length + 2)
                {
                    var scroll = nodes["journal.entry"].GetComponent<ScrollRect>();
                    var before = scroll.content.anchoredPosition.y;
                    scroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -5) });
                    Record("long Chinese body scrolls inside masked viewport", scroll.content.anchoredPosition.y > before);
                    Capture("unity-journal-long");
                }
                else { Finish(null); return; }
                step++;
            }
            catch (Exception exception) { Finish(exception); }
        }

        private static void Record(string name, bool passed)
        {
            Checks.Add(new Check { name = name, passed = passed });
            Debug.Log("PIXEL_GUI_CHECK: " + name + " = " + passed);
        }

        private static void VerifyBehavior()
        {
            Record("nine real Lite page roots", controller.pages.Length == 9 && controller.pages.All(p => p.GetComponent<AIToUGUILitePageRoot>() != null));
            Record("scene pages connected to editable prefabs in EditMode", SessionState.GetBool("PixelGuiReview.PrefabLinks", false));
            Record("scroll bodies preserve HTML line spacing", new[] { "dialogue.dialogueText", "journal.entry", "backlog.lines" }.All(id => { var t=nodes[id].GetComponentInChildren<TMP_Text>(); return Mathf.Approximately(t.lineSpacing,t.fontSize*.3f); }));
            var footer = nodes["backroom.footer"].GetComponent<RectTransform>();
            var settings = nodes["backroom.settings"].GetComponent<RectTransform>();
            var back = nodes["backroom.back"].GetComponent<RectTransform>();
            Record("backroom footer fits between bottom buttons", footer.anchoredPosition.x >= settings.anchoredPosition.x + settings.sizeDelta.x && footer.anchoredPosition.x + footer.sizeDelta.x <= back.anchoredPosition.x);
            Record("only dialogue initially visible", controller.CurrentPage == "dialogue" && controller.pages.Count(p => p.activeSelf) == 1);
            Record("tea initially hidden", !controller.tea.activeSelf && !controller.teaLabel.activeSelf);
            Record("guest summary initially visible", controller.guestBody.activeSelf);
            Record("two empty editable Live2D containers", controller.actorSlots.Length == 2 && controller.actorSlots.All(s => s.GetComponent<RectTransform>().sizeDelta == new Vector2(430,345)));
            Record("tea-room crop bounds", nodes["dialogue.background"].GetComponent<RectTransform>().sizeDelta == new Vector2(1035,870) && nodes["dialogue.background"].GetComponent<RectMask2D>() != null);
            Record("tea-room background and mask decode", nodes["dialogue.background"].GetComponentsInChildren<Image>().All(i => i.sprite != null));
            Record("point-filtered referenced sprites", controller.GetComponentsInChildren<Image>(true).Where(i => i.sprite != null).All(i => i.sprite.texture.filterMode == FilterMode.Point && i.sprite.texture.mipmapCount == 1));
            Record("pixel font on all labels", controller.GetComponentsInChildren<TMP_Text>(true).All(t => t.font != null && t.font.name == "TeaPixel"));
            Record("complete Chinese glyph coverage", controller.GetComponentsInChildren<TMP_Text>(true).All(t => t.text.Where(c => !char.IsControl(c)).All(c => t.font.HasCharacter(c))));
            Record("button five-state sprites", nodes.Values.Where(n => n.GetComponent<Button>() != null).All(n => { var b=n.GetComponent<Button>(); return b.image.sprite != null && b.spriteState.highlightedSprite != null && b.spriteState.pressedSprite != null && b.spriteState.selectedSprite != null && b.spriteState.disabledSprite != null; }));
            Record("nine-slice native border enlarged threefold", nodes["dialogue.dialoguePanel"].GetComponent<Image>().type == Image.Type.Sliced && Mathf.Approximately(nodes["dialogue.dialoguePanel"].GetComponent<Image>().pixelsPerUnitMultiplier,1f/3f));
            var advance = nodes["dialogue.talk"].GetComponent<Button>();
            Record("dialogue buttons receive pointer rays", HitTest(advance));
            Click(advance);
            Record("conversation button opens choices", controller.CurrentPage == "choices");
            Click(nodes["choices.choice0"].GetComponent<Button>());
            Record("choice returns to dialogue", controller.CurrentPage == "dialogue");
            Click(nodes["dialogue.brew"].GetComponent<Button>());
            Record("brew button opens brewing", controller.CurrentPage == "brewing");
            Click(nodes["brewing.confirm"].GetComponent<Button>());
            Record("confirm opens feedback", controller.CurrentPage == "feedback");
            Record("confirm reveals tea and label", controller.teaReady && controller.tea.activeSelf && controller.teaLabel.activeSelf && !controller.guestBody.activeSelf);
            Record("brewed tea outside actor area", controller.tea.GetComponent<RectTransform>().anchoredPosition == new Vector2(1370,-370) && controller.tea.GetComponent<RectTransform>().sizeDelta == new Vector2(200,200));
            Click(nodes["feedback.continue"].GetComponent<Button>());
            Record("continue opens backroom", controller.CurrentPage == "backroom");
            Click(nodes["backroom.open0"].GetComponent<Button>());
            Record("backroom opens journal", controller.CurrentPage == "journal");
            Click(nodes["journal.saveJournal"].GetComponent<Button>());
            Record("journal save is isolated preview", controller.CurrentPage == "journal" && controller.status.text.Contains("未连接游戏数据"));
            Click(nodes["journal.back"].GetComponent<Button>());
            Record("journal returns to dialogue", controller.CurrentPage == "dialogue");
            controller.SetTeaReady(false);
            Record("reset tea restores pre-brew state", !controller.tea.activeSelf && !controller.teaLabel.activeSelf && controller.guestBody.activeSelf);
            controller.SetActorGuides(false);
            Record("guides hide without hiding actor containers", controller.actorSlots.All(s => s.activeSelf && !s.transform.Find("PlacementGuide").gameObject.activeSelf));
            var disabled = nodes["dialogue.brew"].GetComponent<Button>();
            disabled.interactable = false;
            Click(disabled);
            Record("disabled button rejects pointer click", controller.CurrentPage == "dialogue");
            disabled.interactable = true;
            foreach (var id in controller.pageIds)
            {
                controller.ShowPage(id);
                Canvas.ForceUpdateCanvases();
                Record("page navigation: " + id, controller.CurrentPage == id && controller.pages.Count(p => p.activeSelf) == 1);
            }
            var previous = controller.CurrentPage;
            try { controller.ShowPage("invalid-page"); Record("unknown page rejected",false); }
            catch (ArgumentException) { Record("unknown page rejected",controller.CurrentPage == previous); }
            var volume = nodes["settings.volume"].GetComponent<Slider>();
            var rect = (RectTransform)volume.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector2(rect.rect.xMax-4,rect.rect.center.y)));
            volume.OnPointerDown(new PointerEventData(EventSystem.current) { button=PointerEventData.InputButton.Left,position=point });
            Record("volume slider pointer changes value", volume.value > 90 && volume.handleRect != null);
            volume.value = 70;
            Record("slider defaults preserved", Mathf.Approximately(volume.value,70) && Mathf.Approximately(nodes["settings.speedSlider"].GetComponent<Slider>().value,50));
            Record("scrollable reading bodies", new[] { "dialogue.dialogueText","journal.entry","backlog.lines" }.All(id => nodes[id].GetComponent<ScrollRect>()?.viewport.GetComponent<RectMask2D>() != null));
            Record("locked business identifiers retained as metadata", nodes["dialogue.brew"].bindingKey == "Day1Command.OpenBrewing" && nodes["brewing.confirm"].bindingKey == "Day1Command.Brew");
            foreach (var id in controller.pageIds)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelGuiReviewBuilder.Root + "/Prefabs/PixelGui_" + id + ".prefab");
                Record("saved editable prefab: " + id, prefab != null && prefab.GetComponent<AIToUGUILitePageRoot>() != null);
            }
        }

        private static void Click(Button button) => ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

        private static bool HitTest(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position=point },results);
            return results.Count > 0 && results[0].gameObject == button.gameObject;
        }

        private static void Capture(string name, bool expectedUi = true)
        {
            var camera = Camera.main;
            var canvas = controller.GetComponent<Canvas>();
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            var previousPlane = canvas.planeDistance;
            var active = RenderTexture.active;
            var rt = new RenderTexture(1920,1080,24);
            var texture = new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5;
                camera.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0,0,1920,1080),0,0);
                texture.Apply();
                File.WriteAllBytes(PixelGuiReviewBuilder.EvidencePath(name + ".png"),texture.EncodeToPNG());
                var colors = texture.GetPixels32().Select(c => (c.r << 16) | (c.g << 8) | c.b).Distinct().Count();
                var rendered = colors >= 32;
                Record(expectedUi ? "rendered screenshot: " + name : "blank render rejected by screenshot check", rendered == expectedUi);
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = active;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousPlane;
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(rt);
                Canvas.ForceUpdateCanvases();
            }
        }

        private static void Finish(Exception exception)
        {
            SessionState.SetBool("PixelGuiReview.Verify",false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= Log;
            if (exception != null) { Errors.Add(exception.ToString()); Record("verification completes",false); }
            Record("no preview errors excluding separately recorded Locus editor integration failure",Errors.Count == 0);
            var passed = Checks.Count(c => c.passed);
            var failed = Checks.Count - passed;
            File.WriteAllText(PixelGuiReviewBuilder.EvidencePath("unity-verification.json"), JsonConvert.SerializeObject(new {
                verifiedAt=DateTime.UtcNow.ToString("O"), environment="Windows Unity " + Application.unityVersion + " PlayMode with graphics",
                builder="AIToUGUILitePreviewBuilder.BuildAll", pageCount=controller == null ? 0 : controller.pages.Length,
                viewport=new[]{1920,1080}, passed, failed, checks=Checks, errors=Errors, editorIntegrationErrors=EditorIntegrationErrors,
                errorScope="Only the exact Locus native broker startup error with a LocusBridge.cs stack is classified separately; all other captured errors fail verification",
                timing="Editor update waits 0.4 s between render states; play mode startup limit 90 s",
                scope="Independent preview controls; no game commands, save data or Live2D models exercised"
            }, Formatting.Indented));
            Debug.Log("PIXEL_GUI_VERIFICATION: " + passed + " passed / " + failed + " failed.");
            if (Application.isBatchMode) EditorApplication.Exit(failed == 0 ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}
#endif
