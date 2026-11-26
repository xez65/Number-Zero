#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Motion;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    // Draft for NeonTeahouse.Tests.PlayMode; requires the separately prepared inactive scene copy.
    [Explicit("Requires manual EditMode preparation into a fresh DAY1_EVIDENCE_DIR")]
    public sealed class CharacterSceneAcceptanceTests
    {
        private const string Original = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string Copy = "Assets/NeonTeahouse/Tests/PlayMode/CharacterSceneAcceptance.unity";
        private const string Scope = "formal saved scene copy, inactive bootstrap with injected memory store; no disk Awake/boot verification";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const int Width = 1920, Height = 1080;
        private const float DeadlineSeconds = 8f;
        private Scene scene, previousScene;
        private Day1Bootstrap bootstrap;
        private Day1View view;
        private CharacterStagePresenter stage;
        private CharacterModelRegistry registry;
        private Day1Content firstNight;
        private TeaCatalog catalog;
        private Day1CueTable cues;
        private Canvas canvas;
        private Camera worldCamera;
        private SpriteRenderer background;
        private MemoryStore store;
        private Preparation preparation;
        private Run run;
        private string directory, originalPath, copyPath, bootstrapSerialized;
        private byte[] originalBytes, copyBytes;
        private string[] persistentFilesBefore;
        private readonly Dictionary<Object, string> serializedAssets = new Dictionary<Object, string>();
        private Action<Day1Command> commandHandler;
        private Action<Day1Settings> settingsHandler;
        private Action newGameHandler, continueHandler, menuHandler;
        private bool subscribed, completed;
        private int shotNumber;
        private float initialTimeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            bootstrap = null; view = null; stage = null; registry = null; store = null; run = null;
            scene = default; previousScene = SceneManager.GetActiveScene();
            directory = null; originalBytes = copyBytes = null; preparation = null;
            serializedAssets.Clear(); subscribed = completed = false; shotNumber = 0;
            initialTimeScale = Time.timeScale;
            persistentFilesBefore = SnapshotPersistentData();
            Assert.That(initialTimeScale, Is.GreaterThan(0f), "Natural SDK playback requires an advancing Unity clock.");
            Assert.That(Object.FindObjectsByType<Day1Bootstrap>(FindObjectsInactive.Include), Is.Empty,
                "Start with an empty application scene; never open the production scene in PlayMode.");
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsInactive.Include), Is.Empty);
            Assert.That(Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include), Is.Empty);
            Assert.That(Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include), Is.Empty);
            Assert.That(Object.FindObjectsByType<CubismModel>(FindObjectsInactive.Include), Is.Empty);
            var destination = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(!string.IsNullOrWhiteSpace(destination) && Path.IsPathFullyQualified(destination) &&
                Directory.Exists(destination), Is.True, "DAY1_EVIDENCE_DIR must be an existing absolute directory.");
            var metadataPath = Path.Combine(Path.GetFullPath(destination), "character-scene-preparation.json");
            Assert.That(File.Exists(metadataPath), Is.True, "Run CharacterSceneAcceptancePreparationTests alone in EditMode first.");
            preparation = JsonUtility.FromJson<Preparation>(File.ReadAllText(metadataPath));
            Assert.That(preparation, Is.Not.Null);
            Assert.That(preparation.formatVersion, Is.EqualTo(1));
            Assert.That(preparation.originalAssetPath, Is.EqualTo(Original));
            Assert.That(preparation.copyAssetPath, Is.EqualTo(Copy));
            Assert.That(preparation.bootstrapInactive, Is.True);
            Assert.That(preparation.scope, Is.EqualTo(Scope));
            originalPath = Absolute(Original); copyPath = Absolute(Copy);
            Assert.That(preparation.originalAbsolutePath, Is.EqualTo(originalPath));
            Assert.That(preparation.copyAbsolutePath, Is.EqualTo(copyPath));
            originalBytes = File.ReadAllBytes(originalPath); copyBytes = File.ReadAllBytes(copyPath);
            Assert.That(Hash(originalBytes), Is.EqualTo(preparation.originalSha256Before));
            Assert.That(preparation.originalSha256After, Is.EqualTo(preparation.originalSha256Before));
            Assert.That(Hash(copyBytes), Is.EqualTo(preparation.copySha256));
            AssertInactiveBootstrapInSavedYaml(copyBytes);

            directory = Path.Combine(Path.GetFullPath(destination), "CharacterSceneAcceptance-" + Guid.NewGuid().ToString("N"));
            Assert.That(Directory.Exists(directory), Is.False);
            Directory.CreateDirectory(directory);
            run = new Run
            {
                startedUtc = DateTime.UtcNow.ToString("o"), test = TestContext.CurrentContext.Test.FullName,
                unityVersion = Application.unityVersion, platform = Application.platform.ToString(),
                operatingSystem = SystemInfo.operatingSystem, graphicsDevice = SystemInfo.graphicsDeviceName,
                graphicsApi = SystemInfo.graphicsDeviceType.ToString(), batchMode = Application.isBatchMode,
                command = Environment.GetEnvironmentVariable("DAY1_ACCEPTANCE_COMMAND") ?? "Parent did not supply DAY1_ACCEPTANCE_COMMAND; test identity is recorded separately.",
                scope = Scope, preparationMetadata = metadataPath, originalScene = originalPath, copyScene = copyPath,
                originalSha256 = Hash(originalBytes), copySha256 = Hash(copyBytes),
                captureMethod = "Saved scene Main Camera renders existing world/opaque background plus its existing canvas into a 1920x1080 RenderTexture; Day1CaptureFidelity.Pin gives 1:1 UI rasterization; not native Game View or replacement layout.",
                timing = "Natural Unity Start/Update/LateUpdate at the inherited positive timeScale; readiness bounded to 8 realtime seconds per state; capture alone pauses timeScale; frame timing varies with graphics host.",
                limitations = "First-night UI path and in-memory menu restore only; no Awake/Start boot, disk persistence, audio output, pointer hit testing, semantic expression fidelity or four-night route verification. Four-night authored-content route belongs to CharacterStageVisualTests. External image review remains required.",
                width = Width, height = Height, timeScale = initialTimeScale
            };
            scene = EditorSceneManager.LoadSceneInPlayMode(Copy, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True,
                "LoadSceneInPlayMode must complete on the next frame before scene inspection.");
            Assert.That(SceneManager.SetActiveScene(scene), Is.True);
            bootstrap = Components<Day1Bootstrap>().Single();
            Assert.That(bootstrap.gameObject.activeSelf, Is.False);
            Assert.That(bootstrap.gameObject.activeInHierarchy, Is.False);
            Assert.That(bootstrap.Flow, Is.Null, "Awake must not have run before injection.");
            Assert.That(bootstrap.IsSaveStoreBound, Is.False);
            Assert.That(bootstrap.AmbienceSource, Is.Null);
            Assert.That(Get<string>("legacySavePath"), Is.Null);
            Assert.That(Get<string>("campaignSavePath"), Is.Null);
            bootstrapSerialized = EditorJsonUtility.ToJson(bootstrap);
            view = bootstrap.View; stage = bootstrap.CharacterStage; registry = Get<CharacterModelRegistry>("characterRegistry");
            Assert.That(view, Is.Not.Null); Assert.That(stage, Is.Not.Null); Assert.That(registry, Is.Not.Null);
            Assert.That(bootstrap.StaticPresenter, Is.Null); Assert.That(bootstrap.CubismPresenter, Is.Null);
            Assert.That(registry.Validate(), Is.Empty);
            Assert.That(stage.isActiveAndEnabled && view.isActiveAndEnabled, Is.True);
            Assert.That(stage.gameObject.scene, Is.EqualTo(scene));
            Assert.That(view.gameObject.scene, Is.EqualTo(scene));
            Assert.That(EditorUtility.IsPersistent(registry), Is.True, "Retain the formal registry asset, never clone or substitute it.");
            Remember(registry);
            foreach (var profile in registry.characters) Remember(profile);
            var dayAsset = Get<TextAsset>("day1Json"); var teaAsset = Get<TextAsset>("teaJson");
            Assert.That(dayAsset, Is.Not.Null); Assert.That(teaAsset, Is.Not.Null);
            firstNight = Day1ContentLoader.Load(dayAsset.text, DayContentShape.ForDay(1));
            catalog = TeaCatalog.Load(teaAsset.text);
            Assert.That(firstNight.customer.id, Is.EqualTo("suyo"));
            Assert.That(registry.FindSpeaker("椎名立希").characterId, Is.EqualTo("taki"));
            Assert.That(registry.FindCustomer(firstNight.customer.id).characterId, Is.EqualTo("suyo"));
            var cueAssets = Get<TextAsset[]>("nightCueJson");
            var cueAsset = cueAssets != null && cueAssets.Length > 0 ? cueAssets[0] : null;
            if (cueAsset != null)
            {
                cues = Day1CueTable.Load(cueAsset.name, cueAsset.text);
                Assert.That(cues.Day, Is.EqualTo(1)); Assert.That(cues.ValidateAgainst(firstNight), Is.Empty);
            }
            else cues = null;
            run.cueAsset = cueAsset == null ? "No Day 1 cue table serialized; only phase defaults are expected." : AssetDatabase.GetAssetPath(cueAsset);
            canvas = view.GetComponentInParent<Canvas>(); Assert.That(canvas, Is.Not.Null);
            Assert.That(Components<Canvas>().Count(), Is.EqualTo(1), "Capture the existing formal canvas only.");
            worldCamera = Components<Camera>().Single(c => c.CompareTag("MainCamera"));
            Assert.That(worldCamera.name, Is.EqualTo("Main Camera")); Assert.That(worldCamera.orthographic, Is.True);
            Assert.That(worldCamera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            background = Components<SpriteRenderer>().Single(r => r.name == "Day1Background");
            Assert.That(background.sprite, Is.Not.Null); Assert.That(background.sharedMaterial, Is.Not.Null);
            Assert.That(background.sharedMaterial.renderQueue, Is.LessThanOrEqualTo(2500));
            Assert.That(AssetDatabase.GetAssetPath(background.sharedMaterial),
                Is.EqualTo("Assets/NeonTeahouse/Art/Day1/background/day1-background-opaque.mat"));
            Remember(background.sharedMaterial);
            run.backgroundSprite = AssetDatabase.GetAssetPath(background.sprite);
            run.backgroundMaterial = AssetDatabase.GetAssetPath(background.sharedMaterial);

            store = new MemoryStore();
            Set("firstNightContent", firstNight); Set("content", firstNight);
            Set("catalog", catalog); Set("flow", new Day1Flow(firstNight, catalog));
            Set("sessionSaveSchemaVersion", firstNight.saveSchemaVersion); Set("saveStore", store);
            Set("legacySavePath", null); Set("campaignSavePath", null);
            commandHandler = Handler<Action<Day1Command>>("OnCommandRequested");
            settingsHandler = Handler<Action<Day1Settings>>("OnSettingsChanged");
            newGameHandler = Handler<Action>("OnNewGameRequested");
            continueHandler = Handler<Action>("OnContinueRequested");
            menuHandler = Handler<Action>("OnMenuOpenRequested");
            view.CommandRequested += commandHandler; view.SettingsChanged += settingsHandler;
            view.NewGameRequested += newGameHandler; view.ContinueRequested += continueHandler;
            view.MenuOpenRequested += menuHandler; subscribed = true;
            Invoke("RebuildPresenterChain");
            view.ApplySettings(bootstrap.Flow.Snapshot.Settings);
            view.ShowMenu(false);
            Invoke("Render");
            yield return null;
            AssertIsolated();
            Assert.That(stage.VisibleCharacterIds, Is.Empty);
            Record("Injected private runtime session; menu initialized manually, not an Awake boot.");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator SavedFirstNight_RealUi_NewGame_Observe_Choose_Brew_Feedback_MenuRestore()
        {
            var previousFlow = bootstrap.Flow;
            Press(view.NewGameButton);
            Assert.That(bootstrap.Flow, Is.Not.SameAs(previousFlow));
            Assert.That(bootstrap.Content, Is.SameAs(firstNight));
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));
            Assert.That(bootstrap.Flow.Snapshot.OpeningLineIndex, Is.Zero);
            Assert.That(bootstrap.Flow.Snapshot.Settings.SameAs(new Day1Settings()), Is.True);
            Assert.That(store.Deletes, Is.EqualTo(1)); Assert.That(store.Saves, Is.EqualTo(1));
            Assert.That(view.MenuVisible, Is.False);
            var opening = DayLineSequences.OpeningWithCueKeys(firstNight, bootstrap.Flow.Snapshot.Flags, 1);
            Assert.That(opening.Count, Is.InRange(1, 64));
            for (var i = 0; i < opening.Count; i++)
            {
                Assert.That(bootstrap.Flow.Snapshot.OpeningLineIndex, Is.EqualTo(i));
                AssertLine(opening[i].Line, opening[i].LineKey);
                yield return Ready("Dialogue", "taki", "suyo");
                Capture("intro-" + i);
                if (i == 0) yield return MenuRoundTrip("opening", "Dialogue", "taki", "suyo");
                PressCommand(view.AdvanceButton, Day1Command.AdvanceOpening());
            }
            AssertPhase(Day1Phase.Ready);
            yield return Ready("Business", "suyo"); Capture("ready-before-observe");
            yield return PresenterModeRoundTrip();
            yield return SettingsRoundTrip();
            yield return MenuRoundTrip("ready", "Business", "suyo");
            PressCommand(view.ObserveButton, Day1Command.Observe());
            AssertPhase(Day1Phase.Observation);
            Assert.That(bootstrap.Flow.Snapshot.Observed, Is.True);
            Assert.That(view.DialogueText.text, Is.EqualTo("观察记录\n" + firstNight.observation.text));
            Assert.That(view.EvidenceArtVisible, Is.True);
            yield return Ready("Business", "suyo"); Capture("observation");
            PressCommand(view.AdvanceButton, Day1Command.ReturnToReady());
            PressCommand(view.ConversationButton, Day1Command.OpenConversation());
            AssertPhase(Day1Phase.Conversation);
            Assert.That(firstNight.conversation.previewLines.Length, Is.InRange(1, 40));
            foreach (var line in firstNight.conversation.previewLines)
            {
                AssertLine(line, null);
                yield return Ready("Dialogue", "taki", "suyo"); Capture("conversation-" + bootstrap.Flow.Snapshot.ConversationLineIndex);
                PressCommand(view.AdvanceButton, Day1Command.AdvanceConversation());
            }
            Assert.That(view.ChoicesPanel.activeInHierarchy, Is.True);
            yield return Ready("Dialogue", "taki", "suyo"); Capture("conversation-choice");
            Assert.That(view.ChoiceButtons.Count, Is.GreaterThan(0));
            PressCommand(view.ChoiceButtons[0], Day1Command.Choose(firstNight.conversation.choices[0].id));
            AssertPhase(Day1Phase.Ready);
            Assert.That(bootstrap.Flow.Snapshot.ConversationResolved, Is.True);
            Assert.That(bootstrap.Flow.Snapshot.Flags.Get("day1_preservation"), Is.EqualTo("variants"));
            yield return Ready("Business", "suyo"); Capture("ready-after-choice");
            PressCommand(view.BrewButton, Day1Command.OpenBrewing()); AssertPhase(Day1Phase.Brewing);
            yield return Ready("Business", "suyo");
            var ideal = firstNight.teaProfile.ideal;
            Press(ButtonIn(view.TeaPanel, "Base:" + ideal.@base));
            Press(ButtonIn(view.TeaPanel, "Addon:" + ideal.addon));
            Press(ButtonIn(view.TeaPanel, "Temperature:80")); Press(ButtonIn(view.TeaPanel, "Steep:30"));
            Assert.That(80, Is.InRange(ideal.temperature[0], ideal.temperature[1]));
            Assert.That(30, Is.InRange(ideal.steep[0], ideal.steep[1]));
            Capture("brewing-selected-80C-30s");
            PressCommand(ButtonIn(view.TeaPanel, "BrewConfirm"), Day1Command.Brew(new TeaSelection(ideal.@base, ideal.addon, 80, 30)));
            AssertPhase(Day1Phase.Feedback);
            Assert.That(bootstrap.Flow.Snapshot.Grade, Is.EqualTo("A"));
            Assert.That(view.FeedbackGradeText.text, Is.EqualTo("评级 A"));
            Assert.That(view.FeedbackTitleText.text, Is.EqualTo(firstNight.teaProfile.gradeFeedback.A.title));
            Assert.That(view.CurrentDialogueLine, Is.Null, "Feedback is speakerless; do not invent a grade-expression speaker.");
            yield return Ready("Business", "suyo"); Capture("feedback-A-speakerless");
            yield return MenuRoundTrip("feedback", "Business", "suyo");
            PressCommand(ButtonIn(view.FeedbackPanel, "ContinueButton"), Day1Command.ContinueFeedback());
            AssertPhase(Day1Phase.Departure);
            var departure = DayLineSequences.DepartureWithCueKeys(firstNight, bootstrap.Flow.Snapshot.Flags, 1);
            Assert.That(departure.Count, Is.InRange(1, 64));
            for (var i = 0; i < departure.Count; i++)
            {
                AssertLine(departure[i].Line, departure[i].LineKey);
                yield return Ready("Dialogue", "taki", "suyo"); Capture("departure-" + i);
                PressCommand(view.AdvanceButton, Day1Command.AdvanceDeparture());
            }
            AssertPhase(Day1Phase.DayComplete);
            yield return Ready("Hidden"); Capture("day-complete");
            PressCommand(view.AdvanceButton, Day1Command.OpenBackroom()); AssertPhase(Day1Phase.Backroom);
            yield return Ready("Backroom", "taki"); Capture("backroom");
            yield return MenuRoundTrip("backroom", "Backroom", "taki");
            view.JournalInput.text = "Isolated formal scene acceptance: first-night UI path only.";
            PressCommand(view.SaveJournalButton, Day1Command.SaveJournal(view.JournalInput.text));
            AssertPhase(Day1Phase.SliceComplete);
            Assert.That(bootstrap.Flow.Snapshot.JournalSaved, Is.True);
            Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(1));
            Assert.That(bootstrap.Flow.Snapshot.CompletedNights, Is.Empty, "No campaign gate is pressed in this suite.");
            yield return Ready("Hidden"); Capture("first-night-journal-saved");
            Assert.That(store.Saves, Is.GreaterThan(1)); Assert.That(store.Deletes, Is.EqualTo(1));
            Assert.That(store.Loads, Is.Zero); Assert.That(store.Quarantines, Is.Zero);
            Assert.That(JsonUtility.ToJson(store.Saved), Is.EqualTo(SnapshotJson()));
            AssertIsolated(); AssertFilesUnchanged(); AssertAssetsUnchanged();
            LogAssert.NoUnexpectedReceived();
            completed = true;
        }

        private IEnumerator Ready(string page, params string[] ids)
        {
            var requestedFrame = Time.frameCount;
            yield return null;
            yield return null;
            Assert.That(Time.frameCount, Is.GreaterThan(requestedFrame));
            var deadline = Time.realtimeSinceStartup + DeadlineSeconds;
            do
            {
                AssertIsolated();
                if (new HashSet<string>(stage.VisibleCharacterIds).SetEquals(ids) && ids.All(ModelAndMotionReady))
                {
                    CollectionAssert.AreEquivalent(ids, stage.VisibleCharacterIds);
                    foreach (var id in ids) AssertModelIdentity(Presenter(id));
                    Record("Ready: " + page + "; expected identities " + string.Join(",", ids));
                    yield break;
                }
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);
            Record("Timed out: " + page + "; expected identities " + string.Join(",", ids));
            Assert.Fail("Within 8 realtime seconds, expected real model/SDK records for " + page + ": " + string.Join(",", ids));
        }

        private bool ModelAndMotionReady(string id)
        {
            var p = Presenter(id);
            if (p == null || !p.IsReady || !p.CanServe(p.Profile.idleTag)) return false;
            var model = p.GetComponentInChildren<CubismModel>(true);
            if (model == null || !model.IsRevived || !model.gameObject.activeInHierarchy ||
                !model.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.gameObject.activeInHierarchy)) return false;
            var expected = ExpectedMotion(p.Profile);
            return p.CurrentMotionTag == expected && MotionRecordSeen(p, expected, expected == p.Profile.idleTag);
        }

        private string ExpectedMotion(CharacterModelProfile profile)
        {
            var speaker = registry.FindSpeaker(view.CurrentDialogueLine?.speaker);
            if (speaker != profile) return profile.idleTag;
            if (cues != null && view.CurrentDialogueLineKey != null && cues.TryGet(view.CurrentDialogueLineKey, out var cue) &&
                !string.IsNullOrEmpty(cue.gestureTag) && profile.TryGetMotion(cue.gestureTag, out _)) return cue.gestureTag;
            switch (bootstrap.Flow.Snapshot.Phase)
            {
                case Day1Phase.Conversation: return profile.listenTag;
                case Day1Phase.Brewing:
                case Day1Phase.Feedback: return profile.pressureTag;
                case Day1Phase.Departure:
                case Day1Phase.Backroom: return profile.resolveTag;
                default: return profile.idleTag;
            }
        }

        private static bool MotionRecordSeen(CubismCharacterPresenter p, string tag, bool loop)
        {
            if (!p.Profile.TryGetMotion(tag, out var binding) || binding.clip == null || binding.fade == null) return false;
            var events = binding.clip.events.Where(e => e.functionName == "InstanceId").ToArray();
            if (events.Length == 0) return false;
            var controller = p.GetComponentInChildren<CubismMotionController>(true);
            var states = controller == null ? null : controller.GetFadeStates();
            if (states == null) return false;
            foreach (var state in states)
            {
                if (!(state is CubismMotionLayer layer) || !layer.PlayableOutput.IsValid()) continue;
                var records = layer.GetPlayingMotions();
                if (records != null && records.Any(r => r.InstanceId == events.Last().intParameter && r.Motion == binding.fade &&
                    r.IsLooping == loop && !r.IsAnimationEndEventInvoked)) return true;
            }
            return false;
        }

        private void AssertModelIdentity(CubismCharacterPresenter p)
        {
            Assert.That(p, Is.Not.Null);
            var profile = registry.characters.Single(x => x.characterId == p.Profile.characterId);
            Assert.That(p.Profile, Is.SameAs(profile)); Assert.That(profile.modelPrefab, Is.Not.Null);
            var models = p.GetComponentsInChildren<CubismModel>(true);
            Assert.That(models, Has.Length.EqualTo(1));
            var formal = profile.modelPrefab.GetComponentInChildren<CubismModel>(true);
            Assert.That(formal, Is.Not.Null); Assert.That(formal.Moc, Is.Not.Null);
            Assert.That(models[0].Moc, Is.SameAs(formal.Moc));
            Assert.That(EditorUtility.IsPersistent(models[0]), Is.False);
            Assert.That(models[0].gameObject.scene, Is.EqualTo(scene));
            var source = PrefabUtility.GetCorrespondingObjectFromSource(models[0]);
            if (source != null) Assert.That(source, Is.SameAs(formal), "Any retained prefab association must match the formal profile.");
        }

        private IEnumerator MenuRoundTrip(string label, string page, params string[] ids)
        {
            var before = SnapshotJson(); var key = view.CurrentDialogueLineKey; var text = view.DialogueText.text;
            var saves = store.Saves; var loads = store.Loads;
            var models = ids.Select(Presenter).ToArray();
            Press(view.TopMenuButton);
            Assert.That(view.MenuVisible, Is.True); Assert.That(view.ContinueButton.interactable, Is.True);
            Assert.That(stage.VisibleCharacterIds, Is.Empty);
            foreach (var p in models)
                Assert.That(p.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.gameObject.activeInHierarchy), Is.False);
            Assert.That(SnapshotJson(), Is.EqualTo(before)); Capture(label + "-menu");
            Press(view.ContinueButton); Assert.That(view.MenuVisible, Is.False);
            yield return Ready(page, ids);
            Assert.That(SnapshotJson(), Is.EqualTo(before));
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key)); Assert.That(view.DialogueText.text, Is.EqualTo(text));
            for (var i = 0; i < ids.Length; i++) Assert.That(Presenter(ids[i]), Is.SameAs(models[i]), "Menu restore retains the same owned profile/model instance.");
            Assert.That(store.Saves, Is.EqualTo(saves)); Assert.That(store.Loads, Is.EqualTo(loads));
            Capture(label + "-continued"); Record("Real menu/continue buttons restore the in-memory view without store reads.");
        }

        private IEnumerator PresenterModeRoundTrip()
        {
            foreach (var mode in new[] { PresenterMode.CubismPrimary, PresenterMode.FramePrimary })
            {
                var before = bootstrap.Flow.Snapshot;
                var settings = before.Settings;
                var result = bootstrap.Flow.Dispatch(Day1Command.UpdateSettings(settings.AutoSave, settings.Tips, settings.VolumeForAudio, mode));
                Assert.That(result.Accepted, Is.True, result.Message);
                before.settings.presenterMode = mode;
                Assert.That(SnapshotJson(), Is.EqualTo(JsonUtility.ToJson(before)));
                view.ApplySettings(bootstrap.Flow.Snapshot.Settings);
                bootstrap.ApplyPresenterMode(); Invoke("Render");
                yield return Ready("Business", "suyo");
                Assert.That(bootstrap.AppliedPresenterMode, Is.EqualTo(mode));
                Assert.That(view.CurrentSettings.PresenterMode, Is.EqualTo(mode));
                Capture("configuration-mode-" + mode);
                Record("CONFIGURATION ONLY: public Flow.UpdateSettings dispatch and ApplyPresenterMode; no mode widget exists in Day1View.");
            }
        }

        private IEnumerator SettingsRoundTrip()
        {
            var before = bootstrap.Flow.Snapshot; var saves = store.Saves;
            Press(view.SettingsButton); Assert.That(view.SettingsVisible, Is.True);
            view.VolumeSlider.value = 0.37f;
            Assert.That(store.Saves, Is.EqualTo(saves), "Slider changes commit on the real close button.");
            Press(view.SettingsCloseButton); Assert.That(view.SettingsVisible, Is.False);
            Assert.That(store.Saves, Is.EqualTo(saves + 1));
            before.settings.volume = 0.37f;
            Assert.That(SnapshotJson(), Is.EqualTo(JsonUtility.ToJson(before)));
            Assert.That(view.CurrentSettings.VolumeForAudio, Is.EqualTo(0.37f).Within(0.0001f));
            Assert.That(bootstrap.AppliedPresenterMode, Is.EqualTo(before.Settings.PresenterMode));
            yield return Ready("Business", "suyo"); Capture("settings-committed-in-memory");
            Record("Existing settings open/close buttons; slider value set through public control; no audio source is initialized.");
        }

        private void PressCommand(Button button, Day1Command expectedCommand)
        {
            var expected = new Day1Flow(firstNight, catalog, bootstrap.Flow.Snapshot);
            var result = expected.Dispatch(expectedCommand); Assert.That(result.Accepted, Is.True, result.Message);
            var commands = new List<Day1Command>(); Action<Day1Command> observer = commands.Add;
            view.CommandRequested += observer;
            try { Press(button); }
            finally { view.CommandRequested -= observer; }
            Assert.That(commands, Has.Count.EqualTo(1), "One existing UI click must report one command.");
            Assert.That(commands[0].Type, Is.EqualTo(expectedCommand.Type));
            Assert.That(SnapshotJson(), Is.EqualTo(JsonUtility.ToJson(expected.Snapshot)), "Existing Bootstrap handler must dispatch the exact UI command once.");
            Record("Button " + button.name + " -> " + expectedCommand.Type);
        }

        private void AssertLine(DialogueLine line, string key)
        {
            Assert.That(view.CurrentDialogueLine, Is.Not.Null);
            Assert.That(view.CurrentDialogueLine.speaker, Is.EqualTo(line.speaker));
            Assert.That(view.CurrentDialogueLine.text, Is.EqualTo(line.text));
            Assert.That(view.CurrentDialogueLineKey, Is.EqualTo(key));
            Assert.That(view.DialogueText.text, Is.EqualTo(line.speaker + "\n" + line.text));
        }

        private void AssertPhase(Day1Phase phase) => Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(phase));
        private static void Press(Button button)
        {
            Assert.That(button, Is.Not.Null); Assert.That(button.gameObject.activeInHierarchy, Is.True, button.name);
            Assert.That(button.IsInteractable(), Is.True, button.name); button.onClick.Invoke();
        }
        private static Button ButtonIn(GameObject parent, string name) => parent.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
        private CubismCharacterPresenter Presenter(string id) => stage.GetComponentsInChildren<CubismCharacterPresenter>(true)
            .SingleOrDefault(p => p.Profile != null && p.Profile.characterId == id && p.gameObject.activeInHierarchy);
        private IEnumerable<T> Components<T>() where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));
        private string SnapshotJson() => JsonUtility.ToJson(bootstrap.Flow.Snapshot);

        private void Capture(string label)
        {
            AssertIsolated();
            var before = SnapshotJson();
            var path = Path.Combine(directory, (++shotNumber).ToString("D3") + "-" + label + ".png");
            Assert.That(File.Exists(path), Is.False);
            var mode = canvas.renderMode; var camera = canvas.worldCamera; var distance = canvas.planeDistance;
            var order = canvas.sortingOrder; var target = worldCamera.targetTexture; var active = RenderTexture.active;
            var aspect = worldCamera.aspect; var clock = Time.timeScale;
            var rt = new RenderTexture(Width, Height, 24);
            var pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Time.timeScale = 0f;
                worldCamera.targetTexture = rt; worldCamera.aspect = (float)Width / Height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = worldCamera;
                canvas.planeDistance = 5f; canvas.sortingOrder = short.MaxValue;
                using (Day1CaptureFidelity.Pin(canvas))
                {
                    Canvas.ForceUpdateCanvases(); worldCamera.Render(); RenderTexture.active = rt;
                    pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); pixels.Apply();
                    using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        var png = pixels.EncodeToPNG(); Assert.That(png.Length, Is.GreaterThan(0));
                        output.Write(png, 0, png.Length);
                    }
                    var written = File.ReadAllBytes(path);
                    Assert.That(ImageConversion.LoadImage(decoded, written), Is.True, "Decode the PNG read back from the evidence file.");
                    Assert.That(decoded.width, Is.EqualTo(Width)); Assert.That(decoded.height, Is.EqualTo(Height));
                    var colors = decoded.GetPixels32();
                    Assert.That(colors.Where((p, i) => i % 97 == 0).Any(p => p.r > 30 || p.g > 30 || p.b > 30), Is.True, "PNG must not be black.");
                    Assert.That(colors.Where((p, i) => i % 97 == 0).All(p => p.a > 250), Is.True, "Saved camera/background should produce opaque capture samples.");
                    Record("Decoded capture of saved world and existing UI; visual identity/layout require external review.", path, Hash(written));
                }
            }
            finally
            {
                worldCamera.targetTexture = target; worldCamera.aspect = aspect; RenderTexture.active = active;
                canvas.renderMode = mode; canvas.worldCamera = camera; canvas.planeDistance = distance; canvas.sortingOrder = order;
                Canvas.ForceUpdateCanvases(); rt.Release(); Object.Destroy(rt); Object.Destroy(pixels); Object.Destroy(decoded);
                Time.timeScale = clock;
            }
            Assert.That(SnapshotJson(), Is.EqualTo(before)); AssertIsolated();
        }

        private void Record(string operation, string screenshot = null, string screenshotHash = null)
        {
            if (run == null) return;
            run.entries.Add(new Entry
            {
                utc = DateTime.UtcNow.ToString("o"), operation = operation,
                frame = Time.frameCount, realtime = Time.realtimeSinceStartup, screenWidth = Screen.width, screenHeight = Screen.height,
                phase = bootstrap?.Flow?.Snapshot.Phase.ToString(), snapshot = bootstrap?.Flow == null ? null : SnapshotJson(),
                lineKey = view?.CurrentDialogueLineKey, speaker = view?.CurrentDialogueLine?.speaker, visibleText = view?.DialogueText?.text,
                menuVisible = view != null && view.MenuVisible, settingsVisible = view != null && view.SettingsVisible,
                appliedMode = bootstrap == null ? null : bootstrap.AppliedPresenterMode.ToString(),
                bootstrapInactive = bootstrap != null && !bootstrap.gameObject.activeSelf && !bootstrap.gameObject.activeInHierarchy,
                width = Width, height = Height, screenshot = screenshot, screenshotSha256 = screenshotHash,
                storeSaves = store?.Saves ?? 0, storeDeletes = store?.Deletes ?? 0, storeLoads = store?.Loads ?? 0,
                storeQuarantines = store?.Quarantines ?? 0, storeHasSaveQueries = store?.HasSaveQueries ?? 0,
                visibleIds = stage == null ? Array.Empty<string>() : stage.VisibleCharacterIds.ToArray(),
                models = stage == null ? Array.Empty<ModelEvidence>() : stage.GetComponentsInChildren<CubismCharacterPresenter>(true)
                    .Where(p => p.Profile != null).Select(p =>
                    {
                        var model = p.GetComponentInChildren<CubismModel>(true);
                        var motion = p.GetComponentInChildren<CubismMotionController>(true);
                        var expression = p.GetComponentInChildren<CubismExpressionController>(true);
                        var states = motion == null ? null : motion.GetFadeStates();
                        return new ModelEvidence
                        {
                            characterId = p.Profile.characterId, profileAsset = AssetDatabase.GetAssetPath(p.Profile),
                            prefabAsset = AssetDatabase.GetAssetPath(p.Profile.modelPrefab), modelInstance = model == null ? "0" : model.GetEntityId().ToString(),
                            mocAsset = model == null ? null : AssetDatabase.GetAssetPath(model.Moc), revived = model != null && model.IsRevived,
                            active = model != null && model.gameObject.activeInHierarchy,
                            motionTag = p.CurrentMotionTag, expectedMotionTag = ExpectedMotion(p.Profile),
                            currentMotionHasMatchingSdkRecord = p.CurrentMotionTag != null && MotionRecordSeen(p, p.CurrentMotionTag, p.CurrentMotionTag == p.Profile.idleTag),
                            motionVersion = p.MotionRequestVersion, expressionVersion = p.ExpressionRequestVersion,
                            expressionIndex = expression == null ? -1 : expression.CurrentExpressionIndex,
                            sdkRecords = states == null ? Array.Empty<string>() : states.Where(s => s != null && s.GetPlayingMotions() != null)
                                .SelectMany(s => s.GetPlayingMotions()).Select(r => (r.InstanceId.HasValue ? r.InstanceId.Value.ToString(CultureInfo.InvariantCulture) : "null") + ":" +
                                    AssetDatabase.GetAssetPath(r.Motion) + ":loop=" + r.IsLooping + ":ended=" + r.IsAnimationEndEventInvoked +
                                    ":start=" + r.StartTime.ToString("R", CultureInfo.InvariantCulture) + ":end=" + r.EndTime.ToString("R", CultureInfo.InvariantCulture)).ToArray()
                        };
                    }).ToArray()
            });
            Flush();
        }

        private void AssertIsolated()
        {
            Assert.That(bootstrap.gameObject.activeSelf, Is.False, "Bootstrap must stay permanently inactive.");
            Assert.That(bootstrap.gameObject.activeInHierarchy, Is.False);
            Assert.That(bootstrap.AmbienceSource, Is.Null, "Awake/Start must never initialize disk or audio state.");
            Assert.That(Get<string>("legacySavePath"), Is.Null); Assert.That(Get<string>("campaignSavePath"), Is.Null);
            Assert.That(Get<IDay1SaveStore>("saveStore"), Is.SameAs(store));
            Assert.That(bootstrap.View, Is.SameAs(view)); Assert.That(bootstrap.CharacterStage, Is.SameAs(stage));
            Assert.That(Get<CharacterModelRegistry>("characterRegistry"), Is.SameAs(registry));
            Assert.That(EditorJsonUtility.ToJson(bootstrap), Is.EqualTo(bootstrapSerialized), "Serialized scene wiring must not be replaced by test objects.");
            Assert.That(store.Loads, Is.Zero); Assert.That(store.Quarantines, Is.Zero);
        }

        private void AssertInactiveBootstrapInSavedYaml(byte[] bytes)
        {
            var text = System.Text.Encoding.UTF8.GetString(bytes);
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/NeonTeahouse/Runtime/Day1Bootstrap.cs");
            Assert.That(script, Is.Not.Null);
            var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(script));
            Assert.That(guid, Is.Not.Null.And.Not.Empty);
            var documents = Regex.Matches(text, @"(?ms)^--- !u!(?<type>\d+) &(?<id>-?\d+)[^\r\n]*\r?\n(?<body>.*?)(?=^--- !u!|\z)")
                .Cast<Match>().ToArray();
            var bootstraps = documents.Where(d => d.Groups["type"].Value == "114" &&
                Regex.IsMatch(d.Groups["body"].Value, @"(?m)^  m_Script: \{fileID: 11500000, guid: " + Regex.Escape(guid) + @", type: 3\}\r?$")).ToArray();
            Assert.That(bootstraps, Has.Length.EqualTo(1), "Require one direct serialized Bootstrap; refuse unknown/prefab YAML before any PlayMode loading.");
            var reference = Regex.Match(bootstraps[0].Groups["body"].Value, @"(?m)^  m_GameObject: \{fileID: (?<id>-?\d+)\}\r?$");
            Assert.That(reference.Success, Is.True);
            Assert.That(reference.Groups["id"].Value, Is.EqualTo(preparation.bootstrapGameObjectFileId));
            var host = documents.Single(d => d.Groups["type"].Value == "1" && d.Groups["id"].Value == reference.Groups["id"].Value);
            Assert.That(Regex.IsMatch(host.Groups["body"].Value, @"(?m)^  m_IsActive: 0\r?$"), Is.True,
                "Refuse to load any copy whose Bootstrap host is active; disabling the component after load would be too late.");
            Assert.That(documents.Any(d => d.Groups["type"].Value == "1001"), Is.False,
                "Require the prepared direct saved stage scene; prefab instances could conceal another Bootstrap.");
        }

        private void Remember(Object asset)
        {
            Assert.That(asset, Is.Not.Null); Assert.That(EditorUtility.IsPersistent(asset), Is.True);
            serializedAssets[asset] = EditorJsonUtility.ToJson(asset);
        }
        private void AssertAssetsUnchanged()
        {
            foreach (var pair in serializedAssets)
                Assert.That(EditorJsonUtility.ToJson(pair.Key), Is.EqualTo(pair.Value), "Shared serialized asset changed: " + AssetDatabase.GetAssetPath(pair.Key));
        }
        private void AssertFilesUnchanged()
        {
            if (originalBytes != null) Assert.That(File.ReadAllBytes(originalPath), Is.EqualTo(originalBytes));
            if (copyBytes != null) Assert.That(File.ReadAllBytes(copyPath), Is.EqualTo(copyBytes));
            Assert.That(SnapshotPersistentData(), Is.EqualTo(persistentFilesBefore),
                "Application.persistentDataPath changed during the isolated acceptance run.");
        }
        private static string[] SnapshotPersistentData()
        {
            var root = Application.persistentDataPath;
            if (!Directory.Exists(root)) return Array.Empty<string>();
            return Directory.GetFiles(root, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/') + "=" + Hash(File.ReadAllBytes(path)))
                .OrderBy(entry => entry, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        private void Flush()
        {
            if (run != null && directory != null) File.WriteAllText(Path.Combine(directory, "scene-acceptance.json"), JsonUtility.ToJson(run, true));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ExceptionDispatchInfo failure = null;
            AsyncOperation unload = null;
            try
            {
                if (subscribed && view != null)
                {
                    view.CommandRequested -= commandHandler; view.SettingsChanged -= settingsHandler;
                    view.NewGameRequested -= newGameHandler; view.ContinueRequested -= continueHandler; view.MenuOpenRequested -= menuHandler;
                }
                if (run != null)
                {
                    run.finishedUtc = DateTime.UtcNow.ToString("o"); run.testBodyCompleted = completed;
                    run.runnerStatusAtTearDown = TestContext.CurrentContext.Result.Outcome.Status.ToString();
                    Record("TearDown; retain all evidence and the prepared scene copy.");
                }
                if (bootstrap != null && store != null) AssertIsolated();
                AssertFilesUnchanged(); AssertAssetsUnchanged();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                Time.timeScale = initialTimeScale;
                if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
                if (scene.IsValid() && scene.isLoaded) unload = SceneManager.UnloadSceneAsync(scene);
            }
            var deadline = Time.realtimeSinceStartup + DeadlineSeconds;
            while (unload != null && !unload.isDone && Time.realtimeSinceStartup < deadline) yield return null;
            failure?.Throw();
            Assert.That(scene.IsValid() && scene.isLoaded, Is.False, "Acceptance scene did not unload within 8 realtime seconds.");
        }

        private T Handler<T>(string name) where T : class => (T)(object)Delegate.CreateDelegate(typeof(T), bootstrap, Method(name));
        private static MethodInfo Method(string name)
        {
            var method = typeof(Day1Bootstrap).GetMethod(name, PrivateInstance);
            Assert.That(method, Is.Not.Null, "Existing Bootstrap API changed: " + name); return method;
        }
        private void Invoke(string name)
        {
            CollectionAssert.Contains(new[] { "Render", "RebuildPresenterChain" }, name);
            try { Method(name).Invoke(bootstrap, null); }
            catch (TargetInvocationException exception)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException ?? exception).Throw(); throw;
            }
        }
        private void Set(string name, object value)
        {
            CollectionAssert.Contains(new[] { "firstNightContent", "content", "flow", "catalog", "sessionSaveSchemaVersion", "saveStore", "legacySavePath", "campaignSavePath" }, name);
            Field(name).SetValue(bootstrap, value);
        }
        private T Get<T>(string name) => (T)Field(name).GetValue(bootstrap);
        private static FieldInfo Field(string name)
        {
            var field = typeof(Day1Bootstrap).GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "Existing Bootstrap field changed: " + name); return field;
        }
        private static string Absolute(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        private static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        private sealed class MemoryStore : IDay1SaveStore
        {
            public Day1Snapshot Saved { get; private set; }
            public int Saves, Deletes, Loads, Quarantines, HasSaveQueries;
            public bool HasSave { get { HasSaveQueries++; return Saved != null; } }
            public void Save(Day1Snapshot snapshot)
            {
                LogAssert.Expect(LogType.Log, "Day1Bootstrap saved at phase " + snapshot.Phase);
                Saves++; Saved = snapshot.Clone();
            }
            public void Delete() { Deletes++; Saved = null; }
            public bool TryLoad(out Day1Snapshot snapshot, out string error)
            {
                Loads++; snapshot = Saved?.Clone(); error = snapshot == null ? "No private memory save" : null; return snapshot != null;
            }
            public BadSaveDisposition QuarantineRejectedSave(out string badCopyPath, out string error)
            {
                Quarantines++; badCopyPath = null; error = null; return BadSaveDisposition.NothingToQuarantine;
            }
        }

        [Serializable]
        private sealed class Preparation
        {
            public int formatVersion;
            public string originalAssetPath, originalAbsolutePath, originalSha256Before, originalSha256After;
            public string copyAssetPath, copyAbsolutePath, copySha256, bootstrapGameObjectFileId, scope;
            public bool bootstrapInactive;
        }
        [Serializable]
        private sealed class Run
        {
            public string test, startedUtc, finishedUtc, unityVersion, platform, operatingSystem, graphicsDevice, graphicsApi, command;
            public string scope, preparationMetadata, originalScene, copyScene, originalSha256, copySha256, captureMethod, timing, limitations;
            public string backgroundSprite, backgroundMaterial, cueAsset, runnerStatusAtTearDown;
            public int width, height;
            public float timeScale;
            public bool batchMode, testBodyCompleted;
            public List<Entry> entries = new List<Entry>();
        }
        [Serializable]
        private sealed class Entry
        {
            public string utc, operation, phase, snapshot, lineKey, speaker, visibleText, appliedMode, screenshot, screenshotSha256;
            public int frame, screenWidth, screenHeight, width, height, storeSaves, storeDeletes, storeLoads, storeQuarantines, storeHasSaveQueries;
            public float realtime;
            public bool menuVisible, settingsVisible, bootstrapInactive;
            public string[] visibleIds;
            public ModelEvidence[] models;
        }
        [Serializable]
        private sealed class ModelEvidence
        {
            public string characterId, profileAsset, prefabAsset, mocAsset, motionTag, expectedMotionTag, modelInstance;
            public int motionVersion, expressionVersion, expressionIndex;
            public bool revived, active, currentMotionHasMatchingSdkRecord;
            public string[] sdkRecords;
        }
    }
}
#endif
