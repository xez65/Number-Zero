// Stage 12 task 21b's missing leg: the night transition driven inside the shipped scene.
//
// DayNightContentResolverTests and DayNightBootstrapTests already cover the pure resolver, the
// advance policy and a candidate transaction against a bootstrap the test assembled itself. What
// neither can answer is the claim the row makes to a player: that pressing the 经营 row of the real
// 后室 screen, in the real Day 1 scene, with the real Day 1 imagery on screen, reaches
// Day1Bootstrap's subscription and publishes the next night. So every case below loads
// Scenes/Day1VerticalSlice.unity, takes the live Day1Bootstrap and Day1View it builds, and presses
// real Button.onClick()s - including bootstrap.View.GateButton.onClick.Invoke().
//
// The later nights are the deployed Data/day2.json, Data/day3.json and Data/day4.json files. The
// test loads those files into the bootstrap's positional slots so the transition proves the same
// incoming gate and content that the shipped build resolves, including each night’s formal art paths.
//
// Save-slot rules, because this machine carries a real player slot:
//
//   * the two shared names (Day1SaveSlots.LegacyFileName and CampaignFileName under
//     Application.persistentDataPath) are measured in SetUp. While either of them exists every case
//     here is skipped: the shipped boot would restore that day instead of the fresh night one this
//     suite plays through, so nothing below could be believed about a night it did not play, and a
//     press that clears a session must never be the thing that touches a save it did not make.
//     Nothing is deleted, moved, backed up or overwritten on that path.
//   * as soon as the boot is in hand the session is re-bound to this case's own Guid-named pair
//     through the same private members Awake read them from (saveFileName, legacySavePath,
//     campaignSavePath) plus the store built on those paths, so no write and no clear after that
//     point can reach a shared name. saveFileName is consumed inside Awake, so the boot's own D4
//     opening write is the one line this suite cannot move off the legacy name; TearDown puts the
//     directory back as it measured it, which is also why the next case still boots on an empty slot
//     instead of reading a save the previous case's boot made.
//   * no case presses 清除本地存档 or 重置: both end in SceneManager.LoadScene, i.e. a fresh Awake
//     against the baked shared names, which is the one thing this file must not do. The
//     SceneManager-driven clears are Day1ClearSavePlayModeTests' subject, on slots it owns.
//
// Logs: an expectation is registered before the press that prints it and expectations are in print
// order. The play-through is deliberately run with autosave off so the only production writes this
// suite has to account for are the ones it names. Two diagnostics stay unregistered because they are
// the shipped boot's own and machine-conditional rather than case-conditional: the presenter chain's
// build report (silent whenever the sequence-frame bake owns the screen) and the Cubism alpha2
// visibility repair that Day1Bootstrap.FixCubismRendererVisibilityAsync prints from a 2.5 s timer,
// which cannot be ordered against a press.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NeonTeahouse.Audio;
using NeonTeahouse.Content;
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
    public sealed class DayNightTransitionPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        private const BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly string ShotDir = Day1EvidencePaths.Dir(
            "shots",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage12-night-transition-20261002/shots");

        /// <summary>
        /// Day1Flow's own default rejection sentence, which is what the gate press gets while the
        /// night is still open, and what Day1Bootstrap puts on the notice bar.
        /// </summary>
        private const string FlowDefaultRejection = "当前操作不被允许。";

        private const string JournalLine = "今天选择保留差异。";

        private const string DraftLine = "未提交的隔夜草稿";

        private const string SavedLinePrefix = "Day1Bootstrap saved at phase ";

        private const int NightOne = 1;

        private readonly List<LogType> unexpectedLogs = new List<LogType>();
        private readonly List<string> saveWriteLines = new List<string>();
        private readonly List<Object> ownedAssets = new List<Object>();

        private TextAsset[] formalNightAssets;
        private Day1Content[] formalNights;

        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Canvas rootCanvas;
        private string ownLegacyPath;
        private string ownCampaignPath;
        private bool sharedLegacyAtStart;
        private bool sharedCampaignAtStart;

        private string screenFeedbackGrade;
        private string screenFeedbackTitle;
        private Sprite evidenceSpriteAtBoot;
        private Sprite journalSpriteAtBoot;

        [SetUp]
        public void SetUp()
        {
            unexpectedLogs.Clear();
            saveWriteLines.Clear();
            Application.logMessageReceived += OnLogMessageReceived;
            if (IsIsolatedSaveDirectory())
            {
                CleanIsolatedSaveDir();
            }
            sharedLegacyAtStart = File.Exists(SharedSlotPath(Day1SaveSlots.LegacyFileName));
            sharedCampaignAtStart = File.Exists(SharedSlotPath(Day1SaveSlots.CampaignFileName));
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
            DeleteOwnSessionFiles();
            RestoreSharedSlotsToWhatWasMeasured();
            if (IsIsolatedSaveDirectory())
            {
                CleanIsolatedSaveDir();
            }
            foreach (var asset in ownedAssets)
            {
                if (asset != null)
                {
                    Object.Destroy(asset);
                }
            }

            ownedAssets.Clear();
            formalNightAssets = null;
            formalNights = null;
        }

        /// <summary>
        /// The subscription this whole file exists to prove, on the boot a player gets: the shipped
        /// scene's bootstrap listens to the view's own gate event, and the shipped Day 1 content
        /// declares no gate of its own. The next night's incoming gate may already be prepared, but
        /// the row is not visible while the Intro screen keeps the backroom closed.
        /// </summary>
        [UnityTest]
        public IEnumerator ShippedScene_BootsWithTheGateEventSubscribedAndNoGateRowOnScreen()
        {
            SkipUnlessSharedSlotsAreFree();
            yield return BootIntoAFreshNight();

            var wired = 0;
            foreach (Delegate subscriber in EventSubscribers("GateAdvanceRequested"))
            {
                if (ReferenceEquals(subscriber.Target, bootstrap))
                {
                    wired++;
                }
            }

            Assert.That(
                wired,
                Is.EqualTo(1),
                "the live bootstrap must hold exactly one subscription to the view's gate event.");
            Assert.That(
                bootstrap.Content.gate,
                Is.Null,
                "Data/day1.json declares no gate block, so the mechanism has to stay hidden on the " +
                "shipped first night rather than show a row nobody wrote.");
            Assert.That(view.GateButton, Is.Not.Null);
            Assert.That(view.GateRowObject, Is.Not.Null);
            Assert.That(view.GateRowObject.activeInHierarchy, Is.False,
                "the incoming gate may be prepared under the backroom, but it is not visible during opening narrative.");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The real chain, end to end: the opening clicked through, 观察, 交谈 and a response, 泡茶,
        /// 继续, the send-off, the 后室 and its 手账, and then the 经营 row of the screen the player is
        /// actually looking at. The incoming night has to arrive with its own numbers and its own
        /// first line on screen, the closed night recorded under its own title and recipe, the
        /// campaign's memory intact, one write on disk and 已保存 in the topbar.
        /// </summary>
        [UnityTest]
        public IEnumerator GateButton_OnTheLiveSliceCompleteScreen_PublishesNightTwoAndWritesOnce()
        {
            SkipUnlessSharedSlotsAreFree();
            yield return BootIntoAFreshNight();
            DeployFormalNights();
            yield return SetAutoSaveThroughThePanel(false);

            yield return PlayNightThroughRealButtons();
            var nightOne = ReadNight(NightOne);
            StringAssert.StartsWith("评级 ", screenFeedbackGrade);
            Assert.That(screenFeedbackTitle, Is.Not.Empty);
            yield return SaveJournalThroughTheRealButton();
            AssertGateRowOnScreen(formalNights[0]);
            yield return Capture("01-night-one-gate-rest-row");

            yield return SetAutoSaveThroughThePanel(true);

            var outgoingFlow = bootstrap.Flow;
            var outgoingContent = bootstrap.Content;
            var before = bootstrap.Flow.Snapshot;

            var diskBefore = ReadOwnSessionSave();
            Assert.That(diskBefore.Day, Is.EqualTo(NightOne));
            Assert.That(diskBefore.Phase, Is.EqualTo(Day1Phase.SliceComplete));

            var writesBefore = saveWriteLines.Count;
            LogAssert.Expect(LogType.Log, SavedLineFor(Day1Phase.Narrative));
            InvokeGatePress();
            yield return Day1Walkthrough.WaitSettled(view);
            var nightTwoStartedCinematic =
                (bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking) ||
                bootstrap.Flow.Snapshot.unlockedCinematics.Count > before.unlockedCinematics.Count;
            var expectedWrites = nightTwoStartedCinematic ? 2 : 1;
            Assert.That(
                saveWriteLines.Count - writesBefore,
                Is.EqualTo(expectedWrites),
                "autosave is on, so publishing Night 2 writes the transition (plus one cinematic checkpoint when Night 2 opens a cinematic).");

            var nightTwo = ReadNight(2);
            AssertFormalNight(nightTwo, formalNights[0]);
            var after = AssertNightPublished(
                outgoingFlow,
                outgoingContent,
                before,
                nightOne,
                nightTwo);
            Assert.That(view.SaveState, Is.EqualTo(Day1SaveState.Saved));
            Assert.That(view.SaveStateText.text, Is.EqualTo(Day1View.SaveStateSavedText));

            var diskAfter = ReadOwnSessionSave();
            Assert.That(diskAfter.Day, Is.EqualTo(2));
            Assert.That(diskAfter.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(
                diskAfter.CompletedNights.Count,
                Is.EqualTo(1),
                "the write the press made has to carry the night it closed, not only the new one.");
            Assert.That(diskAfter.Trust, Is.EqualTo(after.Trust));
            Assert.That(diskAfter.Stress, Is.EqualTo(after.Stress));
            Assert.That(diskAfter.Nostalgia, Is.EqualTo(after.Nostalgia));
            Assert.That(diskAfter.JournalSaved, Is.False);
            Assert.That(diskAfter.Schema, Is.EqualTo(after.Schema));
            Assert.That(
                diskAfter.CampaignSchema,
                Is.EqualTo(Day1SaveSlots.CampaignSchemaVersion),
                "the autosave-on write is the moment this session becomes a campaign, so the marker " +
                "has to be on disk and not only in memory.");
            Assert.That(
                diskAfter.CompletedNights[0].Title,
                Is.EqualTo(nightOne.Title),
                "the record on disk has to name the day the player actually played.");
            Assert.That(
                File.Exists(ownCampaignPath),
                Is.True,
                "a snapshot that has committed a night is a campaign snapshot, so the copy leg " +
                "belongs to this write as well.");

            yield return Capture("02-night-two-arrival");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The same door a second time, which is the point of the row: the rest frame is not a one-off
        /// between the tutorial day and the rest of the game, and it is night two's own content the
        /// second press closes. Autosave stays off for the whole case, so neither press may reach the
        /// disk and the topbar has to say why twice.
        /// </summary>
        [UnityTest]
        public IEnumerator GateButton_FromNightTwoToNightThree_RepeatsTheRestFrameAndWritesNothing()
        {
            SkipUnlessSharedSlotsAreFree();
            yield return BootIntoAFreshNight();
            DeployFormalNights();
            yield return SetAutoSaveThroughThePanel(false);

            yield return PlayNightThroughRealButtons();
            var nightOne = ReadNight(NightOne);
            yield return SaveJournalThroughTheRealButton();
            var firstOutgoingFlow = bootstrap.Flow;
            var firstOutgoingContent = bootstrap.Content;
            var firstBefore = bootstrap.Flow.Snapshot;
            var writesBeforeFirstPress = saveWriteLines.Count;
            InvokeGatePress();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(
                saveWriteLines.Count - writesBeforeFirstPress,
                Is.Zero,
                "with autosave off the published night is what the web's saveGame() early return " +
                "makes it: nothing reaches the disk.");
            var nightTwo = ReadNight(2);
            AssertFormalNight(nightTwo, formalNights[0]);
            AssertNightPublished(
                firstOutgoingFlow,
                firstOutgoingContent,
                firstBefore,
                nightOne,
                nightTwo);
            Assert.That(
                view.SaveStateText.text,
                Is.EqualTo(Day1View.SaveStateAutoSaveOffText),
                "the suppression has to be readable in the topbar after the press, not only missing " +
                "from the disk.");


            yield return PlayNightThroughRealButtons();
            StringAssert.StartsWith("评级 ", screenFeedbackGrade);
            Assert.That(screenFeedbackTitle, Is.Not.Empty);
            yield return SaveJournalThroughTheRealButton();
            AssertGateRowOnScreen(formalNights[1]);
            yield return Capture("03-night-two-gate-rest-row");

            var secondOutgoingFlow = bootstrap.Flow;
            var secondOutgoingContent = bootstrap.Content;
            var secondBefore = bootstrap.Flow.Snapshot;
            Assert.That(secondBefore.Day, Is.EqualTo(2));
            var nightTwoReading = ReadNight(2);
            AssertFormalNight(nightTwoReading, formalNights[0]);

            var diskBeforeSecondPress = File.ReadAllBytes(ownLegacyPath);
            var writesBeforeSecondPress = saveWriteLines.Count;
            InvokeGatePress();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(
                saveWriteLines.Count - writesBeforeSecondPress,
                Is.Zero);
            Assert.That(
                File.ReadAllBytes(ownLegacyPath),
                Is.EqualTo(diskBeforeSecondPress),
                "not one byte of this case's own slot may move while autosave is off.");

            var nightThree = ReadNight(3);
            AssertFormalNight(nightThree, formalNights[1]);
            var after = AssertNightPublished(
                secondOutgoingFlow,
                secondOutgoingContent,
                secondBefore,
                nightTwoReading,
                nightThree);
            Assert.That(after.CompletedNights.Count, Is.EqualTo(2));
            Assert.That(after.CompletedNights[0].Day, Is.EqualTo(NightOne));
            Assert.That(after.CompletedNights[0].Title, Is.EqualTo(nightOne.Title));
            Assert.That(after.CompletedNights[1].Day, Is.EqualTo(2));
            Assert.That(after.CompletedNights[1].Title, Is.EqualTo(nightTwoReading.Title));
            Assert.That(
                after.CompletedNights[1].UnlockedRecipe,
                Is.EqualTo(nightTwoReading.UnlockedRecipe));
            Assert.That(after.CompletedNights[1].Grade, Is.EqualTo(secondBefore.Grade));
            Assert.That(view.SaveState, Is.EqualTo(Day1SaveState.AutoSaveOff));

            var diskOnSecondHop = ReadOwnSessionSave();
            Assert.That(
                diskOnSecondHop.Day,
                Is.EqualTo(NightOne),
                "the only two writes this case earned - 开始新游戏's opening snapshot and the " +
                "switch's own forced commit - were both night one at Intro, and two suppressed " +
                "presses must not have moved either of them.");
            Assert.That(diskOnSecondHop.Phase, Is.EqualTo(Day1Phase.Narrative));

            yield return Capture("04-night-three-arrival");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The other door out of a later night: 开始新游戏 answers to the cached first night rather
        /// than to whatever night is playing, and it takes the settings back to the defaults with it.
        /// Two switches are moved off those defaults first, so "default settings" is a difference and
        /// not a tautology, and the slot this press clears is this case's own Guid-named pair.
        /// </summary>
        [UnityTest]
        public IEnumerator NewGameButton_FromNightTwo_ReturnsTheCachedFirstNightWithDefaultSettings()
        {
            SkipUnlessSharedSlotsAreFree();
            yield return BootIntoAFreshNight();
            DeployFormalNights();
            yield return SetAutoSaveThroughThePanel(false);

            yield return PlayNightThroughRealButtons();
            var nightOne = ReadNight(NightOne);
            yield return SaveJournalThroughTheRealButton();
            var cachedContent = bootstrap.Content;
            var outgoingFlow = bootstrap.Flow;
            var before = bootstrap.Flow.Snapshot;
            InvokeGatePress();
            yield return Day1Walkthrough.WaitSettled(view);
            var nightTwo = ReadNight(2);
            AssertFormalNight(nightTwo, formalNights[0]);
            AssertNightPublished(
                outgoingFlow,
                cachedContent,
                before,
                nightOne,
                nightTwo);
            Assert.That(bootstrap.Content, Is.Not.SameAs(cachedContent));

            yield return Day1Walkthrough.SkipBlockingCinematics(view, bootstrap);
            yield return MoveSettingsAwayFromTheDefaults();

            view.TopMenuButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            LogAssert.Expect(LogType.Log, SavedLineFor(Day1Phase.Narrative));
            view.NewGameButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);

            var after = bootstrap.Flow.Snapshot;
            Assert.That(
                bootstrap.Content,
                Is.SameAs(cachedContent),
                "开始新游戏 goes back to the first night, so it must hand back the very content " +
                "instance the boot read - not a re-parse, and not night two's.");
            Assert.That(bootstrap.Flow, Is.Not.SameAs(outgoingFlow));
            Assert.That(after.Day, Is.EqualTo(NightOne));
            Assert.That(after.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(after.CompletedNights, Is.Empty);
            Assert.That(after.facts, Is.Empty);
            Assert.That(after.MemoryProgress, Is.Zero);
            Assert.That(after.Understanding, Is.Zero);
            Assert.That(after.Trust, Is.EqualTo(nightOne.Trust));
            Assert.That(after.Stress, Is.EqualTo(nightOne.Stress));
            Assert.That(after.Nostalgia, Is.EqualTo(nightOne.Nostalgia));
            Assert.That(
                after.Settings.SameAs(new Day1Settings()),
                Is.True,
                "a new day starts from the defaults, which is the difference between this row and " +
                "the topbar 主菜单, whose whole claim is that the session is untouched.");
            Assert.That(
                view.CurrentSettings.SameAs(new Day1Settings()),
                Is.True,
                "the controls have to describe the day the player is now in.");
            Assert.That(view.TipsVisible, Is.False);
            if (!HasProductionAudio())
            {
                Assert.That(
                    bootstrap.AmbienceSource.volume,
                    Is.EqualTo(Day1Settings.DefaultVolume).Within(0.0001f));
            }
            Assert.That(view.JournalInput.text, Is.Empty);
            Assert.That(view.MenuVisible, Is.False);
            var firstNewGameNode = bootstrap.Content.narrative != null
                ? NarrativeSequencePlayer.Current(bootstrap.Content, after)
                : null;
            Assert.That(
                view.SceneTitleText.text,
                Is.EqualTo(firstNewGameNode != null
                    ? NarrativePresentation.Title(firstNewGameNode.title) ?? nightOne.Title
                    : nightOne.Title));

            var stored = ReadOwnSessionSave();
            Assert.That(stored.Day, Is.EqualTo(NightOne));
            Assert.That(stored.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(stored.Settings.Tips, Is.True);
            Assert.That(stored.Settings.VolumeForAudio, Is.EqualTo(Day1Settings.DefaultVolume));
            Assert.That(
                File.Exists(ownCampaignPath),
                Is.False,
                "the campaign copy is owed to a snapshot that has committed a night, and this one " +
                "has just been reset to the first night.");
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The shipped state of this build, said out loud: the row is on screen and pressable, the
        /// night is closed, and no slot stands behind it. The resolver's own sentence has to reach the
        /// notice bar, and nothing may be published or written.
        /// </summary>
        [UnityTest]
        public IEnumerator GateButton_WithNoSlotDeployedForNightTwo_RefusesAndKeepsNightOneOnline()
        {
            SkipUnlessSharedSlotsAreFree();
            yield return BootIntoAFreshNight();
            DeployFormalNights();
            yield return SetAutoSaveThroughThePanel(false);

            yield return PlayNightThroughRealButtons();
            yield return SaveJournalThroughTheRealButton();
            AssertGateRowOnScreen(formalNights[0]);
            SetField(bootstrap, "nightJson", new[]
            {
                (TextAsset)null,
                formalNightAssets[1],
                formalNightAssets[2]
            });

            var onlineFlow = bootstrap.Flow;
            var onlineContent = bootstrap.Content;
            var before = JsonUtility.ToJson(bootstrap.Flow.Snapshot);
            var diskBefore = File.ReadAllBytes(ownLegacyPath);
            var writesBefore = saveWriteLines.Count;
            LogAssert.Expect(LogType.Warning, new Regex(
                @"(?i)^Day1 command rejected: night 2: [^\r\n]*slot[^\r\n]*$"));

            InvokeGatePress();

            Assert.That(view.NoticeVisible, Is.True);
            Assert.That(view.NoticeText.text, Is.EqualTo(FlowDefaultRejection));
            Assert.That(saveWriteLines.Count - writesBefore, Is.Zero);
            Assert.That(File.ReadAllBytes(ownLegacyPath), Is.EqualTo(diskBefore));
            Assert.That(bootstrap.Flow, Is.SameAs(onlineFlow));
            Assert.That(bootstrap.Content, Is.SameAs(onlineContent));
            Assert.That(JsonUtility.ToJson(bootstrap.Flow.Snapshot), Is.EqualTo(before));
            Assert.That(view.JournalInput.text, Is.EqualTo(JournalLine));
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The row is up before the night is closed, and pressing it then is the flow's question and
        /// not the policy's: the bootstrap must not decide a night is over because a button was
        /// clicked. The unsaved draft and the session stay where they are.
        /// </summary>
        [UnityTest]
        public IEnumerator GateButton_WhileTheJournalDraftIsUnsent_RejectsAndKeepsTheBackroomOpen()
        {
            SkipUnlessSharedSlotsAreFree();
            yield return BootIntoAFreshNight();
            DeployFormalNights();
            yield return SetAutoSaveThroughThePanel(false);

            yield return PlayNightThroughRealButtons();
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
            Assert.That(bootstrap.Flow.Snapshot.JournalSaved, Is.False);
            if (view.BackroomHubVisible && view.BackroomJournalButton != null)
            {
                view.BackroomJournalButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }
            AssertGateRowOnScreen(formalNights[0]);
            view.JournalInput.text = DraftLine;

            var onlineFlow = bootstrap.Flow;
            var onlineContent = bootstrap.Content;
            var before = JsonUtility.ToJson(bootstrap.Flow.Snapshot);
            var writesBefore = saveWriteLines.Count;
            LogAssert.Expect(LogType.Warning, "Day1 command rejected: " + FlowDefaultRejection);

            view.GateButton.onClick.Invoke();

            Assert.That(view.NoticeVisible, Is.True);
            Assert.That(view.NoticeText.text, Is.EqualTo(FlowDefaultRejection));
            Assert.That(saveWriteLines.Count - writesBefore, Is.Zero);
            Assert.That(bootstrap.Flow, Is.SameAs(onlineFlow));
            Assert.That(bootstrap.Content, Is.SameAs(onlineContent));
            Assert.That(JsonUtility.ToJson(bootstrap.Flow.Snapshot), Is.EqualTo(before));
            Assert.That(
                view.JournalInput.text,
                Is.EqualTo(DraftLine),
                "a refused press must not swallow what the player had typed.");
            Assert.That(view.BackroomPanel.activeSelf, Is.True);
            AssertNoUnexpectedErrors();
        }

        /// <summary>
        /// The save-slot door, measured before anything is touched: while either shared slot holds a
        /// file the shipped boot would read, every case below would be about somebody else's night,
        /// and the safe answer is to run none of them.
        /// </summary>
        private void SkipUnlessSharedSlotsAreFree()
        {
            if (!sharedLegacyAtStart && !sharedCampaignAtStart)
            {
                return;
            }

            Assert.Ignore(
                "This case boots the shipped scene, whose Awake reads " +
                SharedSlotPath(Day1SaveSlots.LegacyFileName) + " and " +
                SharedSlotPath(Day1SaveSlots.CampaignFileName) + ". One of them holds this machine's " +
                "own save, so the boot would restore a day this suite did not play and the presses " +
                "below - including the one that clears a session - could not be judged against it. " +
                "Nothing is deleted, moved, backed up or overwritten.");
        }

        private IEnumerator BootIntoAFreshNight()
        {
            LogAssert.Expect(LogType.Log, SavedLineFor(Day1Phase.Narrative));
            LogAssert.Expect(LogType.Log, new Regex(
                @"(?i)^Day1Bootstrap started without a save: [^\r\n]*$"));

            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            bootstrap = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null, "the shipped scene carries no Day1Bootstrap.");
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);
            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null, "Day1View is not under a Canvas");

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Narrative),
                "precondition: an empty slot means the boot restored nothing.");
            Assert.That(
                bootstrap.Content.saveSchemaVersion,
                Is.EqualTo(GetField<int>(bootstrap, "sessionSaveSchemaVersion")),
                "the session schema is fixed by the first night's formal declaration.");
            RebindSessionToOwnSlot();

            evidenceSpriteAtBoot = view.EvidenceArt.GetComponent<Image>().sprite;
            journalSpriteAtBoot = view.JournalArt.GetComponent<Image>().sprite;
            Assert.That(evidenceSpriteAtBoot, Is.Not.Null);
            Assert.That(journalSpriteAtBoot, Is.Not.Null);

            Assert.That(view.MenuVisible, Is.True, "the day starts behind the door (row G1).");
            Assert.That(
                view.ContinueButton.interactable,
                Is.False,
                "precondition: an opening write is not something to come back to, so the only way " +
                "out of this door is 开始新游戏.");
            LogAssert.Expect(LogType.Log, SavedLineFor(Day1Phase.Narrative));
            yield return Day1Walkthrough.WaitSettled(view);
            view.NewGameButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            yield return Day1Walkthrough.SkipBlockingCinematics(view, bootstrap);

            Assert.That(view.MenuVisible, Is.False);
            Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(NightOne));
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(
                GetField<string>(bootstrap, "legacySavePath"),
                Is.EqualTo(ownLegacyPath),
                "precondition: from here on this session writes only to its own slot.");
            var stored = ReadOwnSessionSave();
            Assert.That(stored.Day, Is.EqualTo(NightOne));
        }

        /// <summary>
        /// Takes the session off the shared names through the same four members Awake built the real
        /// slot from, so every Save and Delete after this point answers for files only this case owns
        /// and only this case removes.
        /// </summary>
        private void RebindSessionToOwnSlot()
        {
            var stamp = Guid.NewGuid().ToString("N");
            ownLegacyPath = Path.Combine(
                SaveDir(),
                "day1-night-transition-" + stamp + ".json");
            ownCampaignPath = Path.Combine(
                SaveDir(),
                "day1-night-transition-" + stamp + "-changan.json");

            SetField(bootstrap, "saveFileName", Path.GetFileName(ownLegacyPath));
            SetField(bootstrap, "legacySavePath", ownLegacyPath);
            SetField(bootstrap, "campaignSavePath", ownCampaignPath);
            SetField(
                bootstrap,
                "saveStore",
                new JsonDay1SaveStore(
                    ownLegacyPath,
                    GetField<int>(bootstrap, "sessionSaveSchemaVersion"),
                    ownCampaignPath));
            Assert.That(bootstrap.IsSaveStoreBound, Is.True);
        }

        /// <summary>
        /// Loads the positional later-night slots from the formal Data files. The slot name is part of
        /// the resolver contract, so the assets keep their dayN names while the content is parsed with
        /// the production shape for that night.
        /// </summary>
        private void DeployFormalNights()
        {
            formalNightAssets = new TextAsset[3];
            formalNights = new Day1Content[3];
            for (var index = 0; index < formalNightAssets.Length; index++)
            {
                var night = index + 2;
                var asset = new TextAsset(File.ReadAllText(Path.GetFullPath(
                    "Assets/NeonTeahouse/Data/day" + night + ".json")))
                {
                    name = "day" + night
                };
                ownedAssets.Add(asset);
                formalNightAssets[index] = asset;
                formalNights[index] = Day1ContentLoader.Load(
                    asset.text,
                    DayContentShape.ForDay(night));
                AssertFormalNightContent(formalNights[index], night);
                var narrativeAsset = GetField<TextAsset>(bootstrap, "narrativeJson");
                if (narrativeAsset != null)
                {
                    FourDayNarrativeContent.Load(narrativeAsset.text).Attach(formalNights[index], night);
                }
            }

            SetField(bootstrap, "nightJson", formalNightAssets);
            var slots = GetField<TextAsset[]>(bootstrap, "nightJson");
            Assert.That(slots.Length, Is.EqualTo(3));
            Assert.That(slots[0].name, Is.EqualTo("day2"));
            Assert.That(slots[1].name, Is.EqualTo("day3"));
            Assert.That(slots[2].name, Is.EqualTo("day4"));
        }

        private static void AssertFormalNightContent(Day1Content content, int night)
        {
            Assert.That(content, Is.Not.Null);
            Assert.That(content.customer, Is.Not.Null);
            Assert.That(content.art, Is.Not.Null);
            switch (night)
            {
                case 2:
                    Assert.That(content.title, Is.EqualTo("第二夜 · 西市未送达的信"));
                    Assert.That(content.customer.id, Is.EqualTo("eri"));
                    Assert.That(content.customer.name, Is.EqualTo("绘里"));
                    Assert.That(content.art.evidence, Is.EqualTo(
                        "assets/evidence/day2-evidence.png"));
                    Assert.That(content.art.journal, Is.EqualTo("assets/journal/day2.png"));
                    break;
                case 3:
                    Assert.That(content.title, Is.EqualTo("第三夜 · 曲江没有被播放的哀歌"));
                    Assert.That(content.customer.id, Is.EqualTo("tomori"));
                    Assert.That(content.customer.name, Is.EqualTo("高松灯"));
                    Assert.That(content.art.evidence, Is.EqualTo(
                        "assets/evidence/day3-evidence.png"));
                    Assert.That(content.art.journal, Is.EqualTo("assets/journal/day3.png"));
                    break;
                case 4:
                    Assert.That(content.title, Is.EqualTo("第四夜 · 复城诏书之外"));
                    Assert.That(content.customer.id, Is.EqualTo("sakiko"));
                    Assert.That(content.customer.name, Is.EqualTo("丰川祥子"));
                    Assert.That(content.art.evidence, Is.EqualTo(
                        "assets/evidence/day4-evidence.png"));
                    Assert.That(content.art.journal, Is.EqualTo("assets/journal/day4.png"));
                    break;
                default:
                    Assert.Fail("Unexpected formal night: " + night);
                    break;
            }

            Assert.That(content.gate, Is.Not.Null);
            Assert.That(content.gate.title, Is.Not.Empty);
            Assert.That(content.gate.description, Is.Not.Empty);
            Assert.That(content.gate.next, Is.Not.Empty);
        }

        private static void AssertFormalNight(NightReading actual, Day1Content expected)
        {
            Assert.That(actual.Title, Is.EqualTo(expected.title));
            Assert.That(actual.CustomerId, Is.EqualTo(expected.customer.id));
            Assert.That(actual.CustomerName, Is.EqualTo(expected.customer.name));
            Assert.That(actual.ArtEvidence, Is.EqualTo(expected.art.evidence));
            Assert.That(actual.ArtJournal, Is.EqualTo(expected.art.journal));
        }

        private void InvokeGatePress()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (view.HasJournalDraftSession && view.BackroomHubVisible && view.BackroomNextButton != null)
            {
                view.BackroomNextButton.onClick.Invoke();
                return;
            }

            view.GateButton.onClick.Invoke();
        }

        private void AssertGateRowOnScreen(Day1Content incoming)
        {
            Assert.That(incoming, Is.Not.Null);
            Assert.That(incoming.gate, Is.Not.Null);
            if (view.HasJournalDraftSession)
            {
                if (bootstrap.Flow.Snapshot.Phase == Day1Phase.SliceComplete)
                {
                    Assert.That(view.BackroomHubVisible, Is.True);
                    Assert.That(view.BackroomNextButton, Is.Not.Null);
                    Assert.That(view.BackroomNextButton.gameObject.activeInHierarchy, Is.True);
                    Assert.That(view.BackroomNextButton.interactable, Is.True);
                }
                else
                {
                    Assert.That(view.BackroomPanel.activeSelf, Is.True);
                    Assert.That(view.GateButton, Is.Not.Null);
                }
                return;
            }

            Assert.That(view.BackroomPanel.activeSelf, Is.True);
            Assert.That(
                view.GateRowObject.activeSelf,
                Is.True,
                "the row exists only while the incoming content declares its gate.");
            Assert.That(view.GateRowSecondObject.activeSelf, Is.True);
            Assert.That(view.GateTitleText.text, Is.EqualTo(incoming.gate.title));
            Assert.That(view.GateDescriptionText.text, Is.EqualTo(incoming.gate.description));
            Assert.That(
                view.GateButtonText.text,
                Is.EqualTo(incoming.gate.next),
                "the button's label is read from the incoming content gate.");
        }

        private bool HasProductionAudio()
        {
            return bootstrap != null && bootstrap.ProductionAudio != null && bootstrap.ProductionAudio.IsConfigured;
        }

        private Slider MasterVolumeSlider()
        {
            var audio = view.SettingsPanel.GetComponentInChildren<AudioSettingsPanel>(true);
            return audio == null ? null : audio.transform.Find("AudioSlider0")?.GetComponent<Slider>();
        }

        private IEnumerator PlayNightThroughRealButtons()
        {
            var trail = new List<string>();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));

            view.ObserveButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));

            view.ConversationButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Ready, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));

            view.BrewButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Brewing, trail);
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Feedback, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(view.FeedbackPanel.activeSelf, Is.True);
            screenFeedbackGrade = view.FeedbackGradeText.text;
            screenFeedbackTitle = view.FeedbackTitleText.text;

            var continueButton = Day1Walkthrough.FeedbackContinueButton(view);
            Assert.That(continueButton, Is.Not.Null, "feedback continue button missing.");
            continueButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.DayComplete, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));

            view.AdvanceButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Backroom, trail);
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));

            if (view.BackroomHubVisible && view.BackroomJournalButton != null)
            {
                view.BackroomJournalButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }
            Assert.That(view.BackroomPanel.activeSelf, Is.True);
        }

        private IEnumerator SaveJournalThroughTheRealButton()
        {
            if (view.HasJournalDraftSession)
            {
                yield return Day1Walkthrough.ConcludeNightFromBackroom(view, bootstrap, JournalLine);
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
                Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
                Assert.That(bootstrap.Flow.Snapshot.JournalSaved, Is.True);
                yield break;
            }

            if (view.BackroomHubVisible && view.BackroomJournalButton != null)
            {
                view.BackroomJournalButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }
            view.JournalInput.text = JournalLine;
            view.SaveJournalButton.onClick.Invoke();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.SliceComplete, new List<string>());
            yield return Day1Walkthrough.WaitSettled(view);
            if (view.BackroomHubVisible && view.BackroomJournalButton != null)
            {
                view.BackroomJournalButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
            }
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
            Assert.That(bootstrap.Flow.Snapshot.JournalSaved, Is.True);
            Assert.That(view.SaveJournalButton.interactable, Is.False);
        }

        private void OpenSettingsThroughLiveButton()
        {
            if (view.BackroomHubVisible && view.BackroomHubPanel != null)
            {
                foreach (var button in view.BackroomHubPanel.GetComponentsInChildren<Button>(true))
                {
                    if (button.gameObject.name == "settings")
                    {
                        button.onClick.Invoke();
                        return;
                    }
                }
            }

            view.SettingsButton.onClick.Invoke();
        }

        private IEnumerator SetAutoSaveThroughThePanel(bool target)
        {
            OpenSettingsThroughLiveButton();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(view.SettingsVisible, Is.True);
            Assert.That(
                view.AutoSaveToggle.isOn,
                Is.Not.EqualTo(target),
                "precondition: the switch has to have somewhere to move, or no write is owed and the " +
                "expectation registered below would go unfulfilled.");
            LogAssert.Expect(LogType.Log, SavedLineFor(bootstrap.Flow.Snapshot.Phase));
            view.AutoSaveToggle.isOn = target;
            view.SettingsCloseButton.onClick.Invoke();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(bootstrap.Flow.Snapshot.Settings.AutoSave, Is.EqualTo(target));
            Assert.That(view.CurrentSettings.AutoSave, Is.EqualTo(target));
        }

        private IEnumerator MoveSettingsAwayFromTheDefaults()
        {
            OpenSettingsThroughLiveButton();
            yield return Day1Walkthrough.WaitSettled(view);
            Assert.That(view.TipsToggle.isOn, Is.True);
            Assert.That(
                bootstrap.Flow.Snapshot.Settings.VolumeForAudio,
                Is.EqualTo(Day1Settings.DefaultVolume));

            LogAssert.Expect(LogType.Log, SavedLineFor(bootstrap.Flow.Snapshot.Phase));
            view.TipsToggle.isOn = false;
            Assert.That(view.TipsVisible, Is.False);

            if (HasProductionAudio())
            {
                var master = MasterVolumeSlider();
                Assert.That(master, Is.Not.Null);
                master.value = 0.25f;
                view.SettingsCloseButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
                Assert.That(
                    bootstrap.DeviceAudioPreferences.Current.Volume(GameAudioBus.Master),
                    Is.EqualTo(0.25f).Within(0.0001f));
            }
            else
            {
                view.VolumeSlider.value = 0.25f;
                Assert.That(
                    bootstrap.Flow.Snapshot.Settings.VolumeForAudio,
                    Is.EqualTo(Day1Settings.DefaultVolume),
                    "a dragged handle is not a commit: the write waits for the panel to close.");

                LogAssert.Expect(LogType.Log, SavedLineFor(bootstrap.Flow.Snapshot.Phase));
                view.SettingsCloseButton.onClick.Invoke();
                yield return Day1Walkthrough.WaitSettled(view);
                Assert.That(
                    bootstrap.Flow.Snapshot.Settings.VolumeForAudio,
                    Is.EqualTo(0.25f).Within(0.0001f));
                Assert.That(bootstrap.AmbienceSource.volume, Is.EqualTo(0.25f).Within(0.0001f));
            }

            Assert.That(bootstrap.Flow.Snapshot.Settings.AutoSave, Is.False);
            Assert.That(
                bootstrap.Flow.Snapshot.Day,
                Is.EqualTo(2),
                "precondition: this is a later night, which is the only place 开始新游戏's return to " +
                "the cached first one can be shown.");
        }

        /// <summary>
        /// Every number, title, guest and art path a night is judged on, read off the content that is
        /// live right now or loaded from its formal Data file.
        /// </summary>
        private NightReading ReadNight(int night)
        {
            var content = bootstrap.Content;
            Assert.That(content, Is.Not.Null);
            Assert.That(content.customer, Is.Not.Null);
            Assert.That(content.customer.initial, Is.Not.Null);
            Assert.That(content.art, Is.Not.Null);
            Assert.That(content.backroom, Is.Not.Null);
            Assert.That(content.introLines, Is.Not.Null);
            Assert.That(content.introLines.Length, Is.GreaterThan(0));
            Assert.That(content.teaProfile.gradeFeedback.B, Is.Not.Null);
            var opening = DayLineSequences.Opening(
                content,
                bootstrap.Flow.Snapshot.Flags,
                night);
            Assert.That(opening.Count, Is.GreaterThan(0));
            return new NightReading(
                night,
                content.title,
                content.customer.id,
                content.customer.name,
                content.art.evidence,
                content.art.journal,
                content.customer.initial.trust,
                content.customer.initial.stress,
                content.customer.initial.nostalgia,
                content.backroom.unlockedRecipe,
                opening[0].text,
                content.teaProfile.gradeFeedback.B.title);
        }

        private Day1Snapshot AssertNightPublished(
            Day1Flow outgoingFlow,
            Day1Content outgoingContent,
            Day1Snapshot before,
            NightReading outgoing,
            NightReading incoming)
        {
            Assert.That(
                ReferenceEquals(outgoingFlow, bootstrap.Flow),
                Is.False,
                "the press must publish a new session rather than rewind the old one.");
            Assert.That(
                ReferenceEquals(outgoingContent, bootstrap.Content),
                Is.False,
                "the live content has to be the incoming night's, which is what the next 泡茶 and the " +
                "next 手账 read.");

            var after = bootstrap.Flow.Snapshot;
            Assert.That(after.Day, Is.EqualTo(incoming.Night));
            Assert.That(after.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(after.Trust, Is.EqualTo(incoming.Trust));
            Assert.That(after.Stress, Is.EqualTo(incoming.Stress));
            Assert.That(after.Nostalgia, Is.EqualTo(incoming.Nostalgia));
            Assert.That(
                after.Trust != before.Trust ||
                after.Stress != before.Stress ||
                after.Nostalgia != before.Nostalgia,
                Is.True,
                "precondition for the three assertions above: the incoming initials have to differ " +
                "from what the closed night earned, or the replacement is unfalsifiable.");
            Assert.That(bootstrap.Content.title, Is.EqualTo(incoming.Title));
            Assert.That(bootstrap.Content.customer.id, Is.EqualTo(incoming.CustomerId));
            Assert.That(bootstrap.Content.customer.name, Is.EqualTo(incoming.CustomerName));
            Assert.That(bootstrap.Content.art.evidence, Is.EqualTo(incoming.ArtEvidence));
            Assert.That(bootstrap.Content.art.journal, Is.EqualTo(incoming.ArtJournal));

            var firstNode = bootstrap.Content.narrative != null
                ? NarrativeSequencePlayer.Current(bootstrap.Content, after)
                : null;
            if (firstNode != null)
            {
                StringAssert.Contains(
                    NarrativePresentation.Body(firstNode.speaker, firstNode.text),
                    view.DialogueText.text);
                Assert.That(
                    view.SceneTitleText.text,
                    Is.EqualTo(NarrativePresentation.Title(firstNode.title) ?? incoming.Title),
                    "the header has to be naming the night the player is in.");
            }
            else
            {
                StringAssert.Contains(incoming.ArrivalLine, view.DialogueText.text);
                Assert.That(
                    view.SceneTitleText.text,
                    Is.EqualTo(incoming.Title),
                    "the header has to be naming the night the player is in.");
            }
            Assert.That(view.SceneHeaderPanel.activeInHierarchy, Is.True);
            Assert.That(
                view.ContextPanel.activeSelf,
                Is.EqualTo(!(view.FormalNarrativeActive || view.FormalServiceActive)));
            if (!(view.FormalNarrativeActive || view.FormalServiceActive))
            {
                Assert.That(
                    Regex.Replace(
                        view.StatusText.text == null ? string.Empty : view.StatusText.text,
                        "\\s+",
                        string.Empty),
                    Is.EqualTo(
                        "信任" + after.Trust + "压力" + after.Stress + "怀旧" + after.Nostalgia),
                    "the numbers on screen are the numbers the session carries.");
            }
            else
            {
                Assert.That(view.StatusText.text, Is.Empty);
            }
            Assert.That(
                view.JournalInput.text,
                Is.Empty,
                "the draft in the box belonged to the night that closed.");
            Assert.That(view.BackroomPanel.activeSelf, Is.False);

            Assert.That(after.CompletedNights.Count, Is.EqualTo(outgoing.Night));
            var record = after.CompletedNights[outgoing.Night - 1];
            Assert.That(record.Day, Is.EqualTo(outgoing.Night));
            Assert.That(record.Title, Is.EqualTo(outgoing.Title));
            Assert.That(record.Title, Is.Not.EqualTo(incoming.Title));
            Assert.That(record.Grade, Is.EqualTo(before.Grade));
            Assert.That(record.JournalText, Is.EqualTo(before.JournalText));
            Assert.That(record.UnlockedRecipe, Is.EqualTo(outgoing.UnlockedRecipe));

            Assert.That(after.JournalSaved, Is.False);
            Assert.That(after.JournalText, Is.Null);
            Assert.That(after.Observed, Is.False);
            Assert.That(after.ConversationResolved, Is.False);
            Assert.That(after.Brewed, Is.False);
            Assert.That(after.Grade, Is.Null);
            Assert.That(after.TodayRecipe, Is.Null);
            Assert.That(after.OpeningLineIndex, Is.Zero);

            Assert.That(after.facts, Is.EqualTo(before.facts));
            Assert.That(
                JsonUtility.ToJson(after.Flags),
                Is.EqualTo(JsonUtility.ToJson(before.Flags)));
            Assert.That(after.PreservationFlag, Is.EqualTo(before.PreservationFlag));
            Assert.That(after.MemoryProgress, Is.EqualTo(before.MemoryProgress));
            Assert.That(after.Understanding, Is.EqualTo(before.Understanding));
            Assert.That(after.Settings.SameAs(before.Settings), Is.True);
            Assert.That(after.CampaignSchema, Is.EqualTo(Day1SaveSlots.CampaignSchemaVersion));
            Assert.That(view.CurrentSettings.SameAs(after.Settings), Is.True);

            if (incoming.Night > NightOne)
            {
                Assert.That(
                    view.EvidenceArt.GetComponent<Image>().sprite,
                    Is.Not.Null,
                    "a later night must bind its formal evidence art.");
                Assert.That(
                    view.JournalArt.GetComponent<Image>().sprite,
                    Is.Not.Null,
                    "a later night must bind its formal journal art.");
                Assert.That(
                    view.EvidenceArt.GetComponent<Image>().sprite,
                    Is.Not.SameAs(evidenceSpriteAtBoot),
                    "a later night must not keep Day 1 evidence art.");
                Assert.That(
                    view.JournalArt.GetComponent<Image>().sprite,
                    Is.Not.SameAs(journalSpriteAtBoot),
                    "a later night must not keep Day 1 journal art.");
            }

            return after;
        }

        private Day1Snapshot ReadOwnSessionSave()
        {
            Assert.That(
                File.Exists(ownLegacyPath),
                Is.True,
                "this case's own slot was never written: " + ownLegacyPath);
            return JsonUtility.FromJson<Day1Snapshot>(File.ReadAllText(ownLegacyPath));
        }

        private static string SavedLineFor(Day1Phase phase)
        {
            return SavedLinePrefix + phase;
        }

        private IEnumerable EventSubscribers(string eventName)
        {
            var field = typeof(Day1View).GetField(eventName, PrivateInstance);
            Assert.That(
                field,
                Is.Not.Null,
                "expected the existing view event backing field " + eventName);
            var combined = field.GetValue(view) as Delegate;
            Assert.That(
                combined,
                Is.Not.Null,
                "nothing at all is subscribed to the view's " + eventName + " event.");
            return combined.GetInvocationList();
        }

        private static string SaveDir()
        {
            return Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath,
                Environment.GetCommandLineArgs());
        }

        private static bool IsIsolatedSaveDirectory()
        {
            return !string.Equals(
                Path.GetFullPath(SaveDir()),
                Path.GetFullPath(Application.persistentDataPath),
                StringComparison.OrdinalIgnoreCase);
        }

        private static void CleanIsolatedSaveDir()
        {
            var dir = SaveDir();
            foreach (var pattern in new[]
                     {
                         "neon-teahouse-day1-save*.json*",
                         "neon-teahouse-changan-save*.json*",
                         "day1-night-transition-*.json*",
                         "neon-teahouse-audio-preferences*.json*"
                     })
            {
                foreach (var path in Directory.GetFiles(dir, pattern))
                {
                    DeleteQuietly(path);
                }
            }
        }

        private static string SharedSlotPath(string fileName)
        {
            return Path.Combine(SaveDir(), fileName);
        }

        private void DeleteOwnSessionFiles()
        {
            if (ownLegacyPath == null)
            {
                return;
            }

            foreach (var path in new[]
                     {
                         ownLegacyPath,
                         ownLegacyPath + ".tmp",
                         BadCopy(ownLegacyPath),
                         ownCampaignPath,
                         ownCampaignPath + ".tmp",
                         BadCopy(ownCampaignPath)
                     })
            {
                DeleteQuietly(path);
            }
        }

        /// <summary>
        /// Puts the two shared names back as this case found them. A slot that was already there is
        /// left exactly where it is, byte for byte; a slot this case's boot filled with its opening
        /// snapshot is removed again, so the next case boots on an empty slot rather than on a save
        /// this run made for itself.
        /// </summary>
        private void RestoreSharedSlotsToWhatWasMeasured()
        {
            if (!sharedLegacyAtStart)
            {
                DeleteQuietly(SharedSlotPath(Day1SaveSlots.LegacyFileName));
                DeleteQuietly(SharedSlotPath(Day1SaveSlots.LegacyFileName) + ".tmp");
                DeleteQuietly(BadCopy(SharedSlotPath(Day1SaveSlots.LegacyFileName)));
            }

            if (!sharedCampaignAtStart)
            {
                DeleteQuietly(SharedSlotPath(Day1SaveSlots.CampaignFileName));
                DeleteQuietly(SharedSlotPath(Day1SaveSlots.CampaignFileName) + ".tmp");
                DeleteQuietly(BadCopy(SharedSlotPath(Day1SaveSlots.CampaignFileName)));
            }
        }

        private static void DeleteQuietly(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("DayNightTransitionPlayModeTests could not remove " + path +
                    " (" + exception.Message + ")");
            }
        }

        private static string BadCopy(string path)
        {
            return Path.Combine(
                Path.GetDirectoryName(path) ?? string.Empty,
                Path.GetFileNameWithoutExtension(path) + ".bad" + Path.GetExtension(path));
        }

        private static T GetField<T>(object target, string name)
        {
            var field = target.GetType().GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "required private field: " + name);
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "required private field: " + name);
            field.SetValue(target, value);
        }

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
            {
                unexpectedLogs.Add(type);
                return;
            }

            if (type == LogType.Log &&
                condition != null &&
                condition.StartsWith(SavedLinePrefix, StringComparison.Ordinal))
            {
                saveWriteLines.Add(condition);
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
        /// Same seam as Day1SettingsPlayModeTests.Capture, for the same two reasons: a PlayMode helper
        /// cannot live in another suite's file, and ScreenCapture is unavailable under batchmode
        /// -runTests, so the Game View is replaced by an explicit camera render into a RenderTexture.
        /// The 1:1 treatment is the shared Day1CaptureFidelity pin, taken before the glyph meshes are
        /// regenerated.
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
            Object.Destroy(texture);
            Object.Destroy(pixels);

            Directory.CreateDirectory(ShotDir);
            var path = Path.Combine(ShotDir, name + ".png");
            File.WriteAllBytes(path, png);
            Assert.That(File.Exists(path), Is.True, "Screenshot not written: " + path);

            var snapshot = bootstrap.Flow.Snapshot;
            Debug.Log("DayNightTransitionPlayModeTests captured " + path +
                " | viewport " + Screen.width + "x" + Screen.height +
                " | phase " + snapshot.Phase +
                " | night " + snapshot.Day +
                " | trust " + snapshot.Trust +
                " | stress " + snapshot.Stress +
                " | nostalgia " + snapshot.Nostalgia +
                " | status line \"" + view.StatusText.text + "\"" +
                " | title \"" + view.SceneTitleText.text + "\"" +
                " | art.evidence \"" + bootstrap.Content.art.evidence + "\"" +
                " | art.journal \"" + bootstrap.Content.art.journal + "\"");
        }

        /// <summary>
        /// The values a night is judged on, read off a live content object rather than written again
        /// here.
        /// </summary>
        private sealed class NightReading
        {
            internal readonly int Night;
            internal readonly string Title;
            internal readonly string CustomerId;
            internal readonly string CustomerName;
            internal readonly string ArtEvidence;
            internal readonly string ArtJournal;
            internal readonly int Trust;
            internal readonly int Stress;
            internal readonly int Nostalgia;
            internal readonly string UnlockedRecipe;
            internal readonly string ArrivalLine;
            internal readonly string FeedbackTitle;

            internal NightReading(
                int night,
                string title,
                string customerId,
                string customerName,
                string artEvidence,
                string artJournal,
                int trust,
                int stress,
                int nostalgia,
                string unlockedRecipe,
                string arrivalLine,
                string feedbackTitle)
            {
                Night = night;
                Title = title;
                CustomerId = customerId;
                CustomerName = customerName;
                ArtEvidence = artEvidence;
                ArtJournal = artJournal;
                Trust = trust;
                Stress = stress;
                Nostalgia = nostalgia;
                UnlockedRecipe = unlockedRecipe;
                ArrivalLine = arrivalLine;
                FeedbackTitle = feedbackTitle;
            }
        }
    }
}
