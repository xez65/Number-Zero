#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class MobileAdaptationPlayModeTests
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private bool previousReduced;
        private GameObject uiCaptureCamObj;
        private Camera uiCaptureCam;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousReduced = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MobileLayoutRuntime.ClearTestSimulation();
            GuiMotionPreferences.SetReducedMotion(previousReduced, false);
            if (uiCaptureCamObj != null) Object.Destroy(uiCaptureCamObj);
            uiCaptureCamObj = null;
            uiCaptureCam = null;

            var empty = SceneManager.CreateScene("MobileAdaptationCleanup_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc.IsValid() && sc != empty && sc.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(sc);
            }
            yield return null;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator RealSceneAdaptsToPhoneAndTabletResolutionsWithoutBlackVoidsOrControlOverlap()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;

            var boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null, "Day1Bootstrap must exist in Day1VerticalSlice.unity");
            var view = boot.View;
            Assert.That(view, Is.Not.Null);
            var rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null);
            rootCanvas = rootCanvas.rootCanvas;
            var pixelCanvas = rootCanvas.GetComponent<IntegerPixelCanvas>();
            Assert.That(pixelCanvas, Is.Not.Null);
            var worldCam = pixelCanvas.worldCamera != null ? pixelCanvas.worldCamera : Camera.main;
            Assert.That(worldCam, Is.Not.Null, "Real scene must have a world camera for Day1Background and Live2D.");
            var touchErgonomics = MobileTouchErgonomics.EnsureAttached(view.gameObject);
            var bgPresenter = Object.FindAnyObjectByType<NarrativeBackgroundPresenter>(FindObjectsInactive.Include);
            var cinematics = boot.Cinematics;
            Assert.That(cinematics, Is.Not.Null);
            var catalog = view.ImportedPageArt != null ? view.ImportedPageArt.cinematics : null;
            Assert.That(catalog, Is.Not.Null);

            // Prevent opening intro video and bootstrap Update() from overwriting isolated multi-state snapshots.
            cinematics.ResetSession();
            boot.enabled = false;

            const int w = 2400;
            const int h = 1080;
            var safe = new Rect(88f, 40f, 2312f, 1040f);
            MobileLayoutRuntime.SetTestSimulation(true, w, h, safe, dpi: 440f);

            view.RefreshFormalUtilityPages();
            view.RefreshFormalFinalUiPages();
            view.RefreshFormalExtrasPages();
            pixelCanvas.Refresh(true);
            touchErgonomics.RefreshNow();
            yield return Settle(view);

            // 1. Symmetric safe-area 16:9 viewport & DPI drag threshold
            Assert.That(pixelCanvas.ContentPixels.xMin, Is.GreaterThanOrEqualTo(safe.xMin - 1f));
            Assert.That(pixelCanvas.ContentPixels.yMin, Is.GreaterThanOrEqualTo(safe.yMin - 1f));
            Assert.That(Mathf.Abs(pixelCanvas.ContentPixels.xMin - (w - pixelCanvas.ContentPixels.xMax)), Is.LessThanOrEqualTo(2f),
                "20:9 mobile canvas must sit symmetrically centered horizontally.");
            Assert.That(pixelCanvas.ContentPixels.width / pixelCanvas.ContentPixels.height, Is.EqualTo(16f / 9f).Within(0.01f));
            Assert.That(touchErgonomics.AppliedDragThreshold, Is.GreaterThanOrEqualTo(30));
            Assert.That(touchErgonomics.ExpandedControlCount, Is.GreaterThan(0));

            // 2. Main Menu on 2400x1080 notched phone (ambient edge extension, zero pitch-black wings)
            view.ShowMenu(true);
            pixelCanvas.RefreshAmbientWingsNow();
            yield return Settle(view);
            var menuImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-main-menu.png", w, h, false);
            AssertRegionNotPitchBlack(menuImg, 20, 200, 180, 700, "2400x1080 MainMenu left ambient wing");
            AssertRegionNotPitchBlack(menuImg, 2200, 200, 180, 700, "2400x1080 MainMenu right ambient wing");
            Object.Destroy(menuImg);

            // 3. Settings on 2400x1080 phone (4-channel AudioSettingsPanel, desktop display/scale hidden, zero slider overflow)
            view.OpenSettings();
            pixelCanvas.RefreshAmbientWingsNow();
            yield return Settle(view);
            Assert.That(view.FormalSettingsPage.Find("displayMode").rect.gameObject.activeSelf, Is.False);
            Assert.That(view.FormalSettingsPage.Find("displayModeBorderless").rect.gameObject.activeSelf, Is.False);
            Assert.That(view.FormalSettingsPage.Find("displayModeWindowed").rect.gameObject.activeSelf, Is.False);
            Assert.That(view.FormalSettingsPage.Find("scaleMode").rect.gameObject.activeSelf, Is.False);
            Assert.That(view.FormalSettingsPage.Find("scaleModePixel").rect.gameObject.activeSelf, Is.False);
            Assert.That(view.FormalSettingsPage.Find("textSpeed").rect.gameObject.activeSelf, Is.True);
            var settingsImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-settings.png", w, h, false);
            Object.Destroy(settingsImg);
            view.CloseSettings();
            view.CloseMenu();
            yield return Settle(view);

            // 4. Day 1 Front Hall Service Dialogue on 2400x1080 phone (real teahouse backdrop + Soyo portrait + counter visible!)
            var day1Content = boot.Content;
            const string campaignId = "mobile-adaptation-check";
            var serviceDialogueState = new Day1Snapshot
            {
                campaignId = campaignId,
                campaignSchema = 1,
                day = 1,
                phase = Day1Phase.Ready,
                observed = false,
                conversationResolved = false,
            };
            if (bgPresenter != null) bgPresenter.Refresh(day1Content, serviceDialogueState);
            view.Render(serviceDialogueState, day1Content);
            yield return Settle(view);
            if (boot.CharacterStage != null) boot.CharacterStage.Refresh(serviceDialogueState, day1Content, view, null, true);
            pixelCanvas.RefreshAmbientWingsNow();
            for (var f = 0; f < 8; f++) yield return null;
            Assert.That(boot.CharacterStage.VisibleCharacterIds, Does.Contain("suyo"), "Soyo must be visible on Day 1 mobile service screen.");
            var serviceImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-service-dialogue.png", w, h, false);
            // Verify window exterior (upper center) AND ambient wings are NOT pitch black
            AssertRegionNotPitchBlack(serviceImg, 1080, 320, 240, 200, "Service exterior rainy window");
            AssertRegionNotPitchBlack(serviceImg, 20, 200, 180, 700, "Service left ambient wing");
            Object.Destroy(serviceImg);

            // 5. Tea preparation on 2400x1080 phone: tap-to-place + full teahouse backdrop + Soyo portrait
            var placedTea = "";
            Action<Day1Command> teaListener = cmd =>
            {
                if (cmd.Type == Day1CommandType.PrepareTea && cmd.TeaAction == "base")
                    placedTea = cmd.ChoiceId;
            };
            view.CommandRequested += teaListener;
            var teaState = new Day1Snapshot
            {
                campaignId = campaignId,
                campaignSchema = 1,
                day = 1,
                phase = Day1Phase.Brewing,
                observed = true,
                conversationResolved = true,
                teaPreparation = new TeaPreparationData { version = 1, stage = TeaPreparationStage.Preparing, temperature = 80 },
            };
            if (bgPresenter != null) bgPresenter.Refresh(day1Content, teaState);
            view.Render(teaState, day1Content);
            yield return Settle(view);
            if (boot.CharacterStage != null) boot.CharacterStage.Refresh(teaState, day1Content, view, null, true);
            pixelCanvas.RefreshAmbientWingsNow();
            for (var f = 0; f < 8; f++) yield return null;
            Assert.That(boot.CharacterStage.VisibleCharacterIds, Does.Contain("suyo"), "Soyo must be visible on mobile tea brewing screen.");
            Assert.That(view.FormalServicePage.preparationSelection.text, Does.Contain("轻点"));
            Assert.That(view.FormalServicePage.preparationStatus.text, Does.Not.Contain("回车"));
            var teaImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-tea-service.png", w, h, false);
            AssertRegionNotPitchBlack(teaImg, 1080, 320, 240, 200, "Tea service exterior window");
            Object.Destroy(teaImg);
            view.FormalServicePage.leaves[0].onClick.Invoke();
            Assert.That(placedTea, Is.EqualTo("white"), "Tapping a tea leaf on mobile must place it directly into the cup.");
            view.CommandRequested -= teaListener;
            view.HideNotice();

            // 6. Full-screen Narrative page (Qujiang underground fire) on 2400x1080 phone
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var day4Content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            narrative.Attach(day4Content, 4);
            var qujiangState = new Day1Snapshot
            {
                campaignId = campaignId,
                campaignSchema = 1,
                day = 4,
                phase = Day1Phase.Narrative,
                grade = "A",
                finaleFlowVersion = 3,
                tomoriOutcome = "partner",
                narrativeRevision = narrative.revision,
                narrativeCursor = new NarrativeCursor { sequenceId = "epilogue.partner", nodeId = "epilogue.partner.006", returnPhase = Day1Phase.CampaignComplete },
            };
            if (bgPresenter != null) bgPresenter.Refresh(day4Content, qujiangState);
            view.Render(qujiangState, day4Content);
            if (boot.CharacterStage != null) boot.CharacterStage.Refresh(qujiangState, day4Content, view, null, true);
            pixelCanvas.RefreshAmbientWingsNow();
            yield return Settle(view);
            for (var f = 0; f < 6; f++) yield return null;
            var qujiangImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-narrative-qujiang.png", w, h, false);
            AssertRegionNotPitchBlack(qujiangImg, 20, 200, 180, 700, "Qujiang left ambient wing");
            Object.Destroy(qujiangImg);

            // 7. Independent Backroom Hub on 2400x1080 phone
            var backroomState = new Day1Snapshot
            {
                campaignId = campaignId,
                campaignSchema = 1,
                day = 1,
                phase = Day1Phase.Backroom,
                observed = true,
                conversationResolved = true,
                brewed = true,
            };
            if (bgPresenter != null) bgPresenter.Refresh(day1Content, backroomState);
            view.Render(backroomState, day1Content);
            if (boot.CharacterStage != null) boot.CharacterStage.Refresh(backroomState, day1Content, view, null, true);
            pixelCanvas.RefreshAmbientWingsNow();
            yield return Settle(view);
            var backroomImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-backroom.png", w, h, false);
            Object.Destroy(backroomImg);

            // 8. Fullscreen Cutscene Video (centered full-height, finger-sized lifted buttons) on 2400x1080 phone
            var previewState = new Day1Snapshot
            {
                campaignId = campaignId,
                campaignSchema = 1,
                day = 4,
                phase = Day1Phase.CampaignComplete,
                unlockedCinematics = new List<string> { "film-01", "film-epilogue-partner" },
            };
            var cue = catalog.cues.Single(x => x.id == "film-epilogue-partner");
            cinematics.StartGalleryPreview(cue, previewState, null);
            var deadline = Time.realtimeSinceStartup + 8f;
            while (cinematics.IsGalleryPreview && Time.realtimeSinceStartup < deadline)
            {
                var vp = cinematics.GetComponent<UnityEngine.Video.VideoPlayer>();
                if (vp != null && vp.isPrepared && vp.frame >= 4) break;
                yield return null;
            }
            var controls = view.GetComponentsInChildren<FormalCinematicControls>(true).First(x => x.IsBound);
            var pauseRect = controls.Find("pause").rect;
            Assert.That(pauseRect.sizeDelta.x, Is.GreaterThanOrEqualTo(90f));
            Assert.That(pauseRect.sizeDelta.y, Is.GreaterThanOrEqualTo(26f));
            Assert.That(-pauseRect.anchoredPosition.y + pauseRect.sizeDelta.y, Is.LessThanOrEqualTo(354f));
            var cineImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-cinematic.png", w, h, true);
            Object.Destroy(cineImg);
            cinematics.StopGalleryPreview();
            yield return null;

            // 9. Gallery & StaffRoll on 2400x1080 phone (verify no legacy 68px touch stretch or oversized border!)
            view.OpenFormalGallery(catalog, new HashSet<string>(previewState.unlockedCinematics), previewState);
            pixelCanvas.RefreshAmbientWingsNow();
            yield return Settle(view);
            var gallery = view.FormalGalleryPage;
            Assert.That(gallery.backButton.GetComponent<GuiButtonMotion>(), Is.Null, "FormalGalleryPage buttons must not attach legacy 1920px GuiButtonMotion.");
            Assert.That(((RectTransform)gallery.backButton.transform).rect.height, Is.LessThanOrEqualTo(28f), "Gallery BackButton must preserve 24px logical height and never be stretched to 68px.");
            Assert.That(((RectTransform)gallery.tabAllButton.transform).rect.height, Is.LessThanOrEqualTo(26f), "Gallery TabAll must preserve 22px logical height.");
            Assert.That(((RectTransform)gallery.tabVideosButton.transform).rect.height, Is.LessThanOrEqualTo(26f), "Gallery TabVideos must preserve 22px logical height.");
            Assert.That(((RectTransform)gallery.tabIllustrationsButton.transform).rect.height, Is.LessThanOrEqualTo(26f), "Gallery TabIllustrations must preserve 22px logical height.");
            var galleryHint = (RectTransform)gallery.transform.Find("GalleryHint");
            Assert.That(galleryHint, Is.Not.Null);
            var backRect = (RectTransform)gallery.backButton.transform;
            var backBottomFromTop = -backRect.anchoredPosition.y + backRect.rect.height;
            var hintTopFromTop = -galleryHint.anchoredPosition.y;
            Assert.That(backBottomFromTop, Is.LessThanOrEqualTo(hintTopFromTop), "Gallery BackButton must not overlap GalleryHint.");
            var galleryImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-gallery.png", w, h, false);
            Object.Destroy(galleryImg);
            view.CloseFormalGallery();
            yield return Settle(view);

            view.OpenFormalStaffRoll(previewState);
            pixelCanvas.RefreshAmbientWingsNow();
            yield return Settle(view);
            var staffRoll = view.FormalStaffRollPage;
            Assert.That(((RectTransform)staffRoll.backButton.transform).rect.height, Is.LessThanOrEqualTo(28f), "StaffRoll BackButton must preserve logical height.");
            Assert.That(((RectTransform)staffRoll.pauseButton.transform).rect.height, Is.LessThanOrEqualTo(28f), "StaffRoll PauseButton must preserve logical height.");
            Assert.That(((RectTransform)staffRoll.speedButton.transform).rect.height, Is.LessThanOrEqualTo(28f), "StaffRoll SpeedButton must preserve logical height.");
            var staffImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-staff-roll.png", w, h, false);
            Object.Destroy(staffImg);
            view.CloseFormalStaffRoll();
            yield return Settle(view);

            // 10. Budget 1600x720 wide phone (Main Menu) & 2560x1600 16:10 tablet (Service + Soyo)
            var safe720 = new Rect(56f, 0f, 1544f, 720f);
            MobileLayoutRuntime.SetTestSimulation(true, 1600, 720, safe720, dpi: 300f);
            pixelCanvas.Refresh(true);
            view.ShowMenu(true);
            pixelCanvas.RefreshAmbientWingsNow();
            yield return Settle(view);
            Assert.That(pixelCanvas.ContentPixels.width, Is.EqualTo(1280f).Within(2f));
            var phone720Img = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-1600x720-main-menu.png", 1600, 720, false);
            AssertRegionNotPitchBlack(phone720Img, 12, 120, 120, 480, "1600x720 MainMenu left ambient wing");
            Object.Destroy(phone720Img);

            var safeTab = new Rect(0f, 0f, 2560f, 1600f);
            MobileLayoutRuntime.SetTestSimulation(true, 2560, 1600, safeTab, dpi: 264f);
            pixelCanvas.Refresh(true);
            view.CloseMenu();
            yield return Settle(view);
            if (bgPresenter != null) bgPresenter.Refresh(day1Content, serviceDialogueState);
            view.Render(serviceDialogueState, day1Content);
            yield return Settle(view);
            if (boot.CharacterStage != null) boot.CharacterStage.Refresh(serviceDialogueState, day1Content, view, null, true);
            pixelCanvas.RefreshAmbientWingsNow();
            for (var f = 0; f < 8; f++) yield return null;
            Assert.That(boot.CharacterStage.VisibleCharacterIds, Does.Contain("suyo"), "Soyo must be visible on 16:10 tablet service screen.");
            Assert.That(pixelCanvas.ContentPixels.width, Is.EqualTo(2560f).Within(2f));
            Assert.That(pixelCanvas.ContentPixels.height, Is.EqualTo(1440f).Within(2f));
            var tabImg = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2560x1600-service.png", 2560, 1600, false);
            AssertRegionNotPitchBlack(tabImg, 400, 1530, 1760, 60, "2560x1600 top ambient wing");
            AssertRegionNotPitchBlack(tabImg, 400, 10, 1760, 60, "2560x1600 bottom ambient wing");
            Object.Destroy(tabImg);

            // 11. Desktop 1920x1080 parity check (Service + Settings at exact 1920x1080 3x integer scale)
            MobileLayoutRuntime.SetTestSimulation(false, 1920, 1080, new Rect(0f, 0f, 1920f, 1080f), dpi: 96f);
            pixelCanvas.Refresh(true);
            view.RefreshFormalUtilityPages();
            if (bgPresenter != null) bgPresenter.Refresh(day1Content, serviceDialogueState);
            view.Render(serviceDialogueState, day1Content);
            yield return Settle(view);
            if (boot.CharacterStage != null) boot.CharacterStage.Refresh(serviceDialogueState, day1Content, view, null, true);
            for (var f = 0; f < 8; f++) yield return null;
            Assert.That(boot.CharacterStage.VisibleCharacterIds, Does.Contain("suyo"), "Soyo must be visible on Desktop 1920x1080 service screen.");
            var deskService = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "desktop-1920x1080-service.png", 1920, 1080, false);
            Object.Destroy(deskService);

            view.OpenSettings();
            yield return Settle(view);
            var deskSettings = CaptureRealScene(worldCam, rootCanvas, pixelCanvas, view, cinematics, "desktop-1920x1080-settings.png", 1920, 1080, false);
            Object.Destroy(deskSettings);
            view.CloseSettings();
        }

        private Texture2D CaptureRealScene(Camera worldCam, Canvas rootCanvas, IntegerPixelCanvas pixelCanvas,
            Day1View view, CinematicPlayer cinematics, string fileName, int width, int height, bool includeCinematicCanvas)
        {
            if (uiCaptureCam == null)
            {
                uiCaptureCamObj = new GameObject("MobileCaptureUiCamera", typeof(Camera));
                uiCaptureCam = uiCaptureCamObj.GetComponent<Camera>();
                uiCaptureCam.orthographic = true;
                uiCaptureCam.orthographicSize = 5f;
                uiCaptureCam.clearFlags = CameraClearFlags.Depth;
                uiCaptureCam.cullingMask = ~0;
                uiCaptureCam.nearClipPlane = 0.1f;
                uiCaptureCam.farClipPlane = 100f;
                uiCaptureCam.enabled = false;
                uiCaptureCamObj.transform.position = new Vector3(10000f, 10000f, -10f);
            }

            Canvas cineCanvas = null;
            var oldCineMode = RenderMode.ScreenSpaceOverlay;
            Camera oldCineCam = null;
            var oldCinePlane = 100f;
            if (includeCinematicCanvas)
            {
                var found = view.transform.Find("CinematicCanvas");
                if (found != null) cineCanvas = found.GetComponent<Canvas>();
            }

            var oldWorldRt = worldCam.targetTexture;
            var oldWorldRect = worldCam.rect;
            var oldMode = rootCanvas.renderMode;
            var oldCam = rootCanvas.worldCamera;
            var oldPlane = rootCanvas.planeDistance;
            var oldActive = RenderTexture.active;

            var rtWorld = new RenderTexture(width, height, 24);
            var rtFinal = new RenderTexture(width, height, 24);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            GameObject bgBlitObj = null;
            try
            {
                // Pass 1: render real worldCamera (Day1Background + Live2D) into rtWorld inside ContentPixels rect
                RenderTexture.active = rtWorld;
                GL.Clear(true, true, new Color(0.07f, 0.06f, 0.08f, 1f));
                RenderTexture.active = oldActive;

                pixelCanvas.Refresh(true);
                pixelCanvas.RefreshAmbientWingsNow();
                var cp = pixelCanvas.ContentPixels;
                worldCam.targetTexture = rtWorld;
                worldCam.rect = new Rect(cp.x / width, cp.y / height, cp.width / width, cp.height / height);
                worldCam.Render();
                worldCam.targetTexture = oldWorldRt;
                worldCam.rect = oldWorldRect;

                // Pass 2: composite rtWorld underneath rootCanvas & optional CinematicCanvas via GPU hardware blend
                uiCaptureCam.targetTexture = rtFinal;
                uiCaptureCam.rect = new Rect(0f, 0f, 1f, 1f);
                uiCaptureCam.aspect = (float)width / height;
                uiCaptureCam.clearFlags = CameraClearFlags.SolidColor;
                uiCaptureCam.backgroundColor = new Color(0.07f, 0.06f, 0.08f, 1f);

                bgBlitObj = new GameObject("WorldBackdropCompositeCanvas", typeof(RectTransform), typeof(Canvas));
                var bgCanvas = bgBlitObj.GetComponent<Canvas>();
                bgCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                bgCanvas.worldCamera = uiCaptureCam;
                bgCanvas.planeDistance = 9f;
                bgCanvas.sortingOrder = -1000;
                var rawObj = new GameObject("WorldFrame", typeof(RectTransform), typeof(RawImage));
                rawObj.transform.SetParent(bgBlitObj.transform, false);
                var rawRect = (RectTransform)rawObj.transform;
                rawRect.anchorMin = Vector2.zero;
                rawRect.anchorMax = Vector2.one;
                rawRect.offsetMin = Vector2.zero;
                rawRect.offsetMax = Vector2.zero;
                var rawImg = rawObj.GetComponent<RawImage>();
                rawImg.texture = rtWorld;
                rawImg.color = Color.white;
                rawImg.raycastTarget = false;

                rootCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                rootCanvas.worldCamera = uiCaptureCam;
                rootCanvas.planeDistance = 6f;
                pixelCanvas.Refresh(true);
                pixelCanvas.RefreshAmbientWingsNow();

                if (cineCanvas != null)
                {
                    oldCineMode = cineCanvas.renderMode;
                    oldCineCam = cineCanvas.worldCamera;
                    oldCinePlane = cineCanvas.planeDistance;
                    cineCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    cineCanvas.worldCamera = uiCaptureCam;
                    cineCanvas.planeDistance = 4f;
                    cinematics.SyncViewportLayout();
                }

                foreach (var txt in view.GetComponentsInChildren<Text>(true))
                    txt.SetAllDirty();
                Canvas.ForceUpdateCanvases();
                uiCaptureCam.Render();

                RenderTexture.active = rtFinal;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();

                var dir = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    var outDir = Path.Combine(dir, "mobile-adaptation");
                    Directory.CreateDirectory(outDir);
                    File.WriteAllBytes(Path.Combine(outDir, fileName), tex.EncodeToPNG());
                }
                return tex;
            }
            finally
            {
                RenderTexture.active = oldActive;
                worldCam.targetTexture = oldWorldRt;
                worldCam.rect = oldWorldRect;
                uiCaptureCam.targetTexture = null;
                if (bgBlitObj != null) Object.Destroy(bgBlitObj);
                rootCanvas.renderMode = oldMode;
                rootCanvas.worldCamera = oldCam;
                rootCanvas.planeDistance = oldPlane;
                if (cineCanvas != null)
                {
                    cineCanvas.renderMode = oldCineMode;
                    cineCanvas.worldCamera = oldCineCam;
                    cineCanvas.planeDistance = oldCinePlane;
                    cinematics.SyncViewportLayout();
                }
                pixelCanvas.Refresh(true);
                Canvas.ForceUpdateCanvases();
                rtWorld.Release();
                rtFinal.Release();
                Object.Destroy(rtWorld);
                Object.Destroy(rtFinal);
            }
        }

        private static void AssertRegionNotPitchBlack(Texture2D tex, int x, int y, int rw, int rh, string label)
        {
            var pixels = tex.GetPixels(
                Mathf.Clamp(x, 0, tex.width - 1),
                Mathf.Clamp(y, 0, tex.height - 1),
                Mathf.Clamp(rw, 1, tex.width - x),
                Mathf.Clamp(rh, 1, tex.height - y));
            double sum = 0.0;
            for (var i = 0; i < pixels.Length; i++)
                sum += pixels[i].r * 0.299 + pixels[i].g * 0.587 + pixels[i].b * 0.114;
            var meanLuma = sum / Math.Max(1, pixels.Length);
            Assert.That(meanLuma, Is.GreaterThan(0.03), label + " must show active scene artwork/ambient extension rather than pitch black (luma=" + meanLuma.ToString("F4") + ").");
        }

        private static IEnumerator Settle(Day1View view)
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }
    }
}
#endif
