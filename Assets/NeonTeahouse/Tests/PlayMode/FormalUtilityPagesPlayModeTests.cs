#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Audio;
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
    public sealed class FormalUtilityPagesPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelected;
        private Day1View view;
        private Day1Content content;
        private FormalUtilityPage menu, settings;
        private bool previousReduced;

        [UnitySetUp] public IEnumerator SetUp()
        {
            previousEvents = EventSystem.current;
            previousSelected = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            previousReduced = GuiMotionPreferences.ReducedMotion;
            events = new GameObject("Utility page events", typeof(EventSystem)); EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Utility page canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = canvas.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 2000;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvas.transform);
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            yield return Settle();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (canvas != null) Object.Destroy(canvas);
            if (events != null) Object.Destroy(events);
            yield return Settle();
            GuiMotionPreferences.SetReducedMotion(previousReduced);
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            { EventSystem.current = previousEvents; previousEvents.SetSelectedGameObject(previousSelected); }
        }

        private void Install()
        {
            var menuPrefab = Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage");
            var settingsPrefab = Resources.Load<FormalUtilityPage>("UI/Production/FormalSettingsPage");
            Assert.That(menuPrefab, Is.Not.Null, "Run ProductionUtilityPagesBuilder.Build before this suite.");
            Assert.That(settingsPrefab, Is.Not.Null);
            menu = Object.Instantiate(menuPrefab, view.MenuPanel.transform, false);
            settings = Object.Instantiate(settingsPrefab, view.SettingsPanel.transform, false);
            view.RefreshFormalUtilityPages();
            view.ConfigurePageArt(AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset"));
            view.ApplySettings(new Day1Settings());
            view.RefreshFormalUtilityPages();
        }

        [UnityTest] public IEnumerator ResourcesAloneDoNotMigrateAnUninstalledView()
        {
            Assert.That(Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage"), Is.Not.Null);
            view.ApplyImportedPageArt(); view.ShowMenu(false); view.OpenSettings(); view.CloseSettings();
            yield return Settle();
            Assert.That(view.FormalMenuPage, Is.Null);
            Assert.That(view.FormalSettingsPage, Is.Null);
            Assert.That(view.NewGameButton.transform.parent.name, Is.EqualTo("MenuHeroPanel"));
        }

        [UnityTest] public IEnumerator ExistingMenuButtonsKeepOneHandlerAndLegacyDecorationsStayHidden()
        {
            var originals = new[] { view.NewGameButton, view.ContinueButton, view.MenuStoryButton, view.MenuCabinetButton, view.MenuSettingsButton };
            var newGames = 0; var continues = 0;
            view.NewGameRequested += () => newGames++;
            view.ContinueRequested += () => continues++;
            Install(); view.ShowMenu(true); yield return Settle();
            for (var repeat = 0; repeat < 3; repeat++)
            {
                view.CloseMenu(); view.ShowMenu(true); view.ApplyImportedPageArt();
                yield return Settle();
                foreach (var button in originals)
                {
                    Assert.That(button.transform.IsChildOf(menu.transform), Is.True);
                    Assert.That(button.GetComponent<Image>().overrideSprite, Is.Null, "Legacy SpriteSwap must not tint a stale sprite.");
                    AssertReachable(button);
                }
                Click(view.NewGameButton); Click(view.ContinueButton);
                Assert.That(newGames, Is.EqualTo(repeat + 1)); Assert.That(continues, Is.EqualTo(repeat + 1));
                Assert.That(view.MenuPanel.transform.Find("MenuHeroPanel").gameObject.activeSelf, Is.False);
            }
            Assert.That(view.NewGameButton, Is.SameAs(originals[0]));
            view.ShowMenu(false); yield return Settle();
            Assert.That(view.ContinueButton.IsInteractable(), Is.False);
            Assert.That(view.MenuSaveHintText.text, Is.EqualTo(Day1View.MenuSaveHintAbsentText));
            Click(view.MenuSettingsButton); yield return Settle();
            Assert.That(view.SettingsVisible, Is.True);
            Assert.That(view.FormalSettingsPage, Is.SameAs(settings));
            view.NewGameButton.onClick.Invoke();
            Assert.That(newGames, Is.EqualTo(3), "The original menu event remains protected by the settings modal.");
        }

        [UnityTest] public IEnumerator SettingsKeepOriginalTogglesModesAndConfirmationText()
        {
            var autoSave = view.AutoSaveToggle; var tips = view.TipsToggle;
            var settingsChanges = 0; view.SettingsChanged += _ => settingsChanges++;
            Install(); view.OpenSettings(); yield return Settle();
            Assert.That(view.AutoSaveToggle, Is.SameAs(autoSave)); Assert.That(view.TipsToggle, Is.SameAs(tips));
            autoSave.isOn = false; tips.isOn = false;
            Assert.That(view.CurrentSettings.AutoSave, Is.False); Assert.That(view.CurrentSettings.Tips, Is.False);
            Assert.That(settingsChanges, Is.EqualTo(2));
            var modes = settings.GetComponentsInChildren<Button>(true).Where(x => x.name.StartsWith("PresenterMode:")).ToArray();
            Assert.That(modes.Length, Is.EqualTo(3));
            Click(modes.Single(x => x.name.EndsWith("StaticOnly"))); yield return Settle();
            Assert.That(view.CurrentSettings.PresenterMode, Is.EqualTo(PresenterMode.StaticOnly));
            view.SetClearSaveArmed(true);
            Assert.That(view.ClearSaveButton.GetComponentInChildren<Text>().text, Is.EqualTo(Day1View.ClearSaveConfirmLabel));
            var label = view.ClearSaveButton.GetComponentInChildren<Text>();
            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1));
            var oldReduced = GuiMotionPreferences.ReducedMotion;
            view.ReducedMotionToggle.isOn = !oldReduced;
            Assert.That(GuiMotionPreferences.ReducedMotion, Is.EqualTo(!oldReduced));
            Click(view.SettingsCloseButton); yield return Settle();
            Assert.That(view.SettingsVisible, Is.False);
            Assert.That(view.ClearSaveButton.GetComponentInChildren<Text>().text, Is.EqualTo(Day1View.ClearSaveLabel));
        }

        [UnityTest] public IEnumerator FourDeviceVolumesRetainTheirControllerAndFlushOnSettingsClose()
        {
            Install();
            var store = new MemoryStore(); var service = new AudioPreferencesService(store); service.Initialize(.4f);
            var audio = AudioSettingsPanel.Create(view.SettingsPanel.transform, settings.theme.font, service, _ => { });
            var sliders = Enumerable.Range(0, 4).Select(i => audio.transform.Find("AudioSlider" + i).GetComponent<Slider>()).ToArray();
            view.RefreshFormalUtilityPages(); view.OpenSettings(); yield return Settle();
            Assert.That(audio.transform.parent, Is.SameAs(settings.audioArea));
            Assert.That(audio.GetComponentsInChildren<Slider>().Length, Is.EqualTo(4));
            Assert.That(view.VolumeSlider.gameObject.activeInHierarchy, Is.False);
            for (var i = 0; i < 4; i++)
            {
                Assert.That(audio.transform.Find("AudioSlider" + i).GetComponent<Slider>(), Is.SameAs(sliders[i]));
                sliders[i].value = .1f * (i + 1);
                AssertReachable(sliders[i]);
            }
            Assert.That(service.Current.master, Is.EqualTo(.1f).Within(.00001));
            Assert.That(service.Current.music, Is.EqualTo(.2f).Within(.00001));
            Assert.That(service.Current.sfx, Is.EqualTo(.3f).Within(.00001));
            Assert.That(service.Current.ambience, Is.EqualTo(.3f).Within(.00001));
            Assert.That(service.Current.voice, Is.EqualTo(.4f).Within(.00001));
            Click(audio.transform.Find("AudioBackgroundMute").GetComponent<Button>());
            Assert.That(service.Current.muteInBackground, Is.False);
            Assert.That(store.Writes, Is.EqualTo(1));
            view.CloseSettings(); yield return Settle();
            Assert.That(store.Writes, Is.EqualTo(2));
            Assert.That(store.Saved.sfx, Is.EqualTo(.3f).Within(.00001));
            Assert.That(store.Saved.ambience, Is.EqualTo(.3f).Within(.00001));
            Assert.That(store.Saved.voice, Is.EqualTo(.4f).Within(.00001));
            view.OpenSettings(); yield return Settle();
            Assert.That(store.Writes, Is.EqualTo(2));
            Assert.That(sliders[0].value, Is.EqualTo(.1f).Within(.00001));
        }

        [UnityTest] public IEnumerator EditableSlotsSurviveRenderAndEveryControlFitsWithoutOverlap()
        {
            Install(); view.ShowMenu(true); yield return Settle();
            var slot = menu.Find("newGame").rect; slot.anchoredPosition += new Vector2(-2, 1);
            var edited = slot.anchoredPosition;
            for (var i = 0; i < 4; i++) { view.Render(new Day1Snapshot { phase = Day1Phase.Ready }, content); view.ApplyImportedPageArt(); }
            Assert.That(slot.anchoredPosition, Is.EqualTo(edited));
            Assert.That(view.NewGameButton.GetComponent<RectTransform>().anchorMax, Is.EqualTo(Vector2.one));
            view.OpenSettings(); yield return Settle();
            Canvas.ForceUpdateCanvases();
            var controls = settings.GetComponentsInChildren<Selectable>().Where(x => x.gameObject.activeInHierarchy).ToArray();
            for (var i = 0; i < controls.Length; i++)
            {
                var bounds = Bounds((RectTransform)controls[i].transform);
                Assert.That(Bounds((RectTransform)settings.transform).Contains(bounds.min), Is.True, controls[i].name);
                Assert.That(Bounds((RectTransform)settings.transform).Contains(bounds.max), Is.True, controls[i].name);
                AssertReachable(controls[i]);
                for (var j = i + 1; j < controls.Length; j++)
                    Assert.That(bounds.Overlaps(Bounds((RectTransform)controls[j].transform)), Is.False, controls[i].name + "/" + controls[j].name);
            }
            foreach (var text in settings.GetComponentsInChildren<Text>())
                Assert.That(text.fontSize, Is.InRange(12, 16), text.name);
            Assert.That(view.SettingsPanel.GetComponent<Image>().color.a, Is.EqualTo(1));
        }

        private IEnumerator Settle()
        {
            // The same suite runs both before and after the independent transition rollout.
            // Preserve real raycasts and persistence counts; wait for the presentation boundary.
            yield return null;
            var property = typeof(Day1View).GetProperty("ScreenTransitionBlocked");
            if (property == null || view == null) yield break;
            var deadline = Time.realtimeSinceStartup + 2;
            while (view != null && (bool)property.GetValue(view) && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (view != null) Assert.That((bool)property.GetValue(view), Is.False, "Page transition did not settle.");
        }

        private sealed class MemoryStore : IAudioPreferencesStore
        {
            public AudioPreferences Saved;
            public int Writes;
            public AudioPreferencesLoadStatus Load(out AudioPreferences value, out string error)
            { value = Saved?.Clone(); error = null; return value == null ? AudioPreferencesLoadStatus.Missing : AudioPreferencesLoadStatus.Loaded; }
            public void Save(AudioPreferences value) { Saved = value.Clone(); Writes++; }
        }

        private static Rect Bounds(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
        private static void AssertReachable(Selectable control)
        {
            Canvas.ForceUpdateCanvases();
            var rect = control is Slider slider ? slider.handleRect : (RectTransform)control.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), control.name);
            Assert.That(hits[0].gameObject == control.gameObject || hits[0].gameObject.transform.IsChildOf(control.transform), Is.True,
                control.name + " covered by " + hits[0].gameObject.name);
        }
        private static void Click(Button button)
        {
            AssertReachable(button);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }
    }
}
#endif
