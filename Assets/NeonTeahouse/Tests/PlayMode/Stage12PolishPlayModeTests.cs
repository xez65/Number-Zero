using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Audio;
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
    public sealed class Stage12PolishPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelected;
        private Day1View view;
        private Day1Content content;
        private FormalUtilityPage menuPage, settingsPage;
        private FormalServicePage servicePage;
        private TeaGuidancePanel teaGuidancePrefab;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousEvents = EventSystem.current;
            previousSelected = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            events = new GameObject("Stage12 polish events", typeof(EventSystem), typeof(StandaloneInputModule));
            EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Stage12 polish canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = canvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 2200;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvas.transform);
            content = Day1ContentLoader.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/day1.json")));
            view.ConfigureTeaGuidance(TeaCatalog.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/tea.json"))));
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

        private void InstallFormalUtilityPages()
        {
            var menuPrefab = Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage");
            var settingsPrefab = Resources.Load<FormalUtilityPage>("UI/Production/FormalSettingsPage");
            Assert.That(menuPrefab, Is.Not.Null);
            Assert.That(settingsPrefab, Is.Not.Null);
            menuPage = Object.Instantiate(menuPrefab, view.MenuPanel.transform, false);
            settingsPage = Object.Instantiate(settingsPrefab, view.SettingsPanel.transform, false);
            view.RefreshFormalUtilityPages();
            view.ApplySettings(new Day1Settings());
        }

        [UnityTest]
        public IEnumerator MenuQuitSlotAndDisplaySettings_AreAdoptedWithoutOverlapAndMenuDefaultsFocus()
        {
            InstallFormalUtilityPages();
            view.ShowMenu(false);
            yield return Settle();

            Assert.That(view.MenuQuitButton, Is.Not.Null);
            Assert.That(view.MenuQuitButton.transform.IsChildOf(menuPage.transform), Is.True);
            Assert.That(view.MenuQuitButton.GetComponentInChildren<Text>().text, Is.EqualTo(Day1View.MenuQuitLabel));
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(view.NewGameButton.gameObject));

            view.ShowMenu(true);
            yield return Settle();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(view.ContinueButton.gameObject));

            view.OpenSettings();
            yield return Settle();
            Canvas.ForceUpdateCanvases();

            var displayControls = new Selectable[]
            {
                view.DisplayModeExclusiveButton,
                view.DisplayModeBorderlessButton,
                view.DisplayModeWindowedButton,
                view.ScaleModeFillButton,
                view.ScaleModePixelButton,
                view.TextSpeedButton
            };
            foreach (var button in displayControls)
            {
                Assert.That(button, Is.Not.Null);
                Assert.That(button.transform.IsChildOf(settingsPage.transform), Is.True);
                Assert.That(button.gameObject.activeInHierarchy, Is.True);
                Assert.That(button.GetComponentInChildren<Text>().fontSize, Is.EqualTo(12));
                AssertReachable(button);
            }

            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return Settle();
            Assert.That(view.SettingsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator AudioSettingsSliders_HaveFillAndCenteredHandleAndDisplayModeCyclesText()
        {
            InstallFormalUtilityPages();
            var font = settingsPage.theme.font;
            var service = new AudioPreferencesService(new MemoryAudioStore());
            service.Initialize(0.6f);
            var audio = AudioSettingsPanel.Create(view.SettingsPanel.transform, font, service, _ => { });
            view.RefreshFormalUtilityPages();
            view.OpenSettings();
            yield return Settle();

            var sliders = audio.GetComponentsInChildren<Slider>(true);
            Assert.That(sliders.Length, Is.EqualTo(4));
            foreach (var slider in sliders)
            {
                Assert.That(slider.fillRect, Is.Not.Null);
                Assert.That(slider.handleRect, Is.Not.Null);
                var sliderRect = Bounds((RectTransform)slider.transform);
                var handleRect = Bounds(slider.handleRect);
                Assert.That(handleRect.yMin, Is.GreaterThanOrEqualTo(sliderRect.yMin - 1f), slider.name);
                Assert.That(handleRect.yMax, Is.LessThanOrEqualTo(sliderRect.yMax + 1f), slider.name);
            }

            view.ApplyDisplayPreferences(new DisplayPreferences { WindowMode = DisplayWindowMode.ExclusiveFullScreen, fillScreen = true, Preset = TextSpeedPreset.Fast });
            Assert.That(view.DisplayModeExclusiveButton.GetComponentInChildren<Text>().text, Is.EqualTo("全屏"));
            Assert.That(view.DisplayModeBorderlessButton.GetComponentInChildren<Text>().text, Is.EqualTo("全屏窗口"));
            Assert.That(view.DisplayModeWindowedButton.GetComponentInChildren<Text>().text, Is.EqualTo("窗口"));
            Assert.That(view.DisplayModeExclusiveButton.GetComponentInChildren<FormalPixelBorder>(true).marked, Is.True);
            Assert.That(view.DisplayModeBorderlessButton.GetComponentInChildren<FormalPixelBorder>(true).marked, Is.False);
            Assert.That(view.DisplayModeWindowedButton.GetComponentInChildren<FormalPixelBorder>(true).marked, Is.False);
            Assert.That(view.ScaleModeFillButton.GetComponentInChildren<Text>().text, Is.EqualTo("铺满画面"));
            Assert.That(view.ScaleModePixelButton.GetComponentInChildren<Text>().text, Is.EqualTo("原比例像素"));
            Assert.That(view.ScaleModeFillButton.GetComponentInChildren<FormalPixelBorder>(true).marked, Is.True);
            Assert.That(view.ScaleModePixelButton.GetComponentInChildren<FormalPixelBorder>(true).marked, Is.False);
            Assert.That(view.TextSpeedButton.GetComponentInChildren<Text>().text, Is.EqualTo("快"));
        }

        [UnityTest]
        public IEnumerator BrewingFocus_StartsOnLiveTeaControlAndRetainsFocusAfterStopTeaInfusion()
        {
            var servicePrefab = Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath);
            Assert.That(servicePrefab, Is.Not.Null);
            servicePage = Object.Instantiate(servicePrefab, view.transform, false);
            view.CloseMenu();
            yield return Settle();

            var ready = new Day1Snapshot
            {
                phase = Day1Phase.Ready,
                observed = true,
                conversationResolved = true
            };
            view.Render(ready, content);
            yield return Settle();

            Assert.That(view.PreparationActionButton.GetComponentInChildren<Text>().text, Is.EqualTo("进入备茶"),
                "Non-brewing formal service should not duplicate the action bar's exact Start Brewing label.");

            var brewingPreparing = new Day1Snapshot
            {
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
            view.Render(brewingPreparing, content);
            yield return Settle();

            var selected = EventSystem.current.currentSelectedGameObject;
            Assert.That(selected, Is.Not.Null, "Entering Brewing must place keyboard focus onto an active tea control.");
            Assert.That(selected.GetComponent<Selectable>()?.IsInteractable(), Is.True);

            var brewingSteeping = new Day1Snapshot
            {
                phase = Day1Phase.Brewing,
                observed = true,
                conversationResolved = true,
                teaPreparation = new TeaPreparationData
                {
                    version = 1,
                    stage = TeaPreparationStage.Steeping,
                    baseId = "white",
                    addonId = "osmanthus",
                    temperature = 80,
                    elapsedSeconds = 1.5f,
                    animationSeconds = 4f
                }
            };
            view.Render(brewingSteeping, content);
            yield return Settle();

            var invokedStop = false;
            view.CommandRequested += cmd => { if (cmd.Type == Day1CommandType.PrepareTea && cmd.TeaAction == "stop") invokedStop = true; };
            var stopped = view.StopTeaInfusion();
            Assert.That(stopped, Is.True);
            Assert.That(invokedStop, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(view.PreparationActionButton.gameObject));
        }

        [UnityTest]
        public IEnumerator TeaGuidance_ModalNavDoesNotWrapAndEscapeTogglesMenu()
        {
            teaGuidancePrefab = Resources.Load<TeaGuidancePanel>("UI/Production/TeaGuidancePanel");
            Assert.That(teaGuidancePrefab, Is.Not.Null);
            var infoTransform = view.transform.Find("InfoPanel");
            Assert.That(infoTransform, Is.Not.Null);
            Object.Instantiate(teaGuidancePrefab, infoTransform, false);

            var menuOpened = 0;
            view.MenuOpenRequested += () => menuOpened++;
            view.CloseMenu();
            view.Render(new Day1Snapshot
            {
                phase = Day1Phase.Ready,
                observed = true,
                conversationResolved = true
            }, content);
            yield return Settle();

            view.OpenTeaGuidance(TeaGuidancePage.CurrentStep);
            yield return Settle();
            Assert.That(view.TeaGuidance, Is.Not.Null);
            var closeButton = infoTransform.GetComponentInChildren<Button>(true);
            Assert.That(closeButton, Is.Not.Null);
            Assert.That(closeButton.navigation.selectOnUp, Is.Null, "Top-most modal button must not wrap vertically.");
            Assert.That(view.TeaGuidance.tabs[0].navigation.selectOnLeft, Is.Null, "Left edge tab must not wrap horizontally.");
            Assert.That(view.TeaGuidance.tabs[0].navigation.selectOnRight, Is.SameAs(view.TeaGuidance.tabs[1]));
            Assert.That(view.TeaGuidance.tabs[1].navigation.selectOnRight, Is.SameAs(view.TeaGuidance.tabs[2]));

            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return Settle();
            Assert.That(infoTransform.gameObject.activeSelf, Is.False);

            Assert.That(view.HandleEscapeKey(), Is.True);
            Assert.That(menuOpened, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator InstantTextSpeed_CompletesDialogueRevealImmediately()
        {
            view.CloseMenu();
            view.ConfigureTextSpeed(TextSpeedPreset.Instant);
            view.EnableDialogueReveal(true);
            view.Render(new Day1Snapshot { phase = Day1Phase.Conversation, observed = true }, content);
            yield return null;
            Assert.That(view.DialogueRevealState.IsComplete, Is.True);
        }

        private IEnumerator Settle()
        {
            yield return null;
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        private static Rect Bounds(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static void AssertReachable(Selectable control)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)control.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), control.name);
            Assert.That(hits[0].gameObject == control.gameObject || hits[0].gameObject.transform.IsChildOf(control.transform),
                Is.True, control.name + " covered by " + hits[0].gameObject.name);
        }

        private sealed class MemoryAudioStore : IAudioPreferencesStore
        {
            private AudioPreferences saved;
            public AudioPreferencesLoadStatus Load(out AudioPreferences value, out string error)
            {
                value = saved?.Clone();
                error = null;
                return value == null ? AudioPreferencesLoadStatus.Missing : AudioPreferencesLoadStatus.Loaded;
            }
            public void Save(AudioPreferences value) => saved = value.Clone();
        }
    }
}
