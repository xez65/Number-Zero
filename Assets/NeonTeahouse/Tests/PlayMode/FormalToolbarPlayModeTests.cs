#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class FormalToolbarPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelection;
        private Day1View view;
        private FormalServicePage page;
        private Day1Content content;
        private Day1Snapshot ready;
        private Button[] buttons;
        private readonly List<ControlState> original = new List<ControlState>();
        private TextState originalStatus;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousEvents = EventSystem.current;
            previousSelection = previousEvents != null ? previousEvents.currentSelectedGameObject : null;
            events = new GameObject("Toolbar test events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Toolbar test canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; canvas.GetComponent<Canvas>().sortingOrder = 2000;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvas.transform); view.CloseMenu();
            buttons = new[] { view.TopMenuButton, view.TopSaveButton, view.TopResetButton, view.SettingsButton };
            var prefab = Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.toolbarBounds, Is.Not.Null, "Run ProductionServiceToolbarBuilder.UpgradePrefab first.");
            Assert.That(prefab.saveStatusBounds, Is.Not.Null);
            page = Object.Instantiate(prefab, view.transform, false);
            typeof(Day1View).GetField("formalServicePage", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, page);
            typeof(Day1View).GetMethod("PrepareFormalServiceBindingsBeforeWire", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            content = Day1ContentLoader.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/day1.json")));
            view.Render(new Day1Snapshot { phase = Day1Phase.Intro }, content);
            original.Clear(); foreach (var button in buttons) original.Add(new ControlState(button));
            originalStatus = new TextState(view.SaveStateText);
            ready = new Day1Snapshot { phase = Day1Phase.Ready };
            view.Render(ready, content);
            yield return Settle();
        }

        private IEnumerator Settle()
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (canvas != null) Object.Destroy(canvas);
            if (events != null) Object.Destroy(events);
            yield return null;
            if (previousEvents != null) { EventSystem.current = previousEvents; previousEvents.SetSelectedGameObject(previousSelection); }
        }

        [UnityTest]
        public IEnumerator AllFourOriginalButtonsAreReachableAndKeepExactlyOneOriginalAction()
        {
            var menus = 0; var saves = 0; var resets = 0;
            view.MenuOpenRequested += () => menus++;
            view.ManualSaveRequested += () => saves++;
            view.ResetRequested += () => resets++;
            for (var repeat = 0; repeat < 4; repeat++) view.Render(ready, content);
            foreach (var button in buttons)
            {
                Assert.That(button.transform.parent, Is.SameAs(page.toolbarBounds));
                Assert.That(button.GetComponentInChildren<Text>().fontSize, Is.EqualTo(12));
                AssertReachable(button);
            }
            Assert.That(page.header.GetComponent<Image>().raycastTarget, Is.False);
            var heading = Bounds((RectTransform)page.header.transform);
            foreach (var button in buttons) Assert.That(heading.Overlaps(Bounds((RectTransform)button.transform)), Is.False, button.name);
            for (var a = 0; a < buttons.Length; a++)
            for (var b = a + 1; b < buttons.Length; b++)
                Assert.That(Bounds((RectTransform)buttons[a].transform).Overlaps(Bounds((RectTransform)buttons[b].transform)), Is.False);
            buttons[0].onClick.Invoke(); buttons[1].onClick.Invoke(); buttons[2].onClick.Invoke();
            Assert.That(menus, Is.EqualTo(1)); Assert.That(saves, Is.EqualTo(1)); Assert.That(resets, Is.EqualTo(1));
            buttons[3].onClick.Invoke(); yield return Settle();
            Assert.That(view.SettingsVisible, Is.True);
            buttons[0].onClick.Invoke(); buttons[1].onClick.Invoke(); buttons[2].onClick.Invoke();
            Assert.That(menus, Is.EqualTo(1)); Assert.That(saves, Is.EqualTo(1)); Assert.That(resets, Is.EqualTo(1));
            view.CloseSettings(); yield return Settle();
            foreach (var button in buttons) AssertReachable(button);
        }

        [UnityTest]
        public IEnumerator MemoryAndSettingsRoundTripsRestoreLegacyGeometryAndKeepNewSaveText()
        {
            var story = FourDayNarrativeContent.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/four-day-narrative.json")));
            story.Attach(content, 1);
            page.toolbarBounds.anchoredPosition += new Vector2(-2, -1);
            var editedToolbar = page.toolbarBounds.anchoredPosition;
            view.OpenSettings(); view.CloseSettings();
            var sequence = story.sequences.First(s => s.nodes.Any(n => (n.context ?? "").StartsWith("过去")));
            var node = sequence.nodes.First(n => (n.context ?? "").StartsWith("过去"));
            view.Render(new Day1Snapshot { phase = Day1Phase.Narrative,
                narrativeCursor = new NarrativeCursor { sequenceId = sequence.id, nodeId = node.id } }, content);
            Assert.That(view.FormalServiceActive, Is.False);
            Assert.That(buttons.All(button => !button.transform.IsChildOf(page.transform)), Is.True);
            // Returning to a legacy non-narrative phase also removes its own memory typography.
            view.Render(new Day1Snapshot { phase = Day1Phase.Intro }, content);
            view.SetSaveState(Day1SaveState.Saved);
            yield return null;
            foreach (var saved in original) saved.AssertRestored();
            originalStatus.AssertRestored();
            Assert.That(view.SaveStateText.text, Is.EqualTo(Day1View.SaveStateSavedText));
            view.Render(ready, content); yield return Settle();
            Assert.That(page.toolbarBounds.anchoredPosition, Is.EqualTo(editedToolbar));
            foreach (var button in buttons) AssertReachable(button);
            view.Render(new Day1Snapshot { phase = Day1Phase.Intro }, content); yield return Settle();
            foreach (var saved in original) saved.AssertRestored();
        }

        [UnityTest]
        public IEnumerator EditableBoundsKeepIntegralButtonEdgesWithoutCoveringStatusOrTask()
        {
            page.toolbarBounds.sizeDelta = new Vector2(197, 26);
            view.Render(ready, content); yield return null;
            foreach (var button in buttons)
            {
                var rect = (RectTransform)button.transform;
                Assert.That(rect.anchoredPosition.x, Is.EqualTo(Mathf.Round(rect.anchoredPosition.x)));
                Assert.That(rect.sizeDelta.x, Is.EqualTo(Mathf.Round(rect.sizeDelta.x)));
                AssertReachable(button);
            }
            // Use the shipped default for the exact separation assertions.
            page.toolbarBounds.sizeDelta = new Vector2(196, 24); view.Render(ready, content); yield return null;
            Assert.That(Bounds(page.toolbarBounds).Overlaps(Bounds(page.task.rectTransform)), Is.False);
            Assert.That(Bounds(page.task.rectTransform).Overlaps(Bounds((RectTransform)page.teaPanel.transform)), Is.False);
            Assert.That(Bounds(page.saveStatusBounds).Overlaps(Bounds(page.subtitle.rectTransform)), Is.False);
        }

        private static Rect Bounds(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners.Min(p => p.x), corners.Min(p => p.y), corners.Max(p => p.x), corners.Max(p => p.y));
        }
        private static void AssertReachable(Button button)
        {
            Canvas.ForceUpdateCanvases();
            Assert.That(button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, button.name);
            var rect = (RectTransform)button.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.That(hits, Is.Not.Empty, button.name);
            Assert.That(hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform),
                Is.True, button.name + " is covered by " + hits[0].gameObject.name);
        }
        private sealed class TextState
        {
            private readonly Text text;
            private readonly Transform parent;
            private readonly int sibling;
            private readonly Vector2 anchorMin, anchorMax, pivot, position, size;
            private readonly Font font;
            private readonly int fontSize;
            private readonly Color color;
            public TextState(Text target)
            {
                text = target; parent = target.transform.parent; sibling = target.transform.GetSiblingIndex(); var rect = target.rectTransform;
                anchorMin = rect.anchorMin; anchorMax = rect.anchorMax; pivot = rect.pivot; position = rect.anchoredPosition; size = rect.sizeDelta;
                font = target.font; fontSize = target.fontSize; color = target.color;
            }
            public void AssertRestored()
            {
                var rect = text.rectTransform;
                Assert.That(text.transform.parent, Is.SameAs(parent), text.name);
                Assert.That(text.transform.GetSiblingIndex(), Is.EqualTo(sibling), text.name);
                Assert.That(rect.anchorMin, Is.EqualTo(anchorMin)); Assert.That(rect.anchorMax, Is.EqualTo(anchorMax));
                Assert.That(rect.pivot, Is.EqualTo(pivot)); Assert.That(rect.anchoredPosition, Is.EqualTo(position)); Assert.That(rect.sizeDelta, Is.EqualTo(size));
                Assert.That(text.font, Is.SameAs(font)); Assert.That(text.fontSize, Is.EqualTo(fontSize)); Assert.That(text.color, Is.EqualTo(color));
            }
        }
        private sealed class ControlState
        {
            private readonly Button button;
            private readonly Transform parent;
            private readonly int sibling;
            private readonly Vector2 anchorMin, anchorMax, pivot, position, size;
            private readonly Vector3 scale;
            private readonly TextState text;
            private readonly Sprite sprite;
            private readonly Color color;
            private readonly Selectable.Transition transition;
            public ControlState(Button target)
            {
                button = target; parent = target.transform.parent; sibling = target.transform.GetSiblingIndex(); var rect = (RectTransform)target.transform;
                anchorMin = rect.anchorMin; anchorMax = rect.anchorMax; pivot = rect.pivot; position = rect.anchoredPosition; size = rect.sizeDelta; scale = rect.localScale;
                text = new TextState(target.GetComponentInChildren<Text>());
                var image = target.GetComponent<Image>(); sprite = image.sprite; color = image.color; transition = target.transition;
            }
            public void AssertRestored()
            {
                var rect = (RectTransform)button.transform;
                Assert.That(button.transform.parent, Is.SameAs(parent), button.name);
                Assert.That(button.transform.GetSiblingIndex(), Is.EqualTo(sibling), button.name);
                Assert.That(rect.anchorMin, Is.EqualTo(anchorMin)); Assert.That(rect.anchorMax, Is.EqualTo(anchorMax));
                Assert.That(rect.pivot, Is.EqualTo(pivot)); Assert.That(rect.anchoredPosition, Is.EqualTo(position)); Assert.That(rect.sizeDelta, Is.EqualTo(size));
                Assert.That(rect.localScale, Is.EqualTo(scale)); text.AssertRestored();
                Assert.That(button.GetComponent<Image>().sprite, Is.SameAs(sprite)); Assert.That(button.GetComponent<Image>().color, Is.EqualTo(color));
                Assert.That(button.transition, Is.EqualTo(transition));
            }
        }
    }
}
#endif
