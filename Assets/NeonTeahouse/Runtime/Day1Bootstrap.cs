using System;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonTeahouse
{
    public sealed partial class Day1Bootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset day1Json;
        [SerializeField] private TextAsset narrativeJson;
        [SerializeField] private TextAsset teaJson;

        /// <summary>
        /// The positional later-night slots: index 0 is night 2, so night d lives at d - 2.
        ///
        /// Positional and never compacted, because a deployment that ships Day 3 without Day 2 has
        /// to stay visible as that hole instead of quietly handing Day 3's guest to the second night.
        /// Absent entries are the normal state of this build - only day1.json is deployed content -
        /// so the array can be shorter than the campaign or hold nulls; <see cref="WarnMiddleNightSlotHole"/>
        /// tells a missing tail apart from a hole a later slot reaches past.
        /// </summary>
        [SerializeField] private TextAsset[] nightJson = Array.Empty<TextAsset>();

        // Cue slots include Day 1: day d lives at d - 1.
        [SerializeField] private TextAsset[] nightCueJson = Array.Empty<TextAsset>();
        private Day1Content cueContent;
        private TextAsset cueAsset;
        private Day1CueTable cueTable;
        private string lastGestureLineKey;
        private string lastExpressionLineKey;
        private bool taggedExpressionActive;

        // Positional daily art: index 0 is Day 1; null slots never reuse another day's art.
        [SerializeField] private Sprite[] nightEvidenceSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] nightJournalSprites = Array.Empty<Sprite>();
        private bool legacyArtCaptured;
        private Sprite legacyEvidenceSprite;
        private Sprite legacyJournalSprite;

        [SerializeField] private Day1View view;
        [SerializeField] private StaticCharacterPresenter staticPresenter;
        [SerializeField] private CubismCharacterPresenter cubismPresenter;
        [SerializeField] private CharacterModelRegistry characterRegistry;
        [SerializeField] private CharacterStagePresenter characterStage;
        /// <summary>
        /// The legacy slot's file name, and it stays a serialized field because the baked
        /// scene already carries this value - Scenes/Day1VerticalSlice.unity's own
        /// saveFileName: neon-teahouse-day1-save.json entry, read at :18153 on 2026-09-30.
        /// That baked value is what pins it, and what pins it is the key/value pair, not a
        /// line number: the run that opens the scene re-serializes it and moved this entry
        /// from :13329 (read before the run today) to :18153 (read after it).
        /// Day1SceneContractTests does not name this field at all and no Editor builder
        /// assigns it, so a scene rebuilt without the value would boot against a name
        /// nothing checks. The campaign slot's name is deliberately not here - Day1SaveSlots
        /// owns it, so the inspector cannot offer half a two-slot rule. Not a single owner for
        /// the legacy string though: four Editor drivers (BlendIsolationDriver.cs:78,
        /// Day1ExpressionDriver.cs:60, Day1ScreenshotMenu.cs:40, FengBlockFixVerifyDriver.cs:36)
        /// hardcode it and never go through Day1SaveSlots, which is why this batch leaves them
        /// alone rather than claiming the name has stopped being written twice.
        /// </summary>
        [SerializeField] private string saveFileName = "neon-teahouse-day1-save.json";

        /// <summary>
        /// The looping ambience bed behind the tea counter (竹涧忘忧, imported
        /// 2026-09-21 and re-wired by Day1SceneBuilder on every build). The field is
        /// still assigned-not-required: the null branch in <see cref="EnsureAmbienceSource"/>
        /// remains a defensive fallback so a scene without the asset still boots with a
        /// live gain node instead of throwing.
        /// </summary>
        [SerializeField] private AudioClip ambienceClip;

        private Day1Flow flow;
        private Day1Content content;

        /// <summary>
        /// The content this boot read out of day1Json, kept even after the session moves to a later
        /// night, because 开始新游戏 goes back to the first night and nothing else can answer what
        /// the first night was once <see cref="content"/> has been replaced.
        /// </summary>
        private Day1Content firstNightContent;

        /// <summary>
        /// The save-schema number the first night declared, fixed for the whole session.
        ///
        /// It is read once from the first night rather than from whichever content is current, so a
        /// later night's file cannot move the version this session's save is written under - which
        /// is the difference between a campaign that stays readable and one that a reader of the old
        /// number silently refuses.
        /// </summary>
        private int sessionSaveSchemaVersion;

        /// <summary>
        /// Both real session paths, retained even after the campaign slot wins the read. The store
        /// answers for the paths it is handed, so without these the clear path would keep deleting
        /// only the slot this boot read from and leave the other one holding the same day.
        /// </summary>
        private string legacySavePath;
        private string campaignSavePath;

        /// <summary>
        /// Set when the disk holds a save whose night this build cannot load. It is a stop, not a
        /// corruption: the bytes stay untouched, nothing is written, and <see cref="Start"/> refuses
        /// before a presenter or a delayed visibility task can act on a session that was never built.
        /// </summary>
        private bool bootBlocked;

        /// <summary>
        /// Hoisted out of <see cref="Awake"/> for row G1: 开始新游戏 builds a fresh
        /// <see cref="Day1Flow"/>, which needs the tea catalog the boot already loaded.
        /// Re-reading the TextAsset was the alternative, and the catalog parse is the same
        /// work the boot did - there is no reason to do it twice per session.
        /// </summary>
        private TeaCatalog catalog;

        private IDay1SaveStore saveStore;

        // ICharacterPresenter rather than CharacterPresenterRouter: spec 3.8's StaticOnly hands
        // back the bare sprite, and a single surviving tier is no longer wrapped, so a chain of
        // one is that tier standing alone (Day1PresenterChain). Day1VerticalSliceTests reads this
        // field by name through reflection and casts the value as a router - the name must stay,
        // and the default FramePrimary chain keeps that cast valid.
        private ICharacterPresenter presenter;
        private FengFrameCharacterPresenter framePresenter;

        // The bake tier is built once per boot: TryBuild spawns a Canvas, a CanvasGroup and a
        // frame player, and a mid-session tier change must not spawn a second set. The flag, not
        // the null check, records the attempt, because "no bake on disk" is a permanent answer
        // that would otherwise be re-asked - and re-warn about - on every rebuild.
        private bool framePresenterAttempted;
        private Day1PresenterChain presenterChain;
        private PresenterMode appliedPresenterMode = PresenterMode.FramePrimary;

        private AudioSource ambienceSource;

        /// <summary>
        /// Row E4's bookkeeping for <see cref="RefreshPresenterExpression"/>: the cue the presenters
        /// were last asked for. An expression accent marks a change in how the guest is taking the
        /// day, so asking again for the face already on screen is not a no-op at the presenter -
        /// the frame route would restart its baked ramp.
        /// </summary>
        private CharacterExpression lastRequestedExpression = CharacterExpression.Neutral;
        private bool phaseExpressionInterrupted;

        /// <summary>
        /// Row G1's one piece of state, and the reason <see cref="TrySave"/> takes an
        /// argument: "the slot is not empty" is not the web's test, because a saveless boot
        /// writes an opening snapshot of its own since row D4. What 继续游戏 answers is
        /// whether there is a save the player left behind, or has since made by playing.
        /// </summary>
        private bool resumableSaveAvailable;

        /// <summary>
        /// A bad-save notice has to wait for Start(): the view builds its notice
        /// panel in its own Awake, and Unity does not order Awake between scripts.
        /// </summary>
        private string pendingNotice;

        public Day1Flow Flow => flow;

        public Day1View View => view;

        /// <summary>
        /// The content file this session was built from. Read-only, like the two above; row G2's
        /// screenshot needs it so the unlocked recap row can be checked against the same
        /// <c>backroom.recap</c> string the day itself trusts, not a literal typed into the test.
        /// </summary>
        public Day1Content Content => content;

        /// <summary>
        /// The baked sequence-frame stand-in, or null when it is unavailable on
        /// this machine and the Cubism/static chain stayed in charge.
        /// </summary>
        public FengFrameCharacterPresenter FramePresenter => framePresenter;

        /// <summary>
        /// The real-time Live2D presenter. It sits inside the model subtree the
        /// router deactivates while the sequence frames own the screen, so a
        /// scene-wide object search no longer reaches it; expose the reference.
        /// </summary>
        public CubismCharacterPresenter CubismPresenter => cubismPresenter;

        public StaticCharacterPresenter StaticPresenter => staticPresenter;

        public CharacterStagePresenter CharacterStage => characterStage;

        public ICharacterPresenter ActiveCharacterPresenter => presenter;

        /// <summary>
        /// The presenter chain as the last build left it: the mode that was asked for, the tier
        /// that ended up on top, and the sentence that explains the difference. Read this, not
        /// the private field, when asking which backend a cue reached.
        /// </summary>
        public Day1PresenterChain Chain => presenterChain;

        /// <summary>
        /// The mode currently reflected by the chain, which is the mode the restored or edited
        /// settings block carried in. Equals <see cref="Day1Settings.PresenterMode"/> after every
        /// accepted settings commit.
        /// </summary>
        public PresenterMode AppliedPresenterMode => appliedPresenterMode;

        public bool IsSaveStoreBound => saveStore != null;

        /// <summary>
        /// The gain node the volume setting drives. It exists with or without a clip,
        /// which is what let the slider's whole range be tested before the audio asset
        /// landed. Since 2026-09-21 it carries a real looping ambience bed, so the
        /// gain is applied to audible, non-silent content rather than a silent stub.
        /// </summary>
        public AudioSource AmbienceSource => ambienceSource;

        private void Awake()
        {
            if (day1Json == null || teaJson == null || view == null)
            {
                Debug.LogError(
                    "Day1Bootstrap is missing day1Json, teaJson or view references.");
                return;
            }

            content = Day1ContentLoader.Load(day1Json.text);
            if (narrativeJson != null) FourDayNarrativeContent.Load(narrativeJson.text).Attach(content, 1);
            firstNightContent = content;
            sessionSaveSchemaVersion = content.saveSchemaVersion;
            catalog = TeaCatalog.Load(teaJson.text);
            // The slot is resolved once, here, and never again on the write path: a campaign
            // file appearing mid-play must not move where this session writes, which is the
            // straddle the campaignPath doc on JsonDay1SaveStore's three-argument constructor
            // rules out. Day1SaveSlots' own doc faces the other way - Resolve reads the disk
            // instead of remembering, so a slot that was cleared is not remembered as present on
            // the next boot. Both real names stay in fields below, because the store answers only
            // for the path it was handed: after a campaign restore the legacy file is a name this
            // boot never reads from, and the clear path would otherwise leave it holding the day
            // the player just agreed to throw away.
            if (Application.isMobilePlatform)
            {
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            var commandLineArgs = Environment.GetCommandLineArgs();
            var saveDirectory = Day1SaveSlots.ResolveDirectory(Application.persistentDataPath, commandLineArgs);
            Directory.CreateDirectory(saveDirectory);
            LegacyWindowsSaveMigrator.TryMigrateDefaultWindowsSave(saveDirectory, commandLineArgs);
            NeonTeahouse.UI.Production.MobileTouchErgonomics.EnsureAttached(view.gameObject);
            legacySavePath = Path.Combine(saveDirectory, saveFileName);
            campaignSavePath = Path.Combine(
                saveDirectory,
                Day1SaveSlots.CampaignFileName);
            var slots = Day1SaveSlots.Resolve(legacySavePath, campaignSavePath);
            saveStore = new JsonDay1SaveStore(
                slots.ReadPath,
                sessionSaveSchemaVersion,
                campaignSavePath);

            if (saveStore.TryLoad(out var restored, out var loadError))
            {
                // A save that says it is on the second night is a claim about content this build
                // has to have. When it does not, the bytes are neither corrupt nor overwritten:
                // this stops before the presenter chain, the subscriptions and the opening write,
                // so nothing downstream runs against a session that was never built.
                if (!DayNightContentResolver.TryResolve(
                        firstNightContent, nightJson, Day1Nights.Of(restored),
                        sessionSaveSchemaVersion, out var restoredContent, out var contentError))
                {
                    bootBlocked = true;
                    Debug.LogWarning("Day1Bootstrap boot blocked: " + contentError);
                    return;
                }

                // The flow is built into a local and published only on success: a snapshot the
                // store read and the flow will not wear has to leave this boot on the D6 path with
                // the FIRST night's content, not half-restored onto a day it cannot play.
                Day1Flow restoredFlow = null;
                string restoredRejection = null;
                try
                {
                    restoredFlow = new Day1Flow(restoredContent, catalog, restored);
                }
                catch (ContentValidationException exception)
                {
                    restoredRejection = "the saved night could not be rebuilt: " + exception.Message;
                }

                if (restoredFlow == null)
                {
                    StartFreshAfterBadSave(restoredRejection);
                }
                else
                {
                    flow = restoredFlow;
                    content = restoredContent;

                    // The web's menuHasSave() reads the stored object (main_extended.js:333-340);
                    // here the equivalent test is "this boot found a save it accepted", which
                    // is the same claim minus the two cases where a slot is non-empty but
                    // there is nothing to come back to (row D4's opening write, and row D6's
                    // unreadable file that is still on disk).
                    resumableSaveAvailable = HasResumablePlayerProgress(flow.Snapshot);
                    Debug.Log("Day1Bootstrap restored a validated save.");
                }
            }
            else
            {
                StartFreshAfterBadSave(loadError);
            }

            ConfigureJournalDrafts(saveDirectory);
            view.ConfigureTeaGuidance(catalog);
            RebuildPresenterChain();
            if (characterStage != null) view.ConfigureNativeCharacterOptions(characterStage.NativePixelCharacters);
            view.CommandRequested += OnCommandRequested;
            view.ForumReplyRequested += OnForumReplyRequested;
            view.SettingsChanged += OnSettingsChanged;
            view.ClearSaveRequested += OnClearSaveRequested;
            view.NewGameRequested += OnNewGameRequested;
            view.ContinueRequested += OnContinueRequested;
            view.MenuOpenRequested += OnMenuOpenRequested;
            view.ManualSaveRequested += OnManualSaveRequested;
            view.ResetRequested += OnResetRequested;
            view.QuitRequested += OnQuitRequested;
            view.DisplayModeToggleRequested += OnDisplayModeToggleRequested;
            view.DisplayWindowModeSelected += OnDisplayWindowModeSelected;
            view.ScaleModeToggleRequested += OnScaleModeToggleRequested;
            view.ScaleModeSelected += OnScaleModeSelected;
            view.TextSpeedCycleRequested += OnTextSpeedCycleRequested;

            // Stage 12's 经营 row. The view decides whether a gate is on screen and stops there;
            // which night the commit belongs to, and whether the next content is even deployed, is
            // the same kind of answer the shelf and the recap take - it lives here.
            view.GateAdvanceRequested += OnGateAdvanceRequested;

            // Rows C5/C6/G3. Only the door is subscribed. The settings page's 返回 has a commit
            // behind it - a dragged volume ends there and reaches this bootstrap through
            // SettingsChanged - while leaving the shelf stores nothing and changes nothing, so
            // its CabinetCloseRequested report has no subscriber by design.
            view.CabinetOpenRequested += OnCabinetOpenRequested;

            // Row G2, and it is the same shape for the same two reasons: the rows come out of the
            // content file plus the live snapshot, which live here and not with the view, and
            // leaving a read-only page stores nothing, so StoryCloseRequested has no subscriber
            // either. Nothing refreshes this page from Render the way the shelf's live count does,
            // because the recap has no number on screen while it is shut - openMenuPage() calls
            // renderStoryRecap() on every visit (main_extended.js:384) and this build rebuilds the
            // rows at exactly the same moment.
            view.StoryOpenRequested += OnStoryOpenRequested;
            view.OpeningRitualCompleted += OnOpeningRitualCompleted;
            view.HotspotClueDiscovered += OnHotspotClueDiscovered;
            view.RadioDecoded += OnRadioDecoded;
            view.DeductionSolved += OnDeductionSolved;
            view.ModuleIntroSeen += OnModuleIntroSeen;
            view.TeaMicroReactionChanged += OnTeaMicroReactionChanged;

            // D8: the settings travel with the day, so the controls - and the audio
            // graph - are read from the session that was just built, whether it was
            // restored or started here. ApplySettings is silent by design: echoing a
            // restore through SettingsChanged would force a write on every boot.
            EnsureAmbienceSource();
            InitializeProductionAudio(saveDirectory);
            InitializeDisplayPreferences(saveDirectory);
            InitializeGalleryStore(saveDirectory);
            view.ApplySettings(flow.Snapshot.Settings);
            SyncAmbienceGain();
            if (resumableSaveAvailable) view.SetSaveState(Day1SaveState.Saved);

            // Row G1: the web's init() loads the save and then calls showMainMenu()
            // (:1283-1291), so the day is never what the player meets first. Asked here
            // rather than left to the baked scene because the answer - is there something
            // to come back to - is only known once the boot above has read the disk.
            view.ShowMenu(resumableSaveAvailable);

            view.SetPlaceholderVisible(true);
            Render();
            RefreshPresenterGesture();
            WarnMiddleNightSlotHole();
        }

        /// <summary>
        /// The D6 path, reached both by a slot this build could not read and by one it read but
        /// could not rebuild: start the first night here, keep the refused bytes on disk, and let
        /// the policy decide whether an opening write is allowed to follow.
        /// </summary>
        private void StartFreshAfterBadSave(string rejection)
        {
            flow = new Day1Flow(content, catalog);

            // D6: a save this build could read but refused must not be
            // overwritten in silence. The web deletes it; keeping the bytes is
            // what lets the rejection be checked afterwards.
            var disposition = saveStore.QuarantineRejectedSave(
                out var badCopyPath,
                out var quarantineError);
            if (disposition == BadSaveDisposition.Preserved)
            {
                Debug.LogWarning("Day1Bootstrap kept a copy of the rejected save at " +
                    badCopyPath + " (" + rejection + ")");
            }
            else if (disposition == BadSaveDisposition.PreservationFailed)
            {
                Debug.LogError("Day1Bootstrap could not keep a copy of the rejected " +
                    "save (" + quarantineError + "). The opening write is withheld " +
                    "so the unreadable file is not destroyed: " + rejection);
            }

            // The web writes its very first snapshot inside startNewGame
            // (main_extended.js:431), which is a click, not a boot. This build has
            // written one on every saveless boot since row D4 was judged - a quit
            // before the first tea has to leave some trace - and row G1 keeps that
            // rule while making it legible: the write is passed as
            // countsAsPlayerProgress: false, so the door over this frame says 尚未发现
            // 本地存档 with a file already in the slot, and 继续游戏 only wakes on a
            // save someone actually played.
            if (Day1BadSavePolicy.ShouldWriteOpeningSave(disposition))
            {
                TrySave(countsAsPlayerProgress: false);
            }

            pendingNotice = Day1BadSavePolicy.NoticeFor(disposition);
            if (disposition == BadSaveDisposition.NothingToQuarantine)
                Debug.Log("Day1Bootstrap started without a save: " + rejection);
            else
                Debug.LogWarning("Day1Bootstrap started without a save: " + rejection);
        }

        /// <summary>
        /// Says once, out loud, when a deployed later slot sits behind a missing one.
        ///
        /// A missing tail is the shipped state of this build and stays silent; a hole with content
        /// after it is a deployment mistake that would otherwise read as "the campaign simply stops
        /// at Day 2", because the resolver refuses the hole and never looks past it.
        /// </summary>
        private void WarnMiddleNightSlotHole()
        {
            if (nightJson == null)
            {
                return;
            }

            var firstHole = -1;
            // Only the nights this campaign can reach are inspected; a slot past the fourth night
            // is not a hole in the campaign, it is a slot nothing will ever read.
            var playableSlots = Day1Nights.LastNight - Day1Nights.FirstNight;
            for (var index = 0; index < Math.Min(nightJson.Length, playableSlots); index++)
            {
                if (nightJson[index] == null)
                {
                    if (firstHole < 0)
                    {
                        firstHole = index;
                    }
                }
                else if (firstHole >= 0)
                {
                    Debug.LogWarning("Day1Bootstrap: night " +
                        DayNightContentResolver.NightOfSlotIndex(firstHole) +
                        " has no deployed content, so the later slots in this build cannot be " +
                        "reached.");
                    return;
                }
            }
        }

        /// <summary>
        /// The single audio node this stage owns. Built at runtime rather than baked
        /// into the scene so the scene builder does not have to reference an asset
        /// that is not in the project yet.
        /// </summary>
        private void EnsureAmbienceSource()
        {
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            ambienceSource.mute = false;

            if (ambienceClip == null)
            {
                Debug.LogWarning("Day1Bootstrap has no ambience clip assigned, so the " +
                    "volume slider drives a silent gain. This is the fallback path: " +
                    "normal builds wire 竹涧忘忧 via Day1SceneBuilder.");
                return;
            }

            ambienceSource.clip = ambienceClip;
            ambienceSource.Play();
        }

        private void SyncAmbienceGain()
        {
            if (HasProductionAudio) return; // The mixer owns device gain; source gain is the music crossfade.
            if (ambienceSource == null || flow == null)
            {
                return;
            }

            ambienceSource.volume = flow.Snapshot.Settings.VolumeForAudio;
        }

        /// <summary>
        /// The baked sequence-frame tier, asked for exactly once per boot and cached in the field.
        /// The field stays null when the bake is not on disk; Day1PresenterChain treats that as an
        /// empty slot rather than an error.
        /// </summary>
        private void EnsureFramePresenter()
        {
            if (framePresenterAttempted)
            {
                return;
            }

            framePresenterAttempted = true;
            framePresenter = BuildFramePresenter();
        }

        /// <summary>
        /// Presenter chain: the tier the settings block asks for on top, the other two under it in
        /// the order Day1PresenterChain defines. FramePrimary is the ladder this method hardcoded
        /// before that class existed - including its early return to Cubism-over-static when the
        /// bake is not on disk - and the equality is pinned as a string by Day1PresenterChainTests.
        /// </summary>
        private void RebuildPresenterChain()
        {
            if (characterRegistry != null)
            {
                presenter?.Hide();
                staticPresenter?.Hide();
                cubismPresenter?.Hide();
                framePresenter?.Hide();
                if (characterStage == null)
                {
                    var stageObject = new GameObject("Character stage");
                    stageObject.transform.SetParent(transform, false);
                    characterStage = stageObject.AddComponent<CharacterStagePresenter>();
                }
                characterStage.Configure(characterRegistry);
                presenter = null;
                presenterChain = null;
                appliedPresenterMode = flow.Snapshot.Settings.PresenterMode;
                return;
            }
            EnsureFramePresenter();

            var mode = flow == null
                ? PresenterMode.FramePrimary
                : flow.Snapshot.Settings.PresenterMode;

            presenterChain = Day1PresenterChain.Build(
                mode, framePresenter, cubismPresenter, staticPresenter);
            presenter = presenterChain.Presenter;
            appliedPresenterMode = mode;
            lastGestureLineKey = null;
            lastExpressionLineKey = null;

            if (presenter == null)
            {
                Debug.LogError("Day1Bootstrap: " + presenterChain.BuildReport);
                return;
            }

            if (mode != PresenterMode.FramePrimary ||
                !ReferenceEquals(presenterChain.Primary, framePresenter))
            {
                // Silent when the bake owns the screen: that is the shipped Day 1 reading, and its
                // log lines are what the Stage 10 baseline compares against. Anything else - the
                // bake missing, a tier the player asked for - is a difference worth a line.
                Debug.LogWarning("Day1Bootstrap: " + presenterChain.BuildReport);
            }
        }

        /// <summary>
        /// Bring the chain in line with the settings block, and catch the new tier up with what is
        /// on screen. Public for two reasons: OnSettingsChanged is the runtime entry the D8
        /// channel has anyway, and Stage 12 has no widget that can change the tier - so the
        /// forensics spec 3.8 ruling 5 asks for ("a comparison shot of the same cue tag under
        /// both backends") is driven through here: dispatch the settings command, call this,
        /// take the shot, switch back. Day1PresenterChainPlayModeTests' third case is that
        /// exact sequence.
        /// </summary>
        public void ApplyPresenterMode()
        {
            if (characterRegistry != null)
            {
                var nextMode = flow.Snapshot.Settings.PresenterMode;
                var changed = appliedPresenterMode != nextMode;
                appliedPresenterMode = nextMode;
                RefreshCharacterStage(changed);
                return;
            }
            var mode = flow == null
                ? PresenterMode.FramePrimary
                : flow.Snapshot.Settings.PresenterMode;
            if (presenterChain != null && presenterChain.Mode == mode)
            {
                return;
            }

            presenter?.Hide();
            RebuildPresenterChain();
            if (presenter == null)
            {
                return;
            }

            // The order the boot sequence uses for the tier that owns the screen from the start
            // (Start shows and idles; Awake renders), replayed here so a tier that has just taken
            // over is not left holding a blank face: show, then the phase's gesture, then the
            // expression sitting on top of it. The expression is forced: the cache still names the
            // cue the OUTGOING tier was given, and without the force flag the newcomer would be
            // told nothing while the day kept asking for a face only the previous backend received.
            // RefreshPresenterGesture returns silently when the presenter is null, which the guard
            // above already excludes.
            presenter.Show();
            RefreshPresenterGesture();
            RefreshPresenterExpression(force: true);
        }

        private FengFrameCharacterPresenter BuildFramePresenter()
        {
            var canvas = view != null
                ? view.GetComponentInParent<Canvas>()
                : null;
            if (canvas == null)
            {
                canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            }

            if (canvas == null)
            {
                Debug.LogWarning("Day1Bootstrap: no UI canvas found; " +
                    "the sequence-frame presenter stays unused.");
                return null;
            }

            var hostObject = new GameObject("FengFrameCharacterPresenter");
            var framePresenterInstance =
                hostObject.AddComponent<FengFrameCharacterPresenter>();
            if (!framePresenterInstance.TryBuild(canvas))
            {
                Debug.LogWarning("Day1Bootstrap: sequence frames unavailable, " +
                    "keeping the Cubism presenter: " +
                    framePresenterInstance.BuildReport);
                UnityEngine.Object.Destroy(hostObject);
                return null;
            }

            return framePresenterInstance;
        }

        // Cubism model components finish initializing in their own Start,
        // so showing and starting the idle motion must wait until then.
        private async void Start()
        {
            // A blocked boot has no session to present. Returning before the notice, the presenter
            // and the delayed Cubism task is what keeps "the save is on a night we cannot load"
            // from turning into a half-initialized day on screen.
            if (bootBlocked || flow == null)
            {
                return;
            }

            // The D6 notice is deferred out of Awake for the same reason: every
            // Awake (the view's included, which builds the notice panel) has run
            // by now, so the 2.2 s clock starts on a frame the player can see.
            if (pendingNotice != null && view != null)
            {
                view.ShowNotice(pendingNotice);
                pendingNotice = null;
            }

            if (characterRegistry != null)
            {
                RefreshCharacterStage(true);
                return;
            }

            // Reachable now that Day1PresenterChain reports an empty chain instead of the router
            // constructor throwing on it during Awake: nobody on screen means nobody to show.
            if (presenter != null)
            {
                presenter.Show();
                if (CurrentLineCue() != null || Day1Nights.Of(flow.Snapshot) > 1)
                {
                    lastGestureLineKey = null;
                    RefreshPresenterGesture();
                    RefreshPresenterExpression(force: true);
                }
                else
                {
                    presenter.PlayIdle();
                }
            }

            await FixCubismRendererVisibilityAsync();
        }

        /// <summary>
        /// Works around the Cubism Editor 5.4 alpha2 export bug that inverts
        /// the per-drawable visibility evaluation: only 23 of 208 renderers
        /// start enabled, hiding the whole figure. The Core evaluation starts
        /// in a stable low state and is then perturbed by the idle motion's
        /// part-fade curves; inverting while that perturbation is running
        /// leaves the figure broken, so wait for the 2.5s evaluation plateau
        /// measured with the FengVisVerify probes before inverting. Inverting
        /// only when less than half of the renderers are enabled keeps a
        /// healthy export untouched. Later motion-driven visibility changes
        /// still flow through the normal CubismRenderer events.
        /// </summary>
        private async System.Threading.Tasks.Task FixCubismRendererVisibilityAsync()
        {
            var legacyModel = cubismPresenter == null ? null :
                cubismPresenter.GetComponentInChildren<Live2D.Cubism.Core.CubismModel>(true);
            await System.Threading.Tasks.Task.Delay(2500);

            var model = legacyModel;
            if (this == null || characterRegistry != null || model == null)
            {
                return;
            }

            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var enabledCount = 0;
            foreach (var renderer in renderers)
            {
                if (renderer.enabled)
                {
                    enabledCount++;
                }
            }

            if (enabledCount * 2 < renderers.Length)
            {
                foreach (var renderer in renderers)
                {
                    renderer.enabled = !renderer.enabled;
                }
                Debug.Log("Day1Bootstrap: inverted Cubism renderer visibility "
                    + "(alpha2 export workaround), enabled " + enabledCount
                    + " -> " + (renderers.Length - enabledCount) + ".");
            }

            // The alpha2 export leaves one full-canvas 4-vertex opaque quad
            // (ArtMesh156, avgRGB(254,254,254)) that whites out the figure in
            // play mode; the per-drawable sweep found it as the only suspect
            // of 208 (tmp/feng-block-hunter-run4-20260913.log). ArtMesh203 was
            // also proposed for this list but A/B measurement showed it covers
            // only 87x48 px of the frame, so it is not an occluder.
            var blockIds = new[] { "ArtMesh156" };
            var bootModel = legacyModel;
            if (bootModel != null)
            {
                foreach (var blockId in blockIds)
                {
                    foreach (var drawable in bootModel.Drawables)
                    {
                        if (drawable.Id != blockId)
                        {
                            continue;
                        }
                        var meshRenderer = drawable.GetComponent<MeshRenderer>();
                        if (meshRenderer != null)
                        {
                            meshRenderer.enabled = false;
                            Debug.Log("Day1Bootstrap: disabled full-canvas "
                                + "drawable " + blockId
                                + " (alpha2 export artifact).");
                        }
                        break;
                    }
                }
            }
        }

        private void OnEnable()
        {
            if (characterRegistry != null && flow != null) RefreshCharacterStage(true);
        }

        private void OnDisable()
        {
            characterStage?.Suspend();
        }

        private void OnDestroy()
        {
            FlushDeviceAudioPreferences();
            Application.wantsToQuit -= OnJournalQuitRequested;
            characterStage?.Suspend();
            if (cinematicCatalog != null) Destroy(cinematicCatalog);
            if (view != null)
            {
                view.UiAudioRequested -= OnUiAudioRequested;
                view.CommandRequested -= OnCommandRequested;
                view.ForumReplyRequested -= OnForumReplyRequested;
                view.SettingsChanged -= OnSettingsChanged;
                view.ClearSaveRequested -= OnClearSaveRequested;
                view.NewGameRequested -= OnNewGameRequested;
                view.ContinueRequested -= OnContinueRequested;
                view.MenuOpenRequested -= OnMenuOpenRequested;
                view.ManualSaveRequested -= OnManualSaveRequested;
                view.ResetRequested -= OnResetRequested;
                view.QuitRequested -= OnQuitRequested;
                view.DisplayModeToggleRequested -= OnDisplayModeToggleRequested;
                view.DisplayWindowModeSelected -= OnDisplayWindowModeSelected;
                view.ScaleModeToggleRequested -= OnScaleModeToggleRequested;
                view.ScaleModeSelected -= OnScaleModeSelected;
                view.TextSpeedCycleRequested -= OnTextSpeedCycleRequested;
                view.GateAdvanceRequested -= OnGateAdvanceRequested;
                view.CabinetOpenRequested -= OnCabinetOpenRequested;
                view.StoryOpenRequested -= OnStoryOpenRequested;
                view.OpeningRitualCompleted -= OnOpeningRitualCompleted;
                view.HotspotClueDiscovered -= OnHotspotClueDiscovered;
                view.RadioDecoded -= OnRadioDecoded;
                view.DeductionSolved -= OnDeductionSolved;
                view.ModuleIntroSeen -= OnModuleIntroSeen;
                view.TeaMicroReactionChanged -= OnTeaMicroReactionChanged;
                UnbindGalleryViewEvents();
            }
        }

        private void OnForumReplyRequested(string threadId, string body)
        {
            var forum = StreetForumContent.Parse(view.ImportedPageArt.streetForum.text);
            var result = ForumReplySubmission.Submit(flow, content, catalog, forum, saveStore, threadId, body, out var committed);
            if (result.Accepted)
            {
                flow = committed;
                resumableSaveAvailable = true;
                Render();
                view.SetSaveState(Day1SaveState.Saved);
            }
            view.CompleteForumReply(result.Accepted, result.Message);
        }

        private void OnCommandRequested(Day1Command command)
        {
            if (cinematicPlayer != null && cinematicPlayer.IsBlocking && !cinematicAdvanceInProgress) return;
            if (flow == null)
            {
                return;
            }

            // Animation progress is a narrow, ungraded update. It must not clone the growing
            // narrative history twice or reconstruct every tea control on every frame.
            if (command != null && command.Type == Day1CommandType.PrepareTea && command.TeaAction == "tick")
            {
                var tick = flow.Dispatch(command);
                if (tick.Accepted && flow.TryGetTeaPreparationProgress(out var elapsed, out var duration))
                    view.RefreshTeaPreparationProgress(elapsed, duration);
                return;
            }
            var snapshotBefore = flow.Snapshot;
            var result = flow.Dispatch(command);
            if (!result.Accepted)
            {
                Debug.LogWarning("Day1 command rejected: " + result.Message);

                // The log line alone left the player clicking a dead button: the reason
                // now also reaches the on-screen notice, as the web toast does.
                if (view != null)
                {
                    view.ShowNotice(result.Message);
                    if (HasProductionAudio) audioDirector.PlayEffect("sfx.error");
                }

                return;
            }

            Render();
            RefreshPresenterGesture();
            RefreshPresenterExpression();

            var snapshotAfter = flow.Snapshot;
            NotifyProductionAudio(command, result);
            view.ReactToAcceptedGuiCommand(command, snapshotBefore, snapshotAfter);
            characterStage?.ReactToAcceptedCommand(command, snapshotBefore, snapshotAfter, content);
            SyncAmbienceGain();

            if (Day1SavePolicy.ShouldPersist(
                    snapshotBefore, snapshotAfter, snapshotAfter.Settings))
            {
                TrySave();
            }
            else if (Day1SavePolicy.ShouldPersist(snapshotBefore, snapshotAfter))
            {
                // The story reached a milestone the disk did not get. The web lets the
                // topbar say why rather than go silent (main_extended.js:163-166).
                view.SetSaveState(Day1SaveState.AutoSaveOff);
            }
        }

        /// <summary>
        /// Stage 12's 经营 row: close the night that just finished and publish the one after it.
        ///
        /// The transaction is deliberately two-stepped. The candidate is built from the OUTGOING
        /// content, because the completed-night record has to carry the title and the unlocked
        /// recipe of the day the player actually played, and <see cref="Day1Flow"/> reads both off
        /// the content it already holds. Only once that commit is accepted do the guest's three
        /// numbers move to the incoming content's initial values, and only once the incoming flow
        /// has been built without throwing do either member become the live session - so a
        /// rejection anywhere above leaves the online flow, the online content and both slots on
        /// disk exactly as they were.
        /// </summary>
        private void OnGateAdvanceRequested()
        {
            if (flow == null || view == null)
            {
                return;
            }

            var before = flow.Snapshot;
            // Day1Nights.Of is the same reading the boot restore uses, so a snapshot that never
            // carried a day asks for night 2 here too instead of slipping to the first night.
            var targetNight = Day1Nights.Of(before) + 1;
            var hasNext = DayNightContentResolver.TryResolve(
                firstNightContent, nightJson, targetNight, sessionSaveSchemaVersion,
                out var incoming, out var error);
            if (!DayNightAdvancePolicy.CanAdvance(content, before, hasNext, incoming?.gate))
            {
                // The resolver's sentence is developer text - it is what a mis-deployed slot is
                // recognised by in a log. The player hears the refusal the flow gives any command
                // it will not accept, because on the fourth night this branch and the flow's own
                // last-night guard answer the same question with the same words.
                Debug.LogWarning("Day1 command rejected: " + (error ??
                    "Night " + targetNight + ": advance integration inputs are missing."));
                view.ShowNotice(Day1TransitionResult.Reject(null).Message);
                return;
            }

            Day1Flow incomingFlow;
            try
            {
                var candidate = new Day1Flow(content, catalog, before);
                var result = candidate.Dispatch(Day1Command.CommitDayAndAdvance());
                if (!result.Accepted)
                {
                    Debug.LogWarning("Day1 command rejected: " + result.Message);
                    view.ShowNotice(result.Message);
                    return;
                }

                var next = candidate.Snapshot;
                next.trust = incoming.customer.initial.trust;
                next.stress = incoming.customer.initial.stress;
                next.nostalgia = incoming.customer.initial.nostalgia;
                incomingFlow = new Day1Flow(incoming, catalog, next);
            }
            catch (ContentValidationException exception)
            {
                Debug.LogWarning("Day1 command rejected: " + exception.Message);
                view.ShowNotice(exception.Message);
                return;
            }

            content = incoming;
            flow = incomingFlow;
            view.ResetSessionDrafts();

            Render();
            RefreshPresenterGesture();

            // Forced: the cache still names the cue the OUTGOING night was last given, and an
            // incoming night that arrives at the same phase would otherwise be swallowed.
            RefreshPresenterExpression(force: true);
            view.ApplySettings(flow.Snapshot.Settings);
            SyncAmbienceGain();

            var after = flow.Snapshot;
            if (Day1SavePolicy.ShouldPersist(before, after, after.Settings))
            {
                TrySave();
            }
            else if (Day1SavePolicy.ShouldPersist(before, after))
            {
                view.SetSaveState(Day1SaveState.AutoSaveOff);
            }
        }

        /// <summary>
        /// panel. The dispatch is not phase-gated and the write is forced: the value
        /// has to survive the very session in which autosave was turned off
        /// (main_extended.js:1249-1250).
        /// </summary>
        private void OnSettingsChanged(Day1Settings settings)
        {
            if (flow == null || settings == null)
            {
                return;
            }

            // The four-argument factory: the three-argument form builds a block whose tier is its
            // default, so committing a volume would write FramePrimary over the booted tier.
            var result = flow.Dispatch(Day1Command.UpdateSettings(
                settings.AutoSave,
                settings.Tips,
                settings.VolumeForAudio,
                settings.PresenterMode));
            if (!result.Accepted)
            {
                Debug.LogWarning("Day1 command rejected: " + result.Message);
                if (view != null)
                {
                    view.ShowNotice(result.Message);
                }

                return;
            }

            Render();
            SyncAmbienceGain();

            // The tier travels in this same block, so a settings commit is where a changed one
            // would arrive. Nothing on the panel can move it today (Day1View has no widget for
            // it), and CurrentSettings echoes the stored value rather than defaulting it, so in
            // a normal Day 1 session this returns on its first line without touching the chain.
            ApplyPresenterMode();

            TrySave(resumableSaveAvailable);
        }

        private NeonTeahouse.UI.Production.DisplayPreferencesService displayPreferences;
#if UNITY_STANDALONE && !UNITY_EDITOR
        private bool appliedFullScreenInitialized;
        private NeonTeahouse.UI.Production.DisplayWindowMode lastAppliedWindowMode;
#endif
        public NeonTeahouse.UI.Production.DisplayPreferencesService DisplayPreferences => displayPreferences;

        private void InitializeDisplayPreferences(string explicitSaveDirectory)
        {
            if (displayPreferences == null)
            {
                displayPreferences = new NeonTeahouse.UI.Production.DisplayPreferencesService(
                    new NeonTeahouse.UI.Production.JsonDisplayPreferencesStore(explicitSaveDirectory));
                displayPreferences.Initialize();
            }
            ApplyDisplayPreferencesToRuntime(displayPreferences.Current);
        }

        private void OnDisplayModeToggleRequested()
        {
            if (displayPreferences == null) return;
            var next = displayPreferences.Current;
            var mode = next.WindowMode;
            next.WindowMode = mode == NeonTeahouse.UI.Production.DisplayWindowMode.Windowed
                ? NeonTeahouse.UI.Production.DisplayWindowMode.FullScreenWindow
                : mode == NeonTeahouse.UI.Production.DisplayWindowMode.FullScreenWindow
                    ? NeonTeahouse.UI.Production.DisplayWindowMode.ExclusiveFullScreen
                    : NeonTeahouse.UI.Production.DisplayWindowMode.Windowed;
            ApplyAndPersistDisplayPreferences(next);
        }

        private void OnDisplayWindowModeSelected(NeonTeahouse.UI.Production.DisplayWindowMode targetMode)
        {
            if (displayPreferences == null) return;
            var next = displayPreferences.Current;
            next.WindowMode = targetMode;
            ApplyAndPersistDisplayPreferences(next);
        }

        private void OnScaleModeToggleRequested()
        {
            if (displayPreferences == null) return;
            var next = displayPreferences.Current;
            next.fillScreen = !next.fillScreen;
            ApplyAndPersistDisplayPreferences(next);
        }

        private void OnScaleModeSelected(bool fillScreen)
        {
            if (displayPreferences == null) return;
            var next = displayPreferences.Current;
            next.fillScreen = fillScreen;
            ApplyAndPersistDisplayPreferences(next);
        }

        private void OnTextSpeedCycleRequested()
        {
            if (displayPreferences == null) return;
            var next = displayPreferences.Current;
            next.Preset = (NeonTeahouse.UI.Production.TextSpeedPreset)(((int)next.Preset + 1) % 4);
            ApplyAndPersistDisplayPreferences(next);
        }

        private void ApplyAndPersistDisplayPreferences(NeonTeahouse.UI.Production.DisplayPreferences next)
        {
            if (!displayPreferences.TryApply(next, out _) && view != null)
                view.ShowNotice("显示或阅读偏好暂时未能保存，本次仅在当前运行生效。");
            ApplyDisplayPreferencesToRuntime(displayPreferences.Current);
        }

        private void ApplyDisplayPreferencesToRuntime(NeonTeahouse.UI.Production.DisplayPreferences prefs)
        {
            if (prefs == null) return;
#if UNITY_STANDALONE && !UNITY_EDITOR
            var targetMode = prefs.WindowMode;
            var monitorW = Mathf.Max(640, Display.main.systemWidth);
            var monitorH = Mathf.Max(360, Display.main.systemHeight);
            if (!appliedFullScreenInitialized || lastAppliedWindowMode != targetMode)
            {
                if (targetMode == NeonTeahouse.UI.Production.DisplayWindowMode.ExclusiveFullScreen)
                {
                    Screen.SetResolution(monitorW, monitorH, FullScreenMode.ExclusiveFullScreen);
                }
                else if (targetMode == NeonTeahouse.UI.Production.DisplayWindowMode.FullScreenWindow)
                {
                    Screen.SetResolution(monitorW, monitorH, FullScreenMode.FullScreenWindow);
                }
                else
                {
                    var winW = Mathf.Min(1280, Mathf.Max(640, monitorW - 80));
                    var winH = Mathf.RoundToInt(winW * 9f / 16f);
                    if (winH > monitorH - 80)
                    {
                        winH = Mathf.Max(360, monitorH - 80);
                        winW = Mathf.RoundToInt(winH * 16f / 9f);
                    }
                    Screen.SetResolution(winW, winH, FullScreenMode.Windowed);
                }
                appliedFullScreenInitialized = true;
                lastAppliedWindowMode = targetMode;
            }
#endif
            var pixelCanvas = view != null
                ? view.GetComponentInParent<NeonTeahouse.UI.Production.IntegerPixelCanvas>(true)
                : FindAnyObjectByType<NeonTeahouse.UI.Production.IntegerPixelCanvas>(FindObjectsInactive.Include);
            if (pixelCanvas != null)
            {
                pixelCanvas.fillScreen = prefs.fillScreen;
                pixelCanvas.Refresh(true);
            }
            if (view != null)
            {
                view.ConfigureTextSpeed(prefs.Preset);
                view.ConfigureSkipUnread(prefs.SkipUnreadDialogue);
                view.ApplyDisplayPreferences(prefs);
            }
        }

        private void OnQuitRequested()
        {
            if (view != null && !view.CanLeaveJournalNow(OnQuitRequested)) return;
            FlushDeviceAudioPreferences();
            Application.Quit();
        }

        private static bool HasResumablePlayerProgress(Day1Snapshot state)
        {
            if (state == null) return false;
            return state.playerStarted || Day1Nights.Of(state) > 1 ||
                (state.CompletedNights != null && state.CompletedNights.Count > 0) ||
                state.Observed || state.ConversationResolved || state.Brewed || state.JournalSaved ||
                state.OpeningLineIndex > 0 ||
                (state.readNarrativeNodes != null && state.readNarrativeNodes.Count > 0) ||
                (state.Phase != Day1Phase.Intro && state.Phase != Day1Phase.Narrative) ||
                state.NightClosed;
        }

        /// <summary>
        /// The two sentences the web's clear path can end on: the guard in
        /// confirmClearSave() when nothing is stored (main_extended.js:465), and the
        /// refusal in resetGame() when the removal itself fails (:317). Both are shown
        /// through the Stage 3 notice bar, which is this build's toast.
        /// </summary>
        public const string NoSaveNoticeText = "当前没有本地存档";
        public const string ClearFailedNoticeText = "无法清除本地存档，重置失败";

        /// <summary>
        /// Matrix row D7. <c>confirmClearSave</c> (main_extended.js:463-469) asks one
        /// question and <c>resetGame</c> (:314-320) answers it by removing the save and
        /// reloading the page; this is the same three decisions, in the same order, with
        /// the one thing uGUI cannot do - a blocking dialog - replaced by a second click
        /// on the same button:
        ///
        ///   * nothing stored: 当前没有本地存档, and the button does not arm, because
        ///     arming would promise a deletion there is nothing to delete;
        ///   * first click on a real save: arm, and let the button say so;
        ///   * second click: remove the slot. A failure reports 无法清除本地存档，重置失败 and
        ///     leaves the player in the day they were playing, exactly as the web returns
        ///     before its reload (:318); only a removal that worked restarts.
        ///
        /// The restart is the scene load, not a rewound flow: <c>Day1Flow</c> has no
        /// restart, and the whole point of the row is to be back where a boot puts you.
        /// That boot writes its opening snapshot (the D4 rule), so what the disk holds
        /// afterwards is a fresh Day 1, not an empty slot - the old day is gone, which is
        /// the claim, and it is why the settings go back to their defaults with it.
        /// </summary>
        /// <summary>
        /// Removes the session from every place it can actually be, in one order.
        ///
        /// The injected store goes first so a double can still answer for the clear, then the two
        /// real paths this boot learned at Awake: after a campaign restore the store only knows the
        /// campaign file, and the legacy byte-for-byte copy of the same day would otherwise survive
        /// 清除本地存档 and become the slot the next Resolve falls back onto. Equal names and absent
        /// files are harmless; a filesystem refusal is not swallowed here, because Clear, Reset and
        /// NewGame each decide what their own failure means.
        /// </summary>
        private void DeleteSessionSaves()
        {
            saveStore.Delete();

            if (!string.IsNullOrEmpty(legacySavePath))
            {
                File.Delete(legacySavePath);
            }

            if (!string.IsNullOrEmpty(campaignSavePath) &&
                !string.Equals(legacySavePath, campaignSavePath, StringComparison.Ordinal))
            {
                File.Delete(campaignSavePath);
            }
            recoverableJournalCampaignId = null;
        }

        private void OnClearSaveRequested()
        {
            if (view == null || saveStore == null)
            {
                return;
            }

            if (!view.ClearSaveArmed)
            {
                if (!saveStore.HasSave &&
                    (string.IsNullOrEmpty(legacySavePath) || !File.Exists(legacySavePath)) &&
                    (string.IsNullOrEmpty(campaignSavePath) || !File.Exists(campaignSavePath)))
                {
                    view.ShowNotice(NoSaveNoticeText);
                    Debug.Log("Day1Bootstrap was asked to clear a save that is not there.");
                    return;
                }

                view.SetClearSaveArmed(true);
                return;
            }

            if (!view.CanLeaveJournalNow(CompleteConfirmedClearSave)) return;
            CompleteConfirmedClearSave();
        }

        private void CompleteConfirmedClearSave()
        {
            // Answered, either way: the question is spent before the disk is touched, so
            // a failure cannot leave a button still offering to finish a deletion the
            // player already agreed to.
            view.SetClearSaveArmed(false);

            try
            {
                DeleteSessionSaves();
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    "Day1Bootstrap could not remove the local save: " + ex.Message);
                view.ShowNotice(ClearFailedNoticeText);
                return;
            }

            Debug.Log("Day1Bootstrap cleared the local save; reloading the day.");

            // By name rather than by the Scene struct: SceneManager exposes LoadScene only
            // for a scene name / path or a build index - checked against the engine's own
            // Managed/UnityEngine/UnityEngine.CoreModule.xml, after this call failed to
            // compile with a Scene argument. The name is the same whether the day was
            // opened by a boot or by a test's LoadSceneAsync.
            ReloadSessionScene();
        }

        /// <summary>
        /// Row G1's runtime guard on 继续游戏. <c>Button.onClick.Invoke()</c> fires its
        /// listeners whatever <c>interactable</c> says, so the disabled button is only half
        /// of the web's <c>continueGame()</c> check - the other half is here, and it is the
        /// half a test can reach (:436-438, pinned by
        /// Day1MenuPlayModeTests.ContinueButton_PressedWithNothingToResume_KeepsTheDoorAndSaysSo).
        /// </summary>
        public const string NoResumeNoticeText = "还没有可以继续的本地存档";

        /// <summary>
        /// Row G1, the 开始新游戏 half of <c>startNewGame</c> (main_extended.js:421-433), read as
        /// Stage 12's reset to the first night rather than a reset of whatever night is playing:
        /// prepare a fresh first-night flow, remove the session from the store and both real slots,
        /// and only then publish the defaults and write the new day.
        ///
        /// The web's removal is unchecked because its own <c>saveGame()</c> overwrites the file
        /// anyway; here a removal that fails stops the whole operation instead. A fresh write on top
        /// of a slot that could not be cleared would look like a cleared campaign while the other
        /// slot still held the old night, so the player gets 无法清除本地存档，重置失败 and stays in
        /// the day they were playing, with the draft and the menu as they left them.
        /// </summary>
        private void OnNewGameRequested()
        {
            if (view == null || flow == null || saveStore == null)
            {
                return;
            }
            if (!view.CanLeaveJournalNow(OnNewGameRequested)) return;

            // Built before the disk is touched, so a failure below has nothing half-published to
            // leave behind. firstNightContent is the cached day-1 content: on a campaign that has
            // already moved past the first night, <see cref="content"/> no longer answers for it,
            // and Awake sets the cache in the same breath it sets content, so there is no session
            // where the two could disagree here.
            var freshContent = firstNightContent;
            var freshFlow = new Day1Flow(freshContent, catalog);

            try
            {
                DeleteSessionSaves();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Day1Bootstrap could not remove the previous save before " +
                    "starting a new day: " + ex.Message);
                view.ShowNotice(ClearFailedNoticeText);
                return;
            }

            content = freshContent;
            flow = freshFlow;
            characterStage?.Configure(characterRegistry);

            // A new day has nothing to come back to until this write lands, which is what the
            // fresh TrySave below re-earns.
            resumableSaveAvailable = false;
            view.ResetSessionDrafts();
            view.ResetForumDrafts();
            cinematicPlayer?.ResetSession();
            audioDirector?.ResetSession();

            view.CloseMenu();
            if (view.FormalServicePage != null && !flow.Snapshot.openingRitualCompleted)
                view.TriggerOpeningRitual();
            Render();
            if (view.OpeningRitualActive)
                view.OpeningRitual.BringToFront();
            RefreshPresenterGesture();

            // Forced, for the same reason a night change forces it: the cache still names the cue
            // the old night was given, and a reset to the first night's opening face would
            // otherwise be swallowed as a repeat.
            RefreshPresenterExpression(force: true);

            // The new snapshot carries the default settings, so the switches and the
            // ambience gain follow it - the web's syncControlValues() (:427) is the same
            // "the controls describe the day you are now in" step.
            view.ApplySettings(flow.Snapshot.Settings);
            SyncAmbienceGain();

            // A fresh flow carries the default tier, so the chain has to be told before the write.
            ApplyPresenterMode();

            TrySave();
        }

        /// <summary>
        /// Row G1, the 继续游戏 half: <c>continueGame()</c> guards on the disk and then
        /// calls <c>restoreCurrentView()</c> (:435-441), which re-renders what is already
        /// in memory. Nothing is read back here, because the boot that let the button be
        /// live already did the reading.
        /// </summary>
        private void OnContinueRequested()
        {
            if (view == null || flow == null)
            {
                return;
            }

            if (!resumableSaveAvailable)
            {
                view.ShowNotice(NoResumeNoticeText);
                Debug.Log("Day1Bootstrap was asked to continue with nothing to continue to.");
                return;
            }

            view.CloseMenu();
            Render();
            if (CurrentLineCue() != null || Day1Nights.Of(flow.Snapshot) > 1)
            {
                lastGestureLineKey = null;
                lastExpressionLineKey = null;
                RefreshPresenterGesture();
                RefreshPresenterExpression(force: true);
            }
        }

        /// <summary>
        /// Row G5's 主菜单: <c>showMainMenu()</c> (:393-398) re-renders the menu state and
        /// swaps the view. The session is untouched - which is the whole claim the row
        /// makes, and the reason the coming back through 继续游戏 lands on the same line.
        /// </summary>
        private void OnMenuOpenRequested()
        {
            if (view == null)
            {
                return;
            }

            characterStage?.SuspendForOverlay();
            view.ShowMenu(resumableSaveAvailable);
            RefreshProductionAudio(flow?.Snapshot);
        }

        /// <summary>
        /// Row G5's 保存: <c>saveGame({ notify: true, force: true })</c> (:1278), so the
        /// click is not gated by the autosave switch and a landing write is announced.
        /// <see cref="TrySave"/> is what moves the topbar to 已保存.
        ///
        /// On failure this build's toast says 保存失败, not the web's 本地存储不可用，进度未保存
        /// (:175). The longer sentence needs a glyph outside the shipped 572-codepoint
        /// corpus, and rewriting the corpus for a string no test can reach is not this
        /// batch's trade; the topbar reading is the one row D8 already proves.
        /// </summary>
        private void OnManualSaveRequested()
        {
            if (view == null || flow == null)
            {
                return;
            }

            var saved = TrySave();
            if (saved) saved = view.TrySaveJournalDrafts(out _);
            if (!saved) view.SetSaveState(Day1SaveState.Failed);
            view.ShowNotice(saved ? Day1View.ManualSaveNoticeText : Day1View.SaveStateFailedText);
            if (saved) view.NotifyGuiSaveSucceeded(true);
        }

        /// <summary>
        /// Row G5's 重置: <c>resetGame</c> is wired straight to the button
        /// (main_extended.js:1279) with no <c>confirmClearSave</c> in front of it, so this
        /// clears on the first click while the settings page keeps the two-click arm row D7
        /// had to invent. A removal that fails reports and stays in the day, as the web's
        /// early return does (:317-319); only a removal that worked restarts, and the
        /// reboot's own door is what says there is nothing left to continue.
        /// </summary>
        private void OnResetRequested()
        {
            if (view == null || saveStore == null)
            {
                return;
            }
            if (!view.CanLeaveJournalNow(OnResetRequested)) return;
            if (!view.ResetArmed)
            {
                view.SetResetArmed(true);
                view.ShowNotice("再次点击「确认重置」将清空本地存档并重开。");
                return;
            }
            view.SetResetArmed(false);

            try
            {
                DeleteSessionSaves();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Day1Bootstrap could not remove the local save: " + ex.Message);
                view.ShowNotice(ClearFailedNoticeText);
                return;
            }

            resumableSaveAvailable = false;
            Debug.Log("Day1Bootstrap reset the demo through the topbar; reloading the day.");
            ReloadSessionScene();
        }

        /// <summary>
        /// Row G3's door. The view reports which one was pressed and stops there, because the
        /// cards need the tea catalog and the live snapshot and neither lives with it; this is
        /// where both are, so <see cref="Day1Cabinet.Cards"/> runs here and the panel is filled
        /// from the answer.
        ///
        /// Read-only by design: pressing through the shelf dispatches no command, saves nothing
        /// and cannot fail, which is the web's shape too - neither <c>renderMenuCabinet</c>
        /// (main_extended.js:376) nor <c>renderRecipes</c> (:1023) reaches <c>saveGame</c>.
        /// </summary>
        private void OnCabinetOpenRequested(Day1CabinetEntry entry)
        {
            if (view == null || flow == null)
            {
                return;
            }

            view.OpenCabinet(
                entry,
                Day1Cabinet.Cards(content, catalog, flow.Snapshot, entry));
            if (HasProductionAudio) audioDirector.PlayEffect("sfx.drawer");
        }

        /// <summary>
        /// Row G2. Exactly the shelf's division: the view says 剧情回顾 was pressed and stops,
        /// because whether a night is remembered at all is a reading of <c>state.dayGrades</c>
        /// (main_extended.js:371) and the grades are the snapshot's, which lives here.
        /// <see cref="Day1StoryRecap.Rows"/> answers and the page is laid out from the answer.
        ///
        /// Read-only for the web's own reason: <c>renderStoryRecap</c> (:369-374) writes innerHTML
        /// and touches nothing else, and neither it nor <c>openMenuPage</c> (:384) reaches
        /// <c>saveGame</c> - so a recap visit cannot fail, cannot store, and cannot need a Render.
        /// </summary>
        private void OnStoryOpenRequested()
        {
            if (view == null || flow == null)
            {
                return;
            }

            view.OpenStoryRecap(Day1StoryRecap.Rows(content, flow.Snapshot));
            if (HasProductionAudio) audioDirector.PlayEffect("sfx.paper");
        }

        private void OnOpeningRitualCompleted()
        {
            if (flow == null) return;
            flow.MarkOpeningRitualCompleted();
            RefreshCinematicPresentation();
            if (Day1SavePolicy.ShouldAutoPersist(flow.Snapshot.Settings)) TrySave();
        }

        private void OnHotspotClueDiscovered(string clueId)
        {
            if (flow == null) return;
            if (flow.RecordHotspotClue(clueId) && Day1SavePolicy.ShouldAutoPersist(flow.Snapshot.Settings))
                TrySave();
        }

        private void OnRadioDecoded(int day)
        {
            if (flow == null) return;
            if (flow.RecordRadioDecoded(day) && Day1SavePolicy.ShouldAutoPersist(flow.Snapshot.Settings))
                TrySave();
        }

        private void OnDeductionSolved(int day)
        {
            if (flow == null) return;
            if (flow.RecordDeductionSolved(day) && Day1SavePolicy.ShouldAutoPersist(flow.Snapshot.Settings))
                TrySave();
        }

        private void OnModuleIntroSeen(string moduleId)
        {
            if (flow == null) return;
            if (flow.RecordModuleIntroSeen(moduleId) && Day1SavePolicy.ShouldAutoPersist(flow.Snapshot.Settings))
                TrySave();
        }

        private void OnTeaMicroReactionChanged(NeonTeahouse.UI.Production.TeaAromaZone zone, int temperature)
        {
            if (characterStage != null)
                characterStage.ApplyTeaPreparationMicroReaction(zone, temperature);
        }

        private void BindNightArt(Day1Snapshot snapshot)
        {
            var evidence = view.EvidenceArt == null ? null :
                view.EvidenceArt.GetComponent<UnityEngine.UI.Image>();
            var journal = view.JournalArt == null ? null :
                view.JournalArt.GetComponent<UnityEngine.UI.Image>();
            if (!legacyArtCaptured)
            {
                legacyEvidenceSprite = evidence == null ? null : evidence.sprite;
                legacyJournalSprite = journal == null ? null : journal.sprite;
                legacyArtCaptured = true;
            }

            var day = Day1Nights.Of(snapshot);
            if (evidence != null)
            {
                evidence.sprite = SelectNightArt(nightEvidenceSprites, day, legacyEvidenceSprite);
                var modal = snapshot.Phase == Day1Phase.Brewing ||
                    snapshot.Phase == Day1Phase.Feedback ||
                    snapshot.Phase == Day1Phase.Backroom ||
                    snapshot.Phase == Day1Phase.SliceComplete;
                evidence.gameObject.SetActive(evidence.sprite != null && snapshot.Observed && !modal);
            }

            if (journal != null)
            {
                journal.sprite = SelectNightArt(nightJournalSprites, day, legacyJournalSprite);
                journal.gameObject.SetActive(journal.sprite != null);
            }
        }

        private static Sprite SelectNightArt(Sprite[] sprites, int day, Sprite legacy)
        {
            // Scenes baked before these arrays existed retain their Day 1 defaults only.
            if (sprites == null || sprites.Length == 0)
            {
                return day == Day1Nights.FirstNight ? legacy : null;
            }

            var index = day - Day1Nights.FirstNight;
            return index >= 0 && index < sprites.Length ? sprites[index] : null;
        }

        private void LoadNightCueTable()
        {
            var day = Day1Nights.Of(flow.Snapshot);
            var index = day - Day1Nights.FirstNight;
            var asset = nightCueJson != null && index >= 0 && index < nightCueJson.Length
                ? nightCueJson[index] : null;
            if (ReferenceEquals(cueContent, content) && cueAsset == asset)
            {
                return;
            }

            cueContent = content;
            cueAsset = asset;
            cueTable = null;
            lastGestureLineKey = null;
            lastExpressionLineKey = null;
            if (asset == null)
            {
                return;
            }

            try
            {
                var candidate = Day1CueTable.Load(asset.name, asset.text);
                if (candidate.Day != day)
                {
                    throw new ContentValidationException("Cue table belongs to a different night.");
                }
                var errors = candidate.ValidateAgainst(content);
                if (errors.Count > 0)
                {
                    throw new ContentValidationException(string.Join("; ", errors));
                }
                cueTable = candidate;
            }
            catch (ContentValidationException exception)
            {
                Debug.LogWarning("Day1Bootstrap cue table rejected: " + exception.Message);
            }
        }

        private DayCueEntry CurrentLineCue()
        {
            return cueTable != null && view != null &&
                cueTable.TryGet(view.CurrentDialogueLineKey, out var entry) ? entry : null;
        }

        private NarrativeBackgroundPresenter narrativeBackground;

        private void RefreshNarrativeBackground(Day1Snapshot state)
        {
            if (content.narrative == null) return;
            if (narrativeBackground == null)
            {
                foreach (var renderer in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
                {
                    if (renderer.gameObject.scene != gameObject.scene || renderer.gameObject.name != "Day1Background") continue;
                    narrativeBackground = renderer.GetComponent<NarrativeBackgroundPresenter>();
                    if (narrativeBackground == null)
                        narrativeBackground = renderer.gameObject.AddComponent<NarrativeBackgroundPresenter>();
                    narrativeBackground.Configure(renderer);
                    break;
                }
            }
            if (narrativeBackground != null)
            {
                view.BindBackgroundTransitions(narrativeBackground);
                narrativeBackground.BindDialogueView(view);
                narrativeBackground.Refresh(content, state);
            }
        }

        private void Render()
        {
            var state = flow.Snapshot;
            stageSnapshot = state;
            stageSnapshotOwner = flow;
            stageSnapshotRevision = flow.PresentationRevision;
            RefreshNarrativeBackground(state);
            if (view.DeferStagePresentation(() => { if (this != null) Render(); })) return;
            LoadNightCueTable();
            DayNightContentResolver.TryResolve(firstNightContent, nightJson,
                Day1Nights.Of(state) + 1, sessionSaveSchemaVersion,
                out var nextContent, out _);
            view.SetNextNightGate(nextContent?.gate);
            BindNightArt(state);
            view.Render(state, content);
            RefreshProductionAudio(state);

            // Rows C5/C6: the shelf's data follows the day. The web gets this from renderRecipes()
            // running inside renderBackroomState (main.js:179) on every visit, which rewrites both
            // the cards and the hotspot's live count; here the count has to be current even for a
            // backroom the player never clicks into. The entry comes back off the view rather than
            // being chosen here, so a panel that is already up keeps the heading its player is
            // reading instead of being rewritten under them.
            view.UpdateCabinet(
                view.CabinetEntry,
                Day1Cabinet.Cards(content, catalog, state, view.CabinetEntry));
            RefreshCharacterStage();
            RefreshCinematicPresentation();
        }

        private Day1Snapshot stageSnapshot;
        private Day1Flow stageSnapshotOwner;
        private ulong stageSnapshotRevision;
        private int stageVisibility;
        private string stageDialogueKey;
        private CharacterStagePresenter stageSnapshotTarget;
        private ulong stageLifecycleRevision;

        private int StageVisibility()
        {
            if (view == null) return 0;
            return (view.MenuVisible ? 1 : 0) | (view.StoryVisible ? 2 : 0) | (view.CabinetVisible ? 4 : 0) |
                (view.DialoguePanel != null && view.DialoguePanel.activeInHierarchy ? 8 : 0) |
                (view.ActionPanel != null && view.ActionPanel.activeInHierarchy ? 16 : 0) |
                (view.TeaPanel != null && view.TeaPanel.activeInHierarchy ? 32 : 0) |
                (view.FeedbackPanel != null && view.FeedbackPanel.activeInHierarchy ? 64 : 0) |
                (view.BackroomPanel != null && view.BackroomPanel.activeInHierarchy ? 128 : 0);
        }

        private void RefreshCharacterStage(bool force = false)
        {
            if (view != null && view.StageTransitionAwaitingBlack) return;
            if (characterRegistry == null || characterStage == null || flow == null || view == null) return;
            if (force || stageSnapshot == null || stageSnapshotOwner != flow || stageSnapshotRevision != flow.PresentationRevision)
            {
                stageSnapshot = flow.Snapshot;
                stageSnapshotOwner = flow;
                stageSnapshotRevision = flow.PresentationRevision;
            }
            stageVisibility = StageVisibility();
            stageDialogueKey = view.CurrentDialogueLineKey;
            stageSnapshotTarget = characterStage;
            stageLifecycleRevision = characterStage.PresentationLifecycleRevision;
            characterStage.Refresh(stageSnapshot, content, view, CurrentLineCue(), force);
        }

        private void Update()
        {
            view?.TickJournalDraft(Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Escape) && view != null)
            {
                if (view.CancelJournalDeparturePrompt()) return;
                if (view.HandleEscapeKey()) return;
            }
            if (characterRegistry != null && characterStage != null && flow != null && view != null &&
                (stageSnapshotTarget != characterStage || stageLifecycleRevision != characterStage.PresentationLifecycleRevision ||
                 stageSnapshotOwner != flow || stageSnapshotRevision != flow.PresentationRevision ||
                 stageVisibility != StageVisibility() || stageDialogueKey != view.CurrentDialogueLineKey))
                RefreshCharacterStage();
        }

        private void RefreshPresenterGesture()
        {
            if (characterRegistry != null)
            {
                RefreshCharacterStage();
                return;
            }
            framePresenter?.SetNight(Day1Nights.Of(flow.Snapshot));
            if (presenter == null)
            {
                return;
            }

            var cue = CurrentLineCue();
            if (cue != null && presenter is ITaggableCharacterPresenter tagged)
            {
                if (lastGestureLineKey == cue.lineKey)
                {
                    return;
                }
                lastGestureLineKey = cue.lineKey;
                phaseExpressionInterrupted = true;
                if (cue.HasGesture)
                {
                    tagged.PlayTaggedMotion(cue.gestureTag, false);
                    return;
                }
            }
            else
            {
                lastGestureLineKey = null;
            }

            switch (flow.Snapshot.Phase)
            {
                case Day1Phase.Conversation:
                    presenter.PlayGesture(CharacterGesture.Listen);
                    break;
                case Day1Phase.Brewing:
                case Day1Phase.Feedback:
                    presenter.PlayGesture(CharacterGesture.Pressure);
                    break;
                case Day1Phase.Departure:
                case Day1Phase.Backroom:
                    presenter.PlayGesture(CharacterGesture.Resolve);
                    break;
                default:
                    presenter.PlayIdle();
                    break;
            }
        }

        /// <summary>
        /// Row E4's runtime caller: the phase the day just reached decides the expression, through
        /// the table in <see cref="Day1ExpressionCue"/>, and it is asked for only when the table's
        /// answer changes. A repeat request is not harmless - both routes read it as a new cue, the
        /// frame route by restarting the baked ramp - and inside one phase the player's own clicks
        /// are accepted commands, so this guard is what keeps a single arrival at 交谈 to a single
        /// accent.
        ///
        /// Called after <see cref="RefreshPresenterGesture"/> and never before it: the gesture
        /// chooses the body and the expression then lays a face over its first frames, which is
        /// the order the accent reads correctly in (先变脸、再动身). Swapping the two would have the
        /// motion cut to its new cue at the same instant the face starts fading in, and the frame
        /// route's pause-under-the-expression would hide the gesture's opening.
        ///
        /// <paramref name="force"/> exists for the moments when the cached answer belongs to a state
        /// the screen has left behind: a tier change, a published incoming night, and a reset to a
        /// fresh first night. The cache says what the bootstrap asked the presenter that was then on
        /// screen, so after any of those three the new one has never been told the cue the day is
        /// on, and the guard would swallow the only request that matters - an incoming night that
        /// opens at the same phase the outgoing one closed on would otherwise arrive faceless.
        /// </summary>
        private void RefreshPresenterExpression(bool force = false)
        {
            if (characterRegistry != null)
            {
                RefreshCharacterStage(force);
                return;
            }
            if (presenter == null)
            {
                return;
            }

            var cue = CurrentLineCue();
            if (cue != null && cue.HasExpression && presenter is ITaggableCharacterPresenter tagged)
            {
                if (force || lastExpressionLineKey != cue.lineKey)
                {
                    tagged.PlayTaggedExpression(cue.expressionTag);
                    lastExpressionLineKey = cue.lineKey;
                    taggedExpressionActive = true;
                    phaseExpressionInterrupted = false;
                }
                return;
            }

            lastExpressionLineKey = null;
            var snapshot = flow.Snapshot;
            var requested = Day1ExpressionCue.ForPhase(snapshot.Phase, snapshot.Grade);
            if (!force && !taggedExpressionActive && !phaseExpressionInterrupted &&
                requested == lastRequestedExpression)
            {
                return;
            }

            taggedExpressionActive = false;
            phaseExpressionInterrupted = false;
            lastRequestedExpression = requested;
            presenter.SetExpression(requested);
        }

        /// <summary>
        /// Writes the live snapshot and moves the topbar reading to match.
        ///
        /// <paramref name="countsAsPlayerProgress"/> is the row G1 bookkeeping: a write the
        /// player earned - through a click, a milestone or a manual 保存 - is a save there
        /// is something to come back to, while the D4 opening write a saveless boot makes
        /// for itself is not. Only a write that landed flips the flag, so a disk this build
        /// could not touch cannot arm 继续游戏 either.
        /// </summary>
        private bool TrySave(bool countsAsPlayerProgress = true)
        {
            if (saveStore == null)
            {
                return false;
            }

            try
            {
                if (countsAsPlayerProgress) flow.MarkPlayerStarted();
                var state = flow.Snapshot;
                saveStore.Save(state);
                recoverableJournalCampaignId = state.CampaignId;
                Debug.Log("Day1Bootstrap saved at phase " + state.Phase);
                if (view != null)
                {
                    view.SetSaveState(Day1SaveState.Saved);
                }

                if (countsAsPlayerProgress)
                {
                    resumableSaveAvailable = true;
                }

                if (countsAsPlayerProgress && view != null) view.NotifyGuiSaveSucceeded();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("Day1Bootstrap save failed: " + ex.Message);
                if (view != null)
                {
                    view.SetSaveState(Day1SaveState.Failed);
                }

                return false;
            }
        }
    }
}
