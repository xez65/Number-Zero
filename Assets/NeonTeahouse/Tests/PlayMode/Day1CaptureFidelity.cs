// Why this file exists (measured 2026-09-22, tmp/day1-stage4f-capture-scale-20260922/).
//
// Batchmode's screen is a fixed 640x480, so the scene canvas' CanvasScaler
// (ScaleWithScreenSize, 1920x1080 reference, match 0.5) computes scaleFactor = 0.3849.
// A Text mesh generated under that scale bakes its glyph bitmaps at fontSize * 0.3849 -
// a 24px label becomes a 9.24px bitmap - and the 1920x1080 capture target then magnifies
// it ~2.6x. The panel's own rect still lands exactly 1:1 on the target (the 250x44 danger
// button measures 250x44 device px either way), so only the text is destroyed: measured on
// the same label in the same panel, the untreated capture gives 173 distinct ink colours and
// zero pure-white pixels, the pinned capture exactly 1 ink colour (255,255,255) and 2px stems.
//
// 2026-09-23 (row F1): 0.3849 above is a pre-change reading. The scene canvas now runs
// ScreenMatchMode.Expand (Day1SceneBuilder.CreateCanvas), under which 640x480 reads
// min(640/1920, 480/1080) = 0.3333. Nothing in this file depends on which of the two it is: the
// pin disables the scaler and writes canvas.scaleFactor by hand.
//
// Two rulers, do not mix them up. SCALE is the probe's devPerDesign, measured below; RASTER
// QUALITY is the ink colour count and the pitch. In an untreated shot the modal ink-column
// advance reads ~23.4px instead of 24.000px, but that is a blur artifact - gray halos merge
// neighbouring glyph columns - so never divide it by 24 and call the text "scaled by 0.979";
// no such scale factor exists in any landed reading.
//
// The logged numbers that carry it, from the same frame of one capture:
//   @before-render   canvas.scaleFactor=0.3849 localScale=0.00866 devPerDesign=0.866025
//   @after-pin       canvas.scaleFactor=1      localScale=0.01    devPerDesign=1.000000
//
// A late layout pass alone does NOT fix it: forcing Canvas.ForceUpdateCanvases() after the
// render texture is attached flips scaleFactor to 1 and still renders a pixel-identical
// frame (0 pixels over threshold 8), because the meshes were already generated. The pin has
// to be in place before the meshes are regenerated, which is what this scope does.
//
// Verified 2026-09-22 (tmp/day1-stage4f-verify-1to1-20260922/): with the pin wired into
// Day1SettingsPlayModeTests and Day1ClearSavePlayModeTests, all seven shots that carry the
// button come out whiteInk == pureWhite, 1 ink colour, pitch 24.000, in one six-suite run
// (PlayMode 32/32). Before this change the same split moved between shots across rounds.
//
// Day1VisualVerificationTests carries its own inline copy of this treatment and is left
// untouched: 论文 7.25 pins the census that file produces.
using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    internal static class Day1CaptureFidelity
    {
        /// <summary>
        /// Pins <paramref name="canvas"/> to 1 device pixel per design pixel and rebuilds
        /// every text mesh under it. Dispose the result to restore the canvas' own scale and
        /// rebuild again, so nothing about the capture leaks into the frames the remaining
        /// assertions observe.
        /// </summary>
        internal static IDisposable Pin(Canvas canvas)
        {
            return new Scope(canvas);
        }

        private sealed class Scope : IDisposable
        {
            private readonly Canvas _canvas;
            private readonly CanvasScaler _scaler;
            private readonly bool _prevScalerEnabled;
            private readonly float _prevScaleFactor;
            private bool _disposed;

            internal Scope(Canvas canvas)
            {
                _canvas = canvas;
                _scaler = canvas.GetComponent<CanvasScaler>();
                _prevScalerEnabled = _scaler == null || _scaler.enabled;
                _prevScaleFactor = canvas.scaleFactor;
                if (_scaler != null)
                {
                    _scaler.enabled = false;
                }

                canvas.scaleFactor = 1f;
                DirtyTexts();
                Canvas.ForceUpdateCanvases();
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _canvas.scaleFactor = _prevScaleFactor;
                if (_scaler != null)
                {
                    _scaler.enabled = _prevScalerEnabled;
                }

                DirtyTexts();
                Canvas.ForceUpdateCanvases();
            }

            private static void DirtyTexts()
            {
                foreach (var text in Object.FindObjectsByType<Text>(
                    FindObjectsInactive.Include))
                {
                    text.SetAllDirty();
                }
            }
        }
    }
}
