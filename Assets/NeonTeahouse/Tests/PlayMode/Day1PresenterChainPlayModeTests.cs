// Spec 3.8 ruling 3, read against the shipped scene rather than against fakes.
//
// EditMode (Day1PresenterChainTests) pins the nesting rules with three named stand-ins. What only a
// real boot can show is the part the stand-ins cannot lie about: the bake's CanvasGroup actually
// going to alpha 0 when the model takes the screen over, the model's own GameObject actually
// becoming active, and the tier surviving a scene reload because it was read off disk.
//
// The third case is also the procedure the later stages need: spec 3.8 ruling 5 asks for "the same
// cue tag under both backends, one shot each", and Stage 12 has no settings widget for the tier -
// the panel is a byte-for-byte parity surface with the web. So the comparison is driven through
// Flow.Dispatch(UpdateSettings(...)) plus Day1Bootstrap.ApplyPresenterMode(), which is exactly what
// that public method exists for, and this case is its proof of life.
//
// Cases 4 and 5 are the two lines the plan does not cover and this batch did write: the chain reset
// behind the menu's new-game button, and the expression cue the newcomer has to be handed when it
// takes the screen. Without them both are production code no test runs.
//
// Capture follows the shared convention: Day1CaptureFidelity.Pin before the read, 1920x1080 through
// an explicit camera render, and the pin disposed afterwards so later assertions still observe the
// canvas the player would see.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Live2D.Cubism.Framework.Expression;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NeonTeahouse.Tests
{
    public sealed class Day1PresenterChainPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        /// <summary>
        /// Name given to the layer object FengFrameCharacterPresenter.TryBuild spawns under the host
        /// canvas. Its CanvasGroup is what Show/Hide fade, so it is the only honest reading of "is
        /// the bake on screen" from outside that component - the presenter's own GameObject is a
        /// separate host object and is never deactivated.
        /// </summary>
        private const string FrameLayerName = "FrameCharacterLayer";

        private static readonly string ShotDir = Day1EvidencePaths.Dir(
            "shots",
            "C:/Users/Administrator/My project (2)/tmp/stage12-multi-day-base-20260925/shots");

        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Canvas rootCanvas;
        private GameObject fengModel;

        private readonly List<LogType> unexpectedLogs = new List<LogType>();

        [SetUp]
        public void SetUp()
        {
            unexpectedLogs.Clear();
            Application.logMessageReceived += OnLogMessageReceived;
            DeleteBothSlots();
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
            DeleteBothSlots();
        }

        /// <summary>
        /// The other half of the claim this batch makes about Day 1: with no cues file and no edited
        /// save, the chain that boots is the one the Stage 10 screenshots were taken under, and it is
        /// the bake that owns the character screen.
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator ADefaultBoot_HandsTheScreenToTheBakeAndKeepsTheStageTenLadder()
        {
            yield return LoadSceneAndWait();

            Assert.That(
                bootstrap.AppliedPresenterMode,
                Is.EqualTo(PresenterMode.FramePrimary),
                "precondition: this suite runs against an empty slot, so nothing has asked for "
                + "another tier.");
            Assert.That(
                bootstrap.Chain,
                Is.Not.Null);
            Assert.That(
                bootstrap.Chain.Primary,
                Is.SameAs(bootstrap.FramePresenter),
                "the bake has to be on top. A null here means the sequence-frame library is not "
                + "readable on this machine (it is resolved from the project root, so the worktree "
                + "needs its link) and this comparison cannot be made at all.");
            Assert.That(
                bootstrap.Chain.BuildReport,
                Does.Contain("mode FramePrimary"),
                "the report is the sentence a log reader gets; it has to name the mode as well as "
                + "the chain.");

            Assert.That(
                FrameLayerGroup().alpha,
                Is.EqualTo(1f).Within(0.001f),
                "the bake is what the player sees on a default boot");
            Assert.That(
                fengModel.activeInHierarchy,
                Is.False,
                "and the real-time model stays switched off underneath it, as the Stage 10 ladder "
                + "case reads it.");

            CloseDoorForShot();
            yield return Capture("01-presenter-chain-default-frame-primary");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The player-side path to the other backend: there is no control, so the tier is edited into
        /// the save and the scene is booted again. Same two steps the settings suite uses to prove a
        /// restored value survives, with the chain readout added.
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator ASaveThatAsksForTheModel_BootsWithTheModelOnTop()
        {
            yield return LoadSceneAndWait();

            var stored = File.ReadAllText(SlotPath());
            Assert.That(
                stored,
                Does.Contain("\"presenterMode\":0"),
                "precondition: this build writes the tier into the settings block, and the default "
                + "is FramePrimary (0). Task 9's serialization is what this edit leans on.");

            File.WriteAllText(
                SlotPath(),
                stored.Replace("\"presenterMode\":0", "\"presenterMode\":1"));

            yield return LoadSceneAndWait();

            Assert.That(
                bootstrap.AppliedPresenterMode,
                Is.EqualTo(PresenterMode.CubismPrimary));
            Assert.That(
                bootstrap.Chain.Primary,
                Is.SameAs(bootstrap.CubismPresenter));
            Assert.That(
                fengModel.activeInHierarchy,
                Is.True,
                "the model owns the screen once the save asks for it");
            Assert.That(
                FrameLayerGroup().alpha,
                Is.EqualTo(0f).Within(0.001f),
                "and the bake is faded out rather than deleted: it stays built, because "
                + "Hide() fades a CanvasGroup on purpose (deactivating the object would drop the "
                + "decoded-frame cache and make every switch back a cold start).");
            Assert.That(
                bootstrap.FramePresenter.IsReady,
                Is.True,
                "the tier below is still standing by, which is the difference between a fallback "
                + "and a removed backend.");

            CloseDoorForShot();
            yield return Capture("02-presenter-chain-from-save-cubism-primary");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The forensic path, and the only live proof that the tier is a switch rather than a boot
        /// accident: ask for the model, take the shot, ask for the bake, take the shot. Underneath it
        /// runs the same two calls Stage 13 will make when it compares one cue tag on both backends.
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator SwitchingAtRuntime_MovesTheScreenBetweenModelAndBake()
        {
            yield return LoadSceneAndWait();

            Assert.That(
                FrameLayerGroup().alpha,
                Is.EqualTo(1f).Within(0.001f),
                "precondition: a default boot leaves the bake on screen.");
            Assert.That(
                bootstrap.CubismPresenter.IsReady,
                Is.True,
                "precondition: the model backend is wired, so the second half of the comparison has "
                + "something to show.");

            DispatchPresenterMode(PresenterMode.CubismPrimary);
            yield return null;

            Assert.That(
                bootstrap.AppliedPresenterMode,
                Is.EqualTo(PresenterMode.CubismPrimary),
                "the readout follows the command rather than the scene, which is what makes the "
                + "shot attributable to a tier instead of to a lucky default.");
            Assert.That(fengModel.activeInHierarchy, Is.True);
            Assert.That(FrameLayerGroup().alpha, Is.EqualTo(0f).Within(0.001f));
            CloseDoorForShot();
            yield return Capture("03-presenter-chain-runtime-cubism-primary");

            DispatchPresenterMode(PresenterMode.FramePrimary);
            yield return null;

            Assert.That(fengModel.activeInHierarchy, Is.False);
            Assert.That(
                FrameLayerGroup().alpha,
                Is.EqualTo(1f).Within(0.001f),
                "the way back has to be just as clean: the bake was only faded, never torn down, so "
                + "the second switch must not need a rebuild.");
            Assert.That(
                bootstrap.Chain.Primary,
                Is.SameAs(bootstrap.FramePresenter));
            CloseDoorForShot();
            yield return Capture("04-presenter-chain-runtime-back-to-frame-primary");

            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The menu's new-game button builds a fresh flow, and a fresh flow carries the default
        /// block. The chain has to follow it the same way the switches and the gain do, or a
        /// session that booted from a save edited to CubismPrimary ends the new game with the model
        /// on screen behind a FramePrimary settings block. This is the only case that reaches the
        /// ApplyPresenterMode call inside Day1Bootstrap.OnNewGameRequested, and it presses the
        /// menu's own button rather than calling into the bootstrap, so the event path is covered.
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator ANewGameFromAModelSave_ReturnsTheChainToTheDefaultTier()
        {
            yield return LoadSceneAndWait();

            var stored = File.ReadAllText(SlotPath());
            File.WriteAllText(
                SlotPath(),
                stored.Replace("\"presenterMode\":0", "\"presenterMode\":1"));
            yield return LoadSceneAndWait();

            Assert.That(
                bootstrap.AppliedPresenterMode,
                Is.EqualTo(PresenterMode.CubismPrimary),
                "precondition: the booted save asked for the model, so there is a tier here to "
                + "give up.");
            Assert.That(fengModel.activeInHierarchy, Is.True);

            view.ShowMenu(false);
            view.NewGameButton.onClick.Invoke();
            yield return null;

            Assert.That(
                bootstrap.Flow.Snapshot.Settings.PresenterMode,
                Is.EqualTo(PresenterMode.FramePrimary),
                "the fresh block is the default one; task 9 owns that rule.");
            Assert.That(
                bootstrap.AppliedPresenterMode,
                Is.EqualTo(PresenterMode.FramePrimary),
                "the chain has to be told about the block the new game just wrote, the same way "
                + "the switches and the ambience gain are.");
            Assert.That(
                bootstrap.Chain.Primary,
                Is.SameAs(bootstrap.FramePresenter));
            Assert.That(fengModel.activeInHierarchy, Is.False);
            Assert.That(
                FrameLayerGroup().alpha,
                Is.EqualTo(1f).Within(0.001f),
                "the bake takes the screen back, so a new game never opens on a backend the stored "
                + "block no longer names.");

            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// A tier that has just taken the screen has to be wearing the face the day is on. The
        /// bootstrap caches the last cue it asked for so a repeated phase does not restart the
        /// frame route's baked ramp, and that cache belongs to the outgoing tier: after a switch
        /// the newcomer is handed the same cue again by request, which the guard would otherwise
        /// swallow. The frame route offers no readback (SetExpression ramps an accent and releases
        /// it), so the honest reading is the model's own serialized index, and only the model
        /// direction is asserted here.
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator SwitchingToTheModel_HandsItTheCueThePhaseIsOn()
        {
            yield return LoadSceneAndWait();
            view.NewGameButton.onClick.Invoke();
            yield return null;

            yield return ReachConversation();

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Conversation),
                "precondition: Conversation is the phase whose cue is Concerned "
                + "(Day1ExpressionCue), and Neutral would prove nothing because the model's own "
                + "resting index is already -1.");

            var cubism = bootstrap.CubismPresenter;
            var concernedIndex = ReadWiredExpressionIndex(cubism, "concernedExpressionIndex");
            Assert.That(
                concernedIndex,
                Is.GreaterThanOrEqualTo(0),
                "precondition: the scene wires a real expression index for Concerned; a -1 here "
                + "would make the assertion below vacuous.");

            Assert.That(cubism.IsReady, Is.True, "precondition: the model backend is usable.");
            Assert.That(
                ReadExpressionIndex(cubism),
                Is.Not.EqualTo(concernedIndex),
                "precondition: while the bake owns the screen the model has not been handed the "
                + "phase's cue, so this is the state the switch has to change.");

            DispatchPresenterMode(PresenterMode.CubismPrimary);
            yield return null;

            Assert.That(fengModel.activeInHierarchy, Is.True);
            Assert.That(
                ReadExpressionIndex(cubism),
                Is.EqualTo(concernedIndex),
                "the tier that just took the screen has to be told the cue the day is on; leaving "
                + "it on its resting face is the visible half of the switch, and shots 02 and 03 "
                + "are read against it.");

            AssertNoUnexpectedErrors();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// Hide the main menu door before a shot. The door is drawn over the whole day, so the first
        /// four rounds of this suite captured ten distinct colours in all - scrim, panel and button
        /// blocks - with three of the four shots byte-identical, because the door looked the same
        /// under every tier.
        /// CloseMenu() is the same view call the bootstrap makes after both the continue and the
        /// new-game path, so the frame that follows is the day as the player sees it. It is a
        /// view state, not a session change: the tier under test, the flow and the save all stay as
        /// the assertions left them.
        /// </summary>
        private void CloseDoorForShot()
        {
            if (view.MenuVisible)
            {
                view.CloseMenu();
            }
        }

        /// <summary>
        /// The settings command the panel would have sent, dispatched straight at the flow, plus the
        /// public channel entry that pulls the chain after it. Two calls because the view is the only
        /// thing that used to make them together, and the view has no widget for the tier.
        /// </summary>
        private void DispatchPresenterMode(PresenterMode mode)
        {
            var settings = bootstrap.Flow.Snapshot.Settings;
            var result = bootstrap.Flow.Dispatch(Day1Command.UpdateSettings(
                settings.AutoSave, settings.Tips, settings.VolumeForAudio, mode));
            Assert.That(
                result.Accepted,
                Is.True,
                "the settings command was refused: " + result.Message);
            bootstrap.ApplyPresenterMode();
        }

        /// <summary>
        /// The click sequence Day1VerticalSliceTests uses to get from a fresh day to
        /// Conversation, so the cue being asserted is the one the phase table hands out there.
        /// </summary>
        private IEnumerator ReachConversation()
        {
            for (var index = 0; index < 9; index++)
            {
                view.AdvanceButton.onClick.Invoke();
                yield return null;
            }

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "precondition: the opening lines end at Ready, which is where the Observe control "
                + "sits.");

            view.ObserveButton.onClick.Invoke();
            yield return null;
            view.AdvanceButton.onClick.Invoke();
            yield return null;
            view.ConversationButton.onClick.Invoke();
            yield return null;
        }

        private IEnumerator LoadSceneAndWait()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            bootstrap = UnityEngine.Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);

            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null, "Day1View is not under a Canvas");

            var cubism = bootstrap.CubismPresenter;
            Assert.That(cubism, Is.Not.Null);
            fengModel = ReadPrivateField<GameObject>(cubism, "modelRoot");
            Assert.That(fengModel, Is.Not.Null, "the model slot was never wired");
        }

        /// <summary>
        /// The bake's visibility group, found by the name TryBuild gives the layer object. Read off
        /// the live object rather than through the presenter, because the presenter's own GameObject
        /// is a separate host that Hide() deliberately never deactivates.
        /// </summary>
        private static CanvasGroup FrameLayerGroup()
        {
            var layer = GameObject.Find(FrameLayerName);
            Assert.That(
                layer,
                Is.Not.Null,
                "no " + FrameLayerName + " in the scene: the bake tier was never built, so this "
                + "suite has nothing to compare. Check the sequence-frame library link.");
            var group = layer.GetComponent<CanvasGroup>();
            Assert.That(group, Is.Not.Null);
            return group;
        }

        /// <summary>
        /// The expression the model is actually wearing. The PlayMode assembly references the
        /// Cubism framework, so the controller's own field is readable without SerializedObject;
        /// the field is -1 when no accent is selected.
        /// </summary>
        private static int ReadExpressionIndex(CubismCharacterPresenter presenter)
        {
            var controller = ReadPrivateField<CubismExpressionController>(
                presenter, "expressionController");
            Assert.That(
                controller,
                Is.Not.Null,
                "precondition: the scene wires an expression controller on the presenter.");
            return controller.CurrentExpressionIndex;
        }

        /// <summary>
        /// The index the builder serialized for one expression name on this presenter. Read by
        /// reflection because the fields are private and the PlayMode assembly cannot reach
        /// UnityEditor's SerializedObject. The presenter is handed in rather than found by a
        /// scene-wide search: under FramePrimary the model subtree is deactivated, and
        /// FindAnyObjectByType does not report inactive objects at all (Day1Bootstrap exposes the
        /// reference for exactly this reason).
        /// </summary>
        private static int ReadWiredExpressionIndex(
            CubismCharacterPresenter presenter,
            string fieldName)
        {
            Assert.That(
                presenter,
                Is.Not.Null,
                "precondition: the caller has to hand the presenter it already holds.");
            var field = typeof(CubismCharacterPresenter).GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(
                field,
                Is.Not.Null,
                "CubismCharacterPresenter no longer has a serialized field named " + fieldName +
                ": the scene's expression wiring has to be re-read, not assumed.");
            return (int)field.GetValue(presenter);
        }

        private static T ReadPrivateField<T>(object target, string fieldName)
            where T : class
        {
            var field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null,
                target.GetType().Name + " has no field named " + fieldName);
            return field.GetValue(target) as T;
        }

        /// <summary>
        /// The slot this build reads, resolved the same way Day1Bootstrap resolves it (task 11): the
        /// campaign file wins once it exists. During Day 1 it never does, so the assertion below
        /// states that out loud instead of trusting the name.
        /// </summary>
        private static string SlotPath()
        {
            var legacy = Path.Combine(
                Application.persistentDataPath, Day1SaveSlots.LegacyFileName);
            var campaign = Path.Combine(
                Application.persistentDataPath, Day1SaveSlots.CampaignFileName);
            var resolved = Day1SaveSlots.Resolve(legacy, campaign);
            Assert.That(
                resolved.ReadPath,
                Is.EqualTo(legacy),
                "precondition: no campaign file may exist while Day 1 is what this suite boots, or "
                + "this test would edit one file and read another.");
            return resolved.ReadPath;
        }

        private static void DeleteBothSlots()
        {
            foreach (var name in new[]
            {
                Day1SaveSlots.LegacyFileName,
                Day1SaveSlots.CampaignFileName,
            })
            {
                var path = Path.Combine(Application.persistentDataPath, name);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                var badCopy = path + ".bad";
                if (File.Exists(badCopy))
                {
                    File.Delete(badCopy);
                }
            }
        }

        private void OnLogMessageReceived(
            string condition,
            string stackTrace,
            LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
            {
                unexpectedLogs.Add(type);
            }
        }

        private void AssertNoUnexpectedErrors()
        {
            Assert.That(
                unexpectedLogs,
                Is.Empty,
                "unexpected Unity error or exception was logged during the test.");
        }

        /// <summary>
        /// Same seam as Day1SettingsPlayModeTests.Capture: ScreenCapture is unavailable under
        /// batchmode -runTests, so the Game View is replaced by an explicit camera render into a
        /// RenderTexture, and the 1:1 scale treatment is shared through Day1CaptureFidelity.
        /// </summary>
        private IEnumerator Capture(string name)
        {
            yield return null;

            var cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "MainCamera missing");
            Assert.That(rootCanvas, Is.Not.Null, "Canvas missing");
            var canvas = rootCanvas;

            var prevMode = canvas.renderMode;
            var prevCamera = canvas.worldCamera;
            var prevPlane = canvas.planeDistance;
            var prevOrder = canvas.sortingOrder;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = short.MaxValue;

            var pin = Day1CaptureFidelity.Pin(canvas);

            var texture = new RenderTexture(1920, 1080, 24);
            var prevActive = RenderTexture.active;
            cam.targetTexture = texture;
            cam.Render();
            RenderTexture.active = texture;
            var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            pixels.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prevActive;

            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCamera;
            canvas.planeDistance = prevPlane;
            canvas.sortingOrder = prevOrder;
            pin.Dispose();

            var png = pixels.EncodeToPNG();
            UnityEngine.Object.Destroy(texture);
            UnityEngine.Object.Destroy(pixels);

            Directory.CreateDirectory(ShotDir);
            var path = Path.Combine(ShotDir, name + ".png");
            File.WriteAllBytes(path, png);
            Assert.That(File.Exists(path), Is.True, "Screenshot not written: " + path);
            Debug.Log("Day1PresenterChainPlayModeTests captured " + path);
        }
    }
}
