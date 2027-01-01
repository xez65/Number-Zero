using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Opening 30s interactive ritual: "雨夜启灯 · 生炭启炉".
    /// Step 1: Click lantern to ignite the custom 2D radial warm-light Shader across the rainy teahouse.
    /// Step 2: Tap/press bellows to fan the charcoal hearth from 45C to 82C with rising pixel sparks.
    /// Includes a lightweight top-right Skip button. Strictly self-contained on a 640x360 logical layer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OpeningTeahouseRitualOverlay : MonoBehaviour
    {
        public const float MinHearthTemp = 45f;
        public const float TargetHearthTemp = 82f;
        public const float TempGainPerFan = 9.5f;

        private const string BackgroundResource = "NarrativeBackgrounds/bg-teahouse-current";
        private const string ShaderResource = "UI/OpeningLanternLight";
        private const string ThemeResource = "UI/Production/GameUITheme";

        private GameObject root;
        private RawImage litBackground;
        private Material lightMaterial;
        private OpeningRitualSparksGraphic sparks;
        private Button lanternButton, lanternHitbox, bellowsButton, skipButton;
        private Text stepTitle, stepHint, tempLabel;
        private Image tempBarFill;
        private CanvasGroup rootGroup;
        private GameUITheme theme;

        private bool active;
        private bool lanternLit;
        private bool finishing;
        private float finishTimer;
        private float currentRadius = 0.14f;
        private float currentWarmth = 0.12f;
        private float introAlpha;
        private float hearthTemp = MinHearthTemp;
        private float windPulse;
        private float elapsed;

        private Action<bool> completedCallback;

        public bool IsActive => active;
        public bool LanternLit => lanternLit;
        public float HearthTemperature => hearthTemp;
        public float LightRadius => currentRadius;
        public bool ShaderBound => lightMaterial != null;
        public Vector2 LanternUv => new Vector2(0.0625f, 0.8667f);
        public Vector2 HearthUv => new Vector2(0.0938f, 0.2139f);
        public OpeningRitualSparksGraphic SparksGraphic => sparks;
        public Button LanternButton => lanternButton;
        public Button BellowsButton => bellowsButton;
        public Button SkipButton => skipButton;

        public void Show(Action<bool> onCompleted)
        {
            completedCallback = onCompleted;
            BuildIfNeeded();
            active = true;
            lanternLit = false;
            finishing = false;
            finishTimer = 0f;
            currentRadius = 0.14f;
            currentWarmth = 0.04f;
            introAlpha = GuiMotionPreferences.ReducedMotion ? 1f : 0f;
            hearthTemp = MinHearthTemp;
            windPulse = 0f;
            elapsed = 0f;
            if (rootGroup != null) rootGroup.alpha = 1f;
            if (root != null)
            {
                root.SetActive(true);
                root.transform.SetAsLastSibling();
            }
            SyncStepUi();
            PushShaderAndSparks();
        }

        public void LightLantern()
        {
            if (!active || lanternLit || finishing) return;
            lanternLit = true;
            SyncStepUi();
            PushShaderAndSparks();
        }

        public void FanHearth()
        {
            if (!active || finishing) return;
            if (!lanternLit)
            {
                LightLantern();
                return;
            }
            hearthTemp = Mathf.Min(TargetHearthTemp, hearthTemp + TempGainPerFan);
            windPulse = 1f;
            SyncStepUi();
            PushShaderAndSparks();
            if (hearthTemp >= TargetHearthTemp)
            {
                finishing = true;
                finishTimer = GuiMotionPreferences.ReducedMotion ? 0.12f : 0.65f;
                if (stepTitle != null) stepTitle.text = "灯明炉暖 · 茶馆开张";
                if (stepHint != null) stepHint.text = "雨声落在檐外，第一夜将要开始了。";
            }
        }

        public void Skip()
        {
            if (!active) return;
            CompleteInternal(skipped: true);
        }

        public void BringToFront()
        {
            if (active && root != null)
                root.transform.SetAsLastSibling();
        }

        private void CompleteInternal(bool skipped)
        {
            active = false;
            finishing = false;
            if (root != null) root.SetActive(false);
            var cb = completedCallback;
            completedCallback = null;
            cb?.Invoke(skipped);
        }

        private void Update()
        {
            if (!active) return;
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            elapsed += dt;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Skip();
                return;
            }
            if (lanternLit && !finishing && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                FanHearth();
            }

            var targetRad = lanternLit ? 0.46f : 0.16f;
            var targetWarmth = lanternLit ? 0.88f : 0.04f;
            var speed = GuiMotionPreferences.ReducedMotion ? 12f : 2.8f;
            introAlpha = Mathf.MoveTowards(introAlpha, 1f, dt * (GuiMotionPreferences.ReducedMotion ? 12f : 1.0f));
            currentRadius = Mathf.MoveTowards(currentRadius, targetRad, dt * speed);
            currentWarmth = Mathf.MoveTowards(currentWarmth, targetWarmth, dt * speed);
            windPulse = Mathf.MoveTowards(windPulse, 0f, dt * 3.0f);

            PushShaderAndSparks();

            if (finishing)
            {
                finishTimer -= dt;
                if (rootGroup != null)
                {
                    var fadeWindow = GuiMotionPreferences.ReducedMotion ? 0.12f : 0.40f;
                    rootGroup.alpha = Mathf.Clamp01(finishTimer / fadeWindow);
                }
                if (finishTimer <= 0f)
                {
                    CompleteInternal(skipped: false);
                }
            }
        }

        private void SyncStepUi()
        {
            var glow01 = Mathf.Clamp01((hearthTemp - MinHearthTemp) / (TargetHearthTemp - MinHearthTemp));
            var fireStage = hearthTemp >= 76f ? "炭红沸汽" : (hearthTemp >= 60f ? "橘焰渐旺" : "余烬微火");
            if (lanternButton != null) lanternButton.gameObject.SetActive(!lanternLit && !finishing);
            if (lanternHitbox != null) lanternHitbox.gameObject.SetActive(!lanternLit && !finishing);
            if (bellowsButton != null) bellowsButton.gameObject.SetActive(lanternLit && !finishing);
            if (stepTitle != null)
                stepTitle.text = lanternLit ? ("第二步 · 生炭启炉 · " + fireStage) : "第一步 · 雨夜启灯";
            if (stepHint != null)
                stepHint.text = lanternLit
                    ? "连点「鼓风生炭」或按空格，将铜壶煮沸至 82°C。"
                    : "雨夜茶馆还没点灯，轻点左上悬灯照亮前堂。";
            if (tempLabel != null)
                tempLabel.text = string.Format("炭炉 {0}°C / {1}°C", Mathf.RoundToInt(hearthTemp), Mathf.RoundToInt(TargetHearthTemp));
            if (tempBarFill != null)
                tempBarFill.rectTransform.anchorMax = new Vector2(glow01, 1f);
        }

        private void PushShaderAndSparks()
        {
            var glow01 = Mathf.Clamp01((hearthTemp - MinHearthTemp) / (TargetHearthTemp - MinHearthTemp));
            if (lightMaterial != null)
            {
                lightMaterial.SetVector("_LightPos", new Vector4(0.0625f, 0.8667f, 0f, 0f));
                lightMaterial.SetFloat("_LightRadius", currentRadius);
                lightMaterial.SetFloat("_LightWarmth", currentWarmth);
                lightMaterial.SetVector("_HearthPos", new Vector4(0.0938f, 0.2139f, 0f, 0f));
                lightMaterial.SetFloat("_HearthGlow", 0.14f + glow01 * 0.86f);
                lightMaterial.SetFloat("_TimeSec", GuiMotionPreferences.ReducedMotion ? 1.2f : elapsed);
                lightMaterial.SetFloat("_IntroAlpha", introAlpha);
            }
            if (sparks != null)
            {
                // Exact pixel prop anchors inside top-left 640x360 bg-teahouse-current.png
                sparks.SetState(elapsed, lanternLit ? currentWarmth : 0f, 0.14f + glow01 * 0.86f,
                    windPulse,
                    new Vector2(40f, -48f),
                    new Vector2(60f, -283f),
                    new Vector2(59f, -236f),
                    new Vector2(85f, -244f));
            }
        }

        private void BuildIfNeeded()
        {
            if (root != null) return;
            theme = Resources.Load<GameUITheme>(ThemeResource);
            var font = theme != null && theme.font != null
                ? theme.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            root = new GameObject("OpeningTeahouseRitual", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = new Vector2(0f, 1f);
            rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.sizeDelta = new Vector2(640f, 360f);
            rootRect.localScale = Vector3.one * 3f;
            rootGroup = root.GetComponent<CanvasGroup>();

            // Lit teahouse background driven by custom URP shader
            var bgGo = new GameObject("LitBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            bgGo.transform.SetParent(root.transform, false);
            Stretch((RectTransform)bgGo.transform);
            litBackground = bgGo.GetComponent<RawImage>();
            var bgSprite = Resources.Load<Sprite>(BackgroundResource);
            if (bgSprite != null) litBackground.texture = bgSprite.texture;
            litBackground.color = Color.white;
            litBackground.raycastTarget = true;

            var shader = Resources.Load<Shader>(ShaderResource);
            if (shader != null)
            {
                lightMaterial = new Material(shader);
                litBackground.material = lightMaterial;
            }

            // Procedural embers & lantern flame
            var sparkGo = new GameObject("RitualSparks", typeof(RectTransform), typeof(CanvasRenderer), typeof(OpeningRitualSparksGraphic));
            sparkGo.transform.SetParent(root.transform, false);
            var sRect = (RectTransform)sparkGo.transform;
            sRect.anchorMin = new Vector2(0f, 1f);
            sRect.anchorMax = new Vector2(0f, 1f);
            sRect.pivot = new Vector2(0f, 1f);
            sRect.anchoredPosition = Vector2.zero;
            sRect.sizeDelta = new Vector2(640f, 360f);
            sparks = sparkGo.GetComponent<OpeningRitualSparksGraphic>();
            sparks.raycastTarget = false;

            // Step 1 transparent hitbox directly over painted lantern + adjacent button
            var hitGo = new GameObject("LanternDirectHitbox", typeof(RectTransform), typeof(Image), typeof(Button));
            hitGo.transform.SetParent(root.transform, false);
            TopLeft((RectTransform)hitGo.transform, 16f, 18f, 52f, 68f);
            var hitImg = hitGo.GetComponent<Image>();
            hitImg.color = new Color(0f, 0f, 0f, 0.002f);
            lanternHitbox = hitGo.GetComponent<Button>();
            lanternHitbox.transition = Selectable.Transition.None;
            lanternHitbox.targetGraphic = hitImg;
            lanternHitbox.onClick.AddListener(LightLantern);

            lanternButton = CreateStyledButton("LightLanternButton", root.transform, font, "点亮悬灯", 72f, 40f, 104f, 26f, true);
            lanternButton.onClick.AddListener(LightLantern);

            // Step 2 bellows button beside the stove/kettle (keeps flames & steam unobstructed)
            bellowsButton = CreateStyledButton("FanHearthButton", root.transform, font, "鼓风生炭", 112f, 214f, 108f, 26f, true);
            bellowsButton.onClick.AddListener(FanHearth);
            bellowsButton.gameObject.SetActive(false);

            // Top-right Skip chip
            skipButton = CreateStyledButton("SkipOpeningRitual", root.transform, font, "跳过序幕", 548f, 16f, 76f, 24f, false);
            skipButton.onClick.AddListener(Skip);

            // Bottom instruction plate
            var card = new GameObject("RitualCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(root.transform, false);
            TopLeft((RectTransform)card.transform, 172f, 264f, 312f, 78f);
            card.GetComponent<Image>().color = new Color32(20, 18, 24, 246);
            AddBorder(card.transform, FormalButtonTier.Secondary);

            stepTitle = CreateLabel("StepTitle", card.transform, font, "", 13, 12f, 8f, 288f, 18f,
                theme != null ? (Color)theme.gold : new Color32(230, 168, 86, 255));
            stepHint = CreateLabel("StepHint", card.transform, font, "", 12, 12f, 29f, 288f, 22f,
                theme != null ? (Color)theme.body : new Color32(242, 234, 224, 255));
            stepHint.horizontalOverflow = HorizontalWrapMode.Wrap;
            tempLabel = CreateLabel("TempLabel", card.transform, font, "", 12, 12f, 54f, 120f, 16f,
                theme != null ? (Color)theme.neonCyan : new Color32(99, 199, 193, 255));

            var barBg = new GameObject("TempBarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(card.transform, false);
            TopLeft((RectTransform)barBg.transform, 134f, 58f, 164f, 8f);
            barBg.GetComponent<Image>().color = new Color32(44, 36, 42, 255);
            var barFill = new GameObject("TempBarFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            var fillRect = (RectTransform)barFill.transform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            tempBarFill = barFill.GetComponent<Image>();
            tempBarFill.color = new Color32(236, 122, 62, 255);
            tempBarFill.raycastTarget = false;

            root.SetActive(false);
        }

        private Button CreateStyledButton(string name, Transform parent, Font font, string text,
            float x, float y, float w, float h, bool primary)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            TopLeft((RectTransform)go.transform, x, y, w, h);
            var img = go.GetComponent<Image>();
            img.color = Color.white;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            if (primary && theme != null)
            {
                colors.normalColor = theme.CinnabarColor;
                colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.CinnabarHoverColor;
            }
            else if (theme != null)
            {
                colors.normalColor = theme.UtilityIdleColor;
                colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
            }
            else
            {
                colors.normalColor = primary ? new Color32(168, 58, 53, 255) : new Color32(31, 27, 34, 240);
                colors.highlightedColor = colors.selectedColor = colors.pressedColor = new Color32(196, 72, 66, 255);
            }
            btn.colors = colors;
            AddBorder(go.transform, primary ? FormalButtonTier.PrimaryCta : FormalButtonTier.UtilityChip);
            var lbl = CreateLabel("Label", go.transform, font, text, 12, 0f, 0f, w, h,
                primary ? new Color32(247, 240, 226, 255) : (theme != null ? (Color)theme.body : Color.white));
            Stretch(lbl.rectTransform);
            lbl.alignment = TextAnchor.MiddleCenter;
            return btn;
        }

        private void AddBorder(Transform parent, FormalButtonTier tier)
        {
            var node = new GameObject("Border", typeof(RectTransform), typeof(FormalPixelBorder));
            node.transform.SetParent(parent, false);
            Stretch((RectTransform)node.transform);
            var border = node.GetComponent<FormalPixelBorder>();
            border.theme = theme;
            border.tier = tier;
            border.raycastTarget = false;
        }

        private static Text CreateLabel(string name, Transform parent, Font font, string text, int size,
            float x, float y, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            TopLeft((RectTransform)go.transform, x, y, w, h);
            var label = go.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.text = text;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.supportRichText = false;
            label.raycastTarget = false;
            return label;
        }

        private static void TopLeft(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (lightMaterial != null)
            {
                Destroy(lightMaterial);
                lightMaterial = null;
            }
        }
    }
}
