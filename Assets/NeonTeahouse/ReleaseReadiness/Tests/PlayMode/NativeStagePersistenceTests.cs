#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    /// <summary>
    /// Exercises the real View/Stage/Registry/Pixel lifecycle with isolated in-memory
    /// history commands. These are presenter restoration tests, not valid campaign routes.
    /// No scene builder, shared save, or manually invoked Unity lifecycle is involved.
    /// </summary>
    public sealed class NativeStagePersistenceTests
    {
        private const string RegistryPath = "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset";
        private const string Sequence = "day1.conversation";
        private const string CurrentNode = "day1.conversation.e1b60a316c80.1";
        private const string FocusLost = "native-stage-history.focus-lost";
        private const string FocusReturn = "native-stage-history.focus-return";
        private const string TearsFall = "native-stage-history.tears-fall";
        private const string TearsRecovered = "native-stage-history.tears-recovered";

        private GameObject canvas, host;
        private Day1View view;
        private CharacterStagePresenter stage;
        private CharacterModelRegistry registry;
        private TextAsset directions;
        private Day1Content content;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var original = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(RegistryPath);
            Assert.That(original, Is.Not.Null);
            Assert.That(original.FindCharacter("suyo"), Is.Not.Null);
            registry = Object.Instantiate(original);
            registry.name = "Isolated native stage persistence registry";
            // Test-only history stimuli preserve production profiles and the current real
            // dialogue node. They do not alter or claim a new route in the story data.
            var sourceDirections = JsonUtility.FromJson<ProductionCharacterDirections>(original.productionDirections.text);
            sourceDirections.nodes = sourceDirections.nodes.Concat(new[]
            {
                History(FocusLost, "focus_lost"), History(FocusReturn, "focus_return"),
                History(TearsFall, "tears_fall"), History(TearsRecovered, "recover_tears")
            }).ToArray();
            directions = new TextAsset(JsonUtility.ToJson(sourceDirections));
            registry.productionDirections = directions;

            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"))
                .Attach(content, 1);
            canvas = new GameObject("Native persistence canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            view = Day1View.Create(canvas.transform);
            view.CloseMenu();
            for (var d = Time.realtimeSinceStartup + 2f; view.ScreenTransitionBlocked && Time.realtimeSinceStartup < d;) yield return null;
            host = new GameObject("Native persistence stage");
            stage = host.AddComponent<CharacterStagePresenter>();
            stage.EnableNativePixelCharacters(true);
            stage.Configure(registry);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (host != null) Object.Destroy(host);
            yield return null; // Let the stage release its viewport-owned actor first.
            if (canvas != null) Object.Destroy(canvas);
            if (registry != null)
            {
                if (suyoTearProfile != null) Object.Destroy(suyoTearProfile);
                Object.Destroy(registry);
            }
            if (directions != null) Object.Destroy(directions);
            yield return null;
        }

        private CharacterModelProfile suyoTearProfile;

        [UnityTest]
        public IEnumerator IncompleteMemoryDoesNotShowAnonsFullPortrait()
        {
            var state = new Day1Snapshot { day = 1, phase = Day1Phase.Narrative, grade = "B",
                narrativeCursor = new NarrativeCursor { sequenceId = "day1.post-tea", nodeId = "day1.post-tea.b66d95d4ed19.2", returnPhase = Day1Phase.Ready } };
            view.Render(state, content);
            stage.Refresh(state, content, view, null);
            yield return null;
            yield return null;
            Assert.That(view.CurrentDialogueLine.speakerId, Is.EqualTo("anon"));
            Assert.That(stage.VisibleCharacterIds, Does.Not.Contain("anon"), "The B fragment shows hands and a voice, not a recovered full face.");
        }

        [UnityTest]
        public IEnumerator LaterExplicitFocusReturnSurvivesCloneAndOrdinaryForcedRefresh()
        {
            var state = Snapshot();
            state.readNarrativeNodes.Add(FocusLost);
            Present(state);
            yield return WaitForActor();
            var actor = Actor();
            Assert.That(actor.FocusLost, Is.True, "The history command must first have a real effect.");

            Assert.That(actor.SetExpression("script_focus_return"), Is.True);
            Assert.That(actor.FocusLost, Is.False);
            yield return null;
            yield return null;
            Assert.That(actor.FocusLost, Is.False, "A later explicit command must survive natural LateUpdate.");

            var clone = state.Clone();
            Assert.That(clone, Is.Not.SameAs(state));
            Assert.That(clone.readNarrativeNodes, Is.Not.SameAs(state.readNarrativeNodes));
            Present(clone);
            yield return null;
            yield return null;
            Assert.That(Actor(), Is.SameAs(actor));
            Assert.That(actor.FocusLost, Is.False, "An unchanged historical command must not replay just because the snapshot was cloned.");

            Present(clone.Clone(), force: true);
            yield return null;
            yield return null;
            Assert.That(Actor(), Is.SameAs(actor));
            Assert.That(actor.FocusLost, Is.False, "Ordinary force refresh is also used by menu continue; it is not a disk restore.");
        }

        [UnityTest]
        public IEnumerator ConfigureCreatesFreshActorAndRestoresOnlySerializedHistory()
        {
            // Verify focus restoration against production bust outfit (soyo-bust-candidate)
            // and tear-timeline restoration against soyo-casual (which carries Script_tears_fall/tearStart overlays).
            var oldState = Snapshot();
            var oldJson = JsonUtility.ToJson(oldState);
            Present(oldState);
            yield return WaitForActor();
            var futureActor = Actor();
            Assert.That(futureActor.SetExpression("script_focus_lost"), Is.True);
            Assert.That(futureActor.FocusLost, Is.True);

            stage.Configure(registry);
            Present(JsonUtility.FromJson<Day1Snapshot>(oldJson));
            yield return WaitForActor();
            var restoredActor = Actor();
            Assert.That(restoredActor, Is.Not.SameAs(futureActor));
            yield return null;
            Assert.That(futureActor == null, Is.True, "The old actor must actually be destroyed, not merely hidden.");
            Assert.That(restoredActor.FocusLost, Is.False);
            Assert.That(restoredActor.TearsWet, Is.False);
            Assert.That(TearRegion(restoredActor).width, Is.Zero);

            suyoTearProfile = Object.Instantiate(registry.FindCharacter("suyo"));
            suyoTearProfile.pixelPortraitOutfit = "soyo-casual";
            registry.characters = registry.characters.Select(c => c.characterId == "suyo" ? suyoTearProfile : c).ToArray();

            stage.Configure(registry);
            Present(oldState);
            yield return WaitForActor();
            var tearPreviewActor = Actor();
            Assert.That(tearPreviewActor.SetExpression("script_focus_lost"), Is.True);
            Assert.That(tearPreviewActor.Play("Script_tears_fall"), Is.True);
            Assert.That(tearPreviewActor.Play("Idle"), Is.True);
            Assert.That(tearPreviewActor.FocusLost, Is.True);
            Assert.That(tearPreviewActor.TearsWet, Is.True);
            Assert.That(TearRegion(tearPreviewActor).width, Is.GreaterThan(0));

            var recorded = Snapshot();
            recorded.readNarrativeNodes.Add(FocusLost);
            recorded.readNarrativeNodes.Add(TearsFall);
            stage.Configure(registry);
            Present(JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(recorded)));
            yield return WaitForActor();
            var wetActor = Actor();
            Assert.That(wetActor.FocusLost, Is.True, "A fresh slot must replay the saved focus directive.");
            Assert.That(wetActor.TearsWet, Is.True);
            Assert.That(TearRegion(wetActor).width, Is.GreaterThan(0), "The restored wet state must select a visible overlay.");

            recorded.readNarrativeNodes.Add(FocusReturn);
            recorded.readNarrativeNodes.Add(TearsRecovered);
            stage.Configure(registry);
            Present(JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(recorded)));
            yield return WaitForActor();
            Assert.That(Actor().FocusLost, Is.False, "The last saved focus directive wins in reading order.");
            Assert.That(Actor().TearsWet, Is.False);
            Assert.That(TearRegion(Actor()).width, Is.Zero);
        }

        private static ProductionCharacterDirection History(string id, string tag) => new ProductionCharacterDirection
        {
            nodeId = id, takiOutfit = "casual", behavior = new CharacterBehaviorCue { targetId = "suyo", tag = tag }
        };

        private static Day1Snapshot Snapshot() => new Day1Snapshot
        {
            day = 1, phase = Day1Phase.Narrative, grade = "A",
            narrativeCursor = new NarrativeCursor { sequenceId = Sequence, nodeId = CurrentNode, returnPhase = Day1Phase.Ready }
        };

        private void Present(Day1Snapshot state, bool force = false)
        {
            Assert.That(NarrativeSequencePlayer.Current(content, state)?.id, Is.EqualTo(CurrentNode));
            view.Render(state, content);
            stage.Refresh(state, content, view, null, force);
        }

        private PixelCharacterPortrait Actor() => view.GetComponentsInChildren<PixelCharacterPortrait>()
            .Single(x => x.CharacterId == "suyo" && x.Ready && x.isActiveAndEnabled);

        private IEnumerator WaitForActor()
        {
            var deadline = Time.realtimeSinceStartup + 8f;
            do
            {
                yield return null;
                if (stage.VisibleCharacterIds.Contains("suyo"))
                {
                    yield return null; // Observe after another natural LateUpdate, never invoke it.
                    Assert.That(Actor().Ready, Is.True);
                    yield break;
                }
            } while (Time.realtimeSinceStartup < deadline);
            Assert.Fail("The actual native character never became visible in the reserved viewport.");
        }

        private static Rect TearRegion(PixelCharacterPortrait actor)
        {
            var graphic = actor.transform.Find("Tears").GetComponent<PixelCharacterGraphic>();
            return (Rect)typeof(PixelCharacterGraphic).GetField("source", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(graphic);
        }
    }
}
#endif
