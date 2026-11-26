using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTeahouse.Tests
{
    public sealed class FormalServiceIntegrationTests
    {
        private GameObject canvas, events;
        private GameObject previousSelection;
        private EventSystem eventSystem;
        private Day1View view;
        private FormalServicePage page;
        private Day1Content content;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<FormalServicePage>(ProductionServicePageBuilder.PrefabPath);
            Assert.That(prefab, Is.Not.Null, "Run ProductionServicePageBuilder.Build before this integration suite.");
            canvas = new GameObject("Formal service test canvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().scaleFactor = 1;
            // EditMode does not automatically register a newly added EventSystem through OnEnable.
            // Follow the existing service-interaction fixture and retain any scene-owned system.
            eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                events = new GameObject("Formal service test events", typeof(EventSystem));
                eventSystem = events.GetComponent<EventSystem>();
                typeof(EventSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(eventSystem, null);
            }
            Assert.That(EventSystem.current, Is.SameAs(eventSystem), "Focus assertions require a registered EventSystem.");
            previousSelection = eventSystem.currentSelectedGameObject;
            eventSystem.SetSelectedGameObject(null);
            view = Day1View.Create(canvas.transform);
            view.CloseMenu();
            page = Object.Instantiate(prefab, view.transform, false);
            typeof(Day1View).GetField("formalServicePage", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, page);
            content = Day1ContentLoader.Load(File.ReadAllText(Day1Fixtures.CanonicalContentPath));
        }

        [TearDown]
        public void TearDown()
        {
            if (eventSystem != null) eventSystem.SetSelectedGameObject(null);
            if (canvas != null) Object.DestroyImmediate(canvas);
            if (events != null)
            {
                typeof(EventSystem).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(eventSystem, null);
                Object.DestroyImmediate(events);
            }
            else if (eventSystem != null) eventSystem.SetSelectedGameObject(previousSelection);
        }

        [Test]
        public void RepeatedRenderAndSettingsRoundTrip_DoNotDuplicateCommands()
        {
            var state = Day1Fixtures.CreateReadyFlow().Snapshot;
            var commands = new List<Day1Command>(); view.CommandRequested += commands.Add;
            for (var i = 0; i < 8; i++) { view.Render(state, content); view.OpenSettings(); view.CloseSettings(); }
            page.observe.onClick.Invoke();
            Assert.That(commands.Count, Is.EqualTo(1));
            Assert.That(commands[0].Type, Is.EqualTo(Day1CommandType.Observe));
            view.OpenSettings(); page.observe.onClick.Invoke();
            Assert.That(commands.Count, Is.EqualTo(1), "Invoking a hidden underlying button cannot bypass the modal.");
        }

        [Test]
        public void ManualPrefabCoordinatesSurviveMemoryAndSettingsRoundTrip()
        {
            var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            story.Attach(content, 1);
            var state = Day1Fixtures.CreateReadyFlow().Snapshot;
            view.Render(state, content);
            page.characterViewport.anchoredPosition += new Vector2(3, -2);
            ((RectTransform)page.dialoguePanel.transform).anchoredPosition += new Vector2(2, 1);
            var portrait = page.characterViewport.anchoredPosition;
            var dialogue = ((RectTransform)page.dialoguePanel.transform).anchoredPosition;
            var sequence = story.sequences.First(s => s.nodes.Any(n => (n.context ?? "").StartsWith("过去")));
            var node = sequence.nodes.First(n => (n.context ?? "").StartsWith("过去"));
            view.Render(new Day1Snapshot { phase = Day1Phase.Narrative,
                narrativeCursor = new NarrativeCursor { sequenceId = sequence.id, nodeId = node.id } }, content);
            Assert.That(view.FormalServiceActive, Is.False);
            Assert.That(page.gameObject.activeSelf, Is.False);
            view.Render(state, content); view.OpenSettings(); view.CloseSettings(); view.Render(state, content);
            Assert.That(page.characterViewport.anchoredPosition, Is.EqualTo(portrait));
            Assert.That(((RectTransform)page.dialoguePanel.transform).anchoredPosition, Is.EqualTo(dialogue));
            Assert.That(page.body.fontSize, Is.EqualTo(12));
            Assert.That(view.CharacterViewport, Is.SameAs(page.characterViewport));
        }

        [Test]
        public void LongChineseDialogueAndChoicesGrowOnlyTheirScrollContent()
        {
            view.Render(Day1Fixtures.CreateReadyFlow().Snapshot, content);
            var viewportSize = page.dialogueScroll.scroll.viewport.sizeDelta;
            page.body.text = string.Concat(Enumerable.Repeat("（窗外还在下雨。她把杯子握在手里，等我把剩下的话说完。）", 12));
            page.dialogueScroll.Refresh("long-line");
            Assert.That(page.dialogueScroll.scroll.content.rect.height, Is.GreaterThan(page.dialogueScroll.scroll.viewport.rect.height));
            Assert.That(page.dialogueScroll.scroll.viewport.sizeDelta, Is.EqualTo(viewportSize));
            for (var i = 0; i < 4; i++)
            { page.choices[i].gameObject.SetActive(true); page.choiceLabels[i].text = string.Concat(Enumerable.Repeat("把她没说完的事情记在手账里，等她愿意时再问。", 3)); }
            page.RefreshReading(true, "long-choice"); Canvas.ForceUpdateCanvases();
            Assert.That(page.choiceContent.rect.height, Is.GreaterThan(page.choiceScroll.viewport.rect.height));
            Assert.That(page.body.fontSize, Is.EqualTo(12));
        }

        [Test]
        public void EvidenceUsesTeaWorkspaceWithoutCoveringCustomerAndRestoresTeaAfterReading()
        {
            var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            story.Attach(content, 1);
            var observation = story.sequences.First(sequence => sequence.id == "day1.observation").nodes.First();
            view.Render(new Day1Snapshot { phase = Day1Phase.Narrative,
                narrativeCursor = new NarrativeCursor { sequenceId = "day1.observation", nodeId = observation.id } }, content);
            Canvas.ForceUpdateCanvases();
            Assert.That(page.observationPanel.activeInHierarchy, Is.True);
            Assert.That(page.teaPanel.activeSelf, Is.False);
            var portrait = RectTransformUtility.CalculateRelativeRectTransformBounds(page.transform, page.characterViewport);
            var evidence = RectTransformUtility.CalculateRelativeRectTransformBounds(page.transform, page.observationPanel.transform);
            Assert.That(evidence.min.x, Is.GreaterThan(portrait.max.x), "Evidence must not cover the customer's face or hands.");
            view.Render(Day1Fixtures.CreateReadyFlow().Snapshot, content);
            Assert.That(page.observationPanel.activeSelf, Is.False);
            Assert.That(page.teaPanel.activeInHierarchy, Is.True);
        }

        [Test]
        public void PortraitUsesOneLogicalScaleAndOneLegacyConversion()
        {
            view.Render(Day1Fixtures.CreateReadyFlow().Snapshot, content);
            Assert.That(page.characterViewport.rect.size, Is.EqualTo(new Vector2(256, 224)));
            Assert.That(page.characterViewport.localScale, Is.EqualTo(Vector3.one));
            Assert.That(page.transform.localScale, Is.EqualTo(Vector3.one * 3));
            Assert.That(page.GetComponentInChildren<IntegerPixelCanvas>(), Is.Null, "Do not apply another pixel canvas inside the legacy conversion.");
        }

        [Test]
        public void IntegerCanvasKeepsLegacyRootUnitsAndIntegralOutputScale()
        {
            view.Render(Day1Fixtures.CreateReadyFlow().Snapshot, content);
            var pixels = canvas.AddComponent<IntegerPixelCanvas>();
            pixels.contentRoot = (RectTransform)view.transform;
            pixels.logicalSize = new Vector2Int(640, 360); pixels.unitsPerLogicalPixel = 3;
            pixels.Refresh(true);
            Assert.That(pixels.contentRoot.sizeDelta, Is.EqualTo(new Vector2(1920, 1080)));
            var outputScale = canvas.GetComponent<Canvas>().scaleFactor *
                pixels.contentRoot.localScale.x * page.transform.localScale.x;
            Assert.That(outputScale, Is.EqualTo(pixels.Scale).Within(.0001));
            Assert.That(outputScale, Is.EqualTo(Mathf.Round(outputScale)).Within(.0001));
            Assert.That(page.body.GetGenerationSettings(page.body.rectTransform.rect.size).scaleFactor,
                Is.EqualTo(pixels.Scale), "Dynamic glyph rasterization must use the final integer pixel scale.");
            Assert.That(pixels.ContentPixels.width, Is.EqualTo(640 * pixels.Scale));
            Assert.That(pixels.ContentPixels.x, Is.EqualTo(Mathf.Round(pixels.ContentPixels.x)));
            Assert.That(pixels.ContentPixels.y, Is.EqualTo(Mathf.Round(pixels.ContentPixels.y)));
        }

        [Test]
        public void ModalPausesActualTeaInfusionAndPreventsStopUntilClosed()
        {
            var flow = ReadyToBrew();
            foreach (var command in new[] { Day1Command.OpenBrewing(), Day1Command.PrepareTea("base", "white"),
                Day1Command.PrepareTea("pour"), Day1Command.PrepareTea("lid"), Day1Command.PrepareTea("steep") })
                Assert.That(flow.Dispatch(command).Accepted, Is.True);
            var sent = new List<Day1Command>(); view.CommandRequested += sent.Add;
            view.Render(flow.Snapshot, content); view.OpenSettings();
            var before = view.InfusionProgress.value;
            Invoke("UpdateTeaPreparationWorkspace");
            Assert.That(view.StopTeaInfusion(), Is.False);
            Assert.That(sent, Is.Empty); Assert.That(view.InfusionProgress.value, Is.EqualTo(before));
            view.CloseSettings(); Assert.That(view.StopTeaInfusion(), Is.True);
            Assert.That(sent.Count, Is.EqualTo(1)); Assert.That(sent[0].TeaAction, Is.EqualTo("stop"));
        }

        [Test]
        public void MissingObservationAndConversationHaveDifferentTeaReasons()
        {
            var flow = Day1Fixtures.CreateReadyFlow(); view.Render(flow.Snapshot, content);
            Assert.That(page.preparationAction.interactable, Is.False);
            StringAssert.Contains("观察", page.preparationStatus.text);
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            view.Render(flow.Snapshot, content);
            StringAssert.Contains("听她", page.preparationStatus.text);
            Assert.That(page.preparationAction.interactable, Is.False);
        }

        [Test]
        public void SettingsFreezeRevealWithoutReplacingTheDialogueSession()
        {
            var flow = Day1Fixtures.CreateReadyFlow(); flow.Dispatch(Day1Command.OpenConversation());
            view.EnableDialogueReveal(true); view.Render(flow.Snapshot, content);
            var before = view.DialogueRevealState;
            view.OpenSettings(); Invoke("TickDialogueReveal");
            Assert.That(view.DialogueRevealState.VisibleUtf16Length, Is.EqualTo(before.VisibleUtf16Length));
            Assert.That(view.DialogueRevealState.MouthOpen, Is.False);
            view.CloseSettings(); view.Render(flow.Snapshot, content);
            Assert.That(view.DialogueRevealState.Generation, Is.EqualTo(before.Generation));
            Assert.That(view.DialogueText, Is.SameAs(page.body));
        }

        [Test]
        public void ActualDragPourLidSteepStopServeUsesExistingFlowAndScoresOnlyOnce()
        {
            var flow = ReadyToBrew(); var sent = new List<Day1Command>();
            view.CommandRequested += command => {
                sent.Add(command);
                Assert.That(flow.Dispatch(command).Accepted, Is.True, command.Type + ":" + command.TeaAction);
                view.Render(flow.Snapshot, content);
            };
            view.Render(flow.Snapshot, content);
            page.preparationAction.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            var drop = RectTransformUtility.WorldToScreenPoint(null, page.cup.TransformPoint(page.cup.rect.center));
            Assert.That(view.DropTeaIntoCup("base", "white", drop), Is.True);
            page.temperatureSlider.value = 85;
            page.addons[1].onClick.Invoke();
            page.preparationAction.onClick.Invoke(); // pour
            Assert.That(page.temperatureSlider.interactable, Is.False);
            Assert.That(page.preparationReset.interactable, Is.False);
            Assert.That(view.DropTeaIntoCup("base", "black", drop), Is.False);
            page.preparationAction.onClick.Invoke(); // lid
            page.preparationAction.onClick.Invoke(); // steep
            Assert.That(view.StopTeaInfusion(), Is.True);
            page.preparationAction.onClick.Invoke(); // serve
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            var count = sent.Count; var saved = JsonUtility.ToJson(flow.Snapshot);
            page.preparationAction.onClick.Invoke();
            Assert.That(sent.Count, Is.EqualTo(count));
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(saved));
            Assert.That(EventSystem.current, Is.SameAs(eventSystem));
            Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(page.feedbackContinue.gameObject));
        }

        private void Invoke(string method) => typeof(Day1View).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
        private static Day1Flow ReadyToBrew()
        {
            var flow = Day1Fixtures.CreateReadyFlow(); flow.Dispatch(Day1Command.Observe()); flow.Dispatch(Day1Command.ReturnToReady());
            flow.Dispatch(Day1Command.OpenConversation()); Day1Fixtures.AdvanceConversationPreview(flow);
            flow.Dispatch(Day1Command.Choose("preserve_variants")); return flow;
        }
    }
}
