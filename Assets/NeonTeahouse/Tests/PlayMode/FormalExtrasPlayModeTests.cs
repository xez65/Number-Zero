#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class FormalExtrasPlayModeTests
    {
        private GameObject canvas, events, camObj;
        private Camera testCamera;
        private EventSystem previousEvents;
        private GameObject previousSelected;
        private bool previousReduced;
        private Day1View view;
        private Day1Content content;
        private CinematicCatalog catalog;
        private CinematicPlayer player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousReduced = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
            previousEvents = EventSystem.current;
            previousSelected = previousEvents != null ? previousEvents.currentSelectedGameObject : null;

            events = new GameObject("Extras events", typeof(EventSystem));
            EventSystem.current = events.GetComponent<EventSystem>();
            camObj = new GameObject("Extras camera", typeof(Camera));
            testCamera = camObj.GetComponent<Camera>();
            testCamera.orthographic = true;
            testCamera.orthographicSize = 5f;
            testCamera.clearFlags = CameraClearFlags.SolidColor;
            testCamera.backgroundColor = Color.black;
            testCamera.nearClipPlane = 0.1f;
            testCamera.farClipPlane = 100f;
            camObj.transform.position = new Vector3(0f, 0f, -10f);

            canvas = new GameObject("Extras canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 2200;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            view = Day1View.Create(canvas.transform);
            Object.Instantiate(Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage"), view.MenuPanel.transform, false);
            Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalNarrativePage>(FormalNarrativePage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalFinalUiPage>("UI/Production/FormalCampaignSummary"), view.transform, false);
            Object.Instantiate(Resources.Load<FormalStaffRollPage>(FormalStaffRollPage.ResourcePath), view.transform, false);
            Object.Instantiate(Resources.Load<FormalGalleryPage>(FormalGalleryPage.ResourcePath), view.transform, false);

            var pageArt = AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset");
            Assert.That(pageArt, Is.Not.Null);
            view.ConfigurePageArt(pageArt);
            view.RefreshFormalUtilityPages();
            view.RefreshFormalFinalUiPages();
            view.RefreshFormalExtrasPages();
            view.CloseMenu();

            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 4);
            catalog = AssetDatabase.LoadAssetAtPath<CinematicCatalog>("Assets/NeonTeahouse/Cinematics/CinematicCatalog.asset");
            Assert.That(catalog, Is.Not.Null);

            player = canvas.AddComponent<CinematicPlayer>();
            player.Configure(view, catalog);
            yield return Settle();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GuiMotionPreferences.SetReducedMotion(previousReduced, false);
            if (player != null) player.StopGalleryPreview();
            if (canvas != null) Object.Destroy(canvas);
            if (camObj != null) Object.Destroy(camObj);
            if (events != null) Object.Destroy(events);
            yield return null;
            if (previousEvents != null && previousEvents.isActiveAndEnabled)
            {
                EventSystem.current = previousEvents;
                previousEvents.SetSelectedGameObject(previousSelected);
            }
        }

        [UnityTest]
        public IEnumerator QujiangAmbientLoopAnimatesAllFiveBackgroundsAndRespectsReducedMotion()
        {
            var state = new Day1Snapshot
            {
                day = 4,
                phase = Day1Phase.Narrative,
                finaleFlowVersion = 3,
                tomoriOutcome = "partner",
                narrativeCursor = new NarrativeCursor { sequenceId = "epilogue.partner", nodeId = "epilogue.partner.006" },
            };
            view.Render(state, content);
            yield return Settle();

            var loop = view.FormalQujiangAmbient;
            Assert.That(loop, Is.Not.Null, "FormalQujiangAmbientLoop must attach to FormalNarrativePage.");
            Assert.That(loop.AmbientStage.GetSiblingIndex(), Is.EqualTo(0));
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Button>(true), Is.Empty);
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Text>(true), Is.Empty);
            Assert.That(loop.AmbientStage.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True);

            var expectedModes = new[]
            {
                ("bg-qujiang-cooling-fire", QujiangAmbientMode.CoolingFire),
                ("bg-qujiang-cooling-aftermath", QujiangAmbientMode.CoolingAftermath),
                ("bg-qujiang-cooling-corridor", QujiangAmbientMode.CoolingCorridor),
                ("bg-qujiang-evacuation-corridor", QujiangAmbientMode.EvacuationRain),
                ("bg-qujiang-rain-missing", QujiangAmbientMode.EvacuationRain),
            };

            foreach (var (bgId, mode) in expectedModes)
            {
                loop.SetBackgroundId(bgId);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.That(loop.ActiveMode, Is.EqualTo(mode), bgId);
                Assert.That(loop.LastVertexCount, Is.GreaterThan(40), bgId);

                if (bgId == "bg-qujiang-cooling-fire" || bgId == "bg-qujiang-cooling-aftermath")
                {
                    var sprite = Resources.Load<Sprite>("NarrativeBackgrounds/" + bgId);
                    var previewBg = new GameObject("TempBgPreview", typeof(RectTransform), typeof(Image));
                    previewBg.transform.SetParent(view.FormalNarrativePage.transform, false);
                    previewBg.transform.SetSiblingIndex(0);
                    FormalUtilityPage.Fill((RectTransform)previewBg.transform);
                    var img = previewBg.GetComponent<Image>();
                    img.sprite = sprite;
                    img.color = Color.white;
                    img.raycastTarget = false;
                    loop.AmbientStage.SetSiblingIndex(1);
                    loop.SetSimulationTime(1.6f);
                    yield return null;
                    CaptureEvidence(bgId == "bg-qujiang-cooling-fire" ? "qujiang-fire-ambient.png" : "qujiang-aftermath-ambient.png");
                    Object.Destroy(previewBg);
                    loop.AmbientStage.SetSiblingIndex(0);
                }
            }

            // Continuous advancement & ReducedMotion freeze
            loop.SetBackgroundId("bg-qujiang-cooling-fire");
            var t0 = loop.ElapsedTime;
            for (var i = 0; i < 6; i++) yield return null;
            Assert.That(loop.ElapsedTime, Is.GreaterThan(t0));

            GuiMotionPreferences.SetReducedMotion(true, false);
            yield return null;
            var frozen = loop.ElapsedTime;
            for (var i = 0; i < 5; i++) yield return null;
            Assert.That(loop.ElapsedTime, Is.EqualTo(frozen));

            // Non-Qujiang background cleanly disables ambient mesh
            GuiMotionPreferences.SetReducedMotion(false, false);
            loop.SetBackgroundId("bg-teahouse-current");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(loop.ActiveMode, Is.EqualTo(QujiangAmbientMode.None));
            Assert.That(loop.LastVertexCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator CampaignSummaryOpensStaffRollWithExactCreditsAndAutoScrolls()
        {
            var state = new Day1Snapshot
            {
                day = 4,
                phase = Day1Phase.CampaignComplete,
                endingChoice = "keep-light",
                tomoriOutcome = "partner",
                memoryProgress = 92,
                empathy = 86,
                obsession = 44,
                finaleFlowVersion = 3,
            };
            view.Render(state, content);
            yield return Settle();

            Assert.That(view.FormalSummaryPage.gameObject.activeInHierarchy, Is.True);
            yield return null;
            CaptureEvidence("campaign-summary-4btn.png");

            Click(view.FormalSummaryPage.credits);
            yield return Settle();

            Assert.That(view.StaffRollVisible, Is.True);
            var staff = view.FormalStaffRollPage;
            Assert.That(staff.IsScrolling, Is.True);
            var textDump = string.Join("\n", staff.GetComponentsInChildren<Text>(true).Select(t => t.text));
            Assert.That(textDump, Does.Contain("无影手爱音"));
            Assert.That(textDump, Does.Contain("哈吉拉克上的岸古"));
            Assert.That(textDump, Does.Contain("八十八幡海铃铃"));
            Assert.That(textDump, Does.Contain("谢谢你游玩我的游戏，愿意给我宝贵的时间"));
            Assert.That(textDump, Does.Contain("Thanks for playing!"));

            // Verify auto-scroll progresses smoothly
            staff.AdvanceScroll(1.2f);
            Canvas.ForceUpdateCanvases();
            var offset1 = staff.ScrollOffset;
            Assert.That(offset1, Is.GreaterThan(15f));
            yield return null;
            CaptureEvidence("staff-roll-live.png");

            // Pause freezes scrolling; speed toggle doubles rate
            staff.TogglePause();
            Assert.That(staff.IsPaused, Is.True);
            var pausedOffset = staff.ScrollOffset;
            staff.AdvanceScroll(1.0f);
            Assert.That(staff.ScrollOffset, Is.EqualTo(pausedOffset));

            staff.TogglePause();
            staff.ToggleFastSpeed();
            Assert.That(staff.FastSpeed, Is.True);
            staff.AdvanceScroll(1.0f);
            Assert.That(staff.ScrollOffset, Is.GreaterThan(pausedOffset + 40f));

            // Escape closes back to summary
            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return Settle();
            Assert.That(view.StaffRollVisible, Is.False);
            Assert.That(view.FormalSummaryPage.gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator GalleryLocksUnseenEntriesAndPreviewsUnlockedMediaWithoutMutatingSnapshot()
        {
            var state = new Day1Snapshot
            {
                day = 4,
                phase = Day1Phase.CampaignComplete,
                endingChoice = "old-aroma",
                tomoriOutcome = "partner",
                memoryProgress = 90,
                empathy = 88,
                obsession = 76,
                finaleFlowVersion = 3,
                unlockedCinematics = new List<string> { "film-01", "cg-01-A", "film-epilogue-partner" },
                completedCinematics = new List<string> { "film-01", "film-epilogue-partner" },
            };
            var snapshotBefore = JsonUtility.ToJson(state);

            var startedEvents = 0;
            var finishedEvents = 0;
            player.Started += (_, __) => startedEvents++;
            player.VideoFinished += (_, __, ___) => finishedEvents++;
            view.GalleryOpenRequested += () => view.OpenFormalGallery(catalog, new HashSet<string>(state.unlockedCinematics), state);
            view.GalleryPreviewRequested += cue => player.StartGalleryPreview(cue, state, () => view.RestoreGalleryFocus());

            view.Render(state, content);
            yield return Settle();

            Click(view.FormalSummaryPage.gallery);
            yield return Settle();
            Assert.That(view.GalleryVisible, Is.True);

            var gallery = view.FormalGalleryPage;
            Assert.That(gallery.UnlockedCount, Is.EqualTo(3));
            Assert.That(gallery.TotalCount, Is.GreaterThanOrEqualTo(30));
            yield return null;
            CaptureEvidence("gallery-grid-live.png");

            // Locked card must be disabled and conceal its real title
            var lockedCard = gallery.DisplayedCards.First(c => !c.IsUnlocked);
            Assert.That(lockedCard.button.interactable, Is.False);
            Assert.That(lockedCard.titleLabel.text, Is.EqualTo("尚未解锁"));

            // Filter tabs work cleanly
            Click(gallery.tabIllustrationsButton);
            yield return null;
            Assert.That(gallery.ActiveFilter, Is.EqualTo(FormalGalleryFilter.Illustrations));
            var cgCard = gallery.DisplayedCards.Single(c => c.CueId == "cg-01-A");
            Assert.That(cgCard.IsUnlocked, Is.True);

            // Preview static CG safely
            Click(cgCard.button);
            yield return null;
            Assert.That(player.IsGalleryPreview, Is.True);
            player.StopGalleryPreview();
            yield return null;
            Assert.That(player.IsGalleryPreview, Is.False);

            // Filter videos and preview unlocked 82s fight CG safely with CAS enhancement
            Click(gallery.tabVideosButton);
            yield return null;
            var vidCard = gallery.DisplayedCards.Single(c => c.CueId == "film-epilogue-partner");
            Assert.That(vidCard.IsUnlocked, Is.True);
            Click(vidCard.button);
            var deadline = Time.realtimeSinceStartup + 8f;
            while (player.IsGalleryPreview && Time.realtimeSinceStartup < deadline)
            {
                var vp = player.GetComponent<UnityEngine.Video.VideoPlayer>();
                if (vp != null && vp.isPrepared && vp.frame >= 4) break;
                yield return null;
            }
            Assert.That(player.IsGalleryPreview, Is.True);
            Assert.That(player.VideoEnhancementActive, Is.True);
            yield return null;
            CaptureEvidence("gallery-video-preview.png", includeCinematicCanvas: true);

            player.StopGalleryPreview();
            yield return null;
            Assert.That(player.IsGalleryPreview, Is.False);
            Assert.That(view.GalleryVisible, Is.True);

            // Zero gameplay side effects or save mutations
            Assert.That(startedEvents, Is.Zero);
            Assert.That(finishedEvents, Is.Zero);
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(snapshotBefore));

            // Close gallery cleanly back to summary
            Assert.That(view.HandleEscapeKey(), Is.True);
            yield return Settle();
            Assert.That(view.GalleryVisible, Is.False);
            Assert.That(view.FormalSummaryPage.gameObject.activeInHierarchy, Is.True);

            // Also verify Main Menu gallery button exists, aligns flush inside MenuPanel, and opens gallery without overlap
            view.ShowMenu(true);
            yield return Settle();
            Assert.That(view.MenuGalleryButton, Is.Not.Null);
            Assert.That(view.MenuGalleryButton.gameObject.activeInHierarchy, Is.True);
            var menuPage = view.FormalMenuPage;
            var menuPanelRect = menuPage.transform.Find("MenuPanel") as RectTransform;
            Assert.That(menuPanelRect, Is.Not.Null);
            var refSlot = menuPage.Find("newGame").rect;
            var panelLeft = menuPanelRect.anchoredPosition.x;
            var panelRight = panelLeft + menuPanelRect.sizeDelta.x;
            var panelTop = -menuPanelRect.anchoredPosition.y;
            var panelBottom = panelTop + menuPanelRect.sizeDelta.y;
            var prevBottom = -1f;
            foreach (var id in new[] { "story", "gallery", "cabinet", "settings", "quit" })
            {
                var r = menuPage.Find(id).rect;
                Assert.That(r.anchoredPosition.x, Is.EqualTo(refSlot.anchoredPosition.x).Within(0.01f), id + " x alignment");
                Assert.That(r.sizeDelta.x, Is.EqualTo(refSlot.sizeDelta.x).Within(0.01f), id + " width alignment");
                var top = -r.anchoredPosition.y;
                var bottom = top + r.sizeDelta.y;
                Assert.That(r.anchoredPosition.x, Is.GreaterThan(panelLeft + 4f), id + " inside MenuPanel left");
                Assert.That(r.anchoredPosition.x + r.sizeDelta.x, Is.LessThan(panelRight - 4f), id + " inside MenuPanel right");
                Assert.That(top, Is.GreaterThan(panelTop), id + " inside MenuPanel top");
                Assert.That(bottom, Is.LessThan(panelBottom - 4f), id + " inside MenuPanel bottom");
                if (prevBottom >= 0f)
                    Assert.That(top, Is.GreaterThan(prevBottom + 1f), id + " no overlap with previous button");
                prevBottom = bottom;
            }
            yield return null;
            CaptureEvidence("main-menu-with-gallery.png");
        }

        private void CaptureEvidence(string fileName, bool includeCinematicCanvas = false)
        {
            var dir = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            if (string.IsNullOrWhiteSpace(dir) || testCamera == null || canvas == null) return;
            var outDir = Path.Combine(dir, "item3-extras");
            Directory.CreateDirectory(outDir);

            const int width = 1920;
            const int height = 1080;
            var rootCanvas = canvas.GetComponent<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            var viewRect = (RectTransform)view.transform;
            Canvas cineCanvas = null;
            RenderMode oldCineMode = RenderMode.ScreenSpaceOverlay;
            Camera oldCineCam = null;
            float oldCinePlane = 100f;
            if (includeCinematicCanvas)
            {
                var found = view.transform.Find("CinematicCanvas");
                if (found != null) cineCanvas = found.GetComponent<Canvas>();
            }

            var oldMode = rootCanvas.renderMode;
            var oldCam = rootCanvas.worldCamera;
            var oldPlane = rootCanvas.planeDistance;
            var oldScale = rootCanvas.scaleFactor;
            var oldScalerEnabled = scaler != null && scaler.enabled;
            var oldViewAnchorMin = viewRect.anchorMin;
            var oldViewAnchorMax = viewRect.anchorMax;
            var oldViewPivot = viewRect.pivot;
            var oldViewPos = viewRect.anchoredPosition;
            var oldViewSize = viewRect.sizeDelta;
            var oldViewScale = viewRect.localScale;
            var oldActive = RenderTexture.active;

            var rt = new RenderTexture(width, height, 24);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                if (scaler != null) scaler.enabled = false;
                testCamera.targetTexture = rt;
                testCamera.aspect = (float)width / height;

                // Mirror IntegerPixelCanvas at 1920x1080 (rootScaleFactor = 3, viewRect.localScale = 1/3)
                // so dynamic Text glyphs rasterize crisply at 3x resolution.
                rootCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                rootCanvas.worldCamera = testCamera;
                rootCanvas.planeDistance = 6f;
                rootCanvas.scaleFactor = 3f;
                viewRect.anchorMin = viewRect.anchorMax = viewRect.pivot = new Vector2(0.5f, 0.5f);
                viewRect.sizeDelta = new Vector2(width, height);
                viewRect.anchoredPosition = Vector2.zero;
                viewRect.localScale = Vector3.one / 3f;

                if (cineCanvas != null)
                {
                    oldCineMode = cineCanvas.renderMode;
                    oldCineCam = cineCanvas.worldCamera;
                    oldCinePlane = cineCanvas.planeDistance;
                    cineCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    cineCanvas.worldCamera = testCamera;
                    cineCanvas.planeDistance = 4f;
                    player.SyncViewportLayout();
                }

                foreach (var txt in view.GetComponentsInChildren<Text>(true))
                    txt.SetAllDirty();
                Canvas.ForceUpdateCanvases();
                testCamera.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, fileName), tex.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = oldActive;
                testCamera.targetTexture = null;
                rootCanvas.renderMode = oldMode;
                rootCanvas.worldCamera = oldCam;
                rootCanvas.planeDistance = oldPlane;
                rootCanvas.scaleFactor = oldScale;
                viewRect.anchorMin = oldViewAnchorMin;
                viewRect.anchorMax = oldViewAnchorMax;
                viewRect.pivot = oldViewPivot;
                viewRect.anchoredPosition = oldViewPos;
                viewRect.sizeDelta = oldViewSize;
                viewRect.localScale = oldViewScale;
                if (scaler != null) scaler.enabled = oldScalerEnabled;
                if (cineCanvas != null)
                {
                    cineCanvas.renderMode = oldCineMode;
                    cineCanvas.worldCamera = oldCineCam;
                    cineCanvas.planeDistance = oldCinePlane;
                    player.SyncViewportLayout();
                }
                foreach (var txt in view.GetComponentsInChildren<Text>(true))
                    txt.SetAllDirty();
                Canvas.ForceUpdateCanvases();
                rt.Release();
                Object.Destroy(rt);
                Object.Destroy(tex);
            }
        }

        private static void Click(Button button)
        {
            Assert.That(button != null && button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, button != null ? button.name : "null");
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), button.name);
            Assert.That(hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform), Is.True,
                button.name + " covered by " + hits[0].gameObject.name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private IEnumerator Settle()
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (view != null && view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            if (view != null) Assert.That(view.ScreenTransitionBlocked, Is.False);
        }
    }
}
#endif
