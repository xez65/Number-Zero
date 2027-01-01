#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class V20GameplayPlayModeTests
    {
        private Day1Bootstrap boot;
        private GameObject uiCaptureCamObj;
        private Camera uiCaptureCam;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MobileLayoutRuntime.ClearTestSimulation();
            if (uiCaptureCamObj != null) Object.Destroy(uiCaptureCamObj);
            uiCaptureCamObj = null;
            uiCaptureCam = null;
            if (boot != null)
            {
                var scene = boot.gameObject.scene;
                SceneManager.SetActiveScene(SceneManager.CreateScene("V20Cleanup"));
                yield return SceneManager.UnloadSceneAsync(scene);
                boot = null;
            }
            yield return null;
        }

        private IEnumerator LoadFreshScene()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;
            yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            Assert.That(boot.View, Is.Not.Null);
            Assert.That(boot.View.FormalServicePage, Is.Not.Null);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ShadersCompileWithoutErrorOrMagenta()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            var shaderPaths = new[]
            {
                "Assets/NeonTeahouse/Resources/UI/OpeningLanternLight.shader",
                "Assets/NeonTeahouse/Resources/UI/TeaCupFluid.shader",
            };
            var previousAsync = ShaderUtil.allowAsyncCompilation;
            var previousTarget = RenderTexture.active;
            var rt = new RenderTexture(64, 64, 0);
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                foreach (var path in shaderPaths)
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                    Assert.That(shader, Is.Not.Null, path);
                    Assert.That(shader.isSupported, Is.True, path);
                    Assert.That(ShaderUtil.ShaderHasError(shader), Is.False, path);
                    var mat = new Material(shader);
                    try
                    {
                        if (path.Contains("TeaCupFluid")) mat.SetFloat("_FillLevel", 0.7f);
                        Graphics.Blit(Texture2D.whiteTexture, rt, mat);
                        yield return null;
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                        tex.Apply();
                        Assert.That(tex.GetPixels32().Any(c => c.r > 240 && c.b > 240 && c.g < 20),
                            Is.False, "Unexpected missing-shader magenta on " + path);
                    }
                    finally { Object.Destroy(mat); }
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = previousAsync;
                RenderTexture.active = previousTarget;
                rt.Release(); Object.Destroy(rt); Object.Destroy(tex);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OpeningRitualLightsLanternFansHearthAndPersists()
        {
            yield return LoadFreshScene();
            boot.View.NewGameButton.onClick.Invoke();
            yield return null;
            Assert.That(boot.View.OpeningRitualActive, Is.True);
            var ritual = boot.View.OpeningRitual;
            Assert.That(ritual.ShaderBound, Is.True);
            Assert.That(ritual.LanternLit, Is.False);
            Assert.That(ritual.LanternUv.x, Is.EqualTo(0.0625f).Within(0.005f));
            Assert.That(ritual.LanternUv.y, Is.EqualTo(0.8667f).Within(0.005f));
            Assert.That(ritual.HearthUv.x, Is.EqualTo(0.0938f).Within(0.005f));
            Assert.That(ritual.HearthUv.y, Is.EqualTo(0.2139f).Within(0.005f));
            yield return null;
            var lowTempVerts = ritual.SparksGraphic.LastVertexCount;

            ritual.LanternButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(ritual.LanternLit, Is.True);
            Assert.That(ritual.LightRadius, Is.GreaterThan(0.25f));

            ritual.FanHearth();
            ritual.FanHearth();
            ritual.FanHearth();
            yield return null;
            Assert.That(ritual.SparksGraphic.LastVertexCount, Is.GreaterThan(lowTempVerts),
                "Looping hearth flames, sparks, and kettle steam must increase mesh complexity as temperature rises.");

            for (var i = 0; i < 3; i++)
            {
                if (!ritual.IsActive) break;
                ritual.FanHearth();
                yield return null;
            }
            Assert.That(ritual.HearthTemperature, Is.GreaterThanOrEqualTo(OpeningTeahouseRitualOverlay.TargetHearthTemp));
            var waitEnd = Time.realtimeSinceStartup + 1.5f;
            while (ritual.IsActive && Time.realtimeSinceStartup < waitEnd) yield return null;
            Assert.That(ritual.IsActive, Is.False);
            Assert.That(boot.Flow.Snapshot.openingRitualCompleted, Is.True);

            // Round-trip save JSON preserves openingRitualCompleted and all v2.0 append-only fields
            var copy = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(boot.Flow.Snapshot));
            Assert.That(copy.openingRitualCompleted, Is.True);
            Assert.That(copy.discoveredHotspotClues, Is.Not.Null);
            Assert.That(copy.decodedRadioDays, Is.Not.Null);
            Assert.That(copy.solvedDeductionDays, Is.Not.Null);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator VoiceExpansionAndLipSyncDriveWaveformAndMouth()
        {
            yield return LoadFreshScene();
            boot.View.NewGameButton.onClick.Invoke();
            yield return null;
            if (boot.View.OpeningRitualActive) boot.View.OpeningRitual.Skip();
            yield return null;

            Assert.That(boot.VoiceLipSync, Is.Not.Null);
            var waveform = boot.View.GetComponentInChildren<VoiceWaveformGraphic>(true);
            Assert.That(waveform, Is.Not.Null);

            // Drive deterministic RMS amplitude and confirm mouth state & waveform levels react
            boot.VoiceLipSync.SetTestOverride(true, "taki", 0.22f);
            yield return null;
            Assert.That(boot.VoiceLipSync.IsVoiceActive, Is.True);
            Assert.That(boot.VoiceLipSync.MouthState, Is.EqualTo(2));
            Assert.That(boot.VoiceLipSync.GetBar(2), Is.GreaterThan(0.05f));
            boot.VoiceLipSync.ClearTestOverride();
            yield return null;
            Assert.That(boot.VoiceLipSync.IsVoiceActive, Is.False);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator HotspotsPauseAutoReadLogCluesAndTrackGaze()
        {
            yield return LoadFreshScene();
            boot.View.NewGameButton.onClick.Invoke();
            yield return null;
            if (boot.View.OpeningRitualActive) boot.View.OpeningRitual.Skip();
            yield return ReadToReady();

            Assert.That(boot.View.HotspotLayer, Is.Not.Null);
            Assert.That(boot.View.HotspotLayer.HotspotCount, Is.EqualTo(5));
            Assert.That(boot.View.GazeTracker, Is.Not.Null);

            boot.View.HotspotLayer.TriggerHotspot("lantern");
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(boot.View.HotspotLayer.BubbleVisible, Is.True);
            Assert.That(boot.Flow.Snapshot.discoveredHotspotClues, Does.Contain("day1.lantern"));
            Assert.That(boot.View.GazeTracker.CurrentGazeNormalized.sqrMagnitude, Is.GreaterThan(0.01f));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator GongfuTeaThermalFluidAndBackroomWorkshopsWork()
        {
            yield return LoadFreshScene();
            boot.View.NewGameButton.onClick.Invoke();
            yield return null;
            if (boot.View.OpeningRitualActive) boot.View.OpeningRitual.Skip();
            yield return ReadToReady();

            // Observe + Converse -> Brewing
            boot.View.ObserveButton.onClick.Invoke();
            yield return ReadToReady();
            boot.View.ConversationButton.onClick.Invoke();
            yield return ReadToReady();
            boot.View.BrewButton.onClick.Invoke();
            yield return ReadUntilPhase(Day1Phase.Brewing);

            var thermal = boot.View.TeaThermalController;
            Assert.That(thermal, Is.Not.Null);
            Assert.That(thermal.FluidGraphic, Is.Not.Null);
            Assert.That(thermal.FluidGraphic.ShaderBound, Is.True);
            var startTemp = boot.Flow.Snapshot.teaPreparation != null && boot.Flow.Snapshot.teaPreparation.version == 1
                ? boot.Flow.Snapshot.teaPreparation.temperature : 80;
            thermal.HeatButton.onClick.Invoke();
            yield return null;
            Assert.That(boot.Flow.Snapshot.teaPreparation.temperature, Is.EqualTo(Mathf.Clamp(startTemp + 2, 70, 90)));
            thermal.CoolButton.onClick.Invoke();
            yield return null;
            Assert.That(boot.Flow.Snapshot.teaPreparation.temperature, Is.EqualTo(startTemp));

            // Backroom workshops
            var backroomState = boot.Flow.Snapshot;
            backroomState.phase = Day1Phase.Backroom;
            backroomState.observed = true;
            backroomState.conversationResolved = true;
            backroomState.brewed = true;
            backroomState.grade = "A";
            backroomState.selectedBaseId = "white";
            backroomState.selectedAddonId = "osmanthus";
            backroomState.temperature = 80;
            backroomState.steepSeconds = 45;
            boot.View.Render(backroomState, boot.Content);
            yield return WaitSettled();

            Assert.That(boot.View.BackroomRadioButton, Is.Not.Null);
            Assert.That(boot.View.BackroomRadioButton.gameObject.activeInHierarchy, Is.True);
            Assert.That(boot.View.BackroomDeductionButton.gameObject.activeInHierarchy, Is.True);

            // Opening Radio minigame: first-time intro shows, persists, and does not repeat on reopen
            boot.View.OpenRadioMinigame();
            yield return null;
            var radio = boot.View.RadioMinigame;
            Assert.That(radio.IsOpen, Is.True);
            Assert.That(radio.IntroVisible, Is.True);
            Assert.That(radio.SourceLabel.text, Does.Contain("藏本院"));
            radio.IntroDismissButton.onClick.Invoke();
            yield return null;
            Assert.That(radio.IntroVisible, Is.False);
            Assert.That(boot.Flow.Snapshot.seenModuleIntros, Does.Contain("radio"));
            radio.SetTuning(radio.TargetFreqNorm, radio.TargetPhaseNorm);
            radio.StepSimulation(1.3f);
            yield return null;
            Assert.That(radio.IsDecoded, Is.True);
            Assert.That(boot.Flow.Snapshot.decodedRadioDays, Does.Contain(1));
            radio.Close();
            yield return null;

            // Deduction Pinboard: intro persists, mystery header visible, smart 1-hit mistake feedback, then solve
            boot.View.OpenDeductionBoard();
            yield return null;
            var board = boot.View.DeductionBoard;
            Assert.That(board.IsOpen, Is.True);
            Assert.That(board.IntroVisible, Is.True);
            Assert.That(board.MysteryQuestionText.text, Does.Contain("今夜疑点"));
            board.IntroDismissButton.onClick.Invoke();
            yield return null;
            Assert.That(board.IntroVisible, Is.False);
            Assert.That(boot.Flow.Snapshot.seenModuleIntros, Does.Contain("deduction"));
            Assert.That(board.CardCount, Is.EqualTo(5));
            Assert.That(board.SelectCard(board.CorePairA), Is.True);
            Assert.That(board.SelectCard("d1_wind"), Is.False);
            Assert.That(board.StatusText.text, Does.Contain("命中其一"));
            Assert.That(board.SelectCard(board.CorePairA), Is.True);
            Assert.That(board.SelectCard(board.CorePairB), Is.True);
            Assert.That(board.IsSolved, Is.True);
            Assert.That(board.WireGraphic.EdgeCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(boot.Flow.Snapshot.solvedDeductionDays, Does.Contain(1));
            board.Close();
            yield return null;

            // Reopen radio/deduction: intro stays dismissed, round-trip JSON preserves seenModuleIntros
            boot.View.OpenDeductionBoard();
            yield return null;
            Assert.That(board.IntroVisible, Is.False);
            board.Close();
            var roundTrip = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(boot.Flow.Snapshot));
            Assert.That(roundTrip.seenModuleIntros, Does.Contain("radio").And.Contain("deduction"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator CaptureV20VisualQaScreenshotsIfRequested()
        {
            var outDir = Environment.GetEnvironmentVariable("NEON_V20_EVIDENCE_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                Assert.Pass("Set NEON_V20_EVIDENCE_DIR to capture PC & Mobile v2.0 QA screenshots.");
                yield break;
            }
            Directory.CreateDirectory(outDir);

            // PC 1920x1080 captures
            yield return CaptureAllScreens(outDir, "pc", 1920, 1080, false);

            // Mobile 2400x1080 captures
            yield return CaptureAllScreens(outDir, "mobile", 2400, 1080, true);
        }

        private IEnumerator CaptureAllScreens(string outDir, string prefix, int w, int h, bool mobile)
        {
            if (mobile) MobileLayoutRuntime.SetTestSimulation(true, w, h, new Rect(88f, 40f, 2312f, 1040f), dpi: 440f);
            else MobileLayoutRuntime.SetTestSimulation(false, w, h, new Rect(0, 0, w, h), dpi: 96f);

            yield return LoadFreshScene();
            var canvas = boot.View.GetComponentInParent<Canvas>().rootCanvas;
            var pixelCanvas = canvas.GetComponent<IntegerPixelCanvas>();
            Assert.That(pixelCanvas, Is.Not.Null);
            var worldCam = pixelCanvas.worldCamera != null ? pixelCanvas.worldCamera : Camera.main;
            Assert.That(worldCam, Is.Not.Null);
            var bgPresenter = Object.FindAnyObjectByType<NarrativeBackgroundPresenter>(FindObjectsInactive.Include);
            pixelCanvas.Refresh(true);
            pixelCanvas.RefreshAmbientWingsNow();

            // 1. Opening Ritual (lantern lit from real globe + 3-layer flames + kettle steam)
            boot.View.NewGameButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.20f);
            boot.View.OpeningRitual.LanternButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.95f);
            boot.View.OpeningRitual.FanHearth();
            boot.View.OpeningRitual.FanHearth();
            boot.View.OpeningRitual.FanHearth();
            yield return new WaitForSecondsRealtime(0.25f);
            for (var f = 0; f < 4; f++) yield return null;
            Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_01_opening_ritual.png"), w, h);
            boot.View.OpeningRitual.Skip();
            yield return WaitSettled();

            // 2. Service Hall + Hotspot Bubble + Auto-Read countdown + Voice Waveform
            yield return ReadToReady();
            boot.View.HotspotLayer.TriggerHotspot("lantern");
            boot.VoiceLipSync.SetTestOverride(true, "suyo", 0.24f);
            yield return new WaitForSecondsRealtime(0.2f);
            for (var f = 0; f < 4; f++) yield return null;
            Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_02_hotspot_gaze_waveform.png"), w, h);
            boot.VoiceLipSync.ClearTestOverride();
            boot.View.HotspotLayer.DismissBubble();

            // 3. Gongfu Tea Fluid Shader Workspace
            boot.View.ObserveButton.onClick.Invoke();
            yield return ReadToReady();
            boot.View.ConversationButton.onClick.Invoke();
            yield return ReadToReady();
            boot.View.BrewButton.onClick.Invoke();
            yield return ReadUntilPhase(Day1Phase.Brewing);
            var leaf = boot.View.FormalServicePage.leaves[0];
            leaf.onClick.Invoke();
            boot.View.PreparationActionButton.onClick.Invoke(); // pour
            yield return new WaitForSecondsRealtime(0.45f);
            for (var f = 0; f < 4; f++) yield return null;
            Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_03_gongfu_tea_fluid.png"), w, h);

            // 4. Auto-Read bar & Fast-Forward during Day 1 narrative
            var nState = boot.Flow.Snapshot;
            nState.phase = Day1Phase.Narrative;
            nState.narrativeCursor = new NarrativeCursor { sequenceId = "day1.opening", nodeId = boot.Content.narrative.Find("day1.opening").nodes[0].id };
            if (bgPresenter != null) bgPresenter.Refresh(boot.Content, nState);
            boot.View.Render(nState, boot.Content);
            yield return WaitSettled();
            boot.CharacterStage.Refresh(nState, boot.Content, boot.View, null, true);
            if (boot.View.ReadingControls != null)
            {
                boot.View.ReadingControls.automatic.onClick.Invoke();
                yield return new WaitForSecondsRealtime(1.35f);
            }
            for (var f = 0; f < 4; f++) yield return null;
            Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_04_autoread_fastforward.png"), w, h);
            if (boot.View.ReadingControls != null && boot.View.ReadingMode == DialogueReadingMode.Automatic)
                boot.View.ReadingControls.automatic.onClick.Invoke();

            // 5. Backroom Desk + Radio Oscilloscope
            var bState = boot.Flow.Snapshot;
            bState.phase = Day1Phase.Backroom;
            bState.observed = true; bState.conversationResolved = true; bState.brewed = true; bState.grade = "A";
            bState.selectedBaseId = "white"; bState.selectedAddonId = "osmanthus"; bState.temperature = 80; bState.steepSeconds = 45;
            if (bgPresenter != null) bgPresenter.Refresh(boot.Content, bState);
            boot.View.Render(bState, boot.Content);
            yield return WaitSettled();
            boot.CharacterStage.Refresh(bState, boot.Content, boot.View, null, true);
            boot.View.OpenRadioMinigame();
            yield return new WaitForSecondsRealtime(0.15f);
            boot.View.RadioMinigame.SetTuning(0.54f, 0.44f);
            boot.View.RadioMinigame.StepSimulation(0.8f);
            for (var f = 0; f < 4; f++) yield return null;
            Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_05_backroom_radio.png"), w, h);
            boot.View.RadioMinigame.Close();

            // 6. Backroom Deduction Pinboard (capture first-time intro card on PC, then solved pin-to-pin yarn)
            boot.View.OpenDeductionBoard();
            yield return new WaitForSecondsRealtime(0.15f);
            if (!mobile && boot.View.DeductionBoard.IntroVisible)
            {
                for (var f = 0; f < 3; f++) yield return null;
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_07_deduction_intro.png"), w, h);
            }
            boot.View.DeductionBoard.SelectCard(boot.View.DeductionBoard.CorePairA);
            boot.View.DeductionBoard.SelectCard(boot.View.DeductionBoard.CorePairB);
            yield return new WaitForSecondsRealtime(0.55f);
            for (var f = 0; f < 4; f++) yield return null;
            Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_06_backroom_deduction.png"), w, h);
            boot.View.DeductionBoard.Close();
        }

        private void Grab(Camera worldCam, Canvas rootCanvas, IntegerPixelCanvas pixelCanvas, string path, int width, int height)
        {
            if (uiCaptureCam == null)
            {
                uiCaptureCamObj = new GameObject("V20QaUiCamera", typeof(Camera));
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

                foreach (var txt in boot.View.GetComponentsInChildren<Text>(true))
                    txt.SetAllDirty();
                Canvas.ForceUpdateCanvases();
                uiCaptureCam.Render();

                RenderTexture.active = rtFinal;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();

                File.WriteAllBytes(path, tex.EncodeToPNG());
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

        private IEnumerator WaitSettled()
        {
            var deadline = Time.realtimeSinceStartup + 2.5f;
            while (boot != null && boot.View != null && (boot.View.ScreenTransitionBlocked || boot.View.StageTransitionAwaitingBlack) && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
        }

        private IEnumerator ReadToReady()
        {
            var guard = 0;
            while (boot.Flow.Snapshot.Phase == Day1Phase.Narrative || boot.Flow.Snapshot.Phase == Day1Phase.Intro)
            {
                Assert.That(++guard, Is.LessThan(1500));
                if (boot.Cinematics != null && boot.Cinematics.IsBlocking)
                {
                    var btnName = boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue";
                    var btn = boot.View.GetComponentsInChildren<Button>(true).FirstOrDefault(x => x.name == btnName);
                    if (btn != null && btn.gameObject.activeInHierarchy) btn.onClick.Invoke();
                }
                else if (!boot.View.ScreenTransitionBlocked)
                {
                    var node = NarrativeSequencePlayer.Current(boot.Content, boot.Flow.Snapshot);
                    if (node != null && node.kind == "choice")
                        boot.View.ChoiceButtons.First(x => x.gameObject.activeInHierarchy).onClick.Invoke();
                    else if (boot.View.AdvanceButton.gameObject.activeInHierarchy && boot.View.AdvanceButton.interactable)
                        boot.View.AdvanceButton.onClick.Invoke();
                }
                yield return null;
            }
            yield return WaitSettled();
        }

        private IEnumerator ReadUntilPhase(Day1Phase target)
        {
            var guard = 0;
            while (boot.Flow.Snapshot.Phase != target)
            {
                Assert.That(++guard, Is.LessThan(500));
                if (boot.Cinematics != null && boot.Cinematics.IsBlocking)
                {
                    var btnName = boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue";
                    var btn = boot.View.GetComponentsInChildren<Button>(true).FirstOrDefault(x => x.name == btnName);
                    if (btn != null && btn.gameObject.activeInHierarchy) btn.onClick.Invoke();
                }
                else if (!boot.View.ScreenTransitionBlocked)
                {
                    var node = NarrativeSequencePlayer.Current(boot.Content, boot.Flow.Snapshot);
                    if (node != null && node.kind == "choice")
                        boot.View.ChoiceButtons.First(x => x.gameObject.activeInHierarchy).onClick.Invoke();
                    else if (boot.View.AdvanceButton.gameObject.activeInHierarchy && boot.View.AdvanceButton.interactable)
                        boot.View.AdvanceButton.onClick.Invoke();
                }
                yield return null;
            }
            yield return WaitSettled();
        }
    }
}
#endif
