using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// What the save indicator says. The web has one span in its topbar
    /// (index.html:134) that takes exactly these four readings at
    /// main_extended.js:164-174, so the Unity build names them instead of scattering
    /// the literals over the write path.
    /// </summary>
    public enum Day1SaveState
    {
        Unsaved,
        Saved,
        AutoSaveOff,
        Failed
    }

    public sealed partial class Day1View : MonoBehaviour
    {
        public event Action<Day1Command> CommandRequested;

        /// <summary>
        /// Raised once per deliberate settings interaction: a switch the player moved,
        /// or a slider they let go of. Dragging the volume does not raise it, because the
        /// write behind a settings change is forced past the autosave switch and would
        /// otherwise hit the disk on every tick of the handle.
        /// </summary>
        public event Action<Day1Settings> SettingsChanged;

        /// <summary>
        /// Raised on every click of the settings page's 清除本地存档 button, including
        /// the click that only arms the confirmation. Deciding what a click means - is
        /// there a save to clear at all, is this the second one - belongs to
        /// <c>Day1Bootstrap</c>, which is the only side holding the save store; the view
        /// reports the press and, through <see cref="SetClearSaveArmed"/>, shows the
        /// answer. That is the web's split too, where the button calls
        /// confirmClearSave() and the function decides (main_extended.js:1248, :463-469).
        /// </summary>
        public event Action ClearSaveRequested;

        /// <summary>
        /// Rows G1/G5 (Stage 6): the five reports of the front door and the top bar.
        /// They are deliberately not <see cref="Day1Command"/>s. The web's menu is a
        /// view switch, not a story beat (main_extended.js:393-441 never touches the
        /// phase machine), and row A1 has already been judged on the ten-phase
        /// enumeration, so adding a Menu phase would reopen a closed row. The view
        /// therefore says "this button was pressed" and <c>Day1Bootstrap</c>, which is
        /// the only side holding the save store and the scene, decides what that means -
        /// the same split rows D7 and D8 already use.
        /// </summary>
        public event Action NewGameRequested;

        public event Action ContinueRequested;

        public event Action MenuOpenRequested;

        public event Action ManualSaveRequested;
        public event Action<string> UiAudioRequested;

        public event Action ResetRequested;

        public event Action QuitRequested;
        public event Action DisplayModeToggleRequested;
        public event Action<NeonTeahouse.UI.Production.DisplayWindowMode> DisplayWindowModeSelected;
        public event Action ScaleModeToggleRequested;
        public event Action<bool> ScaleModeSelected;
        public event Action TextSpeedCycleRequested;

        /// <summary>
        /// Row G3 (Stage 7): which of the two doors the player used. These are reports, not
        /// <see cref="Day1Command"/>s, for the same reason as the menu's five: opening the shelf
        /// means laying out cards, and the cards come out of the tea catalog plus the snapshot -
        /// both of which live with <c>Day1Bootstrap</c>. The view therefore says "茶柜 was pressed,
        /// from this door" and lets the bootstrap answer with
        /// <see cref="OpenCabinet"/>; <see cref="CabinetCloseRequested"/> is the same report on
        /// the way out, which is what lets the bootstrap stop refreshing a shelf nobody is looking
        /// at.
        /// </summary>
        public event Action<Day1CabinetEntry> CabinetOpenRequested;

        public event Action CabinetCloseRequested;

        /// <summary>
        /// Row G2 (Stage 10): the recap page's two reports, shaped exactly like the shelf's. The
        /// rows need the content file and the live snapshot - <c>state.dayGrades</c> is what decides
        /// whether a night is remembered at all (main_extended.js:371) - and neither lives with the
        /// view, so the card says "剧情回顾 was pressed" and <c>Day1Bootstrap</c> answers with
        /// <see cref="OpenStoryRecap"/>. The page's own 返回 closes locally before reporting, and
        /// that report has no subscriber for the shelf's stated reason (Day1Bootstrap.cs:176-180):
        /// leaving a read-only page stores nothing and changes nothing.
        /// </summary>
        public event Action StoryOpenRequested;

        public event Action StoryCloseRequested;

        [SerializeField] private Text statusText;
        [SerializeField] private Text dialogueText;
        [SerializeField] private Text announcerText;
        [SerializeField] private Button advanceButton;
        [SerializeField] private Button observeButton;
        [SerializeField] private Button conversationButton;
        [SerializeField] private Button brewButton;
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private GameObject choicesPanel;
        [SerializeField] private GameObject actionPanel;
        [SerializeField] private GameObject teaPanel;
        [SerializeField] private GameObject feedbackPanel;
        [SerializeField] private GameObject backroomPanel;
        [SerializeField] private Text feedbackGradeText;
        [SerializeField] private Text feedbackTeaText;
        [SerializeField] private Text feedbackDetailText;
        [SerializeField] private Text feedbackMemoryText;
        [SerializeField] private InputField journalInput;
        [SerializeField] private Button saveJournalButton;
        [SerializeField] private GameObject placeholderNotice;
        [SerializeField] private Sprite actionButtonSprite;
        [SerializeField] private Sprite actionButtonHoverSprite;
        [SerializeField] private Sprite actionButtonPressedSprite;
        [SerializeField] private Sprite actionButtonDisabledSprite;
        [SerializeField] private Sprite observeIcon;
        [SerializeField] private Sprite talkIcon;
        [SerializeField] private Sprite brewIcon;
        [SerializeField] private Sprite primaryButtonSprite;
        [SerializeField] private Sprite choiceButtonSprite;

        // 界面字体资产。为 null 时 Day1View.LoadFont 回退到系统字体链——这是有意的：
        // 字体是 2026-09-21 才接进来的维度，缺资产时界面必须仍然可读，而不是全线空白。
        [SerializeField] private Font uiFont;
        [SerializeField] private Sprite[] baseSprites = new Sprite[4];
        [SerializeField] private Sprite[] addonSprites = new Sprite[4];

        // Rows B4 / B16: the observation evidence figure and the backroom journal page
        // art. Both ships are in the project (Art/Day1/evidence/, Art/Day1/journal/) and
        // reached the screen in the web prototype long before they reached this one, so
        // the sprites come in through the builder the same way the tea icons do - and a
        // missing reference degrades to "no picture", never to an empty frame.
        [SerializeField] private Sprite evidenceSprite;
        [SerializeField] private Sprite journalArtSprite;
        [SerializeField] private Image evidenceArtImage;
        [SerializeField] private Image journalArtImage;
        [SerializeField] private GameObject sceneHeaderPanel;
        [SerializeField] private Text sceneTitleText;
        [SerializeField] private Text sceneSubtitleText;
        [SerializeField] private Text sceneMetaText;
        [SerializeField] private Text sceneDescriptionText;
        [SerializeField] private GameObject contextPanel;
        [SerializeField] private Text moodText;
        [SerializeField] private Text clueText;
        [SerializeField] private Text anchorTitleText;
        [SerializeField] private Text[] anchorFactTexts = new Text[0];
        [SerializeField] private Text anchorBoundaryText;
        [SerializeField] private Text dialogueProgressText;
        [SerializeField] private Text teaPreviewNameText;
        [SerializeField] private Text teaPreviewText;
        [SerializeField] private Text feedbackTitleText;
        [SerializeField] private Text feedbackBodyText;
        [SerializeField] private Text backroomPromptText;
        [SerializeField] private Text journalPlaceholderText;
        [SerializeField] private GameObject noticePanel;
        [SerializeField] private Text noticeText;
        [SerializeField] private Button temperatureLowerButton;
        [SerializeField] private Button temperatureRaiseButton;
        [SerializeField] private Text temperatureValueText;
        [SerializeField] private Button steepLowerButton;
        [SerializeField] private Button steepRaiseButton;
        [SerializeField] private Text steepValueText;

        // Stage 6, rows G1/G5. Declared before settingsPanel because the menu plate is
        // built ahead of it: uGUI has no z for siblings, so creation order *is* the
        // layering, and the settings page has to be able to open on top of the door
        // (the web's two views are mutually exclusive; this build stacks them).
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button menuContinueButton;
        [SerializeField] private Text menuSaveHintText;
        [SerializeField] private Button menuSettingsButton;
        [SerializeField] private Button topMenuButton;
        [SerializeField] private Button topSaveButton;
        [SerializeField] private Button topResetButton;

        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button settingsCloseButton;
        [SerializeField] private Toggle autoSaveToggle;
        [SerializeField] private Toggle tipsToggle;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValueText;
        [SerializeField] private Text dangerHeadingText;
        [SerializeField] private Button clearSaveButton;
        [NonSerialized] private Text displayModeLabel;
        [NonSerialized] private Button displayModeButton;
        [NonSerialized] private Button displayModeBorderlessButton;
        [NonSerialized] private Button displayModeWindowedButton;
        [NonSerialized] private Text scaleModeLabel;
        [NonSerialized] private Button scaleModeButton;
        [NonSerialized] private Button scaleModePixelButton;
        [NonSerialized] private Text textSpeedLabel;
        [NonSerialized] private Button textSpeedButton;
        [NonSerialized] private NeonTeahouse.UI.Production.DisplayPreferences lastDisplayPreferences;
        [SerializeField] private Text saveStateText;
        [SerializeField] private Text tipActionLabel;
        [SerializeField] private Text tipHiddenLabel;
        [SerializeField] private Text tipStatusNote;

        // Rows C5/C6/G3 (Stage 7): the tea cabinet. The card pictures come in as a path/sprite
        // pair rather than an array indexed by position, because the paths are tea.json's own
        // strings and a reordered or edited data file must not silently move a picture from one
        // card to another; a path nobody registered draws nothing, which is the degradation rows
        // B4/B16 already chose for the other two figures.
        [SerializeField] private string[] cabinetArtPaths = new string[0];
        [SerializeField] private Sprite[] cabinetArtSprites = new Sprite[0];

        // The two doors. menuCabinetButton hangs off the menu plate and backroomCabinetButton off
        // the backroom page, next to the journal art, because that is where the web puts them
        // (index.html:102, :237) - the panel they open is a third node that belongs to neither.
        [SerializeField] private Button menuCabinetButton;
        [SerializeField] private Text menuCabinetHintText;
        [SerializeField] private Button backroomCabinetButton;
        [SerializeField] private Text backroomCabinetHintText;
        [SerializeField] private Text cabinetHotspotStatusText;

        // Row 3.2's 经营 row. Plain private fields, not [SerializeField], because Build() creates the
        // three nodes rather than receiving them. The baked scene keeps the nodes as hierarchy but
        // no reference to them, so <see cref="WireGateControls"/> re-finds them by name on a load -
        // without that step the shipped scene's row could never be shown and its button would carry
        // no click handler at all, since a listener added while the builder ran is not something the
        // scene file stores.
        private Text gateTitleText;
        private Text gateDescriptionText;
        private Button gateButton;
        private GameObject[] gateRowObjects;
        private GateContent lastGate;

        [SerializeField] private GameObject cabinetPanel;
        [SerializeField] private Text cabinetLocationText;
        [SerializeField] private Text cabinetTitleText;
        [SerializeField] private Text cabinetHintText;
        [SerializeField] private Text cabinetSummaryText;
        [SerializeField] private Button cabinetBackButton;
        [SerializeField] private GameObject cabinetCardRoot;

        // Rebuilt from scratch on every refresh: the web writes innerHTML, which cannot
        // accumulate, and a card that survived a rebuild is the failure mode to design out.
        private readonly List<GameObject> cabinetCards = new List<GameObject>();
        private Day1CabinetEntry cabinetEntry = Day1CabinetEntry.Menu;

        // Row G2 (Stage 10): the recap page. One door instead of the shelf's two, because
        // #storyPage has exactly one trigger in the web - the menu's card (:101, bound at
        // index.html:1243) - and no backroom hotspot copies it. The rows are rebuilt from scratch
        // on every open, for the same reason the cards are: :384 calls renderStoryRecap() on every
        // visit and innerHTML cannot accumulate a stale night.
        [SerializeField] private Button menuStoryButton;
        [SerializeField] private Text menuStoryHintText;
        [SerializeField] private GameObject storyPanel;
        [SerializeField] private Text storyLocationText;
        [SerializeField] private Text storyTitleText;
        [SerializeField] private Text storyHintText;
        [SerializeField] private Button storyBackButton;
        [SerializeField] private GameObject storyRowRoot;
        private readonly List<GameObject> storyRows = new List<GameObject>();

        private readonly List<Button> choiceButtons = new List<Button>();
        private readonly List<Text> choiceLabels = new List<Text>();
        private readonly List<Button> baseButtons = new List<Button>();
        private readonly List<Button> addonButtons = new List<Button>();
        private readonly List<Button> temperatureButtons = new List<Button>();
        private readonly List<Button> steepButtons = new List<Button>();
        private string[] lastChoiceIds = new string[4];

        private static readonly string[] BaseIds =
            { "white", "longjing", "oolong", "black" };
        private static readonly string[] AddonIds =
            { "osmanthus", "honey", "mint", "aged_peel" };
        private static readonly int[] Temperatures = { 70, 80, 90 };
        private static readonly int[] SteepSeconds = { 30, 60, 90 };

        // The web prototype drives the two brewing axes with range inputs that cover
        // 70-90 degrees and 30-90 seconds at step 1 (index.html:214-218), while the
        // presets above are the tea.json anchor points. Both are kept: the presets are
        // the one-tap shortcut, the steppers reach every value the web can express.
        public const int MinimumTemperature = 70;
        public const int MaximumTemperature = 90;
        public const int MinimumSteepSeconds = 30;
        public const int MaximumSteepSeconds = 90;

        // main_extended.js:127-132 hides the toast 2200 ms after it is shown.
        public const float NoticeDurationSeconds = 2.2f;

        // The three labels body.no-tips makes invisible (index.html:71: .action-tip,
        // .hidden-label, .status-note). Their text is the web's, verbatim.
        public const string TipActionText = "";
        public const string TipHiddenText = "";
        public const string TipStatusNoteText = "";

        // The four readings of #saveState, from main_extended.js:164-174.
        public const string SaveStateUnsavedText = "未保存";
        public const string SaveStateSavedText = "已保存";
        public const string SaveStateAutoSaveOffText = "自动保存关闭";
        public const string SaveStateFailedText = "保存失败";

        // The settings page rows, index.html:119-120, subtitles included.
        public const string SettingsTitle = "设置";
        public const string AutoSaveLabel = "自动保存";
        public const string AutoSaveHint = "";
        public const string TipsLabel = "文字提示";
        public const string TipsHint = "";
        public const string VolumeLabel = "音量";

        // The danger box at the bottom of the web's settings page (index.html:122), and
        // the two states of its one button. The second label is where this build replaces
        // window.confirm: uGUI cannot block for an answer, so the button asks in its own
        // text and the next click is the reply.
        public const string DangerHeading = "危险操作";
        public const string ClearSaveLabel = "清除本地存档";
        public const string ClearSaveConfirmLabel = "再次点击确认清除";

        // Rows G1/G5 (Stage 6): the front door and the top bar, in the web's own words.
        // Every literal the menu shows is written here in one go, because the required-
        // glyph corpus (TEST/PlayMode/Day1RequiredGlyphCorpus.cs) is generated from the
        // Runtime string literals - a second batch of copy would mean a second coverage
        // run, and the first one's report would already be history.
        //
        // The hero keeps the web's heading and its one line of copy (index.html:92-93);
        // the eyebrow, the card icon and the version line are Latin or glyph-art and are
        // not rebuilt here. The 第 1 日 in the hint is literal, not a day counter: this is
        // a Day 1 slice, and the web's `第 ${state.day} 日` with its · 已完成 / · 后室
        // suffixes (main_extended.js:365-366) is row G2's business.
        //
        // Stage 10 read that last clause again and it is wrong: :365-366 is renderMenuState, the
        // menu's own hint line, and its suffixes are already registered as one of the reasons G1
        // is 部分 rather than 等价 (matrix Stage 6 addendum). Row G2 is the recap page, which is a
        // different function (:369-374) and shipped with this batch. The hint above stays literal
        // for the reason G1's addendum gives - this slice has one day - not for the reason this
        // comment invented.
        public const string MenuTitle = "代号零  长安茶忆录";
        public const string MenuTagline = "灯亮着，就还有回来的人。";
        public const string MenuNewGameLabel = "开始新游戏";
        public const string MenuContinueLabel = "继续游戏";
        public const string MenuSaveHintAbsentText = "尚无存档";
        public const string MenuSaveHintPresentText = "已有存档";
        public const string MenuQuitLabel = "退出游戏";
        public const string TopResetConfirmLabel = "确认重置";

        // The two .menu-grid cards this build can back with behaviour. 剧情回顾 stays absent
        // because it lists the Day 2-4 recap and this slice has one day (row G2); 茶柜 shipped in
        // Stage 7, once TeaCatalog parsed the recipe section of tea.json that was already sitting
        // in the data file unread (rows C5/C6/G3). The cards' icons are glyph art, and each
        // caption sits under its button instead of inside it because CreateButton's label is
        // stretched and centred, so a second line inside would land on top of it.
        //
        // Stage 10 re-judged this and the second sentence was half wrong: the recap's Day 1 text
        // was already in day1.json (recapTitle / recap / clue), so the card was not waiting on
        // content but on a panel. All three of index.html:101-103 now ship, in the web's order, and
        // what this build still does not do is list Day 2-4 - which is the boundary the batch's
        // scope ruling registers, one row out of the web's four. The caption-under-the-button rule
        // is unchanged, and this batch is the third card to obey it.
        public const string MenuSettingsCardHint = "";
        public const string MenuCabinetCardHint = "";

        // The three topbar labels, index.html:133/135/136 (主菜单 / 保存 / 重置, each on an
        // icon button whose title and aria-label name the action).
        public const string TopMenuLabel = "主菜单";
        public const string TopSaveLabel = "保存";
        public const string TopResetLabel = "重置";

        // Rows C5/C6/G3: the tea cabinet, in the web's own words. Both doors carry the same
        // bold 茶柜 name and the same "查看已解锁配方" idea; the menu's card expands it to
        // "…与自制茶" because that page also lists the player's own cups (index.html:102 versus
        // :237, where the small print is the <small> and the <em> is the live count).
        public const string CabinetEntryLabel = "茶柜";
        public const string BackroomCabinetHint = "";

        // The exit. #cabinetPage's .page-back-button reads 返回主菜单 (index.html:112); #cabinetPanel
        // has no exit node at all - the web leaves a subpanel by opening another hotspot - so the
        // backroom entry's label is this build's own, and it is the word the settings page has
        // always used for the same gesture (SettingsCloseButton, "返回").
        public const string CabinetMenuBackLabel = "返回主菜单";
        public const string CabinetBackroomBackLabel = "返回";

        // The entry-dependent header strings. They are two different pages in the web
        // (#cabinetPage's header at index.html:112 and #cabinetPanel's at :251-253), and one
        // panel has to carry both sets, so every one of them is rewritten on every open - a
        // stale 茶柜 heading over the backroom's sentence is a bug this build invents.
        public const string CabinetMenuLocationText = "";
        public const string CabinetMenuTitleText = "茶柜";
        public const string CabinetMenuHintText = "";
        public const string CabinetBackroomLocationText = "";
        public const string CabinetBackroomTitleText = "茶柜配方";
        public const string CabinetBackroomHintText =
            "";

        // The three count readings, which are two formats in the web and stay two here: the menu
        // page counts both shelves (main_extended.js:379), the backroom subpanel counts only the
        // ordinary one (:1028), and the hotspot's live <em> has its own word order (:1027).
        public const string CabinetMenuSummaryFormat = "普通配方 {0} · 自制配方 {1}";
        public const string CabinetBackroomSummaryFormat = "普通配方 {0}";
        public const string CabinetHotspotStatusFormat = "{0} 配方 · {1} 自制";

        // :1011 appends this to the h4 of the card whose day is the current one, and only the
        // backroom page passes the daily flag at all (:1025 versus :378).
        public const string CabinetDailySuffix = " · 今日搭配";

        // Row G2 (Stage 10): the recap page, in the web's own words. The card's <strong> and the
        // page's h2 are the same two characters in index.html (:101 and :108), so they are the same
        // constant here; what the card promises and what the page says it holds are two different
        // lines of copy and stay two constants. The two strings a locked row swaps in are *not*
        // here, because they are facts about the data rather than about the markup:
        // Day1StoryRecap.LockedBodyText / LockedClueText carry them, one copy for whoever asks.
        public const string StoryEntryLabel = "剧情回顾";
        public const string StoryCardHint = "";
        public const string StoryMenuLocationText = "";
        public const string StoryMenuTitleText = "剧情回顾";
        public const string StoryMenuHintText = "";
        public const string StoryBackLabel = "返回主菜单";

        // <div class="story-day">DAY ${entry.day}</div> (main_extended.js:372). Latin, like the
        // cabinet's location tags, so it costs the font nothing.
        public const string StoryDayFormat = "第 {0} 日";

        // What the manual 保存 reports when the write lands - the web's own toast text
        // (main_extended.js:1278 → saveGame({ notify: true }) → 进度已保存到本机).
        public const string ManualSaveNoticeText = "进度已保存";

        // Button icons sit at the left edge and the label must stop before
        // them: the 2026-09-20 parity matrix traced the clipped first glyph on
        // ten icon buttons to a 56px icon at x=12 overlaid on a centered label
        // that had no left inset.
        public const float IconButtonLeft = 12f;
        public const float IconButtonSize = 56f;
        public const float IconButtonGap = 8f;
        public const float IconLabelLeftInset =
            IconButtonLeft + IconButtonSize + IconButtonGap;

        // Row B4: the observation evidence figure. The web sizes its box
        // clamp(132px, 20%, 190px) square (art-skin.css:165-171), measured at 189-190 px
        // outer inside the 1380 px shell, so this build pins one width from that range.
        // It sits on the right inset the narrative column uses (24) in the only vertical
        // band that is free there: the 设置 row ends at y 62 and ContextPanel starts at
        // y 250, so 188 fits between them without reflowing a single audited panel.
        public const float EvidenceArtBoxSize = 188f;
        public const float EvidenceArtRight = 24f;
        public const float EvidenceArtTop = 62f;

        // Row B16: the journal page art inside the backroom panel (1480x780 at the design
        // resolution). JournalInput runs to y 376 and 保存手账 starts at y 704, which
        // leaves 400..575 free on the left; day1.png is 1600x1000, so 280x175 is its own
        // aspect ratio and preserveAspect has nothing to crop.
        public const float JournalArtWidth = 280f;
        public const float JournalArtHeight = 175f;
        public const float JournalArtLeft = 40f;
        public const float JournalArtTop = 400f;

        // Rows C5/C6/G3: the tea cabinet's geometry, all of it in one place because the shelf is
        // the first surface in this build that lays out a variable number of figures. The panel is
        // a modal box the settings page's size class (insets 300/120 of the 1920x1080 design
        // space), which is what the geometry contract in Day1CabinetViewTests pins; everything
        // below is derived from that box.
        public const float CabinetPanelSideInset = 300f;
        public const float CabinetPanelVerticalInset = 120f;

        // Header band: the location tag, the heading, the entry's sentence and, on the right, the
        // 返回 button with the count under it. 120 is enough for a 36px heading plus a 24px line
        // and a 24px sentence with their insets, and it is the top inset of the card area.
        public const float CabinetHeaderHeight = 120f;
        public const float CabinetPadding = 24f;

        // The card grid: two columns and two rows. The column count is the web's own measured rule -
        // ".recipe-list { grid-template-columns: repeat(2, 1fr); gap: 10px }" in index.html's inline
        // style - and the width is what the card area allows: the area is 1272 x 700 (the 1320 x 840
        // panel minus 24px side insets and the 120px header band, with 20px left at the bottom), so
        // 624 * 2 + 24 is exactly 1272 and 340 * 2 + 20 is exactly 700. That is room for four cards;
        // this build's data produces at most three (one custom record plus the unlocked recipes), and
        // saying it as "capacity four" rather than "six" is the point - a fifth card would need a
        // third row, which does not fit the 700px and would have to be scrolled or paged, neither of
        // which exists here.
        //
        // Widening the card is not decoration. The description that the frame proved was truncated
        // needs 3 lines at 384px and 2 at 600px, and the title with its 每日 marker needs 2 at 384px
        // and 1 at 600px, under the line model calibrated in Day1CabinetViewTests.
        //
        // What no choice of box removes: the web's cards grow with their text because CSS flow has no
        // fixed height, while these are fixed boxes. The boxes below are sized to the measured worst
        // case with one spare description line, and the EditMode case is what announces the moment
        // that stops being enough.
        public const float CabinetCardWidth = 624f;
        public const float CabinetCardHeight = 340f;
        public const float CabinetCardColumnGap = 24f;
        public const float CabinetCardRowGap = 20f;
        public const int CabinetCardsPerRow = 2;

        // Inside a card, 12px of padding all round: the figure across the top, then the h4 title,
        // the p description, the two-part meta row and the chip row(s). The figure's height is the
        // one number here that is a deliberate departure rather than a copy. The web boxes it too:
        // css/art-skin.css has ".recipe-art" three times - display:block/width:100%/height:100% in
        // the shared group at :181-191, object-fit: contain at :193-198, and grid-row: 1 / 5 with
        // width/height 74px at :234-238, re-boxed to 64px at :317-318 (<=900px) and 56px at :331
        // (<=480px) - and the CDP reading of the computed box on all three cards is 74x74, so the
        // 462x461 / 744x708 / 792x838 source PNGs never reach the page at natural size. (An earlier
        // draft of this comment claimed the opposite on the strength of a grep over css/*.css
        // alone; tmp/day1-stage7-tea-cabinet-20260922/web-cabinet-measured-stage7.txt §一 corrects
        // it with the rules above.) Unity's box is the same contain semantics - preserveAspect on
        // CreateArtImage - drawn 96px instead of 74, because this build has no scrolling and the
        // figure has to leave the text column room to hold its worst-case three lines. It came down
        // from 120 to 96 for exactly that reason: the column below has to end 12px above the card's
        // bottom, and 270 + 30 + 28 + 12 is exactly 340.
        public const float CabinetCardPadding = 12f;
        public const float CabinetArtTop = 12f;
        public const float CabinetArtHeight = 96f;
        public const float CabinetTitleTop = 116f;
        public const float CabinetDescTop = 146f;
        public const float CabinetDescHeight = 84f;
        public const float CabinetMetaTop = 236f;
        public const float CabinetIngredientWidth = 400f;
        public const float CabinetMetaWidth = 192f;
        public const float CabinetChipsTop = 270f;
        public const float CabinetChipWidth = 141f;
        public const float CabinetChipHeight = 28f;
        public const float CabinetChipGap = 12f;
        public const float CabinetChipRowGap = 30f;

        // Chips per row, deliberately its own number rather than CabinetCardsPerRow: the two are
        // unrelated quantities that happened to share a constant while the card was 384px wide, and
        // reusing the column count would now put two chips on a row inside a 600px card. Four at
        // 141px plus three 12px gutters is 564, which fits the inner 600 with room to spare. The
        // widest row this build can produce is the web's own ceiling - TeaEffects.MaximumChipCount,
        // six, because main_extended.js:991 takes slice(0, 6) - and TeaEffectChipsTests has cases
        // that reach all six, so the band below is sized for two rows of 28px at a 30px pitch -
        // 270..298 and 300..328, the frame proving it - not one: 328 is the card's 340 minus its
        // 12px padding.
        public const int CabinetChipsPerRow = 4;

        // Row G2 (Stage 10): the recap page's geometry. The panel is the tea cabinet's modal box and
        // reuses CabinetPanelSideInset / CabinetPanelVerticalInset / CabinetHeaderHeight /
        // CabinetPadding outright - #storyPage and #cabinetPage are the same two classes in
        // index.html (:107 and :111), so giving them different boxes here would be a difference this
        // build invented. What is new is the row.
        //
        // The three horizontal numbers are the web's own, read from .story-entry at index.html:71:
        // "grid-template-columns:100px 1fr" makes the day column 100 wide, "gap:18px" is the space
        // between it and the body column, and "padding:18px" becomes 12 here for the same reason the
        // cabinet card's padding is 12 rather than 18: the boxes are already the size the panel
        // allows, and this build's text is 24px rather than the web's 12-14px.
        //
        // The row's height is the one number nothing was copied for. The body column stacks a title,
        // a paragraph and a clue line, and the paragraph gets 84px - three lines at the same
        // measured ~28px per line that CabinetDescHeight uses - because the recap's longest sentence
        // (day1.json's own 65-character 正文) needs them. 140 + 24 + 12 closes on 176 exactly, so
        // the row has no dead space at the bottom and the case that reads "no node needs more lines
        // than its box has room for" is the thing that announces it if this ever stops fitting.
        public const float StoryRowHeight = 176f;
        public const float StoryRowGap = 12f;
        public const float StoryRowPadding = 12f;
        public const float StoryDayColumnWidth = 100f;
        public const float StoryRowColumnGap = 18f;

        // The row's width is not a choice. SetTopLeft needs an explicit width and the row spans the
        // card area edge to edge, so this is the cabinet's own 1272 again - the 1920 reference frame
        // less the two 300px panel insets less the two 24px header insets, the arithmetic the
        // CabinetCardWidth comment walks through for the shelf.
        public const float StoryRowWidth = 1272f;

        public const float StoryDayTop = 12f;
        public const float StoryDayHeight = 28f;
        public const float StoryTitleTop = 12f;
        public const float StoryTitleHeight = 32f;
        public const float StoryBodyTop = 50f;
        public const float StoryBodyHeight = 84f;
        public const float StoryClueTop = 140f;
        public const float StoryClueHeight = 24f;

        // .story-entry{opacity:.55} versus .story-entry.completed{opacity:1} - the only difference
        // the web gives a locked row apart from its two strings, and the reason it is a number here
        // rather than a colour is that uGUI dims a whole subtree through CanvasGroup.alpha.
        public const float StoryLockedRowAlpha = 0.55f;

        // rgba(4,16,27,.6), the same conversion the cabinet's card tint went through. Its border is
        // deliberately not reproduced: --line versus rgba(118,217,210,.35) is 观感债, registered as
        // this batch's, in the same family as the card border at Day1View's BuildCabinetCard.
        public static readonly Color StoryRowColor = new Color(0.016f, 0.063f, 0.106f, 0.6f);

        private string selectedBase = "white";
        private string selectedAddon = "osmanthus";
        private int selectedTemperature = 80;
        private int selectedSteep = 60;
        private RectTransform characterViewport;
        private GameObject servicePanel;
        private Text customerNeedText;
        private Text serviceProgressText;
        private GameObject infoPanel;
        private GameObject brewReviewPanel;
        private Text brewReviewSummary;
        private Button infoCloseButton;
        private Button reviewConfirmButton;
        private Button feedbackDetailsButton;
        private GameObject modalBlocker;
        private GameObject activeModal;
        private GameObject focusBeforeModal;
        private GameObject focusBeforeMenuOverlay;
        private bool feedbackDetailsExpanded;
        private string renderedFeedbackIdentity;
        private string renderedJournalText;
        private bool conversationPreviewComplete;
        private TeaSelection reviewSelection;
        private readonly Dictionary<Selectable, Navigation> savedNavigation = new Dictionary<Selectable, Navigation>();
        private readonly Dictionary<CanvasGroup, Vector2> savedInteraction = new Dictionary<CanvasGroup, Vector2>();
        public string SelectedBaseId => selectedBase;
        public string SelectedAddonId => selectedAddon;
        public RectTransform CharacterViewport => characterViewport;
        private float noticeDeadlineUnscaledTime;
        private bool fontWarningLogged;
        [NonSerialized] private Font fallbackFont;
        private Day1Phase lastPhase = Day1Phase.Intro;
        private Day1SaveState saveState = Day1SaveState.Unsaved;

        /// <summary>
        /// Whether the danger button is currently asking "again to confirm". Session
        /// state only: the built scene has to store the question, never the answer, so
        /// that the first click after a boot can never delete anything.
        /// </summary>
        [NonSerialized] private bool clearSaveArmed;
        [NonSerialized] private bool resetArmed;
        [NonSerialized] private float resetArmDeadline;
        [NonSerialized] private float choicesShownAtUnscaledTime = -10f;
        [NonSerialized] private bool lastChoicesVisible;
        [NonSerialized] private Button menuQuitButton;
        [NonSerialized] private Day1Content lastContent;

        /// <summary>
        /// What the controls are known to hold. Leaving the settings panel compares
        /// against this, so a slider the player pushed and released on the same spot
        /// is not a change and does not force a write.
        /// </summary>
        [NonSerialized] private Day1Settings appliedSettings;

        [NonSerialized] private bool wired;

        public Text StatusText => statusText;

        public Text DialogueText => dialogueText;

        public string CurrentDialogueLineKey { get; private set; }

        public DialogueLine CurrentDialogueLine { get; private set; }

        /// <summary>
        /// Matrix row F3's announcement channel: the text a screen reader would be handed when
        /// a line or a verdict lands, mirroring the demo's #dialogueAnnouncer
        /// (main_extended.js:539, :942). It is separate from <see cref="DialogueText"/> because the
        /// on-screen copy is two runs ("speaker\nline") while what has to be read out is one
        /// sentence ("speaker：line"), and because the node carries no visible ink at all.
        ///
        /// <see cref="Build"/> creates the node and <see cref="RenderAnnouncement"/> writes it at
        /// the same two moments the demo writes its live region, so the channel tracks the screen by
        /// construction rather than by a second copy of the story text. What it is not is an
        /// accessibility tree: uGUI's Text produces no semantics an assistive technology could read
        /// on its own, so this is the content half of row F3 and the matrix says so.
        /// </summary>
        public Text AnnouncerText => announcerText;

        public Button AdvanceButton => advanceButton;

        public Button ObserveButton => observeButton;

        public Button ConversationButton => conversationButton;

        public Button BrewButton => brewButton;

        public GameObject DialoguePanel => dialoguePanel;

        public GameObject ChoicesPanel => choicesPanel;

        public GameObject ActionPanel => actionPanel;

        public GameObject TeaPanel => teaPanel;

        public GameObject FeedbackPanel => feedbackPanel;

        public GameObject BackroomPanel => backroomPanel;

        public GameObject NoticePanel => noticePanel;

        public Text NoticeText => noticeText;

        public bool NoticeVisible =>
            noticePanel != null && noticePanel.activeSelf;

        public float NoticeDeadlineUnscaledTime => noticeDeadlineUnscaledTime;

        public Button TemperatureLowerButton => temperatureLowerButton;

        public Button TemperatureRaiseButton => temperatureRaiseButton;

        public Text TemperatureValueText => temperatureValueText;

        public Button SteepLowerButton => steepLowerButton;

        public Button SteepRaiseButton => steepRaiseButton;

        public Text SteepValueText => steepValueText;

        public int SelectedTemperature => selectedTemperature;

        public int SelectedSteepSeconds => selectedSteep;

        public Text FeedbackGradeText => feedbackGradeText;

        public Text FeedbackTeaText => feedbackTeaText;

        public Text FeedbackDetailText => feedbackDetailText;

        public Text FeedbackMemoryText => feedbackMemoryText;

        public InputField JournalInput => journalInput;

        public Button SaveJournalButton => saveJournalButton;

        /// <summary>
        /// The observation evidence figure (row B4), as it hangs on the scene page.
        /// The web has the node in its markup from the start and only reveals it from
        /// <c>state.observed</c> (index.html:163, main_extended.js:494), so this build
        /// keeps the node and gates it in <c>Render</c> too.
        /// </summary>
        public GameObject EvidenceArt =>
            evidenceArtImage == null ? null : evidenceArtImage.gameObject;

        /// <summary>
        /// The journal page art of the backroom (row B16), a child of
        /// <see cref="BackroomPanel"/> so it opens and closes with the page it belongs
        /// to - the web's #journalDayArt sits inside #page-journal for the same reason
        /// (index.html:243).
        /// </summary>
        public GameObject JournalArt =>
            journalArtImage == null ? null : journalArtImage.gameObject;

        /// <summary>
        /// Whether the evidence figure is on screen: art wired, the player having
        /// observed, and no modal page covering the scene. Reads the node rather than
        /// the phase, the same way <see cref="TipsVisible"/> does, because keeping the
        /// gate and the picture in step is the thing worth checking.
        /// </summary>
        public bool EvidenceArtVisible =>
            evidenceArtImage != null && evidenceArtImage.gameObject.activeSelf;

        /// <summary>
        /// Whether the journal page art is on screen. <c>activeInHierarchy</c> here, not
        /// <c>activeSelf</c>: the figure is inside the journal page, so a closed page
        /// hides it the way <c>.page.hidden</c> hides the web's.
        /// </summary>
        public bool JournalArtVisible =>
            journalArtImage != null && journalArtImage.gameObject.activeInHierarchy;

        public IReadOnlyList<Button> ChoiceButtons => choiceButtons;

        public GameObject PlaceholderNotice => placeholderNotice;

        public GameObject SceneHeaderPanel => sceneHeaderPanel;

        public Text SceneTitleText => sceneTitleText;

        public Text SceneSubtitleText => sceneSubtitleText;

        public Text SceneMetaText => sceneMetaText;

        public Text SceneDescriptionText => sceneDescriptionText;

        public GameObject ContextPanel => contextPanel;

        public Text MoodText => moodText;

        public Text ClueText => clueText;

        public Text AnchorTitleText => anchorTitleText;

        public IReadOnlyList<Text> AnchorFactTexts => anchorFactTexts;

        public Text AnchorBoundaryText => anchorBoundaryText;

        public Text DialogueProgressText => dialogueProgressText;

        public Text TeaPreviewNameText => teaPreviewNameText;

        public Text TeaPreviewText => teaPreviewText;

        public Text FeedbackTitleText => feedbackTitleText;

        public Text FeedbackBodyText => feedbackBodyText;

        public Text BackroomPromptText => backroomPromptText;

        public Text JournalPlaceholderText => journalPlaceholderText;

        public GameObject SettingsPanel => settingsPanel;

        public Button SettingsButton => settingsButton;

        public Button SettingsCloseButton => settingsCloseButton;

        public Toggle AutoSaveToggle => autoSaveToggle;

        public Toggle TipsToggle => tipsToggle;

        public Slider VolumeSlider => volumeSlider;

        public Text VolumeValueText => volumeValueText;

        public Text SaveStateText => saveStateText;

        /// <summary>
        /// The settings page's 清除本地存档 button (row D7).
        /// </summary>
        public Button ClearSaveButton => clearSaveButton;

        /// <summary>
        /// The 危险操作 heading sitting beside it, which is what tells the player the
        /// button below is not another switch.
        /// </summary>
        public Text DangerHeadingLabel => dangerHeadingText;

        public bool ClearSaveArmed => clearSaveArmed;

        public Day1SaveState SaveState => saveState;

        public Text TipActionLabel => tipActionLabel;

        public Text TipHiddenLabel => tipHiddenLabel;

        public Text TipStatusNote => tipStatusNote;

        public bool SettingsVisible =>
            PageVisible(settingsPanel);

        /// <summary>
        /// Rows G1/G5: the front door and the three topbar buttons added beside the
        /// save readout. Read-only, like every other node on this view - the player
        /// reaches them through a press, and the press leaves as an event.
        /// </summary>
        public GameObject MenuPanel => menuPanel;

        public Button NewGameButton => newGameButton;

        public Button ContinueButton => menuContinueButton;

        public Text MenuSaveHintText => menuSaveHintText;

        public Button MenuSettingsButton => menuSettingsButton;

        public Button TopMenuButton => topMenuButton;

        public Button TopSaveButton => topSaveButton;

        public Button TopResetButton => topResetButton;

        public Button MenuQuitButton => menuQuitButton;

        public Button DisplayModeButton => displayModeButton;
        public Button DisplayModeExclusiveButton => displayModeButton;
        public Button DisplayModeBorderlessButton => displayModeBorderlessButton;
        public Button DisplayModeWindowedButton => displayModeWindowedButton;
        public Button ScaleModeButton => scaleModeButton;
        public Button ScaleModeFillButton => scaleModeButton;
        public Button ScaleModePixelButton => scaleModePixelButton;
        public Button TextSpeedButton => textSpeedButton;

        public bool ResetArmed => resetArmed;

        /// <summary>
        /// Whether the door is up. Reads the plate, never a flag: the whole point of
        /// row G1 is what the player has in front of them, and a flag that disagrees
        /// with the node is exactly the bug worth catching.
        /// </summary>
        public bool MenuVisible => PageVisible(menuPanel);

        /// <summary>
        /// Whether the tip labels are on screen. Reads the labels themselves rather
        /// than the switch, because keeping the two in step is what the test checks.
        /// </summary>
        public bool TipsVisible =>
            tipActionLabel != null && tipActionLabel.gameObject.activeSelf;

        /// <summary>
        /// The switches and the gain as the controls currently hold them, plus the presenter
        /// tier carried through untouched. A fresh object every read, so nothing downstream can
        /// reach the view's own state.
        ///
        /// The tier has no widget here on purpose: the settings panel is a byte-for-byte parity
        /// surface with the web, and the web has no notion of a render backend. It still has to
        /// travel, because this getter is what <see cref="CommitSettingsChange"/> hands the flow
        /// when the player moves the volume - rebuilding the block from the three controls alone
        /// would write FramePrimary back over a tier the player set by editing their save, and
        /// Day1Bootstrap would then rebuild the chain on the next settings commit.
        /// </summary>
        public Day1Settings CurrentSettings => new Day1Settings
        {
            autosave = autoSaveToggle != null && autoSaveToggle.isOn,
            tips = tipsToggle != null && tipsToggle.isOn,
            volume = volumeSlider == null
                ? Day1Settings.DefaultVolume
                : volumeSlider.value,
            presenterMode = appliedSettings == null
                ? PresenterMode.FramePrimary
                : appliedSettings.PresenterMode
        };

        public static Day1View Create(Transform parent)
        {
            var rootObject = new GameObject("Day1View", typeof(RectTransform));
            rootObject.transform.SetParent(parent, false);
            var view = rootObject.AddComponent<Day1View>();
            view.Build();
            return view;
        }

        public void Render(Day1Snapshot snapshot, Day1Content content)
        {
            PrepareFormalServiceRender(snapshot, content);
            if (snapshot?.Phase != Day1Phase.Narrative || NarrativeSequencePlayer.Current(content, snapshot) == null)
                ResetDialogueTypography();
            if (narrativeBackdrop != null) narrativeBackdrop.gameObject.SetActive(false);
            if (snapshot == null || content == null)
            {
                return;
            }
            backroomSnapshot = snapshot;

            // A baked view may be rendered before Unity invokes its Awake.
            Wire();
            statusText.text = string.Empty;

            var feedbackIdentity = string.Format("{0}|{1}|{2}|{3}|{4}|{5}", snapshot.Day,
                snapshot.Grade, snapshot.SelectedBaseId, snapshot.SelectedAddonId,
                snapshot.Temperature, snapshot.SteepSeconds);
            if (lastPhase != snapshot.Phase || lastContent != content || renderedFeedbackIdentity != feedbackIdentity)
                feedbackDetailsExpanded = false;
            renderedFeedbackIdentity = feedbackIdentity;
            if (lastPhase != snapshot.Phase)
            {
                if (activeModal == brewReviewPanel) CloseOverlay(brewReviewPanel);
            }
            lastPhase = snapshot.Phase;
            lastContent = content;
            RefreshFormalFinalUiPages(snapshot);
            SetJournalDraftContext(snapshot);
            RefreshTeaPreparationWorkspace(snapshot, content);
            RefreshTeaGuidance();
            if (snapshot.Phase == Day1Phase.Narrative || snapshot.Phase == Day1Phase.FinalChoice ||
                snapshot.Phase == Day1Phase.CampaignComplete)
            {
                RenderNarrativePage(snapshot, content);
                return;
            }
            var phase = snapshot.Phase;
            var modalPanelOpen =
                phase == Day1Phase.Brewing ||
                phase == Day1Phase.Feedback ||
                phase == Day1Phase.Backroom ||
                phase == Day1Phase.SliceComplete;
            var pendingResponse = GetConversationResponse(snapshot, content);
            if (pendingResponse != null)
            {
                pendingResponse = AppendFollowUp(pendingResponse, snapshot, content);
            }

            var inStoryLine =
                phase == Day1Phase.PostTeaChoice ||
                phase == Day1Phase.IdentityReveal ||
                phase == Day1Phase.Intro ||
                phase == Day1Phase.Observation ||
                phase == Day1Phase.Conversation ||
                phase == Day1Phase.Departure ||
                phase == Day1Phase.DayComplete ||
                phase == Day1Phase.Ready;
            if (sceneHeaderPanel != null)
            {
                sceneHeaderPanel.SetActive(true);
            }

            if (contextPanel != null)
            {
                contextPanel.SetActive(true);
            }
            dialoguePanel.SetActive(inStoryLine);
            actionPanel.SetActive(phase == Day1Phase.Ready);
            teaPanel.SetActive(phase == Day1Phase.Brewing);
            feedbackPanel.SetActive(phase == Day1Phase.Feedback);
            SetPageVisible(backroomPanel, (phase == Day1Phase.Backroom || phase == Day1Phase.SliceComplete) && (backroomHubPanel == null || journalEditorOpen), .2f);

            observeButton.interactable =
                phase == Day1Phase.Ready && !snapshot.Observed;
            conversationButton.interactable =
                phase == Day1Phase.Ready && !snapshot.ConversationResolved;
            brewButton.interactable =
                phase == Day1Phase.Ready &&
                snapshot.Observed &&
                snapshot.ConversationResolved;

            RenderDialogue(snapshot, content, pendingResponse);
            RenderChoices(snapshot, content);
            RenderNarrativeContext(snapshot, content);
            RenderBrewing(snapshot, content);
            RenderFeedback(snapshot, content);
            ApplyTeaGuidanceFeedback();
            RenderBackroom(snapshot, content);
            RenderNarrativeArt(snapshot, modalPanelOpen);
            RefreshObservationCloseup(snapshot, content);
            RenderService(snapshot, content);
            ApplyServiceLayout();
            ApplyFeedbackDetails();

            // Last, because they read the panel states this method has just written: neither cover
            // may stay up once the page it was reached from is gone. The recap's guard sits next to
            // the shelf's rather than inside it because the two pages have different doors - the
            // shelf answers for two entries, this one for the plate alone.
            CloseCabinetIfItsEntryLeft();
            CloseStoryRecapIfTheMenuLeft();

            // Both row F2's focus pass and row F3's announcement pass read the states above -
            // which panel is up, which control is interactable, what the two verdict texts now say -
            // so neither can run before them. The two guard calls sit between because they are the
            // only thing later in the frame that can still take a panel away.
            RefreshModalInteraction();
            ApplyStoryFocus();
            RenderAnnouncement();
            ApplyImportedPageArt();
            RenderJournalDraftControls();
            RefreshDialogueReveal();
            RefreshReadingControls(true);
        }

        public void SetPlaceholderVisible(bool visible)
        {
            // Presenter fallback is internal; it must never expose model/debug copy.
            placeholderNotice.SetActive(false);
        }

        /// <summary>
        /// Opens the panel over the game view. The switches already carry the live
        /// settings - <see cref="ApplySettings"/> pushed them in on boot and every
        /// change afterwards - so opening reads nothing back and resets nothing, which
        /// is the behaviour the web gets for free from its DOM
        /// (main_extended.js:386-389 assigns the two values again on open).
        /// </summary>
        public void OpenSettings()
        {
            if (settingsPanel == null)
            {
                return;
            }

            OpenOverlay(settingsPanel);
            RefreshVolumeValueText();
        }

        /// <summary>Opens the evidence information overlay from the service workspace.</summary>
        public void OpenEvidenceInfo()
        {
            if (PrepareTeaGuidance()) { OpenTeaGuidance(TeaGuidancePage.TodayNotes); return; }
            var resolvedPanel = transform.Find("InfoPanel")?.gameObject;
            if (resolvedPanel != null) infoPanel = resolvedPanel;
            if (infoPanel != null)
            {
                OpenOverlay(infoPanel);
                infoPanel.transform.SetAsLastSibling();
                RefreshTransitionInteraction();
            }
        }

        public void CloseEvidenceInfo()
        {
            var resolvedPanel = transform.Find("InfoPanel")?.gameObject;
            if (resolvedPanel != null) infoPanel = resolvedPanel;
            if (infoPanel != null) CloseOverlay(infoPanel);
        }

        public void CloseSettings()
        {
            CloseOverlay(settingsPanel);
        }

        /// <summary>
        /// Rows G1: put the door up and say what there is to come back to. The web's
        /// <c>showMainMenu()</c> calls <c>renderMenuState()</c> before swapping the view
        /// (main_extended.js:393-398), and that function's whole job is the two lines
        /// below - <c>continueButton.disabled = !hasSave</c> and the hint's wording
        /// (:362-367). The flag arrives as an argument because the view cannot know it:
        /// "is there a save" is a question about the disk and a boot that found nothing
        /// writes an opening snapshot of its own (row D4), so only
        /// <c>Day1Bootstrap</c> can tell a save the player left behind from one this
        /// session made for itself.
        /// </summary>
        public void ShowMenu(bool resumableSaveExists)
        {
            if (menuPanel == null)
            {
                return;
            }

            if (menuContinueButton != null)
            {
                menuContinueButton.interactable = resumableSaveExists;
            }

            OpenOverlay(menuPanel);
            SetResetArmed(false);
            SetMenuChildrenActive(true);
            ApplyProductionCopy();
            SetPageVisible(menuPanel, true);

            if (menuContinueButton != null)
            {
                menuContinueButton.interactable = resumableSaveExists;
            }

            if (menuSaveHintText != null)
            {
                menuSaveHintText.text = resumableSaveExists
                    ? MenuSaveHintPresentText
                    : MenuSaveHintAbsentText;
            }
            RefreshModalInteraction();
            if (resumableSaveExists && menuContinueButton != null && menuContinueButton.interactable)
                EventSystem.current?.SetSelectedGameObject(menuContinueButton.gameObject);
            else
                ApplyStoryFocus();
        }

        /// <summary>
        /// Take the door down and leave the day exposed. The web's counterpart is
        /// <c>setApplicationView</c> hiding <c>#mainMenu</c> (:342-359); the only live
        /// path to it is one of the two entry buttons (:1241-1242).
        ///
        /// The walk below the plate is why this method is not one SetActive call:
        /// deactivating a whole subtree is what makes each button report its own
        /// <c>activeSelf</c> as false, which is how the EditMode contract reads
        /// "the plate's children go with it" - and <see cref="ShowMenu"/> has to undo it
        /// the same way, because activating a parent alone would leave the children off.
        /// </summary>
        public void CloseMenu()
        {
            if (menuPanel == null)
            {
                return;
            }

            if (!Application.isPlaying) SetMenuChildrenActive(false);
            if (activeModal != null && activeModal != menuPanel)
            {
                SetPageVisible(menuPanel, false, .18f, () => SetMenuChildrenActive(false));
                CloseOverlay(activeModal);
            }
            else CloseOverlay(menuPanel);
            RefreshModalInteraction();
        }

        private void SetMenuChildrenActive(bool active)
        {
            if (SetFormalMenuContentVisible(active)) return;
            if (menuPanel == null)
            {
                return;
            }

            var nodes = menuPanel.GetComponentsInChildren<Transform>(true);
            for (var index = 0; index < nodes.Length; index++)
            {
                if (nodes[index] == menuPanel.transform)
                {
                    continue;
                }

                nodes[index].gameObject.SetActive(active);
            }
        }

        /// <summary>
        /// Rows C5/C6/G3: the tea cabinet's nodes, read-only like everything else here. The
        /// shelf is one panel with two doors, so <see cref="CabinetEntry"/> is part of the state
        /// a test - or a screenshot - has to be able to read.
        /// </summary>
        public GameObject CabinetPanel => cabinetPanel;

        public GameObject CabinetCardRoot => cabinetCardRoot;

        public IReadOnlyList<GameObject> CabinetCards => cabinetCards;

        public Button MenuCabinetButton => menuCabinetButton;

        public Text MenuCabinetHintText => menuCabinetHintText;

        public Button BackroomCabinetButton => backroomCabinetButton;

        public Text BackroomCabinetHintText => backroomCabinetHintText;

        public Text CabinetHotspotStatusText => cabinetHotspotStatusText;

        /// <summary>
        /// The 经营 row's nodes for the tests to ask about, and the report a bootstrap will
        /// listen for once the night-switch leg lands - today no build has a Day 2 content file
        /// to hand it. Like the shelf and the recap, the door reports rather than advancing.
        /// </summary>
        public GameObject GateRowObject => gateRowObjects == null ? null : gateRowObjects[0];

        public GameObject GateRowSecondObject => gateRowObjects == null ? null : gateRowObjects[1];

        public Button GateButton => gateButton;

        public Text GateButtonText =>
            gateButton == null ? null : gateButton.GetComponentInChildren<Text>();

        public Text GateTitleText => gateTitleText;

        public Text GateDescriptionText => gateDescriptionText;

        public event System.Action GateAdvanceRequested;

        public Text CabinetLocationText => cabinetLocationText;

        public Text CabinetTitleText => cabinetTitleText;

        public Text CabinetHintText => cabinetHintText;

        public Text CabinetSummaryText => cabinetSummaryText;

        public Button CabinetBackButton => cabinetBackButton;

        public Day1CabinetEntry CabinetEntry => cabinetEntry;

        /// <summary>
        /// Row G2's nodes, read-only like everything else here. The recap has one door and no
        /// entry-dependent strings, so unlike the shelf it needs no entry in its state - the rows
        /// themselves are the state, and a screenshot is supposed to be able to read them.
        /// </summary>
        public GameObject StoryPanel => storyPanel;

        public GameObject StoryRowRoot => storyRowRoot;

        public IReadOnlyList<GameObject> StoryRows => storyRows;

        public Button MenuStoryButton => menuStoryButton;

        public Text MenuStoryHintText => menuStoryHintText;

        public Text StoryLocationText => storyLocationText;

        public Text StoryTitleText => storyTitleText;

        public Text StoryHintText => storyHintText;

        public Button StoryBackButton => storyBackButton;

        /// <summary>
        /// Whether the recap page is up. Reads the panel, like every other visibility on this view.
        /// </summary>
        public bool StoryVisible =>
            PageVisible(storyPanel);

        /// <summary>
        /// Whether the shelf is up. Reads the panel, like every other visibility on this view.
        /// </summary>
        public bool CabinetVisible =>
            PageVisible(cabinetPanel);

        /// <summary>
        /// Put the shelf up over whichever page it was reached from. The cards arrive already
        /// resolved because the view has neither the tea catalog nor the snapshot: deciding what
        /// is unlocked, what today's cup is called and which picture each card wears is
        /// <see cref="Day1Cabinet"/>'s job, and this method only lays out the answer.
        /// </summary>
        public void OpenCabinet(
            Day1CabinetEntry entry,
            IReadOnlyList<RecipeCardViewData> cards)
        {
            UpdateCabinet(entry, cards);

            OpenOverlay(cabinetPanel);
            RevealCabinetCards(cards);
        }

        /// <summary>
        /// Bring the shelf in line with the latest snapshot without showing it. This is what keeps
        /// the backroom door's live count honest while the panel is shut - renderRecipes() is
        /// called on every visit to the backroom in the web (main.js:179) and rewrites
        /// <c>#cabinetHotspotStatus</c> as it goes (:1027), whether or not anyone opens the
        /// subpanel afterwards.
        /// </summary>
        public void UpdateCabinet(
            Day1CabinetEntry entry,
            IReadOnlyList<RecipeCardViewData> cards)
        {
            cabinetEntry = entry;
            ApplyCabinetEntry(entry, cards);
            RebuildCabinetCards(cards);
        }

        public void CloseCabinet()
        {
            CloseOverlay(cabinetPanel);
        }

        /// <summary>
        /// The five entry-dependent strings and the three counts, from the same list the row is
        /// built from. The web reads two independent <c>length</c>s per page (:379, :1026-1028)
        /// and cannot have them disagree with its markup; deriving all of these from one walk over
        /// <paramref name="cards"/> is how this build keeps the same guarantee.
        /// </summary>
        private void ApplyCabinetEntry(
            Day1CabinetEntry entry,
            IReadOnlyList<RecipeCardViewData> cards)
        {
            var isMenu = entry == Day1CabinetEntry.Menu;
            var ordinary = 0;
            var custom = 0;
            if (cards != null)
            {
                for (var index = 0; index < cards.Count; index++)
                {
                    var card = cards[index];
                    if (card == null)
                    {
                        continue;
                    }

                    if (card.Kind == Day1RecipeCardKind.Custom)
                    {
                        custom++;
                    }
                    else
                    {
                        ordinary++;
                    }
                }
            }

            if (cabinetLocationText != null)
            {
                cabinetLocationText.text = isMenu
                    ? CabinetMenuLocationText
                    : CabinetBackroomLocationText;
            }

            if (cabinetTitleText != null)
            {
                cabinetTitleText.text = isMenu
                    ? CabinetMenuTitleText
                    : CabinetBackroomTitleText;
            }

            if (cabinetHintText != null)
            {
                cabinetHintText.text = isMenu
                    ? CabinetMenuHintText
                    : CabinetBackroomHintText;
            }

            if (cabinetBackButton != null)
            {
                SetButtonLabel(cabinetBackButton, isMenu
                    ? CabinetMenuBackLabel
                    : CabinetBackroomBackLabel);
            }

            if (cabinetSummaryText != null)
            {
                cabinetSummaryText.text = isMenu
                    ? string.Format(CabinetMenuSummaryFormat, ordinary, custom)
                    : string.Format(CabinetBackroomSummaryFormat, ordinary);
            }

            if (cabinetHotspotStatusText != null)
            {
                cabinetHotspotStatusText.text = string.Format(
                    CabinetHotspotStatusFormat,
                    ordinary,
                    custom);
            }
        }

        /// <summary>
        /// Replace the whole row. The web writes <c>innerHTML</c>, which cannot accumulate, so a
        /// card surviving a rebuild is this build's own failure mode - the second visit is the
        /// normal case (menu, back to the day, backroom, shelf again).
        ///
        /// <c>DestroyImmediate</c> rather than <c>Destroy</c> because the row has to be exactly
        /// the new cards by the time this returns: a deferred destroy would leave the previous
        /// visit's nodes in the hierarchy until the end of the frame, which is visible to
        /// <c>childCount</c> in a test and to a screenshot probe that captures on the same frame.
        /// </summary>
        private void RebuildCabinetCards(IReadOnlyList<RecipeCardViewData> cards)
        {
            for (var index = 0; index < cabinetCards.Count; index++)
            {
                if (cabinetCards[index] != null)
                {
                    UnityEngine.Object.DestroyImmediate(cabinetCards[index]);
                }
            }

            cabinetCards.Clear();
            if (BuildFormalCabinetCards(cards)) return;

            if (cabinetCardRoot == null || cards == null)
            {
                return;
            }

            var font = LoadFont();
            for (var index = 0; index < cards.Count; index++)
            {
                if (cards[index] != null)
                {
                    cabinetCards.Add(BuildCabinetCard(font, cards[index], index));
                }
            }
        }

        /// <summary>
        /// One card, in the web's node order: the figure, the h4 title, the p description, the
        /// two-part meta row, then one Text per effect chip (:996-1011). The chips are separate
        /// nodes rather than one joined string because the web's are separate <span>s, and a
        /// player reads them as a row of tags.
        /// </summary>
        private GameObject BuildCabinetCard(
            Font font,
            RecipeCardViewData card,
            int index)
        {
            var column = index % CabinetCardsPerRow;
            var row = index / CabinetCardsPerRow;
            var left = column * (CabinetCardWidth + CabinetCardColumnGap);
            var top = row * (CabinetCardHeight + CabinetCardRowGap);
            var innerWidth = CabinetCardWidth - (2f * CabinetCardPadding);

            // The .recipe-card box. Its paint is the .panel tint this build already uses for the
            // menu hero; the web's card border and its .daily-recipe tint are 观感债, and the
            // design note's claim that the daily class carries no visual had to be retracted -
            // the rule exists, in index.html's own inline style (line 70).
            var cardPanel = CreatePanel(
                "RecipeCard",
                cabinetCardRoot.transform,
                new Color(0.035f, 0.075f, 0.122f, 0.94f));
            SetTopLeft(
                cardPanel.GetComponent<RectTransform>(),
                left,
                top,
                CabinetCardWidth,
                CabinetCardHeight);

            var art = CreateArtImage("RecipeArt", cardPanel.transform);
            SetTopLeft(
                art.GetComponent<RectTransform>(),
                CabinetCardPadding,
                CabinetArtTop,
                innerWidth,
                CabinetArtHeight);
            art.sprite = FindCabinetSprite(card.ImagePath);

            // :1011's daily marker is the one string the view adds, and it is the view's because
            // it is markup, not data: the flag comes from the presenter, the " · " and the words
            // from the template.
            var title = card.IsToday
                ? OrEmpty(card.Title) + CabinetDailySuffix
                : OrEmpty(card.Title);
            var titleText = CreateText(
                "RecipeTitle", cardPanel.transform, font, title, 24,
                TextAnchor.UpperLeft, new Color(1f, 0.92f, 0.75f), Color.clear);
            SetTopLeft(
                titleText.rectTransform, CabinetCardPadding, CabinetTitleTop, innerWidth, 28f);

            var descText = CreateText(
                "RecipeDesc", cardPanel.transform, font, OrEmpty(card.Description), 24,
                TextAnchor.UpperLeft, new Color(0.88f, 0.88f, 0.92f), Color.clear);
            SetTopLeft(
                descText.rectTransform,
                CabinetCardPadding,
                CabinetDescTop,
                innerWidth,
                CabinetDescHeight);

            var ingredientText = CreateText(
                "RecipeIngredient", cardPanel.transform, font, OrEmpty(card.IngredientText), 24,
                TextAnchor.UpperLeft, new Color(0.75f, 0.78f, 0.85f), Color.clear);
            SetTopLeft(
                ingredientText.rectTransform,
                CabinetCardPadding,
                CabinetMetaTop,
                CabinetIngredientWidth,
                28f);

            var brewMetaText = CreateText(
                "RecipeBrewMeta", cardPanel.transform, font, OrEmpty(card.BrewMeta), 24,
                TextAnchor.UpperRight, new Color(0.72f, 0.82f, 0.95f), Color.clear);
            SetTopLeft(
                brewMetaText.rectTransform,
                CabinetCardPadding + CabinetIngredientWidth + 8f,
                CabinetMetaTop,
                CabinetMetaWidth,
                28f);

            var effects = card.Effects;
            if (effects == null)
            {
                return cardPanel;
            }

            for (var chip = 0; chip < effects.Length; chip++)
            {
                var chipColumn = chip % CabinetChipsPerRow;
                var chipRow = chip / CabinetChipsPerRow;
                var chipText = CreateText(
                    "RecipeEffectChip",
                    cardPanel.transform,
                    font,
                    effects[chip],
                    24,
                    TextAnchor.MiddleCenter,
                    new Color(0.72f, 0.82f, 0.95f),
                    Color.clear);
                SetTopLeft(
                    chipText.rectTransform,
                    CabinetCardPadding + (chipColumn * (CabinetChipWidth + CabinetChipGap)),
                    CabinetChipsTop + (chipRow * CabinetChipRowGap),
                    CabinetChipWidth,
                    CabinetChipHeight);
            }

            return cardPanel;
        }

        /// <summary>
        /// The injected path/sprite pairs, matched on the data's own path string. An unregistered
        /// path is a null sprite and an empty box - the degradation rows B4/B16 chose, and what a
        /// scene baked before this stage (or without the recipe art imported) draws.
        /// </summary>
        private Sprite FindCabinetSprite(string path)
        {
            if (string.IsNullOrEmpty(path) ||
                cabinetArtPaths == null ||
                cabinetArtSprites == null)
            {
                return null;
            }

            for (var index = 0; index < cabinetArtPaths.Length; index++)
            {
                if (string.Equals(cabinetArtPaths[index], path, StringComparison.Ordinal) &&
                    index < cabinetArtSprites.Length)
                {
                    return cabinetArtSprites[index];
                }
            }

            return null;
        }

        /// <summary>
        /// The one-panel shape's own invariant, checked on every render: the shelf may stay up
        /// only while the page it was opened from is still on screen. The web gets this for free
        /// from <c>setApplicationView</c> (:342-359), which unmounts whichever page a page
        /// replaces; here both doors share a panel, so a shelf left over the brewing table would
        /// block the game with no door back. Deliberately silent - nobody pressed anything, so
        /// <see cref="CabinetCloseRequested"/> stays the player's gesture.
        /// </summary>
        private void CloseCabinetIfItsEntryLeft()
        {
            if (!CabinetVisible)
            {
                return;
            }

            var entryStillOnScreen = cabinetEntry == Day1CabinetEntry.Menu
                ? MenuVisible
                : PageVisible(backroomPanel) || BackroomHubVisible;

            if (!entryStillOnScreen)
            {
                CloseCabinet();
            }
        }

        /// <summary>
        /// Row G2: put the recap up. The rows arrive already resolved because the view has neither
        /// the content file nor the snapshot, and <c>state.dayGrades</c> is exactly what decides
        /// whether a night is remembered at all (main_extended.js:371) - so
        /// <see cref="Day1StoryRecap"/> decides, and this method only lays out the answer, the same
        /// division Stage 7 left between <see cref="Day1Cabinet"/> and <see cref="OpenCabinet"/>.
        ///
        /// It closes the shelf on its way in for the reason that method now states on its own side:
        /// the web's four menu pages cannot be up at once, and of this pair the recap is the one
        /// drawn on top, so it is the one that has to take the other away.
        /// </summary>
        public void OpenStoryRecap(IReadOnlyList<Day1StoryRow> rows)
        {
            HideNotice();
            storyOpenedFromBackroom = !MenuVisible && IsBackroomHubPhase;
            storyOpenedFromSummary = !MenuVisible && FormalSummaryVisible;
            SetButtonLabel(storyBackButton, storyOpenedFromSummary ? "返回汇总" : storyOpenedFromBackroom ? "返回后室" : StoryBackLabel);
            RebuildStoryRows(rows);
            OpenOverlay(storyPanel);
        }

        public void CloseStoryRecap()
        {
            CloseOverlay(storyPanel);
        }

        /// <summary>
        /// The recap's copy of <see cref="CloseCabinetIfItsEntryLeft"/>, and it exists for the same
        /// reason: the page is reached from the plate, so it may stay up only while the plate is on
        /// screen. The shelf needs the check twice over because it has two doors; this page has one
        /// (index.html:101), which is why the condition is a single <see cref="MenuVisible"/> rather
        /// than a per-entry question. Deliberately silent, for the same stated reason - the player
        /// left the menu by some other control, not by pressing 返回主菜单.
        /// </summary>
        private void CloseStoryRecapIfTheMenuLeft()
        {
            if (StoryVisible && (storyOpenedFromSummary ? !FormalSummaryVisible : storyOpenedFromBackroom ? !IsBackroomHubPhase : !MenuVisible))
            {
                CloseStoryRecap();
            }
        }

        /// <summary>
        /// Replace the whole list, the way <see cref="RebuildCabinetCards"/> does: the web writes
        /// <c>innerHTML</c> (:372) and cannot accumulate a stale night, and the second visit is the
        /// normal path here rather than an edge case - a player brews, goes back to the menu, and
        /// opens the recap again to find the row now filled in.
        /// </summary>
        private void RebuildStoryRows(IReadOnlyList<Day1StoryRow> rows)
        {
            for (var index = 0; index < storyRows.Count; index++)
            {
                if (storyRows[index] != null)
                {
                    UnityEngine.Object.DestroyImmediate(storyRows[index]);
                }
            }

            storyRows.Clear();
            if (BuildFormalStoryRows(rows)) return;

            if (rows != null && System.Linq.Enumerable.Any(rows, row => row != null && row.Transcript))
            {
                BuildNarrativeTranscript(rows);
                return;
            }
            var transcriptScroll = storyRowRoot == null ? null : storyRowRoot.GetComponent<ScrollRect>();
            if (transcriptScroll != null) transcriptScroll.enabled = false;

            if (storyRowRoot == null || rows == null)
            {
                return;
            }

            var font = LoadFont();
            for (var index = 0; index < rows.Count; index++)
            {
                if (rows[index] != null)
                {
                    storyRows.Add(BuildStoryRow(font, rows[index], index));
                }
            }
        }

        /// <summary>
        /// One night, in the web's own two-column shape (:372 builds
        /// <c>story-day</c> then <c>story-body</c> with the h4, the p and the clue span inside it).
        /// The day column is a Text and not a box because all it ever holds is "DAY 1".
        ///
        /// <c>OrEmpty</c> on all three strings is the shelf's rule carried over: the fields come
        /// from a JSON file a reader can edit, and "null" on a page that is nothing but text is the
        /// worst possible failure for it to have.
        /// </summary>
        private GameObject BuildStoryRow(Font font, Day1StoryRow row, int index)
        {
            var top = index * (StoryRowHeight + StoryRowGap);
            var bodyLeft = StoryRowPadding + StoryDayColumnWidth + StoryRowColumnGap;
            var bodyWidth = StoryRowWidth - (2f * StoryRowPadding) - bodyLeft;

            var rowPanel = CreatePanel("StoryEntry", storyRowRoot.transform, StoryRowColor);
            SetTopLeft(
                rowPanel.GetComponent<RectTransform>(),
                0f,
                top,
                StoryRowWidth,
                StoryRowHeight);

            // The locked row's dimming. .story-entry{opacity:.55} versus
            // .story-entry.completed{opacity:1} (index.html:71) is the only visual difference the
            // web gives an unlit night besides its two strings, and CanvasGroup is how a whole
            // subtree goes down in Unity - no Graphic on it has an alpha that would do the job.
            var group = rowPanel.AddComponent<CanvasGroup>();
            group.alpha = row.Completed ? 1f : StoryLockedRowAlpha;

            var dayText = CreateText(
                "StoryEntryDay", rowPanel.transform, font,
                string.Format(StoryDayFormat, row.Day), 24,
                TextAnchor.UpperLeft, new Color(0.72f, 0.82f, 0.95f), Color.clear);
            SetTopLeft(
                dayText.rectTransform,
                StoryRowPadding,
                StoryDayTop,
                StoryDayColumnWidth,
                StoryDayHeight);

            var titleText = CreateText(
                "StoryEntryTitle", rowPanel.transform, font, OrEmpty(row.Title), 24,
                TextAnchor.UpperLeft, new Color(1f, 0.92f, 0.75f), Color.clear);
            SetTopLeft(
                titleText.rectTransform,
                bodyLeft,
                StoryTitleTop,
                bodyWidth,
                StoryTitleHeight);

            var bodyText = CreateText(
                "StoryEntryBody", rowPanel.transform, font, OrEmpty(row.Body), 24,
                TextAnchor.UpperLeft, new Color(0.88f, 0.88f, 0.92f), Color.clear);
            SetTopLeft(
                bodyText.rectTransform,
                bodyLeft,
                StoryBodyTop,
                bodyWidth,
                StoryBodyHeight);

            var clueText = CreateText(
                "StoryEntryClue", rowPanel.transform, font, OrEmpty(row.Clue), 24,
                TextAnchor.UpperLeft, new Color(0.72f, 0.82f, 0.95f), Color.clear);
            SetTopLeft(
                clueText.rectTransform,
                bodyLeft,
                StoryClueTop,
                bodyWidth,
                StoryClueHeight);

            return rowPanel;
        }

        /// <summary>
        /// Puts a stored or freshly built block into the controls. Deliberately silent:
        /// <see cref="SettingsChanged"/> is the player moving something, and echoing a
        /// restore through it would force a write on every boot.
        /// </summary>
        public void ApplySettings(Day1Settings settings)
        {
            if (settings == null)
            {
                return;
            }

            if (autoSaveToggle != null)
            {
                autoSaveToggle.SetIsOnWithoutNotify(settings.AutoSave);
            }

            if (tipsToggle != null)
            {
                tipsToggle.SetIsOnWithoutNotify(settings.Tips);
            }

            if (volumeSlider != null)
            {
                volumeSlider.value = settings.VolumeForAudio;
            }

            ApplyTipsVisibility(settings.Tips);
            RefreshVolumeValueText();
            appliedSettings = settings.Clone();
            EnsureGuiMotion();
        }

        /// <summary>
        /// The web's whole tip switch is one class on the body
        /// (main_extended.js:1237, CSS at index.html:71): the three labels go
        /// visibility:hidden, so they stop drawing but keep their space. Switching the
        /// GameObjects off matches the reading without touching the layout.
        /// </summary>
        public void ApplyTipsVisibility(bool visible)
        {
            if (tipActionLabel != null)
            {
                tipActionLabel.gameObject.SetActive(false);
            }

            if (tipHiddenLabel != null)
            {
                tipHiddenLabel.gameObject.SetActive(false);
            }

            if (tipStatusNote != null)
            {
                tipStatusNote.gameObject.SetActive(false);
            }
        }

        public void SetSaveState(Day1SaveState state)
        {
            saveState = state;
            if (saveStateText != null)
            {
                saveStateText.text = SaveStateLabel(state);
            }
        }

        public static string SaveStateLabel(Day1SaveState state)
        {
            switch (state)
            {
                case Day1SaveState.Saved:
                    return SaveStateSavedText;
                case Day1SaveState.AutoSaveOff:
                    return SaveStateAutoSaveOffText;
                case Day1SaveState.Failed:
                    return SaveStateFailedText;
                default:
                    return SaveStateUnsavedText;
            }
        }

        /// <summary>
        /// Moves the danger button between the question and its own answer. The flag and
        /// the label are set here and nowhere else, because a button that reads 再次点击确认清除
        /// while the game is not armed - or the other way round - is the one failure mode
        /// this control cannot be allowed: the player would clear a save they did not mean
        /// to, or trust a label that does nothing.
        /// </summary>
        public void SetClearSaveArmed(bool armed)
        {
            clearSaveArmed = armed;
            if (clearSaveButton != null)
            {
                SetButtonLabel(
                    clearSaveButton,
                    armed ? ClearSaveConfirmLabel : ClearSaveLabel);
            }
        }

        private void RefreshVolumeValueText()
        {
            if (volumeValueText == null)
            {
                return;
            }

            volumeValueText.text = VolumeLabel + " " + Mathf.RoundToInt(
                (volumeSlider == null ? Day1Settings.DefaultVolume : volumeSlider.value) *
                100f) + "%";
        }

        /// <summary>
        /// The one place a deliberate settings change reaches the flow. A switch
        /// handler calls it as soon as it moves; the dragged volume waits until the
        /// panel closes. Either way the event fires once per real change, because the
        /// write behind it is forced past the autosave switch.
        /// </summary>
        private void CommitSettingsChange()
        {
            var current = CurrentSettings;
            if (appliedSettings != null && appliedSettings.SameAs(current))
            {
                return;
            }

            appliedSettings = current.Clone();
            SettingsChanged?.Invoke(current);
        }

        /// <summary>
        /// Puts a rejected command on screen instead of only in the editor log.
        /// The web toast stays for 2200 ms (main_extended.js:127-132); the deadline
        /// is unscaled so a stalling frame rate cannot stretch or cut the message.
        /// </summary>
        public void ShowNotice(string message)
        {
            if (noticePanel == null || noticeText == null)
            {
                return;
            }

            noticeText.text = OrEmpty(message);
            FitFormalNotice();
            noticePanel.SetActive(true);
            noticeDeadlineUnscaledTime = Time.unscaledTime + NoticeDurationSeconds;
        }

        public void HideNotice()
        {
            if (noticePanel != null)
            {
                noticePanel.SetActive(false);
            }
        }

        private void Update()
        {
            TickScreenTransitions();
            TickDialogueReveal();
            TickReadingControls();
            TickGuiMotion();
            UpdateTeaPreparationWorkspace();
            if (resetArmed && Time.unscaledTime >= resetArmDeadline) SetResetArmed(false);
            if (noticePanel != null && noticePanel.activeSelf &&
                Time.unscaledTime >= noticeDeadlineUnscaledTime)
            {
                noticePanel.SetActive(false);
            }
        }

        private void Build()
        {
            var rootRect = (RectTransform)transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            var font = LoadFont();
            var overlay = new Color(0.05f, 0.05f, 0.08f, 0.72f);
            var panelColor = new Color(0.04f, 0.04f, 0.07f, 0.86f);
            var buttonColor = new Color(0.12f, 0.12f, 0.18f, 0.95f);
            var accentColor = new Color(0.20f, 0.22f, 0.32f, 1f);

            statusText = CreateText(
                "StatusText", transform, font, 36, TextAnchor.MiddleLeft,
                Color.white, overlay);
            SetTopLeft(statusText.rectTransform, 24f, 18f, 1000f, 44f);

            sceneHeaderPanel = CreatePanel(
                "SceneHeaderPanel", transform, new Color(0.04f, 0.04f, 0.07f, 0.62f));
            SetTopLeft(
                sceneHeaderPanel.GetComponent<RectTransform>(), 24f, 64f, 960f, 170f);

            sceneTitleText = CreateText(
                "SceneTitle", sceneHeaderPanel.transform, font, 36,
                TextAnchor.UpperLeft, Color.white, Color.clear);
            SetTopLeft(sceneTitleText.rectTransform, 18f, 12f, 920f, 44f);

            // B1 字号对齐后的头部排布：三行小字抬到 24px（单行高约 23），行间距收 4px，
            // 依据是 Data/day1.json 里的最长串——.subtitle 17 字一行足够，.description 43 字
            // 在 920 宽里每行 38 字 ⇒ 两行约 46，而 legacy Text 默认 Truncate，盒子不够就裁字。
            // 描述底边 168 仍在头板 170 之内，不与 y=250 起的 ContextPanel 相碰。
            sceneSubtitleText = CreateText(
                "SceneSubtitle", sceneHeaderPanel.transform, font, 24,
                TextAnchor.UpperLeft, new Color(0.9f, 0.88f, 0.95f), Color.clear);
            SetTopLeft(sceneSubtitleText.rectTransform, 18f, 60f, 920f, 26f);

            sceneMetaText = CreateText(
                "SceneMeta", sceneHeaderPanel.transform, font, 24,
                TextAnchor.UpperLeft, new Color(0.72f, 0.82f, 0.95f), Color.clear);
            SetTopLeft(sceneMetaText.rectTransform, 18f, 90f, 920f, 26f);

            sceneDescriptionText = CreateText(
                "SceneDescription", sceneHeaderPanel.transform, font, 24,
                TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.9f), Color.clear);
            SetTopLeft(sceneDescriptionText.rectTransform, 18f, 120f, 920f, 48f);

            // B1 字号对齐后的右栏排布。24px 下单行实测高约 23.4，而 legacy Text 默认
            // Truncate，所以每段的高度按 PlayMode 实测的 preferredHeight 给：
            // ClueText（线索 + 「判断：」拼接）117 ⇒ 5 行、AnchorFact 70 ⇒ 3 行、
            // AnchorBoundary（带「虚构边界：」前缀共 67 字）约 5 行、TipStatusNote 47。
            // 面板从 620 长到 664：250 + 664 = 914，仍让开 y≈964 起的操作条；x 区间没动，
            // 所以 ChoicesPanel / DialoguePanel 那两条不重叠契约不受影响。
            contextPanel = CreatePanel(
                "ContextPanel", transform, new Color(0.04f, 0.04f, 0.07f, 0.72f));
            SetTopRight(
                contextPanel.GetComponent<RectTransform>(), 24f, 250f, 566f, 664f);

            moodText = CreateText(
                "MoodText", contextPanel.transform, font, 24,
                TextAnchor.UpperLeft, new Color(0.95f, 0.9f, 0.8f), Color.clear);
            SetTopLeft(moodText.rectTransform, 16f, 14f, 534f, 58f);

            clueText = CreateText(
                "ClueText", contextPanel.transform, font, 24,
                TextAnchor.UpperLeft, new Color(0.8f, 0.9f, 1f), Color.clear);
            SetTopLeft(clueText.rectTransform, 16f, 76f, 534f, 144f);

            anchorTitleText = CreateText(
                "AnchorTitle", contextPanel.transform, font, 24,
                TextAnchor.UpperLeft, Color.white, Color.clear);
            SetTopLeft(anchorTitleText.rectTransform, 16f, 224f, 534f, 30f);

            for (var index = 0; index < 3; index++)
            {
                var factText = CreateText(
                    "AnchorFact" + index, contextPanel.transform, font, 24,
                    TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.9f), Color.clear);
                SetTopLeft(factText.rectTransform, 16f, 258f + index * 72f, 534f, 72f);
                var facts = new List<Text>(anchorFactTexts) { factText };
                anchorFactTexts = facts.ToArray();
            }

            anchorBoundaryText = CreateText(
                "AnchorBoundary", contextPanel.transform, font, 24,
                TextAnchor.UpperLeft, new Color(0.75f, 0.78f, 0.85f), Color.clear);
            SetTopLeft(anchorBoundaryText.rectTransform, 16f, 478f, 534f, 126f);

            // Row B4: <figure id=observationEvidence hidden> (index.html:163) - the node
            // is there from the first frame and only #observationEvidence.hidden is
            // cleared once the player observes, so this build builds it once and lets
            // Render decide whether it is on screen. It is not a button: the web's
            // figure has no click handler, so raycasts are off and it cannot eat a press.
            evidenceArtImage = CreateArtImage("EvidenceArt", transform);
            SetTopRight(
                evidenceArtImage.GetComponent<RectTransform>(),
                EvidenceArtRight,
                EvidenceArtTop,
                EvidenceArtBoxSize,
                EvidenceArtBoxSize);
            evidenceArtImage.gameObject.SetActive(false);

            dialoguePanel = CreatePanel("DialoguePanel", transform, panelColor);
            Stretch(dialoguePanel.GetComponent<RectTransform>(), 90f, 120f, 640f, 240f);

            dialogueText = CreateText(
                "DialogueText", dialoguePanel.transform, font, 36,
                TextAnchor.UpperLeft, Color.white, Color.clear);
            Stretch(dialogueText.rectTransform, 24f, 64f, 24f, 44f);

            dialogueProgressText = CreateText(
                "DialogueProgress", dialoguePanel.transform, font, 24,
                TextAnchor.UpperRight, new Color(0.72f, 0.82f, 0.95f), Color.clear);
            SetTopRight(dialogueProgressText.rectTransform, 24f, 14f, 220f, 30f);

            advanceButton = CreateButton(
                "AdvanceButton", dialoguePanel.transform, font, "继续", 24);
            SetBottomRight(advanceButton.GetComponent<RectTransform>(), 24f, 20f, 180f, 56f);

            actionPanel = CreatePanel("ActionPanel", transform, overlay);
            var actionRect = actionPanel.GetComponent<RectTransform>();
            actionRect.anchorMin = new Vector2(0.5f, 0f);
            actionRect.anchorMax = new Vector2(0.5f, 0f);
            actionRect.pivot = new Vector2(0.5f, 0f);
            actionRect.sizeDelta = new Vector2(720f, 84f);
            actionRect.anchoredPosition = new Vector2(0f, 32f);

            observeButton = CreateButton(
                "ObserveButton", actionPanel.transform, font, "观察", 24);
            conversationButton = CreateButton(
                "ConversationButton", actionPanel.transform, font, "对话", 24);
            brewButton = CreateButton(
                "BrewButton", actionPanel.transform, font, "泡茶", 24);
            LayoutRow(actionPanel.transform, new[] { observeButton, conversationButton, brewButton });

            choicesPanel = CreatePanel("ChoicesPanel", transform, panelColor);
            // The right inset matches DialoguePanel's so the choice bars stay inside the
            // dialogue column. A 240 inset ran them under the narrative column at
            // x>=1330 and dimmed the anchor facts and the fictional-boundary note
            // (seen in the 2026-09-20 04-conversation-choices screenshot review);
            // Day1ViewTests.ChoicesPanel_NeverOverlapsTheNarrativePanels locks this in.
            Stretch(choicesPanel.GetComponent<RectTransform>(), 240f, 150f, 640f, 320f);
            var choiceLayout = choicesPanel.AddComponent<VerticalLayoutGroup>();
            choiceLayout.padding = new RectOffset(18, 18, 18, 18);
            choiceLayout.spacing = 12f;
            choiceLayout.childControlWidth = true;
            choiceLayout.childForceExpandHeight = false;
            choiceLayout.childAlignment = TextAnchor.MiddleCenter;

            for (var index = 0; index < 4; index++)
            {
                var choice = CreateButton(
                    "Choice:" + index, choicesPanel.transform, font, "", 24,
                    accentColor);
                choiceButtons.Add(choice);
                choiceLabels.Add(choice.GetComponentInChildren<Text>());
            }

            teaPanel = CreatePanel("TeaPanel", transform, panelColor);
            Stretch(teaPanel.GetComponent<RectTransform>(), 220f, 140f, 220f, 160f);

            var teaTitle = CreateText(
                "TeaTitle", teaPanel.transform, font, "选择茶叶", 36,
                TextAnchor.MiddleCenter, Color.white, Color.clear);
            SetTop(teaTitle.rectTransform, 16f, 20f, 800f, 44f);

            teaPreviewNameText = CreateText(
                "TeaPreviewName", teaPanel.transform, font, "", 24,
                TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f), Color.clear);
            SetTop(teaPreviewNameText.rectTransform, 24f, 68f, 1200f, 34f);

            teaPreviewText = CreateText(
                "TeaPreview", teaPanel.transform, font, "", 24,
                TextAnchor.UpperCenter, new Color(0.85f, 0.85f, 0.9f), Color.clear);
            SetTop(teaPreviewText.rectTransform, 24f, 104f, 1320f, 58f);

            var baseRow = CreateRow("BaseRow", teaPanel.transform, 70f, 70f);
            for (var index = 0; index < BaseIds.Length; index++)
            {
                var button = CreateButton(
                    "Base:" + BaseIds[index], baseRow.transform, font,
                    BaseName(BaseIds[index]), 24);
                baseButtons.Add(button);
            }

            var addonRow = CreateRow("AddonRow", teaPanel.transform, 0f, 70f);
            for (var index = 0; index < AddonIds.Length; index++)
            {
                var button = CreateButton(
                    "Addon:" + AddonIds[index], addonRow.transform, font,
                    AddonName(AddonIds[index]), 24);
                addonButtons.Add(button);
            }

            var temperatureRow = CreateRow("TemperatureRow", teaPanel.transform, -70f, 70f);
            for (var index = 0; index < Temperatures.Length; index++)
            {
                var button = CreateButton(
                    "Temperature:" + Temperatures[index], temperatureRow.transform, font,
                    Temperatures[index] + "°C", 24);
                temperatureButtons.Add(button);
            }

            var steepRow = CreateRow("SteepRow", teaPanel.transform, -140f, 70f);
            for (var index = 0; index < SteepSeconds.Length; index++)
            {
                var button = CreateButton(
                    "Steep:" + SteepSeconds[index], steepRow.transform, font,
                    SteepSeconds[index] + "秒", 24);
                steepButtons.Add(button);
            }

            var brewConfirm = CreateButton(
                "BrewConfirm", teaPanel.transform, font, "冲泡", 24, accentColor);
            SetBottomRight(brewConfirm.GetComponent<RectTransform>(), 24f, 20f, 180f, 56f);

            // The preset buttons can only express the three tea.json anchors. These two
            // steppers give the same axes the 1 degree / 1 second resolution the web range
            // inputs have, without moving the presets the ideal recipe is one tap away from.
            CreateStepper(
                "TemperatureStepper", teaPanel.transform, font, accentColor, -70f,
                out temperatureLowerButton, out temperatureRaiseButton,
                out temperatureValueText);
            CreateStepper(
                "SteepStepper", teaPanel.transform, font, accentColor, -140f,
                out steepLowerButton, out steepRaiseButton, out steepValueText);


            feedbackPanel = CreatePanel("FeedbackPanel", transform, panelColor);
            Stretch(feedbackPanel.GetComponent<RectTransform>(), 260f, 170f, 260f, 170f);

            feedbackGradeText = CreateText(
                "FeedbackGrade", feedbackPanel.transform, font, "", 48,
                TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f), Color.clear);
            SetTop(feedbackGradeText.rectTransform, 24f, 20f, 400f, 64f);

            feedbackTeaText = CreateText(
                "FeedbackTea", feedbackPanel.transform, font, "", 36,
                TextAnchor.MiddleCenter, Color.white, Color.clear);
            SetTop(feedbackTeaText.rectTransform, 24f, 92f, 800f, 44f);

            feedbackDetailText = CreateText(
                "FeedbackDetail", feedbackPanel.transform, font, "", 24,
                TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.9f), Color.clear);
            SetTop(feedbackDetailText.rectTransform, 24f, 140f, 800f, 44f);

            feedbackMemoryText = CreateText(
                "FeedbackMemory", feedbackPanel.transform, font, "", 24,
                TextAnchor.MiddleCenter, Color.white, Color.clear);
            SetTop(feedbackMemoryText.rectTransform, 24f, 190f, 800f, 44f);

            feedbackTitleText = CreateText(
                "FeedbackTitle", feedbackPanel.transform, font, "", 24,
                TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.75f), Color.clear);
            SetTop(feedbackTitleText.rectTransform, 24f, 244f, 1300f, 40f);

            feedbackBodyText = CreateText(
                "FeedbackBody", feedbackPanel.transform, font, "", 24,
                TextAnchor.UpperLeft, new Color(0.88f, 0.88f, 0.92f), Color.clear);
            SetTopLeft(feedbackBodyText.rectTransform, 40f, 290f, 1320f, 198f);

            var continueButton = CreateButton(
                "ContinueButton", feedbackPanel.transform, font, "继续", 24, accentColor);
            SetBottomRight(continueButton.GetComponent<RectTransform>(), 24f, 20f, 180f, 56f);

            backroomPanel = CreatePanel("BackroomPanel", transform, panelColor);
            Stretch(backroomPanel.GetComponent<RectTransform>(), 220f, 150f, 220f, 150f);

            var journalTitle = CreateText(
                "JournalTitle", backroomPanel.transform, font, "手账", 36,
                TextAnchor.MiddleCenter, Color.white, Color.clear);
            SetTop(journalTitle.rectTransform, 24f, 20f, 400f, 44f);

            backroomPromptText = CreateText(
                "BackroomPrompt", backroomPanel.transform, font, "", 24,
                TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.9f), Color.clear);
            SetTopLeft(backroomPromptText.rectTransform, 40f, 76f, 1400f, 68f);

            journalInput = CreateInputField("JournalInput", backroomPanel.transform, font);
            SetTopLeft(journalInput.GetComponent<RectTransform>(), 40f, 156f, 1400f, 220f);
            journalPlaceholderText =
                journalInput.transform.Find("Placeholder").GetComponent<Text>();

            saveJournalButton = CreateButton(
                "SaveJournal", backroomPanel.transform, font, "保存手账", 24, accentColor);
            SetBottomRight(saveJournalButton.GetComponent<RectTransform>(), 24f, 20f, 180f, 56f);

            // Row B16: <img id=journalDayArt> inside #page-journal (index.html:243), which
            // renderBackroom points at art.journal on every visit (main_extended.js:1043).
            // Being a child of the page is what makes it come and go with the page, so
            // Render only has to say whether the picture itself is there.
            journalArtImage = CreateArtImage("JournalArt", backroomPanel.transform);
            SetTopLeft(
                journalArtImage.GetComponent<RectTransform>(),
                JournalArtLeft,
                JournalArtTop,
                JournalArtWidth,
                JournalArtHeight);

            // Row G3's backroom door. The web's #cabinetButton is one hotspot row with three
            // parts - <b>茶柜</b>, <small>查看已解锁配方</small> and the live <em
            // id=cabinetHotspotStatus> (index.html:237) - and this build has no room of
            // clickable furniture to hang them in, so the three parts stack beside each other on
            // one button. The column is the free one: JournalArt stops at x 320, JournalInput
            // stops at y 376 and 保存手账 is bottom-right, so from 360/400 nothing here moves.
            backroomCabinetButton = CreateButton(
                "BackroomCabinetButton", backroomPanel.transform, font,
                CabinetEntryLabel, 24, buttonColor);
            SetTopLeft(
                backroomCabinetButton.GetComponent<RectTransform>(), 360f, 400f, 200f, 56f);

            backroomCabinetHintText = CreateText(
                "BackroomCabinetHint", backroomPanel.transform, font, BackroomCabinetHint, 24,
                TextAnchor.UpperLeft, new Color(0.75f, 0.78f, 0.85f), Color.clear);
            SetTopLeft(backroomCabinetHintText.rectTransform, 360f, 464f, 300f, 28f);

            // The <em> starts empty because renderRecipes() is what fills it (:1027) and no
            // render has run yet; UpdateCabinet rewrites it on every snapshot, which is the
            // point of the node - the player reads the shelf's size before opening it.
            cabinetHotspotStatusText = CreateText(
                "CabinetHotspotStatus", backroomPanel.transform, font, "", 24,
                TextAnchor.UpperLeft, new Color(0.72f, 0.82f, 0.95f), Color.clear);
            SetTopLeft(cabinetHotspotStatusText.rectTransform, 360f, 496f, 300f, 28f);

            // Row 3.2's 经营 door, and it is built but switched off: day1.json has no gate, so
            // RenderBackroom hides the whole row and the label stays the empty string it was
            // created with. Building it here and toggling it in render is what keeps the glyph
            // table out of this - the text can only ever be content.gate.*, never a literal.
            gateTitleText = CreateText(
                "GateTitle", backroomPanel.transform, font, "", 24,
                TextAnchor.UpperLeft, Color.white, Color.clear);
            SetTopLeft(gateTitleText.rectTransform, 360f, 540f, 620f, 32f);

            gateDescriptionText = CreateText(
                "GateDescription", backroomPanel.transform, font, "", 24,
                TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.9f), Color.clear);
            SetTopLeft(gateDescriptionText.rectTransform, 360f, 576f, 620f, 60f);

            gateButton = CreateButton(
                "GateButton", backroomPanel.transform, font, "", 24, accentColor);
            SetTopLeft(gateButton.GetComponent<RectTransform>(), 360f, 644f, 620f, 56f);
            gateRowObjects = new[]
            {
                gateTitleText.gameObject, gateDescriptionText.gameObject, gateButton.gameObject
            };
            SetGateRowVisible(false);

            placeholderNotice = CreateTextObject(
                "PlaceholderNotice", transform, font,
                "", 24,
                TextAnchor.MiddleLeft, new Color(0.7f, 0.8f, 1f, 0.9f), overlay);
            SetBottomLeft(placeholderNotice.GetComponent<RectTransform>(), 20f, 18f, 560f, 36f);
            placeholderNotice.SetActive(false);

            // D8: the web keeps its write state in the topbar (#saveState, index.html:134)
            // and its switches on a settings page reached from the menu (index.html:116-123).
            // This build has no menu yet, so the readout sits in the top band next to a
            // 设置 button and the page opens as a panel over the table. Both land in the
            // band that the 2026-09-21 parity measurement found free: statusText runs to
            // x 1024 and ContextPanel starts at y 250, so the top-right corner is clear.
            saveStateText = CreateText(
                "SaveStateText", transform, font, SaveStateUnsavedText, 24,
                TextAnchor.MiddleRight, new Color(0.72f, 0.82f, 0.95f), Color.clear);
            SetTopRight(saveStateText.rectTransform, 184f, 22f, 190f, 36f);

            settingsButton = CreateButton(
                "SettingsButton", transform, font, SettingsTitle, 24, buttonColor);
            SetTopRight(
                settingsButton.GetComponent<RectTransform>(), 24f, 18f, 150f, 44f);

            // Row G5: the rest of .topbar-actions. The web's order inside that flex row is
            // 主菜单, #saveState, 保存, 重置 (index.html:132-137), so the three new buttons
            // keep that left-to-right order and the readout keeps the one slot it has held
            // since D8 - it is pinned at right 184 by Day1MenuViewTests' non-regression
            // assertion, which is also what makes the settings-suite screenshots of the
            // last batch stay comparable with this batch's.
            //
            // The 设置 button is not in the web's topbar (the web reaches settings from the
            // menu), and it stays: row G4 shipped it there, and removing it now would break
            // the path those screenshots and Day1SettingsPlayModeTests drive.
            //
            // The three icon <img>s (assets/icons/navigation/*.png) are not rebuilt here,
            // which is the only reason this row cannot be judged equivalent: the web's
            // buttons are icon + .topbar-label, these are label only.
            topMenuButton = CreateButton(
                "TopMenuButton", transform, font, TopMenuLabel, 24, buttonColor);
            SetTopRight(
                topMenuButton.GetComponent<RectTransform>(), 704f, 18f, 150f, 44f);
            topSaveButton = CreateButton(
                "TopSaveButton", transform, font, TopSaveLabel, 24, buttonColor);
            SetTopRight(
                topSaveButton.GetComponent<RectTransform>(), 544f, 18f, 150f, 44f);
            topResetButton = CreateButton(
                "TopResetButton", transform, font, TopResetLabel, 24, buttonColor);
            SetTopRight(
                topResetButton.GetComponent<RectTransform>(), 384f, 18f, 150f, 44f);

            tipActionLabel = CreateText(
                "TipActionLabel", transform, font, TipActionText, 24,
                TextAnchor.MiddleLeft, new Color(0.7f, 0.8f, 1f, 0.9f), Color.clear);
            SetBottomLeft(tipActionLabel.rectTransform, 24f, 60f, 540f, 30f);

            // Row G1: <section class="main-menu" id="mainMenu"> (index.html:88-106). Built
            // here - after the day's nodes, before the settings page and the toast -
            // because uGUI layers siblings by creation order and all three claims have to
            // hold at once: the plate covers the table, the settings page opens over the
            // door it is reached from, and a rejected action stays readable on top.
            //
            // The web's setApplicationView() unmounts the game page instead of covering it
            // (:342-359). Covering is this build's shape, so the two properties that make
            // the cover total are not decoration: an opaque colour and a raycast target.
            // The plate is active as built, because the web boots onto this section
            // (init() → showMainMenu(), :1283-1291) rather than onto the day.
            menuPanel = CreatePanel(
                "MenuPanel", transform, new Color(0.051f, 0.055f, 0.094f, 1f));
            Stretch(menuPanel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            menuPanel.SetActive(false);

            // .menu-hero, in the .panel tint of art-skin.css:7-10 over the page background.
            // It is centred and 760 wide rather than the web's full 1380 shell because that
            // is the box every other modal page in this build already uses (settingsPanel
            // is the same width), and the plate behind it is opaque either way.
            var menuHeroPanel = CreatePanel(
                "MenuHeroPanel", menuPanel.transform,
                new Color(0.035f, 0.075f, 0.122f, 0.94f));
            Stretch(menuHeroPanel.GetComponent<RectTransform>(), 580f, 410f, 580f, 150f);

            var menuInk = new Color(0.969f, 0.941f, 0.906f);
            var menuMuted = new Color(0.608f, 0.596f, 0.667f);

            // 24px is this build's small-text floor and 48 sits on the 12px grid, so the
            // hero keeps the web's two sizes as two grid steps; the boxes are sized from
            // the measured ~24.5px-per-glyph advance at 24px so nothing truncates.
            var menuTitleText = CreateText(
                "MenuTitle", menuHeroPanel.transform, font, MenuTitle, 48,
                TextAnchor.UpperLeft, menuInk, Color.clear);
            SetTopLeft(menuTitleText.rectTransform, 40f, 40f, 500f, 100f);

            var menuTaglineText = CreateText(
                "MenuTagline", menuHeroPanel.transform, font, MenuTagline, 24,
                TextAnchor.UpperLeft, menuMuted, Color.clear);
            SetTopLeft(menuTaglineText.rectTransform, 40f, 150f, 560f, 32f);

            // .menu-actions: the web gives 开始新游戏 width:100% (style.css .primary-button)
            // and both buttons are block-ish siblings, so they stack. accentColor stands in
            // for the ruby gradient - the primary/secondary pair is kept, its exact paint
            // is not, and that stays a disclosed difference in this batch's matrix note.
            newGameButton = CreateButton(
                "MenuNewGameButton", menuHeroPanel.transform, font, MenuNewGameLabel, 24,
                accentColor);
            SetTopLeft(newGameButton.GetComponent<RectTransform>(), 40f, 200f, 680f, 56f);

            menuContinueButton = CreateButton(
                "MenuContinueButton", menuHeroPanel.transform, font, MenuContinueLabel, 24,
                buttonColor);
            menuContinueButton.interactable = false;
            SetTopLeft(
                menuContinueButton.GetComponent<RectTransform>(), 40f, 268f, 680f, 56f);

            // #menuSaveHint. Its text is the no-save wording because that is the literal
            // in index.html:98, and renderMenuState() only rewrites it per boot.
            menuSaveHintText = CreateText(
                "MenuSaveHint", menuHeroPanel.transform, font, MenuSaveHintAbsentText, 24,
                TextAnchor.UpperLeft, menuMuted, Color.clear);
            SetTopLeft(menuSaveHintText.rectTransform, 40f, 336f, 560f, 32f);

            // The three .menu-grid cards, in the web's own order: 剧情回顾, 茶柜, 设置
            // (index.html:101-103). All three now back onto behaviour - 茶柜 landed with Stage 7,
            // once the recipe section tea.json already carried was parsed (rows C5/C6/G3), and
            // 剧情回顾 with this batch, once the recap had a panel to open (row G2). What this build
            // still does not do is list the web's other three nights, which the scope ruling
            // registers as the boundary rather than pretending the grid is complete.
            //
            // They sit in one horizontal row of three equal columns, which is what the web's own
            // .menu-grid is: grid-template-columns:repeat(3,1fr) (css-menu-grid.txt:11). The first
            // cut of this batch stacked the three vertically and moving the grid's FIRST card to the
            // top forced 设置 down into the day's AdvanceButton - Day1ViewportFitPlayModeTests
            // reported the pair overlapping by 1800 design px² - because the band between the hero
            // box's bottom (world y -130) and that button's top (world y -344) is only ~158px and
            // three 104px rows (56 + 8 + 32 + 8) do not fit it. Reflowing to the web's three
            // columns costs nothing the vertical version bought and clears both bounds: each column
            // is 360 wide at left edges 408 / 780 / 1152 (a 12px gap), so the row is 1104 wide and
            // centred on the plate, and a single 56px button plus a 32px caption at top-inset 700
            // sits 30px below the hero and 128px above AdvanceButton. Reading order is left to right,
            // so 剧情回顾's column is the leftmost and 设置 the rightmost, matching :101-103 without
            // the upside-down-column risk the vertical note worried over. The longest caption,
            // 查看已解锁配方与自制茶 (11 glyphs), lands around 270px at this 24px size and so stays
            // on one line inside a 360px column - narrower would truncate under CreateText's default
            // Wrap/Truncate overflow. Icons stay glyph art, and each caption sits under its button
            // rather than inside it because CreateButton's label is stretched and centred.
            menuStoryButton = CreateButton(
                "MenuStoryButton", menuPanel.transform, font, StoryEntryLabel, 24,
                buttonColor);
            SetTopLeft(
                menuStoryButton.GetComponent<RectTransform>(), 408f, 700f, 360f, 56f);

            menuStoryHintText = CreateText(
                "MenuStoryCardHint", menuPanel.transform, font, StoryCardHint, 24,
                TextAnchor.UpperLeft, menuMuted, Color.clear);
            // Service controls enforce a 68px button height; leave 8px before each caption.
            SetTopLeft(menuStoryHintText.rectTransform, 408f, 776f, 360f, 32f);

            menuCabinetButton = CreateButton(
                "MenuCabinetButton", menuPanel.transform, font, CabinetEntryLabel, 24,
                buttonColor);
            SetTopLeft(
                menuCabinetButton.GetComponent<RectTransform>(), 780f, 700f, 360f, 56f);

            menuCabinetHintText = CreateText(
                "MenuCabinetCardHint", menuPanel.transform, font, MenuCabinetCardHint, 24,
                TextAnchor.UpperLeft, menuMuted, Color.clear);
            SetTopLeft(menuCabinetHintText.rectTransform, 780f, 776f, 360f, 32f);

            menuSettingsButton = CreateButton(
                "MenuSettingsButton", menuPanel.transform, font, SettingsTitle, 24,
                buttonColor);
            SetTopLeft(
                menuSettingsButton.GetComponent<RectTransform>(), 1152f, 700f, 360f, 56f);

            var menuSettingsHintText = CreateText(
                "MenuSettingsCardHint", menuPanel.transform, font, MenuSettingsCardHint, 24,
                TextAnchor.UpperLeft, menuMuted, Color.clear);
            SetTopLeft(menuSettingsHintText.rectTransform, 1152f, 776f, 360f, 32f);

            menuQuitButton = CreateButton(
                "MenuQuitButton", menuPanel.transform, font, MenuQuitLabel, 24,
                buttonColor);
            SetTopLeft(menuQuitButton.GetComponent<RectTransform>(), 780f, 840f, 360f, 56f);

            // Rows C5/C6/G3: the tea cabinet. One panel where the web has two pages - #cabinetPage
            // behind the menu card (index.html:111) and #cabinetPanel behind the backroom hotspot
            // (:250) - because this build has no menu page stack to push onto and no room of
            // furniture to click: it has the plate and the backroom page, and each gets one door
            // into this shared shelf. That is a registered form difference (§5 of the Stage 7
            // design note), and the price of paying it is that every entry-dependent string below
            // has to be rewritten on every open, which Day1CabinetViewTests pins.
            //
            // Created here, after the day's nodes and the plate but before the settings page and
            // the toast, because uGUI layers siblings by creation order and three claims have to
            // hold at once: the shelf covers both pages it is reached from, the settings page
            // still opens over the door it is reached from, and a rejected action reads on top of
            // everything. The same rule the plate states at its own build site; this stage first
            // put the shelf after the settings page and Day1SettingsViewTests /
            // Day1SceneContractTests' sibling reads caught it as three regressions.
            //
            // The paint is the plate's opaque colour, not panelColor: at 0.86 alpha the day behind
            // would show through and the cover would only be a suggestion, and a cover that lets a
            // click through to the brewing table is the bug this shape invites.
            cabinetPanel = CreatePanel(
                "CabinetPanel", transform, new Color(0.051f, 0.055f, 0.094f, 1f));
            Stretch(
                cabinetPanel.GetComponent<RectTransform>(),
                CabinetPanelSideInset,
                CabinetPanelVerticalInset,
                CabinetPanelSideInset,
                CabinetPanelVerticalInset);

            var cabinetMuted = new Color(0.75f, 0.78f, 0.85f);

            // The heading block is #cabinetPage's .app-page-heading / #cabinetPanel's
            // .room-subheading: a location tag, a heading two steps larger, and one sentence.
            cabinetLocationText = CreateText(
                "CabinetLocation", cabinetPanel.transform, font, "", 24,
                TextAnchor.UpperLeft, cabinetMuted, Color.clear);
            SetTopLeft(
                cabinetLocationText.rectTransform, CabinetPadding, 16f, 640f, 28f);

            cabinetTitleText = CreateText(
                "CabinetTitle", cabinetPanel.transform, font, "", 36,
                TextAnchor.UpperLeft, Color.white, Color.clear);
            SetTopLeft(cabinetTitleText.rectTransform, CabinetPadding, 46f, 640f, 44f);

            cabinetHintText = CreateText(
                "CabinetHint", cabinetPanel.transform, font, "", 24,
                TextAnchor.UpperLeft, cabinetMuted, Color.clear);
            SetTopLeft(cabinetHintText.rectTransform, CabinetPadding, 92f, 900f, 28f);

            // .page-back-button in the heading's right corner (:112); the backroom subpanel has
            // no such node in the web and gets this build's 返回 instead.
            cabinetBackButton = CreateButton(
                "CabinetBackButton", cabinetPanel.transform, font, CabinetMenuBackLabel, 24,
                buttonColor);
            SetTopRight(
                cabinetBackButton.GetComponent<RectTransform>(),
                CabinetPadding,
                16f,
                180f,
                52f);

            // #collectionSummary / #cabinetRecipeCount. The web has three count nodes across its
            // two pages and this build has one, rewritten per entry from the same card list the
            // shelf draws - which is the difference the design note registers, and the reason the
            // number cannot disagree with what is on screen.
            cabinetSummaryText = CreateText(
                "CabinetSummary", cabinetPanel.transform, font, "", 24,
                TextAnchor.UpperRight, cabinetMuted, Color.clear);
            SetTopRight(
                cabinetSummaryText.rectTransform, CabinetPadding, 84f, 420f, 28f);

            // The row the cards are laid into, and nothing else: an Image only because CreatePanel
            // is the one helper that makes a positioned box here, and its raycast target is
            // switched off so the empty area under the cards cannot eat a press.
            cabinetCardRoot = CreatePanel(
                "CabinetCardRoot", cabinetPanel.transform, new Color(0f, 0f, 0f, 0f));
            cabinetCardRoot.GetComponent<Image>().raycastTarget = false;
            Stretch(
                cabinetCardRoot.GetComponent<RectTransform>(),
                CabinetPadding,
                20f,
                CabinetPadding,
                CabinetHeaderHeight);

            cabinetPanel.SetActive(false);

            // Row G2 (Stage 10): #storyPage, the recap. index.html:107 and :111 give the two menu
            // pages the same two classes (section.app-page.panel), so this is the shelf's box again
            // down to the insets and the opaque plate colour, with the shelf's header band and card
            // area: two covers of different sizes stacked in one plate is a difference this build
            // would have invented.
            //
            // Created after the shelf and before the settings page and the toast for the same reason
            // the shelf is - uGUI layers siblings by creation order, and Day1SceneContractTests reads
            // the last two slots of this transform as a saved-scene contract. What is new here is
            // that the recap has to sit over the shelf: the two pages are mutually exclusive in the
            // web (setApplicationView unmounts the other, main_extended.js:342-359) and this build
            // can only say so by draw order, since both are covers of one plate.
            //
            // The header is written once, at build, because this page has one door
            // (index.html:101, bound at :1243) and therefore no entry-dependent strings to rewrite -
            // the exact opposite of the shelf's situation, and the reason there is no
            // ApplyStoryEntry next to ApplyCabinetEntry. The rows are built empty: openMenuPage()
            // calls renderStoryRecap() on every visit (:384), so what a row says is a fact about the
            // snapshot at the moment the card was pressed, not a fact about the scene.
            storyPanel = CreatePanel(
                "StoryPanel", transform, new Color(0.051f, 0.055f, 0.094f, 1f));
            Stretch(
                storyPanel.GetComponent<RectTransform>(),
                CabinetPanelSideInset,
                CabinetPanelVerticalInset,
                CabinetPanelSideInset,
                CabinetPanelVerticalInset);

            var storyMuted = new Color(0.75f, 0.78f, 0.85f);

            // .app-page-heading again: the location tag, the h2 two steps larger, one sentence, and
            // the .page-back-button in the top right. #storyPage's copy is fixed
            // (index.html:108-109), so the three texts carry their constants from the start.
            storyLocationText = CreateText(
                "StoryLocation", storyPanel.transform, font, StoryMenuLocationText, 24,
                TextAnchor.UpperLeft, storyMuted, Color.clear);
            SetTopLeft(
                storyLocationText.rectTransform, CabinetPadding, 16f, 640f, 28f);

            storyTitleText = CreateText(
                "StoryTitle", storyPanel.transform, font, StoryMenuTitleText, 36,
                TextAnchor.UpperLeft, Color.white, Color.clear);
            SetTopLeft(storyTitleText.rectTransform, CabinetPadding, 46f, 640f, 44f);

            storyHintText = CreateText(
                "StoryHint", storyPanel.transform, font, StoryMenuHintText, 24,
                TextAnchor.UpperLeft, storyMuted, Color.clear);
            SetTopLeft(storyHintText.rectTransform, CabinetPadding, 92f, 900f, 28f);

            storyBackButton = CreateButton(
                "StoryBackButton", storyPanel.transform, font, StoryBackLabel, 24,
                buttonColor);
            SetTopRight(
                storyBackButton.GetComponent<RectTransform>(),
                CabinetPadding,
                16f,
                180f,
                52f);

            // The row area, and nothing else - the same transparent, click-through box the shelf's
            // cards are laid into, so the empty space under a one-row list cannot eat a press.
            storyRowRoot = CreatePanel(
                "StoryRowRoot", storyPanel.transform, new Color(0f, 0f, 0f, 0f));
            storyRowRoot.GetComponent<Image>().raycastTarget = false;
            Stretch(
                storyRowRoot.GetComponent<RectTransform>(),
                CabinetPadding,
                20f,
                CabinetPadding,
                CabinetHeaderHeight);

            storyPanel.SetActive(false);

            // Row F3. The demo's live region is hidden by clipping, not by display:none
            // (index.html:135 with .sr-only), so the equivalent here is a node that is in the
            // hierarchy and rebuilt every frame but paints nothing: a deactivated Text would satisfy
            // "invisible" while making the seam unreadable while the game runs, which is the half of
            // the row that has to be assertable. No Selectable is added, because this is not a
            // control on either side - Day1AnnouncementPlayModeTests asserts that.
            //
            // It is created here rather than at the end of Build() because the last two sibling
            // slots of this transform are a saved-scene contract - the notice bar topmost and the
            // settings card directly below it (Day1SceneContractTests.cs:166, :217, :490, :494) - and
            // an invisible node has no draw order to defend.
            // It carries the reference canvas' own box (1920x1080, wrapping) rather than a 2x2
            // clipping box, because the font suite's layout census
            // (Day1FontPlayModeTests.UiText_Sizes_AllSitOnTheGrid_WithNoLayoutBreak) reads every
            // Text's preferred size against its rect whatever its alpha is: a node this thin would be
            // reported as a layout break the moment the channel carries a sentence, and the sentence
            // is the only thing this node is for. Wrapping horizontally is what keeps that reading
            // honest - the announced string is one sentence, never a paragraph.
            announcerText = CreateText(
                "AnnouncerText", transform, font, "", 24,
                TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0f), Color.clear);
            announcerText.raycastTarget = false;
            announcerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            announcerText.verticalOverflow = VerticalWrapMode.Overflow;
            SetTopLeft(announcerText.rectTransform, 0f, 0f, 1920f, 1080f);

            settingsPanel = CreatePanel("SettingsPanel", transform, panelColor);
            Stretch(settingsPanel.GetComponent<RectTransform>(), 600f, 360f, 600f, 360f);

            var settingsTitle = CreateText(
                "SettingsTitle", settingsPanel.transform, font, SettingsTitle, 36,
                TextAnchor.MiddleLeft, Color.white, Color.clear);
            SetTopLeft(settingsTitle.rectTransform, 32f, 20f, 300f, 40f);

            var autoSaveRowLabel = CreateText(
                "AutoSaveLabel", settingsPanel.transform, font, AutoSaveLabel, 24,
                TextAnchor.MiddleLeft, Color.white, Color.clear);
            SetTopLeft(autoSaveRowLabel.rectTransform, 32f, 78f, 320f, 32f);
            var autoSaveRowHint = CreateText(
                "AutoSaveHint", settingsPanel.transform, font, AutoSaveHint, 24,
                TextAnchor.UpperLeft, new Color(0.75f, 0.78f, 0.85f), Color.clear);
            SetTopLeft(autoSaveRowHint.rectTransform, 32f, 112f, 480f, 24f);
            autoSaveToggle = CreateToggle(
                "AutoSaveToggle", settingsPanel.transform, true);
            SetTopRight(autoSaveToggle.GetComponent<RectTransform>(), 32f, 82f, 40f, 40f);

            var tipsRowLabel = CreateText(
                "TipsLabel", settingsPanel.transform, font, TipsLabel, 24,
                TextAnchor.MiddleLeft, Color.white, Color.clear);
            SetTopLeft(tipsRowLabel.rectTransform, 32f, 156f, 320f, 32f);
            var tipsRowHint = CreateText(
                "TipsHint", settingsPanel.transform, font, TipsHint, 24,
                TextAnchor.UpperLeft, new Color(0.75f, 0.78f, 0.85f), Color.clear);
            SetTopLeft(tipsRowHint.rectTransform, 32f, 190f, 480f, 24f);
            tipsToggle = CreateToggle("TipsToggle", settingsPanel.transform, true);
            SetTopRight(tipsToggle.GetComponent<RectTransform>(), 32f, 160f, 40f, 40f);

            var volumeRowLabel = CreateText(
                "VolumeLabel", settingsPanel.transform, font, VolumeLabel, 24,
                TextAnchor.MiddleLeft, Color.white, Color.clear);
            SetTopLeft(volumeRowLabel.rectTransform, 32f, 236f, 90f, 32f);
            volumeSlider = CreateSlider(
                "VolumeSlider", settingsPanel.transform, accentColor,
                Day1Settings.MinimumVolume, Day1Settings.MaximumVolume,
                Day1Settings.DefaultVolume);
            SetTopLeft(volumeSlider.GetComponent<RectTransform>(), 130f, 244f, 340f, 20f);
            volumeValueText = CreateText(
                "VolumeValueText", settingsPanel.transform, font, 24,
                TextAnchor.MiddleLeft, new Color(0.85f, 0.85f, 0.9f), Color.clear);
            SetTopLeft(volumeValueText.rectTransform, 486f, 236f, 210f, 32f);

            settingsCloseButton = CreateButton(
                "SettingsCloseButton", settingsPanel.transform, font, "返回", 24,
                buttonColor);
            SetBottomRight(
                settingsCloseButton.GetComponent<RectTransform>(), 24f, 18f, 160f, 52f);

            // D7: the .settings-danger box of the web's settings page, which is a heading
            // and one button on a row of their own (index.html:122). The band under the
            // volume row is what the 720x360 panel still has free, and the button is kept
            // on the left half so the page's one destructive control does not sit next to
            // the 返回 it would otherwise be mistaken for. The warm red is the web's own
            // danger tint, darkened to stay readable under the 24px ink.
            dangerHeadingText = CreateText(
                "DangerHeading", settingsPanel.transform, font, DangerHeading, 24,
                TextAnchor.MiddleLeft, new Color(0.94f, 0.62f, 0.58f), Color.clear);
            SetTopLeft(dangerHeadingText.rectTransform, 32f, 296f, 130f, 28f);

            clearSaveButton = CreateButton(
                "ClearSaveButton", settingsPanel.transform, font, ClearSaveLabel, 24,
                new Color(0.36f, 0.12f, 0.14f, 0.96f));
            SetTopLeft(
                clearSaveButton.GetComponent<RectTransform>(), 170f, 288f, 250f, 44f);

            // The other two labels body.no-tips hides: .hidden-label sits in the status
            // card heading and .status-note under the bars (index.html:66-69). Here both
            // belong to the context column, below the anchor boundary note.
            tipHiddenLabel = CreateText(
                "TipHiddenLabel", contextPanel.transform, font, TipHiddenText, 24,
                TextAnchor.MiddleRight, new Color(0.7f, 0.75f, 0.85f), Color.clear);
            SetTopLeft(tipHiddenLabel.rectTransform, 16f, 608f, 120f, 48f);
            tipStatusNote = CreateText(
                "TipStatusNote", contextPanel.transform, font, TipStatusNoteText, 24,
                TextAnchor.MiddleLeft, new Color(0.75f, 0.78f, 0.85f), Color.clear);
            // B1 字号对齐：这句提示 20 个字，15px 时一行 273 装得下，抬到 24px 后实测两行
            // （491x47），而 legacy Text 的 verticalOverflow 默认 Truncate，第二行会被裁掉。
            // 所以高度给到 48，并跟着右栏重排下移到 608（上方 AnchorBoundary 现在占到 604）：
            // 608 + 48 = 656 仍在面板 664 之内。
            SetTopLeft(tipStatusNote.rectTransform, 144f, 608f, 406f, 48f);

            // The panel is an overlay the player opens; it must not cover the table
            // while they are playing.
            settingsPanel.SetActive(false);
            appliedSettings = new Day1Settings();
            RefreshVolumeValueText();

            // Rejected commands used to reach Debug.LogWarning only, so a player clicking
            // an unavailable action saw nothing. This mirrors the web toast (index.html:279,
            // role="status", #f3e8dd on #352732, 2200 ms) and sits above the action row.
            noticePanel = CreatePanel("NoticePanel", transform, new Color(
                0.953f, 0.910f, 0.867f, 0.96f));
            var noticeRect = noticePanel.GetComponent<RectTransform>();
            noticeRect.anchorMin = new Vector2(0.5f, 0f);
            noticeRect.anchorMax = new Vector2(0.5f, 0f);
            noticeRect.pivot = new Vector2(0.5f, 0f);
            noticeRect.sizeDelta = new Vector2(820f, 56f);
            noticeRect.anchoredPosition = new Vector2(0f, 132f);

            noticeText = CreateText(
                "NoticeText", noticePanel.transform, font, "", 24,
                TextAnchor.MiddleCenter, new Color(0.208f, 0.153f, 0.196f), Color.clear);
            Stretch(noticeText.rectTransform, 18f, 4f, 18f, 4f);
            noticePanel.SetActive(false);

            ApplyArt();
            Wire();
            menuPanel.SetActive(true);
            noticePanel.transform.SetAsLastSibling();
        }

        /// <summary>
        /// Applies the assigned art sprites to panels and buttons. Safe to
        /// call with unassigned fields: any missing sprite keeps the flat
        /// placeholder color so runtime and tests still work.
        /// </summary>
        public void ApplyArt()
        {
            ApplyButtonSprite(
                advanceButton,
                primaryButtonSprite,
                null);
            ApplyButtonSprite(
                observeButton,
                actionButtonSprite,
                BuildSpriteState(
                    actionButtonHoverSprite,
                    actionButtonPressedSprite,
                    actionButtonDisabledSprite));
            ApplyButtonSprite(
                conversationButton,
                actionButtonSprite,
                BuildSpriteState(
                    actionButtonHoverSprite,
                    actionButtonPressedSprite,
                    actionButtonDisabledSprite));
            ApplyButtonSprite(
                brewButton,
                actionButtonSprite,
                BuildSpriteState(
                    actionButtonHoverSprite,
                    actionButtonPressedSprite,
                    actionButtonDisabledSprite));

            var brewConfirm = teaPanel == null
                ? null
                : teaPanel.transform.Find("BrewConfirm");
            if (brewConfirm != null)
            {
                ApplyButtonSprite(
                    brewConfirm.GetComponent<Button>(),
                    primaryButtonSprite,
                    null);
            }

            var continueButton = feedbackPanel == null
                ? null
                : feedbackPanel.transform.Find("ContinueButton");
            if (continueButton != null)
            {
                ApplyButtonSprite(
                    continueButton.GetComponent<Button>(),
                    primaryButtonSprite,
                    null);
            }

            ApplyButtonSprite(
                saveJournalButton,
                primaryButtonSprite,
                null);

            for (var index = 0; index < choiceButtons.Count; index++)
            {
                ApplyButtonSprite(
                    choiceButtons[index],
                    choiceButtonSprite,
                    null);
            }

            AddButtonIcon(observeButton, observeIcon);
            AddButtonIcon(conversationButton, talkIcon);
            AddButtonIcon(brewButton, brewIcon);

            for (var index = 0; index < baseButtons.Count; index++)
            {
                AddButtonIcon(
                    baseButtons[index],
                    index >= 0 && index < baseSprites.Length
                        ? baseSprites[index]
                        : null);
            }

            for (var index = 0; index < addonButtons.Count; index++)
            {
                AddButtonIcon(
                    addonButtons[index],
                    index >= 0 && index < addonSprites.Length
                        ? addonSprites[index]
                        : null);
            }

            // Rows B4 / B16. Assigned here rather than in Build because the sprites come
            // from the builder's serialized fields, and a scene built before this stage
            // has neither the nodes nor the art: both null-guards keep that scene on
            // screen with no picture, which is the degradation the web gets from an
            // <img> whose src never loads.
            if (evidenceArtImage != null)
            {
                evidenceArtImage.sprite = evidenceSprite;
            }

            if (journalArtImage != null)
            {
                journalArtImage.sprite = journalArtSprite;
            }
        }

        /// <summary>
        /// One non-interactive picture node: an <see cref="Image"/> that keeps the
        /// sprite's own aspect ratio and cannot swallow a press. Deliberately just the
        /// picture - the dark back plate and 1px gold border the web wraps its figures
        /// in (art-skin.css .art-frame) would cost three more nodes each for no
        /// information, so the missing decoration is logged as a parity limitation
        /// instead of being quietly redrawn differently.
        /// </summary>
        private static Image CreateArtImage(string name, Transform parent)
        {
            var artObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            artObject.transform.SetParent(parent, false);
            var image = artObject.GetComponent<Image>();
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static SpriteState BuildSpriteState(
            Sprite hover,
            Sprite pressed,
            Sprite disabled)
        {
            var state = new SpriteState();
            if (hover != null)
            {
                state.highlightedSprite = hover;
            }

            if (pressed != null)
            {
                state.pressedSprite = pressed;
            }

            if (disabled != null)
            {
                state.disabledSprite = disabled;
            }

            return state;
        }

        private static void ApplyButtonSprite(
            Button button,
            Sprite sprite,
            SpriteState? spriteState)
        {
            if (button != null && IsFormalCinematicTransform(button.transform)) return;
            if (button != null && IsFormalNarrativeTransform(button.transform)) return;
            if (button == null || sprite == null)
            {
                return;
            }

            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

            if (spriteState.HasValue)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = spriteState.Value;
            }
        }

        private static void AddButtonIcon(Button button, Sprite sprite)
        {
            if (button == null || sprite == null)
            {
                return;
            }

            var existing = button.transform.Find("ArtIcon");
            RectTransform iconRect;
            if (existing == null)
            {
                var iconObject = new GameObject(
                    "ArtIcon",
                    typeof(RectTransform),
                    typeof(Image));
                iconObject.transform.SetParent(button.transform, false);
                iconRect = (RectTransform)iconObject.transform;
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
            }
            else
            {
                iconRect = (RectTransform)existing;
            }

            iconRect.anchoredPosition =
                new Vector2(IconButtonLeft, iconRect.anchoredPosition.y);
            iconRect.sizeDelta = new Vector2(IconButtonSize, IconButtonSize);

            var image = iconRect.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;

            var labelObject = button.transform.Find("Label");
            if (labelObject != null)
            {
                var labelRect = (RectTransform)labelObject;
                labelRect.offsetMin = new Vector2(
                    IconLabelLeftInset,
                    labelRect.offsetMin.y);
            }
        }


        public void ResetSessionDrafts()
        {
            ResetScreenTransitions();
            ResetGuiFeedback();
            selectedBase = "white";
            selectedAddon = "osmanthus";
            selectedTemperature = 80;
            selectedSteep = 60;
            if (journalInput != null) journalInput.SetTextWithoutNotify(string.Empty);
            renderedJournalText = null;
            renderedFeedbackIdentity = null;
            feedbackDetailsExpanded = false;
            ApplyFeedbackDetails();
            foreach (var overlay in new[] { infoPanel, brewReviewPanel, settingsPanel, cabinetPanel, storyPanel, menuPanel, unsavedJournalPanel })
                if (overlay != null) SetPageVisible(overlay, false, 0);
            activeModal = null;
            SetClearSaveArmed(false);
            SetResetArmed(false);
            RefreshBrewingButtons();
            RefreshModalInteraction();
            var held = focusBeforeModal == null ? null : focusBeforeModal.GetComponent<Selectable>();
            if (held != null && held.gameObject.activeInHierarchy && held.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(held.gameObject);
            focusBeforeModal = null;
            ApplyStoryFocus();
        }

        private void EnsureServiceControls()
        {
            var font = LoadFont();
            var color = new Color(0.04f, 0.04f, 0.07f, 0.94f);
            characterViewport = FindComponent<RectTransform>(transform, "CharacterViewport");
            if (characterViewport == null)
            {
                var viewport = new GameObject("CharacterViewport", typeof(RectTransform));
                viewport.transform.SetParent(transform, false);
                characterViewport = viewport.GetComponent<RectTransform>();
                viewport.transform.SetAsFirstSibling();
            }
            servicePanel = FindComponent<RectTransform>(transform, "ServicePanel")?.gameObject;
            if (servicePanel == null)
            {
                servicePanel = CreatePanel("ServicePanel", transform, color);
                customerNeedText = CreateText("CustomerNeed", servicePanel.transform, font, "", 24,
                    TextAnchor.UpperLeft, Color.white, Color.clear);
                serviceProgressText = CreateText("ServiceProgress", servicePanel.transform, font, "", 24,
                    TextAnchor.UpperLeft, new Color(0.72f, 0.82f, 0.95f), Color.clear);
                CreateButton("InfoButton", servicePanel.transform, font, "查看信息", 24);
            }
            customerNeedText = FindComponent<Text>(servicePanel.transform, "CustomerNeed");
            serviceProgressText = FindComponent<Text>(servicePanel.transform, "ServiceProgress");
            infoPanel = FindComponent<RectTransform>(transform, "InfoPanel")?.gameObject;
            if (infoPanel == null)
            {
                infoPanel = CreatePanel("InfoPanel", transform, color);
                Stretch(infoPanel.GetComponent<RectTransform>(), 360f, 100f, 360f, 100f);
                infoCloseButton = CreateButton("CloseButton", infoPanel.transform, font, "返回", 24);
                SetTopRight(infoCloseButton.GetComponent<RectTransform>(), 24f, 20f, 180f, 72f);
                var viewport = CreatePanel("InfoScroll", infoPanel.transform, Color.clear);
                Stretch(viewport.GetComponent<RectTransform>(), 24f, 24f, 24f, 110f);
                viewport.AddComponent<RectMask2D>();
                contextPanel.transform.SetParent(viewport.transform, false);
                sceneDescriptionText.transform.SetParent(contextPanel.transform, false);
                sceneDescriptionText.transform.SetAsFirstSibling();
                var rect = contextPanel.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 1f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                var layout = contextPanel.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(16, 16, 16, 16);
                layout.spacing = 16f;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandHeight = false;
                foreach (var text in contextPanel.GetComponentsInChildren<Text>(true))
                {
                    text.verticalOverflow = VerticalWrapMode.Overflow;
                    text.gameObject.AddComponent<LayoutElement>().minHeight = 32f;
                }
                contextPanel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var scroll = viewport.AddComponent<ScrollRect>();
                scroll.viewport = viewport.GetComponent<RectTransform>();
                scroll.content = rect;
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                infoPanel.SetActive(false);
            }
            infoCloseButton = FindComponent<Button>(infoPanel.transform, "CloseButton");
            brewReviewPanel = FindComponent<RectTransform>(transform, "BrewReviewPanel")?.gameObject;
            if (brewReviewPanel == null)
            {
                brewReviewPanel = CreatePanel("BrewReviewPanel", transform, color);
                Stretch(brewReviewPanel.GetComponent<RectTransform>(), 480f, 300f, 480f, 300f);
                brewReviewSummary = CreateText("Summary", brewReviewPanel.transform, font, "", 32,
                    TextAnchor.UpperLeft, Color.white, Color.clear);
                Stretch(brewReviewSummary.rectTransform, 40f, 120f, 40f, 40f);
                reviewConfirmButton = CreateButton("ConfirmButton", brewReviewPanel.transform, font, "确认奉茶", 24);
                SetBottomRight(reviewConfirmButton.GetComponent<RectTransform>(), 32f, 24f, 260f, 72f);
                var cancel = CreateButton("CancelButton", brewReviewPanel.transform, font, "返回调整", 24);
                SetBottomLeft(cancel.GetComponent<RectTransform>(), 32f, 24f, 260f, 72f);
                brewReviewPanel.SetActive(false);
            }
            brewReviewSummary = FindComponent<Text>(brewReviewPanel.transform, "Summary");
            reviewConfirmButton = FindComponent<Button>(brewReviewPanel.transform, "ConfirmButton");
            feedbackDetailsButton = FindComponent<Button>(feedbackPanel.transform, "DetailsButton");
            if (feedbackDetailsButton == null)
                feedbackDetailsButton = CreateButton("DetailsButton", feedbackPanel.transform, font, "查看详情", 24);
            modalBlocker = FindComponent<RectTransform>(transform, "ModalBlocker")?.gameObject;
            if (modalBlocker == null)
            {
                modalBlocker = CreatePanel("ModalBlocker", transform, new Color(0f, 0f, 0f, 0.82f));
                Stretch(modalBlocker.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
                modalBlocker.SetActive(false);
            }
            var blockerImage = modalBlocker.GetComponent<Image>();
            if (blockerImage != null && blockerImage.color.a < 0.82f)
                blockerImage.color = new Color(blockerImage.color.r, blockerImage.color.g, blockerImage.color.b, 0.82f);
            FindComponent<Button>(servicePanel.transform, "InfoButton").onClick.AddListener(() =>
            {
                if (CanInteract(servicePanel.transform)) OpenTeaGuidance(TeaGuidancePage.TodayNotes);
            });
            infoCloseButton.onClick.AddListener(() =>
            {
                if (CanInteract(infoCloseButton.transform)) CloseOverlay(infoPanel);
            });
            reviewConfirmButton.onClick.AddListener(ConfirmBrewReview);
            FindComponent<Button>(brewReviewPanel.transform, "CancelButton").onClick.AddListener(() =>
            {
                if (CanInteract(brewReviewPanel.transform)) CloseOverlay(brewReviewPanel);
            });
            feedbackDetailsButton.onClick.AddListener(() =>
            {
                if (!CanInteract(feedbackDetailsButton.transform) || lastPhase != Day1Phase.Feedback) return;
                feedbackDetailsExpanded = !feedbackDetailsExpanded;
                ApplyFeedbackDetails();
                ApplyServiceLayout();
            });
            AddFeedbackScroll();
            SetButtonLabel(BrewConfirmButton, "冲泡并奉茶");
            ApplyServiceLayout();
        }

        private void RenderService(Day1Snapshot snapshot, Day1Content content)
        {
            servicePanel.SetActive(snapshot.Phase != Day1Phase.Backroom && snapshot.Phase != Day1Phase.SliceComplete);
            customerNeedText.text = OrEmpty(content.teaProfile?.hint);
            serviceProgressText.text = "观察：" + (snapshot.Observed ? "已完成" : "未完成") +
                "  ·  交谈：" + (snapshot.ConversationResolved ? "已完成" : "未完成");
        }

        private void OpenBrewReview()
        {
            if (lastPhase != Day1Phase.Brewing || !CanInteract(teaPanel.transform)) return;
            reviewSelection = new TeaSelection(selectedBase, selectedAddon, selectedTemperature, selectedSteep);
            brewReviewSummary.text = string.Format("{0} · {1}\n水温 {2}°C\n浸泡 {3} 秒",
                BaseName(reviewSelection.BaseId), AddonName(reviewSelection.AddonId),
                reviewSelection.Temperature, reviewSelection.SteepSeconds);
            OpenOverlay(brewReviewPanel);
        }

        private void ConfirmBrewReview()
        {
            if (lastPhase != Day1Phase.Brewing || activeModal != brewReviewPanel ||
                !brewReviewPanel.activeInHierarchy || !CanInteract(brewReviewPanel.transform)) return;
            var command = Day1Command.Brew(reviewSelection);
            // The confirmation is accepted before closing starts. Commit this one captured
            // command directly; Raise must keep rejecting all new input throughout the fade.
            CloseOverlay(brewReviewPanel);
            CommandRequested?.Invoke(command);
        }

        private void ApplyFeedbackDetails()
        {
            foreach (var text in new[] { feedbackGradeText, feedbackTeaText, feedbackDetailText })
                if (text != null) text.gameObject.SetActive(feedbackDetailsExpanded);
            if (feedbackMemoryText != null) feedbackMemoryText.gameObject.SetActive(false);
            if (feedbackDetailsButton != null)
                SetButtonLabel(feedbackDetailsButton, feedbackDetailsExpanded ? "收起详情" : "查看详情");
        }

        private GameObject VisibleModal => activeModal != null && PageVisible(activeModal)
            ? activeModal : MenuVisible ? menuPanel : null;

        private bool CanInteract(Transform source)
        {
            if (ScreenTransitionBlocked) return false;
            var modal = VisibleModal;
            if (CinematicInputBlocked && modal == null) return false;
            return modal == null || source != null && (source == modal.transform || source.IsChildOf(modal.transform));
        }

        private void RunControl(Selectable control, Action action)
        {
            if (control != null && control.gameObject.activeInHierarchy && CanInteract(control.transform)) action();
        }

        private void RecordChoicesShown(bool visible)
        {
            if (visible && !lastChoicesVisible) choicesShownAtUnscaledTime = Time.unscaledTime;
            lastChoicesVisible = visible;
        }

        internal void RestoreFocusAfterCinematic()
        {
            if (VisibleModal != null || ScreenTransitionBlocked || CinematicInputBlocked) return;
            focusAnchorPhase = null;
            ApplyStoryFocus();
        }

        public bool HandleEscapeKey()
        {
            if (ScreenTransitionBlocked || CinematicInputBlocked) return false;
            var selected = EventSystem.current?.currentSelectedGameObject;
            var activeInput = selected != null ? selected.GetComponentInParent<InputField>() : null;
            if (activeInput != null)
            {
                if (activeInput == journalInput)
                {
                    RestoreJournalTextAfterEscape();
                    activeInput.DeactivateInputField();
                    var returnBtn = formalJournalPage != null
                        ? formalJournalPage.Find("back")?.rect?.GetComponentInChildren<Button>(true)
                        : (backroomPanel != null ? backroomPanel.transform.Find("ReturnToBackroom")?.GetComponent<Button>() : null);
                    var nextTarget = FirstFocusable(saveJournalButton, returnBtn, endNightButton);
                    EventSystem.current?.SetSelectedGameObject(nextTarget != null ? nextTarget.gameObject : null);
                    return true;
                }
                if (activeInput == forumReplyInput)
                {
                    RestoreForumReplyAfterEscape();
                    activeInput.DeactivateInputField();
                    forumEditing = false;
                    LayoutForumComposer();
                    var compose = forumReplyBar != null ? forumReplyBar.transform.Find("ForumCompose")?.GetComponent<Button>() : null;
                    var backBtn = backroomNodes.TryGetValue("phoneBack", out var backNode) ? backNode.GetComponent<Button>() : null;
                    var nextTarget = FirstFocusable(compose, backBtn);
                    EventSystem.current?.SetSelectedGameObject(nextTarget != null ? nextTarget.gameObject : null);
                    return true;
                }
                activeInput.DeactivateInputField();
                EventSystem.current?.SetSelectedGameObject(null);
                ApplyStoryFocus();
                return true;
            }
            if (formalStaffRollPage != null && activeModal == formalStaffRollPage.gameObject && StaffRollVisible) { CloseFormalStaffRoll(); return true; }
            if (formalGalleryPage != null && activeModal == formalGalleryPage.gameObject && GalleryVisible) { CloseFormalGallery(); return true; }
            if (CloseV2WorkshopsIfOpen()) return true;
            if (activeModal == infoPanel && PageVisible(infoPanel)) { CloseEvidenceInfo(); return true; }
            if (activeModal == brewReviewPanel && PageVisible(brewReviewPanel)) { CloseOverlay(brewReviewPanel); return true; }
            if (activeModal == settingsPanel && PageVisible(settingsPanel)) { CloseSettings(); return true; }
            if (activeModal == cabinetPanel && PageVisible(cabinetPanel)) { CloseCabinet(); CabinetCloseRequested?.Invoke(); return true; }
            if (activeModal == storyPanel && PageVisible(storyPanel)) { CloseStoryRecap(); StoryCloseRequested?.Invoke(); return true; }
            if (MenuVisible)
            {
                if (menuContinueButton != null && menuContinueButton.interactable)
                {
                    ContinueRequested?.Invoke();
                    return true;
                }
                return false;
            }
            if (lastPhase == Day1Phase.Feedback && feedbackDetailsExpanded)
            {
                feedbackDetailsExpanded = false;
                ApplyFeedbackDetails();
                if (FormalServiceActive) ApplyFormalServicePresentation();
                else ApplyServiceLayout();
                var detailsBtn = FormalServiceActive && formalServicePage != null ? formalServicePage.feedbackDetailsButton : feedbackDetailsButton;
                var target = FirstFocusable(detailsBtn, FeedbackContinueButton);
                if (target != null) EventSystem.current?.SetSelectedGameObject(target.gameObject);
                return true;
            }
            if (IsBackroomHubPhase)
            {
                if (nightTeahouseOpen)
                {
                    nightTeahouseOpen = false;
                    RefreshBackroomHub();
                    RefreshModalInteraction();
                    ApplyStoryFocus();
                    return true;
                }
                if (journalEditorOpen)
                {
                    NotifyJournalDraftLeaving();
                    journalEditorOpen = false;
                    RefreshBackroomHub();
                    RefreshModalInteraction();
                    ApplyStoryFocus();
                    return true;
                }
                if (phoneOpen)
                {
                    if (forumEditing)
                    {
                        forumEditing = false;
                        LayoutForumComposer();
                        FocusPhoneSurface();
                        return true;
                    }
                    if (phoneItem >= 0)
                    {
                        phoneItem = -1;
                        RefreshPhoneFeed();
                        return true;
                    }
                    if (phoneApp != "home")
                    {
                        OpenPhoneApp("home");
                        return true;
                    }
                    phoneOpen = false;
                    RefreshPhone();
                    UiAudioRequested?.Invoke("sfx.phone");
                    return true;
                }
            }
            MenuOpenRequested?.Invoke();
            return true;
        }

        public void SetResetArmed(bool armed)
        {
            resetArmed = armed;
            resetArmDeadline = armed ? Time.unscaledTime + 5f : 0f;
            if (topResetButton == null) return;
            SetButtonLabel(topResetButton, armed ? TopResetConfirmLabel : TopResetLabel);
            var border = topResetButton.transform.Find("FormalToolbarBorder")?.GetComponent<NeonTeahouse.UI.Production.FormalPixelBorder>();
            if (border != null) border.isDanger = armed;
            var theme = formalServicePage != null ? formalServicePage.theme : formalNarrativePage != null ? formalNarrativePage.theme : null;
            if (formalToolbarActive && theme != null)
            {
                var tint = topResetButton.colors;
                tint.normalColor = armed ? new Color32(72, 24, 28, 255) : new Color32(14, 18, 28, 255);
                tint.highlightedColor = tint.pressedColor = tint.selectedColor = armed ? new Color32(118, 36, 40, 255) : theme.button;
                tint.disabledColor = armed ? new Color32(48, 22, 24, 255) : new Color32(14, 18, 28, 255);
                topResetButton.colors = tint;
                if (border != null) border.color = armed ? theme.neonCrimson : new Color(theme.border.r, theme.border.g, theme.border.b, 0.55f);
            }
        }

        private void OpenOverlay(GameObject panel)
        {
            if (panel == null) return;
            SetResetArmed(false);
            var previous = VisibleModal;
            if (previous == null) focusBeforeModal = EventSystem.current?.currentSelectedGameObject;
            else if (previous == menuPanel && panel != menuPanel) focusBeforeMenuOverlay = EventSystem.current?.currentSelectedGameObject;
            var commitSettings = SettingsVisible && panel != settingsPanel;
            foreach (var overlay in new[] { infoPanel, brewReviewPanel, settingsPanel, cabinetPanel, storyPanel, unsavedJournalPanel })
                if (overlay != null && overlay != panel) SetPageVisible(overlay, false);
            activeModal = panel;
            SetPageVisible(panel, true);
            RefreshModalInteraction();
            ApplyStoryFocus();
            if (commitSettings)
            {
                SetClearSaveArmed(false);
                CommitSettingsChange();
            }
        }

        private void CloseOverlay(GameObject panel)
        {
            if (panel == null || !PageVisible(panel)) return;
            SetPageVisible(panel, false, .18f, panel == menuPanel ? (Action)(() => SetMenuChildrenActive(false)) : null);
            if (activeModal == panel) activeModal = null;
            RefreshModalInteraction();
            if (VisibleModal == null)
            {
                var preferredAfterClose = focusBeforeModal;
                if (ScreenTransitionBlocked) DeferFocusDuringTransition(preferredAfterClose);
                var held = focusBeforeModal == null ? null : focusBeforeModal.GetComponent<Selectable>();
                if (held != null && held.gameObject.activeInHierarchy && held.IsInteractable() && !ScreenTransitionBlocked)
                {
                    EventSystem.current?.SetSelectedGameObject(held.gameObject);
                    focusAnchorPhase = lastPhase;
                }
                else
                {
                    focusAnchorPhase = null;
                    ApplyStoryFocus();
                }
                focusBeforeModal = null;
            }
            else if (VisibleModal == menuPanel && focusBeforeMenuOverlay != null)
            {
                var preferredMenu = focusBeforeMenuOverlay;
                focusBeforeMenuOverlay = null;
                if (ScreenTransitionBlocked) DeferFocusDuringTransition(preferredMenu);
                var heldMenu = preferredMenu.GetComponent<Selectable>();
                if (heldMenu != null && heldMenu.gameObject.activeInHierarchy && heldMenu.IsInteractable() && !ScreenTransitionBlocked)
                    EventSystem.current?.SetSelectedGameObject(heldMenu.gameObject);
                else ApplyStoryFocus();
            }
            else ApplyStoryFocus();
            if (panel == settingsPanel)
            {
                SetClearSaveArmed(false);
                CommitSettingsChange();
            }
        }

        private void RefreshModalInteraction()
        {
            foreach (var entry in savedNavigation)
                if (entry.Key != null) entry.Key.navigation = entry.Value;
            savedNavigation.Clear();
            foreach (var entry in savedInteraction)
            {
                if (entry.Key == null) continue;
                entry.Key.interactable = entry.Value.x > 0f;
                entry.Key.blocksRaycasts = entry.Value.y > 0f;
            }
            savedInteraction.Clear();
            var modal = VisibleModal;
            if (modal != null) readingSession.Stop();
            if (revealDialogue) dialogueReveal.SetPaused(DialoguePaused);
            if (modalBlocker == null) return;
            modalBlocker.SetActive(modal != null);
            var blockerImage = modalBlocker.GetComponent<Image>();
            if (blockerImage != null)
            {
                var targetAlpha = modal == infoPanel && FormalServiceActive ? 0.28f : 0.82f;
                blockerImage.color = new Color(blockerImage.color.r, blockerImage.color.g, blockerImage.color.b, targetAlpha);
            }
            if (noticePanel != null) noticePanel.transform.SetAsLastSibling();
            if (modal == null) { RefreshTransitionInteraction(); return; }
            modalBlocker.transform.SetAsLastSibling();
            modal.transform.SetAsLastSibling();
            if (noticePanel != null) noticePanel.transform.SetAsLastSibling();
            for (var index = 0; index < transform.childCount; index++)
            {
                var child = transform.GetChild(index).gameObject;
                if (child == modal || child == modalBlocker || child == noticePanel || child == transitionInputShield) continue;
                var group = child.GetComponent<CanvasGroup>();
                if (group == null) group = child.AddComponent<CanvasGroup>();
                savedInteraction[group] = new Vector2(group.interactable ? 1f : 0f, group.blocksRaycasts ? 1f : 0f);
                group.interactable = false;
                group.blocksRaycasts = false;
            }
            var modalSelectables = new List<Selectable>();
            foreach (var selectable in GetComponentsInChildren<Selectable>(true))
            {
                savedNavigation[selectable] = selectable.navigation;
                var navigation = selectable.navigation;
                navigation.mode = Navigation.Mode.None;
                selectable.navigation = navigation;
                if (selectable.transform.IsChildOf(modal.transform) && selectable.gameObject.activeInHierarchy &&
                    selectable.IsInteractable()) modalSelectables.Add(selectable);
            }
            for (var index = 0; index < modalSelectables.Count; index++)
            {
                var control = modalSelectables[index];
                var navigation = control.navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = FindModalNeighbor(modalSelectables, index, Vector2.up);
                navigation.selectOnDown = FindModalNeighbor(modalSelectables, index, Vector2.down);
                navigation.selectOnLeft = control is Slider ? null : FindModalNeighbor(modalSelectables, index, Vector2.left);
                navigation.selectOnRight = control is Slider ? null : FindModalNeighbor(modalSelectables, index, Vector2.right);
                control.navigation = navigation;
            }
            RefreshTransitionInteraction();
        }

        private Selectable FindModalNeighbor(List<Selectable> candidates, int originIndex, Vector2 direction)
        {
            var originCenter = ModalControlCenter(candidates[originIndex]);
            var horizontal = Mathf.Abs(direction.x) > 0.5f;
            Selectable best = null;
            var bestScore = float.PositiveInfinity;
            for (var i = 0; i < candidates.Count; i++)
            {
                if (i == originIndex) continue;
                var delta = ModalControlCenter(candidates[i]) - originCenter;
                var primary = delta.x * direction.x + delta.y * direction.y;
                if (primary <= 2f) continue;
                var ortho = horizontal ? Mathf.Abs(delta.y) : Mathf.Abs(delta.x);
                var score = primary + (horizontal ? 4f : 3f) * ortho;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidates[i];
                }
            }
            return best;
        }

        private Vector2 ModalControlCenter(Selectable control)
        {
            var rect = (RectTransform)control.transform;
            var worldCenter = rect.TransformPoint(rect.rect.center);
            return transform.InverseTransformPoint(worldCenter);
        }

        private bool LegacyServiceOwnedByFormal => formalServiceBound || formalNarrativeBound;

        private void ApplyServiceLayout()
        {
            if (FormalServiceActive || FormalNarrativeActive) return;
            if (characterViewport == null) return;
            if (!LegacyServiceOwnedByFormal)
            {
            characterViewport.anchorMin = new Vector2(0.02f, 0.32f);
            characterViewport.anchorMax = new Vector2(0.675f, 0.85f);
            characterViewport.offsetMin = characterViewport.offsetMax = Vector2.zero;
            SetTopLeft(sceneHeaderPanel.GetComponent<RectTransform>(), 24f, 68f, 1272f, 90f);
            SetTopLeft(sceneTitleText.rectTransform, 12f, 0f, 1248f, 40f);
            SetTopLeft(sceneSubtitleText.rectTransform, 12f, 42f, 1248f, 28f);
            SetTopLeft(sceneMetaText.rectTransform, 12f, 72f, 1248f, 28f);
            SetTopRight(servicePanel.GetComponent<RectTransform>(), 24f, 170f, 576f, 160f);
            SetTopLeft(customerNeedText.rectTransform, 16f, 12f, 544f, 76f);
            SetTopLeft(serviceProgressText.rectTransform, 16f, 90f, 544f, 32f);
            SetBottomRight(FindComponent<RectTransform>(servicePanel.transform, "InfoButton"), 16f, 0f, 180f, 68f);
            SetTopLeft(serviceProgressText.rectTransform, 16f, 92f, 340f, 60f);
            SetBottomLeft(dialoguePanel.GetComponent<RectTransform>(), 24f,
                choicesPanel.activeSelf ? 272f : 24f, 1272f, choicesPanel.activeSelf ? 112f : 296f);
            dialogueText.fontSize = 28;
            Stretch(dialogueText.rectTransform, 24f, choicesPanel.activeSelf ? 8f : 88f, 24f, 44f);
            SetTopRight(dialogueProgressText.rectTransform, 24f, 8f, 220f, 30f);
            SetBottomRight(advanceButton.GetComponent<RectTransform>(), 24f, 16f, 240f, 72f);
            SetBottomLeft(choicesPanel.GetComponent<RectTransform>(), 24f, 24f, 1272f, 240f);
            var choiceLayout = choicesPanel.GetComponent<VerticalLayoutGroup>();
            if (choiceLayout != null)
            {
                choiceLayout.padding = new RectOffset(12, 12, 8, 8);
                choiceLayout.spacing = 8f;
            }
            foreach (var button in choiceButtons)
            {
                var element = button.GetComponent<LayoutElement>();
                if (element != null) element.preferredHeight = 68f;
            }
            SetTopRight(actionPanel.GetComponent<RectTransform>(), 24f, 350f, 576f, 284f);
            var actionLayout = actionPanel.GetComponent<HorizontalLayoutGroup>();
            if (actionLayout != null) actionLayout.enabled = false;
            for (var index = 0; index < 3; index++)
                SetTopLeft(new[] { observeButton, conversationButton, brewButton }[index].GetComponent<RectTransform>(),
                    16f, 16f + index * 88f, 544f, 76f);
            SetTopRight(teaPanel.GetComponent<RectTransform>(), 24f, 350f, 576f, 706f);
            SetTopLeft(FindComponent<RectTransform>(teaPanel.transform, "TeaTitle"), 16f, 12f, 544f, 44f);
            SetTopLeft(teaPreviewNameText.rectTransform, 16f, 60f, 544f, 36f);
            SetTopLeft(teaPreviewText.rectTransform, 16f, 100f, 544f, 100f);
            LayoutTeaRow("BaseRow", baseButtons, 208f, 4);
            LayoutTeaRow("AddonRow", addonButtons, 280f, 4);
            LayoutTeaRow("TemperatureRow", temperatureButtons, 352f, 3);
            LayoutStepper("TemperatureStepper", 424f);
            LayoutTeaRow("SteepRow", steepButtons, 496f, 3);
            LayoutStepper("SteepStepper", 568f);
            SetBottomRight(BrewConfirmButton.GetComponent<RectTransform>(), 16f, 0f, 320f, 68f);
            SetTopRight(feedbackPanel.GetComponent<RectTransform>(), 24f, 350f, 576f, 706f);
            SetTopLeft(feedbackTitleText.rectTransform, 16f, 16f, 544f, 64f);
            var feedbackScroll = feedbackPanel.transform.Find("FeedbackScroll");
            if (feedbackScroll != null)
                SetTopLeft((RectTransform)feedbackScroll, 16f, 88f, 544f, feedbackDetailsExpanded ? 260f : 438f);
            SetTopLeft(feedbackDetailsButton.GetComponent<RectTransform>(), 16f, feedbackDetailsExpanded ? 360f : 538f, 220f, 68f);
            var detailTexts = new[] { feedbackGradeText, feedbackTeaText, feedbackDetailText };
            for (var index = 0; index < detailTexts.Length; index++)
            {
                detailTexts[index].fontSize = 24;
                SetTopLeft(detailTexts[index].rectTransform, 16f, 436f + index * 44f, 544f, 40f);
            }
            SetBottomRight(FeedbackContinueButton.GetComponent<RectTransform>(), 16f, 16f, 380f, 72f);
            }
            if (!HasFormalJournal)
            {
                SetTopRight(backroomPanel.GetComponent<RectTransform>(), 24f, 170f, 576f, 886f);
                SetTopLeft(FindComponent<RectTransform>(backroomPanel.transform, "JournalTitle"), 16f, 12f, 544f, 44f);
                SetTopLeft(backroomPromptText.rectTransform, 16f, 64f, 544f,
                    journalInput.gameObject.activeSelf ? 108f : 340f);
                SetTopLeft(journalInput.GetComponent<RectTransform>(), 16f, 180f, 544f, 200f);
                SetTopLeft(journalArtImage.rectTransform, 16f, 400f, 224f, 140f);
                SetTopLeft(backroomCabinetButton.GetComponent<RectTransform>(), 260f, 400f, 300f, 72f);
                SetTopLeft(backroomCabinetHintText.rectTransform, 260f, 480f, 300f, 56f);
                SetTopLeft(cabinetHotspotStatusText.rectTransform, 260f, 540f, 300f, 56f);
                if (gateButton != null)
                {
                    SetTopLeft(gateTitleText.rectTransform, 16f, 608f, 544f, 40f);
                    SetTopLeft(gateDescriptionText.rectTransform, 16f, 656f, 544f, 80f);
                    SetTopLeft(gateButton.GetComponent<RectTransform>(), 16f, 744f, 544f, 68f);
                }
                SetBottomRight(saveJournalButton.GetComponent<RectTransform>(), 16f, 8f, 280f, 64f);
            }
            if (!LegacyServiceOwnedByFormal)
            {
            if (evidenceArtImage != null)
            {
                evidenceArtImage.transform.SetParent(contextPanel.transform, false);
                var element = evidenceArtImage.GetComponent<LayoutElement>();
                if (element == null) element = evidenceArtImage.gameObject.AddComponent<LayoutElement>();
                element.preferredHeight = EvidenceArtBoxSize;
            }
            }
            if (!HasFormalSettings)
            {
                Stretch(settingsPanel.GetComponent<RectTransform>(), 600f, 260f, 600f, 260f);
                SetTopRight(autoSaveToggle.GetComponent<RectTransform>(), 24f, 70f, 68f, 68f);
                SetTopRight(tipsToggle.GetComponent<RectTransform>(), 24f, 150f, 68f, 68f);
                SetTopLeft(volumeSlider.GetComponent<RectTransform>(), 130f, 228f, 340f, 68f);
                volumeSlider.handleRect.sizeDelta = new Vector2(68f, 68f);
            }
            if (!LegacyServiceOwnedByFormal)
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (IsFormalServiceTransform(button.transform) || IsFormalNarrativeTransform(button.transform) || IsFormalUtilityTransform(button.transform) || IsFormalFinalUiTransform(button.transform) || IsFormalTeaGuidanceTransform(button.transform) || IsFormalBackroomTransform(button.transform) || IsFormalArchiveTransform(button.transform) || IsFormalCinematicTransform(button.transform) || IsFormalExtrasTransform(button.transform) || button.GetComponentInParent<DialogueReadingControlsBar>() != null) continue;
                if (button == topMenuButton || button == topSaveButton ||
                    button == topResetButton || button == settingsButton) continue;
                var rect = button.GetComponent<RectTransform>();
                if (rect.anchorMin.y == rect.anchorMax.y && rect.sizeDelta.y < 68f)
                    rect.sizeDelta = new Vector2(rect.sizeDelta.x, 68f);
                var element = button.GetComponent<LayoutElement>();
                if (element != null) element.minHeight = 68f;
            }
        }

        private void LayoutTeaRow(string name, List<Button> buttons, float top, int columns)
        {
            var row = teaPanel.transform.Find(name);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            if (layout != null) layout.enabled = false;
            SetTopLeft((RectTransform)row, 16f, top, 544f, 68f);
            var width = (544f - (columns - 1) * 8f) / columns;
            for (var index = 0; index < buttons.Count; index++)
            {
                SetTopLeft(buttons[index].GetComponent<RectTransform>(), index % columns * (width + 8f),
                    index / columns * 72f, width, 68f);
                var icon = buttons[index].transform.Find("ArtIcon");
                if (icon != null) icon.gameObject.SetActive(false);
                var label = buttons[index].transform.Find("Label").GetComponent<RectTransform>();
                label.offsetMin = new Vector2(4f, label.offsetMin.y);
                label.offsetMax = new Vector2(-4f, label.offsetMax.y);
            }
        }

        private void LayoutStepper(string name, float top)
        {
            var row = teaPanel.transform.Find(name);
            if (row == null) return;
            SetTopLeft((RectTransform)row, 16f, top, 544f, 68f);
            var buttons = row.GetComponentsInChildren<Button>(true);
            for (var index = 0; index < buttons.Length; index++)
                SetTopLeft(buttons[index].GetComponent<RectTransform>(), index == 0 ? 0f : 448f, 0f, 96f, 68f);
            var value = name == "TemperatureStepper" ? temperatureValueText : steepValueText;
            SetTopLeft(value.rectTransform, 104f, 0f, 336f, 68f);
        }

        private void AddFeedbackScroll()
        {
            if (feedbackPanel.transform.Find("FeedbackScroll") != null) return;
            var viewport = CreatePanel("FeedbackScroll", feedbackPanel.transform, Color.clear);
            viewport.AddComponent<RectMask2D>();
            feedbackBodyText.transform.SetParent(viewport.transform, false);
            feedbackBodyText.rectTransform.anchorMin = new Vector2(0f, 1f);
            feedbackBodyText.rectTransform.anchorMax = Vector2.one;
            feedbackBodyText.rectTransform.pivot = new Vector2(0.5f, 1f);
            feedbackBodyText.rectTransform.offsetMin = feedbackBodyText.rectTransform.offsetMax = Vector2.zero;
            feedbackBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            feedbackBodyText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.AddComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = feedbackBodyText.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        private void Awake()
        {
            if (advanceButton != null)
            {
                Wire();
            }
        }

        private void Wire()
        {
            PrepareFormalServiceBindingsBeforeWire();
            if (wired)
            {
                return;
            }

            wired = true;
            RebuildRuntimeButtonLists();
            EnsureServiceControls();
            advanceButton.onClick.AddListener(OnAdvanceClicked);
            observeButton.onClick.AddListener(() => Raise(Day1Command.Observe()));
            conversationButton.onClick.AddListener(
                () => Raise(Day1Command.OpenConversation()));
            brewButton.onClick.AddListener(() => Raise(Day1Command.OpenBrewing()));

            for (var index = 0; index < choiceButtons.Count; index++)
            {
                var captured = index;
                choiceButtons[index].onClick.AddListener(
                    () => OnChoiceClicked(captured));
            }

            var brewConfirm = teaPanel.transform.Find("BrewConfirm")
                .GetComponent<Button>();
            brewConfirm.onClick.AddListener(OpenBrewReview);

            var continueButton = feedbackPanel.transform.Find("ContinueButton")
                .GetComponent<Button>();
            continueButton.onClick.AddListener(
                () => Raise(Day1Command.ContinueFeedback()));
            saveJournalButton.onClick.AddListener(OnSaveJournalClicked);
            WireSettingsControls();
            WireMenuControls();
            WireCabinetControls();
            WireStoryControls();
            WireGateControls();
            WireBrewingButtons();
            ApplyProductionCopy();
            EnsureGuiMotion();
        }

        /// <summary>
        /// Row 3.2's 经营 door, and the reason it is re-found rather than trusted: the three nodes
        /// are created by <see cref="Build"/>, so a scene baked from that build has the hierarchy but
        /// no reference to it - the fields are not serialized, and a click handler added while the
        /// builder ran is a runtime listener the scene file does not store. Without this step the
        /// baked day renders no gate row and its button answers nothing, which is the difference
        /// between a mechanism that exists and one a player can reach.
        ///
        /// Guarded as a set like the shelf and the recap: a scene baked before this row exists has
        /// none of these nodes, and the day has to keep playing until the builder runs again.
        /// </summary>
        private void WireGateControls()
        {
            if (backroomPanel == null)
            {
                return;
            }

            if (gateButton == null)
            {
                gateTitleText = FindComponent<Text>(backroomPanel.transform, "GateTitle");
                gateDescriptionText = FindComponent<Text>(backroomPanel.transform, "GateDescription");
                gateButton = FindComponent<Button>(backroomPanel.transform, "GateButton");
            }

            if (gateButton == null)
            {
                return;
            }

            if (gateRowObjects == null)
            {
                gateRowObjects = new[]
                {
                    gateTitleText != null ? gateTitleText.gameObject : null,
                    gateDescriptionText != null ? gateDescriptionText.gameObject : null,
                    gateButton.gameObject
                };
            }

            // Wire() runs once per view (its own guard above), and Build() no longer subscribes, so
            // this is the single place the row's click is claimed - a second listener would fire the
            // advance twice on one click.
            gateButton.onClick.AddListener(OnGateClicked);

            // Nothing is on screen until a Render says so: the shipped first night declares no gate,
            // and a row left visible from the bake would offer a door to a night nobody wrote.
            SetGateRowVisible(lastGate != null);
        }

        private static T FindComponent<T>(Transform parent, string childName) where T : Component
        {
            var child = parent.Find(childName);
            return child == null ? null : child.GetComponent<T>();
        }

        /// <summary>
        /// The G3 controls, guarded as a set for the same reason the menu's are: a scene built
        /// before Stage 7 has none of these nodes and the view must keep working until the
        /// builder runs again.
        ///
        /// The two doors report rather than open. The shelf needs the tea catalog and the current
        /// snapshot to produce its cards, and neither lives with the view, so only the bootstrap
        /// can fill it. The panel's own 返回 is the exception and closes locally before reporting,
        /// the way the settings page's does (row G4): leaving must never depend on a round trip
        /// that could fail.
        /// </summary>
        private void WireCabinetControls()
        {
            if (menuCabinetButton == null)
            {
                return;
            }

            menuCabinetButton.onClick.AddListener(
                () => RunControl(menuCabinetButton, () => CabinetOpenRequested?.Invoke(Day1CabinetEntry.Menu)));
            backroomCabinetButton.onClick.AddListener(
                () => RunControl(backroomCabinetButton, () => CabinetOpenRequested?.Invoke(Day1CabinetEntry.Backroom)));
            cabinetBackButton.onClick.AddListener(() => RunControl(cabinetBackButton, () =>
            {
                CloseCabinet();
                CabinetCloseRequested?.Invoke();
            }));
        }

        /// <summary>
        /// The G2 controls, guarded as a set for the stage's own stated reason: a scene baked before
        /// this batch has no recap card or page in it, and the day has to keep playing until the
        /// builder runs again.
        ///
        /// The door reports rather than opens, because the rows are a function of the content file
        /// plus the live snapshot and neither lives with the view. The page's 返回 is the exception
        /// and closes locally before reporting, exactly as the shelf's does above: leaving must never
        /// depend on a round trip that could fail.
        /// </summary>
        private void WireStoryControls()
        {
            if (menuStoryButton == null)
            {
                return;
            }

            menuStoryButton.onClick.AddListener(
                () => RunControl(menuStoryButton, () => StoryOpenRequested?.Invoke()));
            storyBackButton.onClick.AddListener(() => RunControl(storyBackButton, () =>
            {
                CloseStoryRecap();
                StoryCloseRequested?.Invoke();
            }));
        }

        /// <summary>
        /// The D8 controls. Null-guarded as a set: a scene built before this stage
        /// carries none of these nodes, and the view must keep working until the
        /// builder runs again.
        /// </summary>
        private void WireSettingsControls()
        {
            if (settingsButton == null)
            {
                return;
            }

            settingsButton.onClick.AddListener(() => RunControl(settingsButton, OpenSettings));
            settingsCloseButton.onClick.AddListener(() => RunControl(settingsCloseButton, CloseSettings));

            // A switch is a click, not a drag, so it commits where it stands: the web
            // calls saveGame({ force: true }) right in the toggle handler
            // (main_extended.js:1249-1250).
            autoSaveToggle.onValueChanged.AddListener(_ =>
            {
                if (CanInteract(autoSaveToggle.transform)) CommitSettingsChange();
            });
            tipsToggle.onValueChanged.AddListener(
                visible =>
                {
                    if (!CanInteract(tipsToggle.transform)) return;
                    ApplyTipsVisibility(visible);
                    CommitSettingsChange();
                });

            // The slider is the exception: its label follows the handle live and the
            // write waits for CloseSettings, or every tick of a drag would hit the disk.
            volumeSlider.onValueChanged.AddListener(_ => RefreshVolumeValueText());

            // Guarded on its own, unlike the rest of this method: a scene saved before
            // row D7 has the settings panel but no danger row, and the view must keep
            // working until the builder runs again.
            if (clearSaveButton != null)
            {
                clearSaveButton.onClick.AddListener(
                    () => RunControl(clearSaveButton, () => ClearSaveRequested?.Invoke()));
            }
            EnsureDisplayPreferenceControls();
            if (displayModeButton != null)
                displayModeButton.onClick.AddListener(() => RunControl(displayModeButton, () =>
                {
                    if (HasFormalSettings) DisplayWindowModeSelected?.Invoke(NeonTeahouse.UI.Production.DisplayWindowMode.ExclusiveFullScreen);
                    else DisplayModeToggleRequested?.Invoke();
                }));
            if (displayModeBorderlessButton != null)
                displayModeBorderlessButton.onClick.AddListener(() => RunControl(displayModeBorderlessButton, () => DisplayWindowModeSelected?.Invoke(NeonTeahouse.UI.Production.DisplayWindowMode.FullScreenWindow)));
            if (displayModeWindowedButton != null)
                displayModeWindowedButton.onClick.AddListener(() => RunControl(displayModeWindowedButton, () => DisplayWindowModeSelected?.Invoke(NeonTeahouse.UI.Production.DisplayWindowMode.Windowed)));
            if (scaleModeButton != null)
                scaleModeButton.onClick.AddListener(() => RunControl(scaleModeButton, () =>
                {
                    if (HasFormalSettings) ScaleModeSelected?.Invoke(true);
                    else ScaleModeToggleRequested?.Invoke();
                }));
            if (scaleModePixelButton != null)
                scaleModePixelButton.onClick.AddListener(() => RunControl(scaleModePixelButton, () => ScaleModeSelected?.Invoke(false)));
            if (textSpeedButton != null)
                textSpeedButton.onClick.AddListener(() => RunControl(textSpeedButton, () => TextSpeedCycleRequested?.Invoke()));
        }

        public void ApplyDisplayPreferences(NeonTeahouse.UI.Production.DisplayPreferences preferences)
        {
            lastDisplayPreferences = preferences != null ? preferences.Clone() : null;
            EnsureDisplayPreferenceControls();
            var windowMode = preferences != null ? preferences.WindowMode : NeonTeahouse.UI.Production.DisplayWindowMode.Windowed;
            var fillScreen = preferences != null && preferences.fillScreen;
            if (HasFormalSettings)
            {
                if (displayModeButton != null)
                {
                    SetButtonLabel(displayModeButton, "全屏");
                    SetOptionButtonSelected(displayModeButton, windowMode == NeonTeahouse.UI.Production.DisplayWindowMode.ExclusiveFullScreen);
                }
                if (displayModeBorderlessButton != null)
                {
                    SetButtonLabel(displayModeBorderlessButton, "全屏窗口");
                    SetOptionButtonSelected(displayModeBorderlessButton, windowMode == NeonTeahouse.UI.Production.DisplayWindowMode.FullScreenWindow);
                }
                if (displayModeWindowedButton != null)
                {
                    SetButtonLabel(displayModeWindowedButton, "窗口");
                    SetOptionButtonSelected(displayModeWindowedButton, windowMode == NeonTeahouse.UI.Production.DisplayWindowMode.Windowed);
                }
                if (scaleModeButton != null)
                {
                    SetButtonLabel(scaleModeButton, "铺满画面");
                    SetOptionButtonSelected(scaleModeButton, fillScreen);
                }
                if (scaleModePixelButton != null)
                {
                    SetButtonLabel(scaleModePixelButton, "原比例像素");
                    SetOptionButtonSelected(scaleModePixelButton, !fillScreen);
                }
            }
            else
            {
                if (displayModeButton != null)
                {
                    var modeLabel = windowMode == NeonTeahouse.UI.Production.DisplayWindowMode.ExclusiveFullScreen ? "全屏"
                        : windowMode == NeonTeahouse.UI.Production.DisplayWindowMode.FullScreenWindow ? "全屏窗口" : "窗口";
                    SetButtonLabel(displayModeButton, modeLabel);
                }
                if (scaleModeButton != null)
                    SetButtonLabel(scaleModeButton, fillScreen ? "铺满画面" : "原比例像素");
            }
            if (textSpeedButton != null)
            {
                var preset = preferences?.Preset ?? NeonTeahouse.UI.Production.TextSpeedPreset.Normal;
                var label = preset == NeonTeahouse.UI.Production.TextSpeedPreset.Slow ? "慢"
                    : preset == NeonTeahouse.UI.Production.TextSpeedPreset.Fast ? "快"
                    : preset == NeonTeahouse.UI.Production.TextSpeedPreset.Instant ? "立即" : "中";
                SetButtonLabel(textSpeedButton, label);
            }
        }

        private void SetOptionButtonSelected(Button button, bool selected)
        {
            if (button == null) return;
            var border = button.GetComponentInChildren<NeonTeahouse.UI.Production.FormalPixelBorder>(true);
            if (border != null)
            {
                border.marked = selected;
                border.SetVerticesDirty();
            }
            var theme = formalSettingsPage != null ? formalSettingsPage.theme : null;
            if (theme != null)
            {
                var colors = button.colors;
                colors.normalColor = selected ? theme.button : theme.ButtonIdleColor;
                button.colors = colors;
                var txt = button.GetComponentInChildren<Text>(true);
                if (txt != null) txt.color = selected ? theme.gold : theme.body;
            }
        }

        private void EnsureDisplayPreferenceControls()
        {
            if (settingsPanel == null) return;
            var font = LoadFont();
            EnsureDisplayRow("DisplayModeLabel", "DisplayModeButton", "显示模式", "全屏", 32f, 200f, ref displayModeLabel, ref displayModeButton, font);
            EnsureDisplayButton("DisplayModeBorderlessButton", "全屏窗口", 202f, 200f, ref displayModeBorderlessButton, font);
            EnsureDisplayButton("DisplayModeWindowedButton", "窗口", 386f, 200f, ref displayModeWindowedButton, font);
            EnsureDisplayRow("ScaleModeLabel", "ScaleModeButton", "画面缩放", "铺满画面", 32f, 204f, ref scaleModeLabel, ref scaleModeButton, font);
            EnsureDisplayButton("ScaleModePixelButton", "原比例像素", 202f, 204f, ref scaleModePixelButton, font);
            EnsureDisplayRow("TextSpeedLabel", "TextSpeedButton", "文字速度", "中", 32f, 208f, ref textSpeedLabel, ref textSpeedButton, font);
        }

        private void EnsureDisplayButton(string buttonName, string valueLabel, float x, float y, ref Button buttonField, Font font)
        {
            if (buttonField != null) return;
            var existingButton = settingsPanel.transform.Find(buttonName);
            if (existingButton != null)
            {
                buttonField = existingButton.GetComponent<Button>();
            }
            else
            {
                buttonField = CreateButton(buttonName, settingsPanel.transform, font, valueLabel, 24);
                SetTopLeft(buttonField.GetComponent<RectTransform>(), x, y, 180f, 32f);
                buttonField.gameObject.SetActive(false);
            }
        }

        private void EnsureDisplayRow(string labelName, string buttonName, string caption, string valueLabel,
            float x, float y, ref Text labelField, ref Button buttonField, Font font)
        {
            if (labelField == null)
            {
                var existingLabel = settingsPanel.transform.Find(labelName);
                if (existingLabel != null) labelField = existingLabel.GetComponent<Text>();
                else
                {
                    labelField = CreateText(labelName, settingsPanel.transform, font, caption, 24, TextAnchor.MiddleLeft, Color.white, Color.clear);
                    SetTopLeft(labelField.rectTransform, x, y, 160f, 32f);
                    labelField.gameObject.SetActive(false);
                }
            }
            if (buttonField == null)
            {
                var existingButton = settingsPanel.transform.Find(buttonName);
                if (existingButton != null) buttonField = existingButton.GetComponent<Button>();
                else
                {
                    buttonField = CreateButton(buttonName, settingsPanel.transform, font, valueLabel, 24);
                    SetTopLeft(buttonField.GetComponent<RectTransform>(), x + 170f, y, 180f, 32f);
                    buttonField.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Rows G1/G5 wiring, null-guarded as a set for the same reason
        /// <see cref="WireSettingsControls"/> is: a scene baked before this batch has no
        /// door in it, and the day still has to play until the builder runs again.
        ///
        /// Five of the six presses leave as events rather than as <see cref="Raise"/>:
        /// none of them is a story action, and <c>Day1Flow</c> has no command for
        /// "start over" or "put the menu up", which is why this batch does not reopen the
        /// already-judged row A1. The sixth, the settings card, is the web's own
        /// navigation - <c>menuSettingsButton</c> is not reported anywhere, it just shows
        /// the settings page (main_extended.js:1245) - so it calls
        /// <see cref="OpenSettings"/> directly and leaves the door standing behind it.
        /// </summary>
        private void WireMenuControls()
        {
            if (newGameButton == null)
            {
                return;
            }

            newGameButton.onClick.AddListener(() => RunControl(newGameButton, () => NewGameRequested?.Invoke()));
            menuContinueButton.onClick.AddListener(() => RunControl(menuContinueButton, () => ContinueRequested?.Invoke()));
            menuSettingsButton.onClick.AddListener(() => RunControl(menuSettingsButton, OpenSettings));
            topMenuButton.onClick.AddListener(() => RunControl(topMenuButton, () => MenuOpenRequested?.Invoke()));
            topSaveButton.onClick.AddListener(() => RunControl(topSaveButton, () => ManualSaveRequested?.Invoke()));
            topResetButton.onClick.AddListener(() => RunControl(topResetButton, () => ResetRequested?.Invoke()));
            EnsureMenuQuitButton();
            if (menuQuitButton != null) menuQuitButton.onClick.AddListener(() => RunControl(menuQuitButton, () => QuitRequested?.Invoke()));
        }

        private void EnsureMenuQuitButton()
        {
            if (menuPanel == null || menuQuitButton != null) return;
            var existing = menuPanel.transform.Find("MenuQuitButton");
            if (existing != null) { menuQuitButton = existing.GetComponent<Button>(); return; }
            menuQuitButton = CreateButton("MenuQuitButton", menuPanel.transform, LoadFont(), MenuQuitLabel, 24);
            SetTopLeft(menuQuitButton.GetComponent<RectTransform>(), 780f, 840f, 360f, 56f);
        }

        private void RebuildRuntimeButtonLists()
        {
            if (choiceButtons.Count == 0)
            {
                for (var index = 0; index < 4; index++)
                {
                    var choice = choicesPanel.transform.Find("Choice:" + index);
                    if (choice == null)
                    {
                        break;
                    }

                    var button = choice.GetComponent<Button>();
                    var label = button.GetComponentInChildren<Text>();
                    choiceButtons.Add(button);
                    choiceLabels.Add(label);
                }
            }

            if (baseButtons.Count == 0)
            {
                CollectRowButtons("BaseRow", baseButtons);
                CollectRowButtons("AddonRow", addonButtons);
                CollectRowButtons("TemperatureRow", temperatureButtons);
                CollectRowButtons("SteepRow", steepButtons);
            }
        }

        private void CollectRowButtons(string rowName, List<Button> target)
        {
            var row = teaPanel.transform.Find(rowName);
            if (row == null)
            {
                return;
            }

            for (var index = 0; index < row.childCount; index++)
            {
                var button = row.GetChild(index).GetComponent<Button>();
                if (button != null)
                {
                    target.Add(button);
                }
            }
        }
        private void RenderDialogue(
            Day1Snapshot snapshot,
            Day1Content content,
            string pendingResponse)
        {
            DialogueLine line = null;
            CurrentDialogueLineKey = null;
            var phase = snapshot.Phase;
            var showPrompt = false;
            var previewBeats = GetPreviewBeatCount(content);
            var onLastPreviewBeat = false;
            if (phase == Day1Phase.Intro)
            {
                var opening = DayLineSequences.OpeningWithCueKeys(
                    content, snapshot.Flags, Day1Nights.Of(snapshot));
                if (snapshot.OpeningLineIndex >= 0 && snapshot.OpeningLineIndex < opening.Count)
                {
                    var row = opening[snapshot.OpeningLineIndex];
                    line = row.Line;
                    CurrentDialogueLineKey = row.LineKey;
                }
            }
            else if (phase == Day1Phase.Conversation &&
                     snapshot.ConversationLineIndex >= 0 &&
                     snapshot.ConversationLineIndex < previewBeats)
            {
                line = content.Conversation.previewLines[snapshot.ConversationLineIndex];
                onLastPreviewBeat =
                    snapshot.ConversationLineIndex == previewBeats - 1;
            }
            else if (phase == Day1Phase.Conversation)
            {
                showPrompt = true;
            }
            else if (phase == Day1Phase.PostTeaChoice)
            {
                showPrompt = true;
            }
            else if (phase == Day1Phase.IdentityReveal)
            {
                var reveal = DayLineSequences.IdentityRevealWithCueKeys(
                    content, snapshot.Flags, snapshot.PostTeaChoiceId, Day1Nights.Of(snapshot));
                if (snapshot.IdentityRevealLineIndex >= 0 && snapshot.IdentityRevealLineIndex < reveal.Count)
                {
                    var row = reveal[snapshot.IdentityRevealLineIndex];
                    line = row.Line;
                    CurrentDialogueLineKey = row.LineKey;
                }
            }
            else if (phase == Day1Phase.Departure)
            {
                var departure = DayLineSequences.DepartureWithCueKeys(
                    content, snapshot.Flags, Day1Nights.Of(snapshot));
                if (snapshot.DepartureLineIndex >= 0 &&
                    snapshot.DepartureLineIndex < departure.Count)
                {
                    var row = departure[snapshot.DepartureLineIndex];
                    line = row.Line;
                    CurrentDialogueLineKey = row.LineKey;
                }
            }

            CurrentDialogueLine = line;
            if (line != null)
            {
                dialogueText.text = NarrativePresentation.Speaker(line.speaker, line.speakerId, line.id) + "\n" + NarrativePresentation.Body(line.speaker, line.text);
            }
            else if (showPrompt)
            {
                dialogueText.text = phase == Day1Phase.PostTeaChoice
                    ? content.Conversation.postTeaPrompt : content.Conversation.prompt;
            }
            else if (pendingResponse != null)
            {
                dialogueText.text = "回应\n" + pendingResponse;
            }
            else if (phase == Day1Phase.Ready)
            {
                dialogueText.text = BuildReadyHint(snapshot, content);
            }
            else if (phase == Day1Phase.Observation &&
                     content.observation != null)
            {
                dialogueText.text = "观察记录\n" + content.observation.text;
            }
            else if (phase == Day1Phase.DayComplete &&
                     content.backroom != null)
            {
                dialogueText.text = "旁白\n" + NarrativePresentation.Body("旁白", content.backroom.recap);
            }
            else
            {
                dialogueText.text = string.Empty;
            }

            conversationPreviewComplete = phase == Day1Phase.Conversation && showPrompt;
            var canAdvance =
                phase == Day1Phase.IdentityReveal ||
                phase == Day1Phase.Intro ||
                phase == Day1Phase.Observation ||
                (phase == Day1Phase.Conversation && !showPrompt) ||
                phase == Day1Phase.Departure ||
                phase == Day1Phase.DayComplete;
            advanceButton.interactable = canAdvance;

            // Stage 2 keeps the dialogue band on screen during Ready, so a merely
            // disabled button would now be visible there and read as an actionable
            // control that does nothing. Hide it wherever it cannot advance.
            advanceButton.gameObject.SetActive(canAdvance);

            string label;
            if (phase == Day1Phase.Observation)
            {
                label = "记下判断";
            }
            else if (phase == Day1Phase.DayComplete)
            {
                label = "回到茶舍后室";
            }
            else if (phase == Day1Phase.Conversation && !showPrompt)
            {
                label = onLastPreviewBeat ? "作出回应" : "继续听";
            }
            else
            {
                label = "继续";
            }

            SetButtonLabel(advanceButton, label);
            RenderDialogueProgress(snapshot, phase, previewBeats, showPrompt, content);
        }

        private void RenderDialogueProgress(
            Day1Snapshot snapshot,
            Day1Phase phase,
            int previewBeats,
            bool showPrompt,
            Day1Content content)
        {
            if (dialogueProgressText == null)
            {
                return;
            }

            if (phase == Day1Phase.PostTeaChoice)
            {
                dialogueProgressText.text = "";
                return;
            }
            if (phase == Day1Phase.IdentityReveal)
            {
                dialogueProgressText.text = string.Format("{0:00} / {1:00}",
                    snapshot.IdentityRevealLineIndex + 1,
                    DayLineSequences.IdentityReveal(content, snapshot.Flags, snapshot.PostTeaChoiceId).Count);
                return;
            }

            if (phase == Day1Phase.Conversation && !showPrompt && previewBeats > 0)
            {
                dialogueProgressText.text = string.Format(
                    "{0:00} / {1:00}",
                    snapshot.ConversationLineIndex + 1,
                    previewBeats);
                return;
            }

            if (phase == Day1Phase.Conversation)
            {
                dialogueProgressText.text = "";
                return;
            }

            if (phase == Day1Phase.Ready &&
                snapshot.ConversationResolved &&
                !string.IsNullOrEmpty(snapshot.ConversationChoiceId))
            {
                dialogueProgressText.text = "";
                return;
            }

            dialogueProgressText.text = string.Empty;
        }

        /// <summary>
        /// Mirrors renderReadyPhase() in js/main_extended.js: the narrator lists
        /// what is still outstanding, 椎名立希 asks for the tea once the evidence
        /// and the conversation are settled, and teaProfile.hint closes the phase
        /// after the tea has been brewed.
        /// </summary>
        private static string BuildReadyHint(Day1Snapshot snapshot, Day1Content content)
        {
            var missing = new List<string>();
            if (!snapshot.Observed)
            {
                missing.Add("观察物证");
            }

            if (!snapshot.ConversationResolved)
            {
                missing.Add("完成交谈选择");
            }

            if (missing.Count == 0 && !snapshot.Brewed)
            {
                var customer = content.customer == null
                    ? string.Empty
                    : OrEmpty(content.customer.name);
                return "线索和边界已经确认。现在为" + customer + "调一杯茶。";
            }

            if (missing.Count > 0)
            {
                return "接下来：" + string.Join("、", missing) + "。观察和交谈可以按任意顺序完成。";
            }

            var hint = content.teaProfile == null
                ? string.Empty
                : OrEmpty(content.teaProfile.hint);
            return hint;
        }

        private static int GetPreviewBeatCount(Day1Content content)
        {
            if (content == null ||
                content.Conversation == null ||
                content.Conversation.previewLines == null)
            {
                return 0;
            }

            return content.Conversation.previewLines.Length;
        }

        private static string GetConversationResponse(
            Day1Snapshot snapshot,
            Day1Content content)
        {
            if (snapshot.Phase != Day1Phase.Ready ||
                !snapshot.ConversationResolved ||
                content.Conversation == null ||
                content.Conversation.choices == null)
            {
                return null;
            }

            var choices = content.Conversation.choices;
            for (var index = 0; index < choices.Length; index++)
            {
                if (choices[index] != null &&
                    !string.IsNullOrEmpty(choices[index].id) &&
                    choices[index].id == snapshot.ConversationChoiceId &&
                    !string.IsNullOrEmpty(choices[index].response))
                {
                    return choices[index].response;
                }
            }

            return null;
        }

        /// <summary>
        /// story.js writes these as postConversationLines: the web joins them onto the response
        /// card with a blank line each (main_extended.js:631-634), gives them no click of their
        /// own, and Day 1 carries none. A row is speaker + colon + text exactly as the web writes
        /// it at main_extended.js:633; AsSpokenSentence splits only on the first newline.
        /// </summary>
        private static string AppendFollowUp(
            string response,
            Day1Snapshot snapshot,
            Day1Content content)
        {
            var followUp = DayLineSequences.PostConversation(content, snapshot.Flags);
            if (followUp.Count == 0)
            {
                return response;
            }

            var text = response;
            for (var index = 0; index < followUp.Count; index++)
            {
                var line = followUp[index];
                text += "\n\n" + line.speaker + "：" + line.text;
            }

            return text;
        }

        private void RenderChoices(Day1Snapshot snapshot, Day1Content content)
        {
            var postTea = snapshot.Phase == Day1Phase.PostTeaChoice;
            var showChoices = postTea || (
                snapshot.Phase == Day1Phase.Conversation &&
                content.Conversation != null &&
                content.Conversation.previewLines != null &&
                snapshot.ConversationLineIndex >= content.Conversation.previewLines.Length);
            var choices = postTea ? content.Conversation?.postTeaChoices : content.Conversation?.choices;

            choicesPanel.SetActive(showChoices);
            RecordChoicesShown(showChoices);
            System.Array.Clear(lastChoiceIds, 0, lastChoiceIds.Length);
            if (!showChoices || choices == null)
            {
                return;
            }

            for (var index = 0; index < choiceButtons.Count; index++)
            {
                var hasChoice = index < choices.Length && choices[index] != null;
                choiceButtons[index].gameObject.SetActive(hasChoice);
                if (hasChoice)
                {
                    var choice = choices[index];
                    choiceLabels[index].text = choice.label;
                    lastChoiceIds[index] = choice.id;
                }
            }
        }

        private void RenderNarrativeContext(Day1Snapshot snapshot, Day1Content content)
        {
            if (content == null ||
                sceneTitleText == null ||
                moodText == null ||
                clueText == null ||
                anchorTitleText == null ||
                anchorBoundaryText == null)
            {
                return;
            }

            sceneTitleText.text = OrEmpty(content.title);
            sceneSubtitleText.text = OrEmpty(content.subtitle);
            sceneMetaText.text = JoinWithDot(content.location, content.clock);
            sceneDescriptionText.text = OrEmpty(content.description);

            var anchor = content.historicalAnchor;
            var moods = content.customer == null ? null : content.customer.moods;
            if (moods != null && moods.Length > 0)
            {
                var moodIndex = snapshot.Brewed ? 2 : snapshot.Observed ? 1 : 0;
                if (moodIndex >= moods.Length)
                {
                    moodIndex = moods.Length - 1;
                }

                moodText.text = OrEmpty(moods[moodIndex]);
            }
            else
            {
                moodText.text = string.Empty;
            }

            if (snapshot.Observed && content.observation != null)
            {
                clueText.text = "✦ " + OrEmpty(content.observation.clue) +
                    " 判断：" + OrEmpty(content.observation.interpretation);
            }
            else if (anchor != null)
            {
                clueText.text = OrEmpty(anchor.title);
            }
            else
            {
                clueText.text = string.Empty;
            }

            anchorTitleText.text = anchor == null
                ? string.Empty
                : OrEmpty(anchor.title);
            var facts = anchor == null ? null : anchor.facts;
            for (var index = 0; index < anchorFactTexts.Length; index++)
            {
                if (anchorFactTexts[index] == null)
                {
                    continue;
                }

                anchorFactTexts[index].text = facts != null && index < facts.Length
                    ? "· " + OrEmpty(facts[index])
                    : string.Empty;
            }

            anchorBoundaryText.text = string.Empty;
        }

        private static string OrEmpty(string value)
        {
            return value == null ? string.Empty : value;
        }

        private static string JoinWithDot(string left, string right)
        {
            var hasLeft = !string.IsNullOrEmpty(left);
            var hasRight = !string.IsNullOrEmpty(right);
            if (hasLeft && hasRight)
            {
                return left + "  ·  " + right;
            }

            return hasLeft ? left : hasRight ? right : string.Empty;
        }

        private void RenderBrewing(Day1Snapshot snapshot, Day1Content content)
        {
            var visible = snapshot.Phase == Day1Phase.Brewing;
            teaPanel.SetActive(visible);
            if (!visible)
            {
                return;
            }

            RefreshBrewingPreview(content);
            RefreshBrewingButtons();
        }

        /// <summary>
        /// The web demo rebuilds this line on every tea choice, so the click
        /// handlers refresh it from the cached content as well.
        /// </summary>
        private void RefreshBrewingPreview(Day1Content content)
        {
            if (teaPreviewNameText != null)
            {
                teaPreviewNameText.text = string.Format(
                    "{0} · {1}",
                    BaseName(selectedBase),
                    AddonName(selectedAddon));
            }

            if (teaPreviewText == null)
            {
                return;
            }

            var hint = content != null && content.teaProfile != null
                ? OrEmpty(content.teaProfile.hint)
                : string.Empty;
            teaPreviewText.text = string.Format(
                "{0}水温、{1}浸泡。{2}",
                TemperatureName(selectedTemperature),
                SteepName(selectedSteep),
                hint);
        }

        private void RenderFeedback(Day1Snapshot snapshot, Day1Content content)
        {
            if (snapshot.Phase != Day1Phase.Feedback)
            {
                return;
            }

            feedbackGradeText.text = string.IsNullOrEmpty(snapshot.Grade)
                ? "-"
                : "评级 " + snapshot.Grade;
            feedbackTeaText.text = string.Format(
                "{0} + {1}",
                BaseName(snapshot.SelectedBaseId),
                AddonName(snapshot.SelectedAddonId));
            feedbackDetailText.text = string.Format(
                "温度 {0}°C  ·  冲泡 {1} 秒",
                snapshot.Temperature,
                snapshot.SteepSeconds);
            feedbackMemoryText.text = string.Empty;

            var feedback = GetGradeFeedback(content, snapshot.Grade);
            feedbackTitleText.text = feedback == null
                ? string.Empty
                : OrEmpty(feedback.title);
            feedbackBodyText.text = feedback == null
                ? string.Empty
                : ApplyTeaNames(
                    OrEmpty(feedback.text),
                    snapshot.SelectedBaseId,
                    snapshot.SelectedAddonId);
            foreach (var line in DayLineSelector.Select(content?.teaProfile?.feedbackVariants, snapshot.Flags))
                feedbackBodyText.text += "\n\n" + line.speaker + "：" + line.text;
            var continueButton = feedbackPanel.transform.Find("ContinueButton")?.GetComponent<Button>();
            if (continueButton != null)
            {
                SetButtonLabel(continueButton, content?.conversation?.postTeaChoices?.Length > 0
                    ? "回应丰川祥子 →" : "听完离店对话 →");
                SetBottomRight(continueButton.GetComponent<RectTransform>(), 24f, 20f, 300f, 56f);
            }
        }

        private static FeedbackContent GetGradeFeedback(
            Day1Content content,
            string grade)
        {
            var feedbackSet = content == null || content.teaProfile == null
                ? null
                : content.teaProfile.gradeFeedback;
            if (feedbackSet == null)
            {
                return null;
            }

            switch (grade)
            {
                case "A":
                    return feedbackSet.A;
                case "B":
                    return feedbackSet.B;
                case "C":
                    return feedbackSet.C;
                default:
                    return null;
            }
        }

        private static string ApplyTeaNames(string text, string baseId, string addonId)
        {
            return text.Replace("{{base}}", BaseName(baseId))
                .Replace("{{addon}}", AddonName(addonId));
        }

        /// <summary>
        /// The phase <see cref="ApplyStoryFocus"/> last anchored on, so the guard below can tell
        /// "the player moved focus themselves" from "a new page came up and nothing owns it yet".
        /// Not serialised: it is derived state, and a freshly loaded scene has to anchor once.
        /// </summary>
        private Day1Phase? focusAnchorPhase;

        /// <summary>
        /// Row F2's focus pass, the counterpart of the demo's focusNextStoryControl
        /// (main_extended.js:526-531), which every setDialogue routes through (:540).
        ///
        /// The rule is the web's, including its page boundary. When the phase has not changed since
        /// the last anchor, a live and enabled control is left exactly where the player put it -
        /// re-picking the page's first control on every render would teleport the selection back to
        /// 观察 the instant after a player arrowed to 泡茶, which is what
        /// Day1KeyboardFocusPlayModeTests.ArrowMoves_WalkBetweenTheReadyPhaseActions asserts
        /// against. When the phase HAS changed, the new page's first control takes focus even if the
        /// old one is still pressable, because that is the case the Stage 8 red round measured:
        /// at Ready the 继续 button is still on screen and enabled while the action row appears,
        /// and a keyboard player following the demo's behaviour must land on 观察
        /// (ReadyPhase_FocusIsOnTheFirstEnabledAction).
        ///
        /// What the pass also fixes is the state the red round read at the other end: selection null
        /// at the menu, at Intro, at Ready and at Feedback (playmode-redr3-1.xml), i.e. no starting
        /// point for a first arrow press.
        /// </summary>
        private void ApplyStoryFocus()
        {
            if (DeferFocusDuringTransition()) return;
            var system = EventSystem.current;
            if (system == null)
            {
                return;
            }

            var modal = VisibleModal;
            var held = system.currentSelectedGameObject;
            if (modal != null)
            {
                var selectable = held == null ? null : held.GetComponent<Selectable>();
                if (selectable != null && held.activeInHierarchy && selectable.IsInteractable() &&
                    held.transform.IsChildOf(modal.transform)) return;
                var preferred = modal == infoPanel ? FirstFocusable(infoCloseButton) :
                    modal == brewReviewPanel ? FirstFocusable(reviewConfirmButton) : FindStoryFocus();
                if (preferred != null)
                {
                    system.SetSelectedGameObject(preferred.gameObject);
                    return;
                }
                foreach (var candidate in modal.GetComponentsInChildren<Selectable>())
                {
                    if (!candidate.IsInteractable()) continue;
                    system.SetSelectedGameObject(candidate.gameObject);
                    return;
                }
                system.SetSelectedGameObject(null);
                return;
            }
            var samePage = focusAnchorPhase.HasValue && focusAnchorPhase.Value == lastPhase;
            if (samePage && held != null && held.activeInHierarchy)
            {
                var heldSelectable = held.GetComponent<Selectable>();
                if (heldSelectable != null && heldSelectable.IsInteractable())
                {
                    return;
                }
            }

            var target = FindStoryFocus();
            if (target != null)
            {
                focusAnchorPhase = lastPhase;
                system.SetSelectedGameObject(target.gameObject);
            }
        }

        /// <summary>
        /// The control this phase would hand to a keyboard player who has nowhere to start. Page
        /// order first, because a modal page covers the ones behind it and focus belongs on what the
        /// player can see: the shelf's own 返回, then the settings card's 关闭, then the menu.
        /// Inside the day it is the demo's own candidate list plus this build's two extra pages -
        /// the enabled buttons of the action row, the verdict's and the brewing page's leaving
        /// button, the backroom's 保存手账, and 继续 for whatever line is being read.
        /// </summary>
        private Selectable FindStoryFocus()
        {
            if (FormalSummaryVisible && VisibleModal == null) return FirstFocusable(formalSummary.menu, formalSummary.recap);
            if (BackroomHubVisible && VisibleModal == null) return FirstFocusable(backroomHubJournalButton);
            if (PageVisible(nightTeahousePanel) && VisibleModal == null)
                return FirstFocusable(nightTeahouseReturnButton);
            // The recap is the frontmost of this build's two menu covers, so it reads first - which
            // is a statement about layering rather than the resolution of a race, because
            // OpenStoryRecap and OpenCabinet each close the other and the two can never be up at
            // once. Note the name collision this build has to live with: ApplyStoryFocus /
            // FindStoryFocus predate row G2 and mean "the focus for the page on screen", not
            // "剧情回顾".
            if (StoryVisible)
            {
                return FirstFocusable(storyBackButton);
            }

            if (CabinetVisible)
            {
                return FirstFocusable(cabinetBackButton);
            }

            if (SettingsVisible)
            {
                return FirstFocusable(settingsCloseButton);
            }

            if (MenuVisible)
            {
                return FirstFocusable(menuContinueButton, newGameButton);
            }

            if (choicesPanel != null && choicesPanel.activeSelf)
            {
                for (var index = 0; index < choiceButtons.Count; index++)
                {
                    var candidate = FirstFocusable(choiceButtons[index]);
                    if (candidate != null)
                    {
                        return candidate;
                    }
                }
            }

            if (actionPanel != null && actionPanel.activeSelf)
            {
                var candidate = FirstFocusable(observeButton, conversationButton, brewButton);
                if (candidate != null)
                {
                    return candidate;
                }
            }

            if (feedbackPanel != null && feedbackPanel.activeSelf)
            {
                return FirstFocusable(FeedbackContinueButton);
            }

            // The brewing page's controls, including fallback from disabled 动作 button to tea leaves/slider.
            if (lastPhase == Day1Phase.Brewing && (teaWorkspacePanel != null && teaWorkspacePanel.activeInHierarchy || teaPanel != null && teaPanel.activeSelf))
            {
                var teaFocus = FirstFocusable(PreferredTeaPreparationControl, BrewConfirmButton);
                if (teaFocus != null)
                {
                    return teaFocus;
                }
            }

            // The backroom page. Its 保存手账 is disabled on the read-only ending page, which
            // RenderBackroom sets from the phase, so SliceComplete falls through this branch and
            // keeps no anchor - which is honest: that page has nothing left to press, and the row's
            // debt note says so.
            if (PageVisible(backroomPanel))
            {
                return FirstFocusable(saveJournalButton);
            }

            if (dialoguePanel != null && dialoguePanel.activeSelf)
            {
                return FirstFocusable(advanceButton);
            }

            return null;
        }

        /// <summary>
        /// The brewing page's 确认泡茶, by the same name lookup <c>Wire</c> binds its click under.
        /// </summary>
        private Button BrewConfirmButton
        {
            get
            {
                var found = teaPanel == null
                    ? null
                    : teaPanel.transform.Find("BrewConfirm");
                return found == null ? null : found.GetComponent<Button>();
            }
        }

        /// <summary>
        /// The first candidate a player could actually press right now: in the hierarchy, enabled.
        /// Nulls are tolerated because half of these fields are optional by design - the scene can be
        /// built without the tea cabinet and the view keeps working.
        /// </summary>
        private static Selectable FirstFocusable(params Selectable[] candidates)
        {
            for (var index = 0; index < candidates.Length; index++)
            {
                var candidate = candidates[index];
                if (candidate != null &&
                    candidate.gameObject.activeInHierarchy &&
                    candidate.IsInteractable())
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        /// The verdict panel's 继续, which <see cref="Build"/> creates as a named child instead of a
        /// field because only this class reaches for it. Same resolution the sprite pass in
        /// ApplyArt and the click binding in Wire already use, so the three sites cannot drift.
        /// </summary>
        private Button FeedbackContinueButton
        {
            get
            {
                if (FormalServiceActive) return formalServicePage.feedbackContinue;
                var found = feedbackPanel == null
                    ? null
                    : feedbackPanel.transform.Find("ContinueButton");
                return found == null ? null : found.GetComponent<Button>();
            }
        }

        /// <summary>
        /// Row F3's announcement pass. The demo writes its live region at exactly two moments
        /// (stage8-facts.md §3.1): <c>${speaker}：${text}</c> inside setDialogue
        /// (main_extended.js:539) and <c>${feedback.title}。${text}</c> when the verdict lands
        /// (:942). This mirrors both, and reads them off the copy this render has just painted
        /// rather than keeping a second story text alive, so the channel cannot lag the screen.
        ///
        /// The on-screen line is two runs ("speaker\nline", joined in RenderDialogue) because that is
        /// how it is laid out; a read-aloud of that string runs the speaker into the first word with
        /// no pause, which is why the announced form is the one-sentence variant with the demo's own
        /// full-width colon.
        ///
        /// When neither a spoken line nor a verdict is on screen, the channel keeps its previous
        /// content: the demo's region is aria-atomic and only ever rewritten by those two calls, and
        /// this build's backroom and ending text is not announced on either side
        /// (stage8-facts.md §3.1).
        /// </summary>
        private void RenderAnnouncement()
        {
            if (announcerText == null)
            {
                return;
            }

            if (feedbackPanel != null && feedbackPanel.activeSelf)
            {
                var title = feedbackTitleText == null ? string.Empty : feedbackTitleText.text;
                var body = feedbackBodyText == null ? string.Empty : feedbackBodyText.text;
                if (!string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(body))
                {
                    announcerText.text = title + "。" + body;
                }

                return;
            }

            if (dialoguePanel != null && dialoguePanel.activeSelf && dialogueText != null)
            {
                announcerText.text = AsSpokenSentence(dialogueText.text);
            }
        }

        /// <summary>
        /// "speaker\nline" as one sentence, "speaker：line". Splits on the first newline only: the
        /// speaker occupies the first run, and a line may legitimately carry its own.
        /// </summary>
        private static string AsSpokenSentence(string shown)
        {
            var index = shown.IndexOf('\n');
            return index < 0
                ? shown
                : shown.Substring(0, index) + "：" + shown.Substring(index + 1);
        }

        private GateContent nextNightGate;
        private bool nextNightGateSupplied;

        public void SetNextNightGate(GateContent gate)
        {
            nextNightGate = gate;
            nextNightGateSupplied = true;
        }

        private void RenderBackroom(Day1Snapshot snapshot, Day1Content content)
        {
            var readOnly = !HasJournalDraftSession && snapshot.Phase == Day1Phase.SliceComplete;
            var finalSummary = readOnly && snapshot.Day == 4 && snapshot.CompletedNights.Count == 3;
            journalInput.gameObject.SetActive(!finalSummary);
            journalInput.interactable = !readOnly;
            saveJournalButton.interactable =
                snapshot.Phase == Day1Phase.Backroom && !snapshot.JournalSaved;
            if (!HasJournalDraftSession && !string.IsNullOrEmpty(snapshot.JournalText) &&
                renderedJournalText != snapshot.JournalText)
            {
                journalInput.SetTextWithoutNotify(snapshot.JournalText);
            }
            renderedJournalText = snapshot.JournalText;

            var prompt = content != null && content.backroom != null
                ? OrEmpty(content.backroom.journalPrompt)
                : string.Empty;
            if (backroomPromptText != null)
            {
                backroomPromptText.text = finalSummary
                    ? Day1StoryRecap.FourNightSummary(content, snapshot) : prompt;
                if (!HasFormalJournal)
                {
                    SetTopLeft(backroomPromptText.rectTransform, 40f, 76f, 1400f, finalSummary ? 300f : 68f);
                    backroomPromptText.resizeTextForBestFit = finalSummary;
                    backroomPromptText.resizeTextMinSize = 14;
                    backroomPromptText.resizeTextMaxSize = 24;
                }
            }

            if (journalPlaceholderText != null && !string.IsNullOrEmpty(prompt))
            {
                journalPlaceholderText.text = prompt;
            }

            var gate = snapshot.Day == 4 ? (content.narrative != null && snapshot.NightClosed
                ? new GateContent { title = "面对天亮", description = "看看这一夜之后的天色。", next = "面对天亮" }
                : null) :
                (nextNightGateSupplied ? nextNightGate : content?.gate);
            SetGateRowVisible(gate != null);
            if (gate != null)
            {
                gateTitleText.text = OrEmpty(gate.title);
                gateDescriptionText.text = OrEmpty(gate.description);
                SetButtonLabel(gateButton, OrEmpty(gate.next));
                var gateLabel = gateButton.GetComponentInChildren<Text>(true);
                if (gateLabel != null && !HasFormalJournal)
                {
                    // The approved route text is long; keep the full sentence in the
                    // formal 544px action cell instead of clipping or shrinking globally.
                    gateLabel.fontSize = 20;
                    gateLabel.resizeTextForBestFit = false;
                    gateLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                    gateLabel.verticalOverflow = VerticalWrapMode.Overflow;
                }
            }

            // A programmatic onClick.Invoke() on a hidden door still fires - a
            // hidden uGUI button answers onClick when asked - so the guard cannot
            // lean on visibility. lastGate is written with it; the gate object is
            // the content's own instance, not a value copy.
            lastGate = gate;
        }

        private void SetGateRowVisible(bool visible)
        {
            if (gateRowObjects == null)
            {
                return;
            }

            for (var index = 0; index < gateRowObjects.Length; index++)
            {
                if (gateRowObjects[index] != null)
                {
                    gateRowObjects[index].SetActive(visible);
                }
            }
        }

        private void OnGateClicked()
        {
            if (!CanInteract(gateButton.transform) || lastGate == null)
            {
                return;
            }

            if (lastContent?.narrative != null && lastPhase == Day1Phase.SliceComplete && lastContent.narrativeDay == 4)
                Raise(Day1Command.BeginFinale());
            else GateAdvanceRequested?.Invoke();
        }

        /// <summary>
        /// Rows B4 / B16. The evidence figure follows the web's one rule - it appears
        /// when <c>state.observed</c> first turns on and is never hidden again
        /// (main_extended.js:494) - with one addition this build has to make because its
        /// pages are stacked panels instead of swapped DOM nodes: a modal page covers the
        /// scene, so the figure goes with it, the way showPage() takes the whole
        /// #page-scene, figure included.
        /// The journal art needs no phase test at all: it lives inside the page, so
        /// setting it visible whenever a picture exists is the same as the web
        /// assigning #journalDayArt.src on every renderBackroom and letting
        /// .page.hidden do the rest.
        /// </summary>
        private void RenderNarrativeArt(Day1Snapshot snapshot, bool modalPanelOpen)
        {
            if (evidenceArtImage != null)
            {
                evidenceArtImage.gameObject.SetActive(
                    evidenceArtImage.sprite != null &&
                    snapshot.Observed &&
                    !modalPanelOpen);
            }

            if (journalArtImage != null)
            {
                journalArtImage.gameObject.SetActive(journalArtImage.sprite != null && lastContent?.narrative == null);
            }
        }

        private void OnAdvanceClicked()
        {
            if (openingRitual != null && openingRitual.IsActive) { openingRitual.Skip(); return; }
            if (!CanInteract(advanceButton.transform) || !advanceButton.gameObject.activeSelf ||
                !advanceButton.interactable || conversationPreviewComplete) return;
            if (!AcceptReadingAdvanceInput()) return;
            if (CompleteRevealingDialogue()) return;
            switch (lastPhase)
            {
                case Day1Phase.Narrative:
                    Raise(Day1Command.AdvanceNarrative());
                    break;
                case Day1Phase.FinalChoice:
                    if (!string.IsNullOrEmpty(pendingEndingChoice)) Raise(Day1Command.ChooseEnding(pendingEndingChoice));
                    break;
                case Day1Phase.Observation:
                    Raise(Day1Command.ReturnToReady());
                    break;
                case Day1Phase.DayComplete:
                    Raise(Day1Command.OpenBackroom());
                    break;
                case Day1Phase.Conversation:
                    Raise(Day1Command.AdvanceConversation());
                    break;
                case Day1Phase.IdentityReveal:
                    Raise(Day1Command.AdvanceIdentityReveal());
                    break;
                case Day1Phase.Departure:
                    Raise(Day1Command.AdvanceDeparture());
                    break;
                default:
                    Raise(Day1Command.AdvanceOpening());
                    break;
            }
        }

        private void OnSaveJournalClicked()
        {
            if (TryHandleJournalDraftSave()) return;
            // An empty field used to return here, which left the player staring at an
            // enabled button that did nothing. The web demo always answers the empty
            // input with a toast (main_extended.js:1094-1098), so the command is raised
            // unconditionally and Day1Flow's "手账内容不能为空。" rejection becomes visible
            // through ShowNotice in Day1Bootstrap.
            var text = journalInput == null ? string.Empty : journalInput.text;
            Raise(Day1Command.SaveJournal(text));
        }

        private void WireBrewingButtons()
        {
            for (var index = 0; index < baseButtons.Count; index++)
            {
                var captured = index;
                baseButtons[index].onClick.AddListener(
                    () =>
                    {
                        if (!CanInteract(teaPanel.transform)) return;
                        selectedBase = BaseIds[captured];
                        RefreshBrewingButtons();
                    });
            }

            for (var index = 0; index < addonButtons.Count; index++)
            {
                var captured = index;
                addonButtons[index].onClick.AddListener(
                    () =>
                    {
                        if (!CanInteract(teaPanel.transform)) return;
                        selectedAddon = AddonIds[captured];
                        RefreshBrewingButtons();
                    });
            }

            for (var index = 0; index < temperatureButtons.Count; index++)
            {
                var captured = index;
                temperatureButtons[index].onClick.AddListener(
                    () =>
                    {
                        if (!CanInteract(teaPanel.transform)) return;
                        selectedTemperature = Temperatures[captured];
                        RefreshBrewingButtons();
                    });
            }

            for (var index = 0; index < steepButtons.Count; index++)
            {
                var captured = index;
                steepButtons[index].onClick.AddListener(
                    () =>
                    {
                        if (!CanInteract(teaPanel.transform)) return;
                        selectedSteep = SteepSeconds[captured];
                        RefreshBrewingButtons();
                    });
            }

            if (temperatureLowerButton != null)
            {
                temperatureLowerButton.onClick.AddListener(() => AdjustTemperature(-1));
                temperatureRaiseButton.onClick.AddListener(() => AdjustTemperature(1));
                steepLowerButton.onClick.AddListener(() => AdjustSteep(-1));
                steepRaiseButton.onClick.AddListener(() => AdjustSteep(1));
            }
        }

        private void AdjustTemperature(int delta)
        {
            if (!CanInteract(teaPanel.transform)) return;
            selectedTemperature = Clamp(
                selectedTemperature + delta, MinimumTemperature, MaximumTemperature);
            RefreshBrewingButtons();
        }

        private void AdjustSteep(int delta)
        {
            if (!CanInteract(teaPanel.transform)) return;
            selectedSteep = Clamp(
                selectedSteep + delta, MinimumSteepSeconds, MaximumSteepSeconds);
            RefreshBrewingButtons();
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            return value < minimum ? minimum : (value > maximum ? maximum : value);
        }

        private void RefreshBrewingButtons()
        {
            RefreshBrewingPreview(lastContent);

            for (var index = 0; index < baseButtons.Count; index++)
            {
                SetButtonLabel(
                    baseButtons[index],
                    BaseName(BaseIds[index]) + (BaseIds[index] == selectedBase ? " ✓" : ""));
            }

            for (var index = 0; index < addonButtons.Count; index++)
            {
                SetButtonLabel(
                    addonButtons[index],
                    AddonName(AddonIds[index]) + (AddonIds[index] == selectedAddon ? " ✓" : ""));
            }

            for (var index = 0; index < temperatureButtons.Count; index++)
            {
                SetButtonLabel(
                    temperatureButtons[index],
                    Temperatures[index] + "°C" +
                    (Temperatures[index] == selectedTemperature ? " ✓" : ""));
            }

            for (var index = 0; index < steepButtons.Count; index++)
            {
                SetButtonLabel(
                    steepButtons[index],
                    SteepSeconds[index] + "秒" +
                    (SteepSeconds[index] == selectedSteep ? " ✓" : ""));
            }

            // The web prints the live slider values next to each range input
            // (main_extended.js:819-820); the readouts play the same role here.
            if (temperatureValueText != null)
            {
                temperatureValueText.text = selectedTemperature + "°C";
            }

            if (steepValueText != null)
            {
                steepValueText.text = selectedSteep + "秒";
            }
        }

        private void OnChoiceClicked(int index)
        {
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) &&
                Time.unscaledTime - choicesShownAtUnscaledTime < 0.25f)
            {
                return;
            }
            if (index < 0 || index >= lastChoiceIds.Length)
            {
                return;
            }

            var choiceId = lastChoiceIds[index];
            if (string.IsNullOrEmpty(choiceId))
            {
                return;
            }

            if (lastPhase == Day1Phase.Narrative)
            {
                Raise(Day1Command.ChooseNarrative(choiceId));
                return;
            }
            if (lastPhase == Day1Phase.FinalChoice)
            {
                pendingEndingChoice = choiceId;
                advanceButton.interactable = true;
                SetButtonLabel(advanceButton, "确认这个方向");
                dialogueText.text = "面对天亮\n" + choiceLabels[index].text;
                return;
            }

            Raise(lastPhase == Day1Phase.PostTeaChoice
                ? Day1Command.ChoosePostTea(choiceId) : Day1Command.Choose(choiceId));
        }
        private void Raise(Day1Command command)
        {
            if (ScreenTransitionBlocked || VisibleModal != null || CinematicInputBlocked) return;
            var handler = CommandRequested;
            if (handler != null)
            {
                handler(command);
            }
        }

        private Font LoadFont()
        {
            if (uiFont != null)
            {
                return uiFont;
            }

            // Only consulted while uiFont is still null, so the builder assigning uiFont after
            // Build() takes precedence on every later call. Unity's fake-null makes a destroyed
            // cached font fall through to a fresh resolution rather than hand back a dead handle.
            if (fallbackFont != null)
            {
                return fallbackFont;
            }

            var font = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei" },
                30);
            if (font == null && !fontWarningLogged)
            {
                fontWarningLogged = true;
                Debug.LogError(
                    "Day1View: none of Microsoft YaHei UI / Microsoft YaHei / SimHei is available.");
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            fallbackFont = font;
            return font;
        }

        /// <summary>
        /// 把 LoadFont() 解析出的字体推到层级里每一个 Text 上。必须由构建器在
        /// Day1View.Create 之后调用：层级建立时 uiFont 还没被赋值（序列化字段是建完
        /// 才写的），那些 Text 里存着的是系统字体，只填字段不改引用等于没接。
        /// InputField 的正文与占位符都是子 Text，一并覆盖。
        /// </summary>
        public void ApplyUIFont()
        {
            var font = LoadFont();
            foreach (var text in GetComponentsInChildren<Text>(true))
            {
                text.font = font;
            }
        }

        private static string BaseName(string id)
        {
            switch (id)
            {
                case "white":
                    return "白茶";
                case "longjing":
                    return "龙井";
                case "oolong":
                    return "乌龙";
                case "black":
                    return "红茶";
                default:
                    return id;
            }
        }

        private static string AddonName(string id)
        {
            switch (id)
            {
                case "osmanthus":
                    return "桂花";
                case "honey":
                    return "蜂蜜";
                case "mint":
                    return "薄荷";
                case "aged_peel":
                    return "陈皮";
                default:
                    return id;
            }
        }

        /// <summary>
        /// Names tea.json declares for its temperature points, following the web
        /// naming rule (main_extended.js:798-811): a value between two points is
        /// called "低·高". The bracket walk is the same one TeaCatalog.Interpolate
        /// uses for the attribute curves, so the label always describes the interval
        /// whose attributes are in play.
        /// </summary>
        public static string TemperatureName(int temperature)
        {
            return InterpolatedName(
                Temperatures,
                new[] { "温柔", "平衡", "浓烈" },
                temperature);
        }

        /// <summary>
        /// Names tea.json declares for its steep-time points, with the same
        /// between-points blending as TemperatureName.
        /// </summary>
        public static string SteepName(int steepSeconds)
        {
            return InterpolatedName(
                SteepSeconds,
                new[] { "轻", "正", "深" },
                steepSeconds);
        }

        /// <summary>
        /// One deliberate deviation from the web: interpolateProfile() picks the upper
        /// point with points.find(p => p >= value), so at an exact interior anchor it
        /// still prints the composite ("温柔·平衡" for 80°C) even though the ratio is 1
        /// and only that anchor's profile is applied. Here the anchor's own name wins,
        /// matching what TeaCatalog.Interpolate actually feeds the evaluator; every
        /// between-anchors value keeps the web wording unchanged.
        /// </summary>
        private static string InterpolatedName(
            int[] anchors, string[] names, int value)
        {
            if (value <= anchors[0])
            {
                return names[0];
            }

            if (value >= anchors[anchors.Length - 1])
            {
                return names[names.Length - 1];
            }

            for (var index = 1; index < anchors.Length; index++)
            {
                if (value > anchors[index])
                {
                    continue;
                }

                return value == anchors[index]
                    ? names[index]
                    : names[index - 1] + "·" + names[index];
            }

            return names[names.Length - 1];
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private static Text CreateText(
            string name, Transform parent, Font font, int size, TextAnchor anchor,
            Color color, Color background)
        {
            var textObject = CreateTextObject(name, parent, font, "", size, anchor, color, background);
            return textObject.GetComponent<Text>();
        }

        private static Text CreateText(
            string name, Transform parent, Font font, string value, int size,
            TextAnchor anchor, Color color, Color background)
        {
            return CreateTextObject(name, parent, font, value, size, anchor, color, background)
                .GetComponent<Text>();
        }

        private static GameObject CreateTextObject(
            string name, Transform parent, Font font, string value, int size,
            TextAnchor anchor, Color color, Color background)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            gameObject.transform.SetParent(parent, false);

            var text = gameObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            // Dynamic cards are created after imported page styling. Give meaningful
            // labels the same warm ink instead of restoring legacy blue/green copy.
            text.color = color.a > 0 && (color.g > color.r || color.b > color.r)
                ? new Color(233f / 255, 222f / 255, 195f / 255, color.a) : color;
            text.text = value;
            text.raycastTarget = false;
            return gameObject;
        }

        private static Button CreateButton(
            string name, Transform parent, Font font, string label, int fontSize,
            Color? background = null)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            var image = gameObject.GetComponent<Image>();
            image.color = background ?? new Color(0.12f, 0.12f, 0.18f, 0.95f);

            var button = gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(gameObject.transform, false);
            var text = labelObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;
            text.raycastTarget = false;

            var rect = (RectTransform)labelObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var ownRect = (RectTransform)gameObject.transform;
            ownRect.sizeDelta = new Vector2(160f, 56f);

            var layoutElement = gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 160f;
            layoutElement.preferredHeight = 56f;

            // Row F2. Every button this method makes gets the focus ring, because no colour channel
            // can cover all of them: the eight flat buttons are ColorTint carrying uGUI's default
            // block, whose selectedColor is its highlightedColor, and the three art buttons are
            // SpriteSwap with no selectedSprite assigned (Day1View.BuildSpriteState / ApplyButtonSprite), so for them
            // selection changes nothing at all. A ring drawn by the graphic serves both, and it is
            // the shape the demo uses for :focus-visible (art-skin.css:100-106).
            gameObject.AddComponent<Day1FocusRing>();
            GuiButtonMotion.Attach(button);
            return button;
        }

        private static void SetButtonLabel(Button button, string label)
        {
            var text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.text = label;
            }
        }

        /// <summary>
        /// A box toggle: the background square, a checkmark that follows the state and
        /// nothing else. The row text sits beside it because the web's rows carry a
        /// heading and a subtitle (index.html:119-120) that no uGUI Toggle label can
        /// hold in two sizes.
        /// </summary>
        private static Toggle CreateToggle(
            string name, Transform parent, bool isOn)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            var background = gameObject.GetComponent<Image>();
            background.color = new Color(0.12f, 0.12f, 0.18f, 0.95f);

            var checkmarkObject = new GameObject(
                "Checkmark", typeof(RectTransform), typeof(Image));
            checkmarkObject.transform.SetParent(gameObject.transform, false);
            var checkmark = checkmarkObject.GetComponent<Image>();
            checkmark.color = new Color(0.55f, 0.85f, 1f, 1f);
            Stretch(checkmark.rectTransform, 10f, 10f, 10f, 10f);

            var toggle = gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.graphic = checkmark;
            toggle.isOn = isOn;
            // A Toggle is a Selectable, so the arrow keys walk onto these rows exactly
            // like they do onto the buttons; without a ring the focused control would be
            // the only thing on the settings page that gives no sign of being chosen.
            // Sliders deliberately keep no ring and stay registered as F2 debt.
            gameObject.AddComponent<Day1FocusRing>();
            return toggle;
        }

        /// <summary>
        /// A horizontal slider: track, fill that grows from the left, and a handle that
        /// travels inside an inset slide area. Both fillRect and handleRect have to be
        /// wired or <see cref="Slider.LateUpdate"/> has nothing to move.
        /// </summary>
        private static Slider CreateSlider(
            string name, Transform parent, Color fillColor,
            float minValue, float maxValue, float defaultValue)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            var track = gameObject.GetComponent<Image>();
            track.color = new Color(0.10f, 0.10f, 0.16f, 0.95f);

            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(gameObject.transform, false);
            var fill = fillObject.GetComponent<Image>();
            fill.color = fillColor;
            var fillRect = fill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.sizeDelta = Vector2.zero;
            fillRect.anchoredPosition = Vector2.zero;

            var areaObject = new GameObject("Handle Slide Area", typeof(RectTransform));
            areaObject.transform.SetParent(gameObject.transform, false);
            var areaRect = (RectTransform)areaObject.transform;
            areaRect.anchorMin = new Vector2(0f, 0f);
            areaRect.anchorMax = new Vector2(1f, 1f);
            areaRect.offsetMin = new Vector2(10f, 0f);
            areaRect.offsetMax = new Vector2(-10f, 0f);

            var handleObject = new GameObject(
                "Handle", typeof(RectTransform), typeof(Image));
            handleObject.transform.SetParent(areaObject.transform, false);
            var handle = handleObject.GetComponent<Image>();
            handle.color = new Color(0.92f, 0.94f, 1f, 1f);
            var handleRect = handle.rectTransform;
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(20f, 20f);
            handleRect.anchoredPosition = Vector2.zero;

            var slider = gameObject.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            slider.minValue = minValue;
            slider.maxValue = maxValue;
            slider.wholeNumbers = false;
            slider.value = defaultValue;
            GuiSliderMotion.Attach(slider);
            return slider;
        }

        private static InputField CreateInputField(string name, Transform parent, Font font)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            gameObject.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.92f);

            var input = gameObject.AddComponent<InputField>();
            var placeholder = new GameObject(
                "Placeholder", typeof(RectTransform), typeof(Text));
            placeholder.transform.SetParent(gameObject.transform, false);
            var placeholderText = placeholder.GetComponent<Text>();
            placeholderText.font = font;
            placeholderText.fontSize = 24;
            placeholderText.color = new Color(0.2f, 0.2f, 0.25f, 0.7f);
            placeholderText.text = "写下今天的选择……";
            Stretch((RectTransform)placeholder.transform, 10f, 8f, 10f, 8f);

            var textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(gameObject.transform, false);
            var text = textObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = 24;
            text.color = Color.black;
            text.supportRichText = false;
            Stretch((RectTransform)textObject.transform, 10f, 8f, 10f, 8f);

            input.targetGraphic = gameObject.GetComponent<Image>();
            input.textComponent = text;
            input.placeholder = placeholderText;
            input.lineType = InputField.LineType.MultiLineNewline;
            return input;
        }

        private static GameObject CreateRow(string name, Transform parent, float y, float height)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childForceExpandWidth = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.padding = new RectOffset(18, 18, 6, 6);

            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(760f, height + 24f);
            rect.anchoredPosition = new Vector2(0f, y);
            return row;
        }

        private static void CreateStepper(
            string name,
            Transform parent,
            Font font,
            Color background,
            float y,
            out Button lower,
            out Button raise,
            out Text value)
        {
            var group = CreatePanel(name, parent, background);
            var groupRect = group.GetComponent<RectTransform>();
            groupRect.anchorMin = new Vector2(0.5f, 0.5f);
            groupRect.anchorMax = new Vector2(0.5f, 0.5f);
            groupRect.pivot = new Vector2(0.5f, 0.5f);
            groupRect.sizeDelta = new Vector2(300f, 64f);
            groupRect.anchoredPosition = new Vector2(530f, y);

            lower = CreateButton(name + ":Down", group.transform, font, "-", 36);
            var lowerRect = (RectTransform)lower.transform;
            lowerRect.anchorMin = new Vector2(0f, 0.5f);
            lowerRect.anchorMax = new Vector2(0f, 0.5f);
            lowerRect.pivot = new Vector2(0f, 0.5f);
            lowerRect.sizeDelta = new Vector2(72f, 52f);
            lowerRect.anchoredPosition = new Vector2(6f, 0f);

            raise = CreateButton(name + ":Up", group.transform, font, "+", 36);
            var raiseRect = (RectTransform)raise.transform;
            raiseRect.anchorMin = new Vector2(1f, 0.5f);
            raiseRect.anchorMax = new Vector2(1f, 0.5f);
            raiseRect.pivot = new Vector2(1f, 0.5f);
            raiseRect.sizeDelta = new Vector2(72f, 52f);
            raiseRect.anchoredPosition = new Vector2(-6f, 0f);

            var valueText = CreateText(
                name + ":Value", group.transform, font, "", 24,
                TextAnchor.MiddleCenter, Color.white, Color.clear);
            Stretch(valueText.rectTransform, 86f, 4f, 86f, 4f);
            value = valueText;
        }

        private static void LayoutRow(
            Transform parent, IReadOnlyList<Button> buttons)
        {
            var layout = parent.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.childForceExpandWidth = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.padding = new RectOffset(20, 20, 12, 12);
        }

        private static void SetTopLeft(
            RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetTopRight(
            RectTransform rect, float right, float top, float width, float height)
        {
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetBottomLeft(
            RectTransform rect, float left, float bottom, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(left, bottom);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetBottomRight(
            RectTransform rect, float right, float bottom, float width, float height)
        {
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-right, bottom);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetTop(
            RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(
            RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
