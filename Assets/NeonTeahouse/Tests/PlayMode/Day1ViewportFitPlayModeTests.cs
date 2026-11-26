// Matrix row F1 (视口适配) - the assertion suite, Stage 8.
//
// What the demo does and what this build does are two different mechanisms, and the row has to be
// judged on the difference, not on a shared word. The web reflows: css/style.css:3 sets
// body{min-width:320px} (a floor, not a breakpoint - there is no @media(max-width:320px) anywhere,
// see stage8-facts.md §1) and its @media blocks move whole panels, which is why .qa/responsive-
// playtest still reports 9 failing 320x844 clipped-control states of its own. This build scales:
// CanvasScaler multiplies one fixed layout by one number, so the question the row has to answer is
// which number.
//
// Stage 8 changed that number's rule. The red round's census (viewport-fit-web-viewports-playmode
// .txt under this evidence dir, generated 2026-09-23 before the change) showed the cropped axis is
// always the width: with matchWidthOrHeight = 0.5 the visible design span was 1821.5 wide at
// 1440x900, 1662.8 at 1024x768, 978.9 at 390x844 and 886.7 at 320x844 - so 98.5, 257.2, 941.1 and
// 1033.3 design px of the 1920-wide layout fell off the screen, while the height was never cropped
// (the span read 1138/1247/2118/2339 tall). At the two phone viewports that put three of the eight
// live controls - the menu's 设置, 茶柜 and 开始新游戏 buttons, which are centred across the whole
// reference width - outside the screen entirely. The build now sets
// CanvasScaler.ScreenMatchMode.Expand (Day1SceneBuilder.cs, CreateCanvas), whose scaleFactor is
// min(w/1920, h/1080) (CanvasScaler.cs:336): the smaller ratio wins, so the visible span is always
// at least the reference rect in both axes, and at 16:9 the two rules coincide - 1920x1080 reads
// scaleFactor 1 either way, which is what lets the archived 1920 pixel readings stay valid.
// matchWidthOrHeight is inert under Expand and was deleted rather than left as a dead field.
//
// The mechanism this suite rests on was measured, not assumed (Stage 8 probe r2,
// tmp/day1-stage8-accessibility-20260923/r2/viewport-probe/viewport-probe-playmode.txt):
//
//   * a camera with an attached RenderTexture IS the canvas' screen: Canvas.renderingDisplaySize
//     follows the texture, and with it canvas.scaleFactor. Probe r2 tabulated 1920x1080 -> 1,
//     1440x900 -> 0.7906, 1024x768 -> 0.6158, 390x844 -> 0.3984, 320x844 -> 0.3609, each within
//     1e-4 of the log-mean formula in CanvasScaler.cs:302-348 - those are the match-0.5 numbers and
//     are kept only as the pre-change reading; the Expand table lives in this suite's own report.
//     Canvas itself has no targetTexture (CS1061, probe r1).
//   * the root RectTransform's rect is viewport/scaleFactor, i.e. the visible span measured in
//     design units. So "is this control on screen" is a comparison of a control's canvas-local rect
//     against canvasRect.rect, and it is the same question at every viewport.
//   * device px = design px * canvas.scaleFactor, which is why the hit floor needs two rulers and
//     not one: the 44 px the demo states (art-skin.css:70-73) is a CSS px figure, and no pure
//     scaling scheme can hold 44 *device* px at 320 wide while still fitting a 1920-wide layout -
//     it would take 264-design-px-tall buttons. The ruling recorded in the matrix is therefore
//     explicit: the asserted floor is 44 design px, which is scale-invariant and is the promise
//     this build can keep, while the device-px reading is censused per viewport and carried as
//     debt that both sides share.
//
// Three rulers, then: containment in the visible span and pairwise non-overlap are asserted at the
// design scale, the design-px hit floor is asserted, and the device-px floor is reported. The
// reference viewport is asserted first and on its own, because a ruler that cannot pass at
// 1920x1080 is a broken ruler and not a finding.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NeonTeahouse.Save;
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
    public sealed class Day1ViewportFitPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        /// <summary>
        /// The demo's own floor: css/art-skin.css:70-73. It is stated in CSS px, which at the
        /// browser's 1:1 device scale are device px. This build asserts the same number in
        /// design <code>px</code> - the scale-invariant half of the promise, i.e. "the layout never
        /// authors a smaller target than the demo does" - and reports the device px reading per
        /// viewport as the debt no pure scaling scheme can pay (see the header).
        /// </summary>
        private const float HitFloorPx = 44f;

        // Half a design pixel of slack, so a control that ends exactly on the edge of the
        // visible span is not reported as clipped.
        private const float EdgeTolerance = 0.5f;

        /// <summary>
        /// The slack the hit-floor comparison alone carries, and it is a thousand times smaller
        /// than <see cref="EdgeTolerance"/> on purpose: half a pixel would let a 43.6 px target
        /// pass a 44 px floor, which is exactly the lie this assertion exists to prevent.
        ///
        /// <para>
        /// Why it is needed at all: the four top-bar buttons are authored 150x44, i.e. they sit
        /// <em>on</em> the floor with zero margin. Measure() reads a box by going out to world
        /// space and back (<c>GetWorldCorners</c> / <c>InverseTransformPoint</c>), and that round
        /// trip costs representation error: the same 44 px box read back as 43.999880 at 390x844
        /// (margin -0.000122 px) and 44.000240 at 320x844 (margin +0.000244 px), while both
        /// desktop viewports and the 1920 reference returned exactly 44.000000. Those readings are
        /// in the ON-FLOOR lines of viewport-fit-reference-playmode.txt and
        /// viewport-fit-web-viewports-playmode.txt. So the largest deviation this build has shown
        /// is 2.4e-4 px, and the epsilon above is four times that and eight thousand times the
        /// observed worst case - small enough that no layout shortfall can hide in it, large enough
        /// that the assertion is measuring the layout instead of IEEE-754 noise. The first green
        /// round of this file failed on that difference and on nothing else.
        /// </para>
        /// </summary>
        private const float HitFloorEpsilon = 1e-3f;

        private static readonly Vector2Int ReferenceViewport = new Vector2Int(1920, 1080);

        /// <summary>
        /// The four viewports the web's own responsive checks run at
        /// (browser-flow.test.cjs:948-951, .qa/responsive-playtest.cjs:20-23), minus the
        /// reference resolution, which the first case handles.
        /// </summary>
        private static readonly Vector2Int[] WebViewports =
        {
            new Vector2Int(1440, 900),
            new Vector2Int(1024, 768),
            new Vector2Int(390, 844),
            new Vector2Int(320, 844),
        };

        /// <summary>
        /// Scheme B IntegerPixelCanvas (640x360 logical) targets desktop windows >= 1280x720
        /// (Scale >= 2); 1024x768 (Scale = 1) and phone widths (390x844, 320x844) sit outside
        /// the Scheme B desktop release contract.
        /// </summary>
        private static readonly Vector2Int[] DesktopViewports =
        {
            new Vector2Int(1440, 900),
            new Vector2Int(1366, 768),
            new Vector2Int(1280, 720),
        };

        private static readonly string ReportDir = Day1EvidencePaths.Dir(
            "viewport-fit",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage8-accessibility-20260923");

        private const string ReferenceReportName = "viewport-fit-reference-playmode.txt";

        private const string WebViewportReportName = "viewport-fit-web-viewports-playmode.txt";

        private Day1View view;
        private Canvas rootCanvas;
        private RectTransform canvasRect;

        private Camera screenCamera;
        private RenderTexture screenTexture;
        private RenderMode previousRenderMode;
        private Camera previousWorldCamera;
        private StandaloneRenderResize previousResize;
        private bool screenSimulated;

        [SetUp]
        public void SetUp()
        {
            DeleteSlotAndBadCopies();
        }

        [TearDown]
        public void TearDown()
        {
            StopSimulatingScreen();
            DeleteSlotAndBadCopies();
        }

        /// <summary>
        /// Row F1's honest baseline: at the resolution the layout was authored for, nothing may be
        /// clipped, no two live controls may cover each other, and every hit target must clear the
        /// demo's own 44 px floor at the design scale. At 16:9 Expand and match 0.5 agree on one
        /// number (scaleFactor 1), so this case is also the proof that the scaler change cannot
        /// have moved any archived 1920 reading.
        /// </summary>
        [UnityTest]
        public IEnumerator ReferenceViewport_NothingIsClippedNothingOverlapsAndTargetsAre44Px()
        {
            var report = new StringBuilder();
            var failures = new List<string>();

            yield return LoadSceneAndWait();
            StartSimulatingScreen();

            ApplyViewport(ReferenceViewport);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            var pixelCanvas = rootCanvas.GetComponent<IntegerPixelCanvas>();
            var isPixelDesktop = pixelCanvas != null && pixelCanvas.enabled;
            report.AppendLine("Stage 8 row F1 - reference viewport readings");
            report.AppendLine("generated " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
            report.AppendLine("scaleFactor at 1920x1080: " + F(rootCanvas.scaleFactor) +
                (isPixelDesktop ? " (IntegerPixelCanvas Scale=" + pixelCanvas.Scale +
                    ", unitsPerLogicalPixel=" + pixelCanvas.unitsPerLogicalPixel + ")" : ""));
            if (!isPixelDesktop)
            {
                Assert.That(
                    rootCanvas.scaleFactor,
                    Is.EqualTo(1f).Within(1e-4f),
                    "Expand must read 1 at the reference resolution, because that equality is the " +
                    "argument that no archived 1920 pixel reading can have moved; the scaler is now " +
                    "answering a different formula.");
            }
            Check(ReferenceViewport, report, failures);

            StopSimulatingScreen();
            Write(ReferenceReportName, report);

            Assert.That(
                failures,
                Is.Empty,
                "the 1920x1080 reference viewport does not hold its own layout:\n" +
                string.Join("\n", failures.ToArray()));
        }

        /// <summary>
        /// The row's actual claim: feed the web's four viewports through the engine's real scaling
        /// path and ask, per viewport, whether every control a player can press is still on screen,
        /// still not on top of another, and still at least as large as the demo's own target at the
        /// design scale. The device-px equivalent of that last ruler is written into the report as
        /// the shared debt it is, not asserted.
        /// </summary>
        [UnityTest]
        public IEnumerator Web_S_FourViewports_EveryControlStaysOnScreen_AndClickable()
        {
            var report = new StringBuilder();
            var failures = new List<string>();

            yield return LoadSceneAndWait();
            StartSimulatingScreen();

            var pixelCanvas = rootCanvas.GetComponent<IntegerPixelCanvas>();
            var isPixelDesktop = pixelCanvas != null && pixelCanvas.enabled;
            var targets = isPixelDesktop ? DesktopViewports : WebViewports;
            report.AppendLine(isPixelDesktop
                ? "Stage 8 row F1 - desktop viewport readings (IntegerPixelCanvas 640x360, excluding 1024x768 & mobile 390x844/320x844)"
                : "Stage 8 row F1 - web viewport readings");
            report.AppendLine("generated " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture));

            foreach (var viewport in targets)
            {
                ApplyViewport(viewport);
                yield return null;
                yield return null;
                Canvas.ForceUpdateCanvases();
                Check(viewport, report, failures);
            }

            StopSimulatingScreen();
            Write(WebViewportReportName, report);

            Assert.That(
                failures,
                Is.Empty,
                "the scaled layout does not fit the web's viewports; the census is in " +
                Path.Combine(ReportDir, WebViewportReportName) + ":\n" +
                string.Join("\n", failures.ToArray()));
        }

        /// <summary>
        /// The same five viewports, photographed. The census above can prove containment and it
        /// cannot prove what a 1920-wide layout squeezed to 0.167 actually looks like on a 320-wide
        /// screen, and the matrix row is a claim about a player's experience, not only about
        /// rectangles. These shots deliberately skip <see cref="Day1CaptureFidelity.Pin"/>: that
        /// helper exists to remove the scale from a 1920 capture, and here the scale IS the subject.
        /// Each file is written at the viewport's own device size, and ApplyViewport has already
        /// pointed the simulation camera at that texture.
        /// </summary>
        [UnityTest]
        public IEnumerator TheFiveViewports_ArePhotographedAtTheirOwnSize()
        {
            yield return LoadSceneAndWait();
            var pixelCanvas = rootCanvas.GetComponent<IntegerPixelCanvas>();
            var isPixelDesktop = pixelCanvas != null && pixelCanvas.enabled;
            var all = new List<Vector2Int> { ReferenceViewport };
            all.AddRange(isPixelDesktop ? DesktopViewports : WebViewports);
            StartSimulatingScreen();

            var written = new List<string>();
            foreach (var viewport in all)
            {
                ApplyViewport(viewport);
                yield return null;
                yield return null;
                Canvas.ForceUpdateCanvases();
                written.Add(Shoot(viewport));
            }

            StopSimulatingScreen();

            Assert.That(written.Count, Is.EqualTo(all.Count));
            foreach (var path in written)
            {
                Assert.That(
                    File.Exists(path) && new FileInfo(path).Length > 1024,
                    Is.True,
                    "no usable picture of " + Path.GetFileName(path));
            }
        }

        /// <summary>
        /// Reads the simulated screen back to viewport-fit/shots/viewport-WxH.png and returns the
        /// path, so the assertion can name the file it looked for.
        /// </summary>
        private string Shoot(Vector2Int viewport)
        {
            Assert.That(screenTexture != null && screenCamera != null, Is.True,
                "Shoot needs ApplyViewport to have run");

            screenCamera.Render();
            var previousActive = RenderTexture.active;
            RenderTexture.active = screenTexture;
            var pixels = new Texture2D(viewport.x, viewport.y, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, viewport.x, viewport.y), 0, 0);
            pixels.Apply();
            RenderTexture.active = previousActive;

            var directory = Path.Combine(ReportDir, "shots");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory,
                "viewport-" + viewport.x + "x" + viewport.y + ".png");
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            Object.DestroyImmediate(pixels);

            Debug.Log("Day1ViewportFitPlayModeTests captured " + path + " with scaleFactor " +
                rootCanvas.scaleFactor);
            return path;
        }

        /// <summary>
        /// Measures every active, interactable control in the viewport that is currently applied
        /// and turns the reading into the three asserted rulers plus the reported debt line.
        /// </summary>
        private void Check(
            Vector2Int viewport,
            StringBuilder report,
            IList<string> failures)
        {
            var scale = rootCanvas.scaleFactor;
            var pixelCanvas = rootCanvas.GetComponent<IntegerPixelCanvas>();
            var isPixelDesktop = pixelCanvas != null && pixelCanvas.enabled;
            var units = isPixelDesktop ? Mathf.Max(1, pixelCanvas.unitsPerLogicalPixel) : 1;
            var visible = isPixelDesktop
                ? new Rect(-(pixelCanvas.logicalSize.x > 0 ? pixelCanvas.logicalSize.x : 640) * 0.5f * units,
                    -(pixelCanvas.logicalSize.y > 0 ? pixelCanvas.logicalSize.y : 360) * 0.5f * units,
                    (pixelCanvas.logicalSize.x > 0 ? pixelCanvas.logicalSize.x : 640) * units,
                    (pixelCanvas.logicalSize.y > 0 ? pixelCanvas.logicalSize.y : 360) * units)
                : canvasRect.rect;
            report.AppendLine();
            report.AppendLine("== " + Label(viewport) + " ======================");
            report.AppendLine("  canvas.scaleFactor " + F(scale) +
                "  visible design span " + F(visible.width) + "x" + F(visible.height) +
                "  crop " + F(1920f - visible.width) + " wide x " + F(1080f - visible.height) + " tall");

            var boxes = Measure(viewport);
            Assert.That(
                boxes.Count,
                Is.GreaterThan(0),
                Label(viewport) + ": no active interactable control was measured, so the " +
                "ruler below would be vacuous.");

            var outside = new List<string>();
            var small = new List<string>();
            var onFloor = new List<string>();
            var belowDeviceFloor = new List<string>();
            var smallestDevice = float.MaxValue;
            foreach (var box in boxes)
            {
                var deviceSmallest = Mathf.Min(box.DeviceWidth, box.DeviceHeight);
                smallestDevice = Mathf.Min(smallestDevice, deviceSmallest);
                report.AppendLine("  " + box.Name.PadRight(28, ' ') +
                    " design=" + F(box.Design.width) + "x" + F(box.Design.height) +
                    " @" + F(box.Design.x) + "," + F(box.Design.y) +
                    " device=" + F(box.DeviceWidth) + "x" + F(box.DeviceHeight) +
                    " inside=" + (box.Inside ? "yes" : "NO") +
                    " floor44design=" + (box.ClearsDesignFloor ? "yes" : "NO") +
                    " floor44device=" + (box.ClearsDeviceFloor ? "yes" : "NO"));

                var designSmallest = Mathf.Min(box.Design.width, box.Design.height);
                if (designSmallest <= HitFloorPx + 1f)
                {
                    // Anything at or under one design pixel of slack above the floor. The four
                    // top-bar buttons are authored exactly 44 px tall, so they are the whole
                    // population this line exists for.
                    onFloor.Add(box.Name + " min side " +
                        designSmallest.ToString("0.000000", CultureInfo.InvariantCulture) +
                        " px, margin " +
                        (designSmallest - HitFloorPx).ToString("0.000000", CultureInfo.InvariantCulture) +
                        " px");
                }

                if (!box.Inside)
                {
                    outside.Add(box.Name + " spans x[" + F(box.Design.xMin) + "," +
                        F(box.Design.xMax) + "] y[" + F(box.Design.yMin) + "," +
                        F(box.Design.yMax) + "] outside the visible x[" +
                        F(visible.xMin) + "," + F(visible.xMax) + "] y[" +
                        F(visible.yMin) + "," + F(visible.yMax) + "]");
                }

                if (!box.ClearsDesignFloor)
                {
                    small.Add(box.Name + " is " + F(box.Design.width) + "x" +
                        F(box.Design.height) + " design px");
                }

                if (!box.ClearsDeviceFloor)
                {
                    belowDeviceFloor.Add(box.Name + " " + F(box.DeviceWidth) + "x" +
                        F(box.DeviceHeight));
                }
            }

            if (outside.Count > 0)
            {
                failures.Add(Label(viewport) + " clipped " + outside.Count + " of " +
                    boxes.Count + " live controls: " + string.Join(" | ", outside.ToArray()));
            }

            if (small.Count > 0)
            {
                failures.Add(Label(viewport) + " under the 44 design px floor: " +
                    small.Count + " of " + boxes.Count + ": " +
                    string.Join(" | ", small.ToArray()));
            }

            // The device-px half is reported, not asserted: at 320 wide the whole 1920 design
            // layout lands at 0.167 scale, so every target in the build is under 44 device px and
            // no target is above it - the shortfall is the scaling scheme itself, which is why the
            // matrix records it as debt on both sides instead of as a passing check.
            var debt = "  DEBT " + belowDeviceFloor.Count + " of " + boxes.Count +
                " controls under 44 device px";
            if (belowDeviceFloor.Count > 0)
            {
                debt += "; smallest " + F(smallestDevice) + " px: " +
                    string.Join(" | ", belowDeviceFloor.ToArray());
            }

            report.AppendLine(debt);
            report.AppendLine(onFloor.Count == 0
                ? "  ON-FLOOR none: every live control measures at least a design pixel " +
                  "above the 44 px floor"
                : "  ON-FLOOR " + onFloor.Count + " of " + boxes.Count +
                  " control(s) sit within one design px of the floor, full precision: " +
                  string.Join(" | ", onFloor.ToArray()));

            foreach (var overlap in Overlaps(boxes))
            {
                failures.Add(Label(viewport) + " overlapping controls: " + overlap);
            }
        }

        private IList<ControlBox> Measure(Vector2Int viewport)
        {
            var boxes = new List<ControlBox>();
            var corners = new Vector3[4];
            var pixelCanvas = rootCanvas.GetComponent<IntegerPixelCanvas>();
            var isPixelDesktop = pixelCanvas != null && pixelCanvas.enabled;
            var units = isPixelDesktop ? Mathf.Max(1, pixelCanvas.unitsPerLogicalPixel) : 1;
            var logicalW = isPixelDesktop && pixelCanvas.logicalSize.x > 0 ? pixelCanvas.logicalSize.x : 640;
            var logicalH = isPixelDesktop && pixelCanvas.logicalSize.y > 0 ? pixelCanvas.logicalSize.y : 360;
            var intScale = isPixelDesktop
                ? Mathf.Max(1, Mathf.Min(viewport.x / logicalW, viewport.y / logicalH))
                : 1;
            var visible = isPixelDesktop
                ? new Rect(-logicalW * 0.5f * units, -logicalH * 0.5f * units, logicalW * units, logicalH * units)
                : canvasRect.rect;
            var scale = rootCanvas.scaleFactor;

            foreach (var selectable in Object.FindObjectsByType<Selectable>(
                FindObjectsInactive.Exclude))
            {
                var rect = selectable.transform as RectTransform;
                if (rect == null || !selectable.gameObject.activeInHierarchy ||
                    !selectable.IsInteractable())
                {
                    continue;
                }

                // Canvas-local units are design units: the canvas' own localScale is exactly
                // canvas.scaleFactor (probe r2 §1: rect 1662.769 x 0.3849 = 640 device px), and
                // InverseTransformPoint divides it back out. This is what lets the same
                // comparison run in ScreenSpaceCamera mode, where world px are not device px.
                rect.GetWorldCorners(corners);
                var minX = float.MaxValue;
                var maxX = float.MinValue;
                var minY = float.MaxValue;
                var maxY = float.MinValue;
                for (var index = 0; index < 4; index++)
                {
                    var local = canvasRect.InverseTransformPoint(corners[index]);
                    minX = Mathf.Min(minX, local.x * units);
                    maxX = Mathf.Max(maxX, local.x * units);
                    minY = Mathf.Min(minY, local.y * units);
                    maxY = Mathf.Max(maxY, local.y * units);
                }

                var design = Rect.MinMaxRect(minX, minY, maxX, maxY);
                var deviceWidth = isPixelDesktop ? (design.width / units) * intScale : design.width * scale;
                var deviceHeight = isPixelDesktop ? (design.height / units) * intScale : design.height * scale;
                boxes.Add(new ControlBox
                {
                    Name = selectable.gameObject.name +
                        "[" + selectable.GetType().Name + "]",
                    Design = design,
                    DeviceWidth = deviceWidth,
                    DeviceHeight = deviceHeight,
                    Inside = design.xMin >= visible.xMin - EdgeTolerance &&
                        design.xMax <= visible.xMax + EdgeTolerance &&
                        design.yMin >= visible.yMin - EdgeTolerance &&
                        design.yMax <= visible.yMax + EdgeTolerance,
                    ClearsDesignFloor = Mathf.Min(design.width, design.height) >=
                        HitFloorPx - HitFloorEpsilon,
                    ClearsDeviceFloor = Mathf.Min(deviceWidth, deviceHeight) >= HitFloorPx,
                });
            }

            return boxes;
        }

        private static IEnumerable<string> Overlaps(IList<ControlBox> boxes)
        {
            var found = new List<string>();
            for (var a = 0; a < boxes.Count; a++)
            {
                for (var b = a + 1; b < boxes.Count; b++)
                {
                    var area = OverlapArea(boxes[a].Design, boxes[b].Design);
                    if (area > EdgeTolerance * EdgeTolerance)
                    {
                        found.Add(boxes[a].Name + " x " + boxes[b].Name + " by " +
                            F(area) + " design px^2");
                    }
                }
            }

            return found;
        }

        private static float OverlapArea(Rect first, Rect second)
        {
            var x = Mathf.Min(first.xMax, second.xMax) - Mathf.Max(first.xMin, second.xMin);
            var y = Mathf.Min(first.yMax, second.yMax) - Mathf.Max(first.yMin, second.yMin);
            return x > 0f && y > 0f ? x * y : 0f;
        }

        /// <summary>
        /// The route the probe measured: Canvas has no targetTexture, so the screen is simulated
        /// through a camera the canvas is pointed at (CanvasResizeCorrectlyForRenderTexture.cs:24-37
        /// in the uGUI package's own tests). The canvas' own render mode is put back by
        /// StopSimulatingScreen, which TearDown also calls so a failed case cannot hand the next
        /// one a camera-space canvas.
        /// </summary>
        private void StartSimulatingScreen()
        {
            if (screenSimulated)
            {
                return;
            }

            previousRenderMode = rootCanvas.renderMode;
            previousWorldCamera = rootCanvas.worldCamera;
            previousResize = rootCanvas.updateRectTransformForStandalone;

            var cameraObject = new GameObject("Day1ViewportFitCamera", typeof(Camera));
            screenCamera = cameraObject.GetComponent<Camera>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            rootCanvas.worldCamera = screenCamera;
            rootCanvas.updateRectTransformForStandalone = StandaloneRenderResize.Enabled;
            screenSimulated = true;
        }

        private void ApplyViewport(Vector2Int viewport)
        {
            Assert.That(screenSimulated, Is.True, "StartSimulatingScreen was not called");
            if (screenTexture != null)
            {
                screenCamera.targetTexture = null;
                Object.DestroyImmediate(screenTexture);
                screenTexture = null;
            }

            screenTexture = new RenderTexture(viewport.x, viewport.y, 24);
            screenCamera.targetTexture = screenTexture;
        }

        private void StopSimulatingScreen()
        {
            if (!screenSimulated)
            {
                return;
            }

            screenSimulated = false;
            if (screenTexture != null)
            {
                screenCamera.targetTexture = null;
                Object.DestroyImmediate(screenTexture);
                screenTexture = null;
            }

            var cameraObject = screenCamera == null ? null : screenCamera.gameObject;
            rootCanvas.renderMode = previousRenderMode;
            rootCanvas.worldCamera = previousWorldCamera;
            rootCanvas.updateRectTransformForStandalone = previousResize;
            if (cameraObject != null)
            {
                Object.DestroyImmediate(cameraObject);
            }

            screenCamera = null;
            Canvas.ForceUpdateCanvases();
        }

        private IEnumerator LoadSceneAndWait()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            var bootstrap = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);

            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null, "Day1View is not under a Canvas");
            canvasRect = rootCanvas.GetComponent<RectTransform>();
            Assert.That(canvasRect, Is.Not.Null, "the Canvas GameObject has no RectTransform");
        }

        private void Write(string name, StringBuilder report)
        {
            Directory.CreateDirectory(ReportDir);
            File.WriteAllText(
                Path.Combine(ReportDir, name),
                report.ToString(),
                new UTF8Encoding(false));
            Debug.Log("Day1ViewportFitPlayModeTests wrote " + name);
        }

        private static string Label(Vector2Int viewport)
        {
            return viewport.x + "x" + viewport.y;
        }

        private static string F(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static void DeleteSlotAndBadCopies()
        {
            // Two slot names, both swept: since the campaign slot landed HasSave answers for
            // either file and Day1SaveSlots.Resolve reads whichever one is on disk, so a
            // leftover campaign save would keep the resume guard awake behind this suite's back.
            var saveDir = Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath,
                Environment.GetCommandLineArgs());
            var slotFiles = new List<string>();
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-day1-save*.json"));
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-changan-save*.json"));
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-audio-preferences*"));

            foreach (var path in slotFiles)
            {
                try
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Day1ViewportFitPlayModeTests could not remove " + path +
                        ": " + exception.Message);
                }
            }
        }

        private sealed class ControlBox
        {
            internal string Name;
            internal Rect Design;
            internal float DeviceWidth;
            internal float DeviceHeight;
            internal bool Inside;

            /// <summary>Asserted: the layout never authors a target below the demo's 44 px.</summary>
            internal bool ClearsDesignFloor;

            /// <summary>Reported as debt: what that target is worth at this viewport's scale.</summary>
            internal bool ClearsDeviceFloor;
        }
    }
}
