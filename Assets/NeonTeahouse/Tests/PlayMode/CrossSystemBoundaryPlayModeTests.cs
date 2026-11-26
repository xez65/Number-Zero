using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CrossSystemBoundaryPlayModeTests
    {
        private GameObject owner, events;
        private EventSystem previousEvents;
        private Day1View view;
        private Day1Content content;
        private CinematicCatalog media;
        private bool reducedBefore;
        [UnitySetUp] public IEnumerator SetUp()
        {
            previousEvents = EventSystem.current; reducedBefore = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
            events = new GameObject("Cross system events", typeof(EventSystem)); EventSystem.current = events.GetComponent<EventSystem>();
            owner = new GameObject("Cross system canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; owner.GetComponent<Canvas>().sortingOrder = 2200;
            var scale = owner.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1920, 1080); scale.matchWidthOrHeight = .5f;
            view = Day1View.Create(owner.transform);
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            yield return Settle();
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(owner); Object.Destroy(events); if (media != null) Object.Destroy(media);
            GuiMotionPreferences.SetReducedMotion(reducedBefore, false); yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled) EventSystem.current = previousEvents;
        }

        [UnityTest] public IEnumerator ConfirmingLegacyTeaCommitsOnceWhileItsExitStillBlocksOtherInput()
        {
            view.CloseMenu(); view.Render(new Day1Snapshot { phase = Day1Phase.Brewing }, content); yield return Settle();
            var commands = new List<Day1Command>(); view.CommandRequested += commands.Add;
            var brew = view.TeaPanel.transform.Find("BrewConfirm").GetComponent<Button>();
            // The simultaneous tea workspace intentionally makes this legacy surface transparent
            // and non-interactive. Prepare its retained compatibility modal without pretending
            // the old entry is a reachable player control. The user's first click is Confirm.
            var legacyGroup = view.TeaPanel.GetComponent<CanvasGroup>();
            Assert.That(legacyGroup.blocksRaycasts, Is.False);
            typeof(Day1View).GetMethod("OpenBrewReview",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(view, null);
            yield return Settle();
            var confirm = view.transform.Find("BrewReviewPanel/ConfirmButton").GetComponent<Button>();
            Click(confirm);
            Assert.That(view.ScreenTransitionBlocked, Is.True);
            Assert.That(commands.Count, Is.EqualTo(1)); Assert.That(commands[0].Type, Is.EqualTo(Day1CommandType.Brew));
            Assert.That(commands[0].TeaSelection.Value.Temperature, Is.EqualTo(view.SelectedTemperature));
            confirm.onClick.Invoke(); brew.onClick.Invoke(); view.ObserveButton.onClick.Invoke();
            Assert.That(commands.Count, Is.EqualTo(1), "A captured confirmation is accepted once; subsequent input remains blocked.");
            yield return Settle(); AssertReachable(view.TopMenuButton);
        }

        [UnityTest] public IEnumerator ResetClearsActualAndRequestedModalStateAndRestoresPointerInput()
        {
            view.ShowMenu(true); view.OpenSettings(); yield return Settle();
            Assert.That(view.MenuVisible, Is.True); Assert.That(view.SettingsVisible, Is.True);
            view.ResetSessionDrafts();
            Assert.That(view.MenuVisible, Is.False); Assert.That(view.SettingsVisible, Is.False);
            Assert.That(view.MenuPanel.activeSelf, Is.False); Assert.That(view.SettingsPanel.activeSelf, Is.False);
            Assert.That(view.ScreenTransitionBlocked, Is.False); Assert.That(view.CinematicSuppressed, Is.False);
            view.Render(new Day1Snapshot { phase = Day1Phase.Ready }, content); yield return Settle();
            var commands = 0; view.CommandRequested += _ => commands++;
            Click(view.ObserveButton); Assert.That(commands, Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator FirstBoundaryStartsAfterMenuExitWithoutAnotherPlayerCommand()
        {
            var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")); story.Attach(content, 1);
            var node = story.Find("day1.opening").nodes.First(x => x.kind == "line");
            var state = State(node.id); var player = CreatePlayer(new[] { Cue("first-boundary", node.id) });
            var starts = 0; var refreshes = 0; player.Started += (_, __) => starts++;
            player.RefreshRequested += () => { refreshes++; player.Sync(content, state); };
            view.Render(state, content); view.ShowMenu(true); player.Sync(content, state); yield return Settle();
            Assert.That(starts, Is.Zero);
            view.CloseMenu(); player.Sync(content, state);
            Assert.That(view.ScreenTransitionBlocked, Is.True); Assert.That(starts, Is.Zero);
            yield return Settle(); yield return null;
            Assert.That(refreshes, Is.EqualTo(1)); Assert.That(starts, Is.EqualTo(1));
            Assert.That(player.CurrentCueId, Is.EqualTo("first-boundary")); Assert.That(player.IsBlocking, Is.True);
            view.OpenSettings(); player.Sync(content, state); yield return Settle();
            view.CloseSettings(); player.Sync(content, state); yield return Settle(); yield return null;
            Assert.That(starts, Is.EqualTo(1), "Resuming an existing cue must not restart it.");
            AssertReachable(view.GetComponentsInChildren<Button>(true).Single(x => x.name == "CinematicContinue"));
        }

        [UnityTest] public IEnumerator DeferredMediaRefreshReadsTheOwnersLatestState()
        {
            var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")); story.Attach(content, 1);
            var nodes = story.Find("day1.opening").nodes.Where(x => x.kind == "line").Take(2).ToArray();
            var state = State(nodes[0].id);
            var player = CreatePlayer(new[] { Cue("superseded", nodes[0].id), Cue("latest", nodes[1].id) });
            var started = new List<string>(); player.Started += (id, _) => started.Add(id);
            player.RefreshRequested += () => player.Sync(content, state);
            view.ShowMenu(true); player.Sync(content, state); yield return Settle();
            state = State(nodes[1].id); // A newer owner projection replaces, rather than queues, the deferred one.
            view.CloseMenu(); yield return Settle(); yield return null;
            Assert.That(started, Is.EqualTo(new[] { "latest" }));
        }

        [UnityTest] public IEnumerator FormalPixelBorderReceivesRealRectClippingAndCullsOutsideTheViewport()
        {
            var viewport = new GameObject("Border viewport", typeof(RectTransform), typeof(RectMask2D)); viewport.transform.SetParent(owner.transform, false);
            var viewportRect = (RectTransform)viewport.transform; viewportRect.sizeDelta = new Vector2(200, 100);
            var item = new GameObject("Long bordered entry", typeof(RectTransform), typeof(FormalPixelBorder)); item.transform.SetParent(viewport.transform, false);
            var rect = (RectTransform)item.transform; rect.sizeDelta = new Vector2(180, 500);
            var border = item.GetComponent<FormalPixelBorder>(); border.color = Color.white;
            yield return null; Canvas.ForceUpdateCanvases(); viewport.GetComponent<RectMask2D>().PerformClipping();
            Assert.That(border.canvasRenderer.hasRectClipping, Is.True, "The border must be registered with RectMask2D, not merely share its hierarchy.");
            Assert.That(border.canvasRenderer.cull, Is.False);
            rect.anchoredPosition = new Vector2(0, 5000);
            yield return null; Canvas.ForceUpdateCanvases(); viewport.GetComponent<RectMask2D>().PerformClipping();
            Assert.That(border.canvasRenderer.cull, Is.True);
        }

        [Test] public void FormalRecipeEffectsRemoveOnlyKnownAttributeAmountsAndPreserveOperationData()
        {
            var values = new[] { "专注 +70", "冷静 +20", "记忆 +60", "温暖 -5", "能量 +20", "雨后竹叶的气味", "陈放 3 年", "水温 80°C" };
            var original = (string[])values.Clone();
            Assert.That(FormalRecipeEffects.Describe(values), Is.EqualTo("专注 · 冷静 · 旧香 · 温暖 · 醇厚 · 雨后竹叶的气味 · 陈放 3 年 · 水温 80°C"));
            Assert.That(values, Is.EqualTo(original));
            var prefab = Resources.Load<FormalArchiveEntry>("UI/Production/FormalRecipeEntry"); Assert.That(prefab, Is.Not.Null);
            var entry = Object.Instantiate(prefab, owner.transform, false);
            var card = new RecipeCardViewData { Title = "一盏茶", BrewMeta = "80°C · 60 秒", Effects = values };
            entry.Present(card, null);
            Assert.That(entry.brewMeta.text, Is.EqualTo("80°C · 60 秒")); Assert.That(card.Effects, Is.EqualTo(original));
        }

        [UnityTest] public IEnumerator FormalJournalHidesOnlyTheOldToolbarAndRestoresItsOriginalActiveStates()
        {
            var controls = Toolbar(); controls[2].SetActive(false);
            var expected = controls.Select(x => x.activeSelf).ToArray();
            var prefab = Resources.Load<FormalArchivePage>("UI/Production/FormalJournalPage"); Assert.That(prefab, Is.Not.Null);
            Object.Instantiate(prefab, view.BackroomPanel.transform, false); view.RefreshFormalArchivePages();
            view.CloseMenu(); view.Render(new Day1Snapshot { phase = Day1Phase.Backroom }, content); yield return Settle();
            Assert.That(view.BackroomPanel.activeInHierarchy, Is.True);
            Assert.That(controls.All(x => !x.activeSelf), Is.True);
            AssertReachable(view.SaveJournalButton);
            view.Render(new Day1Snapshot { phase = Day1Phase.Ready }, content);
            yield return null; Assert.That(controls.All(x => !x.activeSelf), Is.True, "Toolbar must remain hidden through the journal exit.");
            yield return Settle(); view.RefreshFormalArchivePages();
            Assert.That(controls.Select(x => x.activeSelf).ToArray(), Is.EqualTo(expected)); AssertReachable(view.TopMenuButton);
        }

        [UnityTest] public IEnumerator AnUninstalledJournalDoesNotHideTheOldToolbar()
        {
            var controls = Toolbar(); var expected = controls.Select(x => x.activeSelf).ToArray();
            view.CloseMenu(); view.Render(new Day1Snapshot { phase = Day1Phase.Backroom }, content); yield return Settle();
            Assert.That(view.FormalJournalPage, Is.Null);
            Assert.That(controls.Select(x => x.activeSelf).ToArray(), Is.EqualTo(expected));
        }

        private GameObject[] Toolbar() => new[] { view.TopMenuButton.gameObject, view.TopSaveButton.gameObject,
            view.TopResetButton.gameObject, view.transform.Find("SettingsButton").gameObject, view.SaveStateText.gameObject };
        private static Day1Snapshot State(string node) => new Day1Snapshot { campaignId = "crosssystem", phase = Day1Phase.Narrative,
            narrativeCursor = new NarrativeCursor { sequenceId = "day1.opening", nodeId = node } };
        private static CinematicCue Cue(string id, string node) => new CinematicCue { id = id, title = "序章",
            sequenceId = "day1.opening", startNodeId = node, endNodeId = node, boundaryMode = "transition", fallbackCaptions = new[] { "雨还在下。" } };
        private CinematicPlayer CreatePlayer(CinematicCue[] cues)
        {
            media = ScriptableObject.CreateInstance<CinematicCatalog>(); media.cues = cues;
            var node = new GameObject("Cross system player"); node.transform.SetParent(owner.transform, false);
            var player = node.AddComponent<CinematicPlayer>(); player.Configure(view, media); return player;
        }
        private IEnumerator Settle()
        {
            yield return null; var deadline = Time.realtimeSinceStartup + 2;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            if (view != null) Assert.That(view.ScreenTransitionBlocked, Is.False);
            yield return null; Canvas.ForceUpdateCanvases();
        }
        private static void AssertReachable(Selectable control)
        {
            Canvas.ForceUpdateCanvases(); var rect = (RectTransform)control.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var data = new PointerEventData(EventSystem.current) { position = point }; var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), control.name);
            Assert.That(hits[0].gameObject == control.gameObject || hits[0].gameObject.transform.IsChildOf(control.transform), Is.True, control.name + " covered by " + hits[0].gameObject.name);
        }
        private static void Click(Button button)
        {
            AssertReachable(button);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        }
    }
}
