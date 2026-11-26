#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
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
    public sealed class FormalBackroomPagesPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelection;
        private Day1View view;
        private Day1Content content;
        private Day1Snapshot state;
        private StreetForumContent forum;
        private readonly List<Day1Command> commands = new List<Day1Command>();

        [UnitySetUp] public IEnumerator SetUp()
        {
            previousEvents = EventSystem.current;
            previousSelection = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            events = new GameObject("Formal backroom events", typeof(EventSystem)); EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Formal backroom canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvas.transform);
            foreach (var name in new[] { "FormalBackroomPage", "FormalPhonePage", "FormalNightTeahousePage" })
            {
                var prefab = Resources.Load<FormalBackroomPage>("UI/Production/" + name);
                Assert.That(prefab, Is.Not.Null, "Run ProductionBackroomPagesBuilder.Build before this suite.");
                Object.Instantiate(prefab, view.transform, false);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset");
            Assert.That(catalog, Is.Not.Null); forum = StreetForumContent.Parse(catalog.streetForum.text);
            view.ConfigurePageArt(catalog);
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            state = new Day1Snapshot { day = 1, phase = Day1Phase.Backroom, observed = true, conversationResolved = true,
                brewed = true, grade = "A", selectedBaseId = "white", selectedAddonId = "osmanthus", temperature = 80, steepSeconds = 45 };
            view.CloseMenu();
            view.Render(state, content); view.CommandRequested += commands.Add; commands.Clear();
            yield return Settle();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(canvas); Object.Destroy(events); yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            { EventSystem.current = previousEvents; previousEvents.SetSelectedGameObject(previousSelection); }
        }

        [UnityTest] public IEnumerator RetainedRootsAndButtonsSurviveRefreshAndManualSlotEdits()
        {
            var hub = view.BackroomHubPanel; var journal = view.BackroomJournalButton; var next = view.BackroomNextButton;
            var phoneRoot = hub.transform.Find("PhoneTransitionRoot");
            Assert.That(phoneRoot, Is.Not.Null);
            Assert.That(view.FormalPhonePage.transform.parent, Is.SameAs(phoneRoot));
            Assert.That(view.FormalRoomPage.transform.parent, Is.SameAs(hub.transform));
            Assert.That(hub.GetComponent<BackroomScenePresenter>(), Is.Null, "Installed formal rooms do not construct the obsolete procedural city.");
            var slot = view.FormalRoomPage.Find("journal").rect;
            var edited = slot.anchoredPosition + new Vector2(2, 0); slot.anchoredPosition = edited;
            for (var i = 0; i < 3; i++) { view.Render(state, content); view.ApplyImportedPageArt(); yield return Settle(); }
            Assert.That(slot.anchoredPosition, Is.EqualTo(edited));
            Assert.That(view.BackroomHubPanel, Is.SameAs(hub)); Assert.That(view.BackroomJournalButton, Is.SameAs(journal));
            Assert.That(view.BackroomNextButton, Is.SameAs(next));
            var saved = 0; var restarted = 0;
            view.ManualSaveRequested += () => saved++; view.ResetRequested += () => restarted++;
            Click(Button("BackroomSave")); Click(Button("BackroomRestart"));
            Assert.That(saved, Is.EqualTo(1)); Assert.That(restarted, Is.EqualTo(1));
            foreach (var button in view.FormalRoomPage.GetComponentsInChildren<Button>(true))
            {
                var label = button.GetComponentInChildren<Text>(true);
                Assert.That(label.fontSize, Is.EqualTo(12));
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1), button.name);
            }
            Assert.That(hub.transform.Find("background").GetComponentsInChildren<Graphic>(true).All(x => !x.enabled), Is.True);
            Click(Button("back")); yield return Settle();
            Assert.That(view.FormalNightPage.gameObject.activeInHierarchy, Is.True);
            Click(Button("NightTeahouseReturn")); yield return Settle();
            Assert.That(view.BackroomHubVisible, Is.True); Assert.That(commands, Is.Empty);
            foreach (var label in view.FormalRoomPage.GetComponentsInChildren<Text>(true))
                Assert.That(label.font, Is.SameAs(view.FormalRoomPage.theme.font));
        }

        [UnityTest] public IEnumerator ForumUsesDayLimitedRecordsAndFitsLongTextInsideScrollableViewport()
        {
            Click(Button("phoneEntry")); yield return Settle();
            Click(Button("phoneForum")); yield return Settle();
            var records = view.FormalPhonePage.GetComponentsInChildren<Button>(true).Where(x => x.name.StartsWith("PhoneRecord:")).ToArray();
            var visible = forum.VisibleThreads(1);
            Assert.That(records.Length, Is.EqualTo(visible.Length));
            var source = forum.threads.First(x => x.day == 1 && x.replies.Any(reply => reply.day > 1));
            var button = records.Single(x => x.GetComponentsInChildren<Text>(true).Any(label => label.text.Contains(source.title)));
            Click(button); yield return Settle();
            var allText = string.Join("\n", view.FormalPhonePage.GetComponentsInChildren<Text>().Select(x => x.text));
            Assert.That(allText, Does.Contain(source.body));
            foreach (var future in source.replies.Where(x => x.day > 1)) Assert.That(allText, Does.Not.Contain(future.body));
            var scroll = view.FormalPhonePage.GetComponentsInChildren<ScrollRect>().Single();
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
            foreach (var text in scroll.content.GetComponentsInChildren<Text>())
            {
                Assert.That(text.fontSize, Is.InRange(12, 16));
                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 1), text.name);
                Assert.That(text.rectTransform.rect.width, Is.LessThan(scroll.viewport.rect.width));
            }
            scroll.verticalNormalizedPosition = 0; yield return null;
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0).Within(.01f));
        }

        [UnityTest] public IEnumerator ReplyDraftIsRetainedAndOriginalSendEmitsOnce()
        {
            yield return OpenFirstForumThread();
            var sent = 0; string sentText = null; view.ForumReplyRequested += (_, body) => { sent++; sentText = body; };
            Click(Button("ForumCompose")); yield return Settle();
            var input = view.GetComponentsInChildren<InputField>(true).Single(x => x.name == "ForumReplyInput");
            Assert.That(input.lineType, Is.EqualTo(InputField.LineType.MultiLineNewline));
            Assert.That(input.textComponent.fontSize, Is.EqualTo(12));
            Assert.That(input.GetComponent<RectMask2D>(), Is.Not.Null);
            input.text = new string('字', 500);
            Assert.That(input.text.Length, Is.EqualTo(300), "The original character limit remains authoritative.");
            input.text = "今晚经过坊门。\n等了很久，终于能回去了。";
            var before = input.text;
            Click(Button("ForumReplyCancel")); yield return Settle();
            Assert.That(input.gameObject.activeInHierarchy, Is.False, "The retained editor root must still own all fields.");
            Click(Button("ForumCompose")); yield return Settle();
            Assert.That(input.text, Is.EqualTo(before));
            for (var i = 0; i < 3; i++) view.RefreshFormalBackroomPages();
            Click(Button("ForumReplySend")); Assert.That(sent, Is.EqualTo(1)); Assert.That(sentText, Is.EqualTo(before));
            view.CompleteForumReply(false, "暂时没能保存，文字还在。" );
            Assert.That(input.text, Is.EqualTo(before));
            Assert.That(view.FormalPhonePage.GetComponentsInChildren<Text>(true).Any(x => x.text == "暂时没能保存，文字还在。"), Is.True);
        }

        [UnityTest] public IEnumerator EditingReplyCannotConcludeNightAndSettingsBlocksBackgroundSend()
        {
            yield return OpenFirstForumThread(); Click(Button("ForumCompose")); yield return Settle();
            var input = view.GetComponentsInChildren<InputField>(true).Single(x => x.name == "ForumReplyInput");
            input.text = "先写完这句。"; EventSystem.current.SetSelectedGameObject(input.gameObject);
            view.BackroomNextButton.onClick.Invoke();
            Assert.That(commands.Any(x => x.Type == Day1CommandType.EndNight || x.Type == Day1CommandType.CommitDayAndAdvance), Is.False);
            var sent = 0; view.ForumReplyRequested += (_, __) => sent++;
            view.OpenSettings(); yield return Settle(); Button("ForumReplySend").onClick.Invoke();
            Assert.That(sent, Is.Zero);
            view.CloseSettings(); yield return Settle();
            EventSystem.current.SetSelectedGameObject(view.BackroomNextButton.gameObject);
            Click(view.BackroomNextButton);
            Assert.That(commands.Count(x => x.Type == Day1CommandType.EndNight), Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator ClosingPhoneKeepsLegacyGlobalToolbarHiddenAndLeavingRestoresIt()
        {
            Click(Button("phoneEntry")); yield return Settle();
            Click(Button("phoneClose")); yield return Settle();
            foreach (var control in new[] { view.TopMenuButton, view.TopSaveButton, view.TopResetButton, view.SettingsButton })
                Assert.That(control.gameObject.activeInHierarchy, Is.False, control.name);
            Assert.That(view.SaveStateText.gameObject.activeInHierarchy, Is.False);
            Assert.That(Button("BackroomSave").gameObject.activeInHierarchy, Is.True);
            state.phase = Day1Phase.Ready; view.Render(state, content); yield return Settle();
            foreach (var control in new[] { view.TopMenuButton, view.TopSaveButton, view.TopResetButton, view.SettingsButton })
                Assert.That(control.gameObject.activeInHierarchy, Is.True, control.name);
        }

        [UnityTest] public IEnumerator PhoneViewportAndHandleFitListThreadEditorAndReturn()
        {
            Click(Button("phoneEntry")); yield return Settle();
            Click(Button("phoneForum")); yield return Settle(); AssertPhoneGeometry(220);
            Click(Button("PhoneRecord:0")); yield return Settle(); AssertPhoneGeometry(188);
            var scroll = view.FormalPhonePage.GetComponentsInChildren<ScrollRect>().Single();
            scroll.verticalNormalizedPosition = .75f; yield return null;
            var before = scroll.verticalNormalizedPosition;
            Click(Button("ForumCompose")); yield return Settle(); AssertPhoneGeometry(72);
            var input = view.GetComponentsInChildren<InputField>(true).Single(x => x.name == "ForumReplyInput");
            Assert.That(input.textComponent.fontSize, Is.EqualTo(12));
            Assert.That(((RectTransform)input.transform).rect.height, Is.EqualTo(48).Within(.01f));
            Click(Button("ForumReplyCancel")); yield return Settle(); AssertPhoneGeometry(188);
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(before).Within(.02f), "Closing the editor restores the previous reading position.");
        }

        private void AssertPhoneGeometry(float expectedHeight)
        {
            Canvas.ForceUpdateCanvases();
            var page = view.FormalPhonePage;
            var scroll = page.GetComponentsInChildren<ScrollRect>().Single();
            var viewport = WorldBounds(scroll.viewport);
            var track = WorldBounds((RectTransform)page.phoneScrollbar.transform);
            var handle = WorldBounds(page.phoneScrollbar.handleRect);
            var navigation = WorldBounds(page.Find("phoneBack").rect);
            Assert.That(scroll.viewport.rect.height, Is.EqualTo(expectedHeight).Within(.01f));
            Assert.That(scroll.viewport.localScale, Is.EqualTo(Vector3.one));
            Assert.That(page.phoneScrollbar.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(track.yMin, Is.EqualTo(viewport.yMin).Within(.1f));
            Assert.That(track.yMax, Is.EqualTo(viewport.yMax).Within(.1f));
            Assert.That(handle.yMin, Is.GreaterThanOrEqualTo(track.yMin - .1f));
            Assert.That(handle.yMax, Is.LessThanOrEqualTo(track.yMax + .1f));
            Assert.That(handle.xMin, Is.GreaterThanOrEqualTo(track.xMin - .1f));
            Assert.That(handle.xMax, Is.LessThanOrEqualTo(track.xMax + .1f));
            Assert.That(viewport.yMin, Is.GreaterThan(navigation.yMax));
            if (expectedHeight < 220)
            {
                var occupied = WorldBounds(page.Find(expectedHeight == 72 ? "composer" : "replyBar").rect);
                Assert.That(viewport.yMin, Is.GreaterThan(occupied.yMax), "Reader may not overlap editor/reply actions.");
            }
            Assert.That(scroll.viewport.rect.height, Is.GreaterThanOrEqualTo(72));
        }

        private static Rect WorldBounds(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners.Min(x => x.x), corners.Min(x => x.y), corners.Max(x => x.x), corners.Max(x => x.y));
        }

        [UnityTest] public IEnumerator LeavingAnEditedThreadRestoresTheListPositionInsteadOfTheOldThreadPosition()
        {
            Click(Button("phoneEntry")); yield return Settle();
            Click(Button("phoneForum")); yield return Settle();
            var scroll = view.FormalPhonePage.GetComponentsInChildren<ScrollRect>().Single();
            scroll.verticalNormalizedPosition = .35f; yield return null;
            var listPosition = scroll.verticalNormalizedPosition;
            Click(Button("PhoneRecord:0")); yield return Settle();
            scroll.verticalNormalizedPosition = .9f; yield return null;
            Click(Button("ForumCompose")); yield return Settle();
            Click(Button("phoneBack")); yield return Settle();
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(listPosition).Within(.02f));
            Assert.That(view.GetComponentsInChildren<InputField>(true).Single(x => x.name == "ForumReplyInput").gameObject.activeInHierarchy, Is.False);
            Click(Button("PhoneRecord:1")); yield return Settle();
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(1).Within(.02f), "A different thread starts at its own top.");
        }

        private IEnumerator OpenFirstForumThread()
        {
            Click(Button("phoneEntry")); yield return Settle(); Click(Button("phoneForum")); yield return Settle();
            Click(Button("PhoneRecord:0")); yield return Settle();
        }
        private Button Button(string name) => view.GetComponentsInChildren<Button>(true).Single(x => x.name == name);
        private static void Click(Button button)
        {
            Assert.That(button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, button.name);
            button.onClick.Invoke();
        }
        private IEnumerator Settle()
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
            if (view != null) Assert.That(view.ScreenTransitionBlocked, Is.False);
        }
    }
}
#endif
