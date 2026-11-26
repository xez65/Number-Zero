using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NeonTeahouse.Content;
using NeonTeahouse.Audio;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    // The project's NUnit build exposes ParallelizableAttribute but no NonParallelizableAttribute.
    public sealed class DayNightBootstrapTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject host;
        private GameObject canvasObject;
        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Day1Content firstNight;
        private TeaCatalog catalog;
        private RecordingStore store;
        private RecordingPresenter presenter;
        private GameObject framePresenterHost;
        private string directory;
        private string bootSavePath;
        private readonly List<TextAsset> assets = new List<TextAsset>();

        [SetUp]
        public void SetUp()
        {
            firstNight = Day1Fixtures.Content();
            catalog = Day1Fixtures.CreateCatalog();
            directory = Path.Combine(Path.GetTempPath(), "t21b-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            canvasObject = new GameObject("T21bCanvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            // Create explicitly calls Build. Day1View.Awake only wires already-built controls.
            view = Day1View.Create(canvasObject.transform);
            view.CloseMenu();
            host = new GameObject("T21bInactiveBootstrap");
            host.SetActive(false);
            bootstrap = host.AddComponent<Day1Bootstrap>();
            Assert.That(bootstrap.Flow, Is.Null, "inactive AddComponent must not run boot");
            store = new RecordingStore();
            presenter = new RecordingPresenter();
            Set("view", view);
        }

        [TearDown]
        public void TearDown()
        {
            if (framePresenterHost != null) Object.DestroyImmediate(framePresenterHost);
            if (host != null) Object.DestroyImmediate(host);
            if (canvasObject != null) Object.DestroyImmediate(canvasObject);
            foreach (var asset in assets) Object.DestroyImmediate(asset);
            assets.Clear();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
            // Only our Guid-named legacy file and its own sidecars are owned by this fixture.
            // Never delete, rename, back up or replace the shared campaign slot.
            if (bootSavePath != null)
            {
                File.Delete(bootSavePath);
                File.Delete(bootSavePath + ".tmp");
                File.Delete(BadCopyPath(bootSavePath));
                bootSavePath = null;
            }
        }

        [Test]
        public void LineCue_LoadsSidecarAndPlaysOnlyTheVisibleOriginalKey()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 0;
            snapshot.flags.Set("day1_preservation", "consent");
            Bind(new Day1Flow(incoming, catalog, snapshot), incoming, Array.Empty<TextAsset>());
            Set("nightCueJson", new TextAsset[] { null, CueAsset(), null, null });

            RefreshLine();
            RefreshLine();

            StringAssert.Contains(incoming.supportingBeatLines[1].text, view.DialogueText.text);
            Assert.That(presenter.Motions, Is.EqualTo(new[] { "consent-motion" }));
            Assert.That(presenter.TaggedExpressions, Is.EqualTo(new[] { "consent-expression" }));
            Assert.That(presenter.Expressions, Is.Empty);
            Assert.That(presenter.IdleCalls, Is.Zero);
            Assert.That(store.Saved, Is.Empty);
        }

        [Test]
        public void LineCue_NewLineReplaysSameTagAndUnkeyedPhaseRestoresDefault()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 0;
            snapshot.flags.Set("day1_preservation", "consent");
            Bind(new Day1Flow(incoming, catalog, snapshot), incoming, Array.Empty<TextAsset>());
            Set("nightCueJson", new TextAsset[] { null, CueAsset(), null, null });
            RefreshLine();
            var result = bootstrap.Flow.Dispatch(Day1Command.AdvanceOpening());
            Assert.That(result.Accepted, Is.True);
            RefreshLine();
            Assert.That(presenter.TaggedExpressions, Is.EqualTo(new[] { "consent-expression", "consent-expression" }));
            Assert.That(presenter.Motions, Is.EqualTo(new[] { "consent-motion", "consent-motion" }));
            snapshot = bootstrap.Flow.Snapshot;
            snapshot.phase = Day1Phase.Ready;
            Set("flow", new Day1Flow(incoming, catalog, snapshot));
            RefreshLine();
            Assert.That(presenter.Expressions, Is.EqualTo(new[] { CharacterExpression.Neutral }));
            Assert.That(presenter.IdleCalls, Is.EqualTo(1));
            Assert.That(store.Saved, Is.Empty);
        }

        [Test]
        public void LineCue_GateLoadsIncomingSidecarAndKeepsMissingDay1Optional()
        {
            Bind(CompleteOutgoing(false), firstNight, new[] { ShippedNight(2) });
            Set("nightCueJson", new TextAsset[] { null, CueAsset(), null, null });
            Invoke("OnGateAdvanceRequested");
            var expected = bootstrap.Flow.Snapshot.Flags.Get("day1_preservation") == "consent"
                ? "consent-expression" : "variants-expression";
            Assert.That(presenter.TaggedExpressions, Is.EqualTo(new[] { expected }));
            Assert.That(presenter.Expressions, Is.Empty);
            Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(2));
            Assert.That(store.Saved, Is.Empty);
        }

        [Test]
        public void LineCue_ExpressionOnlyRepeatedRefreshDoesNotRestartDefaultMotion()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 0;
            snapshot.flags.Set("day1_preservation", "variants");
            Bind(new Day1Flow(incoming, catalog, snapshot), incoming, Array.Empty<TextAsset>());
            Set("nightCueJson", new TextAsset[] { null, CueAsset(), null, null });
            RefreshLine();
            RefreshLine();
            Assert.That(presenter.TaggedExpressions, Is.EqualTo(new[] { "variants-expression" }));
            Assert.That(presenter.IdleCalls, Is.EqualTo(1), "restarting idle would remove the accent");
        }

        [Test]
        public void LineCue_ContinueReplaysTheVisibleCueAfterTheMenu()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 0;
            snapshot.flags.Set("day1_preservation", "consent");
            Bind(new Day1Flow(incoming, catalog, snapshot), incoming, Array.Empty<TextAsset>());
            Set("nightCueJson", new TextAsset[] { null, CueAsset(), null, null });
            Set("resumableSaveAvailable", true);
            RefreshLine();
            view.ShowMenu(true);
            Invoke("OnContinueRequested");
            Assert.That(view.MenuVisible, Is.False);
            Assert.That(presenter.Motions, Is.EqualTo(new[] { "consent-motion", "consent-motion" }));
            Assert.That(presenter.TaggedExpressions,
                Is.EqualTo(new[] { "consent-expression", "consent-expression" }));
            Assert.That(store.Saved, Is.Empty);
        }

        [Test]
        public void LineCue_NewMotionReplaysUnchangedPhaseExpressionOnlyOnce()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            Bind(new Day1Flow(incoming, catalog, EarnedNightTwoSnapshot()), incoming,
                Array.Empty<TextAsset>());
            Set("nightCueJson", new TextAsset[] { null, Asset(File.ReadAllText(Path.Combine(
                Application.dataPath, "NeonTeahouse/Data/day2.cues.json")), "day2.cues"), null, null });
            RefreshLine();
            Assert.That(presenter.Expressions, Is.EqualTo(new[] { CharacterExpression.Relieved }));
            Assert.That(bootstrap.Flow.Dispatch(Day1Command.ContinueFeedback()).Accepted, Is.True);
            var unchanged = JsonUtility.ToJson(bootstrap.Flow.Snapshot);

            RefreshLine();
            RefreshLine();

            Assert.That(presenter.Motions, Is.EqualTo(new[] { "Behavior_listen" }));
            Assert.That(presenter.Expressions, Is.EqualTo(new[]
                { CharacterExpression.Relieved, CharacterExpression.Relieved }));
            Assert.That(presenter.TaggedExpressions, Is.Empty);
            Assert.That(JsonUtility.ToJson(bootstrap.Flow.Snapshot), Is.EqualTo(unchanged));
            Assert.That(store.Saved, Is.Empty);
        }

        [Test]
        public void LineCue_UnkeyedRestoredConversationContinueReplaysPhaseDefaults()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.phase = Day1Phase.Conversation;
            snapshot.conversationLineIndex = 0;
            snapshot.conversationResolved = false;
            snapshot.conversationChoiceId = null;
            Bind(new Day1Flow(incoming, catalog, snapshot), incoming, Array.Empty<TextAsset>());
            Set("nightCueJson", new TextAsset[] { null, CueAsset(), null, null });
            Set("resumableSaveAvailable", true);
            RefreshLine();
            Assert.That(view.CurrentDialogueLineKey, Is.Null);
            presenter.Gestures.Clear();
            presenter.Expressions.Clear();
            view.ShowMenu(true);
            var unchanged = JsonUtility.ToJson(bootstrap.Flow.Snapshot);

            Invoke("OnContinueRequested");

            Assert.That(view.MenuVisible, Is.False);
            Assert.That(presenter.Gestures, Is.EqualTo(new[] { CharacterGesture.Listen }));
            Assert.That(presenter.Expressions, Is.EqualTo(new[] { CharacterExpression.Concerned }));
            Assert.That(presenter.Motions, Is.Empty);
            Assert.That(presenter.TaggedExpressions, Is.Empty);
            Assert.That(JsonUtility.ToJson(bootstrap.Flow.Snapshot), Is.EqualTo(unchanged));
            Assert.That(store.Saved, Is.Empty);
        }

        [UnityTest]
        public IEnumerator LineCue_UnkeyedRestoredConversationStartKeepsPhaseDefaults()
        {
            foreach (var component in Object.FindObjectsByType<MonoBehaviour>())
                Assert.That(component.GetType().FullName, Is.Not.EqualTo("Live2D.Cubism.Core.CubismModel"));
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.phase = Day1Phase.Conversation;
            snapshot.conversationLineIndex = 0;
            snapshot.conversationResolved = false;
            snapshot.conversationChoiceId = null;
            Bind(new Day1Flow(incoming, catalog, snapshot), incoming, Array.Empty<TextAsset>());
            Set("nightCueJson", new TextAsset[] { null, CueAsset(), null, null });
            RefreshLine();
            Assert.That(view.CurrentDialogueLineKey, Is.Null);
            presenter.Gestures.Clear();
            presenter.Expressions.Clear();
            var unchanged = JsonUtility.ToJson(bootstrap.Flow.Snapshot);

            Invoke("Start");
            var deadline = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < deadline) yield return null;

            Assert.That(host.activeInHierarchy, Is.False);
            Assert.That(presenter.Gestures, Is.EqualTo(new[] { CharacterGesture.Listen }));
            Assert.That(presenter.Expressions, Is.EqualTo(new[] { CharacterExpression.Concerned }));
            Assert.That(presenter.IdleCalls, Is.Zero);
            Assert.That(JsonUtility.ToJson(bootstrap.Flow.Snapshot), Is.EqualTo(unchanged));
            Assert.That(store.Saved, Is.Empty);
        }

        [Test]
        public void LineCue_StaticOnlyHidesOutgoingChainBeforeShowingStaticTier()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 0;
            Bind(new Day1Flow(incoming, catalog, snapshot), incoming, Array.Empty<TextAsset>());
            Set("framePresenterAttempted", true);
            framePresenterHost = new GameObject("LineCueStaticTier", typeof(SpriteRenderer));
            var staticTier = framePresenterHost.AddComponent<StaticCharacterPresenter>();
            var renderer = framePresenterHost.GetComponent<SpriteRenderer>();
            typeof(StaticCharacterPresenter).GetField("spriteRenderer", PrivateInstance)
                .SetValue(staticTier, renderer);
            Set("staticPresenter", staticTier);
            presenter.Show();
            staticTier.Hide();
            var settings = bootstrap.Flow.Snapshot.Settings;
            Assert.That(bootstrap.Flow.Dispatch(Day1Command.UpdateSettings(settings.AutoSave,
                settings.Tips, settings.VolumeForAudio, PresenterMode.StaticOnly)).Accepted, Is.True);
            var unchanged = JsonUtility.ToJson(bootstrap.Flow.Snapshot);
            LogAssert.Expect(LogType.Warning, "Day1Bootstrap: " +
                Day1PresenterChain.Build(PresenterMode.StaticOnly, null, null, staticTier).BuildReport);

            bootstrap.ApplyPresenterMode();

            Assert.That(presenter.Visible, Is.False, "the outgoing tier must leave the screen");
            Assert.That(presenter.HideCalls, Is.EqualTo(1));
            Assert.That(renderer.enabled, Is.True);
            Assert.That(bootstrap.Chain.Primary, Is.SameAs(staticTier));
            Assert.That(JsonUtility.ToJson(bootstrap.Flow.Snapshot), Is.EqualTo(unchanged));
            Assert.That(store.Saved, Is.Empty);
        }

        [TestCase("malformed")]
        [TestCase("wrong-night")]
        [TestCase("out-of-range")]
        public void LineCue_InvalidSidecarWarnsOnceAndKeepsDefaultPresentation(string defect)
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 0;
            snapshot.flags.Set("day1_preservation", "consent");
            Bind(new Day1Flow(incoming, catalog, snapshot), incoming, Array.Empty<TextAsset>());
            var json = defect == "malformed" ? "{"
                : defect == "wrong-night" ? "{\"schemaVersion\":1,\"day\":3,\"cues\":[{\"lineKey\":\"3.intro.0\",\"gestureTag\":\"motion\"}]}"
                : "{\"schemaVersion\":1,\"day\":2,\"cues\":[{\"lineKey\":\"2.intro.99\",\"gestureTag\":\"motion\"}]}";
            var asset = Asset(json, defect == "wrong-night" ? "day3.cues" : "day2.cues");
            Set("nightCueJson", new TextAsset[] { null, asset, null, null });
            presenter.SetExpression(CharacterExpression.Concerned);
            presenter.Expressions.Clear();
            Set("lastRequestedExpression", CharacterExpression.Concerned);
            LogAssert.Expect(LogType.Warning, new Regex("^Day1Bootstrap cue table rejected: "));
            RefreshLine();
            RefreshLine();
            StringAssert.Contains(incoming.supportingBeatLines[1].text, view.DialogueText.text);
            Assert.That(presenter.Motions, Is.Empty);
            Assert.That(presenter.TaggedExpressions, Is.Empty);
            Assert.That(presenter.IdleCalls, Is.EqualTo(2));
            Assert.That(presenter.Expressions, Is.EqualTo(new[] { CharacterExpression.Neutral }));
            Assert.That(store.Saved, Is.Empty);
        }

        private TextAsset CueAsset()
        {
            return Asset("{\"schemaVersion\":1,\"day\":2,\"cues\":[" +
                "{\"lineKey\":\"2.supportingBeat.0\",\"expressionTag\":\"variants-expression\"}," +
                "{\"lineKey\":\"2.supportingBeat.1\",\"gestureTag\":\"consent-motion\",\"expressionTag\":\"consent-expression\"}," +
                "{\"lineKey\":\"2.supportingBeat.2\",\"gestureTag\":\"consent-motion\",\"expressionTag\":\"consent-expression\"}]}", "day2.cues");
        }

        private void RefreshLine()
        {
            Invoke("Render");
            Invoke("RefreshPresenterGesture");
            typeof(Day1Bootstrap).GetMethod("RefreshPresenterExpression", PrivateInstance)
                .Invoke(bootstrap, new object[] { false });
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GateAdvance_FromRealSliceComplete_PublishesIncomingStatsAndPreservesCampaign(bool autoSave)
        {
            var outgoing = CompleteOutgoing(autoSave);
            var before = outgoing.Snapshot;
            var frozenOutgoing = JsonUtility.ToJson(before);
            var incoming = ShippedNight(2);
            var expected = Day1ContentLoader.Load(incoming.text, DayContentShape.ForDay(2));
            Bind(outgoing, firstNight, new[] { incoming });
            view.JournalInput.text = before.JournalText;
            var inputChanges = 0;
            view.JournalInput.onValueChanged.AddListener(_ => inputChanges++);
            // Intro's Neutral is already cached. A call here proves force:true, not just a new cue.
            Set("lastRequestedExpression", CharacterExpression.Neutral);
            var audio = host.AddComponent<AudioSource>();
            audio.volume = 0.9f;
            Set("ambienceSource", audio);
            if (autoSave)
            {
                LogAssert.Expect(LogType.Log, "Day1Bootstrap saved at phase Intro");
            }

            Invoke("OnGateAdvanceRequested");

            var after = bootstrap.Flow.Snapshot;
            Assert.That(bootstrap.Flow, Is.Not.SameAs(outgoing));
            Assert.That(bootstrap.Content, Is.Not.SameAs(firstNight));
            Assert.That(bootstrap.Content.title, Is.EqualTo(expected.title));
            Assert.That(after.Day, Is.EqualTo(2));
            Assert.That(after.Phase, Is.EqualTo(Day1Phase.Intro));
            Assert.That(after.Trust, Is.EqualTo(expected.customer.initial.trust));
            Assert.That(after.Stress, Is.EqualTo(expected.customer.initial.stress));
            Assert.That(after.Nostalgia, Is.EqualTo(expected.customer.initial.nostalgia));
            Assert.That(after.CompletedNights.Count, Is.EqualTo(1));
            var record = after.CompletedNights[0];
            Assert.That(record.Day, Is.EqualTo(1));
            Assert.That(record.Title, Is.EqualTo(firstNight.title));
            Assert.That(record.Title, Is.Not.EqualTo(expected.title));
            Assert.That(record.Grade, Is.EqualTo(before.Grade));
            Assert.That(record.JournalText, Is.EqualTo(before.JournalText));
            Assert.That(record.UnlockedRecipe, Is.EqualTo(firstNight.backroom.unlockedRecipe));
            Assert.That(after.CampaignSchema, Is.EqualTo(Day1SaveSlots.CampaignSchemaVersion));
            AssertCampaignMemory(before, after);
            Assert.That(after.JournalSaved, Is.False);
            Assert.That(after.JournalText, Is.Null);
            Assert.That(after.TodayRecipe, Is.Null);
            Assert.That(view.JournalInput.text, Is.Empty);
            Assert.That(inputChanges, Is.EqualTo(1), "clear the live draft exactly once");
            Assert.That(presenter.Expressions, Is.EqualTo(new[] { CharacterExpression.Neutral }));
            Assert.That(presenter.IdleCalls, Is.EqualTo(1));
            Assert.That(view.DialogueText.text, Does.Contain(
                DayLineSequences.Opening(expected, after.Flags, after.Day)[0].text));
            Assert.That(view.CurrentSettings.SameAs(after.Settings), Is.True);
            Assert.That(audio.volume, Is.EqualTo(after.Settings.VolumeForAudio).Within(0.0001f));
            Assert.That(host.GetComponents<AudioSource>().Length, Is.EqualTo(1));
            Assert.That(Get<IDay1SaveStore>("saveStore"), Is.SameAs(store));
            Assert.That(store.DeleteCalls, Is.Zero);
            Assert.That(store.Saved.Count, Is.EqualTo(autoSave ? 1 : 0));
            Assert.That(view.SaveState, Is.EqualTo(autoSave ? Day1SaveState.Saved : Day1SaveState.AutoSaveOff));
            if (autoSave)
                Assert.That(JsonUtility.ToJson(store.Saved[0]), Is.EqualTo(JsonUtility.ToJson(after)));
            Assert.That(JsonUtility.ToJson(outgoing.Snapshot), Is.EqualTo(frozenOutgoing),
                "the online outgoing flow must not be dispatched while preparing the candidate");
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GateAdvance_MissingOrMismatchedIncoming_RetainsOnlineFlowAndWritesNothing(bool mismatched)
        {
            var outgoing = CompleteOutgoing(true);
            var slots = mismatched ? new[] { ShippedNight(2) } : Array.Empty<TextAsset>();
            if (mismatched)
            {
                var root = JObject.Parse(slots[0].text);
                root["saveSchemaVersion"] = firstNight.saveSchemaVersion + 1;
                slots[0] = Asset(root.ToString(Formatting.None), "day2");
            }
            Bind(outgoing, firstNight, slots);
            WriteRetainedSlots();
            var before = JsonUtility.ToJson(outgoing.Snapshot);
            var input = view.JournalInput.text;
            ExpectNightWarning(2);

            Invoke("OnGateAdvanceRequested");

            AssertRetained(outgoing, firstNight, before, input);
            Assert.That(view.NoticeText.text, Is.EqualTo("当前操作不被允许。"),
                "the resolver's sentence is a developer diagnostic, not player copy");
            Assert.That(File.ReadAllText(LegacyPath), Is.EqualTo("legacy-test-bytes"));
            Assert.That(File.ReadAllText(CampaignPath), Is.EqualTo("campaign-test-bytes"));
            Assert.That(store.DeleteCalls, Is.Zero);
            Assert.That(presenter.Expressions, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void GateAdvance_IncomingRestoreConstructorFailure_RetainsOnlineStateAndWritesNothing()
        {
            var day3 = Day1ContentLoader.Load(ShippedNight(3).text, DayContentShape.ForDay(3));
            var snapshot = Day1Fixtures.CreateCompleteDay().Snapshot;
            snapshot.day = 3;
            snapshot.completedNights = Day1Fixtures.CompletedNightsBefore(3);
            snapshot.flags.Set("sakiko_stance", "not_yet");
            var outgoing = new Day1Flow(day3, catalog, snapshot);
            Bind(outgoing, day3, new[]
            {
                ShippedNight(2), ShippedNight(3), ShippedNight(4)
            });
            WriteRetainedSlots();
            view.JournalInput.text = "未提交的第三夜草稿";
            var before = JsonUtility.ToJson(outgoing.Snapshot);
            var input = view.JournalInput.text;
            var legacyBytes = File.ReadAllBytes(LegacyPath);
            var campaignBytes = File.ReadAllBytes(CampaignPath);
            LogAssert.Expect(LogType.Warning,
                "Day1 command rejected: Invalid post-tea prerequisites.");

            Invoke("OnGateAdvanceRequested");

            AssertRetained(outgoing, day3, before, input);
            Assert.That(File.ReadAllBytes(LegacyPath), Is.EqualTo(legacyBytes));
            Assert.That(File.ReadAllBytes(CampaignPath), Is.EqualTo(campaignBytes));
            Assert.That(store.DeleteCalls, Is.Zero);
            Assert.That(presenter.Expressions, Is.Empty);
            Assert.That(view.NoticeText.text, Is.EqualTo("Invalid post-tea prerequisites."));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void GateAdvance_OnTheLastNight_ShowsTheFlowsOwnRefusalAndKeepsTheFourthNightOnline()
        {
            // A finished fourth night has no fifth slot to resolve, so the resolver's bounds
            // sentence is what the log carries - but the player hears the same refusal the flow
            // gives any command it will not accept, because "the campaign ends here" is the flow's
            // answer (Day1Nights.LastNight), not a deployment problem.
            var snapshot = Day1Fixtures.CreateCompleteDay().Snapshot;
            snapshot.day = Day1Nights.LastNight;
            snapshot.completedNights = Day1Fixtures.CompletedNightsBefore(snapshot.day);
            var outgoing = new Day1Flow(firstNight, catalog, snapshot);
            Bind(outgoing, firstNight, new[]
            {
                ShippedNight(2), ShippedNight(3), ShippedNight(4)
            });
            WriteRetainedSlots();
            var before = JsonUtility.ToJson(outgoing.Snapshot);
            var input = view.JournalInput.text;
            ExpectNightWarning(Day1Nights.LastNight + 1);

            Invoke("OnGateAdvanceRequested");

            AssertRetained(outgoing, firstNight, before, input);
            Assert.That(view.NoticeText.text, Is.EqualTo("当前操作不被允许。"));
            Assert.That(store.DeleteCalls, Is.Zero);
            Assert.That(store.Saved, Is.Empty);
            Assert.That(presenter.Expressions, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void NewGame_FromLaterNight_ReturnsToCachedFirstNightAndDefaultSettings()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            snapshot.settings = new Day1Settings { autosave = false, tips = false, volume = 0.23f };
            var outgoing = new Day1Flow(incoming, catalog, snapshot);
            Bind(outgoing, incoming, Array.Empty<TextAsset>());
            WriteRetainedSlots();
            store.OnDelete = () => AssertBothSlotsExist();
            view.JournalInput.text = "旧夜草稿";
            view.ShowMenu(true);
            Set("lastRequestedExpression", CharacterExpression.Neutral);
            var audio = host.AddComponent<AudioSource>();
            audio.volume = 0.23f;
            Set("ambienceSource", audio);
            LogAssert.Expect(LogType.Log, "Day1Bootstrap saved at phase Intro");

            Invoke("OnNewGameRequested");

            var after = bootstrap.Flow.Snapshot;
            Assert.That(bootstrap.Content, Is.SameAs(firstNight));
            Assert.That(bootstrap.Flow, Is.Not.SameAs(outgoing));
            Assert.That(after.Day, Is.EqualTo(1));
            Assert.That(after.Phase, Is.EqualTo(Day1Phase.Intro));
            Assert.That(after.Settings.SameAs(new Day1Settings()), Is.True);
            Assert.That(after.Trust, Is.EqualTo(firstNight.customer.initial.trust));
            Assert.That(after.Stress, Is.EqualTo(firstNight.customer.initial.stress));
            Assert.That(after.Nostalgia, Is.EqualTo(firstNight.customer.initial.nostalgia));
            Assert.That(after.CompletedNights, Is.Empty);
            Assert.That(after.facts, Is.Empty);
            Assert.That(after.MemoryProgress, Is.Zero);
            Assert.That(after.Understanding, Is.Zero);
            Assert.That(view.JournalInput.text, Is.Empty);
            Assert.That(view.CurrentSettings.SameAs(new Day1Settings()), Is.True);
            Assert.That(bootstrap.AppliedPresenterMode, Is.EqualTo(PresenterMode.FramePrimary));
            Assert.That(audio.volume, Is.EqualTo(Day1Settings.DefaultVolume));
            Assert.That(presenter.Expressions, Is.EqualTo(new[] { CharacterExpression.Neutral }));
            Assert.That(store.DeleteCalls, Is.EqualTo(1));
            Assert.That(store.Saved.Count, Is.EqualTo(1), "NewGame writes despite the old autosave-off setting");
            Assert.That(store.Saved[0].Day, Is.EqualTo(1));
            Assert.That(File.Exists(LegacyPath), Is.False);
            Assert.That(File.Exists(CampaignPath), Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void NewGame_WhenInjectedDeleteThrows_StopsWithoutPublishingOrSaving()
        {
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            var outgoing = new Day1Flow(incoming, catalog, EarnedNightTwoSnapshot());
            Bind(outgoing, incoming, Array.Empty<TextAsset>());
            WriteRetainedSlots();
            var legacyBytes = File.ReadAllBytes(LegacyPath);
            var campaignBytes = File.ReadAllBytes(CampaignPath);
            store.DeleteError = new UnauthorizedAccessException("T21B-DELETE-DENIED");
            view.JournalInput.text = "保留草稿";
            var before = JsonUtility.ToJson(outgoing.Snapshot);
            LogAssert.Expect(LogType.Warning,
                new Regex(@"^Day1Bootstrap[^\r\n]*T21B-DELETE-DENIED[^\r\n]*$"));

            Invoke("OnNewGameRequested");

            AssertRetained(outgoing, incoming, before, "保留草稿");
            Assert.That(store.DeleteCalls, Is.EqualTo(1));
            Assert.That(view.NoticeText.text, Is.EqualTo(Day1Bootstrap.ClearFailedNoticeText));
            Assert.That(File.ReadAllBytes(LegacyPath), Is.EqualTo(legacyBytes));
            Assert.That(File.ReadAllBytes(CampaignPath), Is.EqualTo(campaignBytes));
            Assert.That(presenter.Expressions, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void DeleteSessionSaves_CallsInjectedStoreBeforeDeletingBothRetainedPathsAndToleratesAbsence()
        {
            Bind(new Day1Flow(firstNight, catalog), firstNight, Array.Empty<TextAsset>());
            WriteRetainedSlots();
            store.OnDelete = () => AssertBothSlotsExist();

            Invoke("DeleteSessionSaves");

            Assert.That(store.DeleteCalls, Is.EqualTo(1));
            Assert.That(File.Exists(LegacyPath), Is.False);
            Assert.That(File.Exists(CampaignPath), Is.False);
            store.OnDelete = null;
            // Same path and absent files must be harmless, while the injected store still receives Delete.
            Set("campaignSavePath", LegacyPath);
            Invoke("DeleteSessionSaves");
            Assert.That(store.DeleteCalls, Is.EqualTo(2));
            Assert.That(store.Saved, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void DeleteSessionSaves_WhenAPathIsADirectory_PropagatesTheFilesystemFailure()
        {
            Bind(new Day1Flow(firstNight, catalog), firstNight, Array.Empty<TextAsset>());
            var blockedPath = Path.Combine(directory, "directory-is-not-a-save.json");
            Directory.CreateDirectory(blockedPath);
            Set("legacySavePath", blockedPath);
            File.WriteAllText(CampaignPath, "campaign survives the first path failure");
            store.OnDelete = () => Assert.That(Directory.Exists(blockedPath), Is.True);

            var error = Assert.Catch<Exception>(() => Invoke("DeleteSessionSaves"));

            Assert.That(error, Is.InstanceOf<UnauthorizedAccessException>().Or.InstanceOf<IOException>());
            Assert.That(store.DeleteCalls, Is.EqualTo(1));
            Assert.That(Directory.Exists(blockedPath), Is.True);
            Assert.That(File.ReadAllText(CampaignPath), Is.EqualTo("campaign survives the first path failure"));
            Assert.That(store.Saved, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void WarnMiddleNightSlotHole_NamesTheFirstHoleALaterSlotReachesPastOnceAndStaysSilentOnATail()
        {
            // A missing tail is a supported partial deployment. A hole with content behind it is a
            // deployment mistake the resolver alone would report as "Night 2 is missing" while a
            // Day 3 file sat in the scene unused, so the difference has to be said out loud - once,
            // and about the first hole.
            Set("nightJson", new TextAsset[] { null, ShippedNight(3), ShippedNight(4) });
            ExpectNightWarning(2);
            Invoke("WarnMiddleNightSlotHole");

            Set("nightJson", new TextAsset[] { null, null, ShippedNight(4) });
            ExpectNightWarning(2);
            Invoke("WarnMiddleNightSlotHole");

            Set("nightJson", new TextAsset[] { ShippedNight(2), null, ShippedNight(4) });
            ExpectNightWarning(3);
            Invoke("WarnMiddleNightSlotHole");

            Set("nightJson", new TextAsset[] { ShippedNight(2), ShippedNight(3), null });
            Invoke("WarnMiddleNightSlotHole");
            Set("nightJson", new TextAsset[] { ShippedNight(2), ShippedNight(3), ShippedNight(4) });
            Invoke("WarnMiddleNightSlotHole");
            Set("nightJson", Array.Empty<TextAsset>());
            Invoke("WarnMiddleNightSlotHole");
            Set("nightJson", null);
            Invoke("WarnMiddleNightSlotHole");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void OnDestroy_RemovesEveryBootstrapViewSubscription()
        {
            var handlers = new Dictionary<string, string>
            {
                { "CommandRequested", "OnCommandRequested" },
                { "SettingsChanged", "OnSettingsChanged" },
                { "ClearSaveRequested", "OnClearSaveRequested" },
                { "NewGameRequested", "OnNewGameRequested" },
                { "ContinueRequested", "OnContinueRequested" },
                { "MenuOpenRequested", "OnMenuOpenRequested" },
                { "ManualSaveRequested", "OnManualSaveRequested" },
                { "ResetRequested", "OnResetRequested" },
                { "GateAdvanceRequested", "OnGateAdvanceRequested" },
                { "CabinetOpenRequested", "OnCabinetOpenRequested" },
                { "StoryOpenRequested", "OnStoryOpenRequested" }
            };

            foreach (var pair in handlers)
            {
                var field = typeof(Day1View).GetField(pair.Key, PrivateInstance);
                var method = typeof(Day1Bootstrap).GetMethod(pair.Value, PrivateInstance);
                Assert.That(field, Is.Not.Null, "required view event backing field: " + pair.Key);
                Assert.That(method, Is.Not.Null, "required bootstrap handler: " + pair.Value);
                field.SetValue(view, Delegate.CreateDelegate(field.FieldType, bootstrap, method));
            }

            Invoke("OnDestroy");

            foreach (var pair in handlers)
            {
                var field = typeof(Day1View).GetField(pair.Key, PrivateInstance);
                Assert.That(field.GetValue(view), Is.Null,
                    "bootstrap subscription remains on " + pair.Key);
            }
        }

        [Test]
        public void Awake_MissingDeployedSavedNight_BlocksWithoutQuarantineOpeningWriteOrPresenter()
        {
            var snapshot = EarnedNightTwoSnapshot();
            var bytes = ConfigureRealAwake(snapshot, Array.Empty<TextAsset>());
            ExpectNightWarning(2);

            Invoke("Awake");

            Assert.That(bootstrap.Flow, Is.Null);
            Assert.That(bootstrap.ActiveCharacterPresenter, Is.Null);
            Assert.That(Get<bool>("bootBlocked"), Is.True);
            Assert.That(bootstrap.AmbienceSource, Is.Null);
            Assert.That(File.ReadAllBytes(bootSavePath), Is.EqualTo(bytes));
            Assert.That(File.Exists(BadCopyPath(bootSavePath)), Is.False);
            Assert.That(File.Exists(bootSavePath + ".tmp"), Is.False);
            Assert.That(File.Exists(SharedCampaignPath), Is.False);
            AssertNoBootstrapSubscription("CommandRequested");
            AssertNoBootstrapSubscription("GateAdvanceRequested");
            // Start must return before touching a presenter or scheduling the Cubism visibility task.
            Set("presenter", presenter);
            Invoke("Start");
            Assert.That(presenter.ShowCalls, Is.Zero);
            Assert.That(presenter.IdleCalls, Is.Zero);
            Set("presenter", null);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Awake_RestoreConstructorFailure_QuarantinesSaveAndStartsFresh()
        {
            var snapshot = Day1Fixtures.CreateCompleteDay().Snapshot;
            snapshot.day = 4;
            snapshot.phase = Day1Phase.Intro;
            snapshot.completedNights = Day1Fixtures.CompletedNightsBefore(4);
            snapshot.flags.Set("sakiko_stance", "not_yet");
            var rejectedBytes = ConfigureRealAwake(snapshot, new[]
            {
                ShippedNight(2), ShippedNight(3), ShippedNight(4)
            });
            var staticTier = host.AddComponent<StaticCharacterPresenter>();
            Set("staticPresenter", staticTier);
            var expectedReport = Day1PresenterChain.Build(PresenterMode.FramePrimary,
                null, null, staticTier).BuildReport;
            LogAssert.Expect(LogType.Warning, new Regex(
                @"^Day1Bootstrap kept a copy of the rejected save at .* \(the saved night could not be rebuilt: " +
                Regex.Escape("A closed night must have completed its narrative.") + @"\)$"));
            LogAssert.Expect(LogType.Log, "Day1Bootstrap saved at phase Intro");
            LogAssert.Expect(LogType.Warning, "Day1Bootstrap started without a save: the saved night could not be rebuilt: " +
                "A closed night must have completed its narrative.");
            LogAssert.Expect(LogType.Warning, "Day1Bootstrap: " + expectedReport);
            LogAssert.Expect(LogType.Warning, "Day1Bootstrap has no ambience clip assigned, so the " +
                "volume slider drives a silent gain. This is the fallback path: " +
                "normal builds wire 竹涧忘忧 via Day1SceneBuilder.");

            Invoke("Awake");

            Assert.That(bootstrap.Flow, Is.Not.Null);
            Assert.That(bootstrap.Content.title, Is.EqualTo(firstNight.title));
            Assert.That(bootstrap.Content.customer.id, Is.EqualTo(firstNight.customer.id));
            Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(1));
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));
            Assert.That(Get<string>("pendingNotice"), Is.EqualTo(Day1BadSavePolicy.NoticeText));
            Assert.That(File.ReadAllBytes(BadCopyPath(bootSavePath)), Is.EqualTo(rejectedBytes));
            Assert.That(File.ReadAllBytes(bootSavePath), Is.Not.EqualTo(rejectedBytes));
            Assert.That(File.Exists(bootSavePath + ".tmp"), Is.False);
            Assert.That(File.Exists(SharedCampaignPath), Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Awake_RestoresSavedNightContentAndEarnedStatsWithoutResettingToIncomingInitial()
        {
            var incoming = ShippedNight(2);
            var expected = Day1ContentLoader.Load(incoming.text, DayContentShape.ForDay(2));
            var snapshot = EarnedNightTwoSnapshot();
            var bytes = ConfigureRealAwake(snapshot, new[] { incoming });
            var staticTier = host.AddComponent<StaticCharacterPresenter>();
            Set("staticPresenter", staticTier);
            var expectedReport = Day1PresenterChain.Build(PresenterMode.FramePrimary,
                null, null, staticTier).BuildReport;
            // Registered in the order Awake prints them: the restore line comes from Awake itself,
            // the chain and ambience diagnostics come after it.
            LogAssert.Expect(LogType.Log, "Day1Bootstrap restored a validated save.");
            LogAssert.Expect(LogType.Warning, "Day1Bootstrap: " + expectedReport);
            LogAssert.Expect(LogType.Warning, "Day1Bootstrap has no ambience clip assigned, so the " +
                "volume slider drives a silent gain. This is the fallback path: " +
                "normal builds wire 竹涧忘忧 via Day1SceneBuilder.");

            Invoke("Awake");

            Assert.That(bootstrap.Flow, Is.Not.Null);
            Assert.That(Get<bool>("bootBlocked"), Is.False);
            Assert.That(bootstrap.Content.title, Is.EqualTo(expected.title));
            Assert.That(bootstrap.Content.customer.id, Is.EqualTo("eri"));
            Assert.That(Get<Day1Content>("firstNightContent").title, Is.EqualTo(firstNight.title));
            Assert.That(Get<int>("sessionSaveSchemaVersion"), Is.EqualTo(firstNight.saveSchemaVersion));
            var restored = bootstrap.Flow.Snapshot;
            Assert.That(restored.Day, Is.EqualTo(2));
            Assert.That(restored.Trust, Is.EqualTo(snapshot.Trust));
            Assert.That(restored.Stress, Is.EqualTo(snapshot.Stress));
            Assert.That(restored.Nostalgia, Is.EqualTo(snapshot.Nostalgia));
            Assert.That(restored.Trust, Is.Not.EqualTo(bootstrap.Content.customer.initial.trust));
            AssertCampaignMemory(snapshot, restored);
            Assert.That(restored.CompletedNights[0].Title, Is.EqualTo(snapshot.CompletedNights[0].Title));
            Assert.That(restored.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(restored.Grade, Is.EqualTo(snapshot.Grade));
            Assert.That(view.FeedbackPanel.activeSelf, Is.True);
            Assert.That(view.FeedbackTitleText.text, Does.Contain(expected.teaProfile.gradeFeedback.A.title));
            Assert.That(view.CurrentSettings.SameAs(snapshot.Settings), Is.True);
            Assert.That(bootstrap.ProductionAudio, Is.Not.Null);
            Assert.That(bootstrap.DeviceAudioPreferences.Current.master,
                Is.EqualTo(snapshot.Settings.VolumeForAudio).Within(0.0001f));
            Assert.That(bootstrap.AmbienceSource.outputAudioMixerGroup, Is.Not.Null);
            Assert.That(bootstrap.AmbienceSource.volume, Is.EqualTo(1f),
                "The mixer applies the independent device preference; the source must not apply the legacy volume again.");
            Assert.That(File.ReadAllBytes(bootSavePath), Is.EqualTo(bytes), "restore is not an opening write");
            Assert.That(File.Exists(BadCopyPath(bootSavePath)), Is.False);
            Assert.That(File.Exists(SharedCampaignPath), Is.False);
            Assert.That(Get<string>("legacySavePath"), Is.EqualTo(bootSavePath));
            Assert.That(Get<string>("campaignSavePath"), Is.EqualTo(SharedCampaignPath));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ServiceDrafts_SuccessfulGatePublication_ResetsTeaAndJournal()
        {
            ServiceDraftsChangeTeaControls();
            Bind(CompleteOutgoing(false), firstNight, new[] { ShippedNight(2) });
            view.JournalInput.text = "离开第一夜前的草稿";
            ServiceDraftsAssert("black", "honey", 90, 30, "离开第一夜前的草稿");

            Invoke("OnGateAdvanceRequested");

            Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(2));
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));
            ServiceDraftsAssert("white", "osmanthus", 80, 60, "");
            Assert.That(store.Saved, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ServiceDrafts_NewGamePublication_ResetsTeaAndJournal()
        {
            ServiceDraftsChangeTeaControls();
            Bind(CompleteOutgoing(false), firstNight, Array.Empty<TextAsset>());
            view.JournalInput.text = "新游戏前的草稿";
            ServiceDraftsAssert("black", "honey", 90, 30, "新游戏前的草稿");
            var outgoing = bootstrap.Flow;
            LogAssert.Expect(LogType.Log, "Day1Bootstrap saved at phase Intro");

            Invoke("OnNewGameRequested");

            Assert.That(bootstrap.Flow, Is.Not.SameAs(outgoing));
            Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(1));
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));
            ServiceDraftsAssert("white", "osmanthus", 80, 60, "");
            Assert.That(store.DeleteCalls, Is.EqualTo(1));
            Assert.That(store.Saved.Count, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ServiceDrafts_FailedGatePublication_RetainsTeaAndJournal()
        {
            ServiceDraftsChangeTeaControls();
            var outgoing = CompleteOutgoing(false);
            Bind(outgoing, firstNight, Array.Empty<TextAsset>());
            view.JournalInput.text = "切换失败时保留草稿";
            ServiceDraftsAssert("black", "honey", 90, 30, "切换失败时保留草稿");
            var before = JsonUtility.ToJson(outgoing.Snapshot);
            ExpectNightWarning(2);

            Invoke("OnGateAdvanceRequested");

            AssertRetained(outgoing, firstNight, before, "切换失败时保留草稿");
            ServiceDraftsAssert("black", "honey", 90, 30, "切换失败时保留草稿");
            Assert.That(store.DeleteCalls, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ServiceDrafts_FailedNewGameDeletion_RetainsTeaAndJournal()
        {
            ServiceDraftsChangeTeaControls();
            var outgoing = CompleteOutgoing(false);
            Bind(outgoing, firstNight, Array.Empty<TextAsset>());
            view.JournalInput.text = "新游戏失败时保留草稿";
            ServiceDraftsAssert("black", "honey", 90, 30, "新游戏失败时保留草稿");
            var before = JsonUtility.ToJson(outgoing.Snapshot);
            store.DeleteError = new UnauthorizedAccessException("SERVICE-DRAFT-DELETE-DENIED");
            LogAssert.Expect(LogType.Warning,
                new Regex(@"^Day1Bootstrap[^\r\n]*SERVICE-DRAFT-DELETE-DENIED[^\r\n]*$"));

            Invoke("OnNewGameRequested");

            AssertRetained(outgoing, firstNight, before, "新游戏失败时保留草稿");
            ServiceDraftsAssert("black", "honey", 90, 30, "新游戏失败时保留草稿");
            Assert.That(store.DeleteCalls, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        private void ServiceDraftsChangeTeaControls()
        {
            var drafting = Day1Fixtures.CreateReadyFlow();
            Assert.That(drafting.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Day1Fixtures.OpenAndResolveConversation(drafting, "preserve_variants");
            Assert.That(drafting.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            view.Render(drafting.Snapshot, firstNight);
            foreach (var path in new[] { "TeaPanel/BaseRow/Base:black",
                "TeaPanel/AddonRow/Addon:honey", "TeaPanel/TemperatureRow/Temperature:90",
                "TeaPanel/SteepRow/Steep:30" })
            {
                var node = view.transform.Find(path);
                Assert.That(node, Is.Not.Null, "existing tea control: " + path);
                node.GetComponent<Button>().onClick.Invoke();
            }
        }

        private void ServiceDraftsAssert(string baseId, string addonId, int temperature,
            int steep, string journal)
        {
            Assert.That(ServiceDraftsSelectedId("SelectedBaseId", "selectedBase"), Is.EqualTo(baseId));
            Assert.That(ServiceDraftsSelectedId("SelectedAddonId", "selectedAddon"), Is.EqualTo(addonId));
            Assert.That(view.SelectedTemperature, Is.EqualTo(temperature));
            Assert.That(view.SelectedSteepSeconds, Is.EqualTo(steep));
            Assert.That(view.JournalInput.text, Is.EqualTo(journal));
        }

        private string ServiceDraftsSelectedId(string propertyName, string fieldName)
        {
            var property = typeof(Day1View).GetProperty(propertyName,
                BindingFlags.Public | BindingFlags.Instance);
            if (property != null) return (string)property.GetValue(view);
            var field = typeof(Day1View).GetField(fieldName, PrivateInstance);
            Assert.That(field, Is.Not.Null, "existing tea draft field: " + fieldName);
            return (string)field.GetValue(view);
        }

        private string LegacyPath => Path.Combine(directory, "legacy.json");
        private string CampaignPath => Path.Combine(directory, "campaign.json");
        private static string FixtureSaveDirectory => Day1SaveSlots.ResolveDirectory(Application.persistentDataPath, Environment.GetCommandLineArgs());

        private static string SharedCampaignPath => Path.Combine(FixtureSaveDirectory,
            Day1SaveSlots.CampaignFileName);

        private Day1Flow CompleteOutgoing(bool autoSave)
        {
            // Use actual canonical gameplay to reach SliceComplete, then rebind its validated snapshot.
            var played = Day1Fixtures.CreateCompleteDay();
            var outgoing = new Day1Flow(firstNight, catalog, played.Snapshot);
            Assert.That(outgoing.Dispatch(Day1Command.UpdateSettings(autoSave, false, 0.37f,
                PresenterMode.FramePrimary)).Accepted, Is.True);
            Assert.That(outgoing.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
            Assert.That(outgoing.Snapshot.facts, Is.Not.Empty);
            Assert.That(outgoing.Snapshot.Understanding, Is.GreaterThan(0));
            return outgoing;
        }

        private Day1Snapshot EarnedNightTwoSnapshot()
        {
            var played = CompleteOutgoing(true);
            Assert.That(played.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted, Is.True);
            var snapshot = played.Snapshot;
            var incoming = Day1ContentLoader.Load(ShippedNight(2).text, DayContentShape.ForDay(2));
            snapshot.trust = incoming.customer.initial.trust;
            snapshot.stress = incoming.customer.initial.stress;
            snapshot.nostalgia = incoming.customer.initial.nostalgia;
            var secondNight = new Day1Flow(incoming, catalog, snapshot);
            // Earn the restored values through Day 2's observation, choice and ideal brew.
            Day1Fixtures.WalkToReady(secondNight);
            Assert.That(secondNight.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Day1Fixtures.OpenAndResolveConversation(secondNight, incoming.conversation.choices[0].id);
            Assert.That(secondNight.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            var ideal = incoming.teaProfile.ideal;
            Assert.That(secondNight.Dispatch(Day1Command.Brew(new TeaSelection(
                ideal.@base, ideal.addon, ideal.temperature[0], ideal.steep[0]))).Accepted, Is.True);
            Assert.That(secondNight.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(secondNight.Snapshot.Grade, Is.EqualTo("A"));
            Assert.That(secondNight.Snapshot.Trust, Is.Not.EqualTo(incoming.customer.initial.trust));
            Assert.That(secondNight.Snapshot.Stress, Is.Not.EqualTo(incoming.customer.initial.stress));
            Assert.That(secondNight.Snapshot.Nostalgia, Is.Not.EqualTo(incoming.customer.initial.nostalgia));
            return secondNight.Snapshot;
        }

        private void Bind(Day1Flow online, Day1Content onlineContent, TextAsset[] slots)
        {
            Set("flow", online);
            Set("content", onlineContent);
            Set("firstNightContent", firstNight);
            Set("sessionSaveSchemaVersion", firstNight.saveSchemaVersion);
            Set("catalog", catalog);
            Set("saveStore", store);
            Set("presenter", presenter);
            Set("nightJson", slots);
            Set("legacySavePath", LegacyPath);
            Set("campaignSavePath", CampaignPath);
            Set("bootBlocked", false);
            Set("presenterChain", Day1PresenterChain.Build(PresenterMode.FramePrimary,
                null, null, presenter));
            view.ApplySettings(online.Snapshot.Settings);
            view.Render(online.Snapshot, onlineContent);
        }

        private byte[] ConfigureRealAwake(Day1Snapshot snapshot, TextAsset[] slots)
        {
            // Awake resolves the fixed shared campaign name before the custom legacy name.
            // An existing file or sidecar makes this fixture unsafe; leave it completely untouched.
            if (File.Exists(SharedCampaignPath) || Directory.Exists(SharedCampaignPath) ||
                File.Exists(SharedCampaignPath + ".tmp") || File.Exists(BadCopyPath(SharedCampaignPath)))
                Assert.Ignore("Real Awake fixture requires an absent shared campaign slot and sidecars; " +
                    "existing application saves are never moved or replaced.");
            if (!Directory.Exists(FixtureSaveDirectory))
                Assert.Ignore("Real Awake fixture requires an existing persistentDataPath directory.");

            var uniquePath = Path.Combine(FixtureSaveDirectory,
                "t21b-test-" + Guid.NewGuid().ToString("N") + ".json");
            // CreateNew refuses an unexpected existing file. Register cleanup only after we own it.
            using (var stream = new FileStream(uniquePath, FileMode.CreateNew, FileAccess.Write))
            {
                bootSavePath = uniquePath;
                var bytes = new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(snapshot));
                stream.Write(bytes, 0, bytes.Length);
            }
            Set("day1Json", Asset(TestFiles.Read(Day1Fixtures.CanonicalContentPath), "day1"));
            Set("teaJson", Asset(TestFiles.Read("Assets/NeonTeahouse/Data/tea.json"), "tea"));
            Set("saveFileName", Path.GetFileName(uniquePath));
            Set("nightJson", slots);
            // Boot tests must not read or write the shared device preference file.
            var devicePreferences = new AudioPreferencesService(new MemoryAudioPreferencesStore());
            devicePreferences.Initialize(snapshot.Settings.VolumeForAudio);
            Set("deviceAudioPreferences", devicePreferences);
            // Avoid loading sequence-frame assets; this fixture tests boot content/save routing.
            Set("framePresenterAttempted", true);
            return File.ReadAllBytes(uniquePath);
        }

        private void AssertRetained(Day1Flow online, Day1Content onlineContent, string snapshot, string input)
        {
            Assert.That(bootstrap.Flow, Is.SameAs(online));
            Assert.That(bootstrap.Content, Is.SameAs(onlineContent));
            Assert.That(JsonUtility.ToJson(online.Snapshot), Is.EqualTo(snapshot));
            Assert.That(view.JournalInput.text, Is.EqualTo(input));
            Assert.That(store.Saved, Is.Empty);
        }

        private static void AssertCampaignMemory(Day1Snapshot before, Day1Snapshot after)
        {
            Assert.That(JsonUtility.ToJson(after.Flags), Is.EqualTo(JsonUtility.ToJson(before.Flags)));
            Assert.That(after.PreservationFlag, Is.EqualTo(before.PreservationFlag));
            Assert.That(after.facts, Is.EqualTo(before.facts));
            Assert.That(after.Understanding, Is.EqualTo(before.Understanding));
            Assert.That(after.MemoryProgress, Is.EqualTo(before.MemoryProgress));
            Assert.That(after.Settings.SameAs(before.Settings), Is.True);
        }

        private void WriteRetainedSlots()
        {
            File.WriteAllText(LegacyPath, "legacy-test-bytes");
            File.WriteAllText(CampaignPath, "campaign-test-bytes");
        }

        private void AssertBothSlotsExist()
        {
            Assert.That(File.Exists(LegacyPath), Is.True, "injected Delete must run before real deletion");
            Assert.That(File.Exists(CampaignPath), Is.True, "injected Delete must run before real deletion");
        }

        private void AssertNoBootstrapSubscription(string eventName)
        {
            var field = typeof(Day1View).GetField(eventName, PrivateInstance);
            Assert.That(field, Is.Not.Null, "expected the existing view event backing field " + eventName);
            var subscribers = field.GetValue(view) as Delegate;
            if (subscribers == null) return;
            foreach (var subscriber in subscribers.GetInvocationList())
                Assert.That(subscriber.Target, Is.Not.SameAs(bootstrap));
        }

        private static void ExpectNightWarning(int night)
        {
            // Wording is not fixed by the contract. Two established prefixes can carry a night
            // number: "Day1Bootstrap ..." for a boot or slot diagnostic, and the flow-rejection
            // channel's "Day1 command rejected: ..." for a gate press the integration inputs
            // refused. Match exactly one warning line naming the requested night, whichever channel
            // it came from, rather than ignoring warnings or accepting any log.
            // The case-insensitivity is inline rather than a RegexOptions argument: this runner
            // compares the pattern it is given, and a capital-N "Night 2" from the resolver's
            // prefix was silently unmatched while the lowercase form passed.
            LogAssert.Expect(LogType.Warning, new Regex(@"(?i)^(Day1Bootstrap|Day1 command rejected)" +
                @"[^\r\n]*\bnight\s*[:=]?\s*" + night + @"\b[^\r\n]*$"));
        }

        private TextAsset ShippedNight(int night)
        {
            var asset = Asset(TestFiles.Read("Assets/NeonTeahouse/Data/day" + night + ".json"),
                "day" + night);
            Day1ContentLoader.Load(asset.text, DayContentShape.ForDay(night));
            return asset;
        }

        private TextAsset Asset(string json, string name)
        {
            var asset = new TextAsset(json) { name = name };
            assets.Add(asset);
            return asset;
        }

        private static string BadCopyPath(string path) => Path.Combine(Path.GetDirectoryName(path),
            Path.GetFileNameWithoutExtension(path) + ".bad" + Path.GetExtension(path));

        private void Set(string name, object value)
        {
            var field = typeof(Day1Bootstrap).GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "required bootstrap field: " + name);
            field.SetValue(bootstrap, value);
        }

        private T Get<T>(string name)
        {
            var field = typeof(Day1Bootstrap).GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "required bootstrap field: " + name);
            return (T)field.GetValue(bootstrap);
        }

        private void Invoke(string name)
        {
            var method = typeof(Day1Bootstrap).GetMethod(name, PrivateInstance);
            Assert.That(method, Is.Not.Null, "required private bootstrap handler: " + name);
            try
            {
                method.Invoke(bootstrap, null);
            }
            catch (TargetInvocationException exception)
            {
                // Preserve the actual handler exception for filesystem failure assertions.
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(
                    exception.InnerException ?? exception).Throw();
                throw;
            }
        }

        // These are local recording doubles implementing the real interfaces, not shared fixtures.
        private sealed class RecordingStore : IDay1SaveStore
        {
            public readonly List<Day1Snapshot> Saved = new List<Day1Snapshot>();
            public int DeleteCalls;
            public Action OnDelete;
            public Exception DeleteError;
            public bool HasSave => true;
            public void Save(Day1Snapshot snapshot) => Saved.Add(snapshot.Clone());
            public bool TryLoad(out Day1Snapshot snapshot, out string error)
            {
                snapshot = null;
                error = "recording store does not load";
                return false;
            }
            public BadSaveDisposition QuarantineRejectedSave(out string badCopyPath, out string error)
            {
                badCopyPath = null;
                error = null;
                return BadSaveDisposition.NothingToQuarantine;
            }
            public void Delete()
            {
                DeleteCalls++;
                OnDelete?.Invoke();
                if (DeleteError != null) throw DeleteError;
            }
        }

        private sealed class RecordingPresenter : ICharacterPresenter, ITaggableCharacterPresenter
        {
            public readonly List<CharacterExpression> Expressions = new List<CharacterExpression>();
            public readonly List<string> Motions = new List<string>();
            public readonly List<string> TaggedExpressions = new List<string>();
            public readonly List<CharacterGesture> Gestures = new List<CharacterGesture>();
            public bool CanServe(string tag) => true;
            public void PlayTaggedMotion(string tag, bool loop)
            {
                Assert.That(loop, Is.False);
                Motions.Add(tag);
            }
            public void PlayTaggedExpression(string tag) => TaggedExpressions.Add(tag);
            public int ShowCalls;
            public int HideCalls;
            public int IdleCalls;
            public bool Visible { get; private set; }
            public bool IsReady => true;
            public void Show() { ShowCalls++; Visible = true; }
            public void Hide() { HideCalls++; Visible = false; }
            public void PlayIdle() => IdleCalls++;
            public void PlayGesture(CharacterGesture gesture) => Gestures.Add(gesture);
            public void SetExpression(CharacterExpression expression) => Expressions.Add(expression);
            public void SetSpeaking(bool speaking) { }
            public void StopAndReset() { }
        }
    }
}
