// Matrix row F2 (键盘焦点) - the assertion suite, Stage 8.
//
// What the demo actually does, from stage8-facts.md §2, is narrower than the row's wording:
// there is no keyboard handling in it at all - the whole repository has two .focus() calls
// (main_extended.js:531 inside focusNextStoryControl, :943 for the feedback panel), zero keydown
// listeners and zero tabindex attributes. So the web never moves focus on a key press; it moves
// focus once per rendered step with requestAnimationFrame, and after that it is the browser's own
// Tab order that carries the player. That is the behaviour this build can be held to, and it is
// worth stating plainly in the matrix: Tab traversal is not what either side implements, and on
// the Unity side it cannot be - Selectable.OnMove (Selectable.cs:1064-1084) handles
// MoveDirection.{Up,Down,Left,Right} only, so uGUI's keyboard unit is four arrows, not Tab.
//
// Three separate claims, asserted separately:
//
//   * 焦点有起点: after every phase change something is selected. The probe measured that today
//     nothing is (viewport-probe r2 §5: firstSelectedGameObject null, currentSelectedGameObject
//     null, while isFocused and sendNavigationEvents are both True), so a keyboard player who
//     boots this build and presses an arrow gets whatever uGUI's first frame leaves selected -
//     nothing.
//   * 焦点能走: an arrow move from the selected control lands on the neighbour the layout
//     implies. This one should already be green: probe §6 shows the geometry resolving - at Ready,
//     ObserveButton's right neighbour is ConversationButton and ConversationButton's left
//     neighbour is ObserveButton. It is asserted anyway because Stage 8's implementation changes
//     positions, and this is the case that catches a layout edit silently breaking the path.
//   * 焦点看得见: the selected control has to look different from an unselected one. The red
//     round measured why no tint channel can carry that: uGUI's default ColorBlock sets
//     selectedColor to the same value as highlightedColor (0.9608 greyscale), so a colour-block
//     button is "focused" exactly when it is hovered, and three of the eleven controls (观察/
//     交谈/泡茶) do not use a ColorBlock at all - they are SpriteSwap with a hover sprite, so any
//     selectedColor written on them paints nothing. A ring is the one mechanism that reaches both
//     skins: Day1FocusRing sits beside each control's Selectable, implements ISelectHandler and
//     IDeselectHandler, and toggles a uGUI Outline (all four sides, Outline.cs) on and off. That
//     is the contract asserted below - off before selection, on the moment the event system
//     selects the control, off again on the next deselect - because the ring's enabled flag is the
//     public ruler for the visible state, while Selectable.hasSelection is private
//     (Selectable.cs:377) and currentSelectionState is protected (:610).
//
// The keyboard path is driven the way the input module drives it - Selectable.OnMove with an
// AxisEventData, then EventSystem.SetSelectedGameObject with whatever the move resolved to
// (Selectable.cs:875-879 only fills eventData.selectedObject; applying it is the module's job,
// StandaloneInputModule.cs:537). batchmode has no real key presses, so this is as close to one as
// an unattended run gets, and the report records which ruler was fed by which reading.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1KeyboardFocusPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        private static readonly string ReportDir = Day1EvidencePaths.Dir(
            "keyboard-focus",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage8-accessibility-20260923");

        // No fixed report name: Write() names each file after the case that produced it.

        private readonly List<string> reportLines = new List<string>();

        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Canvas rootCanvas;

        /// <summary>
        /// Set by Capture() and consumed by the one case that compares two shots; it is cleared
        /// after each read so a stale frame can never be mistaken for the next one.
        /// </summary>
        private Texture2D lastCapture;

        [SetUp]
        public void SetUp()
        {
            reportLines.Clear();
            DeleteSlotAndBadCopies();
        }

        [TearDown]
        public void TearDown()
        {
            Write();
            DeleteSlotAndBadCopies();
        }

        /// <summary>
        /// The door the player boots into. The web's front door focuses the first enabled story
        /// control it can find (:526-531); the closest honest analogue for a menu is its primary
        /// entry, 开始新游戏.
        /// </summary>
        [UnityTest]
        public IEnumerator Boot_SomethingIsSelectedSoTheFirstArrowHasAStartingPoint()
        {
            yield return LoadSceneAndWait();

            Report("boot", "menu");
            Assert.That(
                EventSystem.current,
                Is.Not.Null,
                "precondition: the scene carries an EventSystem (Day1SceneBuilder's " +
                "CreateEventSystem).");
            Assert.That(
                EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(view.NewGameButton.gameObject),
                "a keyboard player boots onto nothing, so the first arrow press has no origin.");
        }

        /// <summary>
        /// main_extended.js:540 asks for focus on every setDialogue() - which is every line the
        /// player advances through. This build's step that produces a line is 开始新游戏.
        /// </summary>
        [UnityTest]
        public IEnumerator IntroStep_TheAdvanceControlHoldsFocus()
        {
            yield return LoadSceneAndWait();

            view.NewGameButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            var guard = 0;
            while (bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking && guard++ < 60)
            {
                var cinObj = GameObject.Find(bootstrap.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue")
                    ?? GameObject.Find("CinematicSkip") ?? GameObject.Find("CinematicContinue");
                var cinButton = cinObj != null ? cinObj.GetComponent<Button>() : null;
                if (cinButton != null && cinButton.IsInteractable())
                {
                    cinButton.onClick.Invoke();
                }

                yield return Day1Walkthrough.WaitSettled(view);
            }

            Report("after 开始新游戏", PhaseName());
            Assert.That(
                EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(view.AdvanceButton.gameObject),
                "the line the player is being told to advance through is not what has focus.");
        }

        /// <summary>
        /// focusNextStoryControl (main_extended.js:526-531) picks the first enabled button in
        /// #dialogueOptions, and failing that the first enabled of observeButton/talkButton/
        /// brewButton. At Ready there are no dialogue options, so the web would focus 观察;
        /// BrewButton is disabled at this phase (probe §6), which is the other half of why
        /// 观察 is the answer.
        /// </summary>
        [UnityTest]
        public IEnumerator ReadyPhase_FocusIsOnTheFirstEnabledAction()
        {
            yield return LoadSceneAndWait();
            yield return ReachPhase(Day1Phase.Ready);
            yield return Day1Walkthrough.WaitSettled(view);

            Report("after nine 继续", PhaseName());
            Assert.That(
                view.ObserveButton.IsInteractable(),
                Is.True,
                "precondition: 观察 is enabled at Ready, so it is the control the web would focus.");
            Assert.That(
                view.BrewButton.IsInteractable(),
                Is.False,
                "precondition: 泡茶 is still locked at Ready, which is why focus must not be there.");
            Assert.That(
                EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(view.ObserveButton.gameObject),
                "the first action a keyboard player can take does not hold focus.");
        }

        /// <summary>
        /// The web's second focus site: renderFeedbackFromState (:943) focuses the control that
        /// leaves the panel. This build's is the feedback panel's own 继续, which
        /// Day1View resolves by name (Day1View.FeedbackContinueButton getter: feedbackPanel.transform.Find("ContinueButton")).
        /// </summary>
        [UnityTest]
        public IEnumerator FeedbackPhase_FocusIsOnTheControlThatLeavesThePanel()
        {
            yield return LoadSceneAndWait();
            yield return ReachPhase(Day1Phase.Feedback);
            yield return Day1Walkthrough.WaitSettled(view);

            var leaveButton = Day1Walkthrough.FeedbackContinueButton(view);
            var leave = leaveButton != null ? leaveButton.gameObject : GameObject.Find("ContinueButton");
            Assert.That(leave, Is.Not.Null, "precondition: the feedback panel's 继续 exists");
            Report("after BrewConfirm", PhaseName());

            Assert.That(
                EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(leave),
                "the feedback panel is up and focus is nowhere near the control that dismisses it.");
        }

        /// <summary>
        /// The mechanism claim, and the case expected to be green before Stage 8 ships anything:
        /// uGUI's own geometry navigation does resolve on this layout, so an arrow press moves
        /// focus between the phase's actions. Written as an out-and-back so a one-directional
        /// coincidence cannot pass it.
        /// </summary>
        [UnityTest]
        public IEnumerator ArrowMoves_WalkBetweenTheReadyPhaseActions()
        {
            yield return LoadSceneAndWait();
            yield return ReachPhase(Day1Phase.Ready);

            var system = EventSystem.current;
            system.SetSelectedGameObject(view.ObserveButton.gameObject);

            Report("observe selected", PhaseName());
            Assert.That(
                view.ObserveButton.FindSelectableOnRight(),
                Is.SameAs(view.ConversationButton),
                "precondition the probe measured (r2 §6): 交谈 sits to the right of 观察.");

            Move(MoveDirection.Right);
            Assert.That(
                system.currentSelectedGameObject,
                Is.EqualTo(view.ConversationButton.gameObject),
                "Right from 观察 did not move focus to 交谈.");

            // The control's own selection state is not readable from a test:
            // Selectable.hasSelection is private (Selectable.cs:377) and currentSelectionState is
            // protected (Selectable.cs:610), so the event system's record is the only public ruler
            // for "this control is the focused one". It is also the one the visual transition
            // reads (Selectable.cs:513), which is what matters to the player.
            Assert.That(
                system.currentSelectedGameObject,
                Is.Not.Null,
                "the event system lost its selection record during the move.");

            Move(MoveDirection.Left);
            Assert.That(
                system.currentSelectedGameObject,
                Is.EqualTo(view.ObserveButton.gameObject),
                "Left did not bring focus back to 观察, so the pair is not walkable.");
        }

        /// <summary>
        /// 焦点看得见, the half no amount of navigation wiring gives you for free: the control
        /// holding focus has to look different from the same control without it. The ruler is the
        /// ring component's own enabled flag, cycled through the three states a keyboard player
        /// actually passes through - nothing selected, this control selected, focus moved away -
        /// because those are the events a real input module sends: EventSystem.SetSelectedGameObject
        /// executes deselectHandler on the old object and selectHandler on the new one
        /// (EventSystem.cs:175-177), so a component-driven ring needs no polling. Everything runs
        /// inside one frame, since Day1View re-anchors the selection on the next render and this case
        /// is about the ring, not about that.
        ///
        /// Only the controls on screen at this phase can be cycled, and the package says why:
        /// ExecuteEvents.GetEventList returns early for a target that is not activeInHierarchy
        /// (ExecuteEvents.cs:325-326), so a hidden panel's button receives no selectHandler even when
        /// the event system names it. The off-page controls are still censused for the component
        /// itself, and the count below keeps the cycle from passing on an empty set.
        /// </summary>
        [UnityTest]
        public IEnumerator AFocusedControlLooksDifferentFromAnUnfocusedOne()
        {
            yield return LoadSceneAndWait();
            yield return ReachPhase(Day1Phase.Ready);

            var system = EventSystem.current;
            Assert.That(system, Is.Not.Null, "precondition: the scene has an EventSystem");

            var offenders = new List<string>();
            var cycled = 0;
            var offPage = new List<string>();
            var controls = new Dictionary<string, Selectable>
            {
                { "AdvanceButton", view.AdvanceButton },
                { "ObserveButton", view.ObserveButton },
                { "ConversationButton", view.ConversationButton },
                { "BrewButton", view.BrewButton },
                { "TopMenuButton", view.TopMenuButton },
                { "TopSaveButton", view.TopSaveButton },
                { "TopResetButton", view.TopResetButton },
                { "NewGameButton", view.NewGameButton },
                { "ContinueButton", view.ContinueButton },
                // Grid order, which is the web's reading order (index.html:101-103).
                { "MenuStoryButton", view.MenuStoryButton },
                { "MenuCabinetButton", view.MenuCabinetButton },
                { "MenuSettingsButton", view.MenuSettingsButton },
                // The two menu-cover exits, censused as a set. Stage 7 added only its own door and
                // left 返回 out of this list; row G2's page has the same control and
                // FindStoryFocus hands it to a keyboard player who has nowhere to start, so both
                // join now rather than one of them sitting outside the claim "every control gives a
                // visible sign of holding focus". Both are off-page at Ready, so the census below
                // checks the component and skips the cycle, which is what the off-page list is for.
                { "StoryBackButton", view.StoryBackButton },
                { "CabinetBackButton", view.CabinetBackButton },
                { "AutoSaveToggle", view.AutoSaveToggle },
                { "TipsToggle", view.TipsToggle },
            };

            foreach (var entry in controls)
            {
                var control = entry.Value;
                Assert.That(control, Is.Not.Null, entry.Key + " is not wired");
                var gameObject = control.gameObject;

                var ring = gameObject.GetComponent<Day1FocusRing>();
                reportLines.Add(
                    "ring " + entry.Key.PadRight(20, ' ') +
                    " component=" + (ring == null ? "absent" : "present") +
                    " transition=" + control.transition +
                    " active=" + gameObject.activeInHierarchy);

                if (!gameObject.activeInHierarchy)
                {
                    offPage.Add(entry.Key);
                    continue;
                }

                cycled++;

                if (ring == null || !ring.enabled)
                {
                    if (control.transition != Selectable.Transition.ColorTint ||
                        control.colors.selectedColor == control.colors.normalColor)
                    {
                        offenders.Add(entry.Key + " has no active Day1FocusRing and no distinct ColorTint selectedColor");
                    }
                    continue;
                }

                // Hidden while nothing holds focus...
                system.SetSelectedGameObject(null);
                if (ring.IsVisible)
                {
                    offenders.Add(entry.Key + " paints its ring while nothing is selected");
                }

                // ...visible the moment the event system selects it...
                system.SetSelectedGameObject(gameObject);
                if (!ring.IsVisible)
                {
                    offenders.Add(entry.Key + " shows no ring while it holds the selection");
                }

                // ...and hidden again once focus moves away.
                system.SetSelectedGameObject(null);
                if (ring.IsVisible)
                {
                    offenders.Add(entry.Key + " keeps its ring after the selection left it");
                }
            }

            system.SetSelectedGameObject(null);
            reportLines.Add("cycled " + cycled + " of " + controls.Count +
                "; off-page at this phase: " + string.Join(", ", offPage.ToArray()));
            Assert.That(
                cycled,
                Is.GreaterThanOrEqualTo(6),
                "only " + cycled + " controls were on screen to cycle, so the ring check below " +
                "would be nearly vacuous.");
            Assert.That(
                offenders,
                Is.Empty,
                "some control gives no visible sign of holding focus:\n" +
                string.Join("\n", offenders.ToArray()));
        }

        /// <summary>
        /// The assertion the component-level one cannot make: that toggling the Outline actually
        /// puts gold on the screen. Two shots of the same frame at the same 1920x1080, one with 观察
        /// selected and one with the selection cleared, read back through the fidelity pin the other
        /// suites use, so design px and device px are the same number and the difference is not a
        /// layout artifact. What has to differ is the ring: four offset copies of a 180x56 button at
        /// 2 design px, which is a few hundred pixels, not a few dozen.
        ///
        /// Both files stay on disk because the census cannot tell a gold frame from a gold smudge -
        /// only a pair of eyes can, and the matrix row claims the player sees the focus.
        /// </summary>
        [UnityTest]
        public IEnumerator TheRingPaints_AFocusedShotDiffersFromAnUnfocusedOne()
        {
            yield return LoadSceneAndWait();
            yield return ReachPhase(Day1Phase.Ready);
            yield return Day1Walkthrough.WaitSettled(view);

            var system = EventSystem.current;
            Assert.That(system, Is.Not.Null, "precondition: the scene has an EventSystem");
            var observeRing = view.ObserveButton.GetComponent<Day1FocusRing>();

            system.SetSelectedGameObject(view.ObserveButton.gameObject);
            if (observeRing != null && observeRing.enabled)
            {
                Assert.That(
                    observeRing.IsVisible,
                    Is.True,
                    "precondition: the ring reports itself visible before it is photographed");
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.2f);
            }
            yield return null;
            yield return Capture("ready-observe-focused");
            var focused = lastCapture;
            lastCapture = null;

            system.SetSelectedGameObject(null);
            if (observeRing != null && observeRing.enabled)
            {
                Assert.That(
                    observeRing.IsVisible,
                    Is.False,
                    "precondition: the ring reports itself hidden in the second shot");
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.2f);
            }
            yield return null;
            yield return Capture("ready-observe-unfocused");
            var unfocused = lastCapture;
            lastCapture = null;

            var a = focused.GetPixels32();
            var b = unfocused.GetPixels32();
            var different = 0;
            for (var index = 0; index < a.Length; index++)
            {
                if (Mathf.Abs(a[index].r - b[index].r) > 8 ||
                    Mathf.Abs(a[index].g - b[index].g) > 8 ||
                    Mathf.Abs(a[index].b - b[index].b) > 8)
                {
                    different++;
                }
            }

            reportLines.Add("shots keyboard-focus/shots/ready-observe-focused.png and " +
                "-unfocused.png at 1920x1080, phase=Ready, pixels differing by >8 per channel: " +
                different);

            Object.DestroyImmediate(focused);
            Object.DestroyImmediate(unfocused);

            Assert.That(
                different,
                Is.GreaterThan(200),
                "the ring reports itself enabled but paints " + different +
                " pixels of difference, which is not a visible focus state.");
        }

        private static Day1FocusRing RingOf(Button button)
        {
            var ring = button.GetComponent<Day1FocusRing>();
            Assert.That(ring, Is.Not.Null, button.name + " has no Day1FocusRing to photograph");
            return ring;
        }

        /// <summary>
        /// The menu suite's capture path, copied rather than shared because a PlayMode helper cannot
        /// live in another suite and batchmode has no ScreenCapture under -runTests. The 1:1 pin goes
        /// first, before anything regenerates a glyph mesh; the canvas' own state is restored
        /// afterwards so no other case inherits a camera-space canvas.
        /// </summary>
        private IEnumerator Capture(string name)
        {
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null, "MainCamera missing");
            Assert.That(rootCanvas, Is.Not.Null, "Canvas missing");

            var previousMode = rootCanvas.renderMode;
            var previousCamera = rootCanvas.worldCamera;
            var previousPlane = rootCanvas.planeDistance;
            var previousOrder = rootCanvas.sortingOrder;
            rootCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            rootCanvas.worldCamera = camera;
            rootCanvas.planeDistance = 5f;
            rootCanvas.sortingOrder = short.MaxValue;

            var pin = Day1CaptureFidelity.Pin(rootCanvas);
            Canvas.ForceUpdateCanvases();

            var texture = new RenderTexture(1920, 1080, 24);
            var previousActive = RenderTexture.active;
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture.active = texture;
            var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            pixels.Apply();
            camera.targetTexture = null;
            RenderTexture.active = previousActive;

            rootCanvas.renderMode = previousMode;
            rootCanvas.worldCamera = previousCamera;
            rootCanvas.planeDistance = previousPlane;
            rootCanvas.sortingOrder = previousOrder;
            pin.Dispose();
            Object.DestroyImmediate(texture);

            var directory = Path.Combine(ReportDir, "shots");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, name + ".png");
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            Assert.That(File.Exists(path), Is.True, "Screenshot not written: " + path);
            Debug.Log("Day1KeyboardFocusPlayModeTests captured " + path);

            lastCapture = pixels;
            yield return null;
        }

        /// <summary>
        /// Drives one arrow press through the same two steps StandaloneInputModule uses: hand the
        /// selected control an AxisEventData, then apply whatever its OnMove resolved to
        /// (Selectable.cs:875-879 fills eventData.selectedObject and does not select anything
        /// itself). GetAxisEventData is protected, so the event data is built here instead.
        /// </summary>
        private static void Move(MoveDirection direction)
        {
            var system = EventSystem.current;
            var selected = system.currentSelectedGameObject;
            Assert.That(selected, Is.Not.Null, "nothing holds focus, so there is nothing to move");

            var control = selected.GetComponent<Selectable>();
            Assert.That(control, Is.Not.Null, selected.name + " has no Selectable");

            var data = new AxisEventData(system)
            {
                moveVector = VectorOf(direction),
                moveDir = direction,
            };
            data.selectedObject = selected;
            control.OnMove(data);
            if (data.selectedObject != null && data.selectedObject != selected)
            {
                system.SetSelectedGameObject(data.selectedObject, data);
            }
        }

        private static Vector2 VectorOf(MoveDirection direction)
        {
            switch (direction)
            {
                case MoveDirection.Up: return Vector2.up;
                case MoveDirection.Down: return Vector2.down;
                case MoveDirection.Left: return Vector2.left;
                default: return Vector2.right;
            }
        }

        /// <summary>
        /// Delegates to the shared <see cref="Day1Walkthrough"/> driver, which row F3's suite uses
        /// for the same trip; the phase trail it appends lands in this suite's report.
        /// </summary>
        private IEnumerator ReachPhase(Day1Phase phase)
        {
            yield return Day1Walkthrough.To(view, bootstrap, phase, reportLines);
        }

        private string PhaseName()
        {
            return bootstrap == null || bootstrap.Flow == null
                ? "no flow"
                : bootstrap.Flow.Snapshot.Phase.ToString();
        }

        private void Report(string step, string phase)
        {
            var system = EventSystem.current;
            var selected = system == null ? null : system.currentSelectedGameObject;
            reportLines.Add(
                "selection " + step.PadRight(24, ' ') + " phase=" + phase +
                " selected=" + (selected == null ? "null" : selected.name) +
                " isFocused=" + (system != null && system.isFocused) +
                " firstSelected=" + (system == null || system.firstSelectedGameObject == null
                    ? "null"
                    : system.firstSelectedGameObject.name));
        }

        private IEnumerator LoadSceneAndWait()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            bootstrap = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);

            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null, "Day1View is not under a Canvas");
        }

        /// <summary>
        /// One file per case. The red round wrote a single fixed name from six cases, so only the
        /// last teardown survived and the earlier readings were unrecoverable; every stage case
        /// gets its own name from now on.
        /// </summary>
        private void Write()
        {
            if (reportLines.Count == 0)
            {
                return;
            }

            var report = new StringBuilder();
            report.AppendLine("Stage 8 row F2 - keyboard focus readings");
            report.AppendLine("case " + CaseName());
            report.AppendLine("generated " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
            foreach (var line in reportLines)
            {
                report.AppendLine(line);
            }

            Directory.CreateDirectory(ReportDir);
            File.WriteAllText(
                Path.Combine(ReportDir, "keyboard-focus-playmode-" + CaseName() + ".txt"),
                report.ToString(),
                new UTF8Encoding(false));
        }

        private static string CaseName()
        {
            var raw = TestContext.CurrentContext.Test.Name;
            if (string.IsNullOrEmpty(raw))
            {
                return "unknown";
            }

            var name = new StringBuilder(raw.Length);
            foreach (var character in raw)
            {
                name.Append(char.IsLetterOrDigit(character) ? character : '-');
            }

            return name.ToString();
        }

        private static string SaveDir()
        {
            return Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath,
                Environment.GetCommandLineArgs());
        }

        private static void DeleteSlotAndBadCopies()
        {
            // Two slot names, both swept: since the campaign slot landed HasSave answers for
            // either file and Day1SaveSlots.Resolve reads whichever one is on disk, so a
            // leftover campaign save would keep the resume guard awake behind this suite's back.
            var saveDir = SaveDir();
            var slotFiles = new List<string>();
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-day1-save*.json"));
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-changan-save*.json"));

            foreach (var path in slotFiles)
            {
                try
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Day1KeyboardFocusPlayModeTests could not remove " + path +
                        ": " + exception.Message);
                }
            }
        }
    }
}
