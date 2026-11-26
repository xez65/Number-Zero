// Matrix row D7: 游戏内「清除存档 / 重开」, end to end on a real boot.
//
// The web reaches this from one button on its settings page (index.html:122, inside a
// .settings-danger box whose only other member is the 危险操作 heading). The handler is
// confirmClearSave (main_extended.js:463-469): with nothing stored it toasts
// 「当前没有本地存档」and stops; otherwise it asks window.confirm and only then calls
// resetGame (:314-320), which removes the save - and reloads the page when, and only
// when, the removal succeeded. A failed removal toasts
// 「无法清除本地存档，重置失败」instead.
//
// Two of those four steps have no Unity counterpart and this batch replaces them
// deliberately rather than silently:
//
//   * window.confirm is a blocking browser dialog. uGUI has no equivalent, so the
//     confirmation is two clicks on the same control: the first arms it and relabels it,
//     the second clears. Leaving the panel drops the arm.
//   * location.reload() has no save-shaped counterpart either: since the D4 opening
//     write (main_extended.js:431) a boot that finds nothing writes a fresh Day-1
//     snapshot immediately. So after a clear this build does NOT leave the disk empty -
//     it leaves a new opening save there, and that is what "the old progress is gone"
//     means here. The tests below assert the restart that way rather than claiming an
//     empty slot the prototype can never have.
//
// What is not claimed by this file: the topbar #resetButton (index.html:136, hidden on
// the menu and shown in the game views, wired straight to resetGame with no confirm at
// :1279). This build has no topbar reset, and the row stays 部分实现 for that reason.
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
    public sealed class Day1ClearSavePlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        private static readonly string ShotDir = Day1EvidencePaths.Dir(
            "shots",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4e-clear-save-20260921/shots");

        private static readonly string SaveEvidenceDir = Day1EvidencePaths.Dir(
            "saves",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4e-clear-save-20260921/saves");

        // Written as literals on purpose: these are the sentences the player reads, so
        // the test pins the copy rather than repeating whatever the code happens to
        // quote back. main_extended.js:465 and :317 respectively.
        private const string NoSaveNotice = "当前没有本地存档";
        private const string ClearFailedNotice = "无法清除本地存档，重置失败";

        // index.html:122 - the heading and the button of the danger box, and the label
        // the button carries while the confirmation is still outstanding.
        private const string DangerHeading = "危险操作";
        private const string ClearLabel = "清除本地存档";
        private const string ConfirmLabel = "再次点击确认清除";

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
        /// The entry point exists, is where the web puts it, and starts unarmed and
        /// unread. Everything else in this file is what the button does.
        /// </summary>
        [UnityTest]
        public IEnumerator SettingsPanel_CarriesTheDangerRowWithAClearSaveButton()
        {
            yield return LoadSceneAndWait();

            Assert.That(
                view.ClearSaveButton,
                Is.Not.Null,
                "the settings panel has no 清除本地存档 control, so row D7 has no in-game " +
                "entry at all and the player cannot clear a save without the editor.");
            Assert.That(
                view.ClearSaveButton.transform.IsChildOf(view.SettingsPanel.transform),
                Is.True,
                "the web keeps the danger box on the settings page (index.html:122), not on " +
                "the topbar: a button outside the panel would answer to neither.");
            Assert.That(
                view.ClearSaveButton.GetComponentInChildren<Text>().text,
                Is.EqualTo(ClearLabel),
                "an unarmed button must not read like a question already answered.");
            Assert.That(
                view.DangerHeadingLabel.text,
                Is.EqualTo(DangerHeading),
                "the box is labelled 危险操作 in the web; without the heading the button is " +
                "one more settings row and reads as harmless.");
            Assert.That(
                view.DangerHeadingLabel.transform.IsChildOf(view.SettingsPanel.transform),
                Is.True);
            Assert.That(
                view.ClearSaveButton.gameObject.activeInHierarchy,
                Is.False,
                "precondition: the panel is closed, so the danger row is hidden with it.");

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            if (!view.SettingsVisible && bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking)
            {
                yield return Day1Walkthrough.SkipBlockingCinematics(view, bootstrap);
                view.SettingsButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }
            Assert.That(
                view.ClearSaveButton.gameObject.activeInHierarchy,
                Is.True,
                "opening the settings page has to reveal the row.");
            yield return Capture("00-settings-panel-with-danger-row");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The first click is the replaced window.confirm: it asks, it does not act.
        /// </summary>
        [UnityTest]
        public IEnumerator FirstClick_ArmsTheConfirmationWithoutTouchingTheSave()
        {
            yield return LoadSceneAndWait();
            yield return AdvanceToReady();

            Assert.That(
                ReadSaveFile().Phase,
                Is.EqualTo(Day1Phase.Ready),
                "precondition: there is day progress on disk to lose.");

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.HideNotice();
            view.ClearSaveButton.onClick.Invoke();

            Assert.That(view.ClearSaveArmed, Is.True);
            Assert.That(
                view.ClearSaveButton.GetComponentInChildren<Text>().text,
                Is.EqualTo(ConfirmLabel),
                "the control has to show that the next click is the answer, since there is " +
                "no modal dialog doing it for us.");
            Assert.That(
                view.NoticeVisible,
                Is.False,
                "arming is a question, not a result: nothing has happened to the save, so " +
                "nothing may be reported.");
            Assert.That(File.Exists(SlotPath()), Is.True);
            Assert.That(
                ReadSaveFile().Phase,
                Is.EqualTo(Day1Phase.Ready),
                "the disk still holds the day - an armed click must not have written or " +
                "removed anything.");
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            yield return Capture("01-clear-save-armed-waiting-for-confirm");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The confirmation, and the whole point of the row: the day starts over and the
        /// progress - settings included, since they travel inside the save - is gone.
        /// </summary>
        [UnityTest]
        public IEnumerator Confirming_ClearsTheSaveAndRestartsDayOne()
        {
            yield return LoadSceneAndWait();
            yield return AdvanceToReady();

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.AutoSaveToggle.isOn = false;
            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            var midDay = ReadSaveFile();
            Assert.That(midDay.Phase, Is.EqualTo(Day1Phase.Ready), "precondition.");
            Assert.That(
                midDay.Settings.AutoSave,
                Is.False,
                "precondition: the player's own switch is on disk, and it lives in the same " +
                "file as the day (the web's state object does too, which is why clearing one " +
                "clears both).");

            var beforeRestart = bootstrap;
            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.ClearSaveButton.onClick.Invoke();
            Assert.That(
                view.ClearSaveArmed,
                Is.True,
                "precondition: the first of the two clicks armed it.");
            view.ClearSaveButton.onClick.Invoke();

            yield return WaitForReboot(beforeRestart);

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Narrative),
                "resetGame() reloads the page (main_extended.js:319); the Unity counterpart " +
                "has to be back at the opening line, not sitting on Ready with a new file.");
            Assert.That(
                view.SettingsVisible,
                Is.False,
                "the view read back here has to be the reloaded one: a panel left open over " +
                "the day the player just cleared is the old scene still on screen.");

            var afterRestart = ReadSaveFile();
            Assert.That(
                afterRestart.Phase,
                Is.EqualTo(Day1Phase.Narrative),
                "half of the claim: the cleared day is not what the disk holds any more.");
            Assert.That(
                afterRestart.Settings.AutoSave,
                Is.True,
                "the switches were stored with the day, so removing the save removes them " +
                "too; a session that kept them would resurrect a choice the player just " +
                "threw away.");
            Assert.That(
                view.AutoSaveToggle.isOn,
                Is.True,
                "and the controls have to show the defaults again, not the old setting.");

            ArchiveSaveSample("02-after-clear-restarted-at-intro");
            yield return Capture("02-after-clear-restarted-at-intro");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// An unanswered question must not outlive the page it was asked on: closing the
        /// settings panel cancels the confirmation, so the click that clears is always the
        /// second click after the player saw the warning.
        /// </summary>
        [UnityTest]
        public IEnumerator ClosingThePanel_DropsTheArmedConfirmation()
        {
            yield return LoadSceneAndWait();
            yield return AdvanceToReady();

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.ClearSaveButton.onClick.Invoke();
            Assert.That(view.ClearSaveArmed, Is.True, "precondition: armed.");

            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(
                view.ClearSaveArmed,
                Is.False,
                "a stale arm would turn the next single click into a deletion the player " +
                "never confirmed in the panel they were looking at.");
            Assert.That(
                view.ClearSaveButton.GetComponentInChildren<Text>().text,
                Is.EqualTo(ClearLabel),
                "the label is the state the player reads, so it has to fall back with it.");
            Assert.That(File.Exists(SlotPath()), Is.True);
            Assert.That(
                ReadSaveFile().Phase,
                Is.EqualTo(Day1Phase.Ready),
                "leaving the panel must not have written either - closing is not a change.");

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.ClearSaveButton.onClick.Invoke();
            Assert.That(
                view.ClearSaveArmed,
                Is.True,
                "reopening asks the question again from the beginning.");
            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "... and that first click on its own still clears nothing.");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// confirmClearSave's first branch (:464-466). Reachable here only by taking the
        /// file away behind the game's back, because the D4 opening write means a booted
        /// session always has one - which is also why this is the stronger form of the
        /// check: the guard has to look at the disk when asked, not at a flag cached on
        /// boot.
        /// </summary>
        [UnityTest]
        public IEnumerator WithNothingToClear_SaysSoAndNeverArms()
        {
            yield return LoadSceneAndWait();
            yield return AdvanceToReady();

            File.Delete(SlotPath());
            Assert.That(
                File.Exists(SlotPath()),
                Is.False,
                "precondition: the slot is empty while the day is still being played.");

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.HideNotice();
            view.ClearSaveButton.onClick.Invoke();

            Assert.That(view.NoticeVisible, Is.True);
            Assert.That(view.NoticeText.text, Is.EqualTo(NoSaveNotice));
            Assert.That(
                view.ClearSaveArmed,
                Is.False,
                "there is nothing to confirm, so the button must not move into the state " +
                "that promises a deletion.");
            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "the web's guard returns before resetGame: the day keeps playing.");

            yield return null;
            Assert.That(
                File.Exists(SlotPath()),
                Is.False,
                "and the guard writes nothing on its way out - saying 当前没有本地存档 over a " +
                "file it had just created would be the opposite of the truth.");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// resetGame's failure branch (:315-318): removeStoredSave returning false is
        /// toast plus an early return, no reload. The Unity way to make the removal
        /// actually fail on this machine is a read-only slot, which File.Delete refuses -
        /// a real OS-level failure rather than a stubbed store.
        /// </summary>
        [UnityTest]
        public IEnumerator WhenTheSlotCannotBeRemoved_ReportsFailureAndKeepsPlaying()
        {
            yield return LoadSceneAndWait();
            yield return AdvanceToReady();

            // TearDown resets the attribute before deleting, so a failing assert below
            // cannot leave an undeletable file in the persistent-data directory.
            File.SetAttributes(SlotPath(), FileAttributes.ReadOnly);

            view.SettingsButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            view.HideNotice();
            view.ClearSaveButton.onClick.Invoke();
            Assert.That(
                view.ClearSaveArmed,
                Is.True,
                "precondition: a file that is there but unwritable must still arm; only the " +
                "removal can fail.");

            var beforeFailure = bootstrap;
            view.ClearSaveButton.onClick.Invoke();
            yield return null;

            Assert.That(view.NoticeVisible, Is.True);
            Assert.That(view.NoticeText.text, Is.EqualTo(ClearFailedNotice));
            Assert.That(
                view.ClearSaveArmed,
                Is.False,
                "a failed clear leaves no half-armed state behind.");
            Assert.That(
                File.Exists(SlotPath()),
                Is.True,
                "the refusal is the premise of this test, so the save is still there - and " +
                "the notice must be describing that, not a success.");
            Assert.That(
                beforeFailure,
                Is.SameAs(bootstrap),
                "the reload is what resetGame does after a successful removal (:319); after " +
                "a failed one the player is left in the day they were playing.");
            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Ready));

            File.SetAttributes(SlotPath(), FileAttributes.Normal);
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

            yield return StepThroughTheMenu();
        }

        /// <summary>
        /// Row G1 put a door on the boot, so the only thing between this suite and the
        /// settings page it audits is one of the menu's two entry buttons. The choice
        /// follows the disk: a case that seeded an accepted save takes 继续游戏, a case
        /// that booted on an empty slot or a refused one takes 开始新游戏. Either way the
        /// case starts where it started before the menu existed, which is what keeps this
        /// suite's claims - and its screenshots - the same rows they audited in D7.
        ///
        /// Deliberately not used on the reboot inside the clearing case: what the player
        /// comes back to after a clear IS the door, and frame
        /// 02-after-clear-restarted-at-intro photographs it.
        /// </summary>
        private IEnumerator StepThroughTheMenu()
        {
            if (!view.MenuVisible)
            {
                yield break;
            }

            yield return Day1Walkthrough.WaitSettled(view);
            if (view.ContinueButton != null && view.ContinueButton.interactable)
            {
                view.ContinueButton.onClick.Invoke();
            }
            else
            {
                view.NewGameButton.onClick.Invoke();
            }

            yield return Day1Walkthrough.WaitSettled(view);

            Assert.That(
                view.MenuVisible,
                Is.False,
                "the settings page is behind the door, so this suite would be clicking " +
                "through a menu it is not auditing.");
        }

        /// <summary>
        /// Waits for the clear-and-reload the second click asks for, by watching the old
        /// bootstrap actually go away rather than by counting frames: the load is queued
        /// and its own timing is Unity's business.
        /// </summary>
        private IEnumerator WaitForReboot(Day1Bootstrap previous)
        {
            for (var frame = 0; frame < 30 && previous != null; frame++)
            {
                yield return null;
            }

            Assert.That(
                previous == null,
                Is.True,
                "the scene carrying the old day was never destroyed, so the restart did not " +
                "happen.");

            yield return null;
            yield return null;

            bootstrap = UnityEngine.Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null, "no bootstrap in the reloaded scene.");
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);
            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null);
        }

        private IEnumerator AdvanceToReady()
        {
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, new List<string>());

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Ready),
                "precondition: the opening was clicked through to Ready.");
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
            Assert.That(
                File.Exists(SlotPath()),
                Is.True,
                "precondition: this build writes on boot and on every milestone, so a " +
                "missing slot here means the run lost its save some other way.");
            return JsonUtility.FromJson<Day1Snapshot>(File.ReadAllText(SlotPath()));
        }

        private static void ArchiveSaveSample(string tag)
        {
            Directory.CreateDirectory(SaveEvidenceDir);
            File.Copy(
                SlotPath(),
                Path.Combine(SaveEvidenceDir, tag + ".json"),
                true);
            Debug.Log("Day1ClearSavePlayModeTests archived " + tag + " to " +
                SaveEvidenceDir);
        }

        /// <summary>
        /// Same sweep as the settings suite, plus the attribute reset this file needs:
        /// the read-only test leaves the flag behind whenever an assert fails before it
        /// gets to clear it, and File.Delete refuses such a file.
        /// </summary>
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
                    Debug.LogWarning("Day1ClearSavePlayModeTests could not reset " + path +
                        " (" + ex.Message + ")");
                }

                File.Delete(path);
            }
        }

        /// <summary>
        /// Copied from Day1SettingsPlayModeTests.Capture for the same reason it was copied
        /// there: a PlayMode helper cannot live in another suite, and ScreenCapture is
        /// unavailable under batchmode -runTests. The 1:1 scale treatment is the shared
        /// Day1CaptureFidelity pin.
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

            // Batchmode renders against a 640x480 screen, which leaves this canvas'
            // CanvasScaler at scaleFactor 0.3849; without the 1:1 pin the text meshes bake
            // a 9.24px glyph bitmap that the 1920x1080 target then magnifies ~2.6x.
            // See Day1CaptureFidelity for the measured numbers.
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
            Debug.Log("Day1ClearSavePlayModeTests captured " + path);
        }
    }
}
