using System;
using System.Collections;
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
    /// <summary>
    /// Drives the Day 1 flow through the real UI callbacks and captures a
    /// game-view screenshot at every phase so dialogue text rendering and the
    /// tea mixing (调制) system can be verified visually.
    ///
    /// This revision additionally pins the baked sequence-frame character
    /// substitute: it starts from a clean save, asserts the frame presenter is
    /// the live presenter, and proves frames actually advance on screen by
    /// diffing two captures of the same phase inside the measured character
    /// region. From the 2026-09-20 stage 3 run it also photographs the two
    /// parity items that are only observable on screen: a brewing value the
    /// preset buttons cannot express (stepper 81°C) and the notice that answers
    /// an invalid operation.
    /// </summary>
    public sealed class Day1VisualVerificationTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        // Resolved rather than hard-coded because this suite is part of every batch's
        // -testFilter: pointed at one dated folder it re-lays those 15 shots on every
        // later run, which is how batch 3 came to overwrite batch 2's evidence. Setting
        // DAY1_EVIDENCE_DIR for a run sends the shots and the save samples under it
        // instead, and leaves the historical folder alone.
        private static readonly string ShotDir = Day1EvidencePaths.Dir(
            "flow-shots",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4b-bad-save-20260920");
        private static readonly string SaveArchiveDir = Day1EvidencePaths.Dir(
            "saves",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4b-bad-save-20260920/saves");

        // Where the figure's animation is visible on a 1920x1080 frame. Measured
        // 2026-09-18 by diffing two runs of the previous Cubism capture
        // (bbox [707,364,506,632]) and matched by the frame presenter default
        // placement (presentationSize 697, anchoredPosition (-13,-140)).
        private const int CharacterRegionX = 707;
        private const int CharacterRegionYTop = 364;
        private const int CharacterRegionWidth = 506;
        private const int CharacterRegionHeight = 632;

        private Canvas rootCanvas;
        private Texture2D lastCaptured;
        private readonly System.Collections.Generic.List<Texture2D> capturedTextures =
            new System.Collections.Generic.List<Texture2D>();

        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator CaptureDay1FlowScreenshots()
        {
            Directory.CreateDirectory(ShotDir);
            ResetSave();

            // D6: the fallback of Stage 4 batch 1 was invisible. Seed the real
            // retired snapshot (schema 1, the file this machine actually carried)
            // so the first frame of the run is the frame the player sees when a
            // save is refused: a new day plus the notice bar.
            var slotPath = Path.Combine(
                SaveDir(), "neon-teahouse-day1-save.json");
            var rejectedBytes = System.Text.Encoding.UTF8.GetBytes(
                Day1VerticalSliceTests.LegacySchemaSaveJson);
            File.WriteAllBytes(slotPath, rejectedBytes);

            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            var bootstrap = UnityEngine.Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            var view = bootstrap.View;
            Assert.That(view, Is.Not.Null);

            // The frame substitute adds a nested Canvas of its own, so the
            // capture has to name the UI root instead of searching for one.
            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null, "Day1View is not under a Canvas");

            // Stage 6: the boot now ends behind the door (row G1). This run seeds the
            // retired schema 1 snapshot on purpose, and the boot refuses it, so the door
            // has nothing to continue and 开始新游戏 is the only press available - which is
            // exactly the choice the player in this frame would make. Taking the door down
            // before frame 00 keeps every frame in this suite what the last four batches
            // photographed: the day, with the quarantine toast over it. The door has its own
            // frames and its own suite in Day1MenuPlayModeTests.
            Assert.That(view.MenuVisible, Is.True, "row G1: the boot should open on the menu.");

            // Stage 10 frame st-lock: 剧情回顾 behind the front door, before the day is lived.
            // Same shape as the shelf frames below - the view only reports StoryOpenRequested and
            // Day1Bootstrap answers from the live snapshot, whose day carries no grade yet, so this
            // is the row's 未解锁 reading (Day1StoryRecap.Rows gates Completed off snapshot.Grade).
            // The door is the honest place to photograph it: this run seeds a refused save and boots
            // on an unplayed day, which is exactly when a player would see the night unlit.
            view.MenuStoryButton.onClick.Invoke();
            Assert.That(view.StoryVisible, Is.True,
                "the recap card reported its press but no page came up.");
            Assert.That(view.StoryRows.Count, Is.EqualTo(1),
                "this slice ships one row (the Day 1-only scope ruling), not four.");
            Assert.That(
                StoryRowText(view, "StoryEntryBody"),
                Is.EqualTo(Day1StoryRecap.LockedBodyText),
                "an ungraded night must print the web's fallback paragraph.");
            Assert.That(
                StoryRowText(view, "StoryEntryClue"),
                Is.EqualTo(Day1StoryRecap.LockedClueText),
                "an ungraded night must print the web's fallback clue line.");
            Assert.That(
                view.StoryRows[0].GetComponent<CanvasGroup>().alpha,
                Is.EqualTo(Day1View.StoryLockedRowAlpha),
                "the locked row is the web's .story-entry at opacity .55.");
            yield return Capture("st-lock-story-recap-locked-at-the-door");
            view.StoryBackButton.onClick.Invoke();
            Assert.That(view.StoryVisible, Is.False);
            Assert.That(view.MenuVisible, Is.True,
                "the recap's own 返回 took the front door down with it.");

            view.NewGameButton.onClick.Invoke();
            yield return null;
            Assert.That(
                view.MenuVisible,
                Is.False,
                "the door stayed up, so all fourteen frames of this run would be a menu.");

            // The refused save has to show up as a kept copy and as text on screen.
            var badCopyPath = new JsonDay1SaveStore(
                slotPath, bootstrap.Flow.Snapshot.Schema).BadCopyPath;
            Assert.That(File.Exists(badCopyPath), Is.True,
                "the screenshot run seeds a save that must be quarantined.");
            Assert.That(File.ReadAllBytes(badCopyPath), Is.EqualTo(rejectedBytes));
            // The notice text is the proof that boot actually raised the rejection:
            // HideNotice only deactivates the panel, so the string survives the
            // 2.2 s unscaled budget. That budget is pure wall clock, and a cold
            // first frame at the evidence resolution can burn all of it before the
            // second frame is ever presented (measured: it failed 2/2 runs at
            // 1920x1080 and 3/9 at 640x480). Asserting on NoticeVisible here would
            // therefore assert on machine speed, not on the product. The lifetime
            // itself is covered without any wall clock in Day1ViewTests.
            Assert.That(
                view.NoticeText.text,
                Is.EqualTo(Day1BadSavePolicy.NoticeText));
            if (!view.NoticeVisible)
            {
                Debug.Log("Day1VisualVerification: the boot toast had already expired "
                    + (Time.unscaledTime - view.NoticeDeadlineUnscaledTime)
                        .ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                    + " s of its " + Day1View.NoticeDurationSeconds
                    + " s unscaled budget at " + Screen.width + "x" + Screen.height
                    + "; re-showing it for the screenshot.");
                view.ShowNotice(Day1BadSavePolicy.NoticeText);
            }

            Assert.That(view.NoticeVisible, Is.True);
            yield return Capture("00-bad-save-quarantine-notice");

            // Keep the quarantine artefacts out of the rest of the run and archive
            // them as this stage's evidence.
            Directory.CreateDirectory(SaveArchiveDir);
            File.Copy(
                badCopyPath,
                Path.Combine(SaveArchiveDir, "05-quarantined-save-from-screenshot-run.bad.json"),
                true);
            File.Delete(badCopyPath);

            var framePresenter = bootstrap.FramePresenter;
            Assert.That(framePresenter, Is.Not.Null,
                "the baked sequence-frame presenter did not build; check " +
                "凤川祥/_bake/out/unity_index.json under the project root");
            Assert.That(framePresenter.IsReady, Is.True,
                "frame presenter reported unavailable: " + framePresenter.BuildReport);
            Debug.Log("Day1VisualVerification frame presenter: " +
                framePresenter.BuildReport);

            // Intro
            StringAssert.Contains("旁白", view.DialogueText.text);
            Assert.That(framePresenter.CurrentCue, Is.EqualTo("soyo_idle01"));
            yield return Capture("01-intro");

            // Opening -> Ready
            for (var index = 0; index < 9; index++)
            {
                view.AdvanceButton.onClick.Invoke();
            }

            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            yield return Capture("02-ready-actions");

            // Proof that frames, not a still image, reach the screen: two
            // captures of the same phase must differ inside the character box.
            yield return Capture("02a-ready-frame-a");
            var firstFrame = lastCaptured;
            yield return new WaitForSeconds(0.7f);
            yield return Capture("02b-ready-frame-b");
            var secondFrame = lastCaptured;
            var changed = CountChangedPixels(firstFrame, secondFrame);
            Debug.Log("Day1VisualVerification character-region changed pixels=" + changed);
            Assert.That(changed, Is.GreaterThan(2000),
                "the character region did not change between two captures 0.7s " +
                "apart, so the frame playback is not reaching the screen");
            UnityEngine.Object.Destroy(firstFrame);
            UnityEngine.Object.Destroy(secondFrame);
            lastCaptured = null;

            // Observation
            view.ObserveButton.onClick.Invoke();
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Observation));
            StringAssert.Contains("观察记录", view.DialogueText.text);
            yield return Capture("03-observation");
            view.AdvanceButton.onClick.Invoke();

            // Conversation -> choices
            view.ConversationButton.onClick.Invoke();
            Assert.That(framePresenter.CurrentCue, Is.EqualTo("soyo_thinking01"),
                "Conversation must cue the Listen gesture group");
            for (var index = 0; index < 3; index++)
            {
                view.AdvanceButton.onClick.Invoke();
            }

            Assert.That(view.ChoicesPanel.activeSelf, Is.True);
            StringAssert.Contains("保存", view.ChoiceButtons[0]
                .GetComponentInChildren<Text>().text);
            yield return Capture("04-conversation-choices");

            view.ChoiceButtons[0].onClick.Invoke();
            StringAssert.StartsWith("回应\n", view.DialogueText.text);
            Assert.That(view.DialogueProgressText.text, Is.Empty);
            yield return Capture("04a-choice-locked-response");

            view.BrewButton.onClick.Invoke();
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));
            Assert.That(view.TeaPanel.activeSelf, Is.True);
            Assert.That(framePresenter.CurrentCue, Is.EqualTo("soyo_odoodo01"),
                "Brewing must cue the Pressure gesture group");
            yield return Capture("05-brewing-panel");

            // Stage 2: the preview line must recompute from a clicked tier, and
            // the ideal 30s steep has to carry the run to grade A so the feedback
            // shot shows the substituted body.
            GameObject.Find("Steep:30").GetComponent<Button>().onClick.Invoke();
            StringAssert.StartsWith("平衡水温、轻浸泡。", view.TeaPreviewText.text);
            yield return Capture("05b-brewing-preview-light-steep");

            // Stage 3: one stepper click moves the value off the anchor grid, which the
            // three preset buttons could never express. 81°C still sits inside the
            // teaProfile.ideal window, so the feedback shot below keeps grade A.
            view.TemperatureRaiseButton.onClick.Invoke();
            Assert.That(view.SelectedTemperature, Is.EqualTo(81));
            Assert.That(view.TemperatureValueText.text, Is.EqualTo("81°C"));
            Assert.That(
                view.TeaPreviewText.text,
                Does.StartWith("平衡·浓烈水温、轻浸泡。"),
                "the preview must name the interval the fine-adjusted value falls in");
            Assert.That(
                System.Array.Exists(
                    new[] { "Temperature:70", "Temperature:80", "Temperature:90" },
                    id => GameObject.Find(id).GetComponentInChildren<Text>().text
                        .EndsWith("✓", StringComparison.Ordinal)),
                Is.False,
                "no preset may claim the value the stepper produced");
            yield return Capture("05c-brewing-stepper-off-anchor");

            // Brew -> Feedback
            GameObject.Find("BrewConfirm").GetComponent<Button>().onClick.Invoke();
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(bootstrap.Flow.Snapshot.Grade, Is.EqualTo("A"));
            Assert.That(view.FeedbackGradeText.text, Is.EqualTo("评级 A"));
            Assert.That(view.FeedbackTitleText.text, Is.EqualTo("异稿没有互相覆盖"));
            Assert.That(
                view.FeedbackBodyText.text,
                Does.StartWith("白茶托住桂花的轻香。"));
            yield return Capture("06-feedback");

            // Departure -> DayComplete -> Backroom
            GameObject.Find("ContinueButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(framePresenter.CurrentCue, Is.EqualTo("soyo_bye01"),
                "Departure must cue the Resolve gesture group");
            for (var index = 0; index < 2; index++)
            {
                view.AdvanceButton.onClick.Invoke();
            }

            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));
            StringAssert.Contains("旁白", view.DialogueText.text);
            view.AdvanceButton.onClick.Invoke();
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
            yield return Capture("07-backroom");

            // Stage 3: an invalid operation has to leave a visible trace. The web demo
            // answers the empty journal with a toast (main_extended.js:1094-1098).
            view.JournalInput.text = "   ";
            view.SaveJournalButton.onClick.Invoke();
            Assert.That(view.NoticeVisible, Is.True);
            Assert.That(view.NoticeText.text, Is.EqualTo("手账内容不能为空。"));
            Assert.That(bootstrap.Flow.Snapshot.JournalSaved, Is.False);
            yield return Capture("07a-invalid-journal-toast");
            view.HideNotice();

            // Stage 7 frame 07b: the shelf behind the backroom door. The press is the test -
            // Day1View only reports CabinetOpenRequested and Day1Bootstrap answers it with the
            // cards from the catalog and the snapshot, so no EditMode case covers this round trip.
            // The three counts are the same reading the web gives for the same content
            // (tmp/day1-stage7-tea-cabinet-20260922/web-cabinet-geometry-stage7.json: 普通配方 2,
            // 1 自制), and the day's own cup is the first card.
            view.BackroomCabinetButton.onClick.Invoke();
            Assert.That(view.CabinetVisible, Is.True,
                "the backroom door did not put the shelf up.");
            Assert.That(view.CabinetEntry, Is.EqualTo(Day1CabinetEntry.Backroom));
            Assert.That(view.CabinetCards.Count, Is.EqualTo(3));
            Assert.That(view.CabinetSummaryText.text, Is.EqualTo("普通配方 2"));
            Assert.That(view.CabinetHotspotStatusText.text, Is.EqualTo("2 配方 · 1 自制"));

            // The daily marker is the backroom page's own (main_extended.js:1025), and it is a
            // string the view adds, so read it off the first card rather than off a constant.
            var backroomFirstTitle = CabinetCardTitle(view, 0);
            Assert.That(backroomFirstTitle, Does.StartWith("Day 1 · "));
            Assert.That(backroomFirstTitle, Does.Contain(Day1View.CabinetDailySuffix));
            yield return Capture("07b-cabinet-backroom");

            // The shelf's own exit. The web's cabinetPanel ships no exit node at all
            // (index.html:250-253, and re-measured this batch by probe: zero buttons inside), so
            // this button is this build's addition - and closing it must leave the page it was
            // opened from standing.
            view.CabinetBackButton.onClick.Invoke();
            Assert.That(view.CabinetVisible, Is.False);
            Assert.That(view.BackroomPanel.activeSelf, Is.True);

            // Journal -> SliceComplete
            view.JournalInput.text = "今天选择保留差异。";
            view.SaveJournalButton.onClick.Invoke();
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
            yield return Capture("08-slice-complete");

            // Stage 7 frame 09: the same shelf behind the other door, on the same save. Going
            // there through the topbar is also what proves the panel cannot leak across a page
            // change - a shelf still wearing the backroom's heading would show up here as the
            // wrong title and the wrong summary line.
            view.TopMenuButton.onClick.Invoke();
            Assert.That(view.MenuVisible, Is.True,
                "the topbar's 返回主菜单 did not take the day down and the door up.");
            view.MenuCabinetButton.onClick.Invoke();
            Assert.That(view.CabinetVisible, Is.True,
                "the menu door did not put the shelf up.");
            Assert.That(view.CabinetEntry, Is.EqualTo(Day1CabinetEntry.Menu));
            Assert.That(
                view.CabinetSummaryText.text,
                Is.EqualTo("普通配方 2 · 自制配方 1"));
            var menuFirstTitle = CabinetCardTitle(view, 0);
            Assert.That(menuFirstTitle, Does.StartWith("Day 1 · "));
            Assert.That(
                menuFirstTitle,
                Does.Not.Contain(Day1View.CabinetDailySuffix),
                "renderMenuCabinet never passes the daily flag (main_extended.js:379), so the "
                + "menu page must not wear it while the backroom page does.");
            yield return Capture("09-cabinet-from-menu");

            view.CabinetBackButton.onClick.Invoke();
            Assert.That(view.CabinetVisible, Is.False);
            Assert.That(view.MenuVisible, Is.True,
                "the shelf's own back button took the door down with it.");

            // Stage 10 frame st-done: the same recap, on the same save the day has now graded
            // (Snapshot.Grade=="A" back at frame 06). This is the other half of the two-state
            // reading the EditMode presenter resolves but no canvas-only case can photograph: the
            // row has flipped out of the web's fallback strings onto day1.json's own recap text and
            // to full opacity. Read the expected body off the content, not a literal, so this frame
            // proves the page is wired to the same backroom.recap the feedback shot already trusts.
            view.MenuStoryButton.onClick.Invoke();
            Assert.That(view.StoryVisible, Is.True,
                "the recap card reported its press but no page came up.");
            Assert.That(view.StoryRows.Count, Is.EqualTo(1));
            Assert.That(
                StoryRowText(view, "StoryEntryBody"),
                Is.Not.EqualTo(Day1StoryRecap.LockedBodyText),
                "a graded night must no longer print the fallback paragraph.");
            Assert.That(
                StoryRowText(view, "StoryEntryClue"),
                Is.Not.EqualTo(Day1StoryRecap.LockedClueText),
                "a graded night must no longer print the fallback clue line.");
            Assert.That(
                StoryRowText(view, "StoryEntryBody"),
                Is.EqualTo(bootstrap.Content.backroom.recap),
                "the unlocked row must print day1.json's own recap verbatim.");
            Assert.That(
                view.StoryRows[0].GetComponent<CanvasGroup>().alpha,
                Is.EqualTo(1f),
                "the completed row is the web's .story-entry.completed at opacity 1.");
            yield return Capture("st-done-story-recap-unlocked-from-menu");

            view.StoryBackButton.onClick.Invoke();
            Assert.That(view.StoryVisible, Is.False);
            Assert.That(view.MenuVisible, Is.True,
                "the recap's own 返回 took the door down with it.");
        }

        /// <summary>
        /// One text node of the single recap row, read off the rebuilt hierarchy exactly the way
        /// <see cref="CabinetCardTitle"/> reads a shelf card: the string on the node is the string
        /// the player sees, which is the whole point of a screenshot suite.
        /// </summary>
        private static string StoryRowText(Day1View view, string childName)
        {
            var row = view.StoryRows[0];
            Assert.That(row, Is.Not.Null, "the recap has no row to read.");
            var child = row.transform.Find(childName);
            Assert.That(child, Is.Not.Null, "no " + childName + " under the recap row.");
            return child.GetComponent<Text>().text;
        }

        /// <summary>
        /// The title Text of one shelf card, read off the rebuilt row. The node name is the
        /// web's own order made concrete (<c>renderRecipeCard</c>'s <c>&lt;h4&gt;</c>,
        /// main_extended.js:1011), and reading it out of the hierarchy rather than off
        /// <c>Day1Cabinet</c>'s data is the point: it is the string the player would see.
        /// </summary>
        private static string CabinetCardTitle(Day1View view, int index)
        {
            var card = view.CabinetCards[index];
            Assert.That(card, Is.Not.Null, "the shelf row has no card at " + index + ".");
            var title = card.transform.Find("RecipeTitle");
            Assert.That(title, Is.Not.Null, "no RecipeTitle under " + card.name + ".");
            return title.GetComponent<Text>().text;
        }

        /// <summary>
        /// The flow always starts from the phase stored in the persistent save,
        /// so a second run would open mid-story and the phase assertions below
        /// would fail. Archive, then remove, so every run is reproducible. The D6
        /// quarantine copy goes the same way: one run's leftover must not be read
        /// as the next run's result.
        /// </summary>
        private static string SaveDir()
        {
            return Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath, Environment.GetCommandLineArgs());
        }

        private static void ResetSave()
        {
            var saveDir = SaveDir();
            var savePath = Path.Combine(
                saveDir, "neon-teahouse-day1-save.json");
            foreach (var path in Directory.GetFiles(
                         saveDir, "neon-teahouse-day1-save*.bad.json"))
            {
                File.Delete(path);
                Debug.Log("Day1VisualVerification: removed a leftover bad copy at " + path);
            }

            if (!File.Exists(savePath))
            {
                Debug.Log("Day1VisualVerification: no save to reset at " + savePath);
                return;
            }

            Directory.CreateDirectory(SaveArchiveDir);
            var archive = Path.Combine(
                SaveArchiveDir,
                "pre-run-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-save.json");
            File.Copy(savePath, archive, true);
            File.Delete(savePath);
            Debug.Log("Day1VisualVerification: archived the previous save to " + archive);
        }

        private IEnumerator Capture(string name)
        {
            // ScreenCapture.CaptureScreenshot depends on the Game View, which
            // does not exist under batchmode -runTests, so capture via a
            // RenderTexture instead and write the PNG synchronously.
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
            // Cubism assigns each drawable a runtime sortingOrder (0..N via
            // CubismRenderer.ApplySorting), which would draw the model over
            // the UI inside the camera render. The real game canvas is
            // Overlay (drawn after all cameras), so mirror that by sorting
            // the canvas above every drawable for the capture only.
            canvas.sortingOrder = short.MaxValue;

            // Evidence fidelity: uGUI bakes a Text at fontSize * canvas.scaleFactor,
            // and batchmode's screen is a fixed 640x480 while this canvas uses
            // ScaleWithScreenSize with a 1920x1080 reference — measured scaleFactor
            // 0.3849, so a 36px size bakes a 13.86px glyph bitmap that the
            // 1920x1080 capture render then magnifies ~2.6x. On a Bilinear Alpha8
            // dynamic atlas that resample is exactly the "重影" reported on
            // 2026-09-21: measured with this file's census, forcing a re-generation
            // under 0.3849 turns the chapter line from binary (ramp 0, 15/15 shots)
            // to ramp 5569. Pin the canvas to 1:1 for the capture and rebuild every
            // mesh under it, so the figure shows the pixel grid a player at
            // 1920x1080 actually gets.
            var scaler = canvas.GetComponent<CanvasScaler>();
            var prevScalerEnabled = scaler == null || scaler.enabled;
            var prevScaleFactor = canvas.scaleFactor;
            if (scaler != null)
            {
                scaler.enabled = false;
            }

            canvas.scaleFactor = 1f;
            foreach (var text in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(
                UnityEngine.FindObjectsInactive.Include))
            {
                text.SetAllDirty();
            }

            Canvas.ForceUpdateCanvases();

            var rt = new RenderTexture(1920, 1080, 24);
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prevActive;

            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCamera;
            canvas.planeDistance = prevPlane;
            canvas.sortingOrder = prevOrder;

            // Undo the 1:1 pin and rebuild the meshes under the canvas' own scale,
            // so nothing about the capture leaks into the frames the other
            // assertions in this run still have to observe.
            canvas.scaleFactor = prevScaleFactor;
            if (scaler != null)
            {
                scaler.enabled = prevScalerEnabled;
            }

            foreach (var text in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(
                UnityEngine.FindObjectsInactive.Include))
            {
                text.SetAllDirty();
            }

            Canvas.ForceUpdateCanvases();

            var png = tex.EncodeToPNG();
            UnityEngine.Object.Destroy(rt);

            var path = Path.Combine(ShotDir, name + ".png");
            File.WriteAllBytes(path, png);
            Assert.That(File.Exists(path), Is.True, "Screenshot not written: " + path);
            Debug.Log("Day1VisualVerification captured " + path);
            lastCaptured = tex;
            capturedTextures.Add(tex);
        }

        /// <summary>
        /// Count pixels that differ inside the character region between two
        /// captures. ReadPixels returns bottom-up rows, so the region is flipped
        /// from the top-down measurement once here.
        /// </summary>
        private static int CountChangedPixels(Texture2D a, Texture2D b)
        {
            var dataA = a.GetPixels32();
            var dataB = b.GetPixels32();
            var width = a.width;
            var height = a.height;
            var topRow = height - CharacterRegionYTop - CharacterRegionHeight;
            var changed = 0;

            for (var row = topRow; row < topRow + CharacterRegionHeight; row++)
            {
                for (var column = CharacterRegionX;
                     column < CharacterRegionX + CharacterRegionWidth;
                     column++)
                {
                    var index = row * width + column;
                    var pa = dataA[index];
                    var pb = dataB[index];
                    if (Math.Abs(pa.r - pb.r) > 6 ||
                        Math.Abs(pa.g - pb.g) > 6 ||
                        Math.Abs(pa.b - pb.b) > 6)
                    {
                        changed++;
                    }
                }
            }

            return changed;
        }
    }
}
