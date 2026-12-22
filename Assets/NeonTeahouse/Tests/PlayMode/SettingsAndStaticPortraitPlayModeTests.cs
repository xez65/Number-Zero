#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NeonTeahouse.Audio;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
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
    public sealed class SettingsAndStaticPortraitPlayModeTests
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private GameObject uiCaptureCamObj;
        private Camera uiCaptureCam;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MobileLayoutRuntime.ClearTestSimulation();
            if (uiCaptureCamObj != null) Object.Destroy(uiCaptureCamObj);
            uiCaptureCamObj = null;
            uiCaptureCam = null;

            var empty = SceneManager.CreateScene("SettingsStaticCleanup_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc.IsValid() && sc != empty && sc.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(sc);
            }
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RedesignedSettingsAndStaticDifferentialPortraits_SwitchCleanlyAndCaptureBothPlatforms()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;

            var boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            var view = boot.View;
            Assert.That(view, Is.Not.Null);
            var rootCanvas = view.GetComponentInParent<Canvas>().rootCanvas;
            var pixelCanvas = rootCanvas.GetComponent<IntegerPixelCanvas>();
            Assert.That(pixelCanvas, Is.Not.Null);
            var worldCam = pixelCanvas.worldCamera != null ? pixelCanvas.worldCamera : Camera.main;
            Assert.That(worldCam, Is.Not.Null);
            var bgPresenter = Object.FindAnyObjectByType<NarrativeBackgroundPresenter>(FindObjectsInactive.Include);
            var cinematics = boot.Cinematics;
            Assert.That(cinematics, Is.Not.Null);

            cinematics.ResetSession();
            boot.enabled = false;

            var content = boot.Content;
            var settings = view.FormalSettingsPage;
            Assert.That(settings, Is.Not.Null);

            // Verify 4-slider audio layout + 3 display mode buttons + 2 scale buttons + reduced motion label
            view.RefreshFormalUtilityPages();
            view.ApplySettings(new Day1Settings { presenterMode = PresenterMode.FramePrimary, autosave = true, tips = true });
            view.ApplyDisplayPreferences(new DisplayPreferences
            {
                WindowMode = DisplayWindowMode.FullScreenWindow,
                fillScreen = false,
                Preset = TextSpeedPreset.Normal
            });
            view.OpenSettings();
            yield return Settle(view);

            var audioPanel = settings.GetComponentInChildren<AudioSettingsPanel>(true);
            if (audioPanel != null)
            {
                var sliders = audioPanel.GetComponentsInChildren<Slider>(true);
                Assert.That(sliders.Length, Is.EqualTo(4), "Redesigned settings page must have exactly 4 audio sliders.");
            }
            var motionLabel = settings.Find("motionLabel");
            Assert.That(motionLabel != null && motionLabel.rect.GetComponentInChildren<Text>(true).text == "减少画面动效", Is.True,
                "Motion toggle label must read 减少画面动效.");
            Assert.That(view.DisplayModeExclusiveButton.GetComponentInChildren<Text>(true).text, Is.EqualTo("全屏"));
            Assert.That(view.DisplayModeBorderlessButton.GetComponentInChildren<Text>(true).text, Is.EqualTo("全屏窗口"));
            Assert.That(view.DisplayModeWindowedButton.GetComponentInChildren<Text>(true).text, Is.EqualTo("窗口"));
            Assert.That(view.ScaleModeFillButton.GetComponentInChildren<Text>(true).text, Is.EqualTo("铺满画面"));
            Assert.That(view.ScaleModePixelButton.GetComponentInChildren<Text>(true).text, Is.EqualTo("原比例像素"));
            Assert.That(view.DisplayModeBorderlessButton.GetComponentInChildren<FormalPixelBorder>(true).marked, Is.True);
            Assert.That(view.ScaleModePixelButton.GetComponentInChildren<FormalPixelBorder>(true).marked, Is.True);

            var modeFrameBtn = settings.Find("modeFrame").rect.GetComponentInChildren<Button>(true);
            var modeStaticBtn = settings.Find("modeStatic").rect.GetComponentInChildren<Button>(true);
            Assert.That(modeFrameBtn.GetComponentInChildren<Text>(true).text, Is.EqualTo("动态"));
            Assert.That(modeStaticBtn.GetComponentInChildren<Text>(true).text, Is.EqualTo("静态"));

            // Ensure desktop capture
            MobileLayoutRuntime.SetTestSimulation(false, 1920, 1080, new Rect(0, 0, 1920, 1080), dpi: 96f);
            view.RefreshFormalUtilityPages();
            pixelCanvas.Refresh(true);
            yield return Settle(view);
            CaptureIfRequested(worldCam, rootCanvas, pixelCanvas, view, cinematics, "pc-1920x1080-settings.png", 1920, 1080);

            // Capture mobile settings (2400x1080)
            MobileLayoutRuntime.SetTestSimulation(true, 2400, 1080, new Rect(88f, 40f, 2312f, 1040f), dpi: 440f);
            view.RefreshFormalUtilityPages();
            pixelCanvas.Refresh(true);
            pixelCanvas.RefreshAmbientWingsNow();
            yield return Settle(view);
            Assert.That(settings.Find("displayMode").rect.gameObject.activeSelf, Is.False);
            Assert.That(settings.Find("displayModeBorderless").rect.gameObject.activeSelf, Is.False);
            Assert.That(settings.Find("displayModeWindowed").rect.gameObject.activeSelf, Is.False);
            Assert.That(settings.Find("scaleMode").rect.gameObject.activeSelf, Is.False);
            Assert.That(settings.Find("scaleModePixel").rect.gameObject.activeSelf, Is.False);
            CaptureIfRequested(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-settings.png", 2400, 1080);

            // Return to desktop 1920x1080 and close settings/menu
            MobileLayoutRuntime.SetTestSimulation(false, 1920, 1080, new Rect(0, 0, 1920, 1080), dpi: 96f);
            view.RefreshFormalUtilityPages();
            view.CloseSettings();
            view.CloseMenu();
            pixelCanvas.Refresh(true);
            yield return Settle(view);

            // 1. Dynamic mode on PC
            var dynamicSnap = new Day1Snapshot
            {
                campaignId = "settings-static-qa",
                campaignSchema = 1,
                day = 1,
                phase = Day1Phase.Ready,
                settings = new Day1Settings { presenterMode = PresenterMode.FramePrimary, autosave = true, tips = true }
            };
            if (bgPresenter != null) bgPresenter.Refresh(content, dynamicSnap);
            view.ApplySettings(dynamicSnap.settings);
            view.Render(dynamicSnap, content);
            yield return Settle(view);
            boot.CharacterStage.Refresh(dynamicSnap, content, view, null, true);
            for (var f = 0; f < 6; f++) yield return null;
            Assert.That(boot.CharacterStage.VisibleCharacterIds, Does.Contain("suyo"));
            var dynPixel = view.CharacterViewport.GetComponentInChildren<PixelCharacterPortrait>(false);
            Assert.That(dynPixel, Is.Not.Null, "Dynamic mode must render PixelCharacterPortrait.");
            CaptureIfRequested(worldCam, rootCanvas, pixelCanvas, view, cinematics, "pc-1920x1080-dynamic-service.png", 1920, 1080);

            // 2. Switch to Static mode on PC -> neutral differential portrait, zero breathing
            var staticSnap = new Day1Snapshot
            {
                campaignId = "settings-static-qa",
                campaignSchema = 1,
                day = 1,
                phase = Day1Phase.Ready,
                settings = new Day1Settings { presenterMode = PresenterMode.StaticOnly, autosave = true, tips = true }
            };
            view.ApplySettings(staticSnap.settings);
            view.Render(staticSnap, content);
            yield return Settle(view);
            boot.CharacterStage.Refresh(staticSnap, content, view, null, true);
            for (var f = 0; f < 6; f++) yield return null;
            Assert.That(boot.CharacterStage.VisibleCharacterIds, Does.Contain("suyo"));
            var activePixel = view.CharacterViewport.GetComponentInChildren<PixelCharacterPortrait>(false);
            Assert.That(activePixel, Is.Null, "Static mode must NOT show active PixelCharacterPortrait.");
            var staticActor = view.CharacterViewport.GetComponentInChildren<StaticPortraitActor>(false);
            Assert.That(staticActor, Is.Not.Null, "Static mode must render StaticPortraitActor.");
            Assert.That(staticActor.Outfit, Is.EqualTo("soyo-casual"));
            Assert.That(staticActor.CurrentVariant, Is.EqualTo("neutral"));

            var breathing = view.GetComponentInChildren<FormalServiceCharacterBreathing>(true);
            if (breathing != null)
            {
                breathing.RefreshTargets();
                breathing.SetSimulationTime(1.6f);
                Assert.That(breathing.BoundGraphicCount, Is.EqualTo(0), "Static mode must have zero breathing graphics bound.");
                Assert.That(breathing.CurrentBreathStretch, Is.EqualTo(0f));
            }
            CaptureIfRequested(worldCam, rootCanvas, pixelCanvas, view, cinematics, "pc-1920x1080-static-neutral.png", 1920, 1080);

            // 3. Switch differential portrait expression: neutral -> smile -> sad
            Assert.That(staticActor.ApplyCue("soyo/smile01", "soyo/smile01", CharacterExpression.Neutral), Is.True);
            Assert.That(staticActor.CurrentVariant, Is.EqualTo("smile"));
            for (var f = 0; f < 4; f++) yield return null;
            CaptureIfRequested(worldCam, rootCanvas, pixelCanvas, view, cinematics, "pc-1920x1080-static-smile.png", 1920, 1080);

            Assert.That(staticActor.ApplyCue("soyo/sad01", "soyo/sad01", CharacterExpression.Neutral), Is.True);
            Assert.That(staticActor.CurrentVariant, Is.EqualTo("sad"));

            // 4. Static mode on Mobile 2400x1080
            MobileLayoutRuntime.SetTestSimulation(true, 2400, 1080, new Rect(88f, 40f, 2312f, 1040f), dpi: 440f);
            staticActor.ApplyCue(null, "neutral", CharacterExpression.Neutral);
            pixelCanvas.Refresh(true);
            boot.CharacterStage.Refresh(staticSnap, content, view, null, true);
            pixelCanvas.RefreshAmbientWingsNow();
            for (var f = 0; f < 6; f++) yield return null;
            CaptureIfRequested(worldCam, rootCanvas, pixelCanvas, view, cinematics, "mobile-2400x1080-static-service.png", 2400, 1080);

            // 5. Switch back to Dynamic cleanly
            view.ApplySettings(dynamicSnap.settings);
            view.Render(dynamicSnap, content);
            yield return Settle(view);
            boot.CharacterStage.Refresh(dynamicSnap, content, view, null, true);
            for (var f = 0; f < 4; f++) yield return null;
            Assert.That(view.CharacterViewport.GetComponentInChildren<PixelCharacterPortrait>(false), Is.Not.Null);
            Assert.That(view.CharacterViewport.GetComponentInChildren<StaticPortraitActor>(false), Is.Null);
        }

        private void CaptureIfRequested(Camera worldCam, Canvas rootCanvas, IntegerPixelCanvas pixelCanvas,
            Day1View view, CinematicPlayer cinematics, string fileName, int width, int height)
        {
            var dir = Environment.GetEnvironmentVariable("NEON_CAPTURE_SETTINGS_QA_DIR");
            if (string.IsNullOrWhiteSpace(dir)) return;

            if (uiCaptureCam == null)
            {
                uiCaptureCamObj = new GameObject("SettingsQaUiCamera", typeof(Camera));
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

                uiCaptureCam.targetTexture = rtFinal;
                uiCaptureCam.rect = new Rect(0f, 0f, 1f, 1f);
                uiCaptureCam.aspect = (float)width / height;
                uiCaptureCam.clearFlags = CameraClearFlags.SolidColor;
                uiCaptureCam.backgroundColor = new Color(0.07f, 0.06f, 0.08f, 1f);

                bgBlitObj = new GameObject("SettingsQaWorldBackdrop", typeof(RectTransform), typeof(Canvas));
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

                foreach (var txt in view.GetComponentsInChildren<Text>(true))
                    txt.SetAllDirty();
                Canvas.ForceUpdateCanvases();
                uiCaptureCam.Render();

                RenderTexture.active = rtFinal;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();

                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, fileName), tex.EncodeToPNG());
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
                pixelCanvas.Refresh(true);
                Canvas.ForceUpdateCanvases();
                rtWorld.Release();
                rtFinal.Release();
                Object.Destroy(rtWorld);
                Object.Destroy(rtFinal);
                Object.Destroy(tex);
            }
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
