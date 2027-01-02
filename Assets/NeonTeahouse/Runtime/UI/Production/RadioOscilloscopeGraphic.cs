using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// 60fps dual-trace 16-bit pixel CRT oscilloscope rendering a live drifting Chang'an target
    /// signal wave (amber) and the player's tuned receiver wave (celadon cyan -> locked gold)
    /// with frequency-coupled beat velocity, stepped pixel waveforms, phosphor echo trails,
    /// traveling carrier pulse packets, interference snow, RX/LOCK LED, RSSI bar meter, and
    /// converging golden lock brackets.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class RadioOscilloscopeGraphic : MaskableGraphic
    {
        private const float TwoPi = Mathf.PI * 2f;
        private const float LockMatchThreshold = 0.92f;

        private float targetFreqNorm = 0.6f;
        private float targetPhaseNorm = 0.35f;
        private float currentFreqNorm = 0.25f;
        private float currentPhaseNorm = 0.7f;
        private float match01;
        private float lock01;
        private float introOpen01 = 1f;
        private float timeSec;

        // Continuous phase-locked-loop scroll state for smooth frequency-coupled beat motion
        private float lastSampleTime;
        private bool hasTimeSample;
        private float targetScrollPhase;
        private float beatSlipPhase;

        private static readonly Color32 GridColor = new Color32(30, 68, 64, 108);
        private static readonly Color32 CenterAxis = new Color32(56, 122, 112, 160);
        private static readonly Color32 AxisTickMinor = new Color32(62, 134, 124, 148);
        private static readonly Color32 AxisTickMajor = new Color32(98, 180, 168, 188);
        private static readonly Color32 DividerColor = new Color32(56, 98, 92, 150);
        private static readonly Color32 BronzeFrame = new Color32(108, 82, 59, 220);
        private static readonly Color32 RecessInk = new Color32(12, 20, 22, 235);
        private static readonly Color32 TargetAmber = new Color32(230, 168, 86, 215);
        private static readonly Color32 TargetHot = new Color32(255, 226, 154, 248);
        private static readonly Color32 PlayerCyan = new Color32(99, 199, 193, 255);
        private static readonly Color32 PlayerHot = new Color32(218, 255, 248, 255);
        private static readonly Color32 LockedGold = new Color32(255, 232, 132, 255);
        private static readonly Color32 IvoryHot = new Color32(255, 250, 232, 255);
        private static readonly Color32 ScanLead = new Color32(150, 244, 228, 72);
        private static readonly Color32 ScanMid = new Color32(115, 226, 210, 34);
        private static readonly Color32 ScanTail = new Color32(80, 188, 176, 14);
        private static readonly Color32 VuEmptySlot = new Color32(24, 46, 46, 155);
        private static readonly Color32 VuCoolCyan = new Color32(74, 166, 160, 235);

        public int LastVertexCount { get; private set; }
        public float TargetScrollPhase => targetScrollPhase;
        public float PlayerScrollPhase => targetScrollPhase + beatSlipPhase;

        public void SetSignalState(float targetF, float targetP, float currentF, float currentP,
            float match, float lockProgress, float t, float openProgress01 = 1f)
        {
            targetFreqNorm = Mathf.Clamp01(targetF);
            targetPhaseNorm = Mathf.Clamp01(targetP);
            currentFreqNorm = Mathf.Clamp01(currentF);
            currentPhaseNorm = Mathf.Clamp01(currentP);
            match01 = Mathf.Clamp01(match);
            lock01 = Mathf.Clamp01(lockProgress);
            introOpen01 = Mathf.Clamp01(openProgress01);
            timeSec = t;

            UpdateScrollPhases(t);
            SetVerticesDirty();
        }

        private void UpdateScrollPhases(float t)
        {
            var targetVel = 2.8f + targetFreqNorm * 2.6f;
            var freqDiff = currentFreqNorm - targetFreqNorm;
            var beatVel = freqDiff * 2.6f;
            var freqSync = Mathf.SmoothStep(0.052f, 0.016f, Mathf.Abs(freqDiff));

            if (!hasTimeSample || t < lastSampleTime - 0.005f)
            {
                targetScrollPhase = Mathf.Repeat(t * targetVel, TwoPi * 100f);
                beatSlipPhase = WrapPi(t * beatVel) * (1f - Mathf.Max(freqSync, lock01));
                lastSampleTime = t;
                hasTimeSample = true;
                return;
            }

            var dt = Mathf.Max(0f, t - lastSampleTime);
            lastSampleTime = t;
            if (dt <= 0f) return;

            targetScrollPhase = Mathf.Repeat(targetScrollPhase + dt * targetVel, TwoPi * 100f);
            beatSlipPhase = WrapPi(beatSlipPhase + dt * beatVel);
            var pullRate = freqSync * 5.5f + lock01 * 12f;
            if (pullRate > 0.001f)
                beatSlipPhase *= Mathf.Exp(-dt * pullRate);
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GuiMotionPreferences.Changed += OnMotionPreferenceChanged;
        }

        protected override void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnMotionPreferenceChanged;
            hasTimeSample = false;
            base.OnDisable();
        }

        private void OnMotionPreferenceChanged()
        {
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width < 24f || r.height < 24f)
            {
                LastVertexCount = 0;
                return;
            }

            var reduced = GuiMotionPreferences.ReducedMotion;
            var t = reduced ? 0.6f : timeSec;
            var open01 = reduced ? 1f : introOpen01;
            var innerRect = Rect.MinMaxRect(r.xMin + 4f, r.yMin + 4f, r.xMax - 4f, r.yMax - 4f);

            if (open01 < 0.45f)
            {
                // CRT phosphor horizontal power-on beam expanding smoothly from center
                var span = Mathf.Lerp(0.04f, 1f, Mathf.SmoothStep(0f, 1f, open01 / 0.45f));
                var cx = innerRect.center.x;
                var cyBoot = innerRect.center.y;
                var hw = innerRect.width * 0.5f * span;
                AddClippedQuad(vh, cx - hw, cyBoot - 2f, cx + hw, cyBoot + 2f, innerRect, new Color32(99, 199, 193, 72));
                AddClippedQuad(vh, cx - hw, cyBoot - 0.9f, cx + hw, cyBoot + 0.9f, innerRect, PlayerCyan);
                AddClippedQuad(vh, cx - 2.5f, cyBoot - 2.5f, cx + 2.5f, cyBoot + 2.5f, innerRect, IvoryHot);
                LastVertexCount = vh.currentVertCount;
                return;
            }

            var ampScale = Mathf.SmoothStep(0.45f, 1f, open01);
            var isLocked = lock01 >= 0.99f;
            var isLocking = match01 >= LockMatchThreshold || lock01 > 0.05f;
            var interference01 = reduced ? 0f : Mathf.Clamp01((1f - match01) * (1f - lock01 * 0.92f));

            // Partition CRT screen into main dual-trace wave bay and right-hand pixel RSSI/VU bar meter
            var vuOuter = Rect.MinMaxRect(r.xMax - 16f, r.yMin + 9f, r.xMax - 6f, r.yMax - 9f);
            var waveRect = Rect.MinMaxRect(r.xMin + 8f, r.yMin + 6f, vuOuter.xMin - 4f, r.yMax - 6f);
            var cy = waveRect.center.y;
            var amp = waveRect.height * 0.36f * ampScale;

            // 1. Calm golden inner phosphor rim glow as lock stabilizes
            if (lock01 > 0.05f || isLocked)
                DrawLockInnerGlow(vh, innerRect, isLocked, reduced, t);

            // 2. Graticule grid + scrolling center-axis pixel tick marks + vertical bay divider
            DrawGraticuleAndTicks(vh, waveRect, cy, t, reduced);
            AddClippedQuad(vh, vuOuter.xMin - 2f, innerRect.yMin + 4f, vuOuter.xMin - 1f, innerRect.yMax - 4f, innerRect, DividerColor);

            // 3. Smooth multi-tier trailing vertical CRT scan beam (continuous float x, zero stutter)
            if (!reduced)
                DrawScanBeam(vh, waveRect, t, lock01);

            // 4. Lively looping pixel static snow / RF interference flecks (vanishes cleanly on lock)
            if (interference01 > 0.015f)
                DrawStaticSnow(vh, waveRect, interference01, t);

            // 5. Dual-trace stepped pixel waveforms with phosphor afterglow echoes & traveling carrier pulse packets
            var freqT = 1.6f + targetFreqNorm * 5.2f;
            var phaseT = targetPhaseNorm * TwoPi;
            var freqP = 1.6f + currentFreqNorm * 5.2f;
            var phaseP = currentPhaseNorm * TwoPi;

            var scrollT = reduced ? 2.1f : targetScrollPhase;
            var scrollP = reduced ? 2.1f : (targetScrollPhase + beatSlipPhase);

            var targetCol = lock01 > 0.35f
                ? Color32.Lerp(TargetAmber, new Color32(252, 220, 134, 232), (lock01 - 0.35f) / 0.65f)
                : TargetAmber;
            var lockTint = Mathf.Max(lock01, match01 >= LockMatchThreshold ? 0.45f : 0f);
            var playerCol = (lock01 > 0.15f || match01 >= LockMatchThreshold)
                ? Color32.Lerp(PlayerCyan, LockedGold, lockTint)
                : PlayerCyan;
            var playerNoise = reduced ? 0f : interference01 * amp * 0.30f;

            // Phosphor afterglow echo trails (slightly lagged dimmer traces)
            if (!reduced)
            {
                var targetEchoCol = new Color32(targetCol.r, targetCol.g, targetCol.b, 58);
                DrawSteppedWave(vh, waveRect, cy, amp, freqT, phaseT, scrollT - 0.58f, 0f, t, 76, 1.4f, targetEchoCol);

                var playerEchoAlpha = (byte)Mathf.RoundToInt(Mathf.Lerp(62f, 92f, lock01));
                var playerEchoCol = new Color32(playerCol.r, playerCol.g, playerCol.b, playerEchoAlpha);
                DrawSteppedWave(vh, waveRect, cy, amp, freqP, phaseP, scrollP - 0.58f, playerNoise * 0.7f, t - 0.04f, 76, 1.5f, playerEchoCol);
            }

            // Primary crisp 16-bit stepped traces
            DrawSteppedWave(vh, waveRect, cy, amp, freqT, phaseT, scrollT, 0f, t, 120, 1.6f, targetCol);
            DrawSteppedWave(vh, waveRect, cy, amp, freqP, phaseP, scrollP, playerNoise, t, 120, 2.0f, playerCol);

            // Bright traveling phosphor carrier pulse packets riding along both traces
            var targetHeadU = reduced ? 0.70f : Mathf.Repeat(t * (0.26f + targetFreqNorm * 0.16f), 1f);
            var playerHeadVel = 0.26f + currentFreqNorm * 0.16f;
            var playerHeadU = reduced
                ? 0.32f
                : (isLocked
                    ? Mathf.Repeat(targetHeadU + 0.5f, 1f)
                    : Mathf.Repeat(t * playerHeadVel + 0.37f, 1f));
            DrawCarrierPulse(vh, waveRect, cy, amp, freqT, phaseT, scrollT, 0f, t, targetHeadU,
                TargetHot, targetCol, reduced);
            DrawCarrierPulse(vh, waveRect, cy, amp, freqP, phaseP, scrollP, playerNoise, t, playerHeadU,
                isLocked ? IvoryHot : Color32.Lerp(PlayerHot, IvoryHot, lockTint), playerCol, reduced);

            // 6. Converging golden pixel lock brackets + harmonic resonance pulse pips
            if (isLocking)
                DrawLockBracketsAndResonance(vh, waveRect, cy, isLocked, reduced, t);

            // 7. Top-left blinking pixel RX/LOCK LED + cadence pips (clear of corner fretwork & wave crests)
            DrawRxLockLed(vh, innerRect, isLocked, isLocking, reduced, t);

            // 8. Right-margin vertical pixel signal-strength VU/RSSI bar meter
            DrawRssiMeter(vh, vuOuter, isLocked, reduced, t);

            LastVertexCount = vh.currentVertCount;
        }

        private void DrawLockInnerGlow(VertexHelper vh, Rect innerRect, bool isLocked, bool reduced, float t)
        {
            var breath = (reduced || !isLocked) ? 1f : (0.86f + 0.14f * Mathf.Sin(t * 2.2f));
            var intensity = isLocked ? breath : lock01 * 0.85f;
            var outerA = (byte)Mathf.RoundToInt(46f * intensity);
            var innerA = (byte)Mathf.RoundToInt(22f * intensity);
            var rimCol = new Color32(LockedGold.r, LockedGold.g, LockedGold.b, outerA);
            var softCol = new Color32(TargetAmber.r, TargetAmber.g, TargetAmber.b, innerA);

            AddClippedQuad(vh, innerRect.xMin, innerRect.yMax - 1.5f, innerRect.xMax, innerRect.yMax, innerRect, rimCol);
            AddClippedQuad(vh, innerRect.xMin, innerRect.yMin, innerRect.xMax, innerRect.yMin + 1.5f, innerRect, rimCol);
            AddClippedQuad(vh, innerRect.xMin, innerRect.yMin + 1.5f, innerRect.xMin + 1.5f, innerRect.yMax - 1.5f, innerRect, rimCol);
            AddClippedQuad(vh, innerRect.xMax - 1.5f, innerRect.yMin + 1.5f, innerRect.xMax, innerRect.yMax - 1.5f, innerRect, rimCol);

            AddClippedQuad(vh, innerRect.xMin + 1.5f, innerRect.yMax - 4f, innerRect.xMax - 1.5f, innerRect.yMax - 1.5f, innerRect, softCol);
            AddClippedQuad(vh, innerRect.xMin + 1.5f, innerRect.yMin + 1.5f, innerRect.xMax - 1.5f, innerRect.yMin + 4f, innerRect, softCol);
        }

        private static void DrawGraticuleAndTicks(VertexHelper vh, Rect waveRect, float cy, float t, bool reduced)
        {
            for (var gx = 1; gx < 8; gx++)
            {
                var x = Mathf.Lerp(waveRect.xMin, waveRect.xMax, gx / 8f);
                AddClippedQuad(vh, x - 0.5f, waveRect.yMin, x + 0.5f, waveRect.yMax, waveRect, GridColor);
            }
            for (var gy = 1; gy < 4; gy++)
            {
                var y = Mathf.Lerp(waveRect.yMin, waveRect.yMax, gy / 4f);
                var col = gy == 2 ? CenterAxis : GridColor;
                AddClippedQuad(vh, waveRect.xMin, y - 0.5f, waveRect.xMax, y + 0.5f, waveRect, col);
            }

            // Smoothly scrolling pixel tick marks along the center axis (continuous float x)
            const float spacing = 14f;
            var scrollPx = reduced ? 0f : Mathf.Repeat(t * 15f, spacing * 4f);
            var startIndex = Mathf.FloorToInt(scrollPx / spacing);
            var firstX = waveRect.xMin + (spacing - (scrollPx - startIndex * spacing));
            var tickIdx = startIndex;
            for (var tx = firstX; tx < waveRect.xMax - 1f; tx += spacing)
            {
                var isMajor = (tickIdx & 3) == 0;
                var halfH = isMajor ? 2.5f : 1.5f;
                AddClippedQuad(vh, tx - 0.5f, cy - halfH, tx + 0.5f, cy + halfH, waveRect,
                    isMajor ? AxisTickMajor : AxisTickMinor);
                tickIdx++;
            }
        }

        private static void DrawScanBeam(VertexHelper vh, Rect waveRect, float t, float lockProgress)
        {
            var bx = Mathf.Lerp(waveRect.xMin, waveRect.xMax, Mathf.Repeat(t * 0.36f, 1f));
            var goldTint = lockProgress * 0.65f;
            var leadCol = Color32.Lerp(ScanLead, new Color32(255, 238, 162, 76), goldTint);
            var midCol = Color32.Lerp(ScanMid, new Color32(246, 206, 118, 36), goldTint);
            var tailCol = Color32.Lerp(ScanTail, new Color32(230, 168, 86, 16), goldTint);

            AddClippedQuad(vh, bx - 12f, waveRect.yMin, bx - 5f, waveRect.yMax, waveRect, tailCol);
            AddClippedQuad(vh, bx - 5f, waveRect.yMin, bx - 1.5f, waveRect.yMax, waveRect, midCol);
            AddClippedQuad(vh, bx - 1.5f, waveRect.yMin, bx, waveRect.yMax, waveRect, leadCol);
        }

        private static void DrawStaticSnow(VertexHelper vh, Rect waveRect, float interference01, float t)
        {
            var count = Mathf.Clamp(Mathf.RoundToInt(interference01 * 40f), 0, 40);
            if (count <= 0) return;

            var tick = Mathf.FloorToInt(t * 18f);
            var drift = (t * 18f - tick) * 1.6f;

            for (var i = 0; i < count; i++)
            {
                var h1 = Hash01(i * 17 + tick * 31 + 11);
                var h2 = Hash01(i * 43 + tick * 19 + 73);
                var h3 = Hash01(i * 29 + tick * 13 + 97);

                var fx = Mathf.Lerp(waveRect.xMin + 2f, waveRect.xMax - 4f, h1) + (h3 > 0.5f ? drift : -drift);
                var fy = Mathf.Lerp(waveRect.yMin + 2f, waveRect.yMax - 3f, h2);

                var isDash = (i % 6 == 0) && interference01 > 0.22f;
                var w = isDash ? Mathf.Lerp(3f, 6.5f, h3) : (h3 > 0.55f ? 2f : 1.2f);
                var h = isDash ? 1f : (h3 > 0.78f ? 2f : 1.2f);
                var alpha = (byte)Mathf.RoundToInt(Mathf.Lerp(34f, 118f, h3) * interference01);

                Color32 fleckCol;
                if (h3 > 0.72f)
                    fleckCol = new Color32(TargetAmber.r, TargetAmber.g, TargetAmber.b, alpha);
                else if (h3 > 0.25f)
                    fleckCol = new Color32(PlayerCyan.r, PlayerCyan.g, PlayerCyan.b, alpha);
                else
                    fleckCol = new Color32(236, 248, 244, alpha);

                AddClippedQuad(vh, fx, fy, fx + w, fy + h, waveRect, fleckCol);
            }
        }

        private static void DrawSteppedWave(VertexHelper vh, Rect waveRect, float cy, float amp,
            float freqCycles, float phaseRad, float scrollRad, float noiseScale, float time,
            int steps, float thickness, Color32 color)
        {
            var halfT = thickness * 0.5f;
            var prevX = waveRect.xMin;
            var prevY = 0f;
            for (var i = 0; i <= steps; i++)
            {
                var u = i / (float)steps;
                var x = Mathf.Lerp(waveRect.xMin, waveRect.xMax, u);
                var y = EvaluateWaveY(u, cy, amp, freqCycles, phaseRad, scrollRad, noiseScale, time, waveRect);
                if (i > 0)
                {
                    // Crisp horizontal pixel plateau
                    AddClippedQuad(vh, prevX, prevY - halfT, x + halfT * 0.5f, prevY + halfT, waveRect, color);
                    // Crisp vertical pixel stair connector
                    if (Mathf.Abs(y - prevY) > 0.35f)
                    {
                        var minY = Mathf.Min(prevY, y) - halfT;
                        var maxY = Mathf.Max(prevY, y) + halfT;
                        AddClippedQuad(vh, x - halfT, minY, x + halfT, maxY, waveRect, color);
                    }
                }
                prevX = x;
                prevY = y;
            }
        }

        private static void DrawCarrierPulse(VertexHelper vh, Rect waveRect, float cy, float amp,
            float freqCycles, float phaseRad, float scrollRad, float noiseScale, float time,
            float headU, Color32 coreCol, Color32 trailCol, bool reduced)
        {
            var headX = Mathf.Lerp(waveRect.xMin + 2f, waveRect.xMax - 2f, headU);
            var headY = EvaluateWaveY(headU, cy, amp, freqCycles, phaseRad, scrollRad, noiseScale, time, waveRect);

            if (!reduced)
            {
                for (var k = 1; k <= 4; k++)
                {
                    var tu = headU - k * 0.014f;
                    if (tu < 0f) continue;
                    var tx = Mathf.Lerp(waveRect.xMin + 2f, waveRect.xMax - 2f, tu);
                    var ty = EvaluateWaveY(tu, cy, amp, freqCycles, phaseRad, scrollRad, noiseScale, time, waveRect);
                    var frac = 1f - k / 5f;
                    var sz = Mathf.Lerp(1.2f, 2.2f, frac);
                    var c = new Color32(trailCol.r, trailCol.g, trailCol.b,
                        (byte)Mathf.RoundToInt(trailCol.a * frac * 0.65f));
                    AddClippedQuad(vh, tx - sz * 0.5f, ty - sz * 0.5f, tx + sz * 0.5f, ty + sz * 0.5f, waveRect, c);
                }
            }

            // 16-bit cross-pixel phosphor halo around bright traveling head dot
            var haloCol = new Color32(trailCol.r, trailCol.g, trailCol.b, (byte)Mathf.RoundToInt(trailCol.a * 0.36f));
            AddClippedQuad(vh, headX - 3.5f, headY - 1.5f, headX + 3.5f, headY + 1.5f, waveRect, haloCol);
            AddClippedQuad(vh, headX - 1.5f, headY - 3.5f, headX + 1.5f, headY + 3.5f, waveRect, haloCol);
            AddClippedQuad(vh, headX - 1.5f, headY - 1.5f, headX + 1.5f, headY + 1.5f, waveRect, coreCol);
            AddClippedQuad(vh, headX - 0.5f, headY - 0.5f, headX + 0.5f, headY + 0.5f, waveRect, IvoryHot);
        }

        private void DrawLockBracketsAndResonance(VertexHelper vh, Rect waveRect, float cy, bool isLocked, bool reduced, float t)
        {
            var engage01 = isLocked
                ? 1f
                : Mathf.Clamp01(Mathf.Max(lock01, match01 >= LockMatchThreshold
                    ? 0.14f + Mathf.InverseLerp(LockMatchThreshold, 1f, match01) * 0.28f
                    : 0f));

            var pulse = (reduced || isLocked) ? 0f : Mathf.Sin(t * 9.5f) * 1.4f * (1f - lock01 * 0.5f);
            var insetX = Mathf.Lerp(10f, 50f, engage01) + pulse;
            var insetY = Mathf.Lerp(5f, 11f, engage01) + pulse * 0.35f;

            var bx0 = waveRect.xMin + insetX;
            var bx1 = waveRect.xMax - insetX;
            var by0 = waveRect.yMin + insetY;
            var by1 = waveRect.yMax - insetY;
            if (bx1 - bx0 < 24f || by1 - by0 < 16f) return;

            var armX = Mathf.Lerp(9f, 15f, engage01);
            var armY = Mathf.Lerp(6f, 10f, engage01);
            var breath = (reduced || !isLocked) ? 1f : (0.88f + 0.12f * Mathf.Sin(t * 2.2f));
            var mainAlpha = (byte)Mathf.RoundToInt(Mathf.Lerp(160f, 250f, engage01) * breath);
            var glowAlpha = (byte)Mathf.RoundToInt(Mathf.Lerp(45f, 82f, engage01) * breath);

            var bracketCol = new Color32(LockedGold.r, LockedGold.g, LockedGold.b, mainAlpha);
            var bracketGlow = new Color32(TargetAmber.r, TargetAmber.g, TargetAmber.b, glowAlpha);

            // Outer soft amber halo behind brackets + crisp 2px golden L-brackets at all 4 corners
            DrawCornerBrackets(vh, waveRect, bx0 - 1f, by0 - 1f, bx1 + 1f, by1 + 1f, armX + 1f, armY + 1f, 3f, bracketGlow);
            DrawCornerBrackets(vh, waveRect, bx0, by0, bx1, by1, armX, armY, 1.8f, bracketCol);

            // Cardinal harmonic diamond pips on lock frame
            var cx = (bx0 + bx1) * 0.5f;
            var pipPulse = reduced ? 1f : (isLocked ? (0.85f + 0.15f * Mathf.Sin(t * 2.6f)) : (0.55f + 0.45f * Mathf.Sin(t * 10.5f)));
            var pipCol = new Color32(LockedGold.r, LockedGold.g, LockedGold.b, (byte)Mathf.RoundToInt(235f * pipPulse));
            DrawPixelDiamond(vh, waveRect, cx, by1, 1.6f, pipCol);
            DrawPixelDiamond(vh, waveRect, cx, by0, 1.6f, pipCol);
            DrawPixelDiamond(vh, waveRect, bx0, cy, 1.6f, pipCol);
            DrawPixelDiamond(vh, waveRect, bx1, cy, 1.6f, pipCol);

            // Converging harmonic resonance pips along center axis
            if (isLocked)
            {
                var calmCol = new Color32(LockedGold.r, LockedGold.g, LockedGold.b, (byte)Mathf.RoundToInt(175f * breath));
                DrawPixelDiamond(vh, waveRect, cx - 28f, cy, 1.5f, calmCol);
                DrawPixelDiamond(vh, waveRect, cx + 28f, cy, 1.5f, calmCol);
                DrawPixelDiamond(vh, waveRect, cx - 56f, cy, 1.2f, new Color32(TargetAmber.r, TargetAmber.g, TargetAmber.b, (byte)Mathf.RoundToInt(135f * breath)));
                DrawPixelDiamond(vh, waveRect, cx + 56f, cy, 1.2f, new Color32(TargetAmber.r, TargetAmber.g, TargetAmber.b, (byte)Mathf.RoundToInt(135f * breath)));
            }
            else if (!reduced)
            {
                for (var p = 0; p < 2; p++)
                {
                    var u = Mathf.Repeat(t * 1.35f + p * 0.5f, 1f);
                    var alpha = (byte)Mathf.RoundToInt(Mathf.Sin(u * Mathf.PI) * 235f);
                    var travelCol = new Color32(LockedGold.r, LockedGold.g, LockedGold.b, alpha);
                    var lx = Mathf.Lerp(bx0 + 4f, cx - 4f, u);
                    var rx = Mathf.Lerp(bx1 - 4f, cx + 4f, u);
                    AddClippedQuad(vh, lx - 1.2f, cy - 1.2f, lx + 1.2f, cy + 1.2f, waveRect, travelCol);
                    AddClippedQuad(vh, rx - 1.2f, cy - 1.2f, rx + 1.2f, cy + 1.2f, waveRect, travelCol);
                }
            }
        }

        private void DrawRxLockLed(VertexHelper vh, Rect innerRect, bool isLocked, bool isLocking, bool reduced, float t)
        {
            // Placed at r.xMin + 9 .. +16, r.yMax - 15 .. -8: clear of corner fretwork and waveform crests
            var x0 = innerRect.xMin + 5f;
            var y1 = innerRect.yMax - 4f;
            var x1 = x0 + 7f;
            var y0 = y1 - 7f;

            // Dark lacquer + antique bronze bezel
            AddClippedQuad(vh, x0, y0, x1, y1, innerRect, BronzeFrame);
            AddClippedQuad(vh, x0 + 1f, y0 + 1f, x1 - 1f, y1 - 1f, innerRect, RecessInk);

            float blink;
            Color32 ledBase;
            if (isLocked)
            {
                blink = reduced ? 0.95f : (0.88f + 0.12f * Mathf.Sin(t * 2.2f));
                ledBase = LockedGold;
            }
            else if (isLocking)
            {
                blink = reduced ? 0.90f : (0.42f + 0.58f * (0.5f + 0.5f * Mathf.Sin(t * 11.5f)));
                ledBase = Color32.Lerp(TargetAmber, LockedGold, blink);
            }
            else
            {
                blink = reduced ? 0.80f : (0.28f + 0.72f * (0.5f + 0.5f * Mathf.Sin(t * 4.4f)));
                ledBase = Color32.Lerp(TargetAmber, PlayerCyan, Mathf.Clamp01(match01 * 1.15f));
            }

            var haloAlpha = (byte)Mathf.RoundToInt(74f * blink);
            AddClippedQuad(vh, x0 - 1.5f, y0 - 1.5f, x1 + 1.5f, y1 + 1.5f, innerRect,
                new Color32(ledBase.r, ledBase.g, ledBase.b, haloAlpha));
            AddClippedQuad(vh, x0 + 2f, y0 + 2f, x1 - 2f, y1 - 2f, innerRect,
                new Color32(ledBase.r, ledBase.g, ledBase.b, (byte)Mathf.RoundToInt(255f * blink)));
            // Crisp 1x1 top-left glass glint
            AddClippedQuad(vh, x0 + 2f, y1 - 3f, x0 + 3f, y1 - 2f, innerRect,
                new Color32(255, 252, 240, (byte)Mathf.RoundToInt(210f * blink)));

            // 3 tiny horizontal pixel RX cadence pips beside the LED
            var activePip = reduced ? 2 : (Mathf.FloorToInt(Mathf.Max(0f, t) * (isLocking ? 8f : 3.2f)) % 3);
            for (var p = 0; p < 3; p++)
            {
                var px = x1 + 3f + p * 3.5f;
                var py = y0 + 2f;
                var lit = isLocked || p == activePip || (isLocking && p <= activePip);
                var pCol = lit
                    ? new Color32(ledBase.r, ledBase.g, ledBase.b, (byte)(isLocked ? 225 : 210))
                    : new Color32(42, 72, 70, 130);
                AddClippedQuad(vh, px, py, px + 2f, py + 3f, innerRect, pCol);
            }
        }

        private void DrawRssiMeter(VertexHelper vh, Rect vuOuter, bool isLocked, bool reduced, float t)
        {
            if (vuOuter.height < 24f || vuOuter.width < 6f) return;

            // Recessed bronze-trimmed meter bay
            AddClippedQuad(vh, vuOuter.xMin, vuOuter.yMin, vuOuter.xMax, vuOuter.yMax, vuOuter, BronzeFrame);
            AddClippedQuad(vh, vuOuter.xMin + 1f, vuOuter.yMin + 1f, vuOuter.xMax - 1f, vuOuter.yMax - 1f, vuOuter, RecessInk);

            var inner = Rect.MinMaxRect(vuOuter.xMin + 2f, vuOuter.yMin + 2f, vuOuter.xMax - 2f, vuOuter.yMax - 2f);
            const int barCount = 12;
            const float gap = 2f;
            var segH = (inner.height - gap * (barCount - 1)) / barCount;
            if (segH < 1.5f) return;

            var flutter = (reduced || isLocked)
                ? 0f
                : (Mathf.Sin(t * 13.7f) * 0.032f + Mathf.Cos(t * 21.3f) * 0.018f) * (1f - lock01 * 0.75f);
            var level01 = isLocked ? 1f : Mathf.Clamp01(match01 + flutter);
            var litExact = level01 * barCount;
            var peakBar = Mathf.Clamp(Mathf.CeilToInt(litExact) - 1, -1, barCount - 1);

            for (var i = 0; i < barCount; i++)
            {
                var sy0 = inner.yMin + i * (segH + gap);
                var sy1 = sy0 + segH;
                var segFrac = (i + 1) / (float)barCount;
                var litAmount = Mathf.Clamp01(litExact - i);

                if (litAmount > 0.08f)
                {
                    Color32 barCol;
                    if (isLocked)
                        barCol = Color32.Lerp(TargetAmber, LockedGold, segFrac);
                    else if (i >= 10)
                        barCol = LockedGold;
                    else if (i >= 7)
                        barCol = TargetAmber;
                    else if (i >= 4)
                        barCol = PlayerCyan;
                    else
                        barCol = VuCoolCyan;

                    barCol.a = (byte)Mathf.RoundToInt(Mathf.Lerp(95f, 250f, litAmount));
                    AddClippedQuad(vh, inner.xMin, sy0, inner.xMax, sy1, inner, barCol);
                    // Subtle 1px bright top bevel on active pixel bar
                    AddClippedQuad(vh, inner.xMin, sy1 - 1f, inner.xMax, sy1, inner,
                        new Color32(255, 250, 232, (byte)Mathf.RoundToInt(75f * litAmount)));
                }
                else
                {
                    AddClippedQuad(vh, inner.xMin, sy0, inner.xMax, sy1, inner, VuEmptySlot);
                }
            }

            // Floating bright pixel peak-hold cap right above the top active bar
            if (peakBar >= 0 && !isLocked)
            {
                var rawPeakY = inner.yMin + peakBar * (segH + gap) + segH + (reduced ? 0f : Mathf.Max(0f, Mathf.Sin(t * 7.5f)) * 1.1f);
                var peakY = Mathf.Min(inner.yMax, rawPeakY);
                var peakCol = peakBar >= 10 ? LockedGold : (peakBar >= 7 ? TargetHot : PlayerHot);
                AddClippedQuad(vh, inner.xMin, peakY - 1f, inner.xMax, peakY, inner, peakCol);
            }

            // Crisp amber 92% lock-threshold notch on left edge of meter housing
            var threshY = inner.yMin + inner.height * LockMatchThreshold;
            AddClippedQuad(vh, vuOuter.xMin, threshY - 0.5f, vuOuter.xMin + 2f, threshY + 0.5f, vuOuter, TargetAmber);
        }

        private static void DrawCornerBrackets(VertexHelper vh, Rect clip, float x0, float y0, float x1, float y1,
            float armX, float armY, float t, Color32 col)
        {
            // Top-left
            AddClippedQuad(vh, x0, y1 - t, x0 + armX, y1, clip, col);
            AddClippedQuad(vh, x0, y1 - armY, x0 + t, y1, clip, col);
            // Top-right
            AddClippedQuad(vh, x1 - armX, y1 - t, x1, y1, clip, col);
            AddClippedQuad(vh, x1 - t, y1 - armY, x1, y1, clip, col);
            // Bottom-left
            AddClippedQuad(vh, x0, y0, x0 + armX, y0 + t, clip, col);
            AddClippedQuad(vh, x0, y0, x0 + t, y0 + armY, clip, col);
            // Bottom-right
            AddClippedQuad(vh, x1 - armX, y0, x1, y0 + t, clip, col);
            AddClippedQuad(vh, x1 - t, y0, x1, y0 + armY, clip, col);
        }

        private static void DrawPixelDiamond(VertexHelper vh, Rect clip, float cx, float cy, float r, Color32 col)
        {
            AddClippedQuad(vh, cx - r, cy - 0.6f, cx + r, cy + 0.6f, clip, col);
            AddClippedQuad(vh, cx - 0.6f, cy - r, cx + 0.6f, cy + r, clip, col);
        }

        private static float EvaluateWaveY(float u, float cy, float amp, float freqCycles,
            float phaseRad, float scrollRad, float noiseScale, float time, Rect waveRect)
        {
            var y = cy + Mathf.Sin(u * freqCycles * TwoPi + phaseRad - scrollRad) * amp;
            if (noiseScale > 0.001f)
            {
                var n1 = Mathf.Sin(u * 47.3f + time * 31.7f);
                var n2 = Mathf.Cos(u * 83.1f - time * 23.9f);
                var n3 = Mathf.Sin(u * 131.7f + time * 41.3f) * 0.5f;
                y += (n1 * n2 + n3 * 0.45f) * noiseScale;
            }
            return Mathf.Clamp(y, waveRect.yMin + 2f, waveRect.yMax - 2f);
        }

        private static float WrapPi(float rad)
        {
            return Mathf.Repeat(rad + Mathf.PI, TwoPi) - Mathf.PI;
        }

        private static float Hash01(int n)
        {
            var x = Mathf.Sin(n * 12.9898f + 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        private static void AddClippedQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Rect clip, Color32 c)
        {
            if (c.a == 0) return;
            var cx0 = Mathf.Max(clip.xMin, x0);
            var cy0 = Mathf.Max(clip.yMin, y0);
            var cx1 = Mathf.Min(clip.xMax, x1);
            var cy1 = Mathf.Min(clip.yMax, y1);
            if (cx1 - cx0 <= 0.01f || cy1 - cy0 <= 0.01f) return;

            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(cx0, cy0, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(cx0, cy1, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(cx1, cy1, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(cx1, cy0, 0f), c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
