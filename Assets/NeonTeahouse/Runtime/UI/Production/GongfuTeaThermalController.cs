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

        private float phaseTime;
        private float coolingTimer;
        private float visualFill;
        private float pourAnimTimer;
        private float introPulseTimer;
        private float introTipTimer;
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
            pourAnimTimer = GuiMotionPreferences.ReducedMotion ? 0.1f : 0.95f;
        }

        private void BuildWidgets()
        {
            if (built || page == null || page.teaPanel == null || page.cup == null) return;
            built = true;
            var theme = page.theme;
            var font = theme != null && theme.font != null
                ? theme.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Fluid shader layer inside teacup bowl behind lid
            var fluidNode = new GameObject("TeaCupFluidLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(GongfuTeaFluidGraphic));
            fluidNode.transform.SetParent(page.cup, false);
            var fRect = (RectTransform)fluidNode.transform;
            fRect.anchorMin = new Vector2(0f, 1f);
            fRect.anchorMax = new Vector2(0f, 1f);
            fRect.pivot = new Vector2(0f, 1f);
            fRect.anchoredPosition = new Vector2(18f, -15f);
            fRect.sizeDelta = new Vector2(40f, 24f);
            fluidGraphic = fluidNode.GetComponent<GongfuTeaFluidGraphic>();
            if (page.lid != null) fluidNode.transform.SetSiblingIndex(page.lid.transform.GetSiblingIndex());
            else fluidNode.transform.SetAsLastSibling();

            // Unlit pixel overlay for 70% golden target line, parabolic pouring stream & golden sparkles
            var overlayNode = new GameObject("TeaCupOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(GongfuTeaOverlayGraphic));
            overlayNode.transform.SetParent(page.cup, false);
            var oRect = (RectTransform)overlayNode.transform;
            oRect.anchorMin = new Vector2(0f, 1f);
            oRect.anchorMax = new Vector2(0f, 1f);
            oRect.pivot = new Vector2(0f, 1f);
            oRect.anchoredPosition = new Vector2(18f, -15f);
            oRect.sizeDelta = new Vector2(40f, 24f);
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
            temperatureDeltaCallback?.Invoke(delta);
        }

        private void Update()
        {
            if (!built || page == null || !page.teaPanel.activeInHierarchy) return;
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            phaseTime += dt;
            if (pourAnimTimer > 0f) pourAnimTimer = Mathf.Max(0f, pourAnimTimer - dt);
            if (introPulseTimer > 0f) introPulseTimer = Mathf.Max(0f, introPulseTimer - dt);
            if (introTipTimer > 0f) introTipTimer = Mathf.Max(0f, introTipTimer - dt);

            var brewing = isBrewingProvider != null && isBrewingProvider();
            var prep = prepProvider != null ? prepProvider() : null;
            var stage = prep != null ? prep.stage : TeaPreparationStage.Preparing;
            if (brewing && !lastBrewing && stage == TeaPreparationStage.Preparing &&
                shouldShowIntroProvider != null && shouldShowIntroProvider())
            {
                introShownCallback?.Invoke();
                introPulseTimer = GuiMotionPreferences.ReducedMotion ? 0f : 1.0f;
                introTipTimer = 4.8f;
            }
            lastBrewing = brewing;
            if (stage != TeaPreparationStage.Preparing) introTipTimer = 0f;
            var editable = brewing && stage == TeaPreparationStage.Preparing && (canEditTempProvider != null && canEditTempProvider());

            if (heatButton != null) heatButton.interactable = editable;
            if (coolButton != null) coolButton.interactable = editable;

            // Gentle ambient cooling drift toward 72C during preparation (never runs under ReducedMotion)
            if (editable && !GuiMotionPreferences.ReducedMotion && prep != null && prep.temperature > 72)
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

            // Detect pour transition to launch pouring arc animation
            if (lastStage == TeaPreparationStage.Preparing && stage >= TeaPreparationStage.WaterAdded)
            {
                TriggerPourVisual();
            }
            lastStage = stage;

            var targetFill = !brewing ? 0f
                : stage == TeaPreparationStage.Preparing ? 0f
                : stage == TeaPreparationStage.Served ? 0.65f
                : 0.70f;
            visualFill = Mathf.MoveTowards(visualFill, targetFill, dt * (pourAnimTimer > 0f ? 0.85f : 2.2f));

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

            var isPouring = pourAnimTimer > 0.01f;
            var liquor = ResolveLiquorColor(prep != null ? prep.baseId : null, prep != null ? prep.addonId : null);
            var wave = isPouring ? 0.065f : (stage == TeaPreparationStage.Steeping ? 0.025f : 0.012f);
            if (fluidGraphic != null)
            {
                fluidGraphic.SetFluidState(visualFill, progress, wave, phaseTime, liquor, goldenGlow, isPouring, phaseTime);
            }
            if (overlayGraphic != null)
            {
                var introGlow = introPulseTimer > 0f ? Mathf.Sin(introPulseTimer * Mathf.PI) * 0.65f : 0f;
                overlayGraphic.SetOverlayState(brewing && stage != TeaPreparationStage.Served, isPouring, visualFill, Mathf.Max(goldenGlow, introGlow), phaseTime);
            }
        }

        private static Color ResolveLiquorColor(string baseId, string addonId)
        {
            Color c;
            switch (baseId)
            {
                case "white": c = new Color(0.90f, 0.86f, 0.56f, 0.88f); break;
                case "longjing": c = new Color(0.56f, 0.78f, 0.34f, 0.90f); break;
                case "oolong": c = new Color(0.88f, 0.58f, 0.20f, 0.94f); break;
                case "black": c = new Color(0.68f, 0.22f, 0.14f, 0.96f); break;
                default: c = new Color(0.76f, 0.90f, 0.94f, 0.68f); break;
            }
            if (addonId == "osmanthus") c = Color.Lerp(c, new Color(0.96f, 0.82f, 0.30f, 0.95f), 0.22f);
            else if (addonId == "honey") c = Color.Lerp(c, new Color(0.94f, 0.66f, 0.18f, 0.95f), 0.25f);
            else if (addonId == "mint") c = Color.Lerp(c, new Color(0.42f, 0.88f, 0.72f, 0.92f), 0.22f);
            else if (addonId == "aged_peel") c = Color.Lerp(c, new Color(0.76f, 0.36f, 0.14f, 0.95f), 0.28f);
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
