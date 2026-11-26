#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Rendering;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionLive2DPlaybackTests
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string RegistryPath = "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset";
        private GameObject modelRoot, presenterHost;
        private Day1Bootstrap boot;
        private readonly List<PlaybackEvidence> records = new List<PlaybackEvidence>();
        [Serializable] private sealed class PlaybackEvidence
        {
            public string character, outfit, motion, nodeId, file;
            public float maximumParameterDelta;
            public int changedPixels;
        }
        [Serializable] private sealed class PlaybackReport { public PlaybackEvidence[] records; }
        private static CharacterModelProfile[] Profiles(CharacterModelRegistry registry) => registry.characters.Concat(registry.outfits).ToArray();
        private static CharacterModelRegistry Registry() => AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(RegistryPath);
        private static string EvidenceDirectory()
        {
            var path = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(Path.IsPathRooted(path ?? ""), Is.True, "Supply an isolated absolute DAY1_EVIDENCE_DIR.");
            Directory.CreateDirectory(path);
            return path;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator SevenModelsPlayApprovedMotionsAndKeepLostFocusUntilExplicitRecovery()
        {
            records.Clear();
            var registry = Registry();
            Assert.That(registry, Is.Not.Null);
            Assert.That(Profiles(registry).Length, Is.EqualTo(7));
            foreach (var profile in Profiles(registry))
            {
                var label = profile.characterId + "/" + profile.outfitId;
                modelRoot = Object.Instantiate(profile.modelPrefab);
                presenterHost = new GameObject("Production playback " + label);
                var presenter = presenterHost.AddComponent<CubismCharacterPresenter>();
                presenter.Bind(profile, modelRoot); presenter.Show();
                yield return Ready(presenter, label);
                var model = modelRoot.GetComponent<CubismModel>();
                Assert.That(model.IsRevived, Is.True, label);
                Assert.That(modelRoot.GetComponentsInChildren<Renderer>().Any(x => x.enabled), Is.True, label);
                foreach (var behaviorTag in new[] { "hesitate", "warm", "bitter_taste" })
                {
                    presenter.StopAndReset();
                    Assert.That(profile.TryGetBehavior(behaviorTag, out var behavior), Is.True, label + "/" + behaviorTag);
                    Assert.That(presenter.CanPlayMotion(behavior.motionTag), Is.True, label);
                    profile.TryGetMotion(behavior.motionTag, out var binding);
                    var before = presenter.MotionRequestVersion;
                    presenter.PlayTaggedMotion(behavior.motionTag, false);
                    Assert.That(presenter.MotionRequestVersion, Is.EqualTo(before + 1));
                    var sdk = modelRoot.GetComponent<CubismMotionController>();
                    Assert.That(sdk.GetFadeStates().SelectMany(x => x.GetPlayingMotions()).Any(x => x.Motion == binding.fade), Is.True, label);
                    var observed = model.Parameters.Where(x => binding.fade.ParameterIds.Contains(x.Id) &&
                        x.Id != "ParamBreath" && !x.Id.StartsWith("ParamHair", StringComparison.Ordinal)).ToArray();
                    Assert.That(observed.Length, Is.GreaterThan(0));
                    var minimum = observed.Select(x => x.Value).ToArray();
                    var maximum = (float[])minimum.Clone();
                    var until = Time.realtimeSinceStartup + Mathf.Min(1.4f, binding.clip.length * .8f);
                    while (Time.realtimeSinceStartup < until)
                    {
                        // Observe natural SDK LateUpdate results; never call ForceUpdateNow here.
                        yield return null;
                        for (var i = 0; i < observed.Length; i++)
                        {
                            minimum[i] = Mathf.Min(minimum[i], observed[i].Value);
                            maximum[i] = Mathf.Max(maximum[i], observed[i].Value);
                        }
                    }
                    var delta = maximum.Select((x, i) => x - minimum[i]).Max();
                    Assert.That(delta, Is.GreaterThan(.001f), label + "/" + behaviorTag + " must change real parameters.");
                    records.Add(new PlaybackEvidence { character = profile.characterId, outfit = profile.outfitId,
                        motion = behavior.motionTag, maximumParameterDelta = delta });
                }
                var highlight = model.Parameters.Single(x => x.Id == "ParamEyeHighlight");
                var observation = presenterHost.AddComponent<CharacterParameterObservation>();
                observation.Parameter = highlight;
                profile.TryGetBehavior("focus_lost", out var lost);
                profile.TryGetBehavior("focus_return", out var recovered);
                presenter.PlayTaggedMotion(lost.motionTag, false);
                presenter.SetPersistentFocus(false);
                yield return Frames(8);
                Assert.That(observation.Value, Is.EqualTo(0).Within(.001f), label + " lost focus after SDK LateUpdate");
                // Both ordinary motion and the real reset path must preserve the independent state.
                presenter.StopAndReset(); presenter.PlayTaggedMotion(profile.listenTag, false);
                yield return Frames(10);
                Assert.That(observation.Value, Is.EqualTo(0).Within(.001f), label + " ordinary dialogue must not recover focus");
                presenter.PlayTaggedMotion(recovered.motionTag, false);
                presenter.SetPersistentFocus(true);
                yield return Frames(8);
                Assert.That(observation.Value, Is.EqualTo(1).Within(.001f), label + " explicit focus recovery");
                Object.Destroy(presenterHost); presenterHost = null;
                Object.Destroy(modelRoot); modelRoot = null;
                yield return null;
            }
            File.WriteAllText(Path.Combine(EvidenceDirectory(), "production-live2d-playback.json"),
                JsonUtility.ToJson(new PlaybackReport { records = records.ToArray() }, true));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator SevenProductionOutfitsRenderAuthoredDialogueInTheFormalScene()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            records.Clear();
            yield return SceneManager.LoadSceneAsync(ScenePath); yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            boot.enabled = false; // Keep bootstrap's opening state from overwriting each inspected real node.
            boot.Cinematics?.ResetSession();
            var emptyMedia = ScriptableObject.CreateInstance<CinematicCatalog>();
            boot.ConfigureCinematics(emptyMedia);
            Object.Destroy(emptyMedia);
            boot.View.CinematicInputBlocked = false;
            boot.View.CloseMenu();
            for (var d = Time.realtimeSinceStartup + 2f; boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < d;) yield return null;
            yield return null;
            var registry = Registry();
            var stage = boot.CharacterStage;
            Assert.That(stage, Is.Not.Null);
            stage.EnableNativePixelCharacters(false);
            stage.Configure(registry);
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var directions = JsonUtility.FromJson<ProductionCharacterDirections>(registry.productionDirections.text).nodes.ToDictionary(x => x.nodeId);
            foreach (var profile in Profiles(registry))
            {
                var sequence = narrative.sequences.First(s => s.id.StartsWith("day", StringComparison.Ordinal) && s.nodes.Any(x => Matches(x, profile, directions)));
                var node = sequence.nodes.First(x => Matches(x, profile, directions));
                var day = int.Parse(sequence.id.Substring(3, 1));
                var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
                narrative.Attach(content, day);
                var state = new Day1Snapshot { campaignId = "productionlive2d", day = day, phase = Day1Phase.Narrative, grade = "A",
                    narrativeCursor = new NarrativeCursor { sequenceId = sequence.id, nodeId = node.id },
                    settings = new Day1Settings { presenterMode = PresenterMode.CubismPrimary } };
                var before = JsonUtility.ToJson(state);
                boot.View.Render(state, content); stage.Refresh(state, content, boot.View, null, true);
                Object.FindAnyObjectByType<NarrativeBackgroundPresenter>()?.Refresh(content, state);
                var settleEnd = Time.realtimeSinceStartup + 2f;
                while ((boot.View.ScreenTransitionBlocked || boot.View.StageTransitionAwaitingBlack) && Time.realtimeSinceStartup < settleEnd)
                    yield return null;
                yield return new WaitForSecondsRealtime(0.25f);
                var settleEnd2 = Time.realtimeSinceStartup + 2f;
                while ((boot.View.ScreenTransitionBlocked || boot.View.StageTransitionAwaitingBlack) && Time.realtimeSinceStartup < settleEnd2)
                    yield return null;
                yield return null;
                var deadline = Time.realtimeSinceStartup + 8;
                CubismCharacterPresenter presenter;
                do
                {
                    yield return null;
                    presenter = stage.GetComponentsInChildren<CubismCharacterPresenter>(true).FirstOrDefault(x => x.Profile == profile);
                } while ((presenter == null || !presenter.IsReady || !presenter.gameObject.activeInHierarchy) && Time.realtimeSinceStartup < deadline);
                Assert.That(presenter, Is.Not.Null, profile.characterId + "/" + profile.outfitId);
                yield return Ready(presenter, profile.name);
                var model = presenter.GetComponentsInChildren<CubismModel>(true).FirstOrDefault();
                // Presenter owns the model as a sibling beneath its slot owner.
                if (model == null) model = presenter.transform.GetComponentInChildren<CubismModel>(true);
                Assert.That(model, Is.Not.Null);
                Assert.That(model.IsRevived && model.gameObject.activeInHierarchy, Is.True);
                Assert.That(model.Moc, Is.SameAs(profile.modelPrefab.GetComponent<CubismModel>().Moc));
                yield return Frames(8);
                Assert.That(stage.VisibleCharacterIds, Does.Contain(profile.characterId));
                var filename = "production-" + profile.characterId + "-" + profile.outfitId + ".png";
                yield return Capture(filename, model, stage, state, content, profile);
                Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before), "Presentation cannot mutate story state.");
            }
            File.WriteAllText(Path.Combine(EvidenceDirectory(), "production-live2d-scene.json"),
                JsonUtility.ToJson(new PlaybackReport { records = records.ToArray() }, true));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator StageRestoresLostFocusAcrossMenuAndOutfitChangesAndReactsOnlyOnceToPlayerResults()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath); yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            boot.enabled = false;
            boot.Cinematics?.ResetSession(); boot.View.CinematicInputBlocked = false; boot.View.CloseMenu();
            for (var d = Time.realtimeSinceStartup + 2f; boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < d;) yield return null;
            yield return null;
            var registry = Registry(); var stage = boot.CharacterStage;
            stage.EnableNativePixelCharacters(false);
            stage.Configure(registry);
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day3.json"), DayContentShape.ForDay(3));
            narrative.Attach(content, 3);
            const string lostNode = "day3.post-tea.2c5a9f25fef4.1";
            const string ordinaryNode = "day3.post-tea.47d18423e24d.1";
            const string armoredNode = "day3.post-tea.ce5716f1b359.1";
            const string returnNode = "day3.post-tea.da3fe1329056.1";
            var state = new Day1Snapshot { campaignId = "productionlive2dstage", day = 3, phase = Day1Phase.Narrative, grade = "A",
                narrativeCursor = new NarrativeCursor { sequenceId = "day3.post-tea", nodeId = ordinaryNode },
                settings = new Day1Settings { presenterMode = PresenterMode.CubismPrimary } };
            // Deliberately omit the authored recovery from this restored snapshot: an ordinary
            // spoken row must not recover focus merely because it follows recovery in source order.
            state.readNarrativeNodes.Add(lostNode);
            var before = JsonUtility.ToJson(state);
            boot.View.Render(state, content); stage.Refresh(state, content, boot.View, null, true);
            yield return WaitForStageProfile(stage, registry.FindCharacter("taki", "casual"));
            var presenter = ActiveStagePresenter(stage, "taki");
            var observation = ObserveHighlight(presenter);
            yield return Frames(8);
            Assert.That(observation.Value, Is.EqualTo(0).Within(.001f), "Restored read history keeps lost focus on an ordinary spoken row.");
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before));

            // Suspend through the actual menu, then restore the serialized snapshot at the same row.
            boot.View.ShowMenu(true); stage.Refresh(state, content, boot.View, null);
            Assert.That(stage.VisibleCharacterIds, Is.Empty);
            state = JsonUtility.FromJson<Day1Snapshot>(before);
            boot.View.CloseMenu(); boot.View.Render(state, content); stage.Refresh(state, content, boot.View, null, true);
            yield return WaitForStageProfile(stage, registry.FindCharacter("taki", "casual"));
            observation = ObserveHighlight(ActiveStagePresenter(stage, "taki"));
            yield return Frames(8);
            Assert.That(observation.Value, Is.EqualTo(0).Within(.001f), "Menu and JSON restoration cannot implicitly recover focus.");
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before));

            // Lost focus belongs to the logical character, including when the remembered scene
            // replaces the casual model with its armored variant and then returns to the present.
            foreach (var outfit in new[] { "armored", "casual" })
            {
                state.narrativeCursor.nodeId = outfit == "armored" ? armoredNode : ordinaryNode;
                var unchanged = JsonUtility.ToJson(state);
                boot.View.Render(state, content); stage.Refresh(state, content, boot.View, null);
                yield return WaitForStageProfile(stage, registry.FindCharacter("taki", outfit));
                yield return Frames(8);
                var visibleTaki = stage.GetComponentsInChildren<CubismCharacterPresenter>()
                    .Where(x => x.Profile.characterId == "taki" && x.IsReady).ToArray();
                Assert.That(visibleTaki.Length, Is.EqualTo(1), "Only one Taki outfit may remain visible.");
                Assert.That(visibleTaki[0].Profile.outfitId, Is.EqualTo(outfit));
                observation = ObserveHighlight(visibleTaki[0]); yield return Frames(3);
                Assert.That(observation.Value, Is.EqualTo(0).Within(.001f), outfit + " must reconstruct persistent lost focus.");
                Assert.That(JsonUtility.ToJson(state), Is.EqualTo(unchanged));
            }

            state.narrativeCursor.nodeId = returnNode;
            var returnState = JsonUtility.ToJson(state);
            boot.View.Render(state, content); stage.Refresh(state, content, boot.View, null);
            yield return WaitForStageProfile(stage, registry.FindCharacter("taki", "casual"));
            presenter = ActiveStagePresenter(stage, "taki"); observation = ObserveHighlight(presenter);
            Assert.That(presenter.Profile.TryGetBehavior("focus_return", out var recovery), Is.True);
            Assert.That(presenter.Profile.TryGetMotion(recovery.motionTag, out var recoveryMotion), Is.True);
            yield return new WaitForSeconds(recoveryMotion.clip.length + .2f); yield return Frames(8);
            Assert.That(observation.Value, Is.EqualTo(1).Within(.001f), "Only the explicit authored focus_return restores highlight.");
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(returnState));

            var day2 = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
            narrative.Attach(day2, 2);
            state = new Day1Snapshot { campaignId = "productionlive2dstage", day = 2, phase = Day1Phase.Narrative, grade = "A",
                narrativeCursor = new NarrativeCursor { sequenceId = "day2.opening", nodeId = "day2.opening.50932a40babc.1" },
                settings = new Day1Settings { presenterMode = PresenterMode.CubismPrimary } };
            boot.View.Render(state, day2); stage.Refresh(state, day2, boot.View, null);
            yield return WaitForStageProfile(stage, registry.FindCharacter("eri"));
            yield return Frames(8);
            var rana = ActiveStagePresenter(stage, "eri");
            Assert.That(rana.Profile, Is.SameAs(registry.FindCustomer("eri")), "Rana retains the compatible eri identity.");
            Assert.That(rana.Profile.TryGetBehavior("warm", out var warm), Is.True);
            var version = rana.MotionRequestVersion; var unchangedReplyState = JsonUtility.ToJson(state);
            Assert.That(stage.React(new CharacterBehaviorCue { targetId = "eri", tag = "warm" }), Is.True);
            Assert.That(rana.MotionRequestVersion, Is.EqualTo(version + 1));
            Assert.That(rana.CurrentMotionTag, Is.EqualTo(warm.motionTag));
            var acceptedVersion = rana.MotionRequestVersion;
            for (var i = 0; i < 8; i++)
            {
                stage.Refresh(state, day2, boot.View, null); yield return null;
                Assert.That(rana.MotionRequestVersion, Is.EqualTo(acceptedVersion), "A repeated unchanged refresh cannot restart the accepted player reaction.");
            }
            Assert.That(rana.CurrentMotionTag, Is.EqualTo(warm.motionTag));
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(unchangedReplyState));
            File.WriteAllText(Path.Combine(EvidenceDirectory(), "production-live2d-stage-regression.json"),
                "{\"lostFocusRestored\":true,\"menuAndJsonRestore\":true,\"singleTakiAcrossOutfits\":true,\"explicitRecovery\":true,\"ranaReactionRequests\":1,\"unchangedRefreshes\":8,\"storyStateUnchanged\":true}");
        }

        private static CubismCharacterPresenter ActiveStagePresenter(CharacterStagePresenter stage, string id) =>
            stage.GetComponentsInChildren<CubismCharacterPresenter>().Single(x => x.Profile.characterId == id && x.IsReady);

        private static CharacterParameterObservation ObserveHighlight(CubismCharacterPresenter presenter)
        {
            var observation = presenter.GetComponent<CharacterParameterObservation>() ?? presenter.gameObject.AddComponent<CharacterParameterObservation>();
            observation.Parameter = presenter.GetComponentInChildren<CubismModel>(true).Parameters.Single(x => x.Id == "ParamEyeHighlight");
            return observation;
        }

        private static IEnumerator WaitForStageProfile(CharacterStagePresenter stage, CharacterModelProfile profile)
        {
            var deadline = Time.realtimeSinceStartup + 8;
            while (!stage.GetComponentsInChildren<CubismCharacterPresenter>().Any(x => x.Profile == profile && x.IsReady) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(stage.GetComponentsInChildren<CubismCharacterPresenter>().Count(x => x.Profile == profile && x.IsReady), Is.EqualTo(1), profile.name);
            yield return Frames(3);
        }

        private static bool Matches(NarrativeNode node, CharacterModelProfile profile, Dictionary<string, ProductionCharacterDirection> directions)
        {
            if (node.kind != "line" || node.speakerId != profile.characterId) return false;
            directions.TryGetValue(node.id, out var direction);
            var behavior = string.IsNullOrEmpty(direction?.behavior?.tag) ? node.behavior : direction.behavior;
            return behavior?.targetId == profile.characterId &&
                (profile.characterId != "taki" || (direction?.takiOutfit ?? "casual") == profile.outfitId);
        }

        private IEnumerator Capture(string filename, CubismModel model, CharacterStagePresenter stage,
            Day1Snapshot state, Day1Content content, CharacterModelProfile profile)
        {
            var camera = Camera.main;
            var canvas = boot.View.GetComponentInParent<Canvas>();
            var oldMode = canvas.renderMode; var oldCamera = canvas.worldCamera; var oldDistance = canvas.planeDistance;
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active; var oldAspect = camera.aspect;
            var target = new RenderTexture(1920, 1080, 24);
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var renderers = model.GetComponentsInChildren<Renderer>().Where(x => x.enabled).ToArray();
            var controller = model.GetComponent<CubismRenderController>();
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.enabled, Is.True);
            Assert.That(renderers.Length, Is.GreaterThan(0), "A static fallback cannot pass Live2D acceptance.");
            try
            {
                camera.targetTexture = target; camera.aspect = 1920f / 1080;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
                using (Day1CaptureFidelity.Pin(canvas))
                {
                    stage.Refresh(state, content, boot.View, null); yield return Frames(2);
                    Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply();
                    File.WriteAllBytes(Path.Combine(EvidenceDirectory(), filename), image.EncodeToPNG());
                    var visible = image.GetPixels32();
                    // Isolate actual character contribution in the same viewport without advancing time.
                    controller.enabled = false;
                    camera.Render(); image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply();
                    var hidden = image.GetPixels32(); var changed = 0;
                    for (var i = 0; i < visible.Length; i++)
                        if (Math.Abs(visible[i].r - hidden[i].r) + Math.Abs(visible[i].g - hidden[i].g) + Math.Abs(visible[i].b - hidden[i].b) > 18) changed++;
                    Assert.That(changed, Is.GreaterThan(500), filename + " must show the actual Cubism model.");
                    records.Add(new PlaybackEvidence { character = profile.characterId, outfit = profile.outfitId,
                        nodeId = state.narrativeCursor.nodeId, file = filename, changedPixels = changed });
                }
            }
            finally
            {
                foreach (var renderer in renderers) if (renderer != null) renderer.enabled = true;
                if (controller != null) controller.enabled = true;
                camera.targetTexture = oldTarget; camera.aspect = oldAspect; RenderTexture.active = oldActive;
                canvas.renderMode = oldMode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldDistance;
                target.Release(); Object.Destroy(target); Object.Destroy(image);
            }
        }

        private static IEnumerator Ready(CubismCharacterPresenter presenter, string label)
        {
            var deadline = Time.realtimeSinceStartup + 8;
            while (!presenter.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(presenter.IsReady, Is.True, label);
            yield return Frames(3);
        }
        private static IEnumerator Frames(int count) { for (var i = 0; i < count; i++) yield return null; }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (presenterHost != null) Object.Destroy(presenterHost);
            if (modelRoot != null) Object.Destroy(modelRoot);
            presenterHost = modelRoot = null;
            if (boot != null)
            {
                var scene = boot.gameObject.scene;
                SceneManager.SetActiveScene(SceneManager.CreateScene("ProductionLive2DCleanup"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            boot = null; yield return null;
        }
    }
}
#endif
