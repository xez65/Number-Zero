#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Framework.MotionFade;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    // Observe only after the SDK's natural LateUpdate; never drive SDK updates ourselves.
    [DefaultExecutionOrder(32000)]
    public sealed class CharacterStageParameterObservation : MonoBehaviour
    {
        public CubismParameter Parameter;
        public float Value { get; private set; }
        public int Frame { get; private set; } = -1;

        private void LateUpdate()
        {
            if (Parameter == null) return;
            Value = Parameter.Value;
            Frame = Time.frameCount;
        }
    }

    public sealed class CharacterStagePlaybackTests
    {
        private const string RegistryPath = "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset";
        private const string ProfilePath = "Assets/NeonTeahouse/ProductionCharacters/taki-casual/CharacterModelProfile.asset";
        private const string DayPath = "Assets/NeonTeahouse/Data/day2.json";
        private const string TeaPath = "Assets/NeonTeahouse/Data/tea.json";
        private const string Speaker = "椎名立希";
        private const string CharacterId = "taki";
        private const string LineKey = "2.supportingBeat.0";
        private const string MotionTag = "Idle";
        private const string ExpressionTag = "stage-playback-regression";
        private const string ParameterId = "ParamEmotionHurt";
        private const float IdleParameterValue = 0f;
        private const float Target = 0.75f;
        private const float Tolerance = 0.001f;

        private GameObject host;
        private GameObject canvas;
        private GameObject bootstrapHost;
        private Day1Bootstrap bootstrap;
        private CharacterStagePresenter stage;
        private Day1View view;
        private Day1Content content;
        private Day1Snapshot snapshot;
        private Day1Flow flow;
        private CharacterModelRegistry registry;
        private CharacterModelProfile profile;
        private CubismExpressionData expression;
        private Texture2D fallbackTexture;
        private Sprite fallbackSprite;
        private CubismCharacterPresenter presenter;
        private CubismModel model;
        private CubismMotionController motionController;
        private CubismExpressionController expressionController;
        private CharacterStageParameterObservation observation;
        private DayCueEntry cue;
        private float baseline;
        private int motionBegins;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // NUnit may reuse the fixture instance; no previous flow/cue may enter readiness.
            flow = null;
            cue = null;
            bootstrap = null;
            bootstrapHost = null;
            var importedRegistry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(RegistryPath);
            Assert.That(importedRegistry, Is.Not.Null, "The formal imported registry is required.");
            var importedProfile = importedRegistry.FindSpeaker(Speaker);
            Assert.That(importedProfile, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(importedProfile), Is.EqualTo(ProfilePath),
                "Exercise the currently registered production model, not the superseded fixture model.");
            Assert.That(importedProfile.characterId, Is.EqualTo(CharacterId));
            Assert.That(importedProfile.modelPrefab, Is.Not.Null);
            Assert.That(importedProfile.idleTag, Is.EqualTo(MotionTag));
            Assert.That(importedProfile.TryGetMotion(MotionTag, out var idle), Is.True);
            Assert.That(idle.clip, Is.Not.Null);
            Assert.That(idle.fade, Is.Not.Null);
            registry = Object.Instantiate(importedRegistry);
            profile = Object.Instantiate(importedProfile);
            registry.characters = new[] { profile };
            profile.expressionHoldSeconds = 10f;

            expression = ScriptableObject.CreateInstance<CubismExpressionData>();
            expression.Type = "Live2D Expression";
            expression.FadeInTime = 0f;
            expression.FadeOutTime = 0f;
            expression.Parameters = new[] {
                new CubismExpressionData.SerializableExpressionParameter {
                    Id = ParameterId, Blend = CubismParameterBlendMode.Override, Value = Target
                }
            };
            var bindings = new List<CharacterExpressionBinding>(
                profile.expressions ?? Array.Empty<CharacterExpressionBinding>());
            bindings.Add(new CharacterExpressionBinding { tag = ExpressionTag, expression = expression });
            profile.expressions = bindings.ToArray();

            // An owned sprite makes StaticOnly deterministic without modifying the production
            // fallback asset or borrowing another character's identity.
            fallbackTexture = new Texture2D(2, 2);
            fallbackSprite = Sprite.Create(fallbackTexture, new Rect(0, 0, 2, 2), Vector2.zero);
            profile.fallbackSprite = fallbackSprite;

            var dayAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(DayPath);
            Assert.That(dayAsset, Is.Not.Null);
            content = Day1ContentLoader.Load(dayAsset.text, DayContentShape.ForDay(2));
            DialogueLine source = null;
            foreach (var row in content.introLines)
                if (row != null && row.speaker == Speaker) { source = row; break; }
            Assert.That(source, Is.Not.Null, "Reuse authored dialogue; do not generate fixture dialogue.");
            Assert.That(content.introLines[0].speaker, Is.EqualTo("旁白"));
            content.prologue = Array.Empty<DialogueLine>();
            content.supportingBeatLines = new[] {
                new ConditionalDialogueLine { speaker = Speaker, text = source.text }
            };
            content.customer.id = string.Empty;
            snapshot = new Day1Snapshot {
                schema = content.saveSchemaVersion, day = 2, phase = Day1Phase.Intro,
                openingLineIndex = 1, // Authored narrator: readiness/baseline, without a cue.
                settings = new Day1Settings { presenterMode = PresenterMode.CubismPrimary },
                completedNights = new List<Day1CompletedNight> { new Day1CompletedNight { day = 1 } }
            };
            canvas = new GameObject("Stage playback fixture canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            view = Day1View.Create(canvas.transform);
            view.CloseMenu();
            Assert.That(view.MenuVisible, Is.False);
            host = new GameObject("Stage playback fixture");
            stage = host.AddComponent<CharacterStagePresenter>();
            observation = host.AddComponent<CharacterStageParameterObservation>();
            stage.Configure(registry);
            RenderAndRefresh();
            BindOwnedModel();
            yield return WaitForReadiness();
            Assert.That(view.CurrentDialogueLine.speaker, Is.EqualTo("旁白"));
            Assert.That(presenter.ExpressionRequestVersion, Is.Zero,
                "Readiness on narration must not dispatch an expression.");
            Assert.That(presenter.CanPlayExpression(ExpressionTag), Is.True);
            AssertIdleRecord();

            // The production ParamEmotionHurt is authored at zero throughout reference idle,
            // used by the hurt expression, and not written by the model's physics settings.
            // Capture its baseline only after idle has settled; compare against the independent
            // literal Override target, rather than expecting idle to preserve a seeded value.
            var parameter = FindParameter(model);
            Assert.That(Target, Is.InRange(parameter.MinimumValue, parameter.MaximumValue));
            observation.Parameter = parameter;
            for (var frame = 0; frame < 6; frame++) yield return null;
            var stable = observation.Value;
            for (var frame = 0; frame < 4; frame++)
            {
                yield return null;
                Assert.That(observation.Value, Is.EqualTo(stable).Within(Tolerance),
                    "Fixture prerequisite: ParamEmotionHurt must be stable under natural idle.");
            }
            baseline = observation.Value;
            Assert.That(baseline, Is.EqualTo(IdleParameterValue).Within(Tolerance),
                "The actual SDK idle must apply the production curve's authored zero baseline.");
            Assert.That(Mathf.Abs(Target - baseline), Is.GreaterThan(0.1f),
                "The expression target must differ visibly from the measured idle baseline.");
            model.GetComponent<CubismParameterStore>().SaveParameters();
            motionBegins = 0;
            motionController.AnimationBeginHandler += OnMotionBegin;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // Bootstrap must release its stage/view references before any owned model or asset.
            if (bootstrapHost != null) Object.Destroy(bootstrapHost);
            yield return null;
            if (motionController != null) motionController.AnimationBeginHandler -= OnMotionBegin;
            if (host != null) Object.Destroy(host);
            yield return null; // Stage releases its presenters and their SDK bindings first.
            if (canvas != null) Object.Destroy(canvas);
            if (registry != null) Object.Destroy(registry);
            if (profile != null) Object.Destroy(profile);
            if (expression != null) Object.Destroy(expression);
            if (fallbackSprite != null) Object.Destroy(fallbackSprite);
            if (fallbackTexture != null) Object.Destroy(fallbackTexture);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReconstructedConditionalRowAcceptsOneExpressionDespiteRefreshEveryFrame()
        {
            EnterConditionalRow(true);
            Assert.That(presenter.ExpressionRequestVersion, Is.Zero,
                "Requesting an expression is not yet SDK acceptance.");
            yield return RepeatConditionalRow(12, false);
            AssertExpressionAcceptedOnce();
            var motions = presenter.MotionRequestVersion;
            var begins = motionBegins;
            yield return RepeatConditionalRow(8, false);
            AssertExpressionAcceptedOnce();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(motions));
            Assert.That(motionBegins, Is.EqualTo(begins),
                "Stable refreshes must not start duplicate SDK motions.");
            AssertIdleRecord();
        }

        [UnityTest]
        public IEnumerator ExpressionChangeAcceptsOnlyOneIdleMotionRequest()
        {
            EnterConditionalRow(false);
            yield return RepeatConditionalRow(8, false);
            var before = presenter.MotionRequestVersion;
            var expressions = presenter.ExpressionRequestVersion;
            var begins = motionBegins;
            EnterConditionalRow(true);
            yield return RepeatConditionalRow(12, false);
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(before + 1),
                "Changing the expression on an idle row must accept its idle motion only once.");
            Assert.That(motionBegins, Is.EqualTo(begins + 1));
            AssertExpressionAcceptedOnce(expressions + 1);
            AssertIdleRecord();
        }

        [UnityTest]
        public IEnumerator SameFrameControllerReenableRestartsMotionOnTheNewPublicLayer()
        {
            // Expression-free: this regression must not depend on expression confirmation.
            EnterConditionalRow(false);
            yield return RepeatConditionalRow(8, false);
            AssertIdleRecord();
            var oldLayer = motionController.GetFadeStates()[0] as CubismMotionLayer;
            Assert.That(oldLayer, Is.Not.Null);
            var before = presenter.MotionRequestVersion;
            motionController.enabled = false;
            motionController.enabled = true; // Deliberately no yield or refresh between these writes.
            var newLayer = motionController.GetFadeStates()[0] as CubismMotionLayer;
            Assert.That(newLayer, Is.Not.Null);
            Assert.That(newLayer, Is.Not.SameAs(oldLayer),
                "Compare layer elements: the SDK reuses the GetFadeStates array.");
            Assert.That(newLayer.PlayableOutput.IsValid(), Is.True);
            Assert.That(newLayer.GetPlayingMotions(), Is.Empty);
            Assert.That(presenter.IsReady, Is.True,
                "The final readiness boolean remains true despite the rebuilt graph.");

            RenderAndRefresh();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(before),
                "Refresh updates inputs; playback belongs to the stage's natural LateUpdate.");
            Assert.That(newLayer.GetPlayingMotions(), Is.Empty);
            yield return null; // Observe one natural stage tick, without driving it from the test.
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(before + 1),
                "The next natural stage tick must restore the same row on the replacement layer exactly once.");
            Assert.That(motionController.IsPlayingAnimation(), Is.True);
            AssertIdleRecord();
            var recovered = presenter.MotionRequestVersion;
            var begins = motionBegins;
            yield return RepeatConditionalRow(12, false);
            Assert.That(motionController.GetFadeStates()[0], Is.SameAs(newLayer));
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(recovered));
            Assert.That(motionBegins, Is.EqualTo(begins));
            AssertIdleRecord();
        }

        [UnityTest]
        public IEnumerator UnchangedBootstrapModePreservesConfirmationAndExplicitModeChangesCatchUp()
        {
            var teaAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(TeaPath);
            Assert.That(teaAsset, Is.Not.Null);
            snapshot.openingLineIndex = 0;
            flow = new Day1Flow(content, TeaCatalog.Load(teaAsset.text), snapshot);
            var cueTable = Day1CueTable.Load("day2.cues.json",
                "{\"schemaVersion\":1,\"day\":2,\"cues\":[{\"lineKey\":\"2.supportingBeat.0\"," +
                "\"gestureTag\":\"" + MotionTag + "\",\"expressionTag\":\"" + ExpressionTag + "\"}]}");
            Assert.That(cueTable.ValidateAgainst(content), Is.Empty);
            Assert.That(cueTable.TryGet(LineKey, out cue), Is.True);

            bootstrapHost = new GameObject("Inactive bootstrap playback fixture");
            bootstrapHost.SetActive(false); // AddComponent cannot run Awake on this inactive host.
            bootstrap = bootstrapHost.AddComponent<Day1Bootstrap>();
            bootstrap.enabled = false; // Never activate this host, run Start, or bind a save store.
            InjectBootstrapField("characterRegistry", registry);
            InjectBootstrapField("characterStage", stage);
            InjectBootstrapField("flow", flow);
            InjectBootstrapField("content", content);
            InjectBootstrapField("view", view);
            InjectBootstrapField("cueTable", cueTable);
            InjectBootstrapField("appliedPresenterMode", PresenterMode.CubismPrimary);
            Assert.That(bootstrap.IsSaveStoreBound, Is.False);
            RenderAndRefresh();
            Assert.That(presenter.ExpressionRequestVersion, Is.Zero);

            // Preserve Render -> stage.Refresh -> public ApplyPresenterMode ordering while the
            // expression is still in flight. Do not stop repeats and then wait for acceptance.
            yield return RepeatConditionalRow(12, true);
            AssertExpressionAcceptedOnce();
            var motions = presenter.MotionRequestVersion;
            var begins = motionBegins;
            yield return RepeatConditionalRow(8, true);
            AssertExpressionAcceptedOnce();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(motions));
            Assert.That(motionBegins, Is.EqualTo(begins));
            Assert.That(bootstrap.AppliedPresenterMode, Is.EqualTo(PresenterMode.CubismPrimary));

            var outgoingRoot = model.gameObject;
            SetFlowMode(PresenterMode.StaticOnly);
            view.Render(flow.Snapshot, content);
            bootstrap.ApplyPresenterMode();
            Assert.That(bootstrap.AppliedPresenterMode, Is.EqualTo(PresenterMode.StaticOnly));
            Assert.That(outgoingRoot.activeInHierarchy, Is.False,
                "StaticOnly must hide the outgoing real model immediately.");
            Assert.That(host.GetComponentsInChildren<CubismModel>(), Is.Empty);
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { CharacterId }));
            var sprites = host.GetComponentsInChildren<SpriteRenderer>();
            Assert.That(sprites, Has.Length.EqualTo(1));
            Assert.That(sprites[0].enabled, Is.True);
            Assert.That(sprites[0].sprite, Is.SameAs(fallbackSprite));
            yield return null;

            SetFlowMode(PresenterMode.CubismPrimary);
            view.Render(flow.Snapshot, content);
            bootstrap.ApplyPresenterMode();
            BindOwnedModel();
            Assert.That(model.gameObject, Is.Not.SameAs(outgoingRoot));
            observation.Parameter = FindParameter(model);
            model.GetComponent<CubismParameterStore>().SaveParameters();
            yield return WaitForReadiness();
            yield return RepeatConditionalRow(12, false);
            Assert.That(bootstrap.AppliedPresenterMode, Is.EqualTo(PresenterMode.CubismPrimary));
            Assert.That(presenter.Profile, Is.SameAs(profile));
            Assert.That(model.Moc, Is.SameAs(profile.modelPrefab.GetComponentInChildren<CubismModel>(true).Moc));
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { CharacterId }));
            AssertIdleRecord();
            AssertExpressionAcceptedOnce();
            Assert.That(bootstrapHost.activeSelf, Is.False);
            Assert.That(bootstrap.enabled, Is.False);
            Assert.That(bootstrap.IsSaveStoreBound, Is.False);
        }

        [UnityTest]
        public IEnumerator BehaviorReactionOnListenerIsAcceptedOnceAndExpires()
        {
            // Authored narrator remains on screen: the target is a listener, not a speaking slot.
            profile.behaviors = new[] { new CharacterBehaviorBinding {
                tag = "warm", motionTag = MotionTag, expressionTag = ExpressionTag } };
            var before = presenter.MotionRequestVersion;
            Assert.That(stage.React(new CharacterBehaviorCue { targetId = CharacterId, tag = "warm" }), Is.True);
            for (var i = 0; i < 14; i++) { RenderAndRefresh(); yield return null; }
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(before + 1));
            AssertExpressionAcceptedOnce();
            AssertIdleRecord();
            yield return new WaitForSeconds(2.65f);
            for (var i = 0; i < 8; i++) { RenderAndRefresh(); yield return null; }
            Assert.That(expressionController.CurrentExpressionIndex, Is.Zero);
            Assert.That(observation.Value, Is.EqualTo(baseline).Within(Tolerance));
            var version = presenter.ExpressionRequestVersion;
            for (var i = 0; i < 8; i++) { RenderAndRefresh(); yield return null; }
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(version), "An expired reaction must not replay each refresh.");
        }

        [UnityTest]
        public IEnumerator BootstrapRestoresReenabledStageWithoutNewDialogue()
        {
            bootstrapHost = new GameObject("Lifecycle fixture bootstrap");
            bootstrapHost.SetActive(false); // Never boot a save store from the fixture.
            bootstrap = bootstrapHost.AddComponent<Day1Bootstrap>();
            bootstrap.enabled = false;
            flow = new Day1Flow(content, TeaCatalog.Load(AssetDatabase.LoadAssetAtPath<TextAsset>(TeaPath).text), snapshot);
            InjectBootstrapField("characterRegistry", registry);
            InjectBootstrapField("characterStage", stage);
            InjectBootstrapField("flow", flow);
            InjectBootstrapField("content", content);
            InjectBootstrapField("view", view);
            var update = typeof(Day1Bootstrap).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            update.Invoke(bootstrap, null);
            yield return null;
            var key = view.CurrentDialogueLineKey;
            stage.enabled = false;
            Assert.That(stage.VisibleCharacterIds, Is.Empty);
            stage.enabled = true; // Both lifecycle events can occur between two Bootstrap ticks.
            for (var i = 0; i < 8; i++) { update.Invoke(bootstrap, null); yield return null; }
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key));
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { CharacterId }));
            AssertIdleRecord();
            Assert.That(bootstrap.IsSaveStoreBound, Is.False);
        }

        [UnityTest]
        public IEnumerator SuspendedReactionDoesNotResumeAndHiddenCharacterIsNotSummoned()
        {
            profile.behaviors = new[] { new CharacterBehaviorBinding {
                tag = "warm", motionTag = MotionTag, expressionTag = ExpressionTag } };
            Assert.That(stage.React(new CharacterBehaviorCue { targetId = "anon", tag = "warm" }), Is.False);
            Assert.That(stage.React(new CharacterBehaviorCue { targetId = CharacterId, tag = "warm" }), Is.True);
            for (var i = 0; i < 10; i++) yield return null;
            AssertExpressionAcceptedOnce();
            stage.Suspend();
            Assert.That(stage.React(new CharacterBehaviorCue { targetId = CharacterId, tag = "warm" }), Is.False);
            for (var i = 0; i < 10; i++) { RenderAndRefresh(); yield return null; }
            Assert.That(expressionController.CurrentExpressionIndex, Is.Zero);
            Assert.That(observation.Value, Is.EqualTo(baseline).Within(Tolerance));
        }

        [UnityTest]
        public IEnumerator CompiledNarrativeBehaviorDrivesTheRealSdkAndReplacesLegacyCue()
        {
            var narrative = FourDayNarrativeContent.Load(System.IO.File.ReadAllText(
                "Assets/NeonTeahouse/Data/four-day-narrative.json"));
            narrative.Attach(content, 2);
            var sequence = narrative.Find("day2.conversation");
            var node = Array.Find(sequence.nodes, n => n.speakerId == CharacterId);
            Assert.That(node, Is.Not.Null, "Use an authored sequence containing a Taki line.");
            Assert.That(node.behavior.tag, Is.EqualTo("think"));
            profile.behaviors = new[] { new CharacterBehaviorBinding {
                tag = "think", motionTag = MotionTag, expressionTag = ExpressionTag } };
            snapshot.phase = Day1Phase.Narrative;
            snapshot.narrativeCursor = new NarrativeCursor { sequenceId = sequence.id, nodeId = node.id };
            // A competing legacy row must yield to the authored behavior on this stable narrative ID.
            cue = new DayCueEntry { lineKey = node.id, gestureTag = profile.listenTag };
            var before = presenter.MotionRequestVersion;
            for (var i = 0; i < 14; i++) { RenderAndRefresh(); yield return null; }
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(node.id));
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(before + 1));
            AssertExpressionAcceptedOnce();
            AssertIdleRecord();
            var accepted = presenter.ExpressionRequestVersion;
            for (var i = 0; i < 8; i++) { RenderAndRefresh(); yield return null; }
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(accepted));
        }

        private void EnterConditionalRow(bool withExpression)
        {
            snapshot.openingLineIndex = 0;
            cue = new DayCueEntry {
                lineKey = LineKey, gestureTag = MotionTag,
                expressionTag = withExpression ? ExpressionTag : null
            };
            RenderAndRefresh();
        }

        private void RenderAndRefresh()
        {
            var state = flow == null ? snapshot : flow.Snapshot;
            view.Render(state, content);
            stage.Refresh(state, content, view, cue);
        }

        private IEnumerator RepeatConditionalRow(int frames, bool applyBootstrapMode)
        {
            for (var frame = 0; frame < frames; frame++)
            {
                var previous = view.CurrentDialogueLine;
                var previousText = previous.text;
                var previousKey = view.CurrentDialogueLineKey;
                RenderAndRefresh();
                Assert.That(view.CurrentDialogueLine, Is.Not.SameAs(previous),
                    "DayLineSequences must reconstruct the conditional DialogueLine each render.");
                Assert.That(view.CurrentDialogueLine.speaker, Is.EqualTo(Speaker));
                Assert.That(view.CurrentDialogueLine.text, Is.EqualTo(previousText));
                Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(LineKey));
                Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(previousKey));
                if (applyBootstrapMode) bootstrap.ApplyPresenterMode();
                yield return null;
            }
        }

        private void BindOwnedModel()
        {
            var presenters = host.GetComponentsInChildren<CubismCharacterPresenter>();
            Assert.That(presenters, Has.Length.EqualTo(1), "Only the stage-owned taki model is active.");
            presenter = presenters[0];
            Assert.That(presenter.Profile, Is.SameAs(profile));
            var models = host.GetComponentsInChildren<CubismModel>();
            Assert.That(models, Has.Length.EqualTo(1));
            model = models[0];
            motionController = model.GetComponent<CubismMotionController>();
            expressionController = model.GetComponent<CubismExpressionController>();
            Assert.That(motionController, Is.Not.Null);
            Assert.That(expressionController, Is.Not.Null);
        }

        private IEnumerator WaitForReadiness()
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            do
            {
                yield return null; // Allow real Start, Update and LateUpdate.
                var states = motionController.GetFadeStates();
                var live = states != null && states.Length > 0;
                if (live) foreach (var state in states)
                    if (!(state is CubismMotionLayer layer) || !layer.PlayableOutput.IsValid() ||
                        layer.GetPlayingMotions() == null) { live = false; break; }
                if (model.IsRevived && presenter.IsReady && presenter.CanServe(MotionTag) && live)
                    yield break;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.Fail("The real imported model/controller states did not become ready within 3 seconds.");
        }

        private static CubismParameter FindParameter(CubismModel owner)
        {
            foreach (var parameter in owner.Parameters)
                if (parameter.Id == ParameterId) return parameter;
            Assert.Fail("The production taki model must contain the authored " + ParameterId + " parameter.");
            return null;
        }

        private void AssertExpressionAcceptedOnce(int expectedVersion = 1)
        {
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(expectedVersion),
                "This line must complete exactly one SDK-confirmed expression request.");
            var index = expressionController.CurrentExpressionIndex;
            var values = expressionController.ExpressionsList.CubismExpressionObjects;
            Assert.That(index, Is.InRange(0, values.Length - 1));
            Assert.That(values[index], Is.SameAs(expression),
                "Observe the selected expression asset without assuming a private index layout.");
            Assert.That(observation.Frame, Is.GreaterThanOrEqualTo(Time.frameCount - 1));
            Assert.That(observation.Value, Is.EqualTo(Target).Within(Tolerance),
                "Natural SDK LateUpdate must apply the literal Override target, not just queue an index.");
            Assert.That(Mathf.Abs(observation.Value - baseline), Is.GreaterThan(0.1f));
        }

        private void AssertIdleRecord()
        {
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(MotionTag));
            Assert.That(profile.TryGetMotion(MotionTag, out var binding), Is.True);
            var records = motionController.GetFadeStates()[0].GetPlayingMotions();
            Assert.That(records, Is.Not.Empty, "An accepted tag alone is not proof of SDK playback.");
            var latest = records[records.Count - 1];
            Assert.That(latest.Motion, Is.SameAs(binding.fade));
            int? eventId = null;
            foreach (var entry in binding.clip.events)
                if (entry.functionName == "InstanceId") eventId = entry.intParameter;
            Assert.That(eventId.HasValue, Is.True);
            Assert.That(latest.InstanceId, Is.EqualTo(eventId));
            Assert.That(latest.IsLooping, Is.True);
            Assert.That(latest.IsAnimationEndEventInvoked, Is.False);
            var looping = 0;
            foreach (var record in records) if (record.IsLooping) looping++;
            Assert.That(looping, Is.EqualTo(1), "Exactly one current looping motion should remain.");
        }

        private void OnMotionBegin(int instanceId) { motionBegins++; }

        private void SetFlowMode(PresenterMode value)
        {
            var settings = flow.Snapshot.Settings;
            var result = flow.Dispatch(Day1Command.UpdateSettings(
                settings.AutoSave, settings.Tips, settings.VolumeForAudio, value));
            Assert.That(result.Accepted, Is.True, result.Message);
        }

        private void InjectBootstrapField(string name, object value)
        {
            // Reflection is limited to these existing application fields, never SDK or stage slots.
            CollectionAssert.Contains(new[] { "characterRegistry", "characterStage", "flow", "content",
                "view", "cueTable", "appliedPresenterMode" }, name);
            var field = typeof(Day1Bootstrap).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(bootstrap, value);
        }
    }
}
#endif
