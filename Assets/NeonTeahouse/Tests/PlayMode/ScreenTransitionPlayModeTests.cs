using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class ScreenTransitionPlayModeTests
    {
        private GameObject root, events;
        private EventSystem previousEvents;
        private bool previousReduced;

        [UnitySetUp] public IEnumerator SetUp()
        {
            previousReduced = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
            previousEvents = EventSystem.current;
            root = new GameObject("Transition test", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 2000;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            events = new GameObject("Transition events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();
            yield return null;
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(root); Object.Destroy(events);
            GuiMotionPreferences.SetReducedMotion(previousReduced, false);
            yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled) EventSystem.current = previousEvents;
        }

        [UnityTest] public IEnumerator ReverseCloseKeepsCurrentOpacityAndCannotRunTheOldHiddenCallback()
        {
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            panel.transform.SetParent(root.transform, false);
            var group = panel.GetComponent<CanvasGroup>(); group.alpha = .8f; group.interactable = false;
            var router = root.AddComponent<GameScreenRouter>();
            var hidden = 0;
            router.SetVisible(panel, false, .18f, () => hidden++);
            Assert.That(GameScreenRouter.IsRequestedVisible(panel), Is.False);
            Assert.That(panel.activeSelf, Is.True, "The closing panel must remain drawable.");
            yield return new WaitForSecondsRealtime(.06f);
            var alpha = group.alpha;
            Assert.That(alpha, Is.InRange(.01f, .79f));
            router.SetVisible(panel, true, .18f);
            Assert.That(group.alpha, Is.EqualTo(alpha).Within(.001), "Reversal must not reset the animation to an endpoint.");
            yield return new WaitForSecondsRealtime(.23f);
            Assert.That(hidden, Is.Zero); Assert.That(panel.activeSelf, Is.True);
            Assert.That(group.alpha, Is.EqualTo(.8f).Within(.001)); Assert.That(group.interactable, Is.False);
            router.SetVisible(panel, false, .18f, () => hidden++);
            yield return new WaitForSecondsRealtime(.23f);
            Assert.That(hidden, Is.EqualTo(1)); Assert.That(panel.activeSelf, Is.False);
            Assert.That(router.IsAnimating, Is.False);
        }

        [UnityTest] public IEnumerator ReducedMotionStillHasShortPairedFadeAndRootDisableCannotLeaveAHiddenPageActive()
        {
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            panel.transform.SetParent(root.transform, false);
            var router = root.AddComponent<GameScreenRouter>();
            GuiMotionPreferences.SetReducedMotion(true, false);
            router.SetVisible(panel, false, .18f);
            Assert.That(router.IsAnimating, Is.True);
            yield return new WaitForSecondsRealtime(.09f);
            Assert.That(panel.activeSelf, Is.False);
            router.SetVisible(panel, true, .18f);
            yield return new WaitForSecondsRealtime(.09f);
            Assert.That(panel.activeSelf, Is.True); Assert.That(router.IsAnimating, Is.False);
            router.SetVisible(panel, false, .18f);
            root.SetActive(false); root.SetActive(true);
            yield return null;
            Assert.That(panel.activeSelf, Is.False); Assert.That(router.IsAnimating, Is.False);
        }

        [UnityTest] public IEnumerator ActualSettingsCloseBlocksPointerAndCommandsUntilFocusReturns()
        {
            var view = Day1View.Create(root.transform);
            view.CloseMenu(); yield return new WaitForSecondsRealtime(.23f);
            var content = Day1ContentLoader.Load(File.ReadAllText(Path.Combine(Application.dataPath,"NeonTeahouse/Data/day1.json")));
            view.Render(new Day1Snapshot { phase = Day1Phase.Ready }, content);
            var commands = 0; view.CommandRequested += _ => commands++;
            EventSystem.current.SetSelectedGameObject(view.ObserveButton.gameObject);
            view.OpenSettings();
            Assert.That(view.SettingsVisible, Is.True);
            Assert.That(view.ScreenTransitionBlocked, Is.True);
            view.ObserveButton.onClick.Invoke(); Assert.That(commands, Is.Zero);
            yield return new WaitForSecondsRealtime(.23f);
            Assert.That(view.ScreenTransitionBlocked, Is.False);
            view.CloseSettings();
            Assert.That(view.SettingsVisible, Is.False, "Logical close happens immediately; only visuals are delayed.");
            Assert.That(view.ScreenTransitionBlocked, Is.True);
            view.ObserveButton.onClick.Invoke(); Assert.That(commands, Is.Zero);
            var buttonRect = (RectTransform)view.ObserveButton.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, buttonRect.TransformPoint(buttonRect.rect.center));
            var shield = view.transform.Find("TransitionInputShield").GetComponent<Image>();
            var beforeFrame = RaycastDiagnostic(shield, point);
            // CloseSettings was called after this frame's canvas was rendered. Keep the
            // same-frame command guard above; test physical pointer routing after a real
            // canvas frame has registered the newly active shield, as EventSystem does.
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(view.ScreenTransitionBlocked, Is.True, "The exit must still be in progress when the pointer arrives.");
            point = RectTransformUtility.WorldToScreenPoint(null, buttonRect.TransformPoint(buttonRect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point}, hits);
            var diagnostics = "before frame: " + beforeFrame + "; after frame: " + RaycastDiagnostic(shield, point);
            Assert.That(hits.Count, Is.GreaterThan(0), diagnostics);
            Assert.That(hits[0].gameObject.name, Is.EqualTo("TransitionInputShield"), diagnostics);
            view.ObserveButton.onClick.Invoke(); Assert.That(commands, Is.Zero, "The rendering delay cannot open a command gap.");
            yield return new WaitForSecondsRealtime(.23f);
            Assert.That(view.ScreenTransitionBlocked, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(view.ObserveButton.gameObject));
            view.ObserveButton.onClick.Invoke(); Assert.That(commands, Is.EqualTo(1));
        }

        private static string RaycastDiagnostic(Graphic graphic, Vector2 point)
        {
            var group = graphic.GetComponent<CanvasGroup>();
            return "screen=" + Screen.width + "x" + Screen.height + ",point=" + point +
                ",active=" + graphic.gameObject.activeInHierarchy + ",depth=" + graphic.depth +
                ",cull=" + graphic.canvasRenderer.cull + ",target=" + graphic.raycastTarget +
                ",rect=" + graphic.rectTransform.rect + ",canvas=" + graphic.canvas?.pixelRect +
                ",inside=" + RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform, point, null) +
                ",filter=" + graphic.Raycast(point, null) + ",group=" +
                (group == null ? "none" : group.alpha + "/" + group.blocksRaycasts + "/" + group.ignoreParentGroups);
        }

        [UnityTest] public IEnumerator MenuChildrenRemainVisibleDuringFadeAndAreRestoredOnQuickReopen()
        {
            var view = Day1View.Create(root.transform);
            view.ShowMenu(true);
            view.CloseMenu();
            Assert.That(view.MenuVisible, Is.False);
            Assert.That(view.NewGameButton.gameObject.activeInHierarchy, Is.True);
            view.ShowMenu(true);
            yield return new WaitForSecondsRealtime(.23f);
            Assert.That(view.MenuVisible, Is.True);
            Assert.That(view.NewGameButton.gameObject.activeInHierarchy, Is.True);
            Assert.That(view.ScreenTransitionBlocked, Is.False);
            view.CloseMenu(); yield return new WaitForSecondsRealtime(.23f);
            Assert.That(view.NewGameButton.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest] public IEnumerator PanelExitPausesTheSameDialogueGenerationUntilItIsGone()
        {
            var view = Day1View.Create(root.transform);
            view.CloseMenu(); yield return new WaitForSecondsRealtime(.23f);
            var content = Day1ContentLoader.Load(File.ReadAllText(Path.Combine(Application.dataPath,"NeonTeahouse/Data/day1.json")));
            view.Render(new Day1Snapshot { phase = Day1Phase.Intro }, content);
            view.EnableDialogueReveal(true);
            yield return null;
            view.OpenSettings(); yield return new WaitForSecondsRealtime(.23f);
            var before = view.DialogueRevealState;
            view.CloseSettings();
            Assert.That(view.DialoguePaused, Is.True);
            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(view.DialogueRevealState.Generation, Is.EqualTo(before.Generation));
            Assert.That(view.DialogueRevealState.VisibleUtf16Length, Is.EqualTo(before.VisibleUtf16Length));
            Assert.That(view.DialogueRevealState.MouthOpen, Is.False);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(view.DialoguePaused, Is.False);
            Assert.That(view.DialogueRevealState.Generation, Is.EqualTo(before.Generation));
        }

        [UnityTest] public IEnumerator BlackoutCoversNativePortraitButDoesNotFadeDialogueAndAppliesOnlyLatestRequest()
        {
            var maskNode = new GameObject("World mask", typeof(RectTransform), typeof(Image));
            maskNode.transform.SetParent(root.transform, false);
            var portrait = new GameObject("Native uGUI portrait", typeof(RectTransform), typeof(CanvasGroup));
            portrait.transform.SetParent(root.transform, false);
            portrait.GetComponent<CanvasGroup>().alpha = .8f;
            var dialogue = new GameObject("Dialogue", typeof(RectTransform), typeof(CanvasGroup));
            dialogue.transform.SetParent(root.transform, false);
            var mask = root.AddComponent<StageBlackout>(); mask.Configure(maskNode.GetComponent<Image>());
            Assert.That(mask.Opacity, Is.Zero, "Configuration must initialize an idle mask even when Image starts opaque.");
            Assert.That(mask.IsAnimating, Is.False);
            var old = 0; var current = 0; var oldVisual = 0; var currentVisual = 0;
            mask.Request(() => { old++; return true; }); mask.IncludePortrait((RectTransform)portrait.transform);
            Assert.That(mask.DeferPresentation(() => oldVisual++), Is.True);
            mask.Tick(.075f);
            Assert.That(portrait.GetComponent<CanvasGroup>().alpha, Is.EqualTo(.4f).Within(.001));
            Assert.That(dialogue.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1));
            var alpha = mask.Opacity;
            mask.Request(() => { current++; return true; });
            Assert.That(mask.DeferPresentation(() => currentVisual++), Is.True);
            Assert.That(mask.Opacity, Is.EqualTo(alpha));
            mask.Tick(.15f);
            Assert.That(old, Is.Zero); Assert.That(current, Is.EqualTo(1));
            Assert.That(oldVisual, Is.Zero); Assert.That(currentVisual, Is.EqualTo(1));
            Assert.That(mask.Opacity, Is.EqualTo(1)); Assert.That(portrait.GetComponent<CanvasGroup>().alpha, Is.Zero);
            mask.Tick(.1f); mask.Tick(.15f);
            Assert.That(mask.IsAnimating, Is.False); Assert.That(portrait.GetComponent<CanvasGroup>().alpha, Is.EqualTo(.8f));
            Assert.That(dialogue.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1));
            mask.Request(() => { current++; return true; }); mask.enabled = false;
            Assert.That(mask.IsAnimating, Is.False); Assert.That(current, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest] public IEnumerator ActualBootstrapKeepsFormalViewportUntilBlackBeforeCommittingMemoryPresentation()
        {
            var view = Day1View.Create(root.transform);
            view.CloseMenu(); yield return new WaitForSecondsRealtime(.23f);
            var legacyViewport = view.CharacterViewport;
            var memoryActor = new GameObject("Memory actor image", typeof(RectTransform), typeof(Image));
            memoryActor.transform.SetParent(legacyViewport, false);
            ((RectTransform)memoryActor.transform).sizeDelta = new Vector2(100, 100);
            var prefab = Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath);
            Assert.That(prefab, Is.Not.Null);
            var formal = Object.Instantiate(prefab, view.transform, false);
            var serviceActor = new GameObject("Service actor image", typeof(RectTransform), typeof(Image));
            serviceActor.transform.SetParent(formal.characterViewport, false);
            ((RectTransform)serviceActor.transform).sizeDelta = new Vector2(100, 100);

            var content = Day1ContentLoader.Load(File.ReadAllText(Path.Combine(Application.dataPath,"NeonTeahouse/Data/day1.json")));
            FourDayNarrativeContent.Load(File.ReadAllText(Path.Combine(Application.dataPath,"NeonTeahouse/Data/four-day-narrative.json"))).Attach(content, 1);
            content.narrative.Find("day1.opening").nodes = new[] {
                new NarrativeNode { id = "transition.service", kind = "line", text = "茶还热着。", speaker = "长崎素世", speakerId = "suyo", context = "当下 · 茶馆" },
                new NarrativeNode { id = "transition.memory", kind = "line", text = "再试一次吧。", speaker = "千早爱音", speakerId = "anon", context = "过去 · 茶馆灶间" }
            };
            var tea = TeaCatalog.Load(File.ReadAllText(Path.Combine(Application.dataPath,"NeonTeahouse/Data/tea.json")));
            var flow = new Day1Flow(content, tea);
            var host = new GameObject("Inactive presentation bootstrap"); host.transform.SetParent(root.transform, false); host.SetActive(false);
            var bootstrap = host.AddComponent<Day1Bootstrap>(); bootstrap.enabled = false;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(Day1Bootstrap).GetField("flow", flags).SetValue(bootstrap, flow);
            typeof(Day1Bootstrap).GetField("view", flags).SetValue(bootstrap, view);
            typeof(Day1Bootstrap).GetField("content", flags).SetValue(bootstrap, content);
            typeof(Day1Bootstrap).GetField("firstNightContent", flags).SetValue(bootstrap, content);
            typeof(Day1Bootstrap).GetField("catalog", flags).SetValue(bootstrap, tea);
            typeof(Day1Bootstrap).GetField("cinematicsInitialized", flags).SetValue(bootstrap, true);
            var backgroundNode = new GameObject("Owned test background", typeof(SpriteRenderer), typeof(NarrativeBackgroundPresenter));
            backgroundNode.transform.SetParent(root.transform, false);
            var background = backgroundNode.GetComponent<NarrativeBackgroundPresenter>();
            background.Configure(backgroundNode.GetComponent<SpriteRenderer>());
            typeof(Day1Bootstrap).GetField("narrativeBackground", flags).SetValue(bootstrap, background);
            var render = typeof(Day1Bootstrap).GetMethod("Render", flags);
            render.Invoke(bootstrap, null);
            yield return new WaitForSecondsRealtime(.23f);
            Assert.That(view.FormalServiceActive, Is.True);
            Assert.That(serviceActor.activeInHierarchy, Is.True);
            var oldViewport = view.CharacterViewport;
            Assert.That(flow.Dispatch(Day1Command.AdvanceNarrative()).Accepted, Is.True);
            Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo("transition.memory"), "Business state commits before presentation.");
            render.Invoke(bootstrap, null);
            var blackout = view.GetComponent<StageBlackout>();
            Assert.That(blackout, Is.Not.Null);
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("transition.service"));
            blackout.Tick(.075f);
            Assert.That(view.CharacterViewport, Is.SameAs(oldViewport));
            Assert.That(view.FormalServiceActive, Is.True);
            Assert.That(serviceActor.activeInHierarchy, Is.True, "Outgoing actor remains drawable during fade-out.");
            Assert.That(oldViewport.GetComponent<CanvasGroup>().alpha, Is.InRange(.01f, .99f));
            Assert.That(memoryActor.activeInHierarchy, Is.False);
            blackout.Tick(.075f);
            Assert.That(blackout.Opacity, Is.EqualTo(1));
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("transition.memory"));
            Assert.That(view.FormalServiceActive, Is.False);
            Assert.That(view.CharacterViewport, Is.SameAs(legacyViewport));
            Assert.That(memoryActor.activeInHierarchy, Is.True);
            Assert.That(legacyViewport.GetComponent<CanvasGroup>().alpha, Is.Zero, "Incoming actor cannot flash before black clears.");
            blackout.Tick(.1f); blackout.Tick(.15f);
            Assert.That(legacyViewport.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1));
            Assert.That(bootstrap.IsSaveStoreBound, Is.False, "This test never opens player saves.");
            Assert.That(flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo("transition.memory"));
            yield return null;
        }
    }
}
