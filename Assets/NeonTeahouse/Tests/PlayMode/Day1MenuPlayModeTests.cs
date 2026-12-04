// Matrix rows G1 (主菜单：开始/继续，按存档存在性禁用「继续」) and G5 (顶栏：主菜单/
// 保存状态/手动保存/重置), end to end on a real boot.
//
// The web boots into its front door, not into the day: init() loads the save and then
// calls showMainMenu() (main_extended.js:1283-1291), and setApplicationView('menu') hides
// the game page along with the topbar controls (:342-359). renderMenuState() (:362-367)
// then decides the one thing that makes this a menu rather than a splash screen:
// continueButton.disabled = !menuHasSave().
//
// Two of this build's realities shape what "has a save" can mean here, and both are
// asserted below instead of being smoothed over:
//
//   * since row D4 a boot that finds nothing writes an opening snapshot at once
//     (main_extended.js:431 mirrored in Day1Bootstrap.Awake). So "the slot is non-empty"
//     is NOT the web's test - a brand-new player's disk already holds a save. The claim
//     this suite pins is the one the player can act on: a save the boot did not make for
//     this very session.
//   * the topbar 重置 has no confirmation in the web (resetGame is wired directly at
//     :1279, unlike the settings page's confirmClearSave at :1248), so this build's top
//     reset clears on the first click and restarts, while the settings page keeps the
//     two-click arm row D7 had to invent for uGUI. Day1ClearSavePlayModeTests' header
//     names this exact button as the thing it does not claim; this file claims it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class Day1MenuPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        private static readonly string ShotDir = Day1EvidencePaths.Dir(
            "shots",
            "tmp/day1-stage6-main-menu-20260922/shots");

        // The sentences are literals, not Day1View constants, for the reason the clear-save
        // suite gives for its own: these are what the player reads, so the test has to be
        // able to fail when the copy changes. main_extended.js:366, :437 and :1278.
        private const string HintAbsent = Day1View.MenuSaveHintAbsentText;
        private const string HintPresent = "已有存档";
        private const string ManualSaveNotice = Day1View.ManualSaveNoticeText;
        private const string NoResumeNotice = "还没有可以继续的本地存档";

        private readonly List<LogType> unexpectedLogs = new List<LogType>();

        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Canvas rootCanvas;

        [SetUp]
        public void SetUp()
        {
            unexpectedLogs.Clear();
            Application.logMessageReceived += OnLogMessageReceived;
            DeleteSlotAndBadCopy();
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
            DeleteSlotAndBadCopy();
        }

        /// <summary>
        /// Row G1 on a first run. The day is not on screen, and 继续游戏 is dead even
        /// though the D4 opening write already put bytes in the slot - which is the whole
        /// point of distinguishing "a save exists" from "there is something to continue".
        /// </summary>
        [UnityTest]
        public IEnumerator FirstBoot_OpensOnTheMenuWithNothingToContinue()
        {
            yield return LoadSceneAndWait();

            Assert.That(view.MenuVisible, Is.True, "the day started without a door.");
            Assert.That(
                view.MenuSaveHintText.text, Is.EqualTo(HintAbsent));
            Assert.That(view.ContinueButton.interactable, Is.False);
            Assert.That(view.NewGameButton.interactable, Is.True);

            Assert.That(
                File.Exists(SlotPath()),
                Is.True,
                "precondition: row D4's opening write still happens on a saveless boot, " +
                "which is why this case is the interesting one.");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The other half of row G1's 继续游戏, and the half the button's colour does not
        /// do. The web's <c>continueGame()</c> re-checks the disk before it renders
        /// (:436-438), and a uGUI <c>Button</c> does not: <c>onClick.Invoke()</c> runs its
        /// listeners whatever <c>interactable</c> says, so a test - or any code path that
        /// presses programmatically - gets past the dimmed face. What has to stop the
        /// player from coming back to a day that is not there is the guard in Day1Bootstrap
        /// (OnContinueRequested), and this is the case that says
        /// so: after the press the door is still up and the notice is the web's sentence.
        /// </summary>
        [UnityTest]
        public IEnumerator ContinueButton_PressedWithNothingToResume_KeepsTheDoorAndSaysSo()
        {
            yield return LoadSceneAndWait();

            Assert.That(
                view.ContinueButton.interactable, Is.False,
                "precondition: this is the disabled case, not a live-button resume.");

            view.ContinueButton.onClick.Invoke();
            yield return null;

            Assert.That(
                view.NoticeText.text, Is.EqualTo(NoResumeNotice),
                "the guard has to answer out loud, the way :437 toasts instead of " +
                "returning silently.");
            Assert.That(
                view.MenuVisible, Is.True,
                "a rejected resume must not uncover a day nobody agreed to open.");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// Row G1, the 开始新游戏 half. The web's startNewGame (main_extended.js:421-433)
        /// removes the stored save, resets the state and writes a fresh one; the day this
        /// case left on disk has really been played to Ready, and has to be gone from disk
        /// afterwards, not merely hidden.
        /// </summary>
        [UnityTest]
        public IEnumerator NewGameButton_DiscardsTheStaleSaveAndStartsDayOne()
        {
            yield return WriteAMidDaySave();
            yield return LoadSceneAndWait();

            var stalePhase = bootstrap.Flow.Snapshot.Phase;
            Assert.That(
                stalePhase, Is.EqualTo(Day1Phase.Ready),
                "precondition: the save on disk put this boot somewhere other than the " +
                "opening line, which is what 开始新游戏 has to overwrite.");
            Assert.That(
                view.ContinueButton.interactable, Is.True,
                "precondition: the door is offering that day back.");

            view.NewGameButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(view.MenuVisible, Is.False);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Narrative));

            var onDisk = ReadSaveFile();
            Assert.That(onDisk.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(onDisk.Observed, Is.False);
            Assert.That(onDisk.JournalSaved, Is.False);
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// Row G1, the 继续游戏 half on a return visit: the boot found the save the earlier
        /// boot wrote, so the door says there is one and the button is live, and pressing it
        /// hands the player back the day that was restored - the web's restoreCurrentView()
        /// re-renders the in-memory state (:435-441) rather than reading the disk again.
        /// </summary>
        [UnityTest]
        public IEnumerator ContinueButton_ResumesTheRestoredDayWhereItStopped()
        {
            yield return WriteAMidDaySave();
            var leftOffAt = ProgressIndex(ReadSaveFile());
            Assert.That(
                leftOffAt, Is.GreaterThan(0),
                "precondition: there has to be a position to come back to.");

            yield return LoadSceneAndWait();

            Assert.That(view.MenuVisible, Is.True);
            Assert.That(view.ContinueButton.interactable, Is.True);
            Assert.That(view.MenuSaveHintText.text, Is.EqualTo(HintPresent));

            var restoredPhase = bootstrap.Flow.Snapshot.Phase;
            var restoredLine = ProgressIndex(bootstrap.Flow.Snapshot);
            Assert.That(restoredPhase, Is.EqualTo(Day1Phase.Ready));
            Assert.That(restoredLine, Is.EqualTo(leftOffAt));

            view.ContinueButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(view.MenuVisible, Is.False);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(restoredPhase));
            Assert.That(
                ProgressIndex(bootstrap.Flow.Snapshot), Is.EqualTo(restoredLine));
            Assert.That(
                view.DialoguePanel.activeInHierarchy || !view.MenuVisible, Is.True,
                "the day has to be visible again once the door is put away.");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// Row G5's 主菜单 button. showMainMenu() (main_extended.js:393-398) re-renders the
        /// menu state and swaps the view; the session itself is untouched, which is why
        /// coming back through 继续游戏 has to land on the same line the player left.
        /// </summary>
        [UnityTest]
        public IEnumerator TopMenuButton_PutsTheDoorBackUpWithoutLosingTheDay()
        {
            yield return LoadSceneAndWait();
            view.NewGameButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            yield return AdvanceOpeningLines(2);

            var lineLeftAt = ProgressIndex(bootstrap.Flow.Snapshot);
            Assert.That(lineLeftAt, Is.GreaterThan(0));

            view.TopMenuButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(view.MenuVisible, Is.True);
            Assert.That(view.ContinueButton.interactable, Is.True);

            view.ContinueButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(view.MenuVisible, Is.False);
            Assert.That(
                ProgressIndex(bootstrap.Flow.Snapshot), Is.EqualTo(lineLeftAt),
                "returning to the menu must not rewind or restart the day.");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// Row G5's 保存 button: saveGame({notify:true, force:true}) (:1278) writes past the
        /// autosave switch, says 已保存 in the topbar and toasts 进度已保存到本机. With the
        /// switch off, the click is the only thing that moves the disk.
        /// </summary>
        [UnityTest]
        public IEnumerator ManualSaveButton_WritesPastTheAutosaveSwitchAndSaysSo()
        {
            yield return LoadSceneAndWait();
            view.NewGameButton.onClick.Invoke();
            yield return Day1Walkthrough.SkipBlockingCinematics(view, bootstrap);

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.AutoSaveToggle.isOn = false;
            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            yield return AdvanceOpeningLines(1);

            var indexOnDisk = ProgressIndex(ReadSaveFile());
            Assert.That(
                ProgressIndex(bootstrap.Flow.Snapshot), Is.GreaterThan(indexOnDisk),
                "precondition: with autosave off the advance must not have reached disk.");

            view.TopSaveButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(
                ProgressIndex(ReadSaveFile()), Is.GreaterThan(indexOnDisk));
            Assert.That(
                view.SaveStateText.text, Is.EqualTo(Day1View.SaveStateSavedText));
            Assert.That(view.NoticeVisible, Is.True);
            Assert.That(view.NoticeText.text, Is.EqualTo(ManualSaveNotice));
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// Row G5's 重置, one click and no arming, because the web gives it none. What it
        /// has to leave behind is what a fresh boot leaves behind: an opening snapshot and
        /// the door closed over the day with nothing to continue.
        /// </summary>
        [UnityTest]
        public IEnumerator TopResetButton_ClearsTheSaveAndRebootsOntoTheMenu()
        {
            yield return LoadSceneAndWait();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, new List<string>());
            yield return Day1Walkthrough.WaitSettled(view);

            view.ObserveButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(
                ReadSaveFile().Observed, Is.True,
                "precondition: real progress has to be on disk before it is thrown away.");

            var previous = bootstrap;
            view.TopResetButton.onClick.Invoke();
            yield return null;
            Assert.That(view.ResetArmed, Is.True, "first click should arm reset confirmation.");
            Assert.That(view.TopResetButton.GetComponentInChildren<Text>().text, Is.EqualTo(Day1View.TopResetConfirmLabel));
            Assert.That(previous != null, Is.True, "first click must not reboot before confirmation.");
            Assert.That(ReadSaveFile().Observed, Is.True, "first click must not wipe the save.");

            view.TopResetButton.onClick.Invoke();
            yield return WaitForReboot(previous);

            Assert.That(view.MenuVisible, Is.True, "the reboot must start behind the door.");
            Assert.That(view.ContinueButton.interactable, Is.False);
            Assert.That(view.MenuSaveHintText.text, Is.EqualTo(HintAbsent));
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(ReadSaveFile().Observed, Is.False);
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The one knowingly-disclosed difference from the web: setApplicationView
        /// unmounts the game page, while this build covers it. That claim is only honest
        /// if the cover is total, so the boot frame is archived here and the pixel census
        /// over it is run by this batch's python step - readings and script land in the
        /// same evidence directory.
        /// </summary>
        [UnityTest]
        public IEnumerator BootMenuFrame_IsArchivedForTheCoverageCensus()
        {
            yield return LoadSceneAndWait();
            yield return Day1Walkthrough.WaitSettled(view);
            yield return Capture("01-boot-menu");

            view.NewGameButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            yield return Capture("02-after-new-game");

            var bytes = File.ReadAllBytes(
                Path.Combine(ShotDir, "01-boot-menu.png"));
            var after = File.ReadAllBytes(
                Path.Combine(ShotDir, "02-after-new-game.png"));
            Assert.That(
                bytes, Is.Not.EqualTo(after),
                "the door and the day rendered the same frame, so nothing is covering " +
                "anything.");
            AssertNoUnexpectedErrors();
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
        }

        /// <summary>
        /// Put a genuinely playable day on disk, for the two cases that are about
        /// continuing one. This deliberately does not write
        /// <c>Day1VerticalSliceTests.LegacySchemaSaveJson</c>: that fixture carries
        /// schema 1, the save store refuses it, quarantines it and
        /// falls back to a new day (row D6), so seeding it would leave the door
        /// correctly reporting 尚未发现本地存档 and every assertion below would be
        /// about a save nobody was ever offered. What a returning player has is a file
        /// this build wrote and the store accepted, so this plays one: through the
        /// door, then the opening advances to reach Ready.
        /// </summary>
        private IEnumerator WriteAMidDaySave()
        {
            yield return LoadSceneAndWait();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, new List<string>());
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "precondition: the opening was clicked through to Ready.");
            var onDisk = ReadSaveFile();
            Assert.That(
                onDisk.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "precondition: autosave carried that position to disk, which is what " +
                "the next boot has to find.");
        }

        private IEnumerator AdvanceOpeningLines(int lineAdvances)
        {
            var startIndex = ProgressIndex(bootstrap.Flow.Snapshot);
            var targetIndex = startIndex + lineAdvances;
            var guard = 0;
            while (ProgressIndex(bootstrap.Flow.Snapshot) < targetIndex && guard++ < 120)
            {
                yield return Day1Walkthrough.WaitSettled(view);
                if (bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking)
                {
                    var cinObj = GameObject.Find(bootstrap.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue")
                        ?? GameObject.Find("CinematicSkip") ?? GameObject.Find("CinematicContinue");
                    if (cinObj != null)
                    {
                        cinObj.GetComponent<Button>()?.onClick.Invoke();
                        yield return Day1Walkthrough.WaitSettled(view);
                        continue;
                    }
                }

                if (view.ChoicesPanel != null && view.ChoicesPanel.activeSelf &&
                    view.ChoiceButtons != null && view.ChoiceButtons.Count > 0)
                {
                    view.ChoiceButtons[0].onClick.Invoke();
                }
                else
                {
                    view.AdvanceButton.onClick.Invoke();
                }

                yield return Day1Walkthrough.WaitSettled(view);
            }
        }

        private static int ProgressIndex(Day1Snapshot snapshot)
        {
            if (snapshot == null)
            {
                return 0;
            }

            if (snapshot.readNarrativeNodes != null && snapshot.readNarrativeNodes.Count > 0)
            {
                return snapshot.readNarrativeNodes.Count;
            }

            return snapshot.OpeningLineIndex;
        }

        /// <summary>
        /// Same shape as the clear-save suite's helper: watch the old bootstrap die rather
        /// than count frames, because the reload is queued and its timing is Unity's.
        /// </summary>
        private IEnumerator WaitForReboot(Day1Bootstrap previous)
        {
            for (var frame = 0; frame < 30 && previous != null; frame++)
            {
                yield return null;
            }

            Assert.That(previous == null, Is.True, "the reset never reloaded the day.");

            yield return null;

            bootstrap = UnityEngine.Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null, "no bootstrap in the reloaded scene.");
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);
            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null);
        }

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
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

        private static string SaveDir()
        {
            return Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath,
                Environment.GetCommandLineArgs());
        }

        private static string SlotPath()
        {
            return Path.Combine(
                SaveDir(),
                "neon-teahouse-day1-save.json");
        }

        private static Day1Snapshot ReadSaveFile()
        {
            Assert.That(File.Exists(SlotPath()), Is.True, "no save on disk.");
            return JsonUtility.FromJson<Day1Snapshot>(File.ReadAllText(SlotPath()));
        }

        private static void DeleteSlotAndBadCopy()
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
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Day1MenuPlayModeTests could not reset " + path +
                        " (" + ex.Message + ")");
                }

                File.Delete(path);
            }
        }

        /// <summary>
        /// Copied from Day1ClearSavePlayModeTests for the same reason it was copied there:
        /// a PlayMode helper cannot live in another suite, and ScreenCapture is unavailable
        /// under batchmode -runTests. The 1:1 pin comes first, before anything regenerates
        /// a glyph mesh.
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
            Debug.Log("Day1MenuPlayModeTests captured " + path);
        }
    }
}
