#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    [Explicit("Requires manual EditMode preparation into a fresh DAY1_EVIDENCE_DIR")]
    public sealed class InteractionBPlayModeTests
    {
        private const string Formal = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string Copy = "Assets/NeonTeahouse/Tests/PlayMode/InteractionBScene.unity";
        private const string Scope = "Injected saved Interaction B scene; permanently inactive Bootstrap; memory store only; production Awake, disk persistence and audio output not tested.";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private Scene scene, previousScene;
        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Canvas canvas;
        private Camera camera;
        private CharacterModelRegistry registry;
        private MemoryStore store;
        private Receipt receipt;
        private string evidence, directory, bootstrapJson;
        private string[] persistentBefore;
        private readonly Dictionary<Object, string> assets = new Dictionary<Object, string>();
        private readonly List<Action> unsubscribe = new List<Action>();
        private readonly List<Day1Command> commands = new List<Day1Command>();
        private readonly Dictionary<string, int> events = new Dictionary<string, int>();
        private RectTransform[] markers;
        private int sequence, recordSequence;
        private bool backgroundBefore, completed;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            scene = default; bootstrap = null; view = null; store = null; receipt = null; directory = null;
            unsubscribe.Clear(); commands.Clear(); events.Clear(); assets.Clear(); sequence = recordSequence = 0; completed = false;
            previousScene = SceneManager.GetActiveScene(); backgroundBefore = Application.runInBackground;
            persistentBefore = FingerprintPersistent();
            Assert.That(Object.FindObjectsByType<Day1Bootstrap>(FindObjectsInactive.Include), Is.Empty,
                "Coordinator must leave an empty scene; never activate the production Bootstrap.");
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsInactive.Include), Is.Empty);
            Assert.That(Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include), Is.Empty);
            evidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(!string.IsNullOrWhiteSpace(evidence) && Path.IsPathFullyQualified(evidence) && Directory.Exists(evidence), Is.True);
            evidence = Path.GetFullPath(evidence);
            var receiptPath = Path.Combine(evidence, "interaction-b-preparation.json");
            Assert.That(File.Exists(receiptPath), Is.True, "Run InteractionBPreparationTests alone first, using this same evidence directory.");
            receipt = JsonUtility.FromJson<Receipt>(File.ReadAllText(receiptPath));
            Assert.That(receipt.formatVersion, Is.EqualTo(1)); Assert.That(receipt.scope, Is.EqualTo(Scope));
            Assert.That(receipt.formalAssetPath, Is.EqualTo(Formal)); Assert.That(receipt.copyAssetPath, Is.EqualTo(Copy));
            Assert.That(receipt.formalAbsolutePath, Is.EqualTo(Absolute(Formal))); Assert.That(receipt.copyAbsolutePath, Is.EqualTo(Absolute(Copy)));
            Assert.That(receipt.bootstrapInactive, Is.True); AssertFiles();
            AssertSavedInactive(); // Must precede LoadSceneInPlayMode: disabling after Awake is too late.
            directory = Path.Combine(evidence, TestContext.CurrentContext.Test.Name + "-" + Guid.NewGuid().ToString("N"));
            Assert.That(Directory.Exists(directory), Is.False); Directory.CreateDirectory(directory);
            WriteNew(Path.Combine(directory, "run-scope.json"), JsonUtility.ToJson(new RunScope
            {
                utc = DateTime.UtcNow.ToString("o"), test = TestContext.CurrentContext.Test.FullName,
                scope = Scope, unityVersion = Application.unityVersion, environment = SystemInfo.operatingSystem,
                graphics = SystemInfo.graphicsDeviceName, graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                batchMode = Application.isBatchMode, receipt = receiptPath,
                command = Environment.GetEnvironmentVariable("DAY1_ACCEPTANCE_COMMAND") ?? "Coordinator command not supplied",
                limitations = "Callback test invokes existing Button.onClick and existing Bootstrap delegates; not pointer evidence. Composite captures explicitly attach the saved canvas to saved camera, with two disclosed test markers. Native test requires Win32 driver and records cropped actual Game View with disclosed corner markers. No fabricated dialogue, cue or native PASS. Timing varies with editor focus and graphics host; each native step has a 240 second bound."
            }, true));
            scene = EditorSceneManager.LoadSceneInPlayMode(Copy, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True); Assert.That(SceneManager.SetActiveScene(scene), Is.True);
            bootstrap = Components<Day1Bootstrap>().Single();
            Assert.That(bootstrap.gameObject.activeSelf || bootstrap.gameObject.activeInHierarchy, Is.False);
            Assert.That(bootstrap.Flow, Is.Null); Assert.That(bootstrap.IsSaveStoreBound, Is.False); Assert.That(bootstrap.AmbienceSource, Is.Null);
            bootstrapJson = EditorJsonUtility.ToJson(bootstrap);
            view = bootstrap.View; Assert.That(view, Is.Not.Null); Assert.That(view.isActiveAndEnabled, Is.True);
            registry = Get<CharacterModelRegistry>("characterRegistry"); Assert.That(registry, Is.Not.Null);
            Assert.That(registry.Validate(), Is.Empty); Assert.That(bootstrap.CharacterStage, Is.Not.Null);
            Remember(registry); foreach (var profile in registry.characters) Remember(profile);
            canvas = view.GetComponentInParent<Canvas>(); Assert.That(canvas, Is.Not.Null);
            camera = Components<Camera>().Single(c => c.CompareTag("MainCamera"));
            var first = Day1ContentLoader.Load(Get<TextAsset>("day1Json").text, DayContentShape.ForDay(1));
            var catalog = TeaCatalog.Load(Get<TextAsset>("teaJson").text);
            store = new MemoryStore();
            Set("firstNightContent", first); Set("content", first); Set("catalog", catalog);
            Set("flow", new Day1Flow(first, catalog)); Set("sessionSaveSchemaVersion", first.saveSchemaVersion);
            Set("saveStore", store); Set("legacySavePath", null); Set("campaignSavePath", null);
            Wire(); Invoke("RebuildPresenterChain"); view.ApplySettings(bootstrap.Flow.Snapshot.Settings);
            view.ShowMenu(false); Invoke("Render");
            AddMarkers(); Application.runInBackground = true;
            yield return null; AssertIsolated(); Record("setup");
            TestContext.Out.WriteLine("Interaction B evidence and native handshake directory: " + directory);
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator FourNight_ServiceCallbacksAndModals()
        {
            Press(view.NewGameButton); Assert.That(EventCount("NewGame"), Is.EqualTo(1));
            Assert.That(store.Deletes, Is.EqualTo(1)); AssertDraftDefaults();
            for (var day = 1; day <= 4; day++)
            {
                Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(day));
                yield return AdvancePhase(Day1Phase.Intro, false);
                AssertPhase(Day1Phase.Ready);
                var need = Node<Text>("ServicePanel/CustomerNeed").text;
                Assert.That(need, Is.Not.Empty); var progress = Node<Text>("ServicePanel/ServiceProgress").text;
                Assert.That(view.BrewButton.IsInteractable(), Is.False);
                if (day % 2 == 1) yield return Observe(false); else yield return Converse(false);
                Assert.That(Node<Text>("ServicePanel/ServiceProgress").text, Is.Not.EqualTo(progress));
                Assert.That(view.BrewButton.IsInteractable(), Is.False);
                if (day % 2 == 1) yield return Converse(false); else yield return Observe(false);
                AssertPhase(Day1Phase.Ready); Assert.That(view.BrewButton.IsInteractable(), Is.True);
                Assert.That(Node<Text>("ServicePanel/CustomerNeed").text, Is.EqualTo(need));
                yield return Composite("night" + day + "-Ready");
                Press(view.BrewButton); AssertPhase(Day1Phase.Brewing);
                Press(Node<Button>("TeaPanel/TemperatureRow/Temperature:80"));
                Press(Node<Button>("TeaPanel/SteepRow/Steep:30"));
                view.JournalInput.text = "第" + day + "夜尚未提交的手账。";
                Assert.That(view.SelectedTemperature, Is.EqualTo(80)); Assert.That(view.SelectedSteepSeconds, Is.EqualTo(30));
                yield return Composite("night" + day + "-Brewing");
                yield return ModalRoundTrips();
                var state = State(); var count = commands.Count; var saves = store.Saves;
                Press(Node<Button>("TeaPanel/BrewConfirm")); AssertModal("BrewReviewPanel"); AssertStable(state, count, saves);
                Assert.That(Node<Text>("BrewReviewPanel/Summary").text, Is.Not.Empty);
                yield return Composite("night" + day + "-BrewReview");
                Press(Node<Button>("BrewReviewPanel/CancelButton")); AssertStable(state, count, saves);
                Assert.That(Node<RectTransform>("BrewReviewPanel").gameObject.activeSelf, Is.False);
                AssertValidFocus();
                Press(Node<Button>("TeaPanel/BrewConfirm"));
                Press(Node<Button>("BrewReviewPanel/ConfirmButton"));
                AssertPhase(Day1Phase.Feedback); Assert.That(commands.Count, Is.EqualTo(count + 1));
                Assert.That(commands.Last().Type, Is.EqualTo(Day1CommandType.Brew));
                Assert.That(commands.Last().TeaSelection.Value.Temperature, Is.EqualTo(80));
                Assert.That(commands.Last().TeaSelection.Value.SteepSeconds, Is.EqualTo(30));
                Assert.That(store.Saves, Is.EqualTo(saves + 1));
                // Explicit stale callback probes are callback evidence only, never claimed as native clicks.
                state = State(); count = commands.Count; saves = store.Saves;
                Node<Button>("BrewReviewPanel/ConfirmButton").onClick.Invoke();
                Node<Button>("TeaPanel/BrewConfirm").onClick.Invoke(); AssertStable(state, count, saves);
                DetailsVisible(false);
                Press(Node<Button>("FeedbackPanel/DetailsButton")); DetailsVisible(true); AssertStable(state, count, saves);
                Press(Node<Button>("FeedbackPanel/DetailsButton")); DetailsVisible(false); AssertStable(state, count, saves);
                yield return Composite("night" + day + "-Feedback");
                Press(Node<Button>("FeedbackPanel/ContinueButton"));
                if (day == 4)
                {
                    AssertPhase(Day1Phase.PostTeaChoice); Assert.That(view.CurrentDialogueLine, Is.Null);
                    Press(EnabledChoice()); AssertPhase(Day1Phase.IdentityReveal);
                    yield return AdvancePhase(Day1Phase.IdentityReveal, false);
                }
                AssertPhase(Day1Phase.Departure); yield return AdvancePhase(Day1Phase.Departure, false);
                AssertPhase(Day1Phase.DayComplete); Press(view.AdvanceButton); AssertPhase(Day1Phase.Backroom);
                yield return Composite("night" + day + "-Backroom");
                view.JournalInput.text = "第" + day + "夜的真实按钮回调验收记录。";
                Assert.That(view.JournalInput.text.Trim(), Is.Not.Empty); Press(view.SaveJournalButton);
                AssertPhase(Day1Phase.SliceComplete); Assert.That(bootstrap.Flow.Snapshot.JournalSaved, Is.True);
                if (day < 4)
                {
                    Assert.That(view.GateRowObject.activeInHierarchy, Is.True); Press(view.GateButton);
                    Assert.That(EventCount("GateAdvance"), Is.EqualTo(day));
                    Assert.That(bootstrap.Flow.Snapshot.CompletedNights.Count, Is.EqualTo(day));
                    AssertPhase(Day1Phase.Intro); AssertDraftDefaults(); yield return null;
                }
                else
                {
                    Assert.That(view.GateRowObject.activeSelf, Is.False, "The existing fourth-night gate must expose no fifth night.");
                    Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(4));
                    Assert.That(EventCount("GateAdvance"), Is.EqualTo(3));
                }
            }
            Assert.That(EventCount("Reset"), Is.Zero); Assert.That(EventCount("ClearSave"), Is.Zero);
            Assert.That(store.Deletes, Is.EqualTo(1)); Assert.That(store.Loads + store.Quarantines, Is.Zero);
            completed = true; Record("four-night assertions completed"); LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Native_ServiceMouseAndKeyboard()
        {
            Assert.That(Application.isBatchMode, Is.False, "Native verification requires a visible non-batch editor.");
            Assert.That(Application.platform, Is.EqualTo(RuntimePlatform.WindowsEditor));
            FocusExistingGameView();
            yield return null; yield return null;
            yield return Native("focus", null, "Focus owned editor Game View; coordinator must already be running this exact test.");
            yield return NativeClick(view.NewGameButton); AssertPhase(Day1Phase.Intro);
            Assert.That(EventCount("NewGame"), Is.EqualTo(1)); Assert.That(store.Deletes, Is.EqualTo(1)); AssertDraftDefaults();
            yield return AdvancePhase(Day1Phase.Intro, true); AssertPhase(Day1Phase.Ready);
            yield return Native("capture", null, "Ready");
            yield return Converse(true); yield return Observe(true); AssertPhase(Day1Phase.Ready);
            yield return NativeClick(view.BrewButton); AssertPhase(Day1Phase.Brewing);
            yield return Native("capture", null, "Brewing");
            var hiddenBase = Node<Button>("TeaPanel/BaseRow/Base:black"); var hiddenBrew = Node<Button>("TeaPanel/BrewConfirm");
            yield return NativeClick(Node<Button>("ServicePanel/InfoButton")); AssertModal("InfoPanel");
            var state = State(); var count = commands.Count; var saves = store.Saves;
            yield return Native("capture", null, "Info");
            // Only actual Win32 clicks at the underlying control coordinates. No Invoke fallback.
            yield return Native("click", hiddenBase, "Attempt underlying tea selection while Info covers the service");
            AssertStable(state, count, saves); AssertModal("InfoPanel");
            yield return Native("click", hiddenBrew, "Attempt underlying BrewConfirm while Info covers the service");
            AssertStable(state, count, saves); AssertModal("InfoPanel");
            for (var i = 0; i < 12; i++)
            {
                yield return Native(i % 2 == 0 ? "right" : "down", null, "Native arrow modal confinement");
                AssertModal("InfoPanel"); AssertStable(state, count, saves);
            }
            yield return NativeClick(Node<Button>("InfoPanel/CloseButton")); AssertValidFocus(); AssertStable(state, count, saves);
            yield return NativeClick(hiddenBrew); AssertModal("BrewReviewPanel"); AssertStable(state, count, saves);
            yield return Native("capture", null, "BrewReview");
            yield return NativeClick(Node<Button>("BrewReviewPanel/CancelButton")); AssertStable(state, count, saves);
            yield return NativeClick(hiddenBrew); AssertModal("BrewReviewPanel");
            yield return NativeReturn(Node<Button>("BrewReviewPanel/ConfirmButton"));
            AssertPhase(Day1Phase.Feedback); Assert.That(commands.Count, Is.EqualTo(count + 1));
            Assert.That(commands.Last().Type, Is.EqualTo(Day1CommandType.Brew)); Assert.That(store.Saves, Is.EqualTo(saves + 1));
            DetailsVisible(false); state = State(); count = commands.Count; saves = store.Saves;
            yield return NativeClick(Node<Button>("FeedbackPanel/DetailsButton")); DetailsVisible(true); AssertStable(state, count, saves);
            yield return NativeClick(Node<Button>("FeedbackPanel/DetailsButton")); DetailsVisible(false); AssertStable(state, count, saves);
            yield return Native("capture", null, "Feedback");
            // Clicking Continue avoids assuming the Details toggle restores a different selection.
            yield return NativeClick(Node<Button>("FeedbackPanel/ContinueButton")); AssertPhase(Day1Phase.Departure);
            yield return AdvancePhase(Day1Phase.Departure, true); AssertPhase(Day1Phase.DayComplete);
            yield return NativeReturn(view.AdvanceButton); AssertPhase(Day1Phase.Backroom);
            yield return NativeClick(view.JournalInput);
            const string journal = "原生鼠标与键盘输入手账。";
            yield return Native("text", view.JournalInput, "Unicode SendInput journal draft", journal);
            Assert.That(view.JournalInput.text, Is.EqualTo(journal));
            yield return Native("capture", null, "Backroom");
            Assert.That(EventCount("Reset") + EventCount("ClearSave") + EventCount("GateAdvance"), Is.Zero);
            Assert.That(store.Deletes, Is.EqualTo(1)); AssertIsolated();
            completed = true; Record("native assertions completed; driver responses are input receipts, NUnit determines outcome");
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator Observe(bool native)
        {
            if (native) yield return NativeClick(view.ObserveButton); else Press(view.ObserveButton);
            AssertPhase(Day1Phase.Observation); Assert.That(bootstrap.Flow.Snapshot.Observed, Is.True);
            if (native) yield return NativeReturn(view.AdvanceButton); else Press(view.AdvanceButton);
            AssertPhase(Day1Phase.Ready);
        }
        private IEnumerator Converse(bool native)
        {
            if (native) yield return NativeClick(view.ConversationButton); else Press(view.ConversationButton);
            AssertPhase(Day1Phase.Conversation);
            var preview = bootstrap.Content.conversation.previewLines;
            var guard = 0;
            while (bootstrap.Flow.Snapshot.ConversationLineIndex < preview.Length)
            {
                Assert.That(++guard, Is.LessThanOrEqualTo(64));
                var index = bootstrap.Flow.Snapshot.ConversationLineIndex; var line = view.CurrentDialogueLine;
                Assert.That(line, Is.Not.Null); Assert.That(line.speaker, Is.EqualTo(preview[index].speaker));
                Assert.That(line.text, Is.EqualTo(preview[index].text));
                if (native) yield return NativeReturn(view.AdvanceButton); else Press(view.AdvanceButton);
                Assert.That(bootstrap.Flow.Snapshot.ConversationLineIndex, Is.EqualTo(index + 1));
            }
            Assert.That(view.CurrentDialogueLine, Is.Null, "The afterChoices prompt must not be advanced as a fabricated dialogue line.");
            Assert.That(view.AdvanceButton.gameObject.activeInHierarchy && view.AdvanceButton.IsInteractable(), Is.False);
            var choice = EnabledChoice(); var count = commands.Count;
            if (native) yield return NativeClick(choice); else Press(choice);
            Assert.That(commands.Count, Is.EqualTo(count + 1)); Assert.That(commands.Last().Type, Is.EqualTo(Day1CommandType.ChooseConversation));
            Assert.That(bootstrap.Flow.Snapshot.ConversationResolved, Is.True); AssertPhase(Day1Phase.Ready);
        }
        private IEnumerator AdvancePhase(Day1Phase phase, bool native)
        {
            var guard = 0;
            while (bootstrap.Flow.Snapshot.Phase == phase)
            {
                Assert.That(++guard, Is.LessThanOrEqualTo(64), phase + " bounded progress");
                if (phase != Day1Phase.IdentityReveal)
                    Assert.That(view.CurrentDialogueLine, Is.Not.Null, "Only real content dialogue lines may be advanced: " + phase);
                // IdentityReveal can begin with the selected choice's speakerless response.
                // Advance the existing UI without manufacturing a DialogueLine or cue for it.
                Assert.That(view.DialogueText.text, Is.Not.Empty);
                if (native) yield return NativeReturn(view.AdvanceButton); else { Press(view.AdvanceButton); yield return null; }
            }
        }
        private IEnumerator ModalRoundTrips()
        {
            var state = State(); var count = commands.Count; var saves = store.Saves;
            Press(Node<Button>("ServicePanel/InfoButton")); AssertModal("InfoPanel");
            AssertUnderlyingCallbackGuards(); AssertStable(state, count, saves);
            yield return Composite("Info"); Press(Node<Button>("InfoPanel/CloseButton")); AssertValidFocus(); AssertStable(state, count, saves);
            Press(view.SettingsButton); AssertModal("SettingsPanel"); AssertUnderlyingCallbackGuards();
            var settingsCount = EventCount("SettingsChanged");
            var volume = Mathf.Abs(view.VolumeSlider.value - 0.37f) < 0.001f ? 0.43f : 0.37f;
            view.VolumeSlider.value = volume;
            Assert.That(EventCount("SettingsChanged"), Is.EqualTo(settingsCount)); Assert.That(store.Saves, Is.EqualTo(saves));
            Press(view.SettingsCloseButton); Assert.That(EventCount("SettingsChanged"), Is.EqualTo(settingsCount + 1));
            Assert.That(store.Saves, Is.EqualTo(saves + 1)); Assert.That(bootstrap.Flow.Snapshot.Settings.VolumeForAudio, Is.EqualTo(volume).Within(0.0001f));
            AssertValidFocus();
            state = State(); count = commands.Count; saves = store.Saves;
            var menu = EventCount("MenuOpen"); Press(view.TopMenuButton); Assert.That(EventCount("MenuOpen"), Is.EqualTo(menu + 1));
            Assert.That(view.MenuVisible, Is.True); AssertStable(state, count, saves);
            var cabinet = EventCount("CabinetOpen"); Press(view.MenuCabinetButton); AssertModal("CabinetPanel");
            Assert.That(EventCount("CabinetOpen"), Is.EqualTo(cabinet + 1)); Assert.That(view.MenuVisible, Is.True);
            AssertUnderlyingCallbackGuards(); AssertStable(state, count, saves);
            Press(view.CabinetBackButton); Assert.That(view.MenuVisible, Is.True);
            var story = EventCount("StoryOpen"); Press(view.MenuStoryButton); AssertModal("StoryPanel");
            Assert.That(EventCount("StoryOpen"), Is.EqualTo(story + 1)); Assert.That(view.MenuVisible, Is.True);
            AssertUnderlyingCallbackGuards(); AssertStable(state, count, saves);
            Press(view.StoryBackButton); var continued = EventCount("Continue"); Press(view.ContinueButton);
            Assert.That(EventCount("Continue"), Is.EqualTo(continued + 1)); Assert.That(view.MenuVisible, Is.False);
            AssertStable(state, count, saves); AssertValidFocus();
            var manual = EventCount("ManualSave"); Press(view.TopSaveButton);
            Assert.That(EventCount("ManualSave"), Is.EqualTo(manual + 1)); Assert.That(store.Saves, Is.EqualTo(saves + 1));
            Assert.That(State(), Is.EqualTo(state));
        }
        private void AssertUnderlyingCallbackGuards()
        {
            var state = State(); var count = commands.Count; var saves = store.Saves;
            Node<Button>("TeaPanel/BaseRow/Base:black").onClick.Invoke();
            Node<Button>("TeaPanel/BrewConfirm").onClick.Invoke(); view.AdvanceButton.onClick.Invoke();
            AssertStable(state, count, saves);
            Assert.That(Node<Button>("TeaPanel/BaseRow/Base:black").navigation.mode, Is.EqualTo(Navigation.Mode.None));
        }
        private void AssertModal(string name)
        {
            var panel = Node<RectTransform>(name);
            foreach (var other in new[] { "InfoPanel", "SettingsPanel", "CabinetPanel", "StoryPanel", "BrewReviewPanel" })
                Assert.That(Node<RectTransform>(other).gameObject.activeSelf, Is.EqualTo(name == other), "Exclusive modal " + other);
            var selected = EventSystem.current.currentSelectedGameObject;
            Assert.That(selected, Is.Not.Null); Assert.That(selected.transform.IsChildOf(panel), Is.True, "Selected object must stay inside " + name);
            foreach (var selectable in panel.GetComponentsInChildren<Selectable>().Where(s => s.IsInteractable()))
                foreach (var neighbor in new[] { selectable.FindSelectableOnUp(), selectable.FindSelectableOnDown(), selectable.FindSelectableOnLeft(), selectable.FindSelectableOnRight() })
                    if (neighbor != null) Assert.That(neighbor.transform.IsChildOf(panel), Is.True, "Navigation remains inside " + name);
        }
        private void AssertValidFocus()
        {
            var selected = EventSystem.current.currentSelectedGameObject; Assert.That(selected, Is.Not.Null);
            Assert.That(selected.activeInHierarchy, Is.True); Assert.That(selected.GetComponent<Selectable>().IsInteractable(), Is.True);
        }
        private void DetailsVisible(bool visible)
        {
            foreach (var text in new[] { view.FeedbackGradeText, view.FeedbackTeaText, view.FeedbackDetailText })
                Assert.That(text.gameObject.activeInHierarchy, Is.EqualTo(visible), text.name);
        }
        private Button EnabledChoice() => view.ChoiceButtons.First(b => b.gameObject.activeInHierarchy && b.IsInteractable());
        private void AssertDraftDefaults()
        {
            Assert.That(DraftId("SelectedBaseId", "selectedBase"), Is.EqualTo("white"));
            Assert.That(DraftId("SelectedAddonId", "selectedAddon"), Is.EqualTo("osmanthus"));
            Assert.That(view.SelectedTemperature, Is.EqualTo(80)); Assert.That(view.SelectedSteepSeconds, Is.EqualTo(60));
            Assert.That(view.JournalInput.text, Is.Empty);
        }
        private string DraftId(string property, string field) => (string)(typeof(Day1View).GetProperty(property)?.GetValue(view) ??
            typeof(Day1View).GetField(field, Private).GetValue(view));
        private string Draft() => DraftId("SelectedBaseId", "selectedBase") + "/" + DraftId("SelectedAddonId", "selectedAddon") + "/" +
            view.SelectedTemperature + "/" + view.SelectedSteepSeconds + "/" + view.JournalInput.text;
        private string Snapshot() => JsonUtility.ToJson(bootstrap.Flow.Snapshot);
        private string State() => Snapshot() + "\n" + Draft();
        private void AssertStable(string state, int count, int saves)
        {
            Assert.That(State(), Is.EqualTo(state)); Assert.That(commands.Count, Is.EqualTo(count)); Assert.That(store.Saves, Is.EqualTo(saves)); AssertIsolated();
        }
        private void AssertPhase(Day1Phase phase) => Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(phase));
        private void Press(Button button)
        {
            AssertIsolated(); Assert.That(button, Is.Not.Null); Assert.That(button.gameObject.activeInHierarchy, Is.True, button.name);
            Assert.That(button.IsInteractable(), Is.True, button.name); button.onClick.Invoke(); Record("callback button: " + button.name);
        }
        private T Node<T>(string path) where T : Component
        {
            var t = view.transform.Find(path); Assert.That(t, Is.Not.Null, path);
            var c = t.GetComponent<T>(); Assert.That(c, Is.Not.Null, path); return c;
        }

        private void Wire()
        {
            Action<Day1Command> command = c => { AssertIsolated(); commands.Add(c); Count("CommandRequested"); Handler<Action<Day1Command>>("OnCommandRequested")(c); };
            view.CommandRequested += command; unsubscribe.Add(() => view.CommandRequested -= command);
            Action<Day1Settings> settings = s => { Count("SettingsChanged"); Handler<Action<Day1Settings>>("OnSettingsChanged")(s); };
            view.SettingsChanged += settings; unsubscribe.Add(() => view.SettingsChanged -= settings);
            Action fresh = () => { AssertIsolated(); Count("NewGame"); Handler<Action>("OnNewGameRequested")(); };
            Action resume = () => { Count("Continue"); Handler<Action>("OnContinueRequested")(); };
            Action menu = () => { Count("MenuOpen"); Handler<Action>("OnMenuOpenRequested")(); };
            Action save = () => { AssertIsolated(); Count("ManualSave"); Handler<Action>("OnManualSaveRequested")(); };
            Action gate = () => { AssertIsolated(); Count("GateAdvance"); Handler<Action>("OnGateAdvanceRequested")(); };
            Action story = () => { Count("StoryOpen"); Handler<Action>("OnStoryOpenRequested")(); };
            Action<Day1CabinetEntry> cabinet = e => { Count("CabinetOpen"); Handler<Action<Day1CabinetEntry>>("OnCabinetOpenRequested")(e); };
            Action reset = () => { Count("Reset"); Assert.Fail("Reset forbidden: destructive production handler is deliberately not subscribed."); };
            Action clear = () => { Count("ClearSave"); Assert.Fail("ClearSave forbidden: destructive production handler is deliberately not subscribed."); };
            view.NewGameRequested += fresh; view.ContinueRequested += resume; view.MenuOpenRequested += menu;
            view.ManualSaveRequested += save; view.GateAdvanceRequested += gate; view.StoryOpenRequested += story;
            view.CabinetOpenRequested += cabinet; view.ResetRequested += reset; view.ClearSaveRequested += clear;
            unsubscribe.Add(() => { view.NewGameRequested -= fresh; view.ContinueRequested -= resume; view.MenuOpenRequested -= menu;
                view.ManualSaveRequested -= save; view.GateAdvanceRequested -= gate; view.StoryOpenRequested -= story;
                view.CabinetOpenRequested -= cabinet; view.ResetRequested -= reset; view.ClearSaveRequested -= clear; });
        }
        private void Count(string name) { events[name] = EventCount(name) + 1; }
        private int EventCount(string name) => events.TryGetValue(name, out var n) ? n : 0;
        private T Handler<T>(string name) where T : class => (T)(object)Delegate.CreateDelegate(typeof(T), bootstrap, Method(name));
        private static MethodInfo Method(string name) => typeof(Day1Bootstrap).GetMethod(name, Private) ?? throw new MissingMethodException(name);
        private void Invoke(string name)
        {
            CollectionAssert.Contains(new[] { "RebuildPresenterChain", "Render" }, name);
            try { Method(name).Invoke(bootstrap, null); }
            catch (TargetInvocationException ex) { ExceptionDispatchInfo.Capture(ex.InnerException ?? ex).Throw(); }
        }
        private static FieldInfo Field(string name) => typeof(Day1Bootstrap).GetField(name, Private) ?? throw new MissingFieldException(name);
        private T Get<T>(string name) => (T)Field(name).GetValue(bootstrap);
        private void Set(string name, object value)
        {
            CollectionAssert.Contains(new[] { "firstNightContent", "content", "catalog", "flow", "sessionSaveSchemaVersion", "saveStore", "legacySavePath", "campaignSavePath" }, name);
            Field(name).SetValue(bootstrap, value);
        }
        private IEnumerable<T> Components<T>() where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));
        private void Remember(Object asset) { Assert.That(EditorUtility.IsPersistent(asset), Is.True); assets[asset] = EditorJsonUtility.ToJson(asset); }
        private void AssertIsolated()
        {
            Assert.That(bootstrap.gameObject.activeSelf || bootstrap.gameObject.activeInHierarchy, Is.False);
            Assert.That(Get<string>("legacySavePath"), Is.Null); Assert.That(Get<string>("campaignSavePath"), Is.Null);
            Assert.That(Get<IDay1SaveStore>("saveStore"), Is.SameAs(store)); Assert.That(bootstrap.AmbienceSource, Is.Null);
            Assert.That(EditorJsonUtility.ToJson(bootstrap), Is.EqualTo(bootstrapJson));
            Assert.That(bootstrap.View, Is.SameAs(view)); Assert.That(Get<CharacterModelRegistry>("characterRegistry"), Is.SameAs(registry));
            Assert.That(store.Loads + store.Quarantines, Is.Zero);
        }
        private void AssertFiles()
        {
            Assert.That(Hash(File.ReadAllBytes(Absolute(Formal))), Is.EqualTo(receipt.formalSha256));
            Assert.That(Hash(File.ReadAllBytes(Absolute(Copy))), Is.EqualTo(receipt.copySha256));
            Assert.That(Hash(File.ReadAllBytes(Absolute(Formal) + ".meta")), Is.EqualTo(receipt.formalMetaSha256));
            Assert.That(Hash(File.ReadAllBytes(Absolute(Copy) + ".meta")), Is.EqualTo(receipt.copyMetaSha256));
        }
        private void AssertSavedInactive()
        {
            var text = File.ReadAllText(Absolute(Copy));
            var scriptGuid = AssetDatabase.AssetPathToGUID("Assets/NeonTeahouse/Runtime/Day1Bootstrap.cs");
            Assert.That(scriptGuid, Is.Not.Empty);
            var docs = Regex.Matches(text, @"(?ms)^--- !u!(?<type>\d+) &(?<id>-?\d+)[^\r\n]*\r?\n(?<body>.*?)(?=^--- !u!|\z)").Cast<Match>().ToArray();
            Assert.That(docs.Any(d => d.Groups["type"].Value == "1001"), Is.False, "Refuse prefab instances that could hide another Bootstrap.");
            var b = docs.Single(d => d.Groups["type"].Value == "114" && Regex.IsMatch(d.Groups["body"].Value,
                @"(?m)^  m_Script: \{fileID: 11500000, guid: " + Regex.Escape(scriptGuid) + @", type: 3\}\r?$"));
            var id = Regex.Match(b.Groups["body"].Value, @"(?m)^  m_GameObject: \{fileID: (?<id>-?\d+)\}\r?$").Groups["id"].Value;
            Assert.That(id, Is.EqualTo(receipt.bootstrapGameObjectFileId));
            var host = docs.Single(d => d.Groups["type"].Value == "1" && d.Groups["id"].Value == id);
            Assert.That(Regex.IsMatch(host.Groups["body"].Value, @"(?m)^  m_IsActive: 0\r?$"), Is.True);
        }

        private void AddMarkers()
        {
            markers = new RectTransform[2];
            for (var i = 0; i < 2; i++)
            {
                var go = new GameObject("InteractionBTestCalibration" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(canvas.transform, false); var rect = go.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = rect.pivot = i == 0 ? new Vector2(0, 1) : new Vector2(1, 0);
                rect.sizeDelta = new Vector2(16, 16); rect.anchoredPosition = i == 0 ? new Vector2(8, -8) : new Vector2(-8, 8);
                var image = go.GetComponent<Image>(); image.raycastTarget = false;
                image.color = i == 0 ? new Color32(251, 3, 197, 255) : new Color32(7, 249, 83, 255);
                markers[i] = rect;
            }
        }
        private Vector2 ScreenCenter(Component c)
        {
            var rect = c.transform as RectTransform; Assert.That(rect, Is.Not.Null);
            return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                rect.TransformPoint(rect.rect.center));
        }
        private void FocusExistingGameView()
        {
            var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            Assert.That(gameViewType, Is.Not.Null, "Unity GameView type is unavailable.");
            var getWindow = typeof(EditorWindow).GetMethod("GetWindow", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(Type), typeof(bool), typeof(string), typeof(bool) }, null);
            Assert.That(getWindow, Is.Not.Null, "UnityEditor.EditorWindow.GetWindow(Type, ...) is unavailable.");
            var gameView = getWindow.Invoke(null, new object[] { gameViewType, false, null, true }) as EditorWindow;
            Assert.That(gameView, Is.Not.Null);
            gameView.Show(); gameView.Focus(); gameView.maximized = true; gameView.Show(); gameView.Focus();
        }

        private IEnumerator NativeClick(Component c)
        {
            Assert.That(c.gameObject.activeInHierarchy, Is.True);
            Assert.That(c.GetComponent<Selectable>().IsInteractable(), Is.True);
            yield return Native("click", c, "Native click " + c.name);
        }
        private IEnumerator NativeReturn(Button expected)
        {
            Assert.That(expected.gameObject.activeInHierarchy && expected.IsInteractable(), Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(expected.gameObject),
                "Keyboard contract: do not programmatically select a control to make a native claim.");
            yield return Native("return", expected, "Native Return on actual selected " + expected.name);
        }
        private IEnumerator Native(string operation, Component target, string label, string text = null)
        {
            yield return null; yield return null; Canvas.ForceUpdateCanvases(); AssertIsolated();
            var seq = ++sequence; var point = target == null ? Vector2.zero : ScreenCenter(target);
            var a = ScreenCenter(markers[0]); var b = ScreenCenter(markers[1]);
            var request = Evidence(operation + ": " + label);
            request.sequence = seq; request.pid = System.Diagnostics.Process.GetCurrentProcess().Id;
            request.operation = operation; request.targetName = target == null ? null : target.name;
            request.targetX = point.x; request.targetY = point.y; request.text = text;
            request.markerAX = a.x; request.markerAY = a.y; request.markerBX = b.x; request.markerBY = b.y;
            var path = Path.Combine(directory, "request-" + seq.ToString("D5") + ".json");
            WriteNew(path, JsonUtility.ToJson(request, true));
            var responsePath = Path.Combine(directory, "response-" + seq.ToString("D5") + ".json");
            var deadline = Time.realtimeSinceStartup + 240f;
            while (!File.Exists(responsePath) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(File.Exists(responsePath), Is.True, "Native driver timed out after 240 seconds: " + path);
            var response = JsonUtility.FromJson<NativeResponse>(File.ReadAllText(responsePath));
            Assert.That(response.sequence, Is.EqualTo(seq)); Assert.That(response.pid, Is.EqualTo(request.pid));
            Assert.That(response.requestSha256, Is.EqualTo(Hash(File.ReadAllBytes(path))), "Response must identify the complete immutable request.");
            Assert.That(response.operation, Is.EqualTo(operation)); Assert.That(response.ok, Is.True, response.error);
            yield return null; yield return null; AssertIsolated(); Record("native response consumed: " + label);
            if (operation == "capture")
            {
                var shot = Path.GetFullPath(response.screenshot);
                Assert.That(Path.GetDirectoryName(shot), Is.EqualTo(directory));
                var bytes = File.ReadAllBytes(shot); Assert.That(Hash(bytes), Is.EqualTo(response.sha256));
                var decoded = new Texture2D(2, 2);
                try
                {
                    Assert.That(ImageConversion.LoadImage(decoded, bytes), Is.True);
                    Assert.That(decoded.width, Is.EqualTo(response.width)); Assert.That(decoded.height, Is.EqualTo(response.height));
                    Assert.That(response.width, Is.GreaterThan(100)); Assert.That(response.height, Is.GreaterThan(100));
                    Assert.That(decoded.GetPixels32().Where((p, i) => i % 73 == 0).Select(p => p.r + ":" + p.g + ":" + p.b).Distinct().Count(), Is.GreaterThan(20));
                }
                finally { Object.Destroy(decoded); }
            }
        }
        private IEnumerator Composite(string label)
        {
            yield return null;
            foreach (var width in new[] { 1920, 1280 }) CaptureComposite(width, width * 9 / 16, label);
        }
        private void CaptureComposite(int width, int height, string label)
        {
            AssertIsolated(); var state = State(); var mode = canvas.renderMode; var oldCamera = canvas.worldCamera;
            var plane = canvas.planeDistance; var order = canvas.sortingOrder; var scale = canvas.scaleFactor;
            var scaler = canvas.GetComponent<CanvasScaler>(); var enabled = scaler != null && scaler.enabled;
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active; var aspect = camera.aspect;
            var rt = new RenderTexture(width, height, 24); var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var decoded = new Texture2D(2, 2);
            try
            {
                // An overlay canvas is not included in Camera.Render unless explicitly attached.
                // Use the actual saved canvas and camera; never create a replacement UI or camera.
                camera.targetTexture = rt; camera.aspect = (float)width / height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
                canvas.planeDistance = 5f; canvas.sortingOrder = short.MaxValue;
                if (scaler != null) scaler.enabled = false; canvas.scaleFactor = width / 1920f;
                foreach (var t in canvas.GetComponentsInChildren<Text>(true)) t.SetAllDirty();
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
                var png = pixels.EncodeToPNG(); var name = "composite-" + (++recordSequence).ToString("D5") + "-" + width + "x" + height + ".png";
                var path = Path.Combine(directory, name); WriteNewBytes(path, png);
                var written = File.ReadAllBytes(path); Assert.That(ImageConversion.LoadImage(decoded, written), Is.True);
                Assert.That(decoded.width, Is.EqualTo(width)); Assert.That(decoded.height, Is.EqualTo(height));
                var colors = decoded.GetPixels32();
                Assert.That(colors.Count(p => p.r > 235 && p.g < 20 && p.b > 180), Is.GreaterThan(20), "First test marker proves actual canvas compositing.");
                Assert.That(colors.Count(p => p.r < 25 && p.g > 230 && p.b > 65 && p.b < 100), Is.GreaterThan(20), "Second marker proves actual canvas compositing.");
                Assert.That(colors.Where((p, i) => i % 73 == 0).Select(p => p.r + ":" + p.g + ":" + p.b).Distinct().Count(), Is.GreaterThan(20), "Reject blank or uniform capture.");
                var entry = Evidence("Composite " + label + "; saved camera plus explicitly attached saved canvas; two disclosed test corner markers; not native Game View");
                entry.screenshot = path; entry.sha256 = Hash(written); entry.captureWidth = width; entry.captureHeight = height;
                WriteNew(Path.Combine(directory, "capture-" + recordSequence.ToString("D5") + ".json"), JsonUtility.ToJson(entry, true));
            }
            finally
            {
                camera.targetTexture = oldTarget; camera.aspect = aspect; RenderTexture.active = oldActive;
                canvas.renderMode = mode; canvas.worldCamera = oldCamera; canvas.planeDistance = plane; canvas.sortingOrder = order;
                canvas.scaleFactor = scale; if (scaler != null) scaler.enabled = enabled;
                foreach (var t in canvas.GetComponentsInChildren<Text>(true)) t.SetAllDirty(); Canvas.ForceUpdateCanvases();
                rt.Release(); Object.Destroy(rt); Object.Destroy(pixels); Object.Destroy(decoded);
            }
            Assert.That(State(), Is.EqualTo(state));
        }
        private Entry Evidence(string label) => new Entry
        {
            utc = DateTime.UtcNow.ToString("o"), label = label, scope = Scope, screenWidth = Screen.width, screenHeight = Screen.height,
            frame = Time.frameCount, phase = bootstrap.Flow.Snapshot.Phase.ToString(), snapshot = Snapshot(), draft = Draft(),
            selectedObject = EventSystem.current?.currentSelectedGameObject?.name,
            lineKey = view.CurrentDialogueLineKey, speaker = view.CurrentDialogueLine?.speaker, line = view.CurrentDialogueLine?.text,
            commandCount = commands.Count, commandTypes = commands.Select(c => c.Type.ToString()).ToArray(),
            eventNames = events.Keys.OrderBy(s => s).ToArray(), eventCounts = events.OrderBy(p => p.Key).Select(p => p.Value).ToArray(),
            storeSaves = store.Saves, storeDeletes = store.Deletes, storeLoads = store.Loads, storeQuarantines = store.Quarantines,
            markersDisclosed = true
        };
        private void Record(string label)
        {
            if (directory == null || store == null) return;
            WriteNew(Path.Combine(directory, "state-" + (++recordSequence).ToString("D5") + ".json"), JsonUtility.ToJson(Evidence(label), true));
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ExceptionDispatchInfo failure = null; AsyncOperation unload = null;
            try
            {
                foreach (var remove in unsubscribe) remove(); unsubscribe.Clear();
                if (bootstrap != null && store != null) { AssertIsolated(); Record("teardown; test body completed=" + completed); }
                if (directory != null) WriteNew(Path.Combine(directory, "finished.json"), JsonUtility.ToJson(new Finish
                { utc = DateTime.UtcNow.ToString("o"), testBodyCompleted = completed, runnerStatus = TestContext.CurrentContext.Result.Outcome.Status.ToString() }, true));
                if (receipt != null) AssertFiles();
                if (persistentBefore != null) CollectionAssert.AreEqual(persistentBefore, FingerprintPersistent(), "Shared persistentDataPath files changed; fingerprints only, never repair or delete.");
                foreach (var pair in assets) Assert.That(EditorJsonUtility.ToJson(pair.Key), Is.EqualTo(pair.Value));
            }
            catch (Exception ex) { failure = ExceptionDispatchInfo.Capture(ex); }
            finally
            {
                Application.runInBackground = backgroundBefore;
                if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
                if (scene.IsValid() && scene.isLoaded) unload = SceneManager.UnloadSceneAsync(scene);
            }
            var deadline = Time.realtimeSinceStartup + 10;
            while (unload != null && !unload.isDone && Time.realtimeSinceStartup < deadline) yield return null;
            failure?.Throw(); Assert.That(scene.IsValid() && scene.isLoaded, Is.False);
        }
        private static string Absolute(string path) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
        private static string Hash(byte[] bytes) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        private static string[] FingerprintPersistent() => !Directory.Exists(Application.persistentDataPath) ? Array.Empty<string>() :
            Directory.GetFiles(Application.persistentDataPath, "*", SearchOption.AllDirectories)
                .Select(p => Path.GetRelativePath(Application.persistentDataPath, p) + "=" + Hash(File.ReadAllBytes(p)))
                .OrderBy(p => p, StringComparer.Ordinal).ToArray();
        private static void WriteNew(string path, string text) => WriteNewBytes(path, new UTF8Encoding(false).GetBytes(text));
        private static void WriteNewBytes(string path, byte[] bytes)
        {
            // Publish only complete files. The unique temporary sibling and final destination are both exclusive.
            Assert.That(File.Exists(path), Is.False); var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(); }
            File.Move(temporary, path);
        }
        private sealed class MemoryStore : IDay1SaveStore
        {
            public int Saves, Deletes, Loads, Quarantines;
            public Day1Snapshot Saved;
            public bool HasSave => Saved != null;
            public void Save(Day1Snapshot snapshot) { LogAssert.Expect(LogType.Log, "Day1Bootstrap saved at phase " + snapshot.Phase); Saves++; Saved = snapshot.Clone(); }
            public void Delete() { Deletes++; Saved = null; }
            public bool TryLoad(out Day1Snapshot snapshot, out string error) { Loads++; snapshot = Saved?.Clone(); error = "Memory only"; return snapshot != null; }
            public BadSaveDisposition QuarantineRejectedSave(out string path, out string error) { Quarantines++; path = error = null; return BadSaveDisposition.NothingToQuarantine; }
        }
        [Serializable] private sealed class Receipt
        {
            public int formatVersion;
            public string scope, formalAssetPath, copyAssetPath, formalAbsolutePath, copyAbsolutePath, formalSha256, copySha256;
            public string formalMetaSha256, copyMetaSha256, bootstrapGameObjectFileId;
            public bool bootstrapInactive;
        }
        [Serializable] private sealed class RunScope
        {
            public string utc, test, scope, unityVersion, environment, graphics, graphicsApi, receipt, command, limitations;
            public bool batchMode;
        }
        [Serializable] private sealed class Entry
        {
            public string utc, label, scope, phase, snapshot, draft, selectedObject, lineKey, speaker, line;
            public string operation, targetName, text, screenshot, sha256;
            public int sequence, pid, screenWidth, screenHeight, frame, commandCount, storeSaves, storeDeletes, storeLoads, storeQuarantines, captureWidth, captureHeight;
            public float targetX, targetY, markerAX, markerAY, markerBX, markerBY;
            public bool markersDisclosed;
            public string[] commandTypes, eventNames;
            public int[] eventCounts;
        }
        [Serializable] private sealed class NativeResponse
        {
            public int sequence, pid, width, height;
            public string operation, error, screenshot, sha256, requestSha256;
            public bool ok;
        }
        [Serializable] private sealed class Finish { public string utc, runnerStatus; public bool testBodyCompleted; }
    }
}
#endif

