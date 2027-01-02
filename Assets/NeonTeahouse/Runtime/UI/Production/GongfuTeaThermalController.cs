using System;
using NeonTeahouse.Tea;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    public enum TeaAromaZone
    {
        Idle = 0,
        Early = 1,
        Golden = 2,
        OverSteeped = 3
    }

    /// <summary>
    /// Layers real-time thermodynamics, fluid shader meniscus visuals, pouring arc, and
    /// 3-zone aroma feedback onto FormalServicePage's tea workspace without breaking the
    /// backward-compatible TeaPreparationSession save/grading contract.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GongfuTeaThermalController : MonoBehaviour
    {
        private FormalServicePage page;
        private GongfuTeaFluidGraphic fluidGraphic;
        private GongfuTeaOverlayGraphic overlayGraphic;
        private Button heatButton, coolButton;
        private Text aromaTag;
        private Action<int> temperatureDeltaCallback;
        private Func<bool> canEditTempProvider;
        private Func<TeaPreparationData> prepProvider;
        private Func<bool> isBrewingProvider;
        private Action<TeaAromaZone, int> microReactionCallback;
        private Func<bool> shouldShowIntroProvider;
        private Action introShownCallback;

        public const float PourTotalDuration = 2.20f;
        public const float PourEnterEnd = 0.30f;
        public const float PourActiveEnd = 1.85f;
        public const float PourStreamTailEnd = 1.97f;
        public const float SolidIngredientDuration = 0.78f;
        public const float HoneyIngredientDuration = 1.25f;
        private const float PourTargetFill = 0.70f;
        private const float ThermalBurstDuration = 0.65f;

        private float phaseTime;
        private float coolingTimer;
        private float visualFill;
        private float pourElapsed;
        private bool pourActive;
        private float introPulseTimer;
        private float introTipTimer;
        private float heatBurstTimer;
        private float coolBurstTimer;
        private float currentTempNorm = 0.5f;
        private bool hasTrackedIngredients;
        private string lastTrackedBaseId;
        private string lastTrackedAddonId;
        private string activeIngredientId;
        private float ingredientElapsed;
        private float ingredientDuration;
        private TeaPreparationStage lastStage = TeaPreparationStage.Preparing;
        private TeaAromaZone lastZone = TeaAromaZone.Idle;
        private int preferredSteepMin = 42;
        private int preferredSteepMax = 68;
        private bool built;
        private bool lastBrewing;

        public GongfuTeaFluidGraphic FluidGraphic => fluidGraphic;
        public GongfuTeaOverlayGraphic OverlayGraphic => overlayGraphic;
        public Button HeatButton => heatButton;
        public Button CoolButton => coolButton;
        public Text AromaTag => aromaTag;
        public TeaAromaZone CurrentAromaZone => lastZone;
        public float VisualFillLevel => visualFill;
        public float TemperatureNormalized => currentTempNorm;
        public float HeatBurstIntensity => Mathf.Clamp01(heatBurstTimer / ThermalBurstDuration);
        public float CoolBurstIntensity => Mathf.Clamp01(coolBurstTimer / ThermalBurstDuration);
        public float PourProgress01 => pourActive
            ? Mathf.Clamp01(pourElapsed / PourTotalDuration)
            : (lastStage >= TeaPreparationStage.WaterAdded ? 1f : 0f);
        public bool IsPouringActive => pourActive;
        public bool IsTeapotVisible => overlayGraphic != null && overlayGraphic.IsTeapotVisible;
        public Vector2 SpoutTipLocal => overlayGraphic != null ? overlayGraphic.SpoutTipLocal : Vector2.zero;
        public float MouthSurfaceYLocal => overlayGraphic != null ? overlayGraphic.MouthSurfaceYLocal : -16.0f;
        public string ActiveIngredientId => activeIngredientId;
        public float IngredientAnimElapsed => !string.IsNullOrEmpty(activeIngredientId) ? ingredientElapsed : 0f;
        public bool IsIngredientAnimating => !string.IsNullOrEmpty(activeIngredientId) && ingredientElapsed < ingredientDuration;

        public void Attach(FormalServicePage servicePage,
            Action<int> onTemperatureDelta,
            Func<bool> canEditTemperature,
            Func<TeaPreparationData> getPreparation,
            Func<bool> isBrewing,
            Action<TeaAromaZone, int> onMicroReaction = null,
            Func<bool> shouldShowIntro = null,
            Action onIntroShown = null)
        {
            page = servicePage;
            temperatureDeltaCallback = onTemperatureDelta;
            canEditTempProvider = canEditTemperature;
            prepProvider = getPreparation;
            isBrewingProvider = isBrewing;
            microReactionCallback = onMicroReaction;
            shouldShowIntroProvider = shouldShowIntro;
            introShownCallback = onIntroShown;
            BuildWidgets();
        }

        public void ConfigureTargetWindow(int steepMinSeconds, int steepMaxSeconds)
        {
            preferredSteepMin = Mathf.Clamp(steepMinSeconds, 30, 85);
            preferredSteepMax = Mathf.Clamp(steepMaxSeconds, preferredSteepMin + 4, 90);
        }

        public void TriggerPourVisual()
        {
            ClearIngredientVisual();
            if (GuiMotionPreferences.ReducedMotion)
            {
                pourActive = false;
                pourElapsed = PourTotalDuration;
                visualFill = PourTargetFill;
                return;
            }
            pourActive = true;
            pourElapsed = 0f;
            visualFill = 0f;
        }

        public void TriggerIngredientVisual(string ingredientId)
        {
            if (string.IsNullOrEmpty(ingredientId) || GuiMotionPreferences.ReducedMotion || pourActive)
            {
                ClearIngredientVisual();
                return;
            }
            activeIngredientId = ingredientId;
            ingredientElapsed = 0f;
            ingredientDuration = string.Equals(ingredientId, "honey", StringComparison.Ordinal)
                ? HoneyIngredientDuration
                : SolidIngredientDuration;
        }

        public void StepPourForTest(float dt)
        {
            if (!built || page == null || page.teaPanel == null) return;
            var remaining = Mathf.Max(0f, dt);
            while (remaining > 0.0001f)
            {
                var step = Mathf.Min(0.05f, remaining);
                remaining -= step;
                AdvanceSimulation(step);
            }
            if (dt <= 0.0001f)
                AdvanceSimulation(0f);
        }

        public void StepIngredientForTest(float dt)
        {
            StepPourForTest(dt);
        }

        private void ClearIngredientVisual()
        {
            activeIngredientId = null;
            ingredientElapsed = 0f;
            ingredientDuration = 0f;
        }

        private void BuildWidgets()
        {
            if (built || page == null || page.teaPanel == null || page.cup == null) return;
            built = true;
            var theme = page.theme;
            var font = theme != null && theme.font != null
                ? theme.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Fluid shader layer clipped strictly over the opaque teacup's elliptical top mouth opening
            // (TeaCup local x=22..54, y=-11..-21; zero bleed onto porcelain front wall y=-21..-47)
            var fluidNode = new GameObject("TeaCupFluidLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(GongfuTeaFluidGraphic));
            fluidNode.transform.SetParent(page.cup, false);
            var fRect = (RectTransform)fluidNode.transform;
            fRect.anchorMin = new Vector2(0f, 1f);
            fRect.anchorMax = new Vector2(0f, 1f);
            fRect.pivot = new Vector2(0f, 1f);
            fRect.anchoredPosition = new Vector2(22f, -11f);
            fRect.sizeDelta = new Vector2(32f, 10f);
            fluidGraphic = fluidNode.GetComponent<GongfuTeaFluidGraphic>();
            if (page.lid != null) fluidNode.transform.SetSiblingIndex(page.lid.transform.GetSiblingIndex());
            else fluidNode.transform.SetAsLastSibling();

            // Unlit pixel overlay aligned 1:1 with TeaCup (76x60) for pixel teapot, spout-connected pour
            // stream, impact splashes, rising steam above rim, embers below saucer & thermal bursts
            var overlayNode = new GameObject("TeaCupOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(GongfuTeaOverlayGraphic));
            overlayNode.transform.SetParent(page.cup, false);
            var oRect = (RectTransform)overlayNode.transform;
            oRect.anchorMin = new Vector2(0f, 1f);
            oRect.anchorMax = new Vector2(0f, 1f);
            oRect.pivot = new Vector2(0f, 1f);
            oRect.anchoredPosition = Vector2.zero;
            oRect.sizeDelta = new Vector2(76f, 60f);
            overlayGraphic = overlayNode.GetComponent<GongfuTeaOverlayGraphic>();
            overlayNode.transform.SetAsLastSibling();

            // Compact tactile thermal buttons ("炭火+" / "微晾-") beside temperature readout
            heatButton = CreateMiniChip("ThermalHeatUp", page.teaPanel.transform, font, theme, "炭火+", 106f, 54f, 40f, 17f);
            coolButton = CreateMiniChip("ThermalCoolDown", page.teaPanel.transform, font, theme, "微晾-", 148f, 54f, 40f, 17f);
            heatButton.onClick.AddListener(() => AdjustTemp(+2));
            coolButton.onClick.AddListener(() => AdjustTemp(-2));

            // Compact 3-zone aroma badge above infusion bar
            var aromaGo = new GameObject("AromaWaveTag", typeof(RectTransform), typeof(Text));
            aromaGo.transform.SetParent(page.teaPanel.transform, false);
            var aRect = (RectTransform)aromaGo.transform;
            aRect.anchorMin = new Vector2(0f, 1f);
            aRect.anchorMax = new Vector2(0f, 1f);
            aRect.pivot = new Vector2(0f, 1f);
            aRect.anchoredPosition = new Vector2(8f, -239f);
            aRect.sizeDelta = new Vector2(180f, 15f);
            aromaTag = aromaGo.GetComponent<Text>();
            aromaTag.font = font;
            aromaTag.fontSize = 12;
            aromaTag.alignment = TextAnchor.MiddleLeft;
            aromaTag.supportRichText = false;
            aromaTag.raycastTarget = false;
            aromaTag.text = "";
        }

        private void AdjustTemp(int delta)
        {
            if (canEditTempProvider == null || !canEditTempProvider()) return;
            coolingTimer = 0f;
            introTipTimer = 0f;
            if (!GuiMotionPreferences.ReducedMotion)
            {
                if (delta > 0)
                {
                    heatBurstTimer = ThermalBurstDuration;
                    coolBurstTimer = 0f;
                }
                else if (delta < 0)
                {
                    coolBurstTimer = ThermalBurstDuration;
                    heatBurstTimer = 0f;
                }
            }
            temperatureDeltaCallback?.Invoke(delta);
        }

        private void Update()
        {
            if (!built || page == null || page.teaPanel == null || !page.teaPanel.activeInHierarchy) return;
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            AdvanceSimulation(dt);
        }

        private void AdvanceSimulation(float dt)
        {
            phaseTime += dt;
            if (introPulseTimer > 0f) introPulseTimer = Mathf.Max(0f, introPulseTimer - dt);
            if (introTipTimer > 0f) introTipTimer = Mathf.Max(0f, introTipTimer - dt);
            if (heatBurstTimer > 0f) heatBurstTimer = Mathf.Max(0f, heatBurstTimer - dt);
            if (coolBurstTimer > 0f) coolBurstTimer = Mathf.Max(0f, coolBurstTimer - dt);

            var reduced = GuiMotionPreferences.ReducedMotion;
            var brewing = isBrewingProvider != null && isBrewingProvider();
            var prep = prepProvider != null ? prepProvider() : null;
            var stage = prep != null ? prep.stage : TeaPreparationStage.Preparing;
            if (brewing && !lastBrewing && stage == TeaPreparationStage.Preparing &&
                shouldShowIntroProvider != null && shouldShowIntroProvider())
            {
                introShownCallback?.Invoke();
                introPulseTimer = reduced ? 0f : 1.0f;
                introTipTimer = 4.8f;
            }
            lastBrewing = brewing;
            if (stage != TeaPreparationStage.Preparing) introTipTimer = 0f;
            var editable = brewing && stage == TeaPreparationStage.Preparing && (canEditTempProvider != null && canEditTempProvider());

            if (heatButton != null) heatButton.interactable = editable;
            if (coolButton != null) coolButton.interactable = editable;

            // Gentle ambient cooling drift toward 72C during preparation (never runs under ReducedMotion)
            if (editable && !reduced && prep != null && prep.temperature > 72)
            {
                coolingTimer += dt;
                if (coolingTimer >= 5.5f)
                {
                    coolingTimer = 0f;
                    temperatureDeltaCallback?.Invoke(-1);
                }
            }
            else
            {
                coolingTimer = 0f;
            }

            // Detect pour transition to launch 4-phase teapot pouring choreography
            if (lastStage == TeaPreparationStage.Preparing && stage >= TeaPreparationStage.WaterAdded)
            {
                TriggerPourVisual();
            }
            lastStage = stage;

            // Advance 4-phase pour choreography timer
            if (!brewing || stage == TeaPreparationStage.Preparing)
            {
                pourActive = false;
                pourElapsed = 0f;
            }
            else if (reduced)
            {
                pourActive = false;
                pourElapsed = PourTotalDuration;
            }
            else if (pourActive)
            {
                if (stage >= TeaPreparationStage.Lidded && pourElapsed < PourActiveEnd)
                    pourElapsed = PourActiveEnd;
                pourElapsed += dt;
                if (pourElapsed >= PourTotalDuration)
                {
                    pourElapsed = PourTotalDuration;
                    pourActive = false;
                }
            }

            // Track ingredient selection changes during Preparing (honey drizzle vs 7 solid drops)
            var baseId = prep != null ? prep.baseId : null;
            var addonId = prep != null ? prep.addonId : null;
            if (!brewing)
            {
                hasTrackedIngredients = false;
                lastTrackedBaseId = null;
                lastTrackedAddonId = null;
                ClearIngredientVisual();
            }
            else if (stage != TeaPreparationStage.Preparing || pourActive)
            {
                hasTrackedIngredients = false;
                ClearIngredientVisual();
            }
            else if (reduced)
            {
                hasTrackedIngredients = true;
                lastTrackedBaseId = baseId;
                lastTrackedAddonId = addonId;
                ClearIngredientVisual();
            }
            else if (!hasTrackedIngredients)
            {
                hasTrackedIngredients = true;
                lastTrackedBaseId = baseId;
                lastTrackedAddonId = addonId;
            }
            else
            {
                var baseChanged = !string.Equals(baseId, lastTrackedBaseId, StringComparison.Ordinal);
                var addonChanged = !string.Equals(addonId, lastTrackedAddonId, StringComparison.Ordinal);
                lastTrackedBaseId = baseId;
                lastTrackedAddonId = addonId;
                if (baseChanged && string.IsNullOrEmpty(baseId))
                    ClearIngredientVisual();
                else if (addonChanged && !string.IsNullOrEmpty(addonId))
                    TriggerIngredientVisual(addonId);
                else if (baseChanged && !string.IsNullOrEmpty(baseId))
                    TriggerIngredientVisual(baseId);
            }

            if (!string.IsNullOrEmpty(activeIngredientId))
            {
                if (reduced || pourActive || !brewing || stage != TeaPreparationStage.Preparing)
                {
                    ClearIngredientVisual();
                }
                else
                {
                    ingredientElapsed += dt;
                    if (ingredientElapsed >= ingredientDuration)
                        ClearIngredientVisual();
                }
            }

            var targetFill = !brewing ? 0f
                : stage == TeaPreparationStage.Preparing ? 0f
                : stage == TeaPreparationStage.Served ? 0.65f
                : PourTargetFill;

            if (!brewing || stage == TeaPreparationStage.Preparing)
            {
                visualFill = reduced ? 0f : Mathf.MoveTowards(visualFill, 0f, dt * 2.5f);
            }
            else if (pourActive)
            {
                if (pourElapsed <= PourEnterEnd)
                {
                    visualFill = 0f;
                }
                else if (pourElapsed < PourActiveEnd)
                {
                    var fillU = Mathf.Clamp01((pourElapsed - PourEnterEnd) / (PourActiveEnd - PourEnterEnd));
                    var smoothFillU = Mathf.Lerp(fillU, Mathf.Sqrt(fillU), 0.15f);
                    visualFill = smoothFillU * PourTargetFill;
                }
                else
                {
                    visualFill = PourTargetFill;
                }
            }
            else
            {
                visualFill = reduced ? targetFill : Mathf.MoveTowards(visualFill, targetFill, dt * 1.8f);
            }

            var progress = 0f;
            var aromaZone = TeaAromaZone.Idle;
            var goldenGlow = 0f;
            if (brewing && (stage == TeaPreparationStage.Steeping || stage == TeaPreparationStage.Ready) && prep != null && prep.animationSeconds > 0f)
            {
                progress = Mathf.Clamp01(prep.elapsedSeconds / prep.animationSeconds);
                var steepSec = 30f + progress * 60f;
                if (steepSec < preferredSteepMin)
                {
                    aromaZone = TeaAromaZone.Early;
                    goldenGlow = 0.15f;
                }
                else if (steepSec <= preferredSteepMax)
                {
                    aromaZone = TeaAromaZone.Golden;
                    goldenGlow = 0.92f;
                }
                else
                {
                    aromaZone = TeaAromaZone.OverSteeped;
                    goldenGlow = 0.05f;
                }
            }
            else if (brewing && stage == TeaPreparationStage.WaterAdded)
            {
                progress = 0.08f;
            }
            else if (brewing && stage == TeaPreparationStage.Lidded)
            {
                progress = 0.14f;
            }

            if (aromaTag != null)
            {
                switch (aromaZone)
                {
                    case TeaAromaZone.Early:
                        aromaTag.text = "茶香初展…";
                        aromaTag.color = new Color32(99, 199, 193, 255);
                        break;
                    case TeaAromaZone.Golden:
                        aromaTag.text = "黄金香韵 ★";
                        aromaTag.color = new Color32(255, 214, 102, 255);
                        break;
                    case TeaAromaZone.OverSteeped:
                        aromaTag.text = "略微过萃";
                        aromaTag.color = new Color32(236, 122, 82, 255);
                        break;
                    default:
                        if (brewing && stage == TeaPreparationStage.Preparing && introTipTimer > 0f)
                        {
                            aromaTag.text = "选茶注水七分，炭火+/微晾-控温";
                            aromaTag.color = new Color32(158, 224, 216, 255);
                        }
                        else
                        {
                            aromaTag.text = brewing && stage == TeaPreparationStage.Preparing ? "七分满蓄势" : "";
                            aromaTag.color = new Color32(176, 166, 155, 255);
                        }
                        break;
                }
            }

            if (aromaZone != lastZone)
            {
                lastZone = aromaZone;
                microReactionCallback?.Invoke(aromaZone, prep != null ? prep.temperature : 80);
            }

            var temp = prep != null && prep.temperature > 0 ? prep.temperature : 80;
            currentTempNorm = Mathf.InverseLerp(70f, 90f, temp);
            var heatBurst01 = Mathf.Clamp01(heatBurstTimer / ThermalBurstDuration);
            var coolBurst01 = Mathf.Clamp01(coolBurstTimer / ThermalBurstDuration);
            var isSteeping = brewing && stage == TeaPreparationStage.Steeping;
            var isOverSteeped = brewing && aromaZone == TeaAromaZone.OverSteeped;
            var isLidded = brewing && (stage == TeaPreparationStage.Lidded || stage == TeaPreparationStage.Steeping);
            var isStreamFlowing = pourActive && pourElapsed >= PourEnterEnd && pourElapsed < PourStreamTailEnd;

            var hasDarkPigment = baseId == "black" || baseId == "oolong" || addonId == "honey" || addonId == "aged_peel";
            var visualBrewProgress = 0f;
            if (brewing)
            {
                switch (stage)
                {
                    case TeaPreparationStage.WaterAdded:
                        var fillU = Mathf.Clamp01(visualFill / PourTargetFill);
                        visualBrewProgress = Mathf.Lerp(0.48f, 0.82f, fillU);
                        if (hasDarkPigment)
                            visualBrewProgress = Mathf.Min(0.94f, visualBrewProgress + 0.16f);
                        break;
                    case TeaPreparationStage.Lidded:
                        visualBrewProgress = hasDarkPigment ? 0.92f : 0.86f;
                        break;
                    case TeaPreparationStage.Steeping:
                        visualBrewProgress = Mathf.Lerp(hasDarkPigment ? 0.92f : 0.86f, 1.00f, progress);
                        break;
                    case TeaPreparationStage.Ready:
                        visualBrewProgress = 0.98f;
                        break;
                    case TeaPreparationStage.Served:
                        visualBrewProgress = 0.96f;
                        break;
                }
            }

            var liquor = ResolveLiquorColor(baseId, addonId);
            var wave = isStreamFlowing ? 0.068f : (stage == TeaPreparationStage.Steeping ? 0.022f : 0.010f);
            if (fluidGraphic != null)
            {
                fluidGraphic.SetFluidState(visualFill, visualBrewProgress, wave, phaseTime, liquor, goldenGlow, isStreamFlowing, phaseTime);
            }
            if (overlayGraphic != null)
            {
                var introGlow = introPulseTimer > 0f ? Mathf.Sin(introPulseTimer * Mathf.PI) * 0.65f : 0f;
                overlayGraphic.SetOverlayState(
                    brewing && stage != TeaPreparationStage.Served,
                    pourActive,
                    visualFill,
                    Mathf.Max(goldenGlow, introGlow),
                    phaseTime,
                    currentTempNorm,
                    heatBurst01,
                    coolBurst01,
                    isSteeping,
                    isOverSteeped,
                    pourActive ? pourElapsed : -1f,
                    isLidded,
                    liquor,
                    activeIngredientId,
                    !string.IsNullOrEmpty(activeIngredientId) ? ingredientElapsed : -1f);
            }
        }

        public static Color ResolveLiquorColor(string baseId, string addonId)
        {
            Color c;
            switch (baseId)
            {
                case "white":    c = new Color(0.84f, 0.78f, 0.48f, 0.92f); break;
                case "longjing": c = new Color(0.38f, 0.66f, 0.24f, 0.94f); break;
                case "oolong":   c = new Color(0.64f, 0.31f, 0.10f, 0.96f); break;
                case "black":    c = new Color(0.34f, 0.09f, 0.05f, 0.98f); break;
                default:         c = new Color(0.76f, 0.82f, 0.80f, 0.72f); break;
            }
            if (addonId == "osmanthus")
            {
                c = Color.Lerp(c, new Color(0.84f, 0.62f, 0.14f, 0.96f), 0.34f);
            }
            else if (addonId == "honey")
            {
                c = Color.Lerp(c, new Color(0.36f, 0.14f, 0.03f, 0.98f), 0.42f);
                c = new Color(c.r * 0.78f, c.g * 0.78f, c.b * 0.78f, c.a);
            }
            else if (addonId == "mint")
            {
                c = Color.Lerp(c, new Color(0.20f, 0.62f, 0.42f, 0.95f), 0.36f);
            }
            else if (addonId == "aged_peel")
            {
                c = Color.Lerp(c, new Color(0.30f, 0.11f, 0.03f, 0.98f), 0.44f);
                c = new Color(c.r * 0.76f, c.g * 0.76f, c.b * 0.76f, c.a);
            }
            return c;
        }

        private static Button CreateMiniChip(string name, Transform parent, Font font, GameUITheme theme,
            string caption, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.color = Color.white;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = theme != null ? theme.UtilityIdleColor : new Color32(24, 22, 28, 224);
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme != null ? theme.button : new Color32(47, 39, 44, 250);
            colors.disabledColor = new Color(0.12f, 0.10f, 0.14f, 0.50f);
            btn.colors = colors;

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(FormalPixelBorder));
            borderGo.transform.SetParent(go.transform, false);
            var br = (RectTransform)borderGo.transform;
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            var border = borderGo.GetComponent<FormalPixelBorder>();
            border.theme = theme; border.tier = FormalButtonTier.UtilityChip; border.raycastTarget = false;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(go.transform, false);
            var lr = (RectTransform)lblGo.transform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
            var label = lblGo.GetComponent<Text>();
            label.font = font; label.fontSize = 12; label.text = caption;
            label.color = theme != null ? (Color)theme.body : new Color32(242, 234, 224, 255);
            label.alignment = TextAnchor.MiddleCenter; label.supportRichText = false; label.raycastTarget = false;
            return btn;
        }
    }
}
