#if UNITY_EDITOR
using System.Collections;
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
    public sealed class FormalFrontHallAmbientAndBreathingPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelection;
        private bool previousReducedMotion;
        private Day1View view;
        private Day1Content content;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousReducedMotion = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false);
            previousEvents = EventSystem.current;
            previousSelection = previousEvents != null ? previousEvents.currentSelectedGameObject : null;

            events = new GameObject("Front hall ambient events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Front hall ambient canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            view = Day1View.Create(canvas.transform);
            var menuPrefab = Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage");
            var servicePrefab = Resources.Load<FormalServicePage>("UI/Production/FormalServicePage");
            Assert.That(menuPrefab, Is.Not.Null);
            Assert.That(servicePrefab, Is.Not.Null);
            Object.Instantiate(menuPrefab, view.MenuPanel.transform, false);
            Object.Instantiate(servicePrefab, view.transform, false);

            var catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            view.ConfigurePageArt(catalog);
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GuiMotionPreferences.SetReducedMotion(previousReducedMotion);
            if (canvas != null) Object.Destroy(canvas);
            if (events != null) Object.Destroy(events);
            yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            {
                EventSystem.current = previousEvents;
                previousEvents.SetSelectedGameObject(previousSelection);
            }
        }

        [UnityTest]
        public IEnumerator MainMenuAmbientStageLayersCorrectlyAnimatesAndFreezesUnderReducedMotion()
        {
            var state = new Day1Snapshot { day = 1, phase = Day1Phase.Ready };
            view.Render(state, content);
            view.ShowMenu(false);
            yield return null;
            Canvas.ForceUpdateCanvases();

            var menuPage = view.MenuPanel.GetComponentInChildren<FormalUtilityPage>(true);
            Assert.That(menuPage, Is.Not.Null);
            var loop = menuPage.GetComponent<FormalTeahouseAmbientLoop>();
            Assert.That(loop, Is.Not.Null, "MainMenu must have FormalTeahouseAmbientLoop installed.");
            Assert.That(loop.AmbientStage, Is.Not.Null);

            var bg = menuPage.transform.Find("Teahouse");
            var menuPanel = menuPage.transform.Find("MenuPanel");
            Assert.That(bg, Is.Not.Null);
            Assert.That(menuPanel, Is.Not.Null);
            Assert.That(loop.AmbientStage.GetSiblingIndex(), Is.EqualTo(bg.GetSiblingIndex() + 1));
            Assert.That(loop.AmbientStage.GetSiblingIndex(), Is.LessThan(menuPanel.GetSiblingIndex()));

            Assert.That(loop.AmbientStage.GetComponentsInChildren<Button>(true), Is.Empty);
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Selectable>(true), Is.Empty);
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Text>(true), Is.Empty);
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True);
            Assert.That(loop.OccluderImage.sprite, Is.Not.Null);
            Assert.That(loop.OccluderImage.enabled, Is.True);

            var t0 = loop.ElapsedTime;
            Assert.That(loop.LastRainMistVertexCount, Is.GreaterThan(200), "Rain and mist should populate smooth exterior quads.");
            Assert.That(loop.LastCounterVertexCount, Is.GreaterThan(100), "Stove firelight, kettle steam, and lantern glow should populate quads.");

            for (var i = 0; i < 8; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(loop.ElapsedTime, Is.GreaterThan(t0));

            GuiMotionPreferences.SetReducedMotion(true);
            yield return null;
            var frozenT = loop.ElapsedTime;
            for (var i = 0; i < 6; i++) yield return null;
            Assert.That(loop.ElapsedTime, Is.EqualTo(frozenT).Within(0.0001f));
            Assert.That(loop.IsFrozen, Is.True);
        }

        [UnityTest]
        public IEnumerator ServicePageAmbientAndCustomerPortraitBreathingAnimateCleanlyWithoutLayoutMutation()
        {
            var state = new Day1Snapshot
            {
                day = 1,
                phase = Day1Phase.Brewing,
                observed = true,
                conversationResolved = true,
                selectedBaseId = "longjing",
                selectedAddonId = "osmanthus",
                temperature = 80,
                steepSeconds = 0
            };
            view.CloseMenu();
            view.Render(state, content);
            yield return null;
            Canvas.ForceUpdateCanvases();

            var servicePage = view.FormalServicePage;
            Assert.That(servicePage, Is.Not.Null);
            var loop = servicePage.GetComponent<FormalTeahouseAmbientLoop>();
            Assert.That(loop, Is.Not.Null, "FormalServicePage must have FormalTeahouseAmbientLoop installed.");
            Assert.That(loop.AmbientStage.GetSiblingIndex(), Is.EqualTo(0), "Ambient stage must render strictly behind CustomerPortrait and UI panels.");
            Assert.That(loop.AmbientStage.GetSiblingIndex(), Is.LessThan(servicePage.characterViewport.GetSiblingIndex()));

            // Spawn a real pixel portrait inside characterViewport to exercise breathing idle loop
            var portraitRoot = new GameObject("TestSoyoPortrait", typeof(RectTransform));
            portraitRoot.transform.SetParent(servicePage.characterViewport, false);
            var portraitRect = (RectTransform)portraitRoot.transform;
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(256f, 224f);
            var portrait = portraitRoot.AddComponent<PixelCharacterPortrait>();
            Assert.That(portrait.Bind("soyo-bust-candidate"), Is.True);

            var breathing = servicePage.GetComponent<FormalServiceCharacterBreathing>();
            Assert.That(breathing, Is.Not.Null, "FormalServicePage must have FormalServiceCharacterBreathing installed.");

            var origPos = portraitRect.anchoredPosition;
            var origScale = portraitRect.localScale;
            breathing.SetSimulationTime(1.675f); // peak inhale
            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.That(breathing.BoundGraphicCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(breathing.CurrentBreathStretch, Is.GreaterThan(0.01f), "Customer portrait should smoothly inhale at mid-cycle.");
            Assert.That(portraitRect.anchoredPosition, Is.EqualTo(origPos), "Vertex-only breathing must never shift RectTransform position.");
            Assert.That(portraitRect.localScale, Is.EqualTo(origScale), "Vertex-only breathing must never mutate RectTransform scale.");

            // Verify exhale trough differs cleanly from inhale peak
            breathing.SetSimulationTime(0.0f);
            yield return null;
            Assert.That(breathing.CurrentBreathStretch, Is.LessThan(0.002f));

            // ReducedMotion zeros vertex breathing immediately
            breathing.SetSimulationTime(1.675f);
            GuiMotionPreferences.SetReducedMotion(true);
            yield return null;
            Assert.That(breathing.IsFrozen, Is.True);
            Assert.That(breathing.CurrentBreathStretch, Is.EqualTo(0f).Within(0.0001f));
        }
    }
}
#endif
