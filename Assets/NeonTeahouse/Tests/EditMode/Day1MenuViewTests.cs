// Stage 6, matrix rows G1 (主菜单) and G5 (顶栏).
//
// The web builds its whole front door out of two nodes: a #mainMenu section whose
// 继续游戏 button is disabled by what is on disk (main_extended.js:362-367) and a
// .topbar carrying 主菜单 / #saveState / 保存 / 重置 (index.html:124-138).
//
// What these cases pin down is the shape of the door, not the writing on it: which nodes
// exist, what they say, what a press reports, and - the part the web gets from
// `setApplicationView` unmounting the game page - how a plate that *covers* rather than
// unmounts still ends up in front of the day and behind the notice bar.
using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public class Day1MenuViewTests
    {
        private GameObject canvasObject;
        private Day1View view;

        [SetUp]
        public void SetUp()
        {
            canvasObject = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvasObject.transform);
            Canvas.ForceUpdateCanvases();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvasObject);
        }

        /// <summary>
        /// Row G1: the day does not start on screen. The plate exists, and it is up.
        /// </summary>
        [Test]
        public void Build_ShowsTheMainMenuOverTheDay()
        {
            Assert.That(view.MenuPanel, Is.Not.Null);
            Assert.That(view.MenuVisible, Is.True);
        }

        /// <summary>
        /// The web's main menu replaces the game page; this build covers it with a plate
        /// (the design note's one knowingly-disclosed difference), so the only honest
        /// readings are the two that make the cover real: the plate must span the whole
        /// 1920x1080 reference frame with nothing showing through, and it must eat clicks.
        /// </summary>
        [Test]
        public void MenuPlate_StretchesModuleTheWholeScreenAndBlocksClicks()
        {
            var image = view.MenuPanel.GetComponent<Image>();
            var rect = view.MenuPanel.GetComponent<RectTransform>();

            Assert.That(image, Is.Not.Null);
            Assert.That(image.color.a, Is.EqualTo(1f),
                "a translucent plate would leave the day visible behind the menu");
            Assert.That(image.raycastTarget, Is.True,
                "the plate is what keeps the player out of the day, the way the web unmounts it");

            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(rect.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.offsetMax, Is.EqualTo(Vector2.zero));
        }

        /// <summary>
        /// Sibling order is the whole layering story in uGUI, and three claims have to
        /// hold at once: the plate is in front of the table (so the day is hidden), behind
        /// the settings page (so the menu's 设置 card is not covered by its own plate, which
        /// is how the web's mutually exclusive views behave), and behind the notice bar
        /// (so a rejected action is still readable on the menu).
        /// </summary>
        [Test]
        public void MenuPlate_SitsInFrontOfTheDayAndBehindTheSettingsAndNotice()
        {
            Assert.That(view.MenuVisible, Is.True);
            view.MenuSettingsButton.onClick.Invoke();
            Assert.That(view.SettingsVisible, Is.True);
            Assert.That(view.MenuVisible, Is.True);
            var menuIndex = view.MenuPanel.transform.GetSiblingIndex();

            Assert.That(
                menuIndex, Is.GreaterThan(view.ActionPanel.transform.GetSiblingIndex()),
                "the plate must cover the action row");
            Assert.That(
                menuIndex, Is.LessThan(view.SettingsPanel.transform.GetSiblingIndex()),
                "the settings page has to open on top of the menu, as it does in the web");
            Assert.That(
                menuIndex, Is.LessThan(view.NoticePanel.transform.GetSiblingIndex()),
                "the toast still has to be readable over the menu");
        }

        /// <summary>
        /// The two entry buttons the web offers, plus the menu cards this build can back with
        /// behaviour.
        ///
        /// As written from Stage 6 to Stage 9 this case said: "剧情回顾 stays absent on purpose: it
        /// needs the Day 2-4 recap no content exists for yet (row G2), and a dead card is a false
        /// equivalence." Stage 10 falsified the middle clause - the Day 1 recap text was sitting in
        /// day1.json the whole time (recapTitle / recap / clue, extracted to recap-fields.txt), so
        /// what the card waited on was a panel, not content - and the card is now the grid's first
        /// entry with a page behind it. The dead-card rule stands; it simply no longer applies here.
        /// 茶柜 joined with Stage 7 on the same reasoning (rows C5/C6/G3).
        ///
        /// The method is renamed with it, and the old name
        /// Menu_CarriesTheTwoEntryButtonsAndTheTwoMenuCards is what the Stage 6 and Stage 7
        /// evidence files quote, which is why the rename is stated rather than quietly made.
        /// </summary>
        [Test]
        public void Menu_CarriesTheTwoEntryButtonsAndTheThreeMenuCards()
        {
            AssertLabel(view.NewGameButton, Day1View.MenuNewGameLabel);
            AssertLabel(view.ContinueButton, Day1View.MenuContinueLabel);
            AssertLabel(view.MenuStoryButton, Day1View.StoryEntryLabel);
            AssertLabel(view.MenuCabinetButton, Day1View.CabinetEntryLabel);
            AssertLabel(view.MenuSettingsButton, Day1View.SettingsTitle);

            Assert.That(
                view.NewGameButton.transform.GetSiblingIndex(),
                Is.LessThan(view.ContinueButton.transform.GetSiblingIndex()),
                "开始新游戏 is the web's first action row, 继续游戏 the second (index.html:95-96)");

            Assert.That(
                view.MenuStoryButton.transform.GetSiblingIndex(),
                Is.LessThan(view.MenuCabinetButton.transform.GetSiblingIndex()),
                "剧情回顾 is the grid's first card and 茶柜 the second (index.html:101-102)");

            Assert.That(
                view.MenuCabinetButton.transform.GetSiblingIndex(),
                Is.LessThan(view.MenuSettingsButton.transform.GetSiblingIndex()),
                "the .menu-grid order is 剧情回顾, 茶柜, 设置 (index.html:101-103)");
        }

        /// <summary>
        /// The row that makes G1 more than a splash screen: with nothing to come back to,
        /// 继续游戏 is dead and the hint says so, exactly as renderMenuState() does from
        /// menuHasSave() (main_extended.js:362-367).
        /// </summary>
        [Test]
        public void ShowMenu_WithoutAResumableSave_KillsContinueAndSaysNothingWasFound()
        {
            view.ShowMenu(false);

            Assert.That(view.MenuVisible, Is.True);
            Assert.That(view.ContinueButton.interactable, Is.False);
            Assert.That(
                view.MenuSaveHintText.text, Is.EqualTo(Day1View.MenuSaveHintAbsentText));
        }

        /// <summary>
        /// ...and with something to come back to it is the live button, with the web's
        /// own wording. The 第 1 日 in that string is literal because this is a Day 1
        /// slice. This case used to blame that on row G2 - "the web's `第 ${state.day} 日`
        /// suffix machinery is row G2's business" - and Stage 10 corrected the attribution:
        /// :365-366 is renderMenuState, the menu's own hint line, and its suffixes are one of
        /// the reasons G1 is 部分 rather than 等价 (矩阵 Stage 6 addendum). Row G2 is the recap
        /// page, a different function (:369-374), and it shipped with this batch.
        /// </summary>
        [Test]
        public void ShowMenu_WithAResumableSave_ArmsContinueAndNamesTheSave()
        {
            view.ShowMenu(true);

            Assert.That(view.ContinueButton.interactable, Is.True);
            Assert.That(
                view.MenuSaveHintText.text, Is.EqualTo(Day1View.MenuSaveHintPresentText));
        }

        /// <summary>
        /// ShowMenu must not take the player out of the menu: the web's
        /// renderMenuState() is called from within showMainMenu() and leaves the menu up
        /// (main_extended.js:393-398).
        /// </summary>
        [Test]
        public void ShowMenu_LeavesTheMenuOpen()
        {
            view.CloseMenu();
            Assert.That(view.MenuVisible, Is.False);

            view.ShowMenu(true);
            Assert.That(view.MenuVisible, Is.True);
        }

        /// <summary>
        /// Five reports, no side effects. The menu is not a phase and must not pretend to
        /// be one: a press raises its own event and never reaches Day1Flow, which is why
        /// the already-judged row A1 stays untouched by this batch.
        /// </summary>
        [Test]
        public void MenuAndTopbar_ButtonsReportPressesWithoutTouchingTheFlow()
        {
            var raised = new List<string>();
            Action<string> report = name => raised.Add(name);

            view.NewGameRequested += () => report("new");
            view.ContinueRequested += () => report("continue");
            view.MenuOpenRequested += () => report("open");
            view.ManualSaveRequested += () => report("save");
            view.ResetRequested += () => report("reset");
            view.CommandRequested += command => raised.Add("FLOW:" + command.Type);

            Assert.That(view.MenuVisible, Is.True);
            Assert.That(view.NewGameButton.IsInteractable(), Is.True);
            Assert.That(view.ContinueButton.IsInteractable(), Is.False);
            view.NewGameButton.onClick.Invoke();

            view.ShowMenu(true);
            Assert.That(view.MenuVisible, Is.True);
            Assert.That(view.ContinueButton.IsInteractable(), Is.True);
            view.ContinueButton.onClick.Invoke();

            view.CloseMenu();
            Assert.That(view.MenuVisible, Is.False);
            view.TopMenuButton.onClick.Invoke();
            view.TopSaveButton.onClick.Invoke();
            view.TopResetButton.onClick.Invoke();

            Assert.That(
                raised, Is.EquivalentTo(new[] { "new", "continue", "open", "save", "reset" }));
        }

        /// <summary>
        /// The menu's third card is a real door, not a label: it opens the settings page
        /// that row G4 already shipped, and it leaves the menu standing behind it, which is
        /// what makes that page's 返回 land back on the menu as the web's data-page-back
        /// does (main_extended.js:1246).
        /// </summary>
        [Test]
        public void MenuSettingsCard_OpensTheSettingsPageOverTheMenu()
        {
            view.MenuSettingsButton.onClick.Invoke();

            Assert.That(view.SettingsVisible, Is.True);
            Assert.That(view.MenuVisible, Is.True);
        }

        /// <summary>
        /// Row G5: the web's topbar has four items and one of them (#saveState) this build
        /// already had. The three it was missing have to be labelled the web labels them
        /// and sit in the same band, not somewhere invented.
        /// </summary>
        [Test]
        public void Topbar_CarriesMenuSaveAndResetBesideTheStateReadout()
        {
            AssertLabel(view.TopMenuButton, Day1View.TopMenuLabel);
            AssertLabel(view.TopSaveButton, Day1View.TopSaveLabel);
            AssertLabel(view.TopResetButton, Day1View.TopResetLabel);

            foreach (var button in new[]
                     {
                         view.TopMenuButton, view.TopSaveButton, view.TopResetButton
                     })
            {
                var rect = button.GetComponent<RectTransform>();
                Assert.That(rect.anchoredPosition.y, Is.EqualTo(-18f),
                    "the top band is 18px down, where saveStateText and 设置 already sit");
                Assert.That(rect.sizeDelta.y, Is.EqualTo(44f));
            }

            // Nothing existing moved: this batch adds to the free part of the band, which
            // is what keeps the settings-suite screenshots and the 1:1 readings comparable
            // across batches.
            Assert.That(
                view.SaveStateText.GetComponent<RectTransform>().anchoredPosition,
                Is.EqualTo(new Vector2(-184f, -22f)));
            Assert.That(
                view.SettingsButton.GetComponent<RectTransform>().anchoredPosition,
                Is.EqualTo(new Vector2(-24f, -18f)));
        }

        /// <summary>
        /// The top band is only free down to the left of x=1024 (the measurement recorded
        /// at Day1View.Build: StatusText creation and SetTopLeft layout). Three more buttons must not walk into the status text.
        /// </summary>
        [Test]
        public void Topbar_NewButtons_StayClearOfTheStatusText()
        {
            foreach (var button in new[]
                     {
                         view.TopMenuButton, view.TopSaveButton, view.TopResetButton
                     })
            {
                var rect = button.GetComponent<RectTransform>();
                var leftEdgeX = 1920f - Mathf.Abs(rect.anchoredPosition.x);
                Assert.That(
                    leftEdgeX, Is.GreaterThanOrEqualTo(1024f),
                    button.name + " would collide with the status line that runs to x=1024");
            }
        }

        /// <summary>
        /// The plate is up on boot and only the two entry buttons put it away - the same
        /// pair the web wires at :1241-1242. Nothing else in the view may hide it, because
        /// every other click is unreachable while it is up.
        /// </summary>
        [Test]
        public void CloseMenu_HidesThePlateAndLeavesTheGameExposed()
        {
            view.CloseMenu();

            Assert.That(view.MenuVisible, Is.False);
            Assert.That(view.NewGameButton.gameObject.activeSelf, Is.False,
                "the plate's children go with it");
        }

        private static void AssertLabel(Button button, string expected)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(
                button.GetComponentInChildren<Text>().text, Is.EqualTo(expected));
        }
    }
}
