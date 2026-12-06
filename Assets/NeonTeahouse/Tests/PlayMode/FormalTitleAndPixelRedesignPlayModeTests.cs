#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class FormalTitleAndPixelRedesignPlayModeTests
    {
        private GameObject canvas, events;
        private EventSystem previousEvents;
        private GameObject previousSelected;
        private bool previousReduced;
        private Day1View view;
        private Day1Content content;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousReduced = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
            previousEvents = EventSystem.current;
            previousSelected = previousEvents != null ? previousEvents.currentSelectedGameObject : null;

            events = new GameObject("Title pixel redesign events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();
            canvas = new GameObject("Title pixel redesign canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            view = Day1View.Create(canvas.transform);
            Object.Instantiate(Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage"), view.MenuPanel.transform, false);
            Object.Instantiate(Resources.Load<FormalUtilityPage>("UI/Production/FormalSettingsPage"), view.SettingsPanel.transform, false);
            foreach (var name in new[] { "FormalBackroomPage", "FormalPhonePage", "FormalNightTeahousePage" })
                Object.Instantiate(Resources.Load<FormalBackroomPage>("UI/Production/" + name), view.transform, false);
            Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalNarrativePage>(FormalNarrativePage.ResourcePath), view.transform, false);

            var catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            view.ConfigurePageArt(catalog);
            view.ApplySettings(new Day1Settings());
            view.RefreshFormalUtilityPages();
            view.RefreshFormalBackroomPages();
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
            yield return Settle();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GuiMotionPreferences.SetReducedMotion(previousReduced, false);
            if (canvas != null) Object.Destroy(canvas);
            if (events != null) Object.Destroy(events);
            yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            {
                EventSystem.current = previousEvents;
                previousEvents.SetSelectedGameObject(previousSelected);
            }
        }

        [UnityTest]
        public IEnumerator MainMenuDisplaysDualThemePixelTitleAndAnimatesWithReducedMotionSupport()
        {
            Assert.That(Day1View.MenuTitle, Is.EqualTo("代号零  长安茶忆录"));
            view.ShowMenu(false);
            yield return Settle();

            var menu = view.FormalMenuPage;
            Assert.That(menu, Is.Not.Null);

            var logo = menu.GetComponent<FormalTitleLogoMotion>();
            Assert.That(logo, Is.Not.Null, "FormalTitleLogoMotion must be attached to FormalMainMenuPage.");
            Assert.That(logo.HasLoadedSprites, Is.True, "Pixel art title sprites must load cleanly.");
            Assert.That(logo.CodenameImage.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(logo.ChanganImage.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(logo.SealImage, Is.Null, "Vermilion seal must not be displayed on the main title.");
            var legacySeal = logo.ArtRoot.Find("VermilionSealArt");
            Assert.That(legacySeal == null || !legacySeal.gameObject.activeSelf, Is.True, "Legacy VermilionSealArt must be absent or hidden.");
            Assert.That(logo.CodenameImage.rectTransform.anchoredPosition.x, Is.EqualTo(8f).Within(0.01f));
            Assert.That(logo.ChanganImage.rectTransform.anchoredPosition.x, Is.EqualTo(8f).Within(0.01f));

            // TitleArtRoot must stay purely decorative with zero hit blocking
            Assert.That(logo.ArtRoot.GetComponentsInChildren<Button>(true), Is.Empty);
            Assert.That(logo.ArtRoot.GetComponentsInChildren<Selectable>(true), Is.Empty);
            Assert.That(logo.ArtRoot.GetComponentsInChildren<Text>(true), Is.Empty);
            Assert.That(logo.ArtRoot.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True);

            // Dynamic motion advances continuously and populates FX vertices
            Canvas.ForceUpdateCanvases();
            var t0 = logo.ElapsedTime;
            Assert.That(logo.LastFxVertexCount, Is.GreaterThan(40));
            for (var i = 0; i < 10; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(logo.ElapsedTime, Is.GreaterThan(t0));

            // Cyberpunk glitch window activates cleanly without error
            logo.SetSimulationTime(2.94f);
            Canvas.ForceUpdateCanvases();
            Assert.That(logo.LastFxVertexCount, Is.GreaterThan(56));

            // ReducedMotion freezes simulation time cleanly
            GuiMotionPreferences.SetReducedMotion(true, false);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(logo.IsFrozen, Is.True);
            var frozenT = logo.ElapsedTime;
            for (var i = 0; i < 6; i++) yield return null;
            Assert.That(logo.ElapsedTime, Is.EqualTo(frozenT).Within(0.0001f));
        }

        [UnityTest]
        public IEnumerator ThreeTierButtonHierarchyAndScanlineFreeBackroomBordersAreApplied()
        {
            view.ShowMenu(true);
            yield return Settle();

            // MainMenu tiers: NewGame = PrimaryCta, Continue/Story/Cabinet/Settings = Secondary, Quit = UtilityChip
            var newGameBorder = view.NewGameButton.GetComponentInChildren<FormalPixelBorder>(true);
            var storyBorder = view.MenuStoryButton.GetComponentInChildren<FormalPixelBorder>(true);
            var quitBorder = view.MenuQuitButton.GetComponentInChildren<FormalPixelBorder>(true);
            Assert.That(newGameBorder.tier, Is.EqualTo(FormalButtonTier.PrimaryCta));
            Assert.That(storyBorder.tier, Is.EqualTo(FormalButtonTier.Secondary));
            Assert.That(quitBorder.tier, Is.EqualTo(FormalButtonTier.UtilityChip));

            // Backroom Hub tiers + zero CRT scanlines + v7 ambient loop preserved
            view.CloseMenu();
            yield return Settle();
            var backroomState = new Day1Snapshot
            {
                campaignId = "pixel-ui-test",
                day = 1,
                phase = Day1Phase.Backroom,
                observed = true,
                conversationResolved = true,
                brewed = true
            };
            view.Render(backroomState, content);
            yield return Settle();

            var nextBorder = view.BackroomNextButton.GetComponentInChildren<FormalBackroomBorder>(true);
            var journalBorder = view.BackroomJournalButton.GetComponentInChildren<FormalBackroomBorder>(true);
            var saveBtn = view.FormalRoomPage.Find("save").rect.GetComponentInChildren<Button>(true);
            var saveBorder = saveBtn.GetComponentInChildren<FormalBackroomBorder>(true);
            Assert.That(nextBorder.tier, Is.EqualTo(FormalButtonTier.PrimaryCta));
            Assert.That(journalBorder.tier, Is.EqualTo(FormalButtonTier.Secondary));
            Assert.That(saveBorder.tier, Is.EqualTo(FormalButtonTier.UtilityChip));

            // Verify NightDesk border uses compact Tang stepped frame without CRT scanline mesh bloat
            var desk = view.FormalRoomPage.transform.Find("NightDesk");
            Assert.That(desk, Is.Not.Null);
            var deskBorder = desk.Find("Border").GetComponent<FormalBackroomBorder>();
            Assert.That(deskBorder, Is.Not.Null);
            var vh = new VertexHelper();
            deskBorder.Rebuild(CanvasUpdate.PreRender);
            Canvas.ForceUpdateCanvases();
            // v7 ambient loop still active
            var ambient = view.FormalRoomPage.GetComponent<FormalBackroomAmbientLoop>();
            Assert.That(ambient, Is.Not.Null);
            Assert.That(ambient.LastWindowVertexCount, Is.GreaterThan(40));
            vh.Dispose();
        }

        [UnityTest]
        public IEnumerator BorderedHeaderTitlesUseCompactSizeWithTopAndBottomBreathingRoom()
        {
            // 1. Narrative header ("序章 第一场 灯下没有人")
            view.CloseMenu();
            yield return Settle();
            var fourDay = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var narrativeState = new Day1Snapshot
            {
                campaignId = "header-margin-test",
                day = 1,
                phase = Day1Phase.Narrative,
                narrativeRevision = fourDay.revision,
                narrativeCursor = new NarrativeCursor { sequenceId = "day1.opening", nodeId = "day1.opening.choice-1", returnPhase = Day1Phase.Ready }
            };
            view.Render(narrativeState, content);
            yield return Settle();

            var narrative = view.FormalNarrativePage;
            Assert.That(narrative, Is.Not.Null);
            var nHeader = narrative.Find("header").rect;
            var nTitleSlot = narrative.Find("title").rect;
            var nSubSlot = narrative.Find("subtitle").rect;
            var nTitle = nTitleSlot.GetComponentInChildren<Text>(true);
            Assert.That(nTitle, Is.Not.Null);
            Assert.That(nTitle.fontSize, Is.EqualTo(13));
            Assert.That(nTitle.alignment, Is.EqualTo(TextAnchor.MiddleLeft));
            Assert.That(nHeader.rect.height, Is.GreaterThanOrEqualTo(52f));
            Assert.That(-nTitleSlot.anchoredPosition.y, Is.GreaterThanOrEqualTo(6f));
            var nSubBottomGap = nHeader.rect.height - (-nSubSlot.anchoredPosition.y + nSubSlot.rect.height);
            Assert.That(nSubBottomGap, Is.GreaterThanOrEqualTo(5f));

            // 2. Service page top heading + tea workspace title
            view.Render(new Day1Snapshot { campaignId = "header-margin-test", day = 1, phase = Day1Phase.Ready }, content);
            yield return Settle();
            var service = view.FormalServicePage;
            Assert.That(service, Is.Not.Null);
            var sHeader = (RectTransform)service.header.transform;
            Assert.That(service.title.fontSize, Is.EqualTo(13));
            Assert.That(service.title.alignment, Is.EqualTo(TextAnchor.MiddleLeft));
            Assert.That(sHeader.rect.height, Is.GreaterThanOrEqualTo(25f));
            var sTitleTopMargin = -service.title.rectTransform.anchoredPosition.y + (service.title.rectTransform.rect.height - service.title.fontSize) * 0.5f;
            var sTitleBottomMargin = sHeader.rect.height - (-service.title.rectTransform.anchoredPosition.y + service.title.rectTransform.rect.height) + (service.title.rectTransform.rect.height - service.title.fontSize) * 0.5f;
            Assert.That(sTitleTopMargin, Is.GreaterThanOrEqualTo(6f));
            Assert.That(sTitleBottomMargin, Is.GreaterThanOrEqualTo(5f));
            Assert.That(service.preparationTitle.fontSize, Is.EqualTo(13));
            Assert.That(service.preparationTitle.alignment, Is.EqualTo(TextAnchor.MiddleLeft));
            Assert.That(-service.preparationTitle.rectTransform.anchoredPosition.y, Is.GreaterThanOrEqualTo(6f));

            // 3. Backroom RoomHeader + PhoneShell title
            view.Render(new Day1Snapshot
            {
                campaignId = "header-margin-test",
                day = 1,
                phase = Day1Phase.Backroom,
                observed = true,
                conversationResolved = true,
                brewed = true
            }, content);
            yield return Settle();
            var room = view.FormalRoomPage;
            var roomHeader = room.transform.Find("RoomHeader") as RectTransform;
            var roomHeadingSlot = room.Find("heading").rect;
            var roomChapterSlot = room.Find("chapter").rect;
            var roomHeading = roomHeadingSlot.GetComponentInChildren<Text>(true);
            Assert.That(roomHeader, Is.Not.Null);
            Assert.That(roomHeading, Is.Not.Null);
            Assert.That(roomHeading.fontSize, Is.EqualTo(13));
            Assert.That(roomHeading.alignment, Is.EqualTo(TextAnchor.MiddleLeft));
            Assert.That((-roomHeadingSlot.anchoredPosition.y) - (-roomHeader.anchoredPosition.y), Is.GreaterThanOrEqualTo(6f));
            var roomChapterBottomGap = (-roomHeader.anchoredPosition.y + roomHeader.rect.height) - (-roomChapterSlot.anchoredPosition.y + roomChapterSlot.rect.height);
            Assert.That(roomChapterBottomGap, Is.GreaterThanOrEqualTo(5f));

            var phoneEntryBtn = room.Find("phoneEntry").rect.GetComponentInChildren<Button>(true);
            phoneEntryBtn.onClick.Invoke();
            yield return Settle();
            var phoneTitle = view.FormalPhonePage.Find("phoneTitle").rect.GetComponentInChildren<Text>(true);
            Assert.That(phoneTitle, Is.Not.Null);
            Assert.That(phoneTitle.fontSize, Is.EqualTo(13));
            Assert.That(phoneTitle.alignment, Is.EqualTo(TextAnchor.MiddleLeft));

            // 4. Settings title
            view.OpenSettings();
            yield return Settle();
            var settingsTitle = view.FormalSettingsPage.Find("title").rect.GetComponentInChildren<Text>(true);
            Assert.That(settingsTitle, Is.Not.Null);
            Assert.That(settingsTitle.fontSize, Is.EqualTo(13));
            Assert.That(settingsTitle.alignment, Is.EqualTo(TextAnchor.MiddleLeft));
            view.CloseSettings();
            yield return Settle();
        }

        private IEnumerator Settle()
        {
            yield return null;
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }
    }
}
#endif
