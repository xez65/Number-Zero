#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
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
    public sealed class FormalGuiPolishAndMotionPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelected;
        private Day1View view;
        private Day1Content content;
        private FourDayNarrativeContent fourDayStory;
        private TeaCatalog teaCatalog;
        private bool previousReduced;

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
            previousReduced = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
            previousEvents = EventSystem.current;
            previousSelected = previousEvents != null ? previousEvents.currentSelectedGameObject : null;

            events = new GameObject("Formal motion events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();

            canvas = new GameObject("Formal motion canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = canvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 2200;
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
            teaCatalog = TeaCatalog.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/tea.json")));
            view.ConfigureTeaGuidance(teaCatalog);
            view.BindJournalDraftSession(new JournalDraftSession(new MemoryDraftStore()));
            yield return Settle();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (canvas != null) Object.Destroy(canvas);
            if (events != null) Object.Destroy(events);
            GuiMotionPreferences.SetReducedMotion(previousReduced, false);
            yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            {
                EventSystem.current = previousEvents;
                previousEvents.SetSelectedGameObject(previousSelected);
            }
        }

        private void InstallAllFormalPages()
        {
            Object.Instantiate(Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage"), view.MenuPanel.transform, false);
            Object.Instantiate(Resources.Load<FormalUtilityPage>("UI/Production/FormalSettingsPage"), view.SettingsPanel.transform, false);
            Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalNarrativePage>(FormalNarrativePage.ResourcePath), view.transform, false);
            foreach (var name in new[] { "FormalBackroomPage", "FormalPhonePage", "FormalNightTeahousePage" })
                Object.Instantiate(Resources.Load<FormalBackroomPage>("UI/Production/" + name), view.transform, false);
            Object.Instantiate(Resources.Load<FormalArchivePage>("UI/Production/FormalJournalPage"), view.BackroomPanel.transform, false);
            Object.Instantiate(Resources.Load<FormalArchivePage>("UI/Production/FormalCabinetPage"), view.CabinetPanel.transform, false);
            Object.Instantiate(Resources.Load<FormalArchivePage>("UI/Production/FormalRecapPage"), view.StoryPanel.transform, false);
            Object.Instantiate(Resources.Load<TeaGuidancePanel>("UI/Production/TeaGuidancePanel"), view.transform.Find("InfoPanel"), false);
            Object.Instantiate(Resources.Load<FormalFinalUiPage>("UI/Production/FormalNotice"), view.NoticePanel.transform, false);
            view.ApplySettings(new Day1Settings());
            view.RefreshFormalUtilityPages();
            view.RefreshFormalBackroomPages();
            view.RefreshFormalArchivePages();
            view.RefreshFormalFinalUiPages();
        }

        [UnityTest]
        public IEnumerator FormalScreensKeepZeroButtonOverlapAndFullRaycastReachabilityWithMotionAttached()
        {
            InstallAllFormalPages();

            // 1. Main Menu
            view.ShowMenu(true);
            yield return Settle();
            AssertNoControlOverlapOrOcclusion(view.FormalMenuPage.transform, "MainMenu");

            // 2. Settings
            view.OpenSettings();
            yield return Settle();
            AssertNoControlOverlapOrOcclusion(view.FormalSettingsPage.transform, "Settings");
            view.CloseSettings();
            yield return Settle();

            // 3. Service Ready + Brewing
            view.CloseMenu();
            yield return Settle();
            view.Render(new Day1Snapshot { campaignId = "formal-motion-test", day = 1, phase = Day1Phase.Ready }, content);
            yield return Settle();
            AssertNoControlOverlapOrOcclusion(view.FormalServicePage.transform, "ServiceReady");

            var brewingState = new Day1Snapshot
            {
                campaignId = "formal-motion-test",
                day = 1,
                phase = Day1Phase.Brewing,
                observed = true,
                conversationResolved = true,
                teaPreparation = new TeaPreparationData
                {
                    version = 1,
                    stage = TeaPreparationStage.Preparing,
                    temperature = 80,
                    addonId = "osmanthus",
                    animationSeconds = 4f
                }
            };
            view.Render(brewingState, content);
            yield return Settle();
            AssertNoControlOverlapOrOcclusion(view.FormalServicePage.transform, "ServiceBrewing");

            // 4. Narrative Choice
            var choiceState = new Day1Snapshot
            {
                campaignId = "formal-motion-test",
                day = 1,
                phase = Day1Phase.Narrative,
                narrativeRevision = fourDayStory.revision,
                narrativeCursor = new NarrativeCursor { sequenceId = "day1.opening", nodeId = "day1.opening.choice-1", returnPhase = Day1Phase.Ready }
            };
            view.Render(choiceState, content);
            yield return Settle();
            AssertNoControlOverlapOrOcclusion(view.FormalNarrativePage.transform, "NarrativeChoice");

            // 5. Backroom Hub & Phone Forum
            var backroomState = new Day1Snapshot
            {
                campaignId = "formal-motion-test",
                day = 1,
                phase = Day1Phase.Backroom,
                observed = true,
                conversationResolved = true,
                brewed = true
            };
            view.Render(backroomState, content);
            yield return Settle();
            AssertNoControlOverlapOrOcclusion(view.FormalRoomPage.transform, "BackroomHub");

            view.FormalRoomPage.Find("phoneEntry").rect.GetComponentInChildren<Button>(true).onClick.Invoke();
            yield return Settle();
            AssertNoControlOverlapOrOcclusion(view.FormalPhonePage.transform, "BackroomPhoneHome");

            view.FormalPhonePage.Find("phoneForum").rect.GetComponentInChildren<Button>(true).onClick.Invoke();
            yield return Settle();
            var forumRecord = view.FormalPhonePage.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name.StartsWith("PhoneRecord:"));
            Assert.That(forumRecord, Is.Not.Null);
            Assert.That(forumRecord.GetComponent<FormalButtonFeel>(), Is.Not.Null);
            Assert.That(forumRecord.GetComponentInChildren<FormalBackroomBorder>(true), Is.Not.Null);

            // 6. Tea Guidance modal
            view.Render(brewingState, content);
            yield return Settle();
            view.OpenTeaGuidance();
            yield return Settle();
            AssertNoControlOverlapOrOcclusion(view.TeaGuidance.transform, "TeaGuidance");
            view.CloseEvidenceInfo();
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator FormalButtonFeelDrivesBorderGlowAndVertexPressWithoutMutatingLayoutOrEnablingLegacyMotion()
        {
            InstallAllFormalPages();
            view.ShowMenu(true);
            yield return Settle();

            var menuButton = view.NewGameButton;
            var feel = menuButton.GetComponent<FormalButtonFeel>();
            Assert.That(feel, Is.Not.Null);
            Assert.That(menuButton.GetComponents<GuiButtonMotion>().All(x => !x.enabled), Is.True);
            Assert.That(menuButton.GetComponents<Day1FocusRing>().All(x => !x.enabled), Is.True);
            Assert.That(menuButton.GetComponentsInChildren<FormalPixelBorder>(true).Length, Is.EqualTo(1));

            var border = menuButton.GetComponentInChildren<FormalPixelBorder>(true);
            var label = menuButton.GetComponentInChildren<Text>(true);
            var nudge = label.GetComponent<FormalVertexNudge>();
            Assert.That(nudge, Is.Not.Null);

            var buttonRect = (RectTransform)menuButton.transform;
            var labelRect = label.rectTransform;
            var origPos = buttonRect.anchoredPosition;
            var origSize = buttonRect.sizeDelta;
            var origScale = buttonRect.localScale;
            var origLabelPos = labelRect.anchoredPosition;
            var origLabelSize = labelRect.sizeDelta;

            var clicks = 0;
            void OnNewGame() => clicks++;
            view.NewGameRequested += OnNewGame;

            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            feel.OnPointerEnter(pointer);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(feel.HoverAmount, Is.GreaterThan(0.75f));
            Assert.That(border.hoverAmount, Is.GreaterThan(0.75f));

            feel.OnPointerDown(pointer);
            yield return new WaitForSecondsRealtime(0.11f);
            Assert.That(feel.PressAmount, Is.GreaterThan(0.75f));
            Assert.That(feel.VisualOffsetY, Is.LessThan(-0.7f));
            Assert.That(nudge.TotalOffset.y, Is.LessThan(-0.7f));
            Assert.That(border.pressAmount, Is.GreaterThan(0.75f));

            // Layout must be strictly preserved
            Assert.That(buttonRect.anchoredPosition, Is.EqualTo(origPos));
            Assert.That(buttonRect.sizeDelta, Is.EqualTo(origSize));
            Assert.That(buttonRect.localScale, Is.EqualTo(origScale));
            Assert.That(labelRect.anchoredPosition, Is.EqualTo(origLabelPos));
            Assert.That(labelRect.sizeDelta, Is.EqualTo(origLabelSize));

            menuButton.onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(1), "Motion must never duplicate click callbacks.");

            feel.OnPointerUp(pointer);
            feel.OnPointerExit(pointer);
            yield return new WaitForSecondsRealtime(0.16f);
            Assert.That(feel.PressAmount, Is.LessThan(0.05f));
            Assert.That(feel.HoverAmount, Is.LessThan(0.05f));
            Assert.That(nudge.TotalOffset.y, Is.EqualTo(0f).Within(0.05f));

            // Test keyboard selection glow on Backroom phone button (FormalBackroomBorder)
            view.CloseMenu();
            yield return Settle();
            view.Render(new Day1Snapshot { campaignId = "formal-motion-test", day = 1, phase = Day1Phase.Backroom, observed = true, conversationResolved = true, brewed = true }, content);
            yield return Settle();
            var phoneEntry = view.FormalRoomPage.Find("phoneEntry").rect.GetComponentInChildren<Button>(true);
            var backroomFeel = phoneEntry.GetComponent<FormalButtonFeel>();
            var backroomBorder = phoneEntry.GetComponentInChildren<FormalBackroomBorder>(true);
            Assert.That(backroomFeel, Is.Not.Null);
            Assert.That(backroomBorder, Is.Not.Null);
            EventSystem.current.SetSelectedGameObject(phoneEntry.gameObject);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(backroomFeel.IsSelected, Is.True);
            Assert.That(backroomBorder.hoverAmount, Is.GreaterThan(0.7f));

            view.NewGameRequested -= OnNewGame;
        }

        [UnityTest]
        public IEnumerator ReducedMotionSnapsButtonDisplacementHaltsBrewingSteamAndKeepsStaticFocus()
        {
            InstallAllFormalPages();
            view.CloseMenu();
            yield return Settle();

            var prep = new TeaPreparationSession(teaCatalog);
            prep.PlaceBase("white");
            prep.PourWater();
            prep.CloseLid();
            prep.BeginSteeping();
            var state = new Day1Snapshot
            {
                campaignId = "formal-motion-test",
                day = 1,
                phase = Day1Phase.Brewing,
                observed = true,
                conversationResolved = true,
                teaPreparation = prep.Capture()
            };
            view.Render(state, content);
            yield return Settle();

            var actionBtn = view.FormalServicePage.preparationAction;
            var feel = actionBtn.GetComponent<FormalButtonFeel>();
            var border = actionBtn.GetComponentInChildren<FormalPixelBorder>(true);
            Assert.That(feel, Is.Not.Null);
            feel.OnPointerDown(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            yield return new WaitForSecondsRealtime(0.12f);
            Assert.That(feel.VisualOffsetY, Is.LessThan(-0.7f));
            Assert.That(view.FormalServicePage.cupSteamArt.gameObject.activeInHierarchy, Is.True);
            var wispA = view.FormalServicePage.cup.Find("CupSteamWispA");
            Assert.That(wispA != null && wispA.gameObject.activeSelf, Is.True);

            // Enable ReducedMotion
            GuiMotionPreferences.SetReducedMotion(true, false);
            yield return null;

            Assert.That(feel.IsAnimating, Is.False);
            Assert.That(feel.VisualOffsetY, Is.Zero);
            Assert.That(wispA.gameObject.activeSelf, Is.False);
            var steamNudge = view.FormalServicePage.cupSteamArt.GetComponent<FormalVertexNudge>();
            if (steamNudge != null) Assert.That(steamNudge.TotalOffset, Is.EqualTo(Vector2.zero));

            // Static focus highlight remains clear in ReducedMotion
            EventSystem.current.SetSelectedGameObject(actionBtn.gameObject);
            yield return null;
            Assert.That(feel.IsAnimating, Is.False);
            Assert.That(feel.VisualOffsetY, Is.Zero);
            Assert.That(border.hoverAmount, Is.GreaterThan(0.7f));
        }

        [UnityTest]
        public IEnumerator FormalPanelRevealAndChoiceStaggerSettleCleanlyWithoutBlockingRaycasts()
        {
            InstallAllFormalPages();
            view.CloseMenu();
            yield return Settle();

            var choiceState = new Day1Snapshot
            {
                campaignId = "formal-motion-test",
                day = 1,
                phase = Day1Phase.Narrative,
                narrativeRevision = fourDayStory.revision,
                narrativeCursor = new NarrativeCursor { sequenceId = "day1.opening", nodeId = "day1.opening.choice-1", returnPhase = Day1Phase.Ready }
            };
            view.Render(choiceState, content);
            yield return null; // First frame while reveal & choice stagger start: CanvasGroups must stay interactive immediately.

            var choiceGroup = view.FormalNarrativePage.choiceGroup;
            var reveal = choiceGroup.GetComponent<FormalPanelReveal>();
            Assert.That(reveal, Is.Not.Null);
            var group = choiceGroup.GetComponent<CanvasGroup>();
            Assert.That(group, Is.Not.Null);
            Assert.That(group.blocksRaycasts, Is.True);
            Assert.That(group.interactable, Is.True);

            var activeChoices = view.ChoiceButtons.Where(b => b != null && b.gameObject.activeInHierarchy).ToArray();
            Assert.That(activeChoices.Length, Is.GreaterThan(0));
            foreach (var choice in activeChoices)
            {
                var cg = choice.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    Assert.That(cg.blocksRaycasts, Is.True);
                    Assert.That(cg.interactable, Is.True);
                }
            }

            // Wait for Ready -> Narrative TransitionInputShield to clear, then re-trigger FormalPanelReveal without screen shield
            yield return Settle();
            choiceGroup.SetActive(false);
            choiceGroup.SetActive(true);
            yield return null;
            Assert.That(group.blocksRaycasts, Is.True);
            Assert.That(group.interactable, Is.True);
            foreach (var choice in activeChoices)
                AssertReachable(choice, "ActiveFormalPanelReveal");

            yield return new WaitForSecondsRealtime(0.32f);
            Assert.That(reveal.IsAnimating, Is.False);
            Assert.That(group.alpha, Is.EqualTo(1f).Within(0.01f));
            foreach (var choice in activeChoices)
            {
                var cg = choice.GetComponent<CanvasGroup>();
                if (cg != null) Assert.That(cg.alpha, Is.EqualTo(1f).Within(0.01f));
                AssertReachable(choice, "SettledFormalPanelReveal");
            }

            // Interrupting panel activation mid-reveal cleans up tweens and restores resting alpha
            choiceGroup.SetActive(false);
            choiceGroup.SetActive(true);
            yield return null;
            choiceGroup.SetActive(false);
            Assert.That(reveal.IsAnimating, Is.False);
            Assert.That(group.alpha, Is.EqualTo(1f).Within(0.01f));

            // Notice panel stays non-raycast even with FormalPanelReveal attached
            view.Render(new Day1Snapshot { campaignId = "formal-motion-test", day = 1, phase = Day1Phase.Ready }, content);
            yield return Settle();
            view.ShowNotice("请先观察或交谈。");
            yield return null;
            Assert.That(view.NoticePanel.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True);
            Assert.That(view.NoticePanel.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);

            // Cabinet card stagger settles cleanly
            view.ShowMenu(false);
            yield return Settle();
            view.OpenCabinet(Day1CabinetEntry.Menu, new[]
            {
                new RecipeCardViewData { Title = "桂花白茶", Description = "清雅甘润", IngredientText = "白茶、桂花", BrewMeta = "80°C", IsToday = true },
                new RecipeCardViewData { Title = "薄荷龙井", Description = "清凉醒神", IngredientText = "龙井、薄荷", BrewMeta = "75°C" }
            });
            yield return new WaitForSecondsRealtime(0.24f);
            var cabinetEntries = view.CabinetCardRoot.GetComponentsInChildren<FormalArchiveEntry>(true);
            Assert.That(cabinetEntries.Length, Is.EqualTo(2));
            foreach (var entry in cabinetEntries)
            {
                var cg = entry.GetComponent<CanvasGroup>();
                if (cg != null) Assert.That(cg.alpha, Is.EqualTo(1f).Within(0.01f));
            }
            view.CabinetBackButton.onClick.Invoke();
            yield return Settle();
            view.CloseMenu();
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator DialogueRevealCompletionActivatesAdvancePromptPulseAndBrewingFeelPreservesCupLidGeometry()
        {
            InstallAllFormalPages();
            view.CloseMenu();
            yield return Settle();

            var introNode = fourDayStory.Find("day1.opening").nodes.First(n => n.kind == "line");
            var lineState = new Day1Snapshot
            {
                campaignId = "formal-motion-test",
                day = 1,
                phase = Day1Phase.Narrative,
                narrativeRevision = fourDayStory.revision,
                narrativeCursor = new NarrativeCursor { sequenceId = "day1.opening", nodeId = introNode.id, returnPhase = Day1Phase.Ready }
            };
            view.EnableDialogueReveal(true);
            view.ConfigureTextSpeed(TextSpeedPreset.Slow);
            view.Render(lineState, content);
            yield return null;

            var advBorder = view.AdvanceButton.GetComponentInChildren<FormalPixelBorder>(true);
            Assert.That(advBorder, Is.Not.Null);
            Assert.That(advBorder.advancePrompt, Is.False, "Prompt stays calm while typewriter reveal is still typing.");

            view.ConfigureTextSpeed(TextSpeedPreset.Instant);
            yield return null;
            yield return null;
            Assert.That(advBorder.advancePrompt, Is.True, "Advance prompt activates as soon as reveal completes.");

            // Brewing temperature zone + lid vertex settle never alters cup/lid RectTransform geometry
            var prep = new TeaPreparationSession(teaCatalog);
            prep.PlaceBase("white");
            prep.SetTemperature(70);
            var brewState = new Day1Snapshot
            {
                campaignId = "formal-motion-test",
                day = 1,
                phase = Day1Phase.Brewing,
                observed = true,
                conversationResolved = true,
                teaPreparation = prep.Capture()
            };
            view.Render(brewState, content);
            yield return Settle();

            var page = view.FormalServicePage;
            Assert.That(page.preparationTemperature.color, Is.EqualTo(page.theme.neonCyan));
            var cupPos = page.cupArt.rectTransform.anchoredPosition;
            var lidPos = page.lid.rectTransform.anchoredPosition;

            prep.SetTemperature(80);
            brewState.teaPreparation = prep.Capture();
            view.Render(brewState, content);
            yield return null;
            yield return null;
            Assert.That(page.preparationTemperature.color, Is.EqualTo(page.theme.gold));

            prep.SetTemperature(90);
            brewState.teaPreparation = prep.Capture();
            view.Render(brewState, content);
            yield return null;
            yield return null;
            Assert.That(page.preparationTemperature.color, Is.EqualTo((Color)new Color32(236, 122, 82, 255)));

            prep.PourWater();
            prep.CloseLid();
            brewState.teaPreparation = prep.Capture();
            view.Render(brewState, content);
            yield return new WaitForSecondsRealtime(0.08f);

            Assert.That(page.cupArt.rectTransform.anchoredPosition, Is.EqualTo(cupPos));
            Assert.That(page.lid.rectTransform.anchoredPosition, Is.EqualTo(lidPos));
        }

        private static void AssertNoControlOverlapOrOcclusion(Transform root, string contextName)
        {
            Canvas.ForceUpdateCanvases();
            var selectables = root.GetComponentsInChildren<Selectable>(true)
                .Where(s => s.gameObject.activeInHierarchy && s.IsInteractable() && !(s is Scrollbar))
                .ToArray();
            var rootBounds = Bounds((RectTransform)root);

            for (var i = 0; i < selectables.Length; i++)
            {
                var rect = (RectTransform)selectables[i].transform;
                var b = Bounds(rect);
                Assert.That(rootBounds.Contains(b.min) || ApproximatelyInside(rootBounds, b), Is.True,
                    $"{contextName}: {selectables[i].name} outside page bounds");
                AssertReachable(selectables[i], contextName);

                for (var j = i + 1; j < selectables.Length; j++)
                {
                    var other = Bounds((RectTransform)selectables[j].transform);
                    Assert.That(b.Overlaps(other), Is.False,
                        $"{contextName}: {selectables[i].name} overlaps {selectables[j].name}");
                }
            }
        }

        private static bool ApproximatelyInside(Rect outer, Rect inner)
        {
            const float eps = 1.5f;
            return inner.xMin >= outer.xMin - eps && inner.xMax <= outer.xMax + eps &&
                   inner.yMin >= outer.yMin - eps && inner.yMax <= outer.yMax + eps;
        }

        private static Rect Bounds(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(
                corners.Min(v => v.x),
                corners.Min(v => v.y),
                corners.Max(v => v.x),
                corners.Max(v => v.y));
        }

        private static void AssertReachable(Selectable control, string context = "")
        {
            Canvas.ForceUpdateCanvases();
            Assert.That(control.gameObject.activeInHierarchy && control.IsInteractable(), Is.True, context + " " + control.name);
            var rect = control is Slider slider && slider.handleRect != null ? slider.handleRect : (RectTransform)control.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.That(hits, Is.Not.Empty, context + " " + control.name);
            Assert.That(hits[0].gameObject == control.gameObject || hits[0].gameObject.transform.IsChildOf(control.transform),
                Is.True, $"{context}: {control.name} covered by {hits[0].gameObject.name}");
        }

        private IEnumerator Settle()
        {
            yield return null;
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }
    }
}
#endif
