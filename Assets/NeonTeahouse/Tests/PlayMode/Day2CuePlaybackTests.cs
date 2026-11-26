using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using FengChuanXiangFrames;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    // Inactive injected bootstrap; legacy fixture cues, view, flow, frame textures and Update clock are real.
    // This suite preserves the frame-only legacy path; it does not verify production cue tables.
    // Captures use a 1920x1080 camera RenderTexture because batchmode keeps a 640x480 screen.
    public sealed class Day2CuePlaybackTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float WatchdogSeconds = 10f;
        private const string Thinking = "anon_thinking01";
        private const string Idle = "anon_idle01";
        private const string Smile = "exp_anon_smile01";
        private const string LegacyDay2CueJson = @"{
  ""schemaVersion"": 1,
  ""day"": 2,
  ""cues"": [
    { ""lineKey"": ""2.supportingBeat.0"", ""gestureTag"": ""anon_thinking01"" },
    { ""lineKey"": ""2.supportingBeat.1"", ""gestureTag"": ""anon_thinking01"" },
    { ""lineKey"": ""2.supportingBeat.2"", ""gestureTag"": ""anon_idle01"" },
    { ""lineKey"": ""2.intro.0"", ""gestureTag"": ""anon_idle01"" },
    { ""lineKey"": ""2.intro.1"", ""gestureTag"": ""anon_thinking01"" },
    { ""lineKey"": ""2.intro.2"", ""gestureTag"": ""anon_thinking01"" },
    { ""lineKey"": ""2.intro.3"", ""gestureTag"": ""anon_idle01"" },
    { ""lineKey"": ""2.intro.4"", ""gestureTag"": ""anon_thinking01"", ""expressionTag"": ""exp_anon_smile01"" },
    { ""lineKey"": ""2.departureVariant.0.0"", ""gestureTag"": ""anon_thinking01"" },
    { ""lineKey"": ""2.departureVariant.0.1"", ""gestureTag"": ""anon_idle01"", ""expressionTag"": ""exp_anon_smile01"" },
    { ""lineKey"": ""2.departureVariant.1.0"", ""gestureTag"": ""anon_thinking01"" },
    { ""lineKey"": ""2.departureVariant.1.1"", ""gestureTag"": ""anon_idle01"", ""expressionTag"": ""exp_anon_smile01"" },
    { ""lineKey"": ""2.departure.0"", ""gestureTag"": ""anon_thinking01"" },
    { ""lineKey"": ""2.departure.1"", ""gestureTag"": ""anon_idle01"", ""expressionTag"": ""exp_anon_smile01"" }
  ]
}";
        private readonly List<TextAsset> assets = new List<TextAsset>();
        private GameObject canvasObject;
        private GameObject bootstrapHost;
        private GameObject frameHost;
        private GameObject staticHost;
        private Canvas canvas;
        private Day1Bootstrap bootstrap;
        private Day1View view;
        private FengFrameCharacterPresenter frame;
        private FengChuanXiangFramePlayer player;
        private StaticCharacterPresenter staticPresenter;
        private Day1Content firstNight;
        private Day1Content secondNight;
        private TeaCatalog catalog;
        private TextAsset secondNightAsset;
        private TextAsset sidecar;
        private Day1CueTable expectedCues;
        private CountingMemoryStore store;
        private Action<Day1Command> commandHandler;
        private Action menuHandler;
        private Action continueHandler;
        private Ledger ledger;
        private string evidenceDirectory;
        private float previousTimeScale;
        private bool screenStateCaptured;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ledger = null;
            store = null;
            evidenceDirectory = null;
            previousTimeScale = Time.timeScale;
            screenStateCaptured = true;
            Time.timeScale = 1f;

            var evidenceRoot = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(evidenceRoot, Is.Not.Null.And.Not.Empty,
                "Set DAY1_EVIDENCE_DIR to an isolated evidence directory before running this suite.");
            evidenceDirectory = Path.Combine(Path.GetFullPath(evidenceRoot),
                "day2-legacy-frame-cues-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(evidenceDirectory);
            ledger = new Ledger
            {
                test = TestContext.CurrentContext.Test.Name,
                startedUtc = DateTime.UtcNow.ToString("o"),
                unityVersion = Application.unityVersion,
                platform = Application.platform.ToString(),
                graphicsDevice = SystemInfo.graphicsDeviceType.ToString(),
                timing = "Update at timeScale 1; bounded realtime waits. Capture alone pauses timeScale. " +
                    "Frame skips depend on the graphics host.",
                captureMethod = "Camera.Render into 1920x1080 RenderTexture; 1:1 canvas pin; not native Game View.",
                captureWidth = 1920,
                captureHeight = 1080,
                scope = "Private 14-row legacy frame cue fixture; no production cue table verification. " +
                    "Inactive injected bootstrap; no Awake, scene boot, shared save access, " +
                    "Live2D, guest-model fidelity or static sprite visual verification."
            };

            firstNight = Day1ContentLoader.Load(ReadData("day1.json"), DayContentShape.ForDay(1));
            secondNightAsset = Asset(ReadData("day2.json"), "day2");
            secondNight = Day1ContentLoader.Load(secondNightAsset.text, DayContentShape.ForDay(2));
            catalog = TeaCatalog.Load(ReadData("tea.json"));
            sidecar = Asset(LegacyDay2CueJson, "day2.legacy-frame-fixture.cues");
            expectedCues = Day1CueTable.Load(sidecar.name, sidecar.text);
            Assert.That(expectedCues.Count, Is.EqualTo(14), "the private legacy fixture retains all old cue rows");
            Assert.That(expectedCues.ValidateAgainst(secondNight), Is.Empty);

            canvasObject = new GameObject("Day2CueCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvas.transform);
            Assert.That(view.gameObject.activeInHierarchy, Is.True);

            bootstrapHost = new GameObject("Day2CueInactiveBootstrap");
            bootstrapHost.SetActive(false);
            bootstrap = bootstrapHost.AddComponent<Day1Bootstrap>();
            Assert.That(bootstrap.Flow, Is.Null, "inactive AddComponent must not invoke Awake");
            Assert.That(bootstrap.IsSaveStoreBound, Is.False);
            Assert.That(bootstrap.AmbienceSource, Is.Null);
            store = new CountingMemoryStore();
            Set(bootstrap, "view", view);
            Set(bootstrap, "saveStore", store);
            Set(bootstrap, "firstNightContent", firstNight);
            Set(bootstrap, "sessionSaveSchemaVersion", firstNight.saveSchemaVersion);
            Set(bootstrap, "catalog", catalog);
            Set(bootstrap, "nightJson", new[] { secondNightAsset });
            Set(bootstrap, "nightCueJson", new TextAsset[] { null, sidecar, null, null });
            Set(bootstrap, "resumableSaveAvailable", true);
            // No paths are supplied: neither the store nor this fixture can touch a save file.
            Assert.That(Get<string>(bootstrap, "legacySavePath"), Is.Null);
            Assert.That(Get<string>(bootstrap, "campaignSavePath"), Is.Null);

            frameHost = new GameObject("Day2CueRealFramePresenter");
            frame = frameHost.AddComponent<FengFrameCharacterPresenter>();
            frame.SetNight(2);
            Assert.That(frame.TryBuild(canvas), Is.True, frame.BuildReport);
            player = canvas.GetComponentInChildren<FengChuanXiangFramePlayer>(true);
            Assert.That(player, Is.Not.Null);
            Assert.That(player.IsInitialized, Is.True);
            Assert.That(player.CurrentTexture, Is.Not.Null);
            ledger.library = player.Library.BuildReport();
            Set(bootstrap, "framePresenter", frame);
            Set(bootstrap, "framePresenterAttempted", true);

            // Only the real static component's chain contract is exercised, not sprite artwork.
            staticHost = new GameObject("Day2CueStaticTier", typeof(SpriteRenderer));
            staticPresenter = staticHost.AddComponent<StaticCharacterPresenter>();
            Set(staticPresenter, "spriteRenderer", staticHost.GetComponent<SpriteRenderer>());
            Set(bootstrap, "staticPresenter", staticPresenter);
            var chain = Day1PresenterChain.Build(PresenterMode.FramePrimary, frame, null, staticPresenter);
            Set(bootstrap, "presenterChain", chain);
            Set(bootstrap, "presenter", chain.Presenter);
            chain.Presenter.Show();

            commandHandler = (Action<Day1Command>)Delegate.CreateDelegate(typeof(Action<Day1Command>),
                bootstrap, Method("OnCommandRequested"));
            menuHandler = (Action)Delegate.CreateDelegate(typeof(Action), bootstrap, Method("OnMenuOpenRequested"));
            continueHandler = (Action)Delegate.CreateDelegate(typeof(Action), bootstrap, Method("OnContinueRequested"));
            view.CommandRequested += commandHandler;
            view.MenuOpenRequested += menuHandler;
            view.ContinueRequested += continueHandler;
            yield return null;
            AssertIsolated();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            try
            {
                if (view != null)
                {
                    view.CommandRequested -= commandHandler;
                    view.MenuOpenRequested -= menuHandler;
                    view.ContinueRequested -= continueHandler;
                }
                if (ledger != null)
                {
                    ledger.finishedUtc = DateTime.UtcNow.ToString("o");
                    ledger.result = TestContext.CurrentContext.Result.Outcome.Status.ToString();
                    ledger.storeOperations = store == null ? 0 : store.Operations;
                    File.WriteAllText(Path.Combine(evidenceDirectory, "visible-line-ledger.json"),
                        JsonUtility.ToJson(ledger, true));
                }
                if (store != null) Assert.That(store.Operations, Is.Zero, "all save-store operations are counted");
            }
            finally
            {
                if (bootstrapHost != null) Object.Destroy(bootstrapHost);
                if (canvasObject != null) Object.Destroy(canvasObject);
                if (frameHost != null) Object.Destroy(frameHost);
                if (staticHost != null) Object.Destroy(staticHost);
                foreach (var asset in assets) if (asset != null) Object.Destroy(asset);
                assets.Clear();
                if (screenStateCaptured)
                {
                    Time.timeScale = previousTimeScale;
                }
            }
            // Evidence is retained. There is deliberately no file deletion, save search or scene load.
            yield return null;
        }

        [UnityTest]
        public IEnumerator LegacyFixture_Opening_Variants_UsesOriginalPositionsAndRealPlayback()
        {
            yield return VerifyOpening("preserve_variants", "variants", 0);
        }

        [UnityTest]
        public IEnumerator LegacyFixture_Opening_Consent_UsesOriginalPositionsAndRealPlayback()
        {
            yield return VerifyOpening("ask_witnesses", "consent", 1);
        }

        [UnityTest]
        public IEnumerator LegacyFixture_Departure_Kept_UsesOriginalVariantAndReplaysSmile()
        {
            yield return VerifyDeparture("preserve_variants", "keep_without_signing", "kept", 0);
        }

        [UnityTest]
        public IEnumerator LegacyFixture_Departure_Waiting_UsesOriginalVariantAndReplaysSmile()
        {
            yield return VerifyDeparture("ask_witnesses", "wait_under_lamp", "waiting", 1);
        }

        private IEnumerator VerifyOpening(string firstChoice, string preservation, int supportingIndex)
        {
            Bind(EarnedNightTwoOpening(firstChoice));
            Assert.That(bootstrap.Flow.Snapshot.Flags.Get("day1_preservation"), Is.EqualTo(preservation));
            RefreshLine();
            var loaded = Get<Day1CueTable>(bootstrap, "cueTable");
            Assert.That(loaded, Is.Not.Null, "Render must load the private legacy fixture sidecar itself");
            Assert.That(loaded, Is.Not.SameAs(expectedCues), "the expected table was not injected");
            Assert.That(loaded.AssetName, Is.EqualTo(sidecar.name));
            Assert.That(loaded.Count, Is.EqualTo(expectedCues.Count));
            AssertVisible("2.supportingBeat." + supportingIndex,
                SupportingLine(supportingIndex), Thinking, null);
            Assert.That(Get<TextAsset>(bootstrap, "cueAsset"), Is.SameAs(sidecar));
            yield return VerifySameKeyDoesNotRestart();
            yield return Capture(preservation + "-supporting-original-" + supportingIndex);

            Advance("2.supportingBeat.2", SupportingLine(2), Idle, null);
            Advance("2.intro.0", secondNight.introLines[0], Idle, null);
            Advance("2.intro.1", secondNight.introLines[1], Thinking, null);
            yield return WaitForProgress(Thinking);
            var plays = player.Sequencer.MotionPlays;
            var previousFrame = player.CurrentFrame;
            Assert.That(previousFrame, Is.GreaterThan(0));
            Advance("2.intro.2", secondNight.introLines[2], Thinking, null);
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(plays + 1),
                "different original key with the same JSON tag must restart the motion");
            Assert.That(player.CurrentFrame, Is.Zero, "new line starts the same group at frame zero");
            Record("different-key-same-tag-restart");
            yield return VerifySameKeyDoesNotRestart();
            Advance("2.intro.3", secondNight.introLines[3], Idle, null);
            yield return VerifyModeCatchup();
            yield return VerifySameKeyDoesNotRestart();
            yield return Capture(preservation + "-intro-smile");
            yield return VerifyContinueReplaysCue();
            AssertIsolated();
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator VerifyDeparture(string firstChoice, string secondChoice, string letter, int variant)
        {
            // As in EarnedNightTwoSnapshot, earn observation/choice/ideal brew, then restore that
            // validated snapshot. No phase, grade, cursor or flag is fabricated for either branch.
            Bind(EarnedNightTwoSnapshot(firstChoice, secondChoice));
            Assert.That(bootstrap.Flow.Snapshot.Flags.Get("letter_status"), Is.EqualTo(letter));
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            RefreshLine();
            AssertGroup(Smile, true);
            var continueButton = view.FeedbackPanel.transform.Find("ContinueButton").GetComponent<Button>();
            while (view.ScreenTransitionBlocked) yield return null;
            Press(continueButton);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Departure));
            AssertDialogueAndCue("2.departureVariant." + variant + ".0",
                secondNight.departureVariants[variant].lines[0], Thinking, null);
            AssertPresenterVisibility(true);
            Assert.That(player.Sequencer.MotionGroup.Slug, Is.EqualTo(Thinking));
            AssertGroup(Smile, true);
            AssertCurrentTexture();
            Record("phase-default-relieved-survives-new-key-motion");
            yield return VerifySameKeyDoesNotRestart();
            yield return Capture(letter + "-departure-original-variant-" + variant);
            Advance("2.departureVariant." + variant + ".1",
                secondNight.departureVariants[variant].lines[1], Idle, Smile);
            yield return VerifySameKeyDoesNotRestart();
            yield return Capture(letter + "-variant-smile");

            // This row has only a JSON gesture; Departure's Relieved fallback supplies the smile.
            var expressions = player.Sequencer.ExpressionPlays;
            var motions = player.Sequencer.MotionPlays;
            Dispatch(bootstrap.Flow, Day1Command.AdvanceDeparture());
            var unchanged = SnapshotJson();
            Invoke("Render");
            Invoke("RefreshPresenterGesture");
            AssertVisible("2.departure.0", secondNight.departureLines[0], Thinking, null);
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions + 1));
            Assert.That(player.CurrentFrame, Is.Zero);
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            var ticks = player.Ticks;
            var advances = player.Sequencer.FrameAdvances;
            yield return WaitForProgress(Thinking);
            yield return WaitForSettledFade();
            AssertGroup(Thinking, false);
            Assert.That(player.CurrentFrame, Is.GreaterThan(0));
            Assert.That(player.Ticks, Is.GreaterThan(ticks));
            Assert.That(player.Sequencer.FrameAdvances, Is.GreaterThan(advances));
            AssertCurrentTexture();
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions + 1));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            AssertUnchanged(unchanged);
            Record("smile-interrupted-by-current-line-motion");
            yield return Capture(letter + "-departure-intermediate-motion");
            AssertGroup(Thinking, false);
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions + 1));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            AssertUnchanged(unchanged);
            Invoke("RefreshPresenterExpression", false);
            AssertGroup(Smile, true);
            Assert.That(player.CurrentFrame, Is.Zero);
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions + 1));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions + 1),
                "motion interruption must permit the same smile accent to play again");
            AssertUnchanged(unchanged);
            Record("phase-default-relieved-replays-smile-after-motion");
            yield return VerifySameKeyDoesNotRestart();
            Advance("2.departure.1", secondNight.departureLines[1], Idle, Smile);
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions + 2));
            yield return VerifySameKeyDoesNotRestart();
            yield return VerifyContinueReplaysCue();
            yield return Capture(letter + "-departure-final-smile");
            AssertIsolated();
            LogAssert.NoUnexpectedReceived();
        }

        private Day1Snapshot EarnedNightTwoOpening(string firstChoice)
        {
            var played = new Day1Flow(firstNight, catalog);
            Dispatch(played, Day1Command.UpdateSettings(false, true, 0.37f, PresenterMode.FramePrimary));
            PlayToFeedback(played, firstNight, firstChoice);
            Dispatch(played, Day1Command.ContinueFeedback());
            AdvanceToEnd(played, Day1Phase.Departure, Day1Command.AdvanceDeparture);
            Dispatch(played, Day1Command.OpenBackroom());
            Dispatch(played, Day1Command.SaveJournal("Day 2 cue playback: earned first-night completion."));
            Dispatch(played, Day1Command.CommitDayAndAdvance());
            var next = played.Snapshot;
            // The production gate also replaces only these incoming guest initials after commit.
            next.trust = secondNight.customer.initial.trust;
            next.stress = secondNight.customer.initial.stress;
            next.nostalgia = secondNight.customer.initial.nostalgia;
            var incoming = new Day1Flow(secondNight, catalog, next);
            Assert.That(incoming.Snapshot.Day, Is.EqualTo(2));
            Assert.That(incoming.Snapshot.CompletedNights.Count, Is.EqualTo(1));
            Assert.That(incoming.Snapshot.CompletedNights[0].Title, Is.EqualTo(firstNight.title));
            Assert.That(incoming.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));
            Assert.That(incoming.Snapshot.Settings.AutoSave, Is.False);
            return incoming.Snapshot;
        }

        private Day1Snapshot EarnedNightTwoSnapshot(string firstChoice, string secondChoice)
        {
            var played = new Day1Flow(secondNight, catalog, EarnedNightTwoOpening(firstChoice));
            PlayToFeedback(played, secondNight, secondChoice);
            var earned = played.Snapshot;
            Assert.That(earned.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(earned.Grade, Is.EqualTo("A"));
            Assert.That(earned.Trust, Is.Not.EqualTo(secondNight.customer.initial.trust));
            Assert.That(earned.Stress, Is.Not.EqualTo(secondNight.customer.initial.stress));
            Assert.That(earned.Nostalgia, Is.Not.EqualTo(secondNight.customer.initial.nostalgia));
            return earned;
        }

        private static void PlayToFeedback(Day1Flow flow, Day1Content content, string choice)
        {
            AdvanceToEnd(flow, Day1Phase.Intro, Day1Command.AdvanceOpening);
            Dispatch(flow, Day1Command.Observe());
            Dispatch(flow, Day1Command.ReturnToReady());
            Dispatch(flow, Day1Command.OpenConversation());
            for (var index = 0; index < content.conversation.previewLines.Length; index++)
                Dispatch(flow, Day1Command.AdvanceConversation());
            Dispatch(flow, Day1Command.Choose(choice));
            Dispatch(flow, Day1Command.OpenBrewing());
            var ideal = content.teaProfile.ideal;
            Dispatch(flow, Day1Command.Brew(new TeaSelection(ideal.@base, ideal.addon,
                ideal.temperature[0], ideal.steep[0])));
        }

        private static void AdvanceToEnd(Day1Flow flow, Day1Phase phase, Func<Day1Command> command)
        {
            var guard = 0;
            while (flow.Snapshot.Phase == phase)
            {
                Assert.That(++guard, Is.LessThan(64), "real sequence did not terminate");
                Dispatch(flow, command());
            }
        }

        private static void Dispatch(Day1Flow flow, Day1Command command)
        {
            var result = flow.Dispatch(command);
            Assert.That(result.Accepted, Is.True, command.Type + ": " + result.Message);
        }

        private void Bind(Day1Snapshot snapshot)
        {
            Assert.That(snapshot.Settings.AutoSave, Is.False);
            Set(bootstrap, "flow", new Day1Flow(secondNight, catalog, snapshot));
            Set(bootstrap, "content", secondNight);
            view.ApplySettings(snapshot.Settings);
            view.CloseMenu();
        }

        private void RefreshLine()
        {
            var unchanged = SnapshotJson();
            Invoke("Render");
            Invoke("RefreshPresenterGesture");
            Invoke("RefreshPresenterExpression", false);
            AssertUnchanged(unchanged);
        }

        private void Advance(string key, DialogueLine line, string gesture, string expression)
        {
            var before = bootstrap.Flow.Snapshot;
            var expected = new Day1Flow(secondNight, catalog, before);
            Dispatch(expected, before.Phase == Day1Phase.Intro
                ? Day1Command.AdvanceOpening() : Day1Command.AdvanceDeparture());
            Press(view.AdvanceButton);
            Assert.That(SnapshotJson(), Is.EqualTo(JsonUtility.ToJson(expected.Snapshot)),
                "real button callback must dispatch exactly one matching flow command");
            AssertVisible(key, line, gesture, expression);
            Record("advance-button");
        }

        private static void Press(Button button)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(button.gameObject.activeInHierarchy, Is.True, button.name + " is not visible");
            Assert.That(button.interactable, Is.True, button.name + " is disabled");
            button.onClick.Invoke();
        }

        private DialogueLine SupportingLine(int index)
        {
            var source = secondNight.supportingBeatLines[index];
            return new DialogueLine { speaker = source.speaker, text = source.text };
        }

        private void AssertDialogueAndCue(string key, DialogueLine line, string gesture, string expression)
        {
            Assert.That(view.MenuVisible, Is.False);
            Assert.That(view.DialogueText.gameObject.activeInHierarchy, Is.True);
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key),
                "keys must retain the unfiltered JSON array/variant positions");
            Assert.That(view.DialogueText.text, Is.EqualTo(line.speaker + "\n" + NarrativePresentation.Body(line.speaker, line.text)));
            Assert.That(expectedCues.TryGet(key, out var cue), Is.True, "private legacy fixture lacks " + key);
            Assert.That(cue.gestureTag, Is.EqualTo(gesture));
            Assert.That(cue.expressionTag, Is.EqualTo(expression));
            var loaded = Get<Day1CueTable>(bootstrap, "cueTable");
            Assert.That(loaded.TryGet(key, out var actual), Is.True);
            Assert.That(actual.gestureTag, Is.EqualTo(cue.gestureTag));
            Assert.That(actual.expressionTag, Is.EqualTo(cue.expressionTag));
        }

        private void AssertVisible(string key, DialogueLine line, string gesture, string expression)
        {
            AssertDialogueAndCue(key, line, gesture, expression);
            AssertPresenterVisibility(true);
            Assert.That(frame.CanServe(gesture), Is.True, frame.BuildReport);
            Assert.That(player.Sequencer.MotionGroup.Slug, Is.EqualTo(gesture));
            AssertGroup(expression ?? gesture, expression != null);
            AssertCurrentTexture();
            Assert.That(frame.TagDecisions, Is.Empty);
            Assert.That(player.Sequencer.FailedLookups, Is.Zero);
            AssertIsolated();
        }

        private void AssertPresenterVisibility(bool frameVisible)
        {
            var visibility = Get<CanvasGroup>(frame, "visibilityGroup");
            Assert.That(visibility, Is.Not.Null);
            Assert.That(visibility.gameObject.activeInHierarchy, Is.True);
            Assert.That(visibility.alpha, Is.EqualTo(frameVisible ? 1f : 0f));
            var sprite = Get<SpriteRenderer>(staticPresenter, "spriteRenderer");
            Assert.That(sprite, Is.Not.Null);
            Assert.That(sprite.gameObject.activeInHierarchy, Is.True);
            Assert.That(sprite.enabled, Is.EqualTo(!frameVisible),
                "the static renderer must show only in StaticOnly mode");
        }

        private void AssertCurrentTexture()
        {
            Assert.That(player.CurrentTexture, Is.Not.Null, "the real player must decode a frame");
            Assert.That(player.CurrentTexture,
                Is.SameAs(player.Library.GetFrame(player.Sequencer.CurrentGroup, player.CurrentFrame)));
            Assert.That(Get<RawImage>(player, "topLayer").texture, Is.SameAs(player.CurrentTexture));
        }

        private void AssertGroup(string slug, bool expression)
        {
            Assert.That(player.Sequencer.CurrentGroup, Is.Not.Null);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(slug));
            Assert.That(player.Sequencer.CurrentGroup.IsExpression, Is.EqualTo(expression));
            if (expression)
                Assert.That(player.Phase, Is.EqualTo(FengFramePhase.ExpressionIn)
                    .Or.EqualTo(FengFramePhase.ExpressionHold).Or.EqualTo(FengFramePhase.ExpressionOut));
            else
                Assert.That(player.Phase, Is.EqualTo(FengFramePhase.Motion));
        }

        private IEnumerator VerifySameKeyDoesNotRestart()
        {
            var unchanged = SnapshotJson();
            var slug = player.Sequencer.CurrentGroup.Slug;
            yield return WaitForProgress(slug);
            var frameBefore = player.CurrentFrame;
            var motions = player.Sequencer.MotionPlays;
            var expressions = player.Sequencer.ExpressionPlays;
            var advances = player.Sequencer.FrameAdvances;
            var ticks = player.Ticks;
            RefreshLine();
            Assert.That(player.CurrentFrame, Is.EqualTo(frameBefore), "same-key refresh restarted playback");
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            var deadline = Time.realtimeSinceStartup + WatchdogSeconds;
            while (player.Sequencer.CurrentGroup.Slug == slug && player.CurrentFrame == frameBefore &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(slug), player.BuildReport());
            Assert.That(player.CurrentFrame, Is.Not.EqualTo(frameBefore), "Update did not advance the visible frame");
            Assert.That(player.Ticks, Is.GreaterThan(ticks));
            Assert.That(player.Sequencer.FrameAdvances, Is.GreaterThan(advances));
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            AssertUnchanged(unchanged);
            Record("same-key-refresh-keeps-frame-progress");
        }

        private IEnumerator WaitForProgress(string slug, int minimumFrame = 3)
        {
            Assert.That(player.Sequencer.CurrentGroup.FrameCount, Is.GreaterThan(minimumFrame));
            var deadline = Time.realtimeSinceStartup + WatchdogSeconds;
            while (player.Sequencer.CurrentGroup.Slug == slug && player.CurrentFrame < minimumFrame &&
                   Time.realtimeSinceStartup < deadline)
                yield return null; // Never hand-drive Tick or LateUpdate in this PlayMode fixture.
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(slug), player.BuildReport());
            Assert.That(player.CurrentFrame, Is.GreaterThanOrEqualTo(minimumFrame), player.BuildReport());
            Assert.That(player.CurrentTexture, Is.Not.Null);
        }

        private IEnumerator WaitForSettledFade()
        {
            var unchanged = SnapshotJson();
            var key = view.CurrentDialogueLineKey;
            var group = player.Sequencer.CurrentGroup;
            Assert.That(group, Is.Not.Null);
            var top = Get<CanvasGroup>(player, "_topGroup");
            var baseGroup = Get<CanvasGroup>(player, "_baseGroup");
            Assert.That(top, Is.Not.Null);
            Assert.That(baseGroup, Is.Not.Null);
            var motions = player.Sequencer.MotionPlays;
            var expressions = player.Sequencer.ExpressionPlays;
            var deadline = Time.realtimeSinceStartup + WatchdogSeconds;
            while ((top.alpha != 1f || baseGroup.alpha != 0f) &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                Assert.That(player.Sequencer.CurrentGroup, Is.SameAs(group), player.BuildReport());
                Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key));
                AssertUnchanged(unchanged);
            }
            Assert.That(top.alpha, Is.EqualTo(1f), "incoming frame has not finished fading in");
            Assert.That(baseGroup.alpha, Is.Zero, "outgoing frame still conceals the current cue");
            Assert.That(player.Sequencer.CurrentGroup, Is.SameAs(group), player.BuildReport());
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key));
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            AssertCurrentTexture();
            AssertUnchanged(unchanged);
        }

        private IEnumerator VerifyContinueReplaysCue()
        {
            var unchanged = SnapshotJson();
            var key = view.CurrentDialogueLineKey;
            Assert.That(expectedCues.TryGet(key, out var cue), Is.True);
            var motions = player.Sequencer.MotionPlays;
            var expressions = player.Sequencer.ExpressionPlays;
            while (view.ScreenTransitionBlocked) yield return null;
            Press(view.TopMenuButton);
            Assert.That(view.MenuVisible, Is.True);
            AssertUnchanged(unchanged);
            while (view.ScreenTransitionBlocked) yield return null;
            Press(view.ContinueButton);
            Assert.That(view.MenuVisible, Is.False);
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key));
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions + 1));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions + 1));
            Assert.That(player.Sequencer.MotionGroup.Slug, Is.EqualTo(cue.gestureTag));
            AssertGroup(cue.expressionTag, true);
            Assert.That(player.CurrentFrame, Is.Zero);
            AssertUnchanged(unchanged);
            Record("menu-continue-replays-visible-cue");
            yield return WaitForProgress(cue.expressionTag);
            while (view.ScreenTransitionBlocked) yield return null;
            AssertUnchanged(unchanged);
        }

        private IEnumerator VerifyModeCatchup()
        {
            var original = bootstrap.Flow.Snapshot;
            AssertVisible("2.intro.3", secondNight.introLines[3], Idle, null);
            var expectedRestored = new Day1Flow(secondNight, catalog, original);
            Dispatch(expectedRestored, Day1Command.AdvanceOpening());
            SetModeWithoutSettingsSave(PresenterMode.StaticOnly);
            var unchanged = SnapshotJson();
            var motions = player.Sequencer.MotionPlays;
            var expressions = player.Sequencer.ExpressionPlays;
            LogAssert.Expect(LogType.Warning, "Day1Bootstrap: " +
                Day1PresenterChain.Build(PresenterMode.StaticOnly, frame, null, staticPresenter).BuildReport);
            bootstrap.ApplyPresenterMode();
            RefreshLine();
            Assert.That(bootstrap.Chain.Primary, Is.SameAs(staticPresenter));
            Assert.That(bootstrap.AppliedPresenterMode, Is.EqualTo(PresenterMode.StaticOnly));
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            AssertDialogueAndCue("2.intro.3", secondNight.introLines[3], Idle, null);
            AssertUnchanged(unchanged);
            Record("static-only-chain-application");
            AssertPresenterVisibility(false);

            var expectedStatic = new Day1Flow(secondNight, catalog, bootstrap.Flow.Snapshot);
            Dispatch(expectedStatic, Day1Command.AdvanceOpening());
            Press(view.AdvanceButton);
            unchanged = JsonUtility.ToJson(expectedStatic.Snapshot);
            AssertUnchanged(unchanged);
            AssertDialogueAndCue("2.intro.4", secondNight.introLines[4], Thinking, Smile);
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            Record("static-only-advance-button-to-new-key");
            AssertPresenterVisibility(false);
            RefreshLine();
            AssertUnchanged(unchanged);
            AssertDialogueAndCue("2.intro.4", secondNight.introLines[4], Thinking, Smile);
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions));
            AssertPresenterVisibility(false);

            SetModeWithoutSettingsSave(PresenterMode.FramePrimary);
            unchanged = SnapshotJson();
            bootstrap.ApplyPresenterMode();
            Assert.That(bootstrap.Chain.Primary, Is.SameAs(frame));
            Assert.That(bootstrap.AppliedPresenterMode, Is.EqualTo(PresenterMode.FramePrimary));
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions + 1));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions + 1));
            Assert.That(player.CurrentFrame, Is.Zero);
            Assert.That(player.Sequencer.MotionFrame, Is.Zero);
            AssertUnchanged(unchanged);
            Assert.That(SnapshotJson(), Is.EqualTo(JsonUtility.ToJson(expectedRestored.Snapshot)),
                "only the real advance command may change the snapshot after restoring the mode");
            Record("frame-primary-catches-up-with-current-key");
            AssertVisible("2.intro.4", secondNight.introLines[4], Thinking, Smile);
            yield return VerifySameKeyDoesNotRestart();
            yield return Capture("frame-primary-catchup-intro-4");
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(motions + 1));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressions + 1));
            AssertUnchanged(unchanged);
        }

        private void SetModeWithoutSettingsSave(PresenterMode mode)
        {
            var before = bootstrap.Flow.Snapshot;
            var settings = before.Settings;
            Dispatch(bootstrap.Flow, Day1Command.UpdateSettings(settings.AutoSave, settings.Tips,
                settings.VolumeForAudio, mode));
            before.settings.presenterMode = mode;
            Assert.That(SnapshotJson(), Is.EqualTo(JsonUtility.ToJson(before)),
                "the explicit command may change only the requested presenter setting");
            view.ApplySettings(bootstrap.Flow.Snapshot.Settings);
            AssertIsolated();
            // OnSettingsChanged intentionally forces Save; do not subscribe or invoke it here.
        }

        private IEnumerator Capture(string name)
        {
            Assert.That(view.MenuVisible, Is.False, "the menu would conceal the cue evidence");
            Assert.That(view.DialogueText.gameObject.activeInHierarchy, Is.True);
            var unchanged = SnapshotJson();
            var key = view.CurrentDialogueLineKey;
            var group = player.Sequencer.CurrentGroup;
            yield return WaitForSettledFade();
            Assert.That(player.Sequencer.CurrentGroup, Is.SameAs(group));
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key));
            AssertPresenterVisibility(true);
            AssertUnchanged(unchanged);
            var path = Path.Combine(evidenceDirectory, name + ".png");
            Assert.That(File.Exists(path), Is.False, "capture must never reuse a pre-existing PNG");
            var clock = Time.timeScale;
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            var previousPlane = canvas.planeDistance;
            var previousActive = RenderTexture.active;
            var cameraHost = new GameObject("Day2CueCaptureCamera", typeof(Camera));
            var camera = cameraHost.GetComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var texture = new RenderTexture(1920, 1080, 24);
            var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            Time.timeScale = 0f;
            try
            {
                camera.targetTexture = texture;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5f;
                using (Day1CaptureFidelity.Pin(canvas))
                {
                    Canvas.ForceUpdateCanvases();
                    Record("capture-request", path);
                    camera.Render();
                    RenderTexture.active = texture;
                    pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    pixels.Apply();
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
                    Assert.That(File.Exists(path), Is.True);
                    Record("capture-file-verified", path);
                }
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previousActive;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousPlane;
                Canvas.ForceUpdateCanvases();
                texture.Release();
                Object.Destroy(texture);
                Object.Destroy(pixels);
                Object.Destroy(cameraHost);
                Time.timeScale = clock;
            }
            Assert.That(player.Sequencer.CurrentGroup, Is.SameAs(group));
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key));
            Assert.That(Get<CanvasGroup>(player, "_topGroup").alpha, Is.EqualTo(1f));
            Assert.That(Get<CanvasGroup>(player, "_baseGroup").alpha, Is.Zero);
            AssertPresenterVisibility(true);
            AssertCurrentTexture();
            AssertUnchanged(unchanged);
        }

        private void Record(string operation, string screenshot = null)
        {
            var snapshot = bootstrap.Flow.Snapshot;
            var visibility = Get<CanvasGroup>(frame, "visibilityGroup");
            var sprite = Get<SpriteRenderer>(staticPresenter, "spriteRenderer");
            expectedCues.TryGet(view.CurrentDialogueLineKey, out var cue);
            ledger.lines.Add(new VisibleLine
            {
                utc = DateTime.UtcNow.ToString("o"),
                operation = operation,
                phase = snapshot.Phase.ToString(),
                openingIndex = snapshot.OpeningLineIndex,
                departureIndex = snapshot.DepartureLineIndex,
                preservation = snapshot.Flags.Get("day1_preservation"),
                letterStatus = snapshot.Flags.Get("letter_status"),
                lineKey = view.CurrentDialogueLineKey,
                visibleText = view.DialogueText.text,
                gestureTag = cue?.gestureTag,
                expressionTag = cue?.expressionTag,
                motionGroup = player.Sequencer.MotionGroup?.Slug,
                currentGroup = player.Sequencer.CurrentGroup?.Slug,
                playerPhase = player.Phase.ToString(),
                frame = player.CurrentFrame,
                ticks = player.Ticks,
                frameAdvances = player.Sequencer.FrameAdvances,
                motionPlays = player.Sequencer.MotionPlays,
                expressionPlays = player.Sequencer.ExpressionPlays,
                failedLookups = player.Sequencer.FailedLookups,
                storeOperations = store.Operations,
                appliedMode = bootstrap.AppliedPresenterMode.ToString(),
                menuVisible = view.MenuVisible,
                topAlpha = Get<CanvasGroup>(player, "_topGroup").alpha,
                baseAlpha = Get<CanvasGroup>(player, "_baseGroup").alpha,
                frameVisibilityAlpha = visibility.alpha,
                frameVisible = visibility.gameObject.activeInHierarchy && visibility.alpha == 1f,
                staticRendererEnabled = sprite.enabled,
                staticRendererActive = sprite.gameObject.activeInHierarchy,
                width = Screen.width,
                height = Screen.height,
                screenshot = screenshot,
                snapshotJson = JsonUtility.ToJson(snapshot)
            });
        }

        private string SnapshotJson() => JsonUtility.ToJson(bootstrap.Flow.Snapshot);

        private void AssertUnchanged(string before)
        {
            Assert.That(SnapshotJson(), Is.EqualTo(before), "presentation must not mutate the snapshot");
            AssertIsolated();
        }

        private void AssertIsolated()
        {
            Assert.That(bootstrapHost.activeSelf, Is.False, "Bootstrap must never become active");
            Assert.That(bootstrapHost.activeInHierarchy, Is.False);
            Assert.That(bootstrap.AmbienceSource, Is.Null, "Awake/Start must never run");
            Assert.That(Get<string>(bootstrap, "legacySavePath"), Is.Null);
            Assert.That(Get<string>(bootstrap, "campaignSavePath"), Is.Null);
            Assert.That(Get<IDay1SaveStore>(bootstrap, "saveStore"), Is.SameAs(store));
            Assert.That(store.Operations, Is.Zero, "including HasSave, load, quarantine, save and delete");
            if (bootstrap.Flow != null) Assert.That(bootstrap.Flow.Snapshot.Settings.AutoSave, Is.False);
        }

        private static string ReadData(string name) => File.ReadAllText(Path.Combine(
            Application.dataPath, "NeonTeahouse", "Data", name));

        private TextAsset Asset(string text, string name)
        {
            var asset = new TextAsset(text) { name = name };
            assets.Add(asset);
            return asset;
        }

        private static MethodInfo Method(string name)
        {
            var method = typeof(Day1Bootstrap).GetMethod(name, PrivateInstance);
            Assert.That(method, Is.Not.Null, "required bootstrap API: " + name);
            return method;
        }

        private void Invoke(string name, params object[] arguments)
        {
            try { Method(name).Invoke(bootstrap, arguments); }
            catch (TargetInvocationException exception)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException ?? exception).Throw();
                throw;
            }
        }

        private static void Set(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "required field: " + name);
            field.SetValue(target, value);
        }

        private static T Get<T>(object target, string name)
        {
            var field = target.GetType().GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "required field: " + name);
            return (T)field.GetValue(target);
        }

        private sealed class CountingMemoryStore : IDay1SaveStore
        {
            private Day1Snapshot saved;
            public int Operations { get; private set; }
            public bool HasSave { get { Operations++; return saved != null; } }
            public void Save(Day1Snapshot snapshot) { Operations++; saved = snapshot.Clone(); }
            public bool TryLoad(out Day1Snapshot snapshot, out string error)
            {
                Operations++;
                snapshot = saved?.Clone();
                error = snapshot == null ? "No in-memory save" : null;
                return snapshot != null;
            }
            public BadSaveDisposition QuarantineRejectedSave(out string badCopyPath, out string error)
            {
                Operations++;
                badCopyPath = null;
                error = null;
                return BadSaveDisposition.NothingToQuarantine;
            }
            public void Delete() { Operations++; saved = null; }
        }

        [Serializable]
        private sealed class Ledger
        {
            public string test;
            public string startedUtc;
            public string finishedUtc;
            public string result;
            public string unityVersion;
            public string platform;
            public string graphicsDevice;
            public string library;
            public string timing;
            public string captureMethod;
            public int captureWidth;
            public int captureHeight;
            public string scope;
            public int storeOperations;
            public List<VisibleLine> lines = new List<VisibleLine>();
        }

        [Serializable]
        private sealed class VisibleLine
        {
            public string utc;
            public string operation;
            public string phase;
            public int openingIndex;
            public int departureIndex;
            public string preservation;
            public string letterStatus;
            public string lineKey;
            public string visibleText;
            public string gestureTag;
            public string expressionTag;
            public string motionGroup;
            public string currentGroup;
            public string playerPhase;
            public int frame;
            public long ticks;
            public long frameAdvances;
            public int motionPlays;
            public int expressionPlays;
            public int failedLookups;
            public int storeOperations;
            public string appliedMode;
            public bool menuVisible;
            public float topAlpha;
            public float baseAlpha;
            public float frameVisibilityAlpha;
            public bool frameVisible;
            public bool staticRendererEnabled;
            public bool staticRendererActive;
            public int width;
            public int height;
            public string screenshot;
            public string snapshotJson;
        }
    }
}
