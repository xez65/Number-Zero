using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1ServiceInteractionTests
    {
        private GameObject canvasObject;
        private GameObject ownedEventSystem;
        private GameObject previousSelection;
        private EventSystem eventSystem;
        private Day1View view;
        private Day1Content content;
        private Day1Flow flow;
        private readonly List<Day1Command> commands = new List<Day1Command>();

        [SetUp]
        public void SetUp()
        {
            content = Day1Fixtures.Content();
            eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                ownedEventSystem = new GameObject("ServiceTestEventSystem", typeof(EventSystem));
                eventSystem = ownedEventSystem.GetComponent<EventSystem>();
                typeof(EventSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(eventSystem, null);
            }
            Assert.That(EventSystem.current, Is.SameAs(eventSystem));
            previousSelection = eventSystem.currentSelectedGameObject;
            eventSystem.SetSelectedGameObject(null);
            canvasObject = new GameObject("ServiceTestCanvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            view = Day1View.Create(canvasObject.transform);
            view.CloseMenu();
            flow = Day1Fixtures.CreateReadyFlow();
            view.CommandRequested += OnCommand;
            view.SettingsChanged += settings =>
            {
                Assert.That(flow.Dispatch(Day1Command.UpdateSettings(settings.AutoSave,
                    settings.Tips, settings.VolumeForAudio, settings.PresenterMode)).Accepted, Is.True);
                view.ApplySettings(flow.Snapshot.Settings);
            };
            view.CabinetOpenRequested += entry => view.OpenCabinet(entry,
                Array.Empty<RecipeCardViewData>());
            view.StoryOpenRequested += () => view.OpenStoryRecap(Array.Empty<Day1StoryRow>());
            view.ContinueRequested += () => { view.CloseMenu(); Render(); };
            Render();
        }

        [TearDown]
        public void TearDown()
        {
            if (eventSystem != null) eventSystem.SetSelectedGameObject(null);
            if (canvasObject != null) Object.DestroyImmediate(canvasObject);
            if (ownedEventSystem != null)
            {
                typeof(EventSystem).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(eventSystem, null);
                Object.DestroyImmediate(ownedEventSystem);
                ownedEventSystem = null;
            }
            else if (eventSystem != null) eventSystem.SetSelectedGameObject(previousSelection);
            commands.Clear();
        }

        [Test]
        public void ConversationPrompt_HidesAndGuardsAdvance_AndHasNoSyntheticSpeaker()
        {
            view.ConversationButton.onClick.Invoke();
            for (var index = 0; index < 3; index++) view.AdvanceButton.onClick.Invoke();
            Assert.That(flow.Snapshot.ConversationLineIndex, Is.EqualTo(3));
            Assert.That(view.ChoicesPanel.activeInHierarchy, Is.True);
            Assert.That(view.AdvanceButton.gameObject.activeSelf, Is.False);
            Assert.That(view.AdvanceButton.interactable, Is.False);
            Assert.That(view.CurrentDialogueLine, Is.Null);
            Assert.That(view.DialogueText.text, Is.EqualTo(content.conversation.prompt),
                "a choice prompt must not acquire a fabricated speaker label");
            var before = JsonUtility.ToJson(flow.Snapshot);
            var count = commands.Count;
            view.AdvanceButton.onClick.Invoke();
            Assert.That(commands.Count, Is.EqualTo(count));
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Service_ObserveAndConversationInEitherOrder_PersistNeedAndProgress(bool observeFirst)
        {
            var need = Node<Text>("ServicePanel/CustomerNeed");
            var progress = Node<Text>("ServicePanel/ServiceProgress");
            Assert.That(need.text, Is.Not.Empty);
            var originalNeed = need.text;
            var initialProgress = progress.text;
            Assert.That(view.BrewButton.interactable, Is.False);
            if (observeFirst) Observe(); else Converse();
            Assert.That(need.gameObject.activeInHierarchy, Is.True);
            Assert.That(need.text, Is.EqualTo(originalNeed));
            Assert.That(progress.text, Is.Not.EqualTo(initialProgress));
            Assert.That(view.BrewButton.interactable, Is.False);
            var partialProgress = progress.text;
            if (observeFirst) Converse(); else Observe();
            Assert.That(flow.Snapshot.Observed, Is.True);
            Assert.That(flow.Snapshot.ConversationResolved, Is.True);
            Assert.That(view.ObserveButton.interactable, Is.False);
            Assert.That(view.ConversationButton.interactable, Is.False);
            Assert.That(view.BrewButton.interactable, Is.True);
            Assert.That(progress.text, Is.Not.EqualTo(partialProgress));
            Assert.That(view.DialogueText.text, Does.Not.StartWith("椎名立希\n"),
                "service instructions must not impersonate a character");
            var completedProgress = progress.text;
            view.BrewButton.onClick.Invoke();
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));
            Assert.That(need.gameObject.activeInHierarchy, Is.True);
            Assert.That(progress.gameObject.activeInHierarchy, Is.True);
            Assert.That(need.text, Is.EqualTo(originalNeed));
            Assert.That(progress.text, Is.EqualTo(completedProgress));
            Assert.That(Node<RectTransform>("CharacterViewport"), Is.Not.Null);
        }

        [Test]
        public void ChoicePrompt_HasRoomForItsRenderedText()
        {
            view.ConversationButton.onClick.Invoke();
            for (var index = 0; index < 3; index++) view.AdvanceButton.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            Assert.That(view.DialogueText.rectTransform.rect.height,
                Is.GreaterThanOrEqualTo(view.DialogueText.preferredHeight));
        }

        [Test]
        public void SettingsSlider_ArrowChangesVolumeAndKeepsModalFocus()
        {
            view.OpenSettings();
            eventSystem.SetSelectedGameObject(view.VolumeSlider.gameObject);
            var before = view.VolumeSlider.value;
            view.VolumeSlider.OnMove(new AxisEventData(eventSystem)
            {
                moveDir = MoveDirection.Left,
                moveVector = Vector2.left
            });
            Assert.That(view.VolumeSlider.value, Is.LessThan(before));
            Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(view.VolumeSlider.gameObject));
            var down = view.VolumeSlider.FindSelectableOnDown();
            Assert.That(down, Is.Not.Null);
            Assert.That(down.transform.IsChildOf(view.SettingsPanel.transform), Is.True);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void CustomerNeed_UsesAuthoredTeaGuidance(int night)
        {
            var dayContent = Day1ContentLoader.Load(TestFiles.Read(
                "Assets/NeonTeahouse/Data/day" + night + ".json"), DayContentShape.ForDay(night));
            view.Render(new Day1Snapshot { day = night, phase = Day1Phase.Ready }, dayContent);
            Assert.That(Node<Text>("ServicePanel/CustomerNeed").text,
                Is.EqualTo(dayContent.teaProfile.hint));
        }

        [Test]
        public void BrewReview_CancelPreservesStateAndDraft_ConfirmSubmitsExactlyOnce()
        {
            EnterBrewing();
            ChangeDraft();
            view.JournalInput.text = "未提交的手账";
            var before = JsonUtility.ToJson(flow.Snapshot);
            var count = commands.Count;
            Node<Button>("TeaPanel/BrewConfirm").onClick.Invoke();
            var review = Node<RectTransform>("BrewReviewPanel");
            Assert.That(review.gameObject.activeInHierarchy, Is.True);
            var summary = Node<Text>("BrewReviewPanel/Summary").text;
            StringAssert.Contains("红茶", summary);
            StringAssert.Contains("蜂蜜", summary);
            StringAssert.Contains("90", summary);
            StringAssert.Contains("30", summary);
            Assert.That(commands.Count, Is.EqualTo(count));
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
            Node<Button>("BrewReviewPanel/CancelButton").onClick.Invoke();
            Assert.That(review.gameObject.activeSelf, Is.False);
            Assert.That(commands.Count, Is.EqualTo(count));
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
            AssertDraft("black", "honey", 90, 30, "未提交的手账");
            Node<Button>("TeaPanel/BrewConfirm").onClick.Invoke();
            Node<Button>("BrewReviewPanel/ConfirmButton").onClick.Invoke();
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(review.gameObject.activeSelf, Is.False);
            var brew = commands.Skip(count).Single();
            Assert.That(brew.Type, Is.EqualTo(Day1CommandType.Brew));
            Assert.That(brew.TeaSelection.HasValue, Is.True);
            var selection = brew.TeaSelection.Value;
            Assert.That(selection.BaseId, Is.EqualTo("black"));
            Assert.That(selection.AddonId, Is.EqualTo("honey"));
            Assert.That(selection.Temperature, Is.EqualTo(90));
            Assert.That(selection.SteepSeconds, Is.EqualTo(30));
            var submitted = JsonUtility.ToJson(flow.Snapshot);
            Node<Button>("BrewReviewPanel/ConfirmButton").onClick.Invoke();
            Node<Button>("TeaPanel/BrewConfirm").onClick.Invoke();
            Assert.That(commands.Count, Is.EqualTo(count + 1));
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(submitted));
        }

        [TestCase("InfoPanel")]
        [TestCase("SettingsPanel")]
        [TestCase("CabinetPanel")]
        [TestCase("StoryPanel")]
        public void Modal_IsExclusive_GuardsUnderlyingClicksAndNavigation(string panelName)
        {
            EnterBrewing();
            var before = JsonUtility.ToJson(flow.Snapshot);
            var count = commands.Count;
            Node<Button>("ServicePanel/InfoButton").onClick.Invoke();
            var info = Node<RectTransform>("InfoPanel");
            Assert.That(info.gameObject.activeInHierarchy, Is.True);
            Assert.That(view.AnchorTitleText.transform.IsChildOf(info), Is.True,
                "historical context must be a child of the information modal");
            if (panelName != "InfoPanel") view.OpenSettings();
            if (panelName == "CabinetPanel" || panelName == "StoryPanel")
            {
                view.ShowMenu(true);
                view.OpenCabinet(Day1CabinetEntry.Menu, Array.Empty<RecipeCardViewData>());
            }
            if (panelName == "StoryPanel") view.OpenStoryRecap(Array.Empty<Day1StoryRow>());
            Render();
            var panel = Node<RectTransform>(panelName);
            foreach (var name in new[] { "InfoPanel", "SettingsPanel", "CabinetPanel", "StoryPanel" })
                Assert.That(Node<RectTransform>(name).gameObject.activeSelf,
                    Is.EqualTo(name == panelName), name + " exclusivity");
            Assert.That(eventSystem.currentSelectedGameObject, Is.Not.Null,
                "eventSystem current=" + (EventSystem.current == eventSystem) + "; " +
                string.Join("; ", panel.GetComponentsInChildren<Selectable>(true).Select(control =>
                    control.name + " active=" + control.gameObject.activeInHierarchy +
                    " interactable=" + control.interactable + " allowed=" + control.IsInteractable() +
                    " groups=" + string.Join(",", control.GetComponentsInParent<CanvasGroup>(true)
                        .Select(group => group.name + "=" + group.interactable)))));
            Assert.That(eventSystem.currentSelectedGameObject.transform.IsChildOf(panel), Is.True);
            var baseButton = Node<Button>("TeaPanel/BaseRow/Base:black");
            view.AdvanceButton.onClick.Invoke();
            baseButton.onClick.Invoke();
            Node<Button>("TeaPanel/BrewConfirm").onClick.Invoke();
            Assert.That(commands.Count, Is.EqualTo(count));
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
            AssertDraft("white", "osmanthus", 80, 60, "");
            Assert.That(baseButton.navigation.mode, Is.EqualTo(Navigation.Mode.None));
            Assert.That(view.AdvanceButton.navigation.mode, Is.EqualTo(Navigation.Mode.None));
            foreach (var selectable in panel.GetComponentsInChildren<Selectable>())
            {
                if (!selectable.IsInteractable()) continue;
                foreach (var neighbor in new[] { selectable.FindSelectableOnUp(),
                    selectable.FindSelectableOnDown(), selectable.FindSelectableOnLeft(),
                    selectable.FindSelectableOnRight() })
                    if (neighbor != null)
                        Assert.That(neighbor.transform.IsChildOf(panel), Is.True,
                            "modal navigation must not focus an underlying control");
            }
            if (panelName == "InfoPanel")
            {
                Node<Button>("InfoPanel/CloseButton").onClick.Invoke();
                Assert.That(info.gameObject.activeSelf, Is.False);
                baseButton.onClick.Invoke();
                Assert.That(SelectedId("SelectedBaseId", "selectedBase"), Is.EqualTo("black"));
            }
        }

        [Test]
        public void MenuRoundtrip_RetainsTeaAndJournalDrafts()
        {
            EnterBrewing();
            ChangeDraft();
            view.JournalInput.text = "菜单往返草稿";
            var before = JsonUtility.ToJson(flow.Snapshot);
            view.MenuOpenRequested += () => view.ShowMenu(true);
            view.TopMenuButton.onClick.Invoke();
            Assert.That(view.MenuVisible, Is.True);
            view.ContinueButton.onClick.Invoke();
            Assert.That(view.MenuVisible, Is.False);
            AssertDraft("black", "honey", 90, 30, "菜单往返草稿");
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }

        [Test]
        public void ResetSessionDrafts_RestoresUnchangedDefaultsAndClearsJournalWithoutDispatch()
        {
            EnterBrewing();
            ChangeDraft();
            view.JournalInput.text = "待重置草稿";
            var before = JsonUtility.ToJson(flow.Snapshot);
            var count = commands.Count;
            var reset = typeof(Day1View).GetMethod("ResetSessionDrafts",
                BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            Assert.That(reset, Is.Not.Null, "Day1View must expose public ResetSessionDrafts()");
            reset.Invoke(view, null);
            AssertDraft("white", "osmanthus", 80, 60, "");
            Assert.That(commands.Count, Is.EqualTo(count));
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }

        [Test]
        public void Feedback_DetailsStartCollapsed_AndToggleWithoutStateChanges()
        {
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), Day1Fixtures.CreateFeedbackSnapshot());
            Render();
            var texts = new[] { view.FeedbackGradeText, view.FeedbackTeaText,
                view.FeedbackDetailText };
            foreach (var text in texts)
            {
                Assert.That(text.text, Is.Not.Empty);
                Assert.That(text.gameObject.activeInHierarchy, Is.False);
            }
            Assert.That(view.FeedbackTitleText.gameObject.activeInHierarchy, Is.True);
            var before = JsonUtility.ToJson(flow.Snapshot);
            var details = Node<Button>("FeedbackPanel/DetailsButton");
            details.onClick.Invoke();
            foreach (var text in texts) Assert.That(text.gameObject.activeInHierarchy, Is.True);
            Render();
            foreach (var text in texts) Assert.That(text.gameObject.activeInHierarchy, Is.True);
            details.onClick.Invoke();
            foreach (var text in texts) Assert.That(text.gameObject.activeInHierarchy, Is.False);
            Assert.That(commands, Is.Empty);
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }

        private void OnCommand(Day1Command command)
        {
            commands.Add(command);
            var result = flow.Dispatch(command);
            if (!result.Accepted) view.ShowNotice(result.Message);
            Render();
        }

        private void Render() => view.Render(flow.Snapshot, content);

        private void Observe()
        {
            view.ObserveButton.onClick.Invoke();
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Observation));
            view.AdvanceButton.onClick.Invoke();
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
        }

        private void Converse()
        {
            view.ConversationButton.onClick.Invoke();
            for (var index = 0; index < 3; index++) view.AdvanceButton.onClick.Invoke();
            view.ChoiceButtons[0].onClick.Invoke();
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            Assert.That(flow.Snapshot.ConversationResolved, Is.True);
        }

        private void EnterBrewing()
        {
            Observe();
            Converse();
            view.BrewButton.onClick.Invoke();
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));
        }

        private void ChangeDraft()
        {
            Node<Button>("TeaPanel/BaseRow/Base:black").onClick.Invoke();
            Node<Button>("TeaPanel/AddonRow/Addon:honey").onClick.Invoke();
            Node<Button>("TeaPanel/TemperatureRow/Temperature:90").onClick.Invoke();
            Node<Button>("TeaPanel/SteepRow/Steep:30").onClick.Invoke();
        }

        private T Node<T>(string path) where T : Component
        {
            var node = view.transform.Find(path);
            Assert.That(node, Is.Not.Null, "required view node: " + path);
            var component = node.GetComponent<T>();
            Assert.That(component, Is.Not.Null, "required component on " + path);
            return component;
        }

        private string SelectedId(string propertyName, string fieldName)
        {
            var property = typeof(Day1View).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            if (property != null) return (string)property.GetValue(view);
            var field = typeof(Day1View).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(field, Is.Not.Null, "required existing draft field: " + fieldName);
            return (string)field.GetValue(view);
        }

        private void AssertDraft(string baseId, string addonId, int temperature, int steep, string journal)
        {
            Assert.That(SelectedId("SelectedBaseId", "selectedBase"), Is.EqualTo(baseId));
            Assert.That(SelectedId("SelectedAddonId", "selectedAddon"), Is.EqualTo(addonId));
            Assert.That(view.SelectedTemperature, Is.EqualTo(temperature));
            Assert.That(view.SelectedSteepSeconds, Is.EqualTo(steep));
            Assert.That(view.JournalInput.text, Is.EqualTo(journal));
        }
    }
}
