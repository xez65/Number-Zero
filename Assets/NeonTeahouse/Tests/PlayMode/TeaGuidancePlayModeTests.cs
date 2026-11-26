#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class TeaGuidancePlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelected;
        private Day1View view;
        private Day1Content content;
        private Day1Snapshot state;
        private readonly List<Day1Command> commands = new List<Day1Command>();

        [UnitySetUp] public IEnumerator SetUp()
        {
            previousEvents = EventSystem.current;
            previousSelected = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            events = new GameObject("Tea guidance events", typeof(EventSystem)); EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Tea guidance canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvas.transform);
            view.CloseMenu();
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            view.ConfigureTeaGuidance(TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json")));
            state = new Day1Snapshot { phase = Day1Phase.Brewing, observed = true, conversationResolved = true,
                teaPreparation = new TeaPreparationData { version = 1, stage = TeaPreparationStage.Preparing, temperature = 80, addonId = "osmanthus", animationSeconds = 4 } };
            view.Render(state, content); view.CommandRequested += commands.Add;
            commands.Clear(); yield return Settle();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(canvas); Object.Destroy(events); yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            { EventSystem.current = previousEvents; previousEvents.SetSelectedGameObject(previousSelected); }
        }

        [UnityTest] public IEnumerator KeyboardSubmitPlacesExactlyOneLeafAndHonorsLock()
        {
            var leaf = view.GetComponentsInChildren<Button>(true).Single(x => x.name == "TeaLeaf:white");
            EventSystem.current.SetSelectedGameObject(leaf.gameObject);
            ExecuteEvents.Execute(leaf.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            Assert.That(commands.Count(x => x.TeaAction == "base" && x.ChoiceId == "white"), Is.EqualTo(1));
            commands.Clear(); view.OpenSettings(); yield return Settle();
            EventSystem.current.SetSelectedGameObject(leaf.gameObject);
            ExecuteEvents.Execute(leaf.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            Assert.That(commands, Is.Empty, "An old selected tea leaf cannot submit under a modal.");
            view.CloseSettings(); yield return Settle();
            commands.Clear(); state.teaPreparation.stage = TeaPreparationStage.WaterAdded; view.Render(state, content);
            yield return Settle();
            ExecuteEvents.Execute(leaf.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            Assert.That(commands, Is.Empty);
        }

        [UnityTest] public IEnumerator WrongDropExplainsTargetWithoutSelectingOrWritingState()
        {
            var before = JsonUtility.ToJson(state);
            Assert.That(view.DropTeaIntoCup("base", "white", new Vector2(-10000, -10000)), Is.False);
            Assert.That(view.NoticeText.text, Does.Contain("茶盏中央"));
            Assert.That(commands, Is.Empty); Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before));
            view.OpenSettings(); yield return Settle();
            view.HideNotice();
            Assert.That(view.DropTeaIntoCup("base", "white", new Vector2(-10000, -10000)), Is.False);
            Assert.That(view.NoticeVisible, Is.False, "A background drag cannot emit a notice over another modal.");
        }

        [UnityTest] public IEnumerator TextInputReturnCannotStopSteeping()
        {
            state.teaPreparation.stage = TeaPreparationStage.Steeping; view.Render(state, content);
            var field = new GameObject("Test text field", typeof(RectTransform), typeof(InputField)); field.transform.SetParent(view.transform, false);
            EventSystem.current.SetSelectedGameObject(field);
            Assert.That(TeaIngredientSubmit.TeaTextInputHasFocus(), Is.True);
            Assert.That(view.StopTeaInfusion(), Is.False); Assert.That(commands, Is.Empty);
            EventSystem.current.SetSelectedGameObject(null);
            Assert.That(view.StopTeaInfusion(), Is.True);
            Assert.That(commands.Count(x => x.TeaAction == "stop"), Is.EqualTo(1));
            Object.Destroy(field); yield return null;
        }

        [UnityTest] public IEnumerator NotesReopenPauseInfusionAndKeepOriginalReturnControl()
        {
            var prefab = Resources.Load<TeaGuidancePanel>("UI/Production/TeaGuidancePanel");
            Assert.That(prefab, Is.Not.Null, "Run ProductionTeaGuidanceBuilder.Build before this suite.");
            var info = view.transform.Find("InfoPanel");
            var originalClose = info.Find("CloseButton").GetComponent<Button>();
            var panel = Object.Instantiate(prefab, info, false);
            state.teaPreparation.stage = TeaPreparationStage.Steeping; view.Render(state, content);
            for (var pass = 0; pass < 3; pass++)
            {
                view.OpenTeaGuidance(); yield return Settle(); commands.Clear();
                yield return null; yield return null;
                Assert.That(commands.Any(x => x.TeaAction == "tick" || x.TeaAction == "stop"), Is.False);
                Assert.That(originalClose.transform.parent, Is.SameAs(panel.closeSlot));
                panel.tabs[1].onClick.Invoke(); Assert.That(panel.body.text, Does.Contain("茶底").And.Contain("辅料"));
                originalClose.onClick.Invoke(); yield return Settle();
                Assert.That(info.gameObject.activeSelf, Is.False);
                commands.Clear(); yield return null;
                Assert.That(commands.Any(x => x.TeaAction == "tick"), Is.True);
            }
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
