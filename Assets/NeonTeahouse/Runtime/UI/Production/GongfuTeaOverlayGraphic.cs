using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Unlit pixel overlay aligned 1:1 with TeaCup (76x60, pivot top-left, y downward negative):
    /// renders the entering/tilting/retracting 16-bit Tang clay teapot, spout-connected gravity
    /// pouring stream terminating strictly at the rising liquid surface inside the elliptical cup
    /// mouth, splash droplets and surface ripple dots, always-alive rising pixel steam above the
    /// rim, subtle charcoal embers strictly below the saucer bottom, and thermal burst feedback.
    /// Keeps the opaque porcelain front wall 100% clean with zero water bleed.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class GongfuTeaOverlayGraphic : MaskableGraphic
    {
        private struct EmberSpec
        {
            public float u, y, w, h, speed, phase;
        }

        private struct SteamSpec
        {
            public float offsetX, rise, speed, phase, swayAmp, swayFreq;
            public bool wide;
        }

        private struct BubbleSpec
        {
            public float offsetX, speed, phase, drift;
        }

        private struct SolidDropSpec
        {
            public float startX, startY, targetX, targetY, delay, phase, angleDeg;
            public bool altSize;
        }

        // Exact TeaCup local geometry (CupArt is at (8, -4) size 60x50; mouth is x=24..52, y=-12..-20)
        private const float MouthCenterX = 38.0f;
        private const float FluidRectBottomY = -21.0f;
        private const float FluidRectHeight = 10.0f;
        private const float PourEnterEnd = GongfuTeaThermalController.PourEnterEnd;
        private const float PourActiveEnd = GongfuTeaThermalController.PourActiveEnd;
        private const float PourStreamTailEnd = GongfuTeaThermalController.PourStreamTailEnd;
        private const float PourTotalDuration = GongfuTeaThermalController.PourTotalDuration;
        private const float SolidDropTotalDuration = GongfuTeaThermalController.SolidIngredientDuration;
        private const float HoneyTotalDuration = GongfuTeaThermalController.HoneyIngredientDuration;
        private const float HoneyEnterEnd = 0.22f;
        private const float HoneyPourEnd = 0.95f;
        private const float HoneyTailEnd = 1.11f;

        // Teapot placement in TeaCup local space (upper-right of teacup, clear of "陈皮" & right border)
        private static readonly Vector2 TeapotRestPivot = new Vector2(70.0f, 5.5f);
        private static readonly Vector2 TeapotPourPivot = new Vector2(62.5f, -0.5f);
        private static readonly Vector2 SpoutLocalOffset = new Vector2(-13.2f, 2.4f);

        // Compact amber honey jar placement (upper-right of cup mouth, clear of "陈皮" glyphs)
        private static readonly Vector2 HoneyRestPivot = new Vector2(63.5f, 3.8f);
        private static readonly Vector2 HoneyPourPivot = new Vector2(55.0f, -0.5f);
        private static readonly Vector2 HoneyTipLocalOffset = new Vector2(-7.5f, 2.0f);

        // 16x12 hand-crafted 16-bit amber ceramic honey jar sprite (pivot col=8, row=6)
        // K=ink outline, R=wood rim, D=amber shadow, M=amber glaze, A=lit amber, W=specular, Y=honey, G=gold gleam
        private static readonly string[] HoneyJarBitmap =
        {
            "....KKKKKKKK....",
            "...KRRRRRRRRK...",
            ".KKGYYYYYYYYKK..",
            "KGGYMMAAAAAMMK..",
            ".KKYMMAAWWAMMDK.",
            "..KMMAAWAAAMMDDK",
            "..KMMAAAAAMMMDDK",
            "..KMMMAAAMMMMDDK",
            "..KMMMMMMMMMDDDK",
            "...KMMMMMMMDDDK.",
            "....KKDDDDDDKK..",
            "......KKKKKK....",
        };

        // 9 staggered solid ingredient drop trajectories (all landing strictly inside dark mouth y=-14.6..-17.6)
        private static readonly SolidDropSpec[] SolidDrops =
        {
            new SolidDropSpec { startX = 32.0f, startY =  1.6f, targetX = 31.8f, targetY = -15.4f, delay = 0.00f, phase = 0.4f, angleDeg = -18f, altSize = false },
            new SolidDropSpec { startX = 43.2f, startY =  1.0f, targetX = 43.6f, targetY = -15.6f, delay = 0.03f, phase = 1.7f, angleDeg =  20f, altSize = true  },
            new SolidDropSpec { startX = 37.6f, startY =  2.0f, targetX = 37.8f, targetY = -16.8f, delay = 0.06f, phase = 2.9f, angleDeg =  -8f, altSize = false },
            new SolidDropSpec { startX = 34.4f, startY =  0.6f, targetX = 34.6f, targetY = -17.3f, delay = 0.09f, phase = 4.1f, angleDeg =  15f, altSize = true  },
            new SolidDropSpec { startX = 41.2f, startY =  1.8f, targetX = 40.8f, targetY = -17.1f, delay = 0.12f, phase = 5.3f, angleDeg = -22f, altSize = false },
            new SolidDropSpec { startX = 30.6f, startY =  0.2f, targetX = 31.0f, targetY = -16.4f, delay = 0.15f, phase = 0.9f, angleDeg =  12f, altSize = true  },
            new SolidDropSpec { startX = 44.8f, startY =  0.4f, targetX = 44.2f, targetY = -16.5f, delay = 0.18f, phase = 2.2f, angleDeg = -14f, altSize = false },
            new SolidDropSpec { startX = 36.2f, startY =  1.4f, targetX = 36.0f, targetY = -15.0f, delay = 0.10f, phase = 3.6f, angleDeg =  24f, altSize = true  },
            new SolidDropSpec { startX = 39.8f, startY =  1.2f, targetX = 39.6f, targetY = -14.8f, delay = 0.16f, phase = 4.8f, angleDeg = -11f, altSize = false },
        };

        // 28x17 hand-crafted 16-bit Tang clay / copper-bronze teapot sprite (pivot at col=14, row=9)
        // K=ink outline, D=shadow, B=clay base, L=lit belly, H=amber highlight, G=brass finial/trim,
        // N=arched handle, S=S-curved spout
        private static readonly string[] TeapotBitmap =
        {
            ".............KK.............",
            "............KGGK............",
            "..........KKKGGKKK..........",
            "........KKLLBBBBLLKK........",
            ".......KGGLLBBBBLLGGK.......",
            ".KK....KKKKKKKKKKKKKK.......",
            "KGHK..KKLLHHLLLLBBBBKK.KKKK.",
            "KSLK.KKLLHHLLLLBBBBBBKKLLNK.",
            ".KSLKKLLHHLLLLBBBBBBDDK..KNK",
            "..KSSLLHLLLLBBBBBBBBDDK..KNK",
            "...KSSLLLLLBBBBBBBBDDDK..KNK",
            "....KSLLLLBBBBBBBBDDDDK.KNK.",
            ".....KKLLBBBBBBBBDDDDKKKNK..",
            "......KLLBBBBBBBDDDDDDKKK...",
            ".......KBBBBBBBDDDDDDK......",
            "........KKBBDDDDDDDKK.......",
            "..........KKKKKKKKK.........",
        };

        // Embers strictly below saucer bottom (saucer outline ends at local y = -47; embers sit in -52..-48)
        private static readonly EmberSpec[] Embers =
        {
            new EmberSpec { u = 0.04f, y = -51.5f, w = 2f, h = 1f, speed = 2.1f, phase = 0.2f },
            new EmberSpec { u = 0.22f, y = -51.6f, w = 2f, h = 2f, speed = 2.7f, phase = 1.4f },
            new EmberSpec { u = 0.42f, y = -52.0f, w = 2f, h = 2f, speed = 3.1f, phase = 2.6f },
            new EmberSpec { u = 0.60f, y = -50.8f, w = 2f, h = 1f, speed = 2.4f, phase = 3.9f },
            new EmberSpec { u = 0.78f, y = -51.7f, w = 2f, h = 2f, speed = 2.9f, phase = 5.1f },
            new EmberSpec { u = 0.94f, y = -50.6f, w = 2f, h = 1f, speed = 2.2f, phase = 0.9f },
        };

        // Steam wisps rising smoothly above cup rim (local y = -10.5 .. +2.5, clear of Addon buttons at +4)
        private static readonly SteamSpec[] SteamPuffs =
        {
            new SteamSpec { offsetX = -9.8f, rise = 10.5f, speed = 0.34f, phase = 0.07f, swayAmp = 1.5f, swayFreq = 1.4f, wide = false },
            new SteamSpec { offsetX = -6.2f, rise = 11.8f, speed = 0.40f, phase = 0.24f, swayAmp = 1.8f, swayFreq = 1.6f, wide = true  },
            new SteamSpec { offsetX = -2.6f, rise = 12.2f, speed = 0.36f, phase = 0.48f, swayAmp = 1.4f, swayFreq = 1.3f, wide = false },
            new SteamSpec { offsetX =  0.8f, rise = 12.4f, speed = 0.43f, phase = 0.66f, swayAmp = 1.9f, swayFreq = 1.7f, wide = true  },
            new SteamSpec { offsetX =  4.2f, rise = 11.6f, speed = 0.38f, phase = 0.83f, swayAmp = 1.6f, swayFreq = 1.5f, wide = false },
            new SteamSpec { offsetX =  7.6f, rise = 11.0f, speed = 0.41f, phase = 0.35f, swayAmp = 1.7f, swayFreq = 1.6f, wide = true  },
            new SteamSpec { offsetX = 10.2f, rise = 10.0f, speed = 0.33f, phase = 0.91f, swayAmp = 1.3f, swayFreq = 1.2f, wide = false },
        };

        // Micro-bubbles strictly inside uncovered cup mouth meniscus
        private static readonly BubbleSpec[] SteepBubbles =
        {
            new BubbleSpec { offsetX = -9.5f, speed = 0.68f, phase = 0.11f, drift =  0.8f },
            new BubbleSpec { offsetX = -4.6f, speed = 0.82f, phase = 0.37f, drift = -0.9f },
            new BubbleSpec { offsetX =  0.4f, speed = 0.74f, phase = 0.64f, drift =  0.7f },
            new BubbleSpec { offsetX =  5.2f, speed = 0.88f, phase = 0.85f, drift = -0.8f },
            new BubbleSpec { offsetX =  9.6f, speed = 0.71f, phase = 0.23f, drift =  0.9f },
        };

        private bool showEmbersWhenEmpty;
        private bool pouring;
        private float fillLevel;
        private float goldenGlow;
        private float timeSec;
        private float tempNorm = 0.5f;
        private float heatBurst;
        private float coolBurst;
        private bool steeping;
        private bool overSteeped;
        private float pourPhaseSec = -1f;
        private bool lidded;
        private bool hasSplashLiquorTint;
        private Color splashLiquorColor = Color.white;
        private string activeIngredientId;
        private float ingredientElapsedSec = -1f;

        public int LastVertexCount { get; private set; }
        public bool IsTeapotVisible { get; private set; }
        public Vector2 SpoutTipLocal { get; private set; }
        public float MouthSurfaceYLocal { get; private set; } = -16.0f;

        private static readonly Color CoolEmberColor = new Color(0.58f, 0.24f, 0.16f, 1f);
        private static readonly Color WarmAmberEmberColor = new Color(0.90f, 0.58f, 0.24f, 1f);
        private static readonly Color HotTangerineGoldColor = new Color(1.00f, 0.78f, 0.30f, 1f);
        private static readonly Color HotCoreGoldColor = new Color(1.00f, 0.92f, 0.62f, 1f);
        private static readonly Color SteamIvoryLow = new Color(0.96f, 0.93f, 0.87f, 1f);
        private static readonly Color SteamIvoryHigh = new Color(0.87f, 0.93f, 0.95f, 1f);
        private static readonly Color SteamGoldenTint = new Color(1.00f, 0.92f, 0.68f, 1f);
        private static readonly Color SteamOverSteepTint = new Color(0.94f, 0.64f, 0.36f, 1f);
        private static readonly Color CeladonBreezeA = new Color(0.388f, 0.780f, 0.757f, 1f);
        private static readonly Color CeladonBreezeB = new Color(0.750f, 0.945f, 0.935f, 1f);
        private static readonly Color StreamOuterColor = new Color(0.76f, 0.92f, 0.96f, 0.90f);
        private static readonly Color StreamCoreColor = new Color(0.96f, 0.99f, 1.00f, 0.96f);
        private static readonly Color32 WaterSplash = new Color32(214, 244, 252, 230);
        private static readonly Color32 AromaSpark = new Color32(255, 220, 126, 215);

        public void SetOverlayState(
            bool showLine,
            bool isPouring,
            float fill01,
            float goldGlow01,
            float t,
            float tempNorm01 = 0.5f,
            float heatBurst01 = 0f,
            float coolBurst01 = 0f,
            bool isSteeping = false,
            bool isOverSteeped = false,
            float pourElapsedSec = -1f,
            bool isLidded = false,
            Color? splashLiquorTint = null,
            string ingredientId = null,
            float ingredientElapsed = -1f)
        {
            showEmbersWhenEmpty = showLine;
            pouring = isPouring;
            fillLevel = Mathf.Clamp01(fill01);
            goldenGlow = Mathf.Clamp01(goldGlow01);
            timeSec = t;
            tempNorm = Mathf.Clamp01(tempNorm01);
            heatBurst = Mathf.Clamp01(heatBurst01);
            coolBurst = Mathf.Clamp01(coolBurst01);
            steeping = isSteeping;
            overSteeped = isOverSteeped;
            pourPhaseSec = pourElapsedSec >= 0f ? pourElapsedSec : (isPouring ? 0.85f : -1f);
            lidded = isLidded;
            hasSplashLiquorTint = splashLiquorTint.HasValue;
            splashLiquorColor = splashLiquorTint.HasValue ? splashLiquorTint.Value : Color.white;
            activeIngredientId = ingredientId;
            ingredientElapsedSec = ingredientElapsed;

            UpdateKinematicsCache(GuiMotionPreferences.ReducedMotion);
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GuiMotionPreferences.Changed += OnMotionPreferencesChanged;
        }

        protected override void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnMotionPreferencesChanged;
            base.OnDisable();
        }

        private void OnMotionPreferencesChanged()
        {
            UpdateKinematicsCache(GuiMotionPreferences.ReducedMotion);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 1f || r.height <= 1f)
            {
                LastVertexCount = 0;
                return;
            }

            var reduced = GuiMotionPreferences.ReducedMotion;
            var t = reduced ? 0.6f : timeSec;

            ComputePourKinematics(reduced, out var showPot, out var potPivot, out var potTiltDeg, out var potAlpha,
                out var streamActive, out var streamUStart, out var streamUEnd, out var spoutTip, out var surfaceY);
            IsTeapotVisible = showPot;
            SpoutTipLocal = spoutTip;
            MouthSurfaceYLocal = surfaceY;

            DrawCharcoalEmbers(vh, t, reduced);
            DrawSteepMicroBubbles(vh, t, surfaceY, reduced);
            if (!reduced && !showPot && !streamActive && !string.IsNullOrEmpty(activeIngredientId) && ingredientElapsedSec >= 0f)
                DrawIngredientAddition(vh, activeIngredientId, ingredientElapsedSec, t);
            if (streamActive)
                DrawPouringStreamAndSplash(vh, spoutTip, surfaceY, streamUStart, streamUEnd, t);
            if (showPot)
                DrawPixelTeapot(vh, potPivot, potTiltDeg, potAlpha);
            DrawTeaSteamWisps(vh, t, reduced);
            DrawThermalBursts(vh, reduced);
            DrawGoldenAromaSparkles(vh, t, reduced);

            LastVertexCount = vh.currentVertCount;
        }

        private void UpdateKinematicsCache(bool reduced)
        {
            ComputePourKinematics(reduced, out var showPot, out _, out _, out _, out _, out _, out _, out var spoutTip, out var surfaceY);
            IsTeapotVisible = showPot;
            SpoutTipLocal = spoutTip;
            MouthSurfaceYLocal = surfaceY;
        }

        private void ComputePourKinematics(
            bool reduced,
            out bool showPot,
            out Vector2 potPivot,
            out float potTiltDeg,
            out float potAlpha,
            out bool streamActive,
            out float streamUStart,
            out float streamUEnd,
            out Vector2 spoutTip,
            out float surfaceY)
        {
            var surfUv = GongfuTeaFluidGraphic.ComputeSurfaceUvY(fillLevel);
            surfaceY = Mathf.Clamp(FluidRectBottomY + surfUv * FluidRectHeight, -19.2f, -12.6f);

            showPot = false;
            potPivot = TeapotRestPivot;
            potTiltDeg = 0f;
            potAlpha = 0f;
            streamActive = false;
            streamUStart = 0f;
            streamUEnd = 0f;

            if (!reduced && pourPhaseSec >= 0f && pourPhaseSec < PourTotalDuration)
            {
                if (pourPhaseSec < PourEnterEnd)
                {
                    // Phase 1: Enter & Tilt (0.00s..0.30s)
                    var u = Mathf.SmoothStep(0f, 1f, pourPhaseSec / PourEnterEnd);
                    potPivot = Vector2.Lerp(TeapotRestPivot, TeapotPourPivot, u);
                    potTiltDeg = Mathf.Lerp(4f, 30f, u);
                    potAlpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(pourPhaseSec / 0.22f));
                    showPot = potAlpha > 0.02f;
                }
                else if (pourPhaseSec < PourActiveEnd)
                {
                    // Phase 2: Active Pour & Gradual Water Rise (0.30s..1.85s)
                    var activeT = pourPhaseSec - PourEnterEnd;
                    var bobY = Mathf.Sin(activeT * 3.8f) * 0.45f;
                    potPivot = new Vector2(TeapotPourPivot.x, TeapotPourPivot.y + bobY);
                    potTiltDeg = 30f + Mathf.Sin(activeT * 2.6f) * 1.1f;
                    potAlpha = 1f;
                    showPot = true;
                    streamActive = true;
                    streamUStart = 0f;
                    streamUEnd = Mathf.Clamp01(activeT / 0.10f);
                }
                else
                {
                    // Phase 3: Stream Cutoff & Righting (1.85s..2.20s)
                    var retractSpan = Mathf.Max(0.01f, PourTotalDuration - PourActiveEnd);
                    var u = Mathf.SmoothStep(0f, 1f, (pourPhaseSec - PourActiveEnd) / retractSpan);
                    potPivot = Vector2.Lerp(TeapotPourPivot, TeapotRestPivot, u);
                    potTiltDeg = Mathf.Lerp(30f, 0f, u);
                    potAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((pourPhaseSec - (PourActiveEnd + 0.07f)) / 0.28f));
                    showPot = potAlpha > 0.02f;

                    if (pourPhaseSec < PourStreamTailEnd)
                    {
                        var tailSpan = Mathf.Max(0.01f, PourStreamTailEnd - PourActiveEnd);
                        streamActive = true;
                        streamUStart = Mathf.Clamp01((pourPhaseSec - PourActiveEnd) / tailSpan);
                        streamUEnd = 1f;
                    }
                }
            }
            else if (reduced && pouring)
            {
                // Clean static reference frame under ReducedMotion if pouring state is active
                potPivot = TeapotPourPivot;
                potTiltDeg = 30f;
                potAlpha = 0f;
                showPot = false;
                streamActive = false;
            }

            var rad = potTiltDeg * Mathf.Deg2Rad;
            var cos = Mathf.Cos(rad);
            var sin = Mathf.Sin(rad);
            spoutTip = new Vector2(
                potPivot.x + SpoutLocalOffset.x * cos - SpoutLocalOffset.y * sin,
                potPivot.y + SpoutLocalOffset.x * sin + SpoutLocalOffset.y * cos);
        }

        private void DrawIngredientAddition(VertexHelper vh, string ingredientId, float elapsed, float t)
        {
            if (string.Equals(ingredientId, "honey", System.StringComparison.Ordinal))
            {
                DrawHoneyPour(vh, elapsed, t);
                return;
            }
            DrawSolidIngredientDrop(vh, ingredientId, elapsed);
        }

        private void DrawHoneyPour(VertexHelper vh, float elapsed, float t)
        {
            if (elapsed < 0f || elapsed >= HoneyTotalDuration) return;

            Vector2 pivot;
            float tiltDeg;
            float jarAlpha;
            var ribbonActive = false;
            var uStart = 0f;
            var uEnd = 0f;
            var ribbonWidth = 2.4f;

            if (elapsed < HoneyEnterEnd)
            {
                // Phase 1: Honey jar enters & tilts (0.00..0.22s)
                var u = Mathf.SmoothStep(0f, 1f, elapsed / HoneyEnterEnd);
                pivot = Vector2.Lerp(HoneyRestPivot, HoneyPourPivot, u);
                tiltDeg = Mathf.Lerp(4f, 34f, u);
                jarAlpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.16f));
            }
            else if (elapsed < HoneyPourEnd)
            {
                // Phase 2: Glossy thick golden-amber honey ribbon pouring (0.22..0.95s)
                var activeT = elapsed - HoneyEnterEnd;
                pivot = new Vector2(HoneyPourPivot.x, HoneyPourPivot.y + Mathf.Sin(activeT * 3.2f) * 0.35f);
                tiltDeg = 34f + Mathf.Sin(activeT * 2.4f) * 1.2f;
                jarAlpha = 1f;
                ribbonActive = true;
                uStart = 0f;
                uEnd = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(activeT / 0.14f));
            }
            else
            {
                // Phase 3: Honey thread thins + final drop + jar rights & fades out (0.95..1.25s)
                var retractU = Mathf.SmoothStep(0f, 1f, (elapsed - HoneyPourEnd) / (HoneyTotalDuration - HoneyPourEnd));
                pivot = Vector2.Lerp(HoneyPourPivot, HoneyRestPivot, retractU);
                tiltDeg = Mathf.Lerp(34f, 0f, retractU);
                jarAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - (HoneyPourEnd + 0.05f)) / 0.25f));

                if (elapsed < HoneyTailEnd)
                {
                    var tailU = Mathf.Clamp01((elapsed - HoneyPourEnd) / (HoneyTailEnd - HoneyPourEnd));
                    ribbonActive = true;
                    uStart = tailU;
                    uEnd = 1f;
                    ribbonWidth = Mathf.Lerp(2.2f, 1.0f, tailU);
                }
            }

            var rad = tiltDeg * Mathf.Deg2Rad;
            var cos = Mathf.Cos(rad);
            var sin = Mathf.Sin(rad);
            var tip = new Vector2(
                pivot.x + HoneyTipLocalOffset.x * cos - HoneyTipLocalOffset.y * sin,
                pivot.y + HoneyTipLocalOffset.x * sin + HoneyTipLocalOffset.y * cos);

            const float poolX = MouthCenterX;
            const float poolY = -16.5f;

            // Pooling glossy amber honey swirl strictly inside dark cup mouth (y = -18.0..-15.0)
            if (elapsed >= 0.33f)
            {
                var growU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 0.33f) / 0.45f));
                var fadeOut = elapsed > 1.06f ? 1f - Mathf.Clamp01((elapsed - 1.06f) / (HoneyTotalDuration - 1.06f)) : 1f;
                var poolW = Mathf.Lerp(4.8f, 9.0f, growU);
                var poolH = Mathf.Lerp(2.0f, 3.0f, growU);
                var poolA = Mathf.Clamp01(growU * 1.4f) * fadeOut;

                var darkAmber = new Color32(194, 108, 16, (byte)Mathf.RoundToInt(235f * poolA));
                var brightAmber = new Color32(240, 168, 46, (byte)Mathf.RoundToInt(245f * poolA));
                var specGold = new Color32(255, 226, 118, (byte)Mathf.RoundToInt(250f * poolA));

                var y0 = Mathf.Max(-18.2f, poolY - poolH * 0.5f);
                AddQuad(vh, poolX - poolW * 0.5f, y0, poolX + poolW * 0.5f, y0 + poolH, darkAmber);
                AddQuad(vh, poolX - poolW * 0.32f, y0 + 0.5f, poolX + poolW * 0.32f, y0 + poolH - 0.5f, brightAmber);

                var glintX = poolX + Mathf.Sin(t * 3.4f) * (poolW * 0.22f);
                AddQuad(vh, glintX - 0.8f, y0 + poolH * 0.45f, glintX + 0.8f, y0 + poolH * 0.45f + 1.0f, specGold);
            }

            // Viscous slow-flowing golden-amber honey ribbon from jar lip to cup mouth center
            if (ribbonActive && uEnd > uStart + 0.01f)
            {
                const int segments = 18;
                var flowPhase = Mathf.Repeat(t * 2.6f, 1f);
                for (var i = 0; i < segments; i++)
                {
                    var u = (i + flowPhase * 0.5f) / segments;
                    if (u < uStart || u > uEnd) continue;

                    var coil = Mathf.Sin(u * Mathf.PI * 2.2f - t * 4.2f) * 0.45f * Mathf.Sin(u * Mathf.PI);
                    var px = Mathf.Lerp(tip.x, poolX, u) + coil;
                    var py = Mathf.Lerp(tip.y, poolY, u * u);
                    if (py < poolY) py = poolY;

                    var w = ribbonWidth * Mathf.Lerp(1.08f, 0.86f, u);
                    var h = 2.0f;
                    var y0 = Mathf.Max(poolY, py - h * 0.5f);

                    AddQuad(vh, px - w * 0.5f, y0, px + w * 0.5f, y0 + h, new Color32(216, 128, 22, 245));

                    var gleam = 0.5f + 0.5f * Mathf.Sin(u * 12f - t * 9.5f);
                    if (gleam > 0.38f)
                    {
                        var ga = (byte)Mathf.RoundToInt(Mathf.Lerp(165f, 250f, gleam));
                        AddQuad(vh, px - 0.45f, y0 + 0.3f, px + 0.55f, y0 + h - 0.3f, new Color32(255, 201, 74, ga));
                    }
                }
            }

            // Final glossy honey bead dropping cleanly into cup mouth during Phase 3 cutoff
            if (elapsed >= HoneyPourEnd && elapsed < HoneyTailEnd + 0.05f)
            {
                var beadU = Mathf.Clamp01((elapsed - HoneyPourEnd) / (HoneyTailEnd + 0.05f - HoneyPourEnd));
                var bx = Mathf.Lerp(tip.x, poolX, beadU);
                var by = Mathf.Max(poolY, Mathf.Lerp(tip.y, poolY, beadU * beadU));
                var ba = (byte)Mathf.RoundToInt((1f - Mathf.Clamp01((beadU - 0.75f) / 0.25f)) * 245f);
                AddQuad(vh, bx - 1.0f, by, bx + 1.0f, by + 2.0f, new Color32(216, 128, 22, ba));
                AddQuad(vh, bx - 0.5f, by + 0.7f, bx + 0.5f, by + 1.7f, new Color32(255, 209, 92, ba));
            }

            // Draw amber ceramic honey jar on top of ribbon origin
            if (jarAlpha > 0.02f)
                DrawHoneyJar(vh, pivot, cos, sin, jarAlpha);
        }

        private static void DrawHoneyJar(VertexHelper vh, Vector2 pivot, float cos, float sin, float alpha)
        {
            var rows = HoneyJarBitmap.Length;
            const float pivotCol = 8.0f;
            const float pivotRow = 6.0f;

            for (var row = 0; row < rows; row++)
            {
                var line = HoneyJarBitmap[row];
                var len = line.Length;
                var ly1 = pivotRow - row;
                var ly0 = ly1 - 1.0f;
                var col = 0;
                while (col < len)
                {
                    var ch = line[col];
                    if (ch == '.')
                    {
                        col++;
                        continue;
                    }
                    var endCol = col + 1;
                    while (endCol < len && line[endCol] == ch)
                        endCol++;

                    var c32 = ResolveHoneyJarPalette(ch, alpha);
                    AddRotatedQuad(vh, pivot, cos, sin, col - pivotCol, ly0, endCol - pivotCol, ly1, c32);
                    col = endCol;
                }
            }
        }

        private static Color32 ResolveHoneyJarPalette(char ch, float alpha)
        {
            Color32 c;
            switch (ch)
            {
                case 'K': c = new Color32(24, 18, 22, 255); break;
                case 'R': c = new Color32(109, 62, 28, 255); break;
                case 'D': c = new Color32(125, 78, 34, 255); break;
                case 'M': c = new Color32(182, 123, 60, 255); break;
                case 'A': c = new Color32(226, 180, 102, 255); break;
                case 'W': c = new Color32(255, 240, 176, 255); break;
                case 'Y': c = new Color32(240, 168, 46, 255); break;
                case 'G': c = new Color32(255, 209, 92, 255); break;
                default:  c = new Color32(0, 0, 0, 0); break;
            }
            c.a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01(alpha));
            return c;
        }

        private void DrawSolidIngredientDrop(VertexHelper vh, string ingredientId, float elapsed)
        {
            if (elapsed < 0f || elapsed >= SolidDropTotalDuration) return;

            int count;
            float dropDur;
            float flutterAmp;
            float bounceH;
            float gravityMix;

            switch (ingredientId)
            {
                case "osmanthus":
                    count = 9; dropDur = 0.36f; flutterAmp = 2.0f; bounceH = 0.9f; gravityMix = 0.45f;
                    break;
                case "mint":
                    count = 5; dropDur = 0.35f; flutterAmp = 1.8f; bounceH = 1.1f; gravityMix = 0.50f;
                    break;
                case "aged_peel":
                    count = 5; dropDur = 0.23f; flutterAmp = 0.35f; bounceH = 1.6f; gravityMix = 0.92f;
                    break;
                case "oolong":
                    count = 7; dropDur = 0.25f; flutterAmp = 0.30f; bounceH = 1.8f; gravityMix = 0.90f;
                    break;
                case "longjing":
                    count = 7; dropDur = 0.31f; flutterAmp = 1.0f; bounceH = 1.2f; gravityMix = 0.65f;
                    break;
                case "black":
                    count = 7; dropDur = 0.28f; flutterAmp = 0.55f; bounceH = 1.3f; gravityMix = 0.80f;
                    break;
                default: // "white" or any fallback solid leaf
                    count = 7; dropDur = 0.30f; flutterAmp = 0.80f; bounceH = 1.3f; gravityMix = 0.72f;
                    break;
            }

            // Smooth settle-fade into the dark cup interior across 0.60..0.78s
            var globalFade = elapsed > 0.60f
                ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 0.60f) / (SolidDropTotalDuration - 0.60f)))
                : 1f;
            if (globalFade <= 0.01f) return;

            for (var i = 0; i < count && i < SolidDrops.Length; i++)
            {
                var p = SolidDrops[i];
                var flightT = elapsed - p.delay;
                if (flightT < 0f) continue;

                var fadeIn = Mathf.Clamp01(flightT / 0.055f);
                var alpha = fadeIn * globalFade;
                if (alpha <= 0.02f) continue;

                float px;
                float py;
                float angleDeg = p.angleDeg;

                if (flightT < dropDur)
                {
                    var u = Mathf.Clamp01(flightT / dropDur);
                    var fallU = Mathf.Lerp(u, u * u, gravityMix);
                    var flutter = Mathf.Sin(u * Mathf.PI * 2.4f + p.phase) * flutterAmp * (1f - u * 0.45f);
                    px = Mathf.Lerp(p.startX, p.targetX, u) + flutter;
                    py = Mathf.Lerp(p.startY, p.targetY, fallU);
                    angleDeg = p.angleDeg + Mathf.Sin(u * Mathf.PI * 2f + p.phase) * (flutterAmp * 12f);
                }
                else
                {
                    // Tiny dry landing settle-hop strictly inside the dark cup mouth
                    var settleT = flightT - dropDur;
                    const float bounceDur = 0.14f;
                    var hop = settleT < bounceDur
                        ? Mathf.Sin((settleT / bounceDur) * Mathf.PI) * bounceH
                        : 0f;
                    var slide = Mathf.Min(1f, settleT / bounceDur) * ((i % 2 == 0) ? -0.5f : 0.5f);
                    px = p.targetX + slide;
                    py = p.targetY + hop;
                    angleDeg = p.angleDeg * 0.5f;
                }

                // Clamp strictly inside horizontal mouth lane & never below -18.4f (0% porcelain front bleed)
                px = Mathf.Clamp(px, 27.0f, 49.0f);
                py = Mathf.Max(-18.4f, py);

                DrawSolidPieceSprite(vh, ingredientId, new Vector2(px, py), angleDeg, p.altSize, alpha);
            }
        }

        private static void DrawSolidPieceSprite(
            VertexHelper vh,
            string ingredientId,
            Vector2 pos,
            float angleDeg,
            bool altSize,
            float alpha)
        {
            var aByte = (byte)Mathf.RoundToInt(245f * Mathf.Clamp01(alpha));
            if (aByte == 0) return;

            var rad = angleDeg * Mathf.Deg2Rad;
            var cos = Mathf.Cos(rad);
            var sin = Mathf.Sin(rad);

            switch (ingredientId)
            {
                case "white":
                {
                    // Slender silvery-sage twisted tea needle (3x1 / 2x1 + subtle underside shadow)
                    var halfW = altSize ? 1.0f : 1.5f;
                    AddRotatedQuad(vh, pos, cos, sin, -halfW, -0.8f, halfW, 0.2f, new Color32(59, 68, 56, aByte));
                    AddRotatedQuad(vh, pos, cos, sin, -halfW, -0.2f, halfW, 0.8f, new Color32(139, 160, 130, aByte));
                    AddRotatedQuad(vh, pos, cos, sin, 0.0f, -0.2f, halfW, 0.8f, new Color32(210, 217, 199, aByte));
                    break;
                }
                case "longjing":
                {
                    // Flat tender bright-green blade (3x1 / 2x2)
                    var w = altSize ? 2.0f : 3.0f;
                    var h = altSize ? 2.0f : 1.2f;
                    AddRotatedQuad(vh, pos, cos, sin, -w * 0.5f, -h * 0.5f, w * 0.5f, h * 0.5f, new Color32(94, 162, 56, aByte));
                    AddRotatedQuad(vh, pos, cos, sin, 0.0f, -h * 0.35f, w * 0.5f, h * 0.5f, new Color32(154, 212, 92, aByte));
                    break;
                }
                case "oolong":
                {
                    // Compact rolled dark-roasted tea pearl (2x2 with warm highlight)
                    AddQuad(vh, pos.x - 1.0f, pos.y - 1.0f, pos.x + 1.0f, pos.y + 1.0f, new Color32(108, 70, 42, aByte));
                    AddQuad(vh, pos.x - 1.0f, pos.y - 1.0f, pos.x + 1.0f, pos.y - 0.1f, new Color32(58, 34, 22, aByte));
                    AddQuad(vh, pos.x - 0.9f, pos.y + 0.0f, pos.x + 0.1f, pos.y + 1.0f, new Color32(164, 114, 68, aByte));
                    break;
                }
                case "black":
                {
                    // Dark ruby-brown twisted needle with Jin Jun Mei golden tip (3x1 / 2x1)
                    var halfW = altSize ? 1.0f : 1.5f;
                    AddRotatedQuad(vh, pos, cos, sin, -halfW, -0.55f, halfW, 0.55f, new Color32(100, 36, 27, aByte));
                    AddRotatedQuad(vh, pos, cos, sin, halfW - 1.0f, -0.55f, halfW, 0.55f, new Color32(217, 140, 58, aByte));
                    break;
                }
                case "osmanthus":
                {
                    // Delicate tiny bright-gold osmanthus blossom (1x1 / 2x1 + pale gold center)
                    var w = altSize ? 1.2f : 2.0f;
                    AddQuad(vh, pos.x - w * 0.5f, pos.y - 0.5f, pos.x + w * 0.5f, pos.y + 0.7f, new Color32(244, 196, 56, aByte));
                    AddQuad(vh, pos.x - 0.45f, pos.y - 0.1f, pos.x + 0.55f, pos.y + 0.9f, new Color32(255, 240, 153, aByte));
                    break;
                }
                case "mint":
                {
                    // Crisp serrated emerald mint leaf (3x2 / 2x2 + bright vein highlight)
                    var w = altSize ? 2.2f : 3.0f;
                    var h = 2.0f;
                    AddRotatedQuad(vh, pos, cos, sin, -w * 0.5f, -h * 0.5f, w * 0.5f, h * 0.5f, new Color32(29, 104, 64, aByte));
                    AddRotatedQuad(vh, pos, cos, sin, -w * 0.42f, -h * 0.35f, w * 0.48f, h * 0.48f, new Color32(47, 168, 102, aByte));
                    AddRotatedQuad(vh, pos, cos, sin, -w * 0.25f, -0.25f, w * 0.35f, 0.45f, new Color32(120, 228, 160, aByte));
                    break;
                }
                case "aged_peel":
                {
                    // Heavier curved dark-tangerine dried peel shard (3x2 / 2x2 + inner pith highlight)
                    var w = altSize ? 2.4f : 3.2f;
                    var h = 2.0f;
                    AddRotatedQuad(vh, pos, cos, sin, -w * 0.5f, -h * 0.5f, w * 0.5f, h * 0.5f, new Color32(90, 34, 12, aByte));
                    AddRotatedQuad(vh, pos, cos, sin, -w * 0.45f, -h * 0.25f, w * 0.45f, h * 0.48f, new Color32(158, 68, 26, aByte));
                    AddRotatedQuad(vh, pos, cos, sin, -w * 0.30f, 0.0f, w * 0.30f, h * 0.48f, new Color32(216, 122, 56, aByte));
                    break;
                }
                default:
                {
                    AddQuad(vh, pos.x - 1.0f, pos.y - 0.5f, pos.x + 1.0f, pos.y + 0.5f, new Color32(180, 195, 160, aByte));
                    break;
                }
            }
        }

        private void DrawPixelTeapot(VertexHelper vh, Vector2 pivot, float tiltDeg, float alpha)
        {
            if (alpha <= 0.01f) return;

            var rad = tiltDeg * Mathf.Deg2Rad;
            var cos = Mathf.Cos(rad);
            var sin = Mathf.Sin(rad);
            var rows = TeapotBitmap.Length;
            const float pivotCol = 14.0f;
            const float pivotRow = 9.0f;

            for (var row = 0; row < rows; row++)
            {
                var line = TeapotBitmap[row];
                var len = line.Length;
                var ly1 = pivotRow - row;
                var ly0 = ly1 - 1.0f;
                var col = 0;
                while (col < len)
                {
                    var ch = line[col];
                    if (ch == '.')
                    {
                        col++;
                        continue;
                    }
                    var endCol = col + 1;
                    while (endCol < len && line[endCol] == ch)
                        endCol++;

                    var c32 = ResolveTeapotPalette(ch, alpha);
                    AddRotatedQuad(vh, pivot, cos, sin, col - pivotCol, ly0, endCol - pivotCol, ly1, c32);
                    col = endCol;
                }
            }
        }

        private static Color32 ResolveTeapotPalette(char ch, float alpha)
        {
            Color32 c;
            switch (ch)
            {
                case 'K': c = new Color32(24, 18, 22, 255); break;
                case 'D': c = new Color32(78, 38, 27, 255); break;
                case 'B': c = new Color32(125, 64, 44, 255); break;
                case 'L': c = new Color32(164, 92, 62, 255); break;
                case 'H': c = new Color32(236, 174, 88, 255); break;
                case 'G': c = new Color32(218, 166, 86, 255); break;
                case 'N': c = new Color32(112, 58, 40, 255); break;
                case 'S': c = new Color32(146, 78, 52, 255); break;
                default:  c = new Color32(0, 0, 0, 0); break;
            }
            c.a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01(alpha));
            return c;
        }

        private void DrawPouringStreamAndSplash(
            VertexHelper vh,
            Vector2 spoutTip,
            float surfaceY,
            float uStart,
            float uEnd,
            float t)
        {
            if (uEnd <= uStart + 0.01f) return;

            var endX = MouthCenterX;
            var endY = Mathf.Clamp(surfaceY, -19.2f, -12.6f);

            // Gravity parabola from exact rotated spout tip to exact rising liquid surface inside mouth
            // (every quad stays >= endY >= -19.2f, never crossing the opaque front porcelain wall)
            const int segments = 16;
            var flowPhase = Mathf.Repeat(t * 6.5f, 1f);
            for (var i = 0; i < segments; i++)
            {
                var u = (i + flowPhase) / segments;
                if (u < uStart || u > uEnd) continue;

                var px = Mathf.Lerp(spoutTip.x, endX, u);
                var py = Mathf.Lerp(spoutTip.y, endY, u * u);
                if (py < endY) py = endY;

                var shimmer = 0.5f + 0.5f * Mathf.Sin(u * 14f - t * 18f);
                var outer = StreamOuterColor;
                outer.a = Mathf.Lerp(0.76f, 0.94f, shimmer);
                var w = (u < 0.35f) ? 2.1f : 1.75f;
                var h = 2.0f;
                var y0 = Mathf.Max(endY, py - h * 0.5f);
                AddQuad(vh, px - w * 0.5f, y0, px + w * 0.5f, y0 + h, (Color32)outer);

                var core = StreamCoreColor;
                core.a = Mathf.Lerp(0.65f, 0.96f, shimmer);
                AddQuad(vh, px - 0.45f, y0 + 0.3f, px + 0.45f, y0 + h - 0.2f, (Color32)core);
            }

            // Impact splash droplets & expanding elliptical surface ripple dots inside the cup mouth
            if (uEnd >= 0.95f)
            {
                var surfUv = Mathf.Clamp01((endY - FluidRectBottomY) / FluidRectHeight);
                var dyNorm = Mathf.Clamp((surfUv - 0.5f) / 0.395f, -0.95f, 0.95f);
                var mouthHalfW = Mathf.Sqrt(Mathf.Max(0.04f, 1f - dyNorm * dyNorm)) * 0.435f * 32.0f;
                var maxRippleX = Mathf.Max(2.5f, mouthHalfW - 2.2f);

                // Subtle liquor-tinted specular colors for splash droplets & surface ripple ticks
                // (keeps falling kettle stream clear hot water, while splashes reflect the tea color)
                Color splashTintCol = WaterSplash;
                Color rippleTintCol = new Color(0.925f, 0.980f, 1.000f, 1f);
                if (hasSplashLiquorTint)
                {
                    var liftedLiquor = new Color(
                        Mathf.Clamp01(splashLiquorColor.r * 1.28f + 0.12f),
                        Mathf.Clamp01(splashLiquorColor.g * 1.28f + 0.10f),
                        Mathf.Clamp01(splashLiquorColor.b * 1.28f + 0.08f),
                        1f);
                    splashTintCol = Color.Lerp(new Color(0.86f, 0.93f, 0.94f, 1f), liftedLiquor, 0.48f);
                    rippleTintCol = Color.Lerp(new Color(0.92f, 0.96f, 0.97f, 1f), liftedLiquor, 0.46f);
                }

                // 5 upward-arcing splash droplets right at the rising meniscus (always >= endY)
                for (var d = 0; d < 5; d++)
                {
                    var phase = Mathf.Repeat(t * 4.8f + d * 0.21f, 1f);
                    var dir = (d - 2.0f) * 2.6f;
                    var offsetX = Mathf.Clamp(dir * phase + Mathf.Sin(d * 2.1f) * 0.5f, -maxRippleX, maxRippleX);
                    var dx = endX + offsetX;
                    var arcH = 2.2f + (d % 3) * 0.95f;
                    var dy = endY + Mathf.Sin(phase * Mathf.PI) * arcH;
                    var dc = (Color32)splashTintCol;
                    dc.a = (byte)Mathf.RoundToInt(Mathf.Sin(phase * Mathf.PI) * 225f);
                    AddQuad(vh, dx - 0.5f, dy, dx + 0.5f, dy + 1f, dc);
                }

                // Expanding horizontal elliptical ripple highlight ticks strictly inside the dark mouth width
                for (var rIdx = 0; rIdx < 2; rIdx++)
                {
                    var rPhase = Mathf.Repeat(t * 2.4f + rIdx * 0.5f, 1f);
                    var rx = Mathf.Min(maxRippleX - 1.5f, 1.4f + rPhase * (maxRippleX - 2.4f));
                    if (rx <= 0.8f) continue;
                    var rc = (Color32)rippleTintCol;
                    rc.a = (byte)Mathf.RoundToInt(Mathf.Sin(rPhase * Mathf.PI) * 190f);
                    var ry = Mathf.Clamp(endY + 0.2f, -19.0f, -12.6f);
                    AddQuad(vh, endX - rx - 1.5f, ry, endX - rx + 0.5f, ry + 1f, rc);
                    AddQuad(vh, endX + rx - 0.5f, ry, endX + rx + 1.5f, ry + 1f, rc);
                }
            }
        }

        private void DrawCharcoalEmbers(VertexHelper vh, float t, bool reduced)
        {
            if (!showEmbersWhenEmpty && fillLevel <= 0.05f) return;

            var effectiveTemp = reduced
                ? tempNorm
                : Mathf.Clamp01(tempNorm + heatBurst * 0.35f - coolBurst * 0.28f);
            const float spanLeft = 24.0f;
            const float spanWidth = 26.0f;

            // Subtle warm heat shimmer glow strictly below the saucer bottom (local y = -52..-48)
            var bedPulse = reduced ? 0.5f : (0.5f + 0.5f * Mathf.Sin(t * 2.6f + Mathf.Sin(t * 1.1f) * 0.8f));
            var bedAlpha = Mathf.Lerp(0.10f, 0.30f, effectiveTemp) * Mathf.Lerp(0.75f, 1.0f, bedPulse);
            var bedColor = EvaluateEmberColor(effectiveTemp, bedPulse * 0.5f, bedAlpha);
            var bedShift = reduced ? 0f : Mathf.Sin(t * 1.9f) * 1.2f;
            AddQuad(vh, spanLeft + 2f + bedShift, -49.4f, spanLeft + spanWidth - 2f + bedShift, -48.4f, bedColor);

            // 6 staggered glowing pixel charcoal embers strictly below saucer bottom
            for (var i = 0; i < Embers.Length; i++)
            {
                var e = Embers[i];
                var pulse = reduced
                    ? (0.45f + 0.25f * ((i % 2 == 0) ? 1f : 0f))
                    : (0.5f + 0.5f * Mathf.Sin(t * e.speed + e.phase + Mathf.Sin(t * 1.15f + i) * 0.55f));
                var minA = Mathf.Lerp(0.34f, 0.72f, effectiveTemp);
                var maxA = Mathf.Lerp(0.56f, 0.98f, effectiveTemp);
                var alpha = Mathf.Lerp(minA, maxA, pulse);
                var ex = spanLeft + e.u * spanWidth;
                var col = EvaluateEmberColor(effectiveTemp, pulse, alpha);
                AddQuad(vh, ex, e.y, ex + e.w, e.y + e.h, col);
            }

            // Tiny rising heat-shimmer motes within the under-saucer band (local y = -51.8..-49.0)
            if (!reduced && effectiveTemp > 0.15f)
            {
                var moteSpeed = Mathf.Lerp(0.45f, 1.05f, effectiveTemp);
                for (var i = 0; i < 3; i++)
                {
                    var u = Mathf.Repeat(t * (moteSpeed + i * 0.14f) + i * 0.37f, 1f);
                    var mx = spanLeft + (0.18f + i * 0.31f) * spanWidth + Mathf.Sin(u * Mathf.PI * 2f + i * 1.7f) * 1.5f;
                    var my = Mathf.Lerp(-51.8f, -49.0f, u);
                    var ma = Mathf.Sin(u * Mathf.PI) * Mathf.Lerp(0.24f, 0.72f, effectiveTemp);
                    var mc = EvaluateEmberColor(effectiveTemp, 0.85f, ma);
                    AddQuad(vh, mx, my, mx + 1f, my + 1f, mc);
                }
            }
        }

        private void DrawSteepMicroBubbles(VertexHelper vh, float t, float surfaceY, bool reduced)
        {
            if (!steeping || lidded || fillLevel <= 0.15f) return;

            var meniscusY = Mathf.Clamp(surfaceY, -18.5f, -13.0f);
            var baseCol = new Color(0.96f, 0.98f, 0.94f, 1f);
            if (goldenGlow > 0.1f)
                baseCol = Color.Lerp(baseCol, new Color(1.00f, 0.91f, 0.58f, 1f), goldenGlow * 0.75f);
            if (overSteeped)
                baseCol = Color.Lerp(baseCol, new Color(0.96f, 0.77f, 0.52f, 1f), 0.65f);

            var count = reduced ? 3 : SteepBubbles.Length;
            for (var i = 0; i < count; i++)
            {
                var b = SteepBubbles[i];
                if (reduced)
                {
                    var rx = MouthCenterX + (i - 1) * 6.5f;
                    var ry = meniscusY - 0.6f + (i % 2) * 0.6f;
                    var rc = baseCol;
                    rc.a = 0.62f;
                    AddQuad(vh, rx, ry, rx + 1f, ry + 1f, (Color32)rc);
                    continue;
                }

                var u = Mathf.Repeat(t * b.speed + b.phase, 1f);
                if (u < 0.78f)
                {
                    var riseU = u / 0.78f;
                    var bx = MouthCenterX + b.offsetX + Mathf.Sin(riseU * Mathf.PI * 2f + i * 1.3f) * b.drift;
                    var by = Mathf.Lerp(Mathf.Max(-19.0f, meniscusY - 2.6f), meniscusY + 0.2f, riseU);
                    var fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(riseU / 0.22f));
                    var c = baseCol;
                    c.a = fadeIn * 0.78f;
                    AddQuad(vh, bx, by, bx + 1f, by + 1f, (Color32)c);
                }
                else
                {
                    var popU = (u - 0.78f) / 0.22f;
                    var popA = (1f - popU) * 0.65f;
                    var cx = MouthCenterX + b.offsetX;
                    var spread = 0.6f + popU * 1.2f;
                    var c = baseCol;
                    c.a = popA;
                    var c32 = (Color32)c;
                    AddQuad(vh, cx - spread, meniscusY + 0.2f, cx - spread + 1f, meniscusY + 1.2f, c32);
                    AddQuad(vh, cx + spread - 0.5f, meniscusY + 0.2f, cx + spread + 0.5f, meniscusY + 1.2f, c32);
                }
            }
        }

        private void DrawTeaSteamWisps(VertexHelper vh, float t, bool reduced)
        {
            if (fillLevel <= 0.05f) return;

            var fillFactor = Mathf.Clamp01((fillLevel - 0.05f) / 0.35f);
            var speedScale = Mathf.Lerp(0.62f, 1.32f, tempNorm);
            var opacityScale = Mathf.Lerp(0.55f, 0.96f, tempNorm) * fillFactor;
            if (goldenGlow > 0.1f)
                opacityScale = Mathf.Min(1.05f, opacityScale + goldenGlow * 0.20f);

            var count = reduced ? 4 : SteamPuffs.Length;
            for (var i = 0; i < count; i++)
            {
                var s = SteamPuffs[i];
                var cycle = reduced
                    ? (0.16f + i * 0.21f)
                    : Mathf.Repeat(t * s.speed * speedScale + s.phase, 1f);
                var fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cycle / 0.18f));
                var fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - cycle) / 0.44f));
                var alpha = fadeIn * fadeOut * 0.62f * opacityScale;
                if (alpha <= 0.02f) continue;

                // When lidded, bias steam gently outward around the lid seam edges
                var baseOffset = s.offsetX;
                if (lidded)
                    baseOffset = baseOffset < 0f ? Mathf.Min(baseOffset - 2.0f, -6.5f) : Mathf.Max(baseOffset + 2.0f, 6.5f);

                var sway = reduced
                    ? (i - 1.5f) * 5.0f
                    : baseOffset + Mathf.Sin(t * s.swayFreq + cycle * Mathf.PI * 2.1f + i * 1.37f) * (s.swayAmp * (0.55f + cycle * 0.75f));
                var sx = MouthCenterX + sway;
                var sy = (lidded ? -9.5f : -10.5f) + cycle * s.rise;

                var col = Color.Lerp(SteamIvoryLow, SteamIvoryHigh, cycle * 0.65f);
                if (goldenGlow > 0.1f)
                    col = Color.Lerp(col, SteamGoldenTint, goldenGlow * 0.62f);
                if (overSteeped)
                    col = Color.Lerp(col, SteamOverSteepTint, 0.58f);
                col.a = alpha;

                var pw = (s.wide && cycle > 0.18f && cycle < 0.74f) ? 3f : 2f;
                const float ph = 2f;
                AddQuad(vh, sx - pw * 0.5f, sy - ph * 0.5f, sx + pw * 0.5f, sy + ph * 0.5f, (Color32)col);
            }
        }

        private void DrawThermalBursts(VertexHelper vh, bool reduced)
        {
            if (reduced) return;

            // Heat burst ("炭火+"): 6 warm ember pixel sparks rising along the outer saucer flanks
            // (framing the cup without ever crossing the front porcelain bowl)
            if (heatBurst > 0.02f)
            {
                var burstAge = 1f - heatBurst;
                const int sparkCount = 6;
                for (var i = 0; i < sparkCount; i++)
                {
                    var rawU = (burstAge + 0.08f - i * 0.032f) / 0.88f;
                    if (rawU <= 0.001f || rawU >= 0.999f) continue;

                    var localU = Mathf.Clamp01(rawU);
                    var rise = 1f - (1f - localU) * (1f - localU);
                    var side = (i % 2 == 0) ? -1f : 1f;
                    var tier = i / 2;
                    var sx = MouthCenterX + side * (22.5f + tier * 2.2f + rise * 3.8f) + Mathf.Sin(localU * Mathf.PI * 2f + i) * 0.9f;
                    var sy = -49.5f + tier * 1.4f + rise * 18.0f;
                    var alpha = Mathf.Sin(localU * Mathf.PI) * Mathf.Clamp01(heatBurst * 1.45f);
                    var col = Color.Lerp(HotCoreGoldColor, new Color(0.96f, 0.44f, 0.16f, 1f), localU * 0.78f);
                    col.a = alpha;

                    var sz = localU < 0.55f ? 2f : 1f;
                    AddQuad(vh, sx - sz * 0.5f, sy - sz * 0.5f, sx + sz * 0.5f, sy + sz * 0.5f, (Color32)col);
                }
            }

            // Cool burst ("微晾-"): 5 cool celadon pixel breeze streaks (4x1) drifting gently above the cup rim
            if (coolBurst > 0.02f)
            {
                var burstAge = 1f - coolBurst;
                const int streakCount = 5;
                for (var i = 0; i < streakCount; i++)
                {
                    var rawU = (burstAge + 0.08f - i * 0.036f) / 0.88f;
                    if (rawU <= 0.001f || rawU >= 0.999f) continue;

                    var localU = Mathf.Clamp01(rawU);
                    var ease = Mathf.SmoothStep(0f, 1f, localU);
                    var bx = Mathf.Lerp(17.5f, 54.5f, ease) + ((i % 2 == 0) ? -1.5f : 1.5f);
                    var by = -10.0f + i * 2.1f + Mathf.Sin(localU * Mathf.PI * 1.5f + i) * 0.8f;
                    var alpha = Mathf.Sin(localU * Mathf.PI) * Mathf.Clamp01(coolBurst * 1.45f) * 0.88f;
                    var col = (i % 2 == 0) ? CeladonBreezeA : CeladonBreezeB;
                    col.a = alpha;
                    AddQuad(vh, bx, by, bx + 4f, by + 1f, (Color32)col);

                    var trailCol = col;
                    trailCol.a = alpha * 0.48f;
                    AddQuad(vh, bx - 2.5f, by, bx - 1.5f, by + 1f, (Color32)trailCol);
                }
            }
        }

        private void DrawGoldenAromaSparkles(VertexHelper vh, float t, bool reduced)
        {
            if (goldenGlow <= 0.1f) return;

            var count = reduced ? 3 : 6;
            for (var i = 0; i < count; i++)
            {
                var cycle = reduced
                    ? (0.18f + i * 0.27f)
                    : Mathf.Repeat(t * (0.45f + i * 0.08f) + i * 0.37f, 1f);
                var sway = reduced
                    ? (i - 1) * 5.0f
                    : Mathf.Sin(t * 2.4f + i * 1.9f) * 8.5f + (i - (count - 1) * 0.5f) * 2.2f;
                var sx = MouthCenterX + sway;
                var sy = -10.0f + cycle * 11.5f;
                var fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cycle / 0.15f));
                var fadeOut = 1f - cycle;
                var c = AromaSpark;
                c.a = (byte)Mathf.RoundToInt(fadeIn * fadeOut * 225f * goldenGlow);
                var sz = (i % 2 == 0) ? 2f : 1f;
                AddQuad(vh, sx, sy, sx + sz, sy + sz, c);
            }
        }

        private static Color32 EvaluateEmberColor(float temp01, float pulse01, float alpha)
        {
            var baseCol = temp01 < 0.5f
                ? Color.Lerp(CoolEmberColor, WarmAmberEmberColor, temp01 * 2f)
                : Color.Lerp(WarmAmberEmberColor, HotTangerineGoldColor, (temp01 - 0.5f) * 2f);
            var hotLift = pulse01 * (0.16f + 0.26f * temp01);
            var finalCol = Color.Lerp(baseCol, HotCoreGoldColor, hotLift);
            finalCol.a = Mathf.Clamp01(alpha);
            return (Color32)finalCol;
        }

        private static void AddQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 c)
        {
            if (c.a == 0 || x1 <= x0 || y1 <= y0) return;
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x0, y1, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y1, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y0, 0f), c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddRotatedQuad(VertexHelper vh, Vector2 pivot, float cos, float sin,
            float lx0, float ly0, float lx1, float ly1, Color32 c)
        {
            if (c.a == 0 || lx1 <= lx0 || ly1 <= ly0) return;
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(pivot.x + lx0 * cos - ly0 * sin, pivot.y + lx0 * sin + ly0 * cos, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(pivot.x + lx0 * cos - ly1 * sin, pivot.y + lx0 * sin + ly1 * cos, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(pivot.x + lx1 * cos - ly1 * sin, pivot.y + lx1 * sin + ly1 * cos, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(pivot.x + lx1 * cos - ly0 * sin, pivot.y + lx1 * sin + ly0 * cos, 0f), c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
