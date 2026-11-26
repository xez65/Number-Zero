// Stage 7, matrix row G3 (茶柜的两处入口) plus the card half of C5/C6.
//
// The web renders this shelf twice from one builder: renderRecipeCard (main_extended.js:996-1012)
// is called by renderMenuCabinet (:376-380) for the #cabinetPage reached from the menu's 茶柜
// card (index.html:102), and by renderRecipes (:1023-1028) for the #cabinetPanel subpanel
// reached from the backroom's 茶柜 hotspot (index.html:237). Same cards, three different
// surroundings - the heading, the hint sentence and the count string all change with the entry,
// and only the backroom one marks today's brew.
//
// This build cannot copy the shape: it has no menu page stack to unmount (Stage 6's plate covers
// instead) and no hotspot scene to click (the design note's §5 registers that as a difference).
// So the honest port is **one panel, two entries**, and what these cases pin is that the one
// panel still carries each entry's own words, that the cards come out of the same data the
// brewing panel and the grading pipeline read, and that the panel cannot strand the player.
//
// The two halves are deliberately separated: Day1Cabinet.Cards is a pure walk over content +
// catalog + snapshot (so the web's fallback and ordering rules can be asserted without a canvas),
// and Day1View.UpdateCabinet/OpenCabinet only ever lay out what it returns.
using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1CabinetViewTests
    {
        private const string CatalogPath = "Assets/NeonTeahouse/Data/tea.json";

        private GameObject canvasObject;
        private GameObject designSpace;
        private Day1View view;
        private Day1Content content;
        private TeaCatalog catalog;
        private readonly List<Object> tempObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            content = Day1ContentLoader.Load(TestFiles.Read(Day1Fixtures.CanonicalContentPath));
            catalog = TeaCatalog.Load(TestFiles.Read(CatalogPath));

            canvasObject = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            view = Day1View.Create(canvasObject.transform);

            // Same convention as the geometry contracts in Day1ViewTests: with the view under a
            // 1920x1080 root and no CanvasScaler in the way, world units equal the reference
            // layout units one to one, so "does this node cover the journal page art" is a real
            // measurement rather than a restatement of a magic number.
            designSpace = new GameObject("DesignSpace1920x1080", typeof(RectTransform));
            tempObjects.Add(designSpace);
            var rootRect = (RectTransform)designSpace.transform;
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.sizeDelta = new Vector2(1920f, 1080f);
            view.transform.SetParent(designSpace.transform, false);
            Canvas.ForceUpdateCanvases();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvasObject);
            foreach (var tempObject in tempObjects)
            {
                if (tempObject != null)
                {
                    Object.DestroyImmediate(tempObject);
                }
            }

            tempObjects.Clear();
        }

        // ------------------------------------------------------- one panel, two entries

        /// <summary>
        /// The shelf exists before anyone reaches it, and it is not on screen: the web's
        /// #cabinetPage and #cabinetPanel both ship with the hidden attribute (index.html:111,
        /// :250) and only #cabinetButton or #menuCabinetButton brings one of them up.
        /// </summary>
        [Test]
        public void Build_CreatesTheCabinetPanelClosedAndEmpty()
        {
            Assert.That(view.CabinetPanel, Is.Not.Null);
            Assert.That(view.CabinetVisible, Is.False);
            Assert.That(view.CabinetCards, Is.Empty);
        }

        /// <summary>
        /// The panel is a cover, not a hole: it is the only reason a click on the day behind it
        /// is impossible while the shelf is up, so an opaque plate that eats raycasts is the
        /// minimum that makes "one panel, two entries" behave like the web's mutually exclusive
        /// views. It is a modal box (the settings page's size class), not a full-screen plate,
        /// because unlike the menu it never replaces the whole application view.
        /// </summary>
        [Test]
        public void CabinetPanel_IsAnOpaqueModalBoxThatEatsClicks()
        {
            var image = view.CabinetPanel.GetComponent<Image>();
            var rect = view.CabinetPanel.GetComponent<RectTransform>();

            Assert.That(image.color.a, Is.EqualTo(1f));
            Assert.That(image.raycastTarget, Is.True);
            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(rect.offsetMin, Is.EqualTo(new Vector2(300f, 120f)));
            Assert.That(rect.offsetMax, Is.EqualTo(new Vector2(-300f, -120f)));
        }

        /// <summary>
        /// Layering is the whole difference between a page and a cover. The shelf has to sit in
        /// front of both things it is reached from - the menu plate and the backroom page - and
        /// behind the two things that stack: the settings page, which opens over the door it is
        /// reached from, and the toast, because a rejected action still has to be readable over
        /// the shelf the way the web's .toast is above every page.
        ///
        /// The settings half is not pedantry: the first version of the panel was built after the
        /// settings block, and three sibling-index reads that had been green since stages 4c and 6
        /// turned red on it (editmode-r2-failures.txt). Rather than move those reads, the shelf
        /// moved down the stacking order, which is what the plate's own build comment has always
        /// claimed for a page added after it.
        /// </summary>
        [Test]
        public void CabinetPanel_SitsInFrontOfBothEntriesAndBehindNoticeAndSettings()
        {
            var cabinetIndex = view.CabinetPanel.transform.GetSiblingIndex();

            Assert.That(
                cabinetIndex,
                Is.GreaterThan(view.MenuPanel.transform.GetSiblingIndex()),
                "the menu's 茶柜 card opens over the menu plate, so the plate may not cover it");
            Assert.That(
                cabinetIndex,
                Is.GreaterThan(view.BackroomPanel.transform.GetSiblingIndex()),
                "the backroom's entry opens over the journal page it is next to");
            Assert.That(
                cabinetIndex,
                Is.LessThan(view.SettingsPanel.transform.GetSiblingIndex()),
                "the settings page has to stay above every page it is reachable from, the shelf " +
                "included - the rule Day1SettingsViewTests reads as childCount-2");
            Assert.That(
                cabinetIndex,
                Is.LessThan(view.NoticePanel.transform.GetSiblingIndex()));
        }

        /// <summary>
        /// Five reports, no side effects - the same rule Stage 6 set for the menu's cards. These
        /// two presses cannot open anything on their own because the shelf needs the catalog and
        /// the snapshot, which live with the bootstrap, not with the view.
        /// </summary>
        [Test]
        public void CabinetEntries_ReportWhichDoorWasUsedWithoutOpeningThePanel()
        {
            var raised = new List<string>();
            view.CabinetOpenRequested += entry => raised.Add("open:" + entry);
            view.CabinetCloseRequested += () => raised.Add("close");
            view.CommandRequested += command => raised.Add("FLOW:" + command.Type);

            view.MenuCabinetButton.onClick.Invoke();
            // The menu is a modal page: an obscured backroom control must not fire.
            view.BackroomCabinetButton.onClick.Invoke();
            Assert.That(raised, Is.EqualTo(new[] { "open:" + Day1CabinetEntry.Menu }));
            view.CloseMenu();
            view.Render(Day1Fixtures.CreateBackroomFlow().Snapshot, content);
            view.BackroomCabinetButton.onClick.Invoke();

            Assert.That(
                raised,
                Is.EqualTo(new[]
                {
                    "open:" + Day1CabinetEntry.Menu,
                    "open:" + Day1CabinetEntry.Backroom
                }));
            Assert.That(view.CabinetVisible, Is.False);
        }

        /// <summary>
        /// The shelf's own 返回 is pure UI - it hides the panel and tells the bootstrap, which is
        /// the same split the settings page's 返回 has (row G4) and for the same reason: leaving
        /// must never depend on a round trip that could fail.
        /// </summary>
        [Test]
        public void CabinetBackButton_ClosesThePanelAndReports()
        {
            var closed = false;
            view.CabinetCloseRequested += () => closed = true;

            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));
            Assert.That(view.CabinetVisible, Is.True);

            view.CabinetBackButton.onClick.Invoke();

            Assert.That(view.CabinetVisible, Is.False);
            Assert.That(closed, Is.True);
        }

        /// <summary>
        /// The invariant that keeps the one-panel design from trapping anyone, stated per entry
        /// because the panel is shared: the shelf may stay only as long as the page it was opened
        /// from is still on screen - the plate for the menu's door, the backroom for the hotspot's
        /// - and that check runs on every Render. The web gets the same guarantee for free from
        /// setApplicationView (:342-359), which unmounts whichever page a page replaces.
        /// </summary>
        [Test]
        public void Render_LeavingTheMenuAndTheBackroom_TakesTheCabinetWithIt()
        {
            var backroom = Day1Fixtures.CreateBackroomFlow().Snapshot;
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            view.Render(backroom, content);
            Assert.That(
                view.CabinetVisible,
                Is.True,
                "the shelf is legitimately open while its own page is on screen");

            view.Render(Day1Fixtures.CreateReadyFlow().Snapshot, content);
            Assert.That(
                view.CabinetVisible,
                Is.False,
                "a shelf left over the brewing table would block the game with no door back");
        }

        /// <summary>
        /// ...and the same rule seen from the other door: opening the shelf from the menu and
        /// then starting the day must not leave it floating over the prologue.
        /// </summary>
        [Test]
        public void CloseMenuThenRender_DoesNotLeaveTheMenuShelfStandingOverTheDay()
        {
            view.OpenCabinet(Day1CabinetEntry.Menu, Cards(Day1CabinetEntry.Menu));
            Assert.That(view.CabinetVisible, Is.True);

            view.CloseMenu();
            view.Render(Day1Fixtures.CreateFlow().Snapshot, content);

            Assert.That(view.CabinetVisible, Is.False);
        }

        // ------------------------------------------------------------ the entry's own words

        /// <summary>
        /// Row G3's menu half: #cabinetPage's heading block (index.html:112) is a location tag,
        /// an h2 and a sentence, and #collectionSummary below it. The reading is pinned verbatim
        /// because these are the strings a player compares against the web build.
        /// </summary>
        [Test]
        public void OpenCabinet_MenuEntry_WritesThePageHeadingHintAndTwoPartCount()
        {
            view.OpenCabinet(Day1CabinetEntry.Menu, Cards(Day1CabinetEntry.Menu));

            Assert.That(view.CabinetEntry, Is.EqualTo(Day1CabinetEntry.Menu));
            Assert.That(view.CabinetTitleText.text, Is.EqualTo("茶柜"));
            Assert.That(view.CabinetLocationText.text, Is.Empty);
            Assert.That(
                view.CabinetHintText.text, Is.Empty);
            Assert.That(
                view.CabinetSummaryText.text, Is.EqualTo("普通配方 2 · 自制配方 1"),
                "renderMenuCabinet counts both lists (main_extended.js:379)");
        }

        /// <summary>
        /// ...and the backroom half, which is a different page with different words over the same
        /// cards: h3 茶柜配方, its own location tag, the room-hint sentence, and a chip that only
        /// counts the ordinary shelf (index.html:251-253, main_extended.js:1027).
        /// </summary>
        [Test]
        public void OpenCabinet_BackroomEntry_WritesTheSubpanelHeadingHintAndOrdinaryCount()
        {
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            Assert.That(view.CabinetEntry, Is.EqualTo(Day1CabinetEntry.Backroom));
            Assert.That(view.CabinetTitleText.text, Is.EqualTo("茶柜配方"));
            Assert.That(
                view.CabinetLocationText.text,
                Is.Empty);
            Assert.That(
                view.CabinetHintText.text,
                Is.Empty);
            Assert.That(view.CabinetSummaryText.text, Is.EqualTo("普通配方 2"));
        }

        /// <summary>
        /// Switching doors has to rewrite every one of those four nodes. The web cannot get this
        /// wrong - they are two different pages - which is exactly why the shared panel needs a
        /// case: a stale 茶柜 heading over the backroom's words is a bug this build invents.
        /// </summary>
        [Test]
        public void OpenCabinet_SwitchingEntry_RewritesEveryEntryDependentNode()
        {
            view.OpenCabinet(Day1CabinetEntry.Menu, Cards(Day1CabinetEntry.Menu));
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            Assert.That(view.CabinetTitleText.text, Is.EqualTo("茶柜配方"));
            Assert.That(
                view.CabinetLocationText.text,
                Is.Empty);
            Assert.That(
                view.CabinetHintText.text, Is.Empty);
            Assert.That(view.CabinetSummaryText.text, Is.EqualTo("普通配方 2"));
        }

        /// <summary>
        /// The hotspot's <em> is live even while the panel is shut: renderRecipes() runs from
        /// renderBackroomState (main.js:179, main_extended.js:1073) on every visit to the
        /// backroom, so the player reads "2 配方 · 1 自制" before ever clicking the door.
        /// </summary>
        [Test]
        public void UpdateCabinet_KeepsTheHotspotStatusCurrentWithoutOpeningThePanel()
        {
            view.UpdateCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            Assert.That(view.CabinetVisible, Is.False);
            Assert.That(view.CabinetHotspotStatusText.text, Is.EqualTo("2 配方 · 1 自制"));
        }

        /// <summary>
        /// Before a single brew, the shelf has the starter recipe and nothing of the player's
        /// own. The zero readings matter because the web writes them too (a fresh save lists one
        /// ordinary recipe and shows 0 自制), and "no record" must not read as "no shelf".
        /// </summary>
        [Test]
        public void UpdateCabinet_WithNoBrewYet_CountsOneOrdinaryAndNoCustom()
        {
            var cards = Day1Cabinet.Cards(
                content,
                catalog,
                Day1Fixtures.CreateReadyFlow().Snapshot,
                Day1CabinetEntry.Menu);

            view.UpdateCabinet(Day1CabinetEntry.Menu, cards);

            Assert.That(view.CabinetHotspotStatusText.text, Is.EqualTo("1 配方 · 0 自制"));
            Assert.That(cards.Select((card) => card.Title).ToArray(), Is.EqualTo(new[]
            {
                "薄荷龙井"
            }));
        }

        /// <summary>
        /// The entry button's own caption pair, from the web's hotspot markup (index.html:237):
        /// a bold name, a small description, and the live <em>. Unity has no hotspot row, so the
        /// three parts hang off one button - the form is the registered difference, the words are
        /// not ours to invent.
        /// </summary>
        [Test]
        public void BackroomEntry_CarriesTheHotspotsNameAndHint()
        {
            AssertLabel(view.BackroomCabinetButton, "茶柜");
            Assert.That(
                view.BackroomCabinetHintText.text, Is.Empty);
        }

        /// <summary>
        /// The menu card's caption is the longer one the web gives that door (index.html:102), and
        /// the two doors must not be merged into one shared sentence.
        /// </summary>
        [Test]
        public void MenuCabinetCard_CarriesItsOwnCaption()
        {
            AssertLabel(view.MenuCabinetButton, "茶柜");
            Assert.That(
                view.MenuCabinetHintText.text, Is.Empty);
        }

        /// <summary>
        /// The web's .menu-grid order is 剧情回顾, 茶柜, 设置 (index.html:101-103).
        ///
        /// Until Stage 10 this comment continued "This build ships two of the three cards (剧情回顾
        /// stays absent - row G2 needs Day 2-4 content)". That is corrected along with row G2
        /// itself: the Day 1 recap was always in day1.json, the card only lacked a page, and the
        /// page shipped with this batch, so all three of :101-103 are now on the plate and 茶柜 is
        /// the middle one for the reason this case already gave.
        ///
        /// The grid is the web's horizontal repeat(3,1fr) one (css-menu-grid.txt:11), so the middle
        /// card reads immediately LEFT of 设置 rather than above it. The first cut of this batch
        /// stacked the three vertically and compared them by yMax; that band could not hold three
        /// 104px rows, which is why the grid reflowed.
        ///
        /// What did not change is the scope of the measurement below. This is the cabinet's own
        /// contract and it reads the four nodes of the two cards it is about; the six-node census
        /// over all three cards, and the hero-box clearance that the third card forced, belong to
        /// Day1StoryRecapTests. Duplicating them here would put one layout fact in two places.
        /// </summary>
        [Test]
        public void MenuCards_CabinetSitsLeftOfSettingsInTheGridsOrder()
        {
            var parts = new[]
            {
                WorldRect((RectTransform)view.MenuCabinetButton.transform),
                WorldRect(view.MenuCabinetHintText.rectTransform),
                WorldRect((RectTransform)view.MenuSettingsButton.transform),
                WorldRect(SettingsCardHintRect())
            };

            for (var first = 0; first < parts.Length; first++)
            {
                for (var second = first + 1; second < parts.Length; second++)
                {
                    Assert.That(
                        OverlapArea(parts[first], parts[second]),
                        Is.EqualTo(0f),
                        "the two cards' four nodes overlap: " + first + " vs " + second);
                }
            }

            var cabinet = parts[0];
            var settings = parts[2];
            Assert.That(
                cabinet.xMax,
                Is.LessThan(settings.xMin),
                "茶柜 is the grid's middle column and 设置 the rightmost (index.html:102-103)");

            var plate = WorldRect(view.MenuPanel.GetComponent<RectTransform>());
            foreach (var part in parts)
            {
                Assert.That(
                    plate.Contains(new Vector2(part.xMin, part.yMin)) &&
                    plate.Contains(new Vector2(part.xMax, part.yMax)),
                    Is.True,
                    "a menu card node ran off the plate: " + part);
            }
        }

        /// <summary>
        /// The backroom's door is a new node in a page that already carries an input box, a save
        /// button and the journal page art (Day1View.Build: JournalInput, SaveJournal and JournalArt creation). It may not cover any of them:
        /// the web's hotspot row sits above the room panels precisely so nothing overlaps.
        /// </summary>
        [Test]
        public void BackroomEntry_LeavesTheJournalPageArtInputAndSaveButtonClear()
        {
            view.Render(Day1Fixtures.CreateBackroomFlow().Snapshot, content);

            var entry = WorldRect(view.BackroomCabinetButton.GetComponent<RectTransform>());
            var hint = WorldRect(view.BackroomCabinetHintText.rectTransform);
            var status = WorldRect(view.CabinetHotspotStatusText.rectTransform);
            var crowded = new[]
            {
                WorldRect(view.JournalArt.GetComponent<RectTransform>()),
                WorldRect(view.JournalInput.GetComponent<RectTransform>()),
                WorldRect(view.SaveJournalButton.GetComponent<RectTransform>())
            };

            foreach (var node in new[] { entry, hint, status })
            {
                foreach (var other in crowded)
                {
                    Assert.That(
                        OverlapArea(node, other),
                        Is.EqualTo(0f),
                        "a hotspot part landed on top of existing backroom content: " +
                        node + " vs " + other);
                }
            }
        }

        // ------------------------------------------------------------------------ the cards

        /// <summary>
        /// The list the panel draws, in the order the browser draws it: today's own cup first
        /// (the newest custom entry, main_extended.js:1024's descending sort), then the unlocked
        /// ordinary recipes in tea.json's array order (:1020's filter keeps it). This build has
        /// one day, so the sorted list is one card - but the position is still the claim.
        /// </summary>
        [Test]
        public void Cabinet_BuildsOneCardPerEntryWithTodayFirst()
        {
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            Assert.That(view.CabinetCards.Select(TitleOf).ToArray(), Is.EqualTo(new[]
            {
                "Day 1 · 白茶 · 桂花 · 今日搭配",
                "薄荷龙井",
                "桂花白茶"
            }));
        }

        /// <summary>
        /// The card body, node by node: h4 title, p desc, the two-part meta row and the effect
        /// chips (main_extended.js:996-1012). One Text per chip rather than one joined string,
        /// because the web's chips are separate <span>s the player reads as a row of tags.
        /// </summary>
        [Test]
        public void Card_MirrorsTheWebCardsNodeList()
        {
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            var card = view.CabinetCards[0];

            Assert.That(
                ChildText(card, "RecipeIngredient").text,
                Is.EqualTo("白茶 + 桂花"),
                "the ingredient line re-resolves both names by id (:1007), it is not the title");
            Assert.That(ChildText(card, "RecipeBrewMeta").text, Is.EqualTo("80℃ / 45s"));
            Assert.That(
                ChildText(card, "RecipeDesc").text,
                Is.EqualTo("第 1 日自行调配，80℃ 水温，浸泡 45 秒。未来茶饮，并非唐代茶法复原。"));
            Assert.That(EffectTexts(card), Is.EqualTo(new[]
            {
                "记忆 +50", "冷静 +24", "温暖 +33", "平衡 +15", "安慰 +8"
            }));
        }

        /// <summary>
        /// No card node may need more rendered lines than its box has room for.
        ///
        /// This case exists because the string-level assertions could not see the defect it
        /// catches. The Stage 7 PlayMode frame
        /// <c>tmp/day1-stage7-tea-cabinet-20260922-split-1/flow-shots/07b-cabinet-backroom.png</c>
        /// renders today's card as "Day 1 · 白茶 · 桂花 ·" with no 每日 marker and as a description
        /// that stops at "浸泡 30", while both Text components hold the full strings - which is why
        /// <c>Cabinet_BuildsOneCardPerEntryWithTodayFirst</c> and
        /// <c>Card_MirrorsTheWebCardsNodeList</c> were green on a shelf that was losing two thirds
        /// of its text. uGUI's default vertical overflow is Truncate, so the wrapped remainder is
        /// not drawn at all: nothing accumulates, nothing overlaps, the row simply reads shorter
        /// than the data says.
        ///
        /// It does NOT use <c>Text.preferredHeight</c>, and the first version of this case did, so
        /// the retraction is on the record. That version reported
        /// <c>editmode-truncation-red-r3-failures.txt</c>: RecipeTitle "Day 1 · 白茶 · 桂花 ·
        /// 今日搭配" needs 24px, one line, in a 28px box - while the frame draws that title up to the
        /// third separator and drops the rest, with the last ink at x 613 and the rect running to
        /// x 720. A tail that goes missing while the box still has room is a line break whose second
        /// line was truncated, not a clip, so the ruler was wrong. The calibration round
        /// <c>editmode-truncation-red-r5-failures.txt</c> measured the same nodes twice, once in the
        /// fixture's canvas-less arrangement and once with that root moved under a real Canvas and the
        /// layout force-rebuilt, and got <b>identical numbers both times</b> - so "the fixture never
        /// renders, that is why it lies" is retracted too. What is left is the size of the error:
        /// <c>preferredWidth</c> 317 against the 396px the frame lays out, roughly 0.8x, which is
        /// exactly enough to certify a two-line string as one line.
        ///
        /// The model below is therefore calibrated on the renderer's own output, from
        /// <c>tmp/day1-stage7-tea-cabinet-20260922/measure_render_metrics_stage7.py</c> against that
        /// frame: an ASCII character advances half the font size ("Day" inked 336..369 across three
        /// cells), any other code point advances a full one (白茶 inked 446..489 inside cells 444..492,
        /// and the middle dot's cell is 408..432, which is the measurement that says "·" is full width
        /// and the space is not), a line occupies 28px (description line tops at y 412 and y 438), and
        /// runs break at spaces with a run longer than the line broken per character - which is what
        /// puts "30" alone on the frame's second description line. Against the current 384px box that
        /// model reproduces both of the frame's verdicts: title 2 lines, description 3.
        ///
        /// Every offender is collected and reported in one failure, and the message prints the whole
        /// table - a ruler that stops at the first name is not a census. Attempts 1 and 2 of this
        /// case's red rounds
        /// (<c>editmode-truncation-red-failures.txt</c>, <c>editmode-truncation-red-r2-failures.txt</c>)
        /// each named exactly one node and left the rest unknown, which is what forced the table.
        ///
        /// What this case measures is <c>Day1Cabinet.Cards</c> fed from
        /// <c>Day1Fixtures.CreateBackroomFlow()</c>. That is the production card builder, but it is
        /// not the production snapshot: the PlayMode walkthrough's own today's record carries a
        /// different steep time (the frame reads 浸泡 30 where this fixture reads 浸泡 45), so a node
        /// that is one glyph from overflowing here can still overflow there. Green here is not a
        /// substitute for the frame.
        /// </summary>
        [Test]
        public void CardText_NoNodeNeedsMoreLinesThanItsBoxHasRoomFor()
        {
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));
            Canvas.ForceUpdateCanvases();

            var offenders = new List<string>();
            var fitTable = new List<string>();

            for (var cardIndex = 0; cardIndex < view.CabinetCards.Count; cardIndex++)
            {
                var card = view.CabinetCards[cardIndex];
                foreach (var text in card.GetComponentsInChildren<Text>(true))
                {
                    var box = text.rectTransform.rect;
                    var lines = WrappedLineCount(text.text, box.width, text.fontSize);
                    var needed = lines * RenderedLineHeightPx;
                    var line = "card " + cardIndex + "/" + text.gameObject.name
                        + " wraps to " + lines + " line(s) = " + needed + "px in a " + box.height
                        + "px box " + box.width + "px wide at " + text.fontSize + "px: " + text.text;
                    fitTable.Add(line);

                    if (needed > box.height + 0.01f)
                    {
                        offenders.Add(line + "   <-- dropped from the render");
                    }
                }
            }

            Assert.That(
                offenders,
                Is.Empty,
                string.Join(Environment.NewLine, offenders) + Environment.NewLine
                + "Offenders: " + offenders.Count + " of " + fitTable.Count + " nodes."
                + Environment.NewLine + "Full fit table:" + Environment.NewLine
                + string.Join(Environment.NewLine, fitTable));
        }

        /// <summary>
        /// Pixels one rendered line occupies. Measured, not declared: the frame's two description
        /// lines start at y 412 and y 438, and <c>Text.preferredHeight</c> - the one number it got
        /// right - divides its own 84px three-line answer by three.
        /// </summary>
        private const float RenderedLineHeightPx = 28f;

        /// <summary>
        /// How many lines <c>text</c> occupies in a box <c>width</c> px wide.
        /// </summary>
        private static int WrappedLineCount(string text, float width, int fontSize)
        {
            var lines = 1;
            var used = 0f;

            foreach (var token in EmptyIfNull(text).Split(' '))
            {
                var tokenWidth = RunWidth(token, fontSize);
                var separator = used > 0f ? fontSize / 2f : 0f;

                if (used + separator + tokenWidth <= width)
                {
                    used += separator + tokenWidth;
                    continue;
                }

                if (tokenWidth <= width)
                {
                    lines++;
                    used = tokenWidth;
                    continue;
                }

                // Longer than the whole line on its own, so the renderer breaks it per character.
                // It only has to move down first if the current line already carries something:
                // round r6 (editmode-truncation-red-r6-failures.txt) graded this model against the
                // frame and got card 2's description as 3 lines where the frame draws 2 whole ones,
                // because the unconditional ++ here double-counted a run that starts an empty line.
                if (used > 0f)
                {
                    lines++;
                }

                used = 0f;
                foreach (var character in token)
                {
                    var advance = Advance(character, fontSize);
                    if (used + advance > width)
                    {
                        lines++;
                        used = advance;
                    }
                    else
                    {
                        used += advance;
                    }
                }
            }

            return lines;
        }

        private static float RunWidth(string value, int fontSize)
        {
            var width = 0f;
            foreach (var character in value)
            {
                width += Advance(character, fontSize);
            }

            return width;
        }

        /// <summary>
        /// The advance the renderer gives one character: half the size for ASCII, the full size for
        /// anything else. Calibrated in the case's comment.
        /// </summary>
        private static float Advance(char character, int fontSize)
        {
            return character < '\u0080' ? fontSize / 2f : fontSize;
        }

        private static string EmptyIfNull(string value)
        {
            return value == null ? string.Empty : value;
        }

        /// <summary>
        /// §4-⑤ of the design note: the same tea base appears twice on the shelf with two
        /// different effect rows, because the ordinary card quotes tea.json's hand-written
        /// array and today's card quotes the pipeline. Nothing may "harmonise" them.
        /// </summary>
        [Test]
        public void Cards_EffectRowsComeFromTwoSourcesThatDoNotAgreeOnPurpose()
        {
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            var computed = EffectTexts(view.CabinetCards[0]);
            var handWritten = EffectTexts(view.CabinetCards[2]);

            Assert.That(
                handWritten, Is.EqualTo(new[] { "记忆 +50", "温暖 +30", "冷静 +20" }),
                "data/tea.json:239-243, verbatim");
            Assert.That(computed, Is.Not.EqualTo(handWritten));
            Assert.That(
                ChildText(view.CabinetCards[2], "RecipeBrewMeta").text,
                Is.EqualTo("已解锁"),
                "an ordinary recipe has no temperature field, so the web writes this instead (:1010)");
        }

        /// <summary>
        /// Re-opening the shelf must replace the row, not append to it: the web writes
        /// innerHTML, which cannot accumulate. This is the failure mode a rebuilt panel gets
        /// wrong on the second visit, and the second visit is the normal case (menu, back to
        /// the day, backroom, shelf again).
        /// </summary>
        [Test]
        public void OpenCabinet_Twice_RebuildsTheRowInsteadOfDoublingIt()
        {
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));
            view.CloseCabinet();
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            Assert.That(view.CabinetCards.Count, Is.EqualTo(3));
            Assert.That(
                view.CabinetCardRoot.transform.childCount,
                Is.EqualTo(3),
                "no card node may survive the rebuild");
        }

        /// <summary>
        /// An empty shelf is a state, not a crash: with no starter recipe and no brew the panel
        /// still opens and reads zero. The web renders an empty .recipe-list the same way.
        /// </summary>
        [Test]
        public void OpenCabinet_WithNoCardsAtAll_OpensWithAnEmptyRowAndZeroCounts()
        {
            view.OpenCabinet(Day1CabinetEntry.Menu, new RecipeCardViewData[0]);

            Assert.That(view.CabinetVisible, Is.True);
            Assert.That(view.CabinetCards, Is.Empty);
            Assert.That(view.CabinetSummaryText.text, Is.EqualTo("普通配方 0 · 自制配方 0"));
        }

        /// <summary>
        /// A card whose chips all round away is reachable - the filter is per attribute, not per
        /// card - and it must draw a title and no chip nodes rather than an empty string row.
        /// </summary>
        [Test]
        public void Card_WithNoEffects_DrawsNoChipNodes()
        {
            view.OpenCabinet(Day1CabinetEntry.Menu, new[]
            {
                Card("无香之茶", Day1RecipeCardKind.Ordinary, effects: new string[0])
            });

            Assert.That(view.CabinetCards.Count, Is.EqualTo(1));
            Assert.That(EffectTexts(view.CabinetCards[0]), Is.Empty);
            Assert.That(ChildText(view.CabinetCards[0], "RecipeTitle").text, Is.EqualTo("无香之茶"));
        }

        /// <summary>
        /// 今日搭配 is the backroom's marker and nothing else (main.js:176 passes the daily flag
        /// only from renderRecipes, and only for Number(day) === state.day). The suffix is the
        /// view's own doing from the flag the presenter sets, which is why the flag and the
        /// string are pinned on opposite sides of this file.
        /// </summary>
        [Test]
        public void CardTitle_AppendsTheDailySuffixOnlyForTodaysCard()
        {
            view.OpenCabinet(Day1CabinetEntry.Backroom, new[]
            {
                Card("Day 1 · 白茶 · 桂花", Day1RecipeCardKind.Custom, isToday: true),
                Card("Day 1 · 桂花乌龙", Day1RecipeCardKind.Custom)
            });

            Assert.That(
                ChildText(view.CabinetCards[0], "RecipeTitle").text,
                Is.EqualTo("Day 1 · 白茶 · 桂花 · 今日搭配"));
            Assert.That(
                ChildText(view.CabinetCards[1], "RecipeTitle").text,
                Is.EqualTo("Day 1 · 桂花乌龙"));
        }

        // --------------------------------------------------------------------------- the art

        /// <summary>
        /// The card picture resolves through the same injected-array mechanism as the tea icons,
        /// keyed by the image path from the data verbatim. Two distinct sprites, because the
        /// claim worth testing is that the right one lands on the right card.
        /// </summary>
        [Test]
        public void CardArt_TakesTheSpriteInjectedForItsOwnImagePath()
        {
            var recipeSprite = CreateTempSprite();
            var baseSprite = CreateTempSprite();
            WireCabinetArt(
                new[]
                {
                    "assets/tea/recipe-osmanthus-white.png",
                    "assets/tea/base-white.png"
                },
                new[] { recipeSprite, baseSprite });

            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            Assert.That(ArtOf(view.CabinetCards[0]).sprite, Is.SameAs(baseSprite));
            Assert.That(ArtOf(view.CabinetCards[2]).sprite, Is.SameAs(recipeSprite));
        }

        /// <summary>
        /// The custom card has no image of its own, and the web falls back to the base's icon
        /// (`art = recipe.image ? recipe : (base || addon)`, main_extended.js:1008) - so the
        /// player's own cup is drawn with the same leaf picture the brewing panel button uses.
        /// That resolution is the presenter's job, and this is where it is pinned.
        /// </summary>
        [Test]
        public void Cards_CustomArtPathFallsBackToTheBaseIconAndItsAlt()
        {
            var cards = Cards(Day1CabinetEntry.Backroom);

            Assert.That(cards[0].ImagePath, Is.EqualTo("assets/tea/base-white.png"));
            Assert.That(cards[0].ImageAlt, Is.EqualTo("白茶茶叶图标"), "data/tea.json:52-53");
            Assert.That(
                cards[2].ImagePath, Is.EqualTo("assets/tea/recipe-osmanthus-white.png"));
            Assert.That(cards[2].ImageAlt, Is.EqualTo("桂花白茶成品茶"), "data/tea.json:238");
        }

        /// <summary>
        /// A scene built before this stage has no sprites wired, and the picture is then an empty
        /// box - the degradation rows B4/B16 already chose for the other two figures. The node
        /// still exists because the data asked for a picture; only the wiring is missing.
        /// </summary>
        [Test]
        public void CardArt_NodeSurvivesUnwiredArtWithNoSprite()
        {
            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            foreach (var card in view.CabinetCards)
            {
                var art = ArtOf(card);
                Assert.That(art, Is.Not.Null, "the data says a picture belongs here");
                Assert.That(art.sprite, Is.Null);
                Assert.That(art.raycastTarget, Is.False, "a figure is not a button");
            }
        }

        /// <summary>
        /// The figure nodes are called RecipeArt, not ArtIcon: Day1ViewTests' icon census counts
        /// ArtIcon nodes and expects exactly the eleven button icons (those sprites are injected
        /// there, and AddButtonIcon builds nothing without one, Day1View.AddButtonIcon null button/sprite guard), so card
        /// art joining that name would silently turn "does the icon cover its label" into a check
        /// of a different population. Measured as a delta because this fixture wires no icons.
        /// </summary>
        [Test]
        public void CardArt_AddsNoNodeToTheButtonIconCensus()
        {
            var iconsBefore = IconCount();

            view.OpenCabinet(Day1CabinetEntry.Backroom, Cards(Day1CabinetEntry.Backroom));

            Assert.That(IconCount(), Is.EqualTo(iconsBefore));
            Assert.That(
                CountNamed(ImagesUnderView(), "RecipeArt"),
                Is.EqualTo(3));
        }

        // ------------------------------------------------------ the presenter's other claims

        /// <summary>
        /// A card that exists in the data but has nothing to point at must not be invented: with
        /// no record on the snapshot, the shelf is the unlocked list alone, so a 自制 count of
        /// zero means a zero-length custom section rather than a placeholder card.
        /// </summary>
        [Test]
        public void Cards_WithNoRecord_HaveNoCustomEntryAtAll()
        {
            var cards = Day1Cabinet.Cards(
                content,
                catalog,
                Day1Fixtures.CreateReadyFlow().Snapshot,
                Day1CabinetEntry.Backroom);

            Assert.That(
                cards.Select((card) => card.Kind).ToArray(),
                Is.EqualTo(new[] { Day1RecipeCardKind.Ordinary }),
                "one starter recipe and no custom card, until a graded brew leaves a record");
        }

        /// <summary>
        /// The Day prefix belongs to both doors - renderMenuCabinet (:378) and renderRecipes
        /// (:1024) both map through `Day ${day} · ${recipe.name}` - so only the 自制 count and
        /// the daily suffix differ between them. Pinned here because the two call sites are easy
        /// to merge into one by whoever tidies this next.
        /// </summary>
        [Test]
        public void Cards_MenuEntry_KeepsTheDayPrefixAndDropsOnlyTheDailyMarker()
        {
            var menu = Day1Cabinet.Cards(
                content, catalog, Day1Fixtures.CreateFeedbackSnapshot(), Day1CabinetEntry.Menu);
            var backroom = Day1Cabinet.Cards(
                content,
                catalog,
                Day1Fixtures.CreateFeedbackSnapshot(),
                Day1CabinetEntry.Backroom);

            Assert.That(menu[0].Title, Is.EqualTo("Day 1 · 白茶 · 桂花"));
            Assert.That(menu[0].IsToday, Is.False);
            Assert.That(backroom[0].Title, Is.EqualTo("Day 1 · 白茶 · 桂花"));
            Assert.That(backroom[0].IsToday, Is.True);
        }

        /// <summary>
        /// The counts the entry strings are built from are derived from the same list the panel
        /// draws, so a card that is present is a card that is counted - the web's two independent
        /// `length` reads (:379, :1026) cannot drift from its markup and neither may these.
        /// </summary>
        [Test]
        public void Cards_CountsFollowFromTheCardListNotFromASecondWalk()
        {
            var cards = Cards(Day1CabinetEntry.Backroom);

            Assert.That(
                cards.Count(card => card.Kind == Day1RecipeCardKind.Custom), Is.EqualTo(1));
            Assert.That(
                cards.Count(card => card.Kind == Day1RecipeCardKind.Ordinary), Is.EqualTo(2));
        }

        // ------------------------------------------------------------------------- helpers

        private IReadOnlyList<RecipeCardViewData> Cards(Day1CabinetEntry entry)
        {
            return Day1Cabinet.Cards(
                content,
                catalog,
                entry == Day1CabinetEntry.Backroom
                    ? Day1Fixtures.CreateBackroomFlow().Snapshot
                    : Day1Fixtures.CreateFeedbackSnapshot(),
                entry);
        }

        private static RecipeCardViewData Card(
            string title,
            Day1RecipeCardKind kind,
            bool isToday = false,
            string imagePath = null,
            string[] effects = null)
        {
            return new RecipeCardViewData
            {
                Title = title,
                Kind = kind,
                IsToday = isToday,
                ImagePath = imagePath,
                ImageAlt = title + "配方图",
                Description = "desc",
                IngredientText = "白茶 + 桂花",
                BrewMeta = "已解锁",
                Effects = effects ?? new[] { "记忆 +50" }
            };
        }

        private void WireCabinetArt(string[] paths, Sprite[] sprites)
        {
            var serialized = new SerializedObject(view);
            var pathArray = serialized.FindProperty("cabinetArtPaths");
            var spriteArray = serialized.FindProperty("cabinetArtSprites");
            Assert.That(
                pathArray,
                Is.Not.Null,
                "precondition: the cabinet art is injected as a path/sprite pair array");
            pathArray.arraySize = paths.Length;
            spriteArray.arraySize = sprites.Length;
            for (var index = 0; index < paths.Length; index++)
            {
                pathArray.GetArrayElementAtIndex(index).stringValue = paths[index];
                spriteArray.GetArrayElementAtIndex(index).objectReferenceValue = sprites[index];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            // No ApplyArt() call here on purpose: card nodes only exist once the panel has been
            // rendered, and in the real scene the same is true (the builder writes the arrays,
            // ApplyArt runs at Create, the shelf is drawn later). So the lookup has to happen
            // where a card is built, which is what this test then observes.
        }

        /// <summary>
        /// Walk the root the view actually lives under, not the canvas it was created on:
        /// SetUp reparents the view onto the 1920x1080 design space (line 70), so a census of
        /// <c>canvasObject</c> would read zero for every name and still pass its own
        /// before/after comparison. Attempt r2 of this round is the proof - it reported
        /// "Expected: 3 But was: 0" for a row that was demonstrably built, because nothing under
        /// the canvas belonged to the view any more.
        /// </summary>
        private Image[] ImagesUnderView()
        {
            var images = view.transform.GetComponentsInChildren<Image>(true);

            // Precondition against the vacuous census, in both directions: the walk reaches the
            // panels the view itself built, so a zero further down means "this node is absent"
            // rather than "this walk is looking at the wrong tree".
            Assert.That(
                images,
                Is.Not.Empty,
                "precondition: the census root must contain the view's own nodes");
            Assert.That(
                CountNamed(images, "CabinetPanel"),
                Is.EqualTo(1),
                "precondition: the shelf panel must be reachable from the census root");

            return images;
        }

        private static int CountNamed(Image[] images, string name)
        {
            return images.Count(image => image.gameObject.name == name);
        }

        private int IconCount()
        {
            return CountNamed(ImagesUnderView(), "ArtIcon");
        }

        private static string TitleOf(GameObject card)
        {
            return ChildText(card, "RecipeTitle").text;
        }

        private static string[] EffectTexts(GameObject card)
        {
            return card.GetComponentsInChildren<Text>(true)
                .Where(text => text.gameObject.name == "RecipeEffectChip")
                .Select(text => text.text)
                .ToArray();
        }

        private static Text ChildText(GameObject root, string name)
        {
            var child = root.GetComponentsInChildren<Text>(true)
                .FirstOrDefault(text => text.gameObject.name == name);
            Assert.That(child, Is.Not.Null, root.name + " has no " + name + " text node");
            return child;
        }

        private static Image ArtOf(GameObject card)
        {
            var art = card.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(image => image.gameObject.name == "RecipeArt");
            return art;
        }

        /// <summary>
        /// The 设置 card's caption is the one menu node the view does not expose (it has always
        /// been static text, built at Day1View.Build: MenuSettingsCardHint creation), so the overlap census above reaches
        /// it by the name it is built under instead of widening the view's public surface.
        /// </summary>
        private RectTransform SettingsCardHintRect()
        {
            var hint = view.MenuPanel.transform.Find("MenuSettingsCardHint");
            Assert.That(
                hint,
                Is.Not.Null,
                "precondition: the settings card keeps its caption node name when it moves down");
            return (RectTransform)hint;
        }

        private static Rect WorldRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static float OverlapArea(Rect first, Rect second)
        {
            var width = Mathf.Min(first.xMax, second.xMax) - Mathf.Max(first.xMin, second.xMin);
            var height = Mathf.Min(first.yMax, second.yMax) - Mathf.Max(first.yMin, second.yMin);
            return width > 0f && height > 0f ? width * height : 0f;
        }

        private static void AssertLabel(Button button, string expected)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(
                button.GetComponentInChildren<Text>().text, Is.EqualTo(expected));
        }

        private Sprite CreateTempSprite()
        {
            var texture = new Texture2D(8, 8);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, 8f, 8f),
                new Vector2(0.5f, 0.5f),
                32f);
            tempObjects.Add(texture);
            tempObjects.Add(sprite);
            return sprite;
        }
    }
}
