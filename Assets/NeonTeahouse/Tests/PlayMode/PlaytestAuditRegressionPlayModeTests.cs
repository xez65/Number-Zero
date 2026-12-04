#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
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
    public sealed class PlaytestAuditRegressionPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelected;
        private Day1View view;
        private Day1Content content;
        private FourDayNarrativeContent fourDayStory;

        private sealed class MemoryDraftStore : IJournalDraftStore
        {
            public bool TryLoad(JournalDraftKey key, out JournalDraftRecord record, out string error)
            {
                record = null;
                error = null;
                return false;
            }
            public void Save(JournalDraftKey key, string text) { }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousEvents = EventSystem.current;
            previousSelected = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            events = new GameObject("Playtest audit events", typeof(EventSystem), typeof(StandaloneInputModule));
            EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Playtest audit canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 2300;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            view = Day1View.Create(canvas.transform);
            var catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            view.ConfigurePageArt(catalog);
            content = Day1ContentLoader.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/day1.json")));
            fourDayStory = FourDayNarrativeContent.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/four-day-narrative.json")));
            fourDayStory.Attach(content, 1);
            view.ConfigureTeaGuidance(TeaCatalog.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/tea.json"))));
            view.BindJournalDraftSession(new JournalDraftSession(new MemoryDraftStore()));
            yield return Settle();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (canvas != null) Object.Destroy(canvas);
            if (events != null) Object.Destroy(events);
            yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            {
                EventSystem.current = previousEvents;
                previousEvents.SetSelectedGameObject(previousSelected);
            }
        }

        [UnityTest]
        public IEnumerator BackroomToDayCompleteTransition_PreservesFormalNarrativeScaleAndBodyText()
        {
            Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalNarrativePage>(FormalNarrativePage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalArchivePage>("UI/Production/FormalJournalPage"), view.BackroomPanel.transform, false);
            view.CloseMenu();

            var backroom = new Day1Snapshot { campaignId = "playtest-audit", day = 1, phase = Day1Phase.Backroom, observed = true, conversationResolved = true, brewed = true };
            view.Render(backroom, content);
            yield return Settle();

            var afterJournal = fourDayStory.Find("day1.after-journal");
            Assert.That(afterJournal, Is.Not.Null);
            var firstNode = afterJournal.nodes.First(n => n.kind == "line");
            var nightEnd = new Day1Snapshot
            {
                campaignId = "playtest-audit",
                day = 1,
                phase = Day1Phase.Narrative,
                observed = true,
                conversationResolved = true,
                brewed = true,
                narrativeCursor = new NarrativeCursor { sequenceId = "day1.after-journal", nodeId = firstNode.id }
            };
            view.Render(nightEnd, content);
            yield return Settle();

            Assert.That(view.FormalNarrativeActive, Is.True);
            var narrative = view.FormalNarrativePage;
            Assert.That(narrative.OriginalBody.fontSize, Is.EqualTo(12));
            Assert.That(narrative.OriginalBody.text, Is.Not.Empty);
            var advRect = (RectTransform)narrative.Find("advance").rect;
            Assert.That(advRect.rect.width, Is.LessThanOrEqualTo(120f));
            Assert.That(advRect.rect.height, Is.LessThanOrEqualTo(32f));
        }

        [UnityTest]
        public IEnumerator DismissingCgTransition_RestoresInteractableFocusAndStartsExitFade()
        {
            Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalNarrativePage>(FormalNarrativePage.ResourcePath), view.transform, false);
            view.CloseMenu();

            var state = new Day1Snapshot
            {
                campaignId = "playtest-audit",
                day = 1,
                phase = Day1Phase.Narrative
            };
            var memorySeq = fourDayStory.sequences.First(s => NarrativeSequencePlayer.Visible(content, state, s.id).Any(n => (n.context ?? "").StartsWith("过去")));
            var memNode = NarrativeSequencePlayer.Visible(content, state, memorySeq.id).First(n => (n.context ?? "").StartsWith("过去"));
            state.narrativeCursor = new NarrativeCursor { sequenceId = memorySeq.id, nodeId = memNode.id };
            Assert.That(NarrativeSequencePlayer.Current(content, state), Is.Not.Null);
            view.Render(state, content);
            yield return Settle();

            var media = ScriptableObject.CreateInstance<CinematicCatalog>();
            media.cues = new[]
            {
                new CinematicCue
                {
                    id = "test-cg01b",
                    title = "第二次试茶",
                    sequenceId = memorySeq.id,
                    startNodeId = memNode.id,
                    endNodeId = memNode.id,
                    transitionBeforeDialogue = true,
                    illustration = Resources.Load<Sprite>("NarrativeBackgrounds/bg-teahouse-current")
                }
            };
            var playerHost = new GameObject("Regression cinematic host");
            playerHost.transform.SetParent(canvas.transform, false);
            var player = playerHost.AddComponent<CinematicPlayer>();
            player.Configure(view, media);
            player.VideoFinished += (id, skipped, failed) =>
            {
                state.completedCinematics.Add(id);
                view.Render(state, content);
                player.Sync(content, state);
            };
            player.RefreshRequested += () =>
            {
                view.Render(state, content);
                player.Sync(content, state);
            };

            EventSystem.current.SetSelectedGameObject(null);
            player.Sync(content, state);
            yield return null;
            Assert.That(player.IsBlocking, Is.True);

            var nextBtn = view.GetComponentsInChildren<Button>(true).Single(b => b.name == "CinematicContinue");
            ExecuteEvents.Execute(nextBtn.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            yield return Settle();

            Assert.That(player.IsBlocking, Is.False);
            var selected = EventSystem.current.currentSelectedGameObject;
            Assert.That(selected, Is.Not.Null, "Closing CG transition must never strand keyboard focus on null.");
            Assert.That(selected.GetComponent<Selectable>()?.IsInteractable(), Is.True);
            Assert.That(view.transform.Find("CinematicExitVeil"), Is.Not.Null);
            Object.Destroy(media);
        }

        [UnityTest]
        public IEnumerator MenuOverlays_RestoreOriginatingMenuButtonFocusOnEscape()
        {
            Object.Instantiate(Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage"), view.MenuPanel.transform, false);
            Object.Instantiate(Resources.Load<FormalUtilityPage>("UI/Production/FormalSettingsPage"), view.SettingsPanel.transform, false);
            view.RefreshFormalUtilityPages();
            view.ShowMenu(false);
            yield return Settle();

            EventSystem.current.SetSelectedGameObject(view.MenuStoryButton.gameObject);
            view.OpenStoryRecap(new[] { new Day1StoryRow { Day = 1, Title = "第一日", Body = "记事" } });
            yield return Settle();
            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return Settle();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(view.MenuStoryButton.gameObject));

            EventSystem.current.SetSelectedGameObject(view.MenuCabinetButton.gameObject);
            view.OpenCabinet(Day1CabinetEntry.Menu, System.Array.Empty<RecipeCardViewData>());
            yield return Settle();
            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return Settle();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(view.MenuCabinetButton.gameObject));

            EventSystem.current.SetSelectedGameObject(view.MenuSettingsButton.gameObject);
            view.OpenSettings();
            yield return Settle();
            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return Settle();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(view.MenuSettingsButton.gameObject));
        }

        [UnityTest]
        public IEnumerator BackroomJournalPhoneNightAndOutdoorScene_KeepHierarchyFocusAndCleanBackground()
        {
            Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalNarrativePage>(FormalNarrativePage.ResourcePath), view.transform, false);
            foreach (var name in new[] { "FormalBackroomPage", "FormalPhonePage", "FormalNightTeahousePage" })
                Object.Instantiate(Resources.Load<FormalBackroomPage>("UI/Production/" + name), view.transform, false);
            Object.Instantiate(Resources.Load<FormalArchivePage>("UI/Production/FormalJournalPage"), view.BackroomPanel.transform, false);
            view.RefreshFormalBackroomPages();
            view.RefreshFormalArchivePages();
            view.CloseMenu();

            var menuOpens = 0;
            view.MenuOpenRequested += () => menuOpens++;

            var backroomState = new Day1Snapshot { campaignId = "playtest-audit", day = 1, phase = Day1Phase.Backroom, observed = true, conversationResolved = true, brewed = true };
            view.Render(backroomState, content);
            view.SetJournalDraftContext(backroomState);
            yield return Settle();

            // Journal: Esc inside InputField must not wipe text or jump to main menu.
            view.BackroomJournalButton.onClick.Invoke();
            yield return Settle();
            view.JournalInput.text = "今夜的茶香还在。";
            EventSystem.current.SetSelectedGameObject(view.JournalInput.gameObject);
            yield return null;
            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return null;
            Assert.That(view.JournalInput.text, Is.EqualTo("今夜的茶香还在。"));
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.Null);
            Assert.That(menuOpens, Is.Zero);
            Assert.That(view.HandleEscapeKey(), Is.True); // Exits Journal to BackroomHub, NOT Menu
            yield return Settle();
            Assert.That(view.BackroomHubVisible, Is.True, "Selected=" + EventSystem.current.currentSelectedGameObject?.name + " menuOpens=" + menuOpens);
            Assert.That(menuOpens, Is.Zero);

            // Night Teahouse: hides legacy background so only FormalNightTeahousePage renders, Esc returns to hub
            var nightFrontBtn = view.FormalRoomPage.Find("back").rect.GetComponentInChildren<Button>(true);
            nightFrontBtn.onClick.Invoke();
            yield return Settle();
            Assert.That(view.FormalNightPage.gameObject.activeInHierarchy, Is.True);
            var nightParent = view.FormalNightPage.transform.parent;
            for (var i = 0; i < nightParent.childCount; i++)
            {
                var child = nightParent.GetChild(i);
                if (child != view.FormalNightPage.transform)
                    Assert.That(child.gameObject.activeSelf, Is.False, "Legacy watermarked night background must stay hidden: " + child.name);
            }
            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return Settle();
            Assert.That(view.BackroomHubVisible, Is.True);
            Assert.That(menuOpens, Is.Zero);

            // Phone & Forum: opening phone moves focus inside phone; Esc unwinds list -> home -> close
            var phoneBtn = view.FormalRoomPage.Find("phoneEntry").rect.GetComponentInChildren<Button>(true);
            phoneBtn.onClick.Invoke();
            yield return Settle();
            Assert.That(EventSystem.current.currentSelectedGameObject?.transform.IsChildOf(view.FormalPhonePage.transform), Is.True);
            view.FormalPhonePage.Find("phoneForum").rect.GetComponentInChildren<Button>(true).onClick.Invoke();
            yield return Settle();
            Assert.That(EventSystem.current.currentSelectedGameObject?.name, Does.StartWith("PhoneRecord:"));
            Assert.That(view.HandleEscapeKey(), Is.True); // forum list -> phone home
            yield return Settle();
            Assert.That(view.HandleEscapeKey(), Is.True); // phone home -> close phone
            yield return Settle();
            Assert.That(view.BackroomPhoneOpen, Is.False);
            Assert.That(menuOpens, Is.Zero);

            // Outdoor Scene 7 ("当下 · 茶馆门前") must NOT show service bar workspace
            var outdoorSeq = fourDayStory.sequences.First(s => s.nodes.Any(n => (n.context ?? "").Contains("门前")));
            var outdoorNode = outdoorSeq.nodes.First(n => (n.context ?? "").Contains("门前"));
            view.Render(new Day1Snapshot
            {
                campaignId = "playtest-audit",
                day = 1,
                phase = Day1Phase.Narrative,
                narrativeCursor = new NarrativeCursor { sequenceId = outdoorSeq.id, nodeId = outdoorNode.id }
            }, content);
            yield return Settle();
            Assert.That(view.FormalServiceActive, Is.False);
            Assert.That(view.FormalNarrativeActive, Is.True);
        }

        private IEnumerator Settle()
        {
            yield return null;
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
        }
    }
}
#endif
