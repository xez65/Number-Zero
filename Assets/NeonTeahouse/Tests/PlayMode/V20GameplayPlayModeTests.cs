#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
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
        private bool previousReducedMotion;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousReducedMotion = GuiMotionPreferences.ReducedMotion;
            GuiMotionPreferences.SetReducedMotion(false, false);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GuiMotionPreferences.SetReducedMotion(previousReducedMotion, false);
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
            yield return ReadToReady();

            Assert.That(boot.VoiceLipSync, Is.Not.Null);
            var waveform = boot.View.GetComponentsInChildren<VoiceWaveformGraphic>(true)
                .FirstOrDefault(w => w.gameObject.activeInHierarchy);
            Assert.That(waveform, Is.Not.Null, "Expected an active VoiceWaveformGraphic in FormalServicePage.");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(waveform.LastVertexCount, Is.EqualTo(0), "Inactive waveform must emit 0 vertices.");

            // Drive deterministic RMS amplitude and confirm mouth state, bars, and peak-hold caps react
            boot.VoiceLipSync.SetTestOverride(true, "taki", 0.22f);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(boot.VoiceLipSync.IsVoiceActive, Is.True);
            Assert.That(boot.VoiceLipSync.MouthState, Is.EqualTo(2));
            Assert.That(boot.VoiceLipSync.GetBar(2), Is.GreaterThan(0.05f));
            Assert.That(waveform.LastVertexCount, Is.EqualTo(60),
                "Active VoiceWaveformGraphic should render 5 bars + 5 peak-hold caps + 5 baseline ticks (60 vertices).");
            Assert.That(waveform.GetPeakLevel(2), Is.GreaterThan(0.05f));

            // Spike high then drop amplitude while voice remains active: peak-hold caps drift smoothly down across frames
            boot.VoiceLipSync.SetTestOverride(true, "taki", 0.78f);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            var peakIdx = Enumerable.Range(0, VoiceLipSyncEnvelope.BarCount)
                .OrderByDescending(i => waveform.GetPeakLevel(i))
                .First();
            var highPeak = waveform.GetPeakLevel(peakIdx);
            Assert.That(highPeak, Is.GreaterThan(0.75f));
            boot.VoiceLipSync.SetTestOverride(true, "taki", 0.04f);
            yield return new WaitForSecondsRealtime(0.07f);
            Canvas.ForceUpdateCanvases();
            var waveHash1 = SampleGraphicMeshSignature(waveform, out var waveVerts1);
            var midPeak = waveform.GetPeakLevel(peakIdx);
            Assert.That(waveVerts1, Is.EqualTo(60));
            yield return new WaitForSecondsRealtime(0.16f);
            Canvas.ForceUpdateCanvases();
            var waveHash2 = SampleGraphicMeshSignature(waveform, out var waveVerts2);
            var lowerPeak = waveform.GetPeakLevel(peakIdx);
            Assert.That(waveVerts2, Is.EqualTo(60));
            Assert.That(lowerPeak, Is.LessThan(midPeak),
                "VoiceWaveformGraphic peak-hold level should decay smoothly after amplitude drops.");
            Assert.That(waveHash2, Is.Not.EqualTo(waveHash1),
                "VoiceWaveformGraphic peak-hold caps should animate smoothly as levels drop.");

            // ReducedMotion freezes active waveform + peak caps to a static frame
            GuiMotionPreferences.SetReducedMotion(true, false);
            yield return null;
            yield return null;
            var reducedWaveHash1 = SampleGraphicMeshSignature(waveform, out var reducedWaveVerts);
            Assert.That(reducedWaveVerts, Is.EqualTo(60));
            yield return new WaitForSecondsRealtime(0.18f);
            var reducedWaveHash2 = SampleGraphicMeshSignature(waveform, out _);
            Assert.That(reducedWaveHash2, Is.EqualTo(reducedWaveHash1),
                "VoiceWaveformGraphic must freeze cleanly under ReducedMotion.");
            GuiMotionPreferences.SetReducedMotion(false, false);

            boot.VoiceLipSync.ClearTestOverride();
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(boot.VoiceLipSync.IsVoiceActive, Is.False);
            Assert.That(waveform.LastVertexCount, Is.EqualTo(0), "Waveform must return to 0 vertices once voice stops.");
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

            // Undiscovered hotspot reticle continuously animates star glint + orbiting motes
            var hearthReticle = boot.View.HotspotLayer.GetHotspotReticle("hearth");
            var lanternReticle = boot.View.HotspotLayer.GetHotspotReticle("lantern");
            Assert.That(hearthReticle, Is.Not.Null);
            Assert.That(lanternReticle, Is.Not.Null);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(hearthReticle.LastVertexCount, Is.GreaterThan(0));
            var reticleT0 = hearthReticle.LastTimeSec;
            var reticleHash0 = SampleGraphicMeshSignature(hearthReticle, out _);
            yield return new WaitForSecondsRealtime(0.28f);
            var reticleT1 = hearthReticle.LastTimeSec;
            var reticleHash1 = SampleGraphicMeshSignature(hearthReticle, out _);
            Assert.That(reticleT1, Is.GreaterThan(reticleT0), "SceneHotspotReticleGraphic time must advance continuously.");
            Assert.That(reticleHash1, Is.Not.EqualTo(reticleHash0),
                "Undiscovered SceneHotspotReticleGraphic mesh must evolve continuously across frames.");

            // Click triggers expanding diamond ripple that spikes vertices and decays cleanly
            boot.View.HotspotLayer.TriggerHotspot("lantern");
            Canvas.ForceUpdateCanvases();
            Assert.That(lanternReticle.LastClickRipple01, Is.GreaterThan(0.5f));
            var rippleStartVerts = lanternReticle.LastVertexCount;
            var rippleHash0 = SampleGraphicMeshSignature(lanternReticle, out _);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(boot.View.HotspotLayer.BubbleVisible, Is.True);
            Assert.That(boot.Flow.Snapshot.discoveredHotspotClues, Does.Contain("day1.lantern"));
            Assert.That(boot.View.GazeTracker.CurrentGazeNormalized.sqrMagnitude, Is.GreaterThan(0.01f));
            Assert.That(lanternReticle.LastClickRipple01, Is.GreaterThan(0.05f).And.LessThan(0.95f));
            var rippleHash1 = SampleGraphicMeshSignature(lanternReticle, out _);
            Assert.That(rippleHash1, Is.Not.EqualTo(rippleHash0), "Click diamond ripple must expand across frames.");

            yield return new WaitForSecondsRealtime(0.55f);
            Canvas.ForceUpdateCanvases();
            Assert.That(lanternReticle.LastClickRipple01, Is.LessThanOrEqualTo(0.01f), "Click ripple must decay cleanly.");
            Assert.That(lanternReticle.LastVertexCount, Is.GreaterThan(0).And.LessThan(rippleStartVerts),
                "Discovered reticle should settle to gentle low-priority sage glint after ripple finishes.");

            // ReducedMotion freezes reticle animations cleanly
            GuiMotionPreferences.SetReducedMotion(true, false);
            yield return null;
            yield return null;
            var reducedReticleHash1 = SampleGraphicMeshSignature(hearthReticle, out var reducedReticleVerts);
            Assert.That(reducedReticleVerts, Is.GreaterThan(0));
            yield return new WaitForSecondsRealtime(0.20f);
            var reducedReticleHash2 = SampleGraphicMeshSignature(hearthReticle, out _);
            Assert.That(reducedReticleHash2, Is.EqualTo(reducedReticleHash1),
                "SceneHotspotReticleGraphic must freeze cleanly under ReducedMotion.");
            GuiMotionPreferences.SetReducedMotion(false, false);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator TeaBaseAndAddonLiquorColorsDifferentiateAndDarkenProperly()
        {
            float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

            var white = GongfuTeaThermalController.ResolveLiquorColor("white", null);
            var longjing = GongfuTeaThermalController.ResolveLiquorColor("longjing", null);
            var oolong = GongfuTeaThermalController.ResolveLiquorColor("oolong", null);
            var black = GongfuTeaThermalController.ResolveLiquorColor("black", null);

            // Base tea luminance ordering: white > longjing > oolong > black (genuinely dark red-brown)
            Assert.That(Lum(white), Is.GreaterThan(Lum(longjing)));
            Assert.That(Lum(longjing), Is.GreaterThan(Lum(oolong)));
            Assert.That(Lum(oolong), Is.GreaterThan(Lum(black)));
            Assert.That(Lum(black), Is.LessThan(0.20f), "Black tea must be genuinely dark.");
            Assert.That(black.r, Is.GreaterThan(black.g * 2.5f).And.GreaterThan(black.b * 3.0f));

            // Specific tea + addon combinations
            var whiteOsm = GongfuTeaThermalController.ResolveLiquorColor("white", "osmanthus");
            var longjingMint = GongfuTeaThermalController.ResolveLiquorColor("longjing", "mint");
            var oolongPeel = GongfuTeaThermalController.ResolveLiquorColor("oolong", "aged_peel");
            var blackHoney = GongfuTeaThermalController.ResolveLiquorColor("black", "honey");

            Assert.That(longjingMint.g, Is.GreaterThan(longjingMint.r * 1.4f).And.GreaterThan(longjingMint.b * 1.4f),
                "Longjing + mint must be distinctly green-dominant.");
            Assert.That(Lum(oolongPeel), Is.LessThan(0.28f), "Oolong + aged_peel must be rich dark amber-brown.");
            Assert.That(oolongPeel.r, Is.GreaterThan(oolongPeel.g).And.GreaterThan(oolongPeel.b * 3.0f));
            Assert.That(Lum(blackHoney), Is.LessThan(0.16f).And.LessThan(Lum(white) * 0.25f).And.LessThan(Lum(whiteOsm) * 0.25f),
                "Black + honey must be dramatically darker than white and white + osmanthus.");
            Assert.That(blackHoney.r, Is.GreaterThan(blackHoney.g * 2.0f).And.GreaterThan(blackHoney.b * 4.0f));

            // Pigmented dark addons (honey, aged_peel) must strictly darken every tea base
            foreach (var baseId in new[] { "white", "longjing", "oolong", "black" })
            {
                var baseCol = GongfuTeaThermalController.ResolveLiquorColor(baseId, null);
                var withHoney = GongfuTeaThermalController.ResolveLiquorColor(baseId, "honey");
                var withPeel = GongfuTeaThermalController.ResolveLiquorColor(baseId, "aged_peel");
                Assert.That(Lum(withHoney), Is.LessThan(Lum(baseCol)),
                    "Honey must darken base tea " + baseId);
                Assert.That(Lum(withPeel), Is.LessThan(Lum(baseCol)),
                    "Aged peel must darken base tea " + baseId);
            }

            yield return null;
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
            Assert.That(thermal.OverlayGraphic, Is.Not.Null);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            var prepVerts = thermal.OverlayGraphic.LastVertexCount;
            Assert.That(prepVerts, Is.GreaterThan(0),
                "GongfuTeaOverlayGraphic must render under-saucer charcoal embers during Preparing.");
            Assert.That(thermal.IsTeapotVisible, Is.False, "Teapot must remain hidden before pouring starts.");
            Assert.That(thermal.VisualFillLevel, Is.LessThanOrEqualTo(0.001f));
            var teaPrepHash1 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out _);
            yield return new WaitForSecondsRealtime(0.22f);
            var teaPrepHash2 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out _);
            Assert.That(teaPrepHash2, Is.Not.EqualTo(teaPrepHash1),
                "GongfuTeaOverlayGraphic under-saucer charcoal embers must animate during Preparing.");

            var startTemp = boot.Flow.Snapshot.teaPreparation != null && boot.Flow.Snapshot.teaPreparation.version == 1
                ? boot.Flow.Snapshot.teaPreparation.temperature : 80;
            thermal.HeatButton.onClick.Invoke();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(boot.Flow.Snapshot.teaPreparation.temperature, Is.EqualTo(Mathf.Clamp(startTemp + 2, 70, 90)));
            Assert.That(thermal.HeatBurstIntensity, Is.GreaterThan(0.5f));
            Assert.That(thermal.OverlayGraphic.LastVertexCount, Is.GreaterThan(prepVerts),
                "HeatButton burst must add rising ember sparks to GongfuTeaOverlayGraphic.");

            thermal.CoolButton.onClick.Invoke();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(boot.Flow.Snapshot.teaPreparation.temperature, Is.EqualTo(startTemp));
            Assert.That(thermal.CoolBurstIntensity, Is.GreaterThan(0.5f));
            Assert.That(thermal.OverlayGraphic.LastVertexCount, Is.GreaterThan(prepVerts),
                "CoolButton burst must add celadon breeze streaks to GongfuTeaOverlayGraphic.");

            // Verify automatic & explicit ingredient-addition animations (7 solid drop-ins + liquid honey drizzle)
            Assert.That(boot.Flow.Dispatch(Day1Command.PrepareTea("base", "white")).Accepted, Is.True);
            boot.View.Render(boot.Flow.Snapshot, boot.Content);
            yield return null;
            Assert.That(thermal.IsIngredientAnimating, Is.True,
                "Selecting base tea during Preparing must trigger solid drop-in animation.");
            Assert.That(thermal.ActiveIngredientId, Is.EqualTo("white"));
            thermal.StepIngredientForTest(0.28f);
            Canvas.ForceUpdateCanvases();
            var whiteDropHash1 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out var whiteDropVerts);
            Assert.That(whiteDropVerts, Is.GreaterThan(prepVerts),
                "Solid tea drop-in must emit falling pixel pieces above baseline ember vertices.");
            thermal.StepIngredientForTest(0.18f);
            var whiteDropHash2 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out _);
            Assert.That(whiteDropHash2, Is.Not.EqualTo(whiteDropHash1),
                "Solid tea drop-in particles must animate smoothly across frames.");
            thermal.StepIngredientForTest(0.60f);
            Assert.That(thermal.IsIngredientAnimating, Is.False,
                "Solid tea drop-in must finish cleanly after SolidIngredientDuration.");

            // Selecting honey triggers the 1.25s liquid honey jar drizzle animation
            Assert.That(boot.Flow.Dispatch(Day1Command.PrepareTea("addon", "honey")).Accepted, Is.True);
            boot.View.Render(boot.Flow.Snapshot, boot.Content);
            yield return null;
            Assert.That(thermal.IsIngredientAnimating, Is.True,
                "Selecting honey during Preparing must trigger liquid honey drizzle animation.");
            Assert.That(thermal.ActiveIngredientId, Is.EqualTo("honey"));
            thermal.StepIngredientForTest(0.45f);
            Canvas.ForceUpdateCanvases();
            var honeyHash1 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out var honeyVerts);
            Assert.That(honeyVerts, Is.GreaterThan(whiteDropVerts),
                "Honey jar + glossy amber ribbon + pooling swirl must emit rich pixel geometry.");
            thermal.StepIngredientForTest(0.22f);
            var honeyHash2 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out _);
            Assert.That(honeyHash2, Is.Not.EqualTo(honeyHash1),
                "Honey drizzle ribbon & swirl must animate continuously across frames.");
            thermal.StepIngredientForTest(0.75f);
            Assert.That(thermal.IsIngredientAnimating, Is.False,
                "Honey drizzle must finish & retract cleanly after HoneyIngredientDuration.");

            // All 7 solid ingredients emit distinct geometry at mid-drop
            foreach (var solidId in new[] { "white", "longjing", "oolong", "black", "osmanthus", "mint", "aged_peel" })
            {
                thermal.TriggerIngredientVisual(solidId);
                thermal.StepIngredientForTest(0.30f);
                Canvas.ForceUpdateCanvases();
                Assert.That(thermal.IsIngredientAnimating, Is.True, solidId + " should animate at 0.30s.");
                Assert.That(thermal.OverlayGraphic.LastVertexCount, Is.GreaterThan(prepVerts),
                    solidId + " drop-in should add vertices above baseline.");
                thermal.StepIngredientForTest(0.60f);
                Assert.That(thermal.IsIngredientAnimating, Is.False, solidId + " should finish cleanly.");
            }

            // ReducedMotion suppresses ingredient animations immediately
            GuiMotionPreferences.SetReducedMotion(true, false);
            thermal.TriggerIngredientVisual("osmanthus");
            thermal.StepIngredientForTest(0.10f);
            Assert.That(thermal.IsIngredientAnimating, Is.False,
                "ReducedMotion must suppress ingredient animations.");
            GuiMotionPreferences.SetReducedMotion(false, false);

            // Starting water pour immediately cancels any active ingredient animation so it never collides with teapot
            thermal.TriggerIngredientVisual("honey");
            thermal.StepIngredientForTest(0.25f);
            Assert.That(thermal.IsIngredientAnimating, Is.True);
            boot.View.PreparationActionButton.onClick.Invoke(); // pour -> WaterAdded
            yield return null;
            Assert.That(boot.Flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.WaterAdded));
            Assert.That(thermal.IsPouringActive, Is.True, "Pour transition must start the 4-phase teapot choreography.");
            Assert.That(thermal.IsIngredientAnimating, Is.False,
                "Starting pour must immediately cancel active ingredient animation.");

            // Phase 1 (0.18s): teapot entering & tilting, water still empty inside opaque cup mouth
            StepPourTo(thermal, 0.18f);
            Canvas.ForceUpdateCanvases();
            Assert.That(thermal.IsTeapotVisible, Is.True, "Teapot should be visible during Phase 1 enter & tilt.");
            Assert.That(thermal.VisualFillLevel, Is.EqualTo(0f).Within(0.001f),
                "Water must stay empty during Phase 1 before stream starts at 0.30s.");

            // Phase 2a (0.45s): tilted teapot + spout-connected stream + early water crescent inside mouth
            StepPourTo(thermal, 0.45f);
            Canvas.ForceUpdateCanvases();
            Assert.That(thermal.IsTeapotVisible, Is.True);
            var fillStart = thermal.VisualFillLevel;
            var surfStart = thermal.MouthSurfaceYLocal;
            Assert.That(fillStart, Is.GreaterThan(0.04f).And.LessThan(0.22f));
            Assert.That(surfStart, Is.GreaterThanOrEqualTo(-19.2f).And.LessThanOrEqualTo(-12.6f));
            Assert.That(thermal.SpoutTipLocal.y, Is.GreaterThan(-10f));
            var pourHashStart = SampleGraphicMeshSignature(thermal.OverlayGraphic, out var pourVertsStart);
            Assert.That(pourVertsStart, Is.GreaterThan(prepVerts));

            // Phase 2b (1.00s): progressive mid-level water rise inside opaque elliptical mouth
            StepPourTo(thermal, 1.00f);
            Canvas.ForceUpdateCanvases();
            Assert.That(thermal.IsTeapotVisible, Is.True);
            var fillMid = thermal.VisualFillLevel;
            var surfMid = thermal.MouthSurfaceYLocal;
            Assert.That(fillMid, Is.GreaterThan(fillStart + 0.15f).And.LessThan(0.50f));
            Assert.That(surfMid, Is.GreaterThan(surfStart));
            var pourHashMid = SampleGraphicMeshSignature(thermal.OverlayGraphic, out _);
            Assert.That(pourHashMid, Is.Not.EqualTo(pourHashStart),
                "GongfuTeaOverlayGraphic teapot, pour stream, splashes, and steam must evolve continuously.");

            // Phase 2c (1.65s): progressive high-level fill approaching 70% inside mouth
            StepPourTo(thermal, 1.65f);
            Canvas.ForceUpdateCanvases();
            Assert.That(thermal.IsTeapotVisible, Is.True);
            var fillHigh = thermal.VisualFillLevel;
            var surfHigh = thermal.MouthSurfaceYLocal;
            Assert.That(fillHigh, Is.GreaterThan(fillMid + 0.15f).And.LessThanOrEqualTo(0.701f));
            Assert.That(surfHigh, Is.GreaterThan(surfMid));

            // Phase 4 (2.35s): teapot retracted & faded out, cup settled at ~70%, steam & embers alive
            StepPourTo(thermal, 2.35f);
            Canvas.ForceUpdateCanvases();
            Assert.That(thermal.IsPouringActive, Is.False);
            Assert.That(thermal.IsTeapotVisible, Is.False, "Teapot must cleanly retract after 2.20s.");
            Assert.That(thermal.VisualFillLevel, Is.GreaterThanOrEqualTo(0.68f));
            Assert.That(thermal.OverlayGraphic.LastVertexCount, Is.GreaterThan(0));

            boot.View.PreparationActionButton.onClick.Invoke(); // lid -> Lidded
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(boot.Flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Lidded));
            Assert.That(thermal.OverlayGraphic.LastVertexCount, Is.GreaterThan(0));

            boot.View.PreparationActionButton.onClick.Invoke(); // steep -> Steeping
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(boot.Flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Steeping));
            Assert.That(thermal.OverlayGraphic.LastVertexCount, Is.GreaterThan(0));
            var teaSteepHash1 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out _);
            yield return new WaitForSecondsRealtime(0.22f);
            var teaSteepHash2 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out _);
            Assert.That(teaSteepHash2, Is.Not.EqualTo(teaSteepHash1),
                "GongfuTeaOverlayGraphic steam & embers must animate continuously during Steeping.");

            boot.View.PreparationActionButton.onClick.Invoke(); // stop -> Ready
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(boot.Flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Ready));
            Assert.That(thermal.OverlayGraphic.LastVertexCount, Is.GreaterThan(0));

            // ReducedMotion freezes GongfuTeaOverlayGraphic cleanly while preserving static readability
            GuiMotionPreferences.SetReducedMotion(true, false);
            yield return null;
            yield return null;
            var reducedTeaHash1 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out var reducedTeaVerts);
            Assert.That(reducedTeaVerts, Is.GreaterThan(0));
            yield return new WaitForSecondsRealtime(0.18f);
            var reducedTeaHash2 = SampleGraphicMeshSignature(thermal.OverlayGraphic, out _);
            Assert.That(reducedTeaHash2, Is.EqualTo(reducedTeaHash1),
                "GongfuTeaOverlayGraphic must freeze cleanly under ReducedMotion.");
            GuiMotionPreferences.SetReducedMotion(false, false);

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

            // Fixed off-target sliders: live waveforms, scroll phases, and carrier drift must animate continuously
            radio.SetTuning(0.40f, 0.24f);
            radio.StepSimulation(0.75f); // finish CRT open beam so full dual-trace scope is active
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(radio.Scope, Is.Not.Null);
            Assert.That(radio.Scope.LastVertexCount, Is.GreaterThan(100));
            var scopeScrollT0 = radio.Scope.TargetScrollPhase;
            var scopeScrollP0 = radio.Scope.PlayerScrollPhase;
            var radioHash0 = SampleGraphicMeshSignature(radio.Scope, out _);
            yield return new WaitForSecondsRealtime(0.32f);
            Canvas.ForceUpdateCanvases();
            var scopeScrollT1 = radio.Scope.TargetScrollPhase;
            var scopeScrollP1 = radio.Scope.PlayerScrollPhase;
            var radioHash1 = SampleGraphicMeshSignature(radio.Scope, out _);
            Assert.That(scopeScrollT1, Is.Not.EqualTo(scopeScrollT0), "Target wave scroll phase must advance with fixed sliders.");
            Assert.That(scopeScrollP1, Is.Not.EqualTo(scopeScrollP0), "Player wave scroll phase must advance with fixed sliders.");
            Assert.That(
                Mathf.Abs(radio.LiveTargetFreqNorm - radio.TargetFreqNorm) > 0.0005f ||
                Mathf.Abs(radio.LiveTargetPhaseNorm - radio.TargetPhaseNorm) > 0.001f,
                Is.True, "Live shortwave carrier target should drift gently while unlocked.");
            Assert.That(radioHash1, Is.Not.EqualTo(radioHash0),
                "RadioOscilloscopeGraphic mesh vertices must evolve across frames even with fixed sliders.");

            // ReducedMotion freezes oscilloscope cleanly with zero carrier drift
            GuiMotionPreferences.SetReducedMotion(true, false);
            yield return null;
            yield return null;
            Assert.That(radio.LiveTargetFreqNorm, Is.EqualTo(radio.TargetFreqNorm).Within(0.0001f));
            Assert.That(radio.LiveTargetPhaseNorm, Is.EqualTo(radio.TargetPhaseNorm).Within(0.0001f));
            var reducedRadioHash1 = SampleGraphicMeshSignature(radio.Scope, out var reducedRadioVerts);
            Assert.That(reducedRadioVerts, Is.GreaterThan(100));
            yield return new WaitForSecondsRealtime(0.18f);
            var reducedRadioHash2 = SampleGraphicMeshSignature(radio.Scope, out _);
            Assert.That(reducedRadioHash2, Is.EqualTo(reducedRadioHash1),
                "RadioOscilloscopeGraphic must freeze cleanly under ReducedMotion.");
            GuiMotionPreferences.SetReducedMotion(false, false);
            yield return null;

            // Canonical contract: tuning to (TargetFreqNorm, TargetPhaseNorm) + StepSimulation(1.3f) locks cleanly despite live drift
            radio.SetTuning(radio.TargetFreqNorm, radio.TargetPhaseNorm);
            radio.StepSimulation(1.3f);
            yield return null;
            Assert.That(radio.IsDecoded, Is.True);
            Assert.That(boot.Flow.Snapshot.decodedRadioDays, Does.Contain(1));
            radio.Close();
            yield return null;

            // Deduction Pinboard: intro persists, mystery header visible, continuous animation before/after solve, smart 1-hit mistake feedback
            boot.View.OpenDeductionBoard();
            yield return null;
            var board = boot.View.DeductionBoard;
            Assert.That(board.IsOpen, Is.True);
            Assert.That(board.IntroVisible, Is.True);
            Assert.That(board.MysteryQuestionText.text, Does.Contain("今夜疑点"));
            board.IntroDismissButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.55f); // let card drop-in settle
            Canvas.ForceUpdateCanvases();
            Assert.That(board.IntroVisible, Is.False);
            Assert.That(boot.Flow.Snapshot.seenModuleIntros, Does.Contain("deduction"));
            Assert.That(board.CardCount, Is.EqualTo(5));
            Assert.That(board.WireGraphic.LastVertexCount, Is.GreaterThan(0),
                "DeductionWireGraphic must render animated brass pins & ambient dust even with 0 edges.");
            var wireT0 = board.WireGraphic.LastTimeSec;
            var wireHash0 = SampleGraphicMeshSignature(board.WireGraphic, out _);
            yield return new WaitForSecondsRealtime(0.28f);
            var wireT1 = board.WireGraphic.LastTimeSec;
            var wireHash1 = SampleGraphicMeshSignature(board.WireGraphic, out _);
            Assert.That(wireT1, Is.GreaterThan(wireT0), "DeductionWireGraphic animation clock must advance.");
            Assert.That(wireHash1, Is.Not.EqualTo(wireHash0),
                "DeductionWireGraphic pins & dust motes must animate continuously before edges are drawn.");

            Assert.That(board.SelectCard(board.CorePairA), Is.True);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var selectedVerts = board.WireGraphic.LastVertexCount;
            Assert.That(selectedVerts, Is.GreaterThan(0));
            var previewHash0 = SampleGraphicMeshSignature(board.WireGraphic, out _);
            yield return new WaitForSecondsRealtime(0.20f);
            var previewHash1 = SampleGraphicMeshSignature(board.WireGraphic, out _);
            Assert.That(previewHash1, Is.Not.EqualTo(previewHash0),
                "Selected pin diamond beacon & marching preview yarn must animate.");

            Assert.That(board.SelectCard("d1_wind"), Is.False);
            Assert.That(board.StatusText.text, Does.Contain("命中其一"));
            Assert.That(board.SelectCard(board.CorePairA), Is.True);
            Assert.That(board.SelectCard(board.CorePairB), Is.True);
            Assert.That(board.IsSolved, Is.True);
            Assert.That(board.WireGraphic.EdgeCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(boot.Flow.Snapshot.solvedDeductionDays, Does.Contain(1));

            yield return null;
            Canvas.ForceUpdateCanvases();
            var solvedHash0 = SampleGraphicMeshSignature(board.WireGraphic, out var solvedVerts);
            Assert.That(solvedVerts, Is.GreaterThan(0));
            yield return new WaitForSecondsRealtime(0.24f);
            var solvedHash1 = SampleGraphicMeshSignature(board.WireGraphic, out _);
            Assert.That(solvedHash1, Is.Not.EqualTo(solvedHash0),
                "Solved golden Bezier yarn, dual-stream beads, star glints, and corner pips must animate continuously.");

            // ReducedMotion freezes DeductionWireGraphic cleanly to static deterministic frame
            GuiMotionPreferences.SetReducedMotion(true, false);
            yield return null;
            yield return null;
            Assert.That(board.WireGraphic.LastTimeSec, Is.EqualTo(0f).Within(0.0001f));
            var reducedWireHash1 = SampleGraphicMeshSignature(board.WireGraphic, out var reducedWireVerts);
            Assert.That(reducedWireVerts, Is.GreaterThan(0));
            yield return new WaitForSecondsRealtime(0.18f);
            var reducedWireHash2 = SampleGraphicMeshSignature(board.WireGraphic, out _);
            Assert.That(reducedWireHash2, Is.EqualTo(reducedWireHash1),
                "DeductionWireGraphic must converge to a crisp static frame under ReducedMotion.");
            GuiMotionPreferences.SetReducedMotion(false, false);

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

            // 2. Service Hall + Hotspot Bubble + Auto-Read countdown + Voice Waveform (+ multi-frame pair on PC)
            yield return ReadToReady();
            boot.View.HotspotLayer.TriggerHotspot("lantern");
            boot.VoiceLipSync.SetTestOverride(true, "suyo", 0.68f);
            if (!mobile)
            {
                yield return new WaitForSecondsRealtime(0.08f);
                for (var f = 0; f < 2; f++) yield return null;
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_02_hotspot_f1.png"), w, h);
                boot.VoiceLipSync.SetTestOverride(true, "suyo", 0.24f);
                yield return new WaitForSecondsRealtime(0.35f);
                for (var f = 0; f < 2; f++) yield return null;
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_02_hotspot_f2.png"), w, h);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_02_hotspot_gaze_waveform.png"), w, h);
            }
            else
            {
                boot.VoiceLipSync.SetTestOverride(true, "suyo", 0.24f);
                yield return new WaitForSecondsRealtime(0.2f);
                for (var f = 0; f < 4; f++) yield return null;
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_02_hotspot_gaze_waveform.png"), w, h);
            }
            boot.VoiceLipSync.ClearTestOverride();
            boot.View.HotspotLayer.DismissBubble();

            // 3. Gongfu Tea Opaque Porcelain Cup & 4-Phase Teapot Pouring Sequence
            boot.View.ObserveButton.onClick.Invoke();
            yield return ReadToReady();
            boot.View.ConversationButton.onClick.Invoke();
            yield return ReadToReady();
            boot.View.BrewButton.onClick.Invoke();
            yield return ReadUntilPhase(Day1Phase.Brewing);
            Assert.That(boot.Flow.Dispatch(Day1Command.PrepareTea("base", "white")).Accepted, Is.True);
            boot.View.Render(boot.Flow.Snapshot, boot.Content);
            yield return new WaitForSecondsRealtime(0.35f); // let selection cup-bounce settle
            var captureThermal = boot.View.TeaThermalController;
            Assert.That(captureThermal, Is.Not.Null);
            captureThermal.StepIngredientForTest(0.90f); // let auto-triggered base drop-in finish cleanly
            if (!mobile)
            {
                // Clean settled empty-cup reference right before ingredient / pouring captures
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_pour_00_empty.png"), w, h);

                // Ingredient-addition D3D11 captures (liquid honey jar drizzle + 3 distinct solid drop-ins)
                captureThermal.TriggerIngredientVisual("honey");
                captureThermal.StepIngredientForTest(0.55f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_ing_honey.png"), w, h);

                captureThermal.TriggerIngredientVisual("black");
                captureThermal.StepIngredientForTest(0.30f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_ing_black.png"), w, h);

                captureThermal.TriggerIngredientVisual("osmanthus");
                captureThermal.StepIngredientForTest(0.30f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_ing_osmanthus.png"), w, h);

                captureThermal.TriggerIngredientVisual("mint");
                captureThermal.StepIngredientForTest(0.30f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_ing_mint.png"), w, h);

                captureThermal.StepIngredientForTest(0.60f); // finish ingredient animation cleanly before pouring

                boot.View.PreparationActionButton.onClick.Invoke(); // pour -> WaterAdded
                yield return null;

                // 4-stage progressive pouring sequence (0.45s start -> 1.00s mid -> 1.65s high -> 2.35s done)
                StepPourTo(captureThermal, 0.45f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_pour_01_start.png"), w, h);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_tea_f1.png"), w, h);

                StepPourTo(captureThermal, 1.00f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_pour_02_mid.png"), w, h);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_tea_f2.png"), w, h);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_03_gongfu_tea_fluid.png"), w, h);

                StepPourTo(captureThermal, 1.65f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_pour_03_high.png"), w, h);

                StepPourTo(captureThermal, 2.35f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_03_pour_04_done.png"), w, h);

                // 4 distinct tea base x addon D3D11 color captures (settled + mid-pour for black + honey)
                CaptureTeaColorCombo(worldCam, canvas, pixelCanvas, captureThermal, "white", "osmanthus", false,
                    Path.Combine(outDir, "pc_03_color_white_osmanthus.png"), w, h);
                CaptureTeaColorCombo(worldCam, canvas, pixelCanvas, captureThermal, "longjing", "mint", false,
                    Path.Combine(outDir, "pc_03_color_longjing_mint.png"), w, h);
                CaptureTeaColorCombo(worldCam, canvas, pixelCanvas, captureThermal, "oolong", "aged_peel", false,
                    Path.Combine(outDir, "pc_03_color_oolong_peel.png"), w, h);
                CaptureTeaColorCombo(worldCam, canvas, pixelCanvas, captureThermal, "black", "honey", true,
                    Path.Combine(outDir, "pc_03_color_black_honey_pouring.png"), w, h);
                CaptureTeaColorCombo(worldCam, canvas, pixelCanvas, captureThermal, "black", "honey", false,
                    Path.Combine(outDir, "pc_03_color_black_honey.png"), w, h);
            }
            else
            {
                boot.View.PreparationActionButton.onClick.Invoke(); // pour -> WaterAdded
                yield return null;
                StepPourTo(captureThermal, 1.00f);
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, $"{prefix}_03_gongfu_tea_fluid.png"), w, h);
            }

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
            if (!mobile)
            {
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_05_radio_f1.png"), w, h);
                yield return new WaitForSecondsRealtime(0.35f);
                for (var f = 0; f < 2; f++) yield return null;
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_05_radio_f2.png"), w, h);
            }
            boot.View.RadioMinigame.Close();

            // 6. Backroom Deduction Pinboard (capture first-time intro card on PC, then solved pin-to-pin yarn + multi-frame pair)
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
            if (!mobile)
            {
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_06_deduction_f1.png"), w, h);
                yield return new WaitForSecondsRealtime(0.35f);
                for (var f = 0; f < 2; f++) yield return null;
                Grab(worldCam, canvas, pixelCanvas, Path.Combine(outDir, "pc_06_deduction_f2.png"), w, h);
            }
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

        private void CaptureTeaColorCombo(
            Camera worldCam,
            Canvas rootCanvas,
            IntegerPixelCanvas pixelCanvas,
            GongfuTeaThermalController thermal,
            string baseId,
            string addonId,
            bool midPour,
            string outputPath,
            int w,
            int h)
        {
            var snap = boot.Flow.Snapshot;
            snap.phase = Day1Phase.Brewing;
            snap.teaPreparation = new TeaPreparationData
            {
                version = 1,
                stage = TeaPreparationStage.WaterAdded,
                baseId = baseId,
                addonId = addonId,
                temperature = 80
            };
            boot.View.Render(snap, boot.Content);
            if (midPour)
            {
                thermal.TriggerPourVisual();
                StepPourTo(thermal, 1.35f);
            }
            else
            {
                StepPourTo(thermal, 2.35f);
                thermal.StepPourForTest(0.05f);
            }
            Grab(worldCam, rootCanvas, pixelCanvas, outputPath, w, h);
        }

        private static void StepPourTo(GongfuTeaThermalController thermal, float targetSeconds)
        {
            Assert.That(thermal, Is.Not.Null);
            var currentSeconds = thermal.IsPouringActive
                ? thermal.PourProgress01 * GongfuTeaThermalController.PourTotalDuration
                : (thermal.PourProgress01 >= 1f ? GongfuTeaThermalController.PourTotalDuration : 0f);
            var delta = targetSeconds - currentSeconds;
            if (delta > 0.0001f)
                thermal.StepPourForTest(delta);
            else
                thermal.StepPourForTest(0f);
        }

        private static ulong SampleGraphicMeshSignature(Graphic graphic, out int vertexCount)
        {
            Assert.That(graphic, Is.Not.Null);
            var method = graphic.GetType().GetMethod(
                "OnPopulateMesh",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(VertexHelper) },
                null);
            Assert.That(method, Is.Not.Null, "OnPopulateMesh(VertexHelper) not found on " + graphic.GetType().Name);
            using (var vh = new VertexHelper())
            {
                method.Invoke(graphic, new object[] { vh });
                vertexCount = vh.currentVertCount;
                ulong hash = 14695981039346656037UL;
                var v = default(UIVertex);
                for (var i = 0; i < vertexCount; i++)
                {
                    vh.PopulateUIVertex(ref v, i);
                    hash = MixHash(hash, (uint)Mathf.RoundToInt(v.position.x * 100f));
                    hash = MixHash(hash, (uint)Mathf.RoundToInt(v.position.y * 100f));
                    hash = MixHash(hash, ((uint)v.color.r << 24) | ((uint)v.color.g << 16) | ((uint)v.color.b << 8) | v.color.a);
                }
                return hash;
            }
        }

        private static ulong MixHash(ulong hash, uint value)
        {
            hash ^= value;
            return hash * 1099511628211UL;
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
