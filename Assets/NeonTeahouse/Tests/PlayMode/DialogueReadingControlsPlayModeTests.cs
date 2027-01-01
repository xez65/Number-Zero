using System.Collections;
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

namespace NeonTeahouse.Tests
{
    public sealed class DialogueReadingControlsPlayModeTests
    {
        private GameObject owner, events;
        private EventSystem previousEvents;
        private GameObject previousSelection;
        private Day1View view;
        private Day1Content content;
        private TeaCatalog tea;
        private Day1Flow flow;
        private int commands;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnitySetUp] public IEnumerator SetUp()
        {
            commands = 0;
            Assert.That(Application.isPlaying, Is.True);
            Assert.That(Resources.Load<DialogueReadingControlsBar>(DialogueReadingControlsBar.ResourcePath), Is.Not.Null,
                "Run DialogueReadingControlsBuilder.Build before this suite.");
            previousEvents = EventSystem.current;
            previousSelection = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            events = new GameObject("Reading controls events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();
            owner = new GameObject("Reading controls canvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            content = Day1ContentLoader.Load(Data("day1.json"));
            FourDayNarrativeContent.Load(Data("four-day-narrative.json")).Attach(content, 1);
            // Short fixture lines make real-clock timing deterministic without editing any source asset.
            var opening = content.narrative.Find("day1.opening");
            opening.nodes = new[] {
                new NarrativeNode{id="reading.fixture.1",kind="line",text="茶好了。",speaker="椎名立希",speakerId="taki",context="当下 · 茶馆"},
                new NarrativeNode{id="reading.fixture.2",kind="line",text="坐下吧。",speaker="长崎素世",speakerId="suyo",context="当下 · 茶馆"},
                new NarrativeNode{id="reading.fixture.3",kind="line",text="慢慢喝。",speaker="椎名立希",speakerId="taki",context="当下 · 茶馆"}
            };
            tea = TeaCatalog.Load(Data("tea.json"));
            flow = new Day1Flow(content, tea);
            view = Day1View.Create(owner.transform); view.CloseMenu();
            typeof(Day1View).GetField("dialogueCharactersPerSecond", Private).SetValue(view, 80f);
            view.CommandRequested += command => {
                commands++;
                var result = flow.Dispatch(command);
                Assert.That(result.Accepted, Is.True, result.Message);
                view.Render(flow.Snapshot, content);
            };
            view.Render(flow.Snapshot, content); view.EnableDialogueReveal(true);
            var settleEnd = Time.realtimeSinceStartup + 2f;
            while (view.ScreenTransitionBlocked && Time.realtimeSinceStartup < settleEnd) yield return null;
            yield return null;
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (owner != null) Object.Destroy(owner);
            if (events != null) Object.Destroy(events);
            yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            {
                EventSystem.current = previousEvents;
                previousEvents.SetSelectedGameObject(previousSelection);
            }
        }

        [UnityTest] public IEnumerator RealClockAutoAdvancesThroughExistingFlowOnlyAfterFullReveal()
        {
            view.ReadingControls.automatic.onClick.Invoke();
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Automatic));
            var started = Time.realtimeSinceStartup;
            while (!view.DialogueRevealState.IsComplete && Time.realtimeSinceStartup - started < 2)
            { Assert.That(commands, Is.Zero); yield return null; }
            Assert.That(view.DialogueRevealState.IsComplete, Is.True);
            Assert.That(view.DialogueRevealState.MouthOpen, Is.False);
            Assert.That(commands, Is.Zero);
            yield return WaitForCommand();
            Assert.That(flow.Snapshot.readNarrativeNodes, Does.Contain("reading.fixture.1"));
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("reading.fixture.2"));
            // Same-frame physical submit would arrive at this same OnAdvanceClicked entry.
            view.AdvanceButton.onClick.Invoke();
            Assert.That(commands, Is.EqualTo(1));
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("reading.fixture.2"));
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
        }

        [UnityTest] public IEnumerator ModalRoundTripStopsModeAndDoesNotAdvanceOnReturn()
        {
            view.ReadingControls.automatic.onClick.Invoke();
            yield return null;
            view.OpenSettings();
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
            yield return new WaitForSecondsRealtime(.2f);
            view.CloseSettings();
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.That(commands, Is.Zero);
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("reading.fixture.1"));
        }

        [UnityTest] public IEnumerator CinematicAndFocusAndDisableStopAutomation()
        {
            view.ReadingControls.automatic.onClick.Invoke();
            view.CinematicInputBlocked = true;
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
            view.CinematicInputBlocked = false;
            yield return null;
            view.ReadingControls.automatic.onClick.Invoke();
            view.SendMessage("OnApplicationFocus", false);
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
            view.SendMessage("OnApplicationFocus", true);
            view.ReadingControls.automatic.onClick.Invoke();
            view.enabled = false;
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
            view.enabled = true;
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.That(commands, Is.Zero);
        }

        [UnityTest] public IEnumerator ManualCompletionStopsAutoWithoutSendingStoryCommand()
        {
            typeof(Day1View).GetField("dialogueCharactersPerSecond", Private).SetValue(view, 1f);
            // Cancel/re-enable creates a real new reveal generation at the slower configured rate.
            view.enabled = false; yield return null; view.enabled = true; view.Render(flow.Snapshot, content);
            yield return null;
            view.ReadingControls.automatic.onClick.Invoke();
            view.AdvanceButton.onClick.Invoke();
            Assert.That(view.DialogueRevealState.IsComplete, Is.True);
            Assert.That(view.DialogueRevealState.MouthOpen, Is.False);
            Assert.That(commands, Is.Zero);
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(commands, Is.Zero);
        }

        [UnityTest] public IEnumerator RevisitedReadLineCanSkipButStopsAtFirstUnreadLine()
        {
            view.ConfigureSkipUnread(false);
            var earlier = flow.Snapshot;
            view.EnableDialogueReveal(false);
            view.AdvanceButton.onClick.Invoke();
            Assert.That(commands, Is.EqualTo(1));
            // Restoring the earlier cursor in the same campaign retains this session's read evidence.
            flow = new Day1Flow(content, tea, earlier);
            view.Render(flow.Snapshot, content); view.EnableDialogueReveal(true);
            yield return null;
            Assert.That(view.ReadingControls.readSkip.IsInteractable(), Is.True);
            commands = 0;
            view.ReadingControls.readSkip.onClick.Invoke();
            yield return WaitForCommand();
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("reading.fixture.2"));
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
            Assert.That(view.ReadingControls.readSkip.IsInteractable(), Is.False);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(commands, Is.EqualTo(1));
            flow = new Day1Flow(content, tea);
            view.Render(flow.Snapshot, content);
            Assert.That(view.ReadingControls.readSkip.IsInteractable(), Is.False, "A new game cannot inherit another campaign's reading record.");
        }

        [UnityTest] public IEnumerator FirstRunSkipUnreadAndAutoCountdownBarWorkByDefault()
        {
            Assert.That(view.AllowSkipUnread, Is.True);
            Assert.That(view.ReadingControls.readSkip.IsInteractable(), Is.True);
            view.ReadingControls.automatic.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.65f);
            Assert.That(view.ReadingControls.AutoProgress01, Is.GreaterThan(0.05f));
            view.ReadingControls.automatic.onClick.Invoke();
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
            commands = 0;
            view.ReadingControls.readSkip.onClick.Invoke();
            yield return WaitForCommand();
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("reading.fixture.2"));
        }

        [UnityTest] public IEnumerator FormalControlsKeepTheirAuthoredBandAndDoNotCoverTheTextOrAdvanceButton()
        {
            var prefab = Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath);
            Assert.That(prefab, Is.Not.Null);
            var page = Object.Instantiate(prefab, view.transform, false);
            view.Render(flow.Snapshot, content);
            yield return null;
            var bar = view.ReadingControls;
            Assert.That(bar.transform.IsChildOf(page.dialoguePanel.transform), Is.True);
            Assert.That(bar.GetComponentsInChildren<UnityEngine.UI.Button>().Length, Is.EqualTo(2));
            Canvas.ForceUpdateCanvases();
            Assert.That(WorldRect(bar.automatic.transform).Overlaps(WorldRect(page.body.transform)), Is.False);
            Assert.That(WorldRect(bar.readSkip.transform).Overlaps(WorldRect(page.advance.transform)), Is.False);
            var before = ((RectTransform)bar.transform).anchoredPosition;
            ((RectTransform)bar.transform).anchoredPosition = before + new Vector2(1, 0);
            view.Render(flow.Snapshot, content);
            yield return null;
            Assert.That(((RectTransform)bar.transform).anchoredPosition, Is.EqualTo(before + new Vector2(1, 0)), "Render must preserve editable instance positioning.");
        }

        [UnityTest] public IEnumerator VoicePlaybackFinishesBeforeAutomaticReadingCanAdvance()
        {
            var playing = true;
            view.ConfigureReadingMedia(null, () => playing);
            view.ReadingControls.automatic.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(commands, Is.Zero);
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Automatic));
            playing = false;
            yield return WaitForCommand();
        }

        [UnityTest] public IEnumerator FirstRenderOnObservationHidesAuthoredReadingButtons()
        {
            var page = Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            var node = content.narrative.Find("day1.observation").nodes[0];
            var state = flow.Snapshot;
            state.narrativeCursor = new NarrativeCursor { sequenceId = "day1.observation", nodeId = node.id };
            view.Render(state, content);
            yield return null;
            var bar = page.dialoguePanel.GetComponentInChildren<DialogueReadingControlsBar>(true);
            Assert.That(bar, Is.Not.Null);
            Assert.That(bar.gameObject.activeInHierarchy, Is.False);
            bar.automatic.onClick.Invoke(); bar.readSkip.onClick.Invoke();
            Assert.That(commands, Is.Zero);
            Assert.That(view.ReadingMode, Is.EqualTo(DialogueReadingMode.Manual));
        }

        [UnityTest] public IEnumerator LongFormalParagraphReachesScrollBottomBeforeAutomaticAdvance()
        {
            var prefab = Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath);
            Assert.That(prefab, Is.Not.Null);
            var page = Object.Instantiate(prefab, view.transform, false);
            content.narrative.Find("day1.opening").nodes[0].text =
                "她将茶盏推到灯下，等我看清杯沿的旧痕，又把掌心慢慢收了回去。\n" +
                "杯里的茶还热着，窗外传来几滴雨水从檐角落下的声音。\n" +
                "她说，剩下的事情可以等这盏茶喝完，再从头慢慢说起。";
            page.dialogueScroll.scroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 20);
            view.EnableDialogueReveal(false); view.Render(flow.Snapshot, content);
            var transitionEnd = Time.realtimeSinceStartup + 2f;
            while (view.ScreenTransitionBlocked && Time.realtimeSinceStartup < transitionEnd) yield return null;
            yield return null; Canvas.ForceUpdateCanvases();
            Assert.That(page.dialogueScroll.scroll.content.rect.height, Is.GreaterThan(21));
            Assert.That(page.dialogueScroll.scroll.verticalNormalizedPosition, Is.GreaterThan(.9f));
            var sawBottom = false;
            view.CommandRequested += _ => Assert.That(sawBottom, Is.True, "The last page must receive a reading delay before advancement.");
            view.ReadingControls.automatic.onClick.Invoke();
            var deadline = Time.realtimeSinceStartup + 18;
            while (commands == 0 && Time.realtimeSinceStartup < deadline)
            {
                if (page.dialogueScroll.scroll.verticalNormalizedPosition <= .005f) sawBottom = true;
                yield return null;
            }
            Assert.That(sawBottom, Is.True);
            Assert.That(commands, Is.EqualTo(1));
        }

        private IEnumerator WaitForCommand()
        {
            var deadline = Time.realtimeSinceStartup + 5;
            while (commands == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(commands, Is.EqualTo(1), "Expected exactly one accepted narrative command before the timeout.");
        }
        private static Rect WorldRect(Transform transform)
        {
            var corners = new Vector3[4]; ((RectTransform)transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
        }
        private static string Data(string name) => File.ReadAllText(Path.Combine(Application.dataPath,"NeonTeahouse/Data",name));
    }
}
