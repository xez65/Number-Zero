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
    public sealed class FormalBackroomAmbientPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelection;
        private bool previousReducedMotion;
        private Day1View view;
        private Day1Content content;
        private Day1Snapshot state;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousReducedMotion = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false);
            previousEvents = EventSystem.current;
            previousSelection = previousEvents != null ? previousEvents.currentSelectedGameObject : null;

            events = new GameObject("Formal backroom ambient events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Formal backroom ambient canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            view = Day1View.Create(canvas.transform);
            foreach (var name in new[] { "FormalBackroomPage", "FormalPhonePage", "FormalNightTeahousePage" })
            {
                var prefab = Resources.Load<FormalBackroomPage>("UI/Production/" + name);
                Assert.That(prefab, Is.Not.Null, "Missing prefab: " + name);
                Object.Instantiate(prefab, view.transform, false);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            view.ConfigurePageArt(catalog);
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            state = new Day1Snapshot
            {
                day = 1,
                phase = Day1Phase.Backroom,
                observed = true,
                conversationResolved = true,
                brewed = true,
                grade = "A",
                selectedBaseId = "white",
                selectedAddonId = "osmanthus",
                temperature = 80,
                steepSeconds = 45
            };

            view.CloseMenu();
            view.Render(state, content);
            yield return Settle();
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
        public IEnumerator DedicatedHubAndNarrativeSpritesAreSeparatedAndAmbientStageRespectsLayeringAndInvariants()
        {
            var hubSprite = Resources.Load<Sprite>(FormalBackroomAmbientLoop.HubBackgroundResource);
            var occluderSprite = Resources.Load<Sprite>(FormalBackroomAmbientLoop.OccluderResource);
            var nightNarrativeSprite = Resources.Load<Sprite>("NarrativeBackgrounds/teahouse-backroom-night");
            var dawnNarrativeSprite = Resources.Load<Sprite>("NarrativeBackgrounds/bg-teahouse-backroom-dawn");

            Assert.That(hubSprite, Is.Not.Null, "Dedicated sitting-Taki hub sprite must exist.");
            Assert.That(occluderSprite, Is.Not.Null, "Pixel-exact window occluder sprite must exist.");
            Assert.That(nightNarrativeSprite, Is.Not.Null, "Shared Cyber-Chang'an night narrative sprite must exist.");
            Assert.That(dawnNarrativeSprite, Is.Not.Null, "Shared Cyber-Chang'an dawn narrative sprite must exist.");
            Assert.That(hubSprite, Is.Not.SameAs(nightNarrativeSprite), "Hub sprite must stay distinct from narrative dialogue background.");
            Assert.That(hubSprite.texture.width, Is.EqualTo(640));
            Assert.That(hubSprite.texture.height, Is.EqualTo(360));
            Assert.That(occluderSprite.texture.width, Is.EqualTo(FormalBackroomAmbientLoop.WindowWidth));
            Assert.That(occluderSprite.texture.height, Is.EqualTo(FormalBackroomAmbientLoop.WindowHeight));

            var roomPage = view.FormalRoomPage;
            Assert.That(roomPage, Is.Not.Null);
            Assert.That(view.BackroomHubPanel.GetComponent<BackroomScenePresenter>(), Is.Null, "Must never attach obsolete BackroomScenePresenter.");

            var bg = roomPage.transform.Find("Background");
            var header = roomPage.transform.Find("RoomHeader");
            var desk = roomPage.transform.Find("NightDesk");
            Assert.That(bg, Is.Not.Null);
            Assert.That(header, Is.Not.Null);
            Assert.That(desk, Is.Not.Null);
            Assert.That(bg.GetComponent<Image>().sprite, Is.SameAs(hubSprite));

            var loop = roomPage.GetComponent<FormalBackroomAmbientLoop>();
            Assert.That(loop, Is.Not.Null);
            Assert.That(loop.AmbientStage, Is.Not.Null);
            Assert.That(loop.AmbientStage.GetSiblingIndex(), Is.EqualTo(bg.GetSiblingIndex() + 1));
            Assert.That(loop.AmbientStage.GetSiblingIndex(), Is.LessThan(header.GetSiblingIndex()));
            Assert.That(loop.AmbientStage.GetSiblingIndex(), Is.LessThan(desk.GetSiblingIndex()));

            // Must never inject Selectables, Buttons, or Texts, and all ambient graphics must ignore raycasts.
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Button>(true), Is.Empty);
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Selectable>(true), Is.Empty);
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Text>(true), Is.Empty);
            var graphics = loop.AmbientStage.GetComponentsInChildren<Graphic>(true);
            Assert.That(graphics.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(graphics.All(g => !g.raycastTarget), Is.True, "All ambient graphics must have raycastTarget=false.");
            Assert.That(loop.OccluderImage.sprite, Is.SameAs(occluderSprite));
            Assert.That(loop.OccluderImage.enabled, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AmbientLoopAdvancesContinuouslyAndFreezesCleanlyUnderReducedMotion()
        {
            var loop = view.FormalRoomPage.GetComponent<FormalBackroomAmbientLoop>();
            Assert.That(loop, Is.Not.Null);
            Assert.That(loop.IsFrozen, Is.False);

            Canvas.ForceUpdateCanvases();
            var t0 = loop.ElapsedTime;
            var wVerts0 = loop.LastWindowVertexCount;
            var iVerts0 = loop.LastInteriorVertexCount;
            Assert.That(wVerts0, Is.GreaterThan(40), "Window ambient mesh should render stars, vehicles, beacons, ripples, and meteors.");
            Assert.That(iVerts0, Is.GreaterThan(20), "Interior ambient mesh should render rising teacup steam and warm room glow.");

            // Wait several frames so unscaledDeltaTime advances the seamless loop
            for (var i = 0; i < 12; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(loop.ElapsedTime, Is.GreaterThan(t0), "Ambient elapsed time must advance every frame when active.");

            // Verify meteor streak appears actively during active meteor window vs quiet beat
            loop.SetSimulationTime(0.95f);
            Canvas.ForceUpdateCanvases();
            var vertsDuringMeteor = loop.LastWindowVertexCount;
            Assert.That(vertsDuringMeteor, Is.GreaterThan(100), "Active meteor + hover vehicles should populate crisp pixel quads.");

            // ReducedMotion freezes simulation time cleanly without throwing or removing static calm steam
            GuiMotionPreferences.SetReducedMotion(true);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(loop.IsFrozen, Is.True);
            var frozenTime = loop.ElapsedTime;
            for (var i = 0; i < 8; i++) yield return null;
            Assert.That(loop.ElapsedTime, Is.EqualTo(frozenTime).Within(0.0001f));
            Assert.That(loop.LastInteriorVertexCount, Is.GreaterThan(12), "Calm static teacup steam remains visible in ReducedMotion.");
        }

        private IEnumerator Settle()
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
        }
    }
}
#endif
