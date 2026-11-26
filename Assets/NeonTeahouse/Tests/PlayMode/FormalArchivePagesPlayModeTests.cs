#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class FormalArchivePagesPlayModeTests
    {
        private GameObject owner, events;
        private EventSystem previousEvents;
        private GameObject previousSelected;
        private Day1View view;
        private Day1Content content;
        private FormalArchivePage journal, cabinet, recap;

        [UnitySetUp] public IEnumerator SetUp()
        {
            previousEvents = EventSystem.current; previousSelected = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            events = new GameObject("Archive events", typeof(EventSystem)); EventSystem.current = events.GetComponent<EventSystem>();
            owner = new GameObject("Archive canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; owner.GetComponent<Canvas>().sortingOrder = 2100;
            var scaler = owner.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(owner.transform);
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            yield return Settle();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(owner); Object.Destroy(events); yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            { EventSystem.current = previousEvents; previousEvents.SetSelectedGameObject(previousSelected); }
        }

        private void Install(bool importedArt = true)
        {
            journal = InstallPage("FormalJournalPage", view.BackroomPanel);
            cabinet = InstallPage("FormalCabinetPage", view.CabinetPanel);
            recap = InstallPage("FormalRecapPage", view.StoryPanel);
            if (importedArt) view.ConfigurePageArt(AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset"));
            view.RefreshFormalArchivePages();
        }

        private FormalArchivePage InstallPage(string name, GameObject panel)
        {
            var prefab = Resources.Load<FormalArchivePage>("UI/Production/" + name);
            Assert.That(prefab, Is.Not.Null, "Run ProductionArchivePagesBuilder.Build before this suite.");
            return Object.Instantiate(prefab, panel.transform, false);
        }

        [UnityTest] public IEnumerator ResourcesAloneKeepOlderSceneControlsAndLayout()
        {
            Assert.That(Resources.Load<FormalArchivePage>("UI/Production/FormalJournalPage"), Is.Not.Null);
            var parent = view.JournalInput.transform.parent;
            view.ApplyImportedPageArt(); view.ShowMenu(false); yield return Settle();
            Assert.That(view.FormalJournalPage, Is.Null); Assert.That(view.FormalCabinetPage, Is.Null); Assert.That(view.FormalRecapPage, Is.Null);
            Assert.That(view.JournalInput.transform.parent, Is.SameAs(parent));
        }

        [UnityTest] public IEnumerator LongJournalScrollsAndOriginalSaveDoesNotCloseTheNight()
        {
            var input = view.JournalInput; var save = view.SaveJournalButton;
            var store = new DraftStore(); view.BindJournalDraftSession(new JournalDraftSession(store));
            var end = view.EndNightButton; var commands = new List<Day1Command>(); view.CommandRequested += commands.Add;
            Install(); view.CloseMenu();
            var state = new Day1Snapshot { campaignId = "archivejournal", phase = Day1Phase.Backroom,
                settings = new Day1Settings { autosave = false } };
            view.Render(state, content); yield return Settle();
            Click(view.BackroomJournalButton); yield return Settle();
            Assert.That(view.JournalInput, Is.SameAs(input)); Assert.That(view.SaveJournalButton, Is.SameAs(save)); Assert.That(view.EndNightButton, Is.SameAs(end));
            var writing = string.Concat(Enumerable.Repeat("雨声落在窗边。我把今天没有说完的话记下来。\n", 50));
            Assert.That(writing.Length, Is.GreaterThan(1000)); input.text = writing;
            yield return null; Canvas.ForceUpdateCanvases();
            Assert.That(input.text, Is.EqualTo(writing)); Assert.That(journal.scroll.content, Is.SameAs(input.transform));
            Assert.That(journal.scroll.content.rect.height, Is.GreaterThan(journal.scroll.viewport.rect.height * 2));
            journal.scroll.verticalNormalizedPosition = 0; yield return null;
            Assert.That(journal.scroll.content.anchoredPosition.y, Is.GreaterThan(0));
            AssertReachable(save); AssertReachable(end);
            Click(save); yield return Settle();
            Assert.That(store.Writes, Is.EqualTo(1)); Assert.That(store.Text, Is.EqualTo(writing));
            Assert.That(commands, Is.Empty); Assert.That(state.NightClosed, Is.False);
            EventSystem.current.SetSelectedGameObject(end.gameObject); Click(end);
            Assert.That(commands.Count(x => x.Type == Day1CommandType.EndNight), Is.EqualTo(1));
            Assert.That(commands.Last().JournalText, Is.EqualTo(writing));
        }

        [UnityTest] public IEnumerator EditingCaretRemainsVisibleAtBothEndsAndWheelRemainsFree()
        {
            view.BindJournalDraftSession(new JournalDraftSession(new DraftStore())); Install(false); view.CloseMenu();
            view.Render(new Day1Snapshot { campaignId = "archivecaret", phase = Day1Phase.Backroom, settings = new Day1Settings { autosave = false } }, content);
            yield return Settle();
            var input = view.JournalInput;
            input.text = string.Concat(Enumerable.Repeat("窗外灯光倒映在积水里，杯沿还留着一点温度。\n", 50));
            EventSystem.current.SetSelectedGameObject(input.gameObject); input.ActivateInputField(); yield return null;
            input.caretPosition = input.text.Length; yield return null; yield return null;
            Assert.That(input.isFocused, Is.True);
            Assert.That(journal.scroll.content.anchoredPosition.y, Is.GreaterThan(journal.scroll.viewport.rect.height));
            var bottom = journal.scroll.content.anchoredPosition.y;
            journal.scroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, 4) });
            yield return null;
            Assert.That(journal.scroll.content.anchoredPosition.y, Is.LessThan(bottom), "Scrolling must not snap back to an unchanged caret.");
            input.caretPosition = 0; yield return null; yield return null;
            Assert.That(journal.scroll.content.anchoredPosition.y, Is.LessThanOrEqualTo(4));
            AssertReachable(view.SaveJournalButton);
        }

        [UnityTest] public IEnumerator LargeCabinetKeepsEveryRecipeFieldAndTheLastCardIsReachable()
        {
            var original = view.CabinetCardRoot; var back = view.CabinetBackButton; Install(); view.ShowMenu(false); yield return Settle();
            var cards = Enumerable.Range(0, 40).Select(i => new RecipeCardViewData { Title = "茶方 " + i,
                Description = "香气慢慢从杯中升起。" + new string('茶', i % 4 * 30), IngredientText = "白茶、桂花", BrewMeta = "80°C · 60 秒",
                Effects = new[] { "柔和", "旧香" }, IsToday = i == 0, Kind = Day1RecipeCardKind.Ordinary }).ToArray();
            view.OpenCabinet(Day1CabinetEntry.Menu, cards); yield return Settle();
            Assert.That(view.CabinetCardRoot, Is.SameAs(original)); Assert.That(view.CabinetBackButton, Is.SameAs(back));
            var entries = original.GetComponentsInChildren<FormalArchiveEntry>(true);
            Assert.That(entries.Length, Is.EqualTo(cards.Length));
            Assert.That(entries[0].title.text, Does.EndWith(Day1View.CabinetDailySuffix));
            Assert.That(entries[0].brewMeta.text, Is.EqualTo(cards[0].BrewMeta)); Assert.That(entries[0].effects.text, Does.Contain("柔和"));
            foreach (var entry in entries) AssertTextFits(entry);
            cabinet.scroll.verticalNormalizedPosition = 0; yield return null; Canvas.ForceUpdateCanvases();
            Assert.That(Bounds(cabinet.scroll.viewport).Overlaps(Bounds((RectTransform)entries.Last().transform)), Is.True);
            AssertReachable(back); Click(back); yield return Settle();
            Assert.That(view.CabinetVisible, Is.False);
            view.OpenCabinet(Day1CabinetEntry.Menu, cards.Take(2).ToArray()); yield return Settle();
            Assert.That(original.GetComponentsInChildren<FormalArchiveEntry>(true).Length, Is.EqualTo(2), "Reopening must not leave stale cards.");
        }

        [UnityTest] public IEnumerator LongChapterTitleAndBodyLayOutWithoutCollidingOrCoveringBack()
        {
            Install(); view.ShowMenu(false); yield return Settle();
            var title = string.Concat(Enumerable.Repeat("雨停之前仍未说完的旧事", 6));
            var body = string.Concat(Enumerable.Repeat("立希：那只空杯还留在原处。\n爱音：明天，我们再试一次。\n\n", 30));
            view.OpenStoryRecap(new[] { new Day1StoryRow { Day = 1, Title = title, Body = body, Transcript = true, Completed = true } });
            yield return Settle();
            var entry = view.StoryRowRoot.GetComponentInChildren<FormalArchiveEntry>();
            Assert.That(entry.title.text, Is.EqualTo(title)); Assert.That(entry.body.text, Is.EqualTo(body)); AssertTextFits(entry);
            Assert.That(Bounds(entry.body.rectTransform).yMax, Is.LessThanOrEqualTo(Bounds(entry.title.rectTransform).yMin));
            Assert.That(recap.scroll.content.rect.height, Is.GreaterThan(recap.scroll.viewport.rect.height));
            recap.scroll.verticalNormalizedPosition = 0; yield return null; AssertReachable(view.StoryBackButton);
            var slot = recap.Find("back").rect; slot.anchoredPosition += new Vector2(-2, 1); var edited = slot.anchoredPosition;
            for (var i = 0; i < 3; i++) view.ApplyImportedPageArt();
            Assert.That(slot.anchoredPosition, Is.EqualTo(edited)); Assert.That(view.StoryBackButton.GetComponent<Image>().overrideSprite, Is.Null);
        }

        [UnityTest] public IEnumerator RecapOnlyUsesTheAlreadyReadDataAndDoesNotChangeCampaign()
        {
            Install(); view.ShowMenu(false); yield return Settle();
            var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")); story.Attach(content, 1);
            var seen = story.Find("day1.opening").nodes.First(x => x.kind == "line");
            var unseen = story.Find("day3.opening").nodes.First(x => x.kind == "line");
            var state = new Day1Snapshot { campaignId = "archiveread", readNarrativeNodes = new List<string> { seen.id } };
            var before = JsonUtility.ToJson(state); var commands = 0; view.CommandRequested += _ => commands++;
            view.OpenStoryRecap(Day1StoryRecap.Rows(content, state)); yield return Settle();
            var text = string.Join("\n", view.StoryRowRoot.GetComponentsInChildren<FormalArchiveEntry>(true).Select(x => x.body.text));
            Assert.That(text, Does.Contain(seen.text)); Assert.That(text, Does.Not.Contain(unseen.text));
            Click(view.StoryBackButton); yield return Settle();
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before)); Assert.That(commands, Is.Zero);
        }

        private IEnumerator Settle()
        {
            yield return null;
            var deadline = Time.realtimeSinceStartup + 2;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            if (view != null) Assert.That(view.ScreenTransitionBlocked, Is.False);
            yield return null; Canvas.ForceUpdateCanvases();
        }
        private static void AssertTextFits(FormalArchiveEntry entry)
        {
            foreach (var text in entry.GetComponentsInChildren<Text>())
            {
                Assert.That(text.resizeTextForBestFit, Is.False, text.name);
                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 1), text.name);
            }
        }
        private static Rect Bounds(RectTransform rect)
        { var c = new Vector3[4]; rect.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
        private static void AssertReachable(Selectable control)
        {
            Canvas.ForceUpdateCanvases(); var rect = (RectTransform)control.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), control.name);
            Assert.That(hits[0].gameObject == control.gameObject || hits[0].gameObject.transform.IsChildOf(control.transform), Is.True, control.name + " covered by " + hits[0].gameObject.name);
        }
        private static void Click(Button button)
        {
            AssertReachable(button);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        }
        private sealed class DraftStore : IJournalDraftStore
        {
            public int Writes; public string Text;
            public bool TryLoad(JournalDraftKey key, out JournalDraftRecord record, out string error) { record = null; error = null; return false; }
            public void Save(JournalDraftKey key, string text) { Writes++; Text = text; }
        }
    }
}
#endif
