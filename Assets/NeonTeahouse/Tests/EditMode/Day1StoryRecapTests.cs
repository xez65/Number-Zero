// Stage 10, matrix row G2 (剧情回顾) under the scope ruling "只做 Day 1 一行".
//
// The web builds this page out of four entries and unlocks each one by its own day's grade
// (main_extended.js:369-374, `completed = state.day > entry.day || !!state.dayGrades[...]`). This
// build has one day, one grade, and - per the ruling this batch works to - one row. So the row
// that ships is Day 1's, and the three that do not are a registered boundary in the same family
// as G7's "多日交接超范围", not an oversight.
//
// What the batch can actually be honest about, and what these cases pin:
//   - the unlock rule, reduced to the one-day build (grade truthiness, C included, exactly the
//     reading Day1Cabinet.cs:96-103 already documents for the recipe unlock);
//   - the web's own locked/unlocked text pair, quoted verbatim, including the detail that a LOCKED
//     row still shows its title and swaps only the paragraph and the clue line (:372);
//   - the menu's third card landing in the grid's FIRST slot (index.html:101-103), which is why
//     this batch moves 茶柜 and 设置 down one 104px pitch instead of appending below them;
//   - the layering, exclusivity and self-closing invariants the web gets from setApplicationView
//     unmounting the other pages (:342-359) and this build has to write down;
//   - the dimming, which is the only visual difference the web gives a locked row
//     (.story-entry{opacity:.55} at index.html:71) and which lands as a CanvasGroup because uGUI
//     has no per-card opacity on a Graphic.
//
// The two halves stay separated the way Stage 7 left them: Day1StoryRecap.Rows is pure over
// content + snapshot, and Day1View.OpenStoryRecap only ever lays out what it returns.
using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1StoryRecapTests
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
            content = Day1ContentLoader.Load(
                TestFiles.Read(Day1Fixtures.CanonicalContentPath));
            catalog = TeaCatalog.Load(TestFiles.Read(CatalogPath));

            canvasObject = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            view = Day1View.Create(canvasObject.transform);

            // Day1CabinetViewTests' convention: with the view under a 1920x1080 root and no
            // CanvasScaler in the way, world units equal reference layout units one to one, so
            // "does this card run into the hero box" is a measurement rather than a restatement.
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

        // ------------------------------------------------------------ the data side

        /// <summary>
        /// STORY_RECAP (:36-41) walks STORY_DAYS, and STORY_DAYS has four entries because the web
        /// is a four-day game. This build has one day of content, so the honest reading of the same
        /// builder is one row - not four with three of them invented.
        /// </summary>
        [Test]
        public void Rows_ReturnsTheOneDayThisSliceActuallyHas()
        {
            var rows = Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateReadyFlow().Snapshot);

            Assert.That(rows, Is.Not.Null);
            Assert.That(rows.Count, Is.EqualTo(1));
            Assert.That(rows[0].Day, Is.EqualTo(1),
                "the row carries Day1Flow.cs:56's own day number; it is internal, so the " +
                "fixture states it literally");
        }

        /// <summary>
        /// Before the cup is poured there is nothing to recall, and the web says so with two fixed
        /// strings (:372) while still printing the entry's own <c>recapTitle</c> - the title is not
        /// a spoiler the data withholds, it is the row's heading in both states. Quoted verbatim:
        /// a paraphrase here is the same class of error the 7.16 audit caught in the thesis.
        /// </summary>
        [Test]
        public void Rows_WhileTheDayIsUngraded_HidesTheRecapButNotItsTitle()
        {
            var snapshot = Day1Fixtures.CreateReadyFlow().Snapshot;
            Assert.That(snapshot.Grade, Is.Null.Or.Empty, "precondition: nothing graded yet");

            var row = Day1StoryRecap.Rows(content, snapshot).Single();

            Assert.That(row.Completed, Is.False);
            Assert.That(row.Title, Is.EqualTo(content.backroom.recapTitle));
            Assert.That(
                row.Body,
                Is.EqualTo("这一晚尚未被点亮。继续营业后，新的记录会出现在这里。"));
            Assert.That(row.Clue, Is.EqualTo("尚无记录"));
        }

        /// <summary>
        /// ...and once the day is graded the row is the day's own three backroom fields. These are
        /// the values <c>day1.json</c> already carried before this batch (recap-fields.txt proves
        /// they match story.js:195-197 character for character), which is the whole reason G2 was
        /// blocked on a view and not on content.
        /// </summary>
        [Test]
        public void Rows_OnceTheDayIsGraded_PrintsTheRecapAndTheClueVerbatim()
        {
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();
            Assert.That(snapshot.Grade, Is.Not.Null.And.Not.Empty,
                "precondition: the fixture's brew graded the day");

            var row = Day1StoryRecap.Rows(content, snapshot).Single();

            Assert.That(row.Completed, Is.True);
            Assert.That(row.Title, Is.EqualTo("慈恩寺的异稿"));
            Assert.That(row.Body, Is.EqualTo(content.backroom.recap));
            Assert.That(row.Clue, Is.EqualTo(content.backroom.clue));
            Assert.That(
                row.Body,
                Does.Contain("长崎素世"),
                "the recap text has to be the content file's own sentence, not a summary of it");
        }

        /// <summary>
        /// :371 tests <c>!!state.dayGrades[day]</c>, which is truthiness rather than a pass mark -
        /// a finished-and-failed day is still a remembered night. TeaEvaluatorTests:39-43 establishes
        /// this exact selection grades C, so the brew below is the only way to ask the question
        /// without inventing a snapshot the flow could never produce.
        /// </summary>
        [Test]
        public void Rows_AGradeOfCUnlocksTheRowBecauseTheWebChecksForAGradeNotAPass()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            ReachBrewing(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Brew(
                    new TeaSelection("longjing", "honey", 81, 58))).Accepted, Is.True);
            Assert.That(flow.Snapshot.Grade, Is.EqualTo("C"),
                "precondition: this selection is the evaluator's own C case");

            var row = Day1StoryRecap.Rows(content, flow.Snapshot).Single();

            Assert.That(row.Completed, Is.True);
            Assert.That(row.Body, Is.EqualTo(content.backroom.recap));
        }

        /// <summary>
        /// Day1RecipeRecordTests:348-358's walk, copied rather than shared: the flow only accepts
        /// 开始泡茶 once the observation and the conversation choice are behind it, so a one-line
        /// OpenBrewing from Ready would be rejected and the case would fail for the wrong reason.
        /// </summary>
        private static void ReachBrewing(Day1Flow flow)
        {
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
        }

        [Test]
        public void Rows_ThrowsOnMissingContent()
        {
            Assert.That(
                () => Day1StoryRecap.Rows(null, Day1Fixtures.CreateReadyFlow().Snapshot),
                Throws.TypeOf<ArgumentNullException>());
        }

        // --------------------------------------------------------- the menu's third card

        /// <summary>
        /// The card that G2's absence has been explained by since Stage 6 ships with behaviour
        /// behind it now, so the .menu-grid has all three of index.html:101-103 and in that order:
        /// 剧情回顾, 茶柜, 设置. Sibling order is creation order in uGUI, and the grid is the web's
        /// horizontal repeat(3,1fr) one, so the reading order is left to right (css-menu-grid.txt:11)
        /// - both are asserted, because a card that exists but reads last is still wrong.
        /// </summary>
        [Test]
        public void MenuGrid_CarriesThreeCardsInTheWebsOrder()
        {
            AssertLabel(view.MenuStoryButton, Day1View.StoryEntryLabel);
            AssertLabel(view.MenuCabinetButton, Day1View.CabinetEntryLabel);
            AssertLabel(view.MenuSettingsButton, Day1View.SettingsTitle);
            Assert.That(
                view.MenuStoryHintText.text, Is.Empty);

            var storyIndex = view.MenuStoryButton.transform.GetSiblingIndex();
            var cabinetIndex = view.MenuCabinetButton.transform.GetSiblingIndex();
            var settingsIndex = view.MenuSettingsButton.transform.GetSiblingIndex();
            Assert.That(storyIndex, Is.LessThan(cabinetIndex));
            Assert.That(cabinetIndex, Is.LessThan(settingsIndex));

            var parts = new[]
            {
                WorldRect((RectTransform)view.MenuStoryButton.transform),
                WorldRect(view.MenuStoryHintText.rectTransform),
                WorldRect((RectTransform)view.MenuCabinetButton.transform),
                WorldRect(view.MenuCabinetHintText.rectTransform),
                WorldRect((RectTransform)view.MenuSettingsButton.transform),
                WorldRect(SettingsCardHintRect()),
            };

            for (var first = 0; first < parts.Length; first++)
            {
                for (var second = first + 1; second < parts.Length; second++)
                {
                    Assert.That(
                        OverlapArea(parts[first], parts[second]),
                        Is.EqualTo(0f),
                        "the three cards' six nodes overlap: " + first + " vs " + second);
                }
            }

            // Reading order in the horizontal grid is left to right. The first cut of this batch
            // stacked the three vertically and asserted the same order with yMax comparisons
            // (parts[0].yMax > parts[2].yMax > parts[4].yMax); that band held only ~158px between the
            // hero box and the day's AdvanceButton and forced 设置 into it, which is why the grid is
            // three columns now. 剧情回顾's column is leftmost and 设置's the rightmost.
            Assert.That(parts[0].xMax, Is.LessThan(parts[2].xMin));
            Assert.That(parts[2].xMax, Is.LessThan(parts[4].xMin));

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
        /// The measurement that keeps this batch's layout honest, and the one a future reader will be
        /// tempted to "simplify" back: Stretch() takes its second argument as a BOTTOM inset
        /// (Day1View.Stretch(RectTransform rect, float left, float bottom, float right, float top): bottom is the second inset), so MenuHeroPanel's box runs down to y=670 of the reference
        /// frame - canvas-local y -130. The grid's single button row sits at top-inset 700, i.e. a
        /// top edge of canvas-local y -160, which is 30px clear of that hero bottom. This case fails
        /// first if the hero box is ever grown downward or the row creeps up into it; the horizontal
        /// columns cannot rescue a card that has been moved back into the hero, which is the whole
        /// point of measuring the gap rather than restating the inset.
        /// </summary>
        [Test]
        public void MenuGrid_TopCard_StaysClearOfTheHeroBox()
        {
            var hero = FindNamed(view.transform, "MenuHeroPanel");
            var heroRect = WorldRect((RectTransform)hero);

            Assert.That(
                OverlapArea(
                    heroRect,
                    WorldRect((RectTransform)view.MenuStoryButton.transform)),
                Is.EqualTo(0f),
                "the grid's first card is drawn inside the hero panel's box");
            Assert.That(
                OverlapArea(heroRect, WorldRect(view.MenuStoryHintText.rectTransform)),
                Is.EqualTo(0f));

            // The web's own stack: hero 470px min-height, then the grid (index.html:71 .menu-hero /
            // .menu-grid). Nothing here has to match those heights; only the two claims above are
            // load-bearing.
            Assert.That(
                WorldRect((RectTransform)view.MenuSettingsButton.transform).yMin,
                Is.GreaterThan(-540f),
                "the last card has to stay inside the 1080 frame the plate spans");
        }

        /// <summary>
        /// Same report-only shape as the cabinet's doors (:1243 is a page switch and nothing else):
        /// the rows need the content and the live snapshot, so the view may not decide them.
        /// </summary>
        [Test]
        public void MenuStoryCard_ReportsAnOpenRequestWithoutOpeningThePage()
        {
            var raised = 0;
            var flow = 0;
            view.StoryOpenRequested += () => raised++;
            view.CommandRequested += command => flow++;

            view.MenuStoryButton.onClick.Invoke();

            Assert.That(raised, Is.EqualTo(1));
            Assert.That(flow, Is.EqualTo(0), "the recap is not a phase and dispatches no command");
            Assert.That(view.StoryVisible, Is.False);
        }

        // ------------------------------------------------------------- the page itself

        /// <summary>
        /// #storyPage ships with the hidden attribute (index.html:107) and only openMenuPage brings
        /// it up, so the node exists before anyone reaches it and is not on screen.
        /// </summary>
        [Test]
        public void Build_CreatesTheStoryPageClosedAndEmpty()
        {
            Assert.That(view.StoryPanel, Is.Not.Null);
            Assert.That(view.StoryVisible, Is.False);
            Assert.That(view.StoryRows, Is.Empty);
        }

        /// <summary>
        /// #storyPage and #cabinetPage are the same class in the web (both <c>section.app-page.panel</c>,
        /// index.html:107 and :111), so they are the same size class here: the shelf's modal box,
        /// opaque, eating clicks, for the same reason the shelf is (Day1CabinetViewTests:112-123).
        /// </summary>
        [Test]
        public void StoryPage_IsAnOpaqueModalBoxWithTheShelfsInsets()
        {
            var image = view.StoryPanel.GetComponent<Image>();
            var rect = view.StoryPanel.GetComponent<RectTransform>();

            Assert.That(image.color.a, Is.EqualTo(1f));
            Assert.That(image.raycastTarget, Is.True);
            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(rect.offsetMin, Is.EqualTo(new Vector2(300f, 120f)));
            Assert.That(rect.offsetMax, Is.EqualTo(new Vector2(-300f, -120f)));
        }

        /// <summary>
        /// Layering: after the shelf (it can cover the shelf, which is what makes the pair's
        /// exclusivity readable rather than a race), before the settings page and the toast - the
        /// same three-way claim Stage 7 had to move a whole panel to satisfy.
        /// </summary>
        [Test]
        public void StoryPage_SitsInFrontOfTheShelfAndBehindSettingsAndNotice()
        {
            var storyIndex = view.StoryPanel.transform.GetSiblingIndex();

            Assert.That(
                storyIndex,
                Is.GreaterThan(view.CabinetPanel.transform.GetSiblingIndex()));
            Assert.That(
                storyIndex,
                Is.GreaterThan(view.MenuPanel.transform.GetSiblingIndex()),
                "the page is reached from the menu, so the menu plate may not cover it");
            Assert.That(
                storyIndex,
                Is.LessThan(view.SettingsPanel.transform.GetSiblingIndex()));
            Assert.That(
                storyIndex,
                Is.LessThan(view.NoticePanel.transform.GetSiblingIndex()));
        }

        /// <summary>
        /// The header is #storyPage's .app-page-heading verbatim, and the rows are exactly what the
        /// presenter resolved - the view adds nothing to a row's text but the web's own markup
        /// choices, which for this page is none (unlike the shelf's 每日 marker).
        /// </summary>
        [Test]
        public void OpenStoryRecap_LaysOutExactlyTheRowsThePresenterResolved()
        {
            var rows = Day1StoryRecap.Rows(content, Day1Fixtures.CreateFeedbackSnapshot());

            view.OpenStoryRecap(rows);

            Assert.That(view.StoryVisible, Is.True);
            Assert.That(view.StoryLocationText.text, Is.Empty);
            Assert.That(view.StoryTitleText.text, Is.EqualTo("剧情回顾"));
            Assert.That(
                view.StoryHintText.text, Is.Empty);
            Assert.That(view.StoryRows.Count, Is.EqualTo(1));

            var row = view.StoryRows[0];
            Assert.That(ChildText(row, "StoryEntryDay").text, Is.EqualTo("第 1 日"));
            Assert.That(
                ChildText(row, "StoryEntryTitle").text, Is.EqualTo(rows[0].Title));
            Assert.That(ChildText(row, "StoryEntryBody").text, Is.EqualTo(rows[0].Body));
            Assert.That(ChildText(row, "StoryEntryClue").text, Is.EqualTo(rows[0].Clue));
        }

        /// <summary>
        /// The web gives a locked row one visual difference and one only
        /// (.story-entry{opacity:.55} vs .story-entry.completed{opacity:1}, index.html:71); the
        /// border colour is 观感债, in the same family as the shelf card's border
        /// (Day1View.BuildCabinetCard recipe-card border-debt comment). CanvasGroup is the uGUI primitive that dims a whole
        /// subtree, so that is what carries it - and it is assertable, which a shader is not.
        /// </summary>
        [Test]
        public void StoryRow_DimsWhileLockedAndBrightensWhenCompleted()
        {
            view.OpenStoryRecap(Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateReadyFlow().Snapshot));
            var locked = view.StoryRows[0].GetComponent<CanvasGroup>();
            Assert.That(locked, Is.Not.Null, "the row carries no CanvasGroup to dim it with");
            Assert.That(locked.alpha, Is.EqualTo(0.55f).Within(0.001f));

            view.OpenStoryRecap(Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateFeedbackSnapshot()));
            var completed = view.StoryRows[0].GetComponent<CanvasGroup>();
            Assert.That(completed.alpha, Is.EqualTo(1f).Within(0.001f));
        }

        /// <summary>
        /// openMenuPage() calls renderStoryRecap() on every visit (:384), so the page is rebuilt
        /// from the current state rather than kept in sync. This build's player brews, then comes
        /// back to the menu: the second open has to show the graded row even though the first one
        /// showed the locked text, and the row count has to stay one rather than grow.
        /// </summary>
        [Test]
        public void OpenStoryRecap_RepaintsFromTheRowsItIsGivenOnEveryOpen()
        {
            view.OpenStoryRecap(Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateReadyFlow().Snapshot));
            var lockedBody = ChildText(view.StoryRows[0], "StoryEntryBody").text;

            view.OpenStoryRecap(Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateFeedbackSnapshot()));

            Assert.That(lockedBody, Is.EqualTo(Day1StoryRecap.LockedBodyText),
                "precondition: the first open really did show the locked sentence");
            Assert.That(view.StoryRows.Count, Is.EqualTo(1));
            Assert.That(
                ChildText(view.StoryRows[0], "StoryEntryBody").text,
                Is.EqualTo(content.backroom.recap));
        }

        /// <summary>
        /// setApplicationView (:342-359) makes the four menu pages mutually exclusive by unmounting
        /// the others; this build has to say it, because both pages are covers stacked in one plate
        /// and a shelf left under the recap page would lose its 返回 behind the recap's own body.
        /// </summary>
        [Test]
        public void TheTwoMenuPages_ExcludeEachOtherTheWayTheWebsViewSwitchDoes()
        {
            var rows = Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateFeedbackSnapshot());

            view.OpenCabinet(Day1CabinetEntry.Menu, MenuCards());
            Assert.That(view.CabinetVisible, Is.True);

            view.OpenStoryRecap(rows);
            Assert.That(view.StoryVisible, Is.True);
            Assert.That(view.CabinetVisible, Is.False,
                "the recap page opened over the shelf and left it running underneath");

            view.OpenCabinet(Day1CabinetEntry.Menu, MenuCards());
            Assert.That(view.StoryVisible, Is.False,
                "the shelf opened over the recap page and left it running underneath");
        }

        /// <summary>
        /// The page's own exit is local, like the shelf's (Day1View.WireCabinetControls cabinetBackButton listener: CloseCabinet before CabinetCloseRequested): leaving must not
        /// depend on a round trip that could fail. Behind it the menu plate has to still be there,
        /// because that is where 返回主菜单 says the player is going.
        /// </summary>
        [Test]
        public void StoryBackButton_ClosesOnlyTheStoryPageAndLeavesTheMenuUp()
        {
            var raised = 0;
            view.StoryCloseRequested += () => raised++;

            view.OpenStoryRecap(Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateFeedbackSnapshot()));
            Assert.That(view.MenuVisible, Is.True);

            view.StoryBackButton.onClick.Invoke();

            Assert.That(view.StoryVisible, Is.False);
            Assert.That(view.MenuVisible, Is.True);
            Assert.That(raised, Is.EqualTo(1),
                "the close still reports, the way the shelf's does, even though nothing subscribes");
        }

        /// <summary>
        /// The one-panel-shape invariant the shelf checks on every render
        /// (CloseCabinetIfItsEntryLeft, Day1View.cs): a page may stay up only while the
        /// page it was reached from is still on screen. Nothing presses anything here, so the close
        /// is silent and raises no event.
        /// </summary>
        [Test]
        public void StoryPage_ClosesWithTheMenuPlateItWasOpenedFrom()
        {
            view.OpenStoryRecap(Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateFeedbackSnapshot()));
            Assert.That(view.StoryVisible, Is.True);

            view.CloseMenu();
            var closeReports = 0;
            view.StoryCloseRequested += () => closeReports++;

            view.Render(Day1Fixtures.CreateReadyFlow().Snapshot, content);

            Assert.That(view.StoryVisible, Is.False);
            Assert.That(closeReports, Is.EqualTo(0), "nobody pressed the back button");
        }

        /// <summary>
        /// And the guard is a guard, not a hide: a page that is up while its entry is still on
        /// screen survives every render after that.
        /// </summary>
        [Test]
        public void StoryPage_StaysUpWhileTheMenuPlateIsStillOnScreen()
        {
            view.OpenStoryRecap(Day1StoryRecap.Rows(
                content, Day1Fixtures.CreateFeedbackSnapshot()));

            for (var index = 0; index < 3; index++)
            {
                view.Render(Day1Fixtures.CreateReadyFlow().Snapshot, content);
            }

            Assert.That(view.StoryVisible, Is.True);
            Assert.That(view.StoryRows.Count, Is.EqualTo(1));
        }

        /// <summary>
        /// A row the presenter could not fill must not print "null": the shelf's cards go through
        /// OrEmpty for exactly this, and the recap has three fields the content file could in
        /// principle lose.
        /// </summary>
        [Test]
        public void OpenStoryRecap_PrintsEmptyStringsRatherThanNulls()
        {
            view.OpenStoryRecap(new[]
            {
                new Day1StoryRow
                {
                    Day = 1,
                    Title = null,
                    Body = null,
                    Clue = null,
                    Completed = true,
                },
            });

            var row = view.StoryRows[0];
            Assert.That(ChildText(row, "StoryEntryTitle").text, Is.EqualTo(string.Empty));
            Assert.That(ChildText(row, "StoryEntryBody").text, Is.EqualTo(string.Empty));
            Assert.That(ChildText(row, "StoryEntryClue").text, Is.EqualTo(string.Empty));
        }

        // ------------------------------------------------------------------- helpers

        private static void AssertLabel(Button button, string expected)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(
                button.GetComponentInChildren<Text>(true).text, Is.EqualTo(expected));
        }

        /// <summary>
        /// The menu door's cards, from the production builder and the graded fixture - the same
        /// five lines Day1CabinetViewTests:920-929 uses, because the exclusivity contract below
        /// has to open the real shelf, not a stand-in list.
        /// </summary>
        private IReadOnlyList<RecipeCardViewData> MenuCards()
        {
            return Day1Cabinet.Cards(
                content,
                catalog,
                Day1Fixtures.CreateFeedbackSnapshot(),
                Day1CabinetEntry.Menu);
        }

        private static Text ChildText(GameObject root, string name)
        {
            var child = root.GetComponentsInChildren<Text>(true)
                .FirstOrDefault(text => text.gameObject.name == name);
            Assert.That(child, Is.Not.Null, root.name + " has no " + name + " text node");
            return child;
        }

        private static Transform FindNamed(Transform root, string name)
        {
            foreach (var candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.gameObject.name == name)
                {
                    return candidate;
                }
            }

            Assert.Fail("no node named " + name + " under " + root.name);
            return null;
        }

        /// <summary>
        /// 设置's caption node, which Day1View keeps as a local. Reaching it by name rather than
        /// adding a property for one test is the same choice Day1CabinetViewTests:1047-1055 made,
        /// and the node name is asserted here because this batch is the one that moves it down.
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
    }
}
