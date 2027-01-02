using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Backroom playable workshop 1: "长安暗频" vintage radio oscilloscope tuning.
    /// Real-time procedural AudioClip static crackle + sine carrier hum, dual-trace pixel CRT,
    /// Frequency/Phase controls, and 1.2s lock (>= 92% match) decoding each night's secret broadcast.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BackroomRadioMinigame : MonoBehaviour
    {
        public const float LockThreshold = 0.92f;
        public const float LockDurationSeconds = 1.2f;
        private const string ThemeResource = "UI/Production/GameUITheme";

        private GameObject root;
        private GameObject introCard;
        private RadioOscilloscopeGraphic scope;
        private Slider freqSlider, phaseSlider;
        private Text statusText, sourceLabel, freqValue, phaseValue, matchText, decodedText;
        private Image lockBarFill;
        private Button closeButton, introDismissButton;
        private GameUITheme theme;
        private AudioSource synthSource;
        private AudioClip synthClip;

        private int currentDay = 1;
        private float targetFreqNorm = 0.62f;
        private float targetPhaseNorm = 0.36f;
        private float liveTargetFreq = 0.62f;
        private float liveTargetPhase = 0.36f;
        private bool active;
        private bool decoded;
        private float lockTimer;
        private float openAnimTimer;
        private float match01;
        private float timeSec;

        private Action<int> decodedCallback;
        private Action closedCallback;
        private Action introDismissedCallback;

        public bool IsOpen => active;
        public bool IsDecoded => decoded;
        public bool IntroVisible => introCard != null && introCard.activeSelf;
        public float MatchRatio => match01;
        public float TargetFreqNorm => targetFreqNorm;
        public float TargetPhaseNorm => targetPhaseNorm;
        public float LiveTargetFreqNorm => liveTargetFreq;
        public float LiveTargetPhaseNorm => liveTargetPhase;
        public RadioOscilloscopeGraphic Scope => scope;
        public Slider FreqSlider => freqSlider;
        public Slider PhaseSlider => phaseSlider;
        public Text SourceLabel => sourceLabel;
        public Text DecodedText => decodedText;
        public Button CloseButton => closeButton;
        public Button IntroDismissButton => introDismissButton;

        public static string SourceDescriptionForDay(int day)
        {
            switch (day)
            {
                case 2: return "监听源：西市神行客驿单向频道  ·  破译解锁：推理证物 + 密茶提示";
                case 3: return "监听源：福仙製药内库残波信号  ·  破译解锁：推理证物 + 密茶提示";
                case 4: return "监听源：丹凤门外层诊断脉冲    ·  破译解锁：推理证物 + 密茶提示";
                default: return "监听源：大慈恩寺藏本院离线库  ·  破译解锁：推理证物 + 密茶提示";
            }
        }

        public static void GetTargetsForDay(int day, out float freqNorm, out float phaseNorm,
            out string freqLabel, out string message)
        {
            switch (day)
            {
                case 2:
                    freqNorm = 0.34f; phaseNorm = 0.72f; freqLabel = "94.6 MHz";
                    message = "【西市暗频 · 01:40】神行客驿确认：南渠维护槽已封，今夜切勿走正门。提示：乐奈偏好微甜温饮。";
                    break;
                case 3:
                    freqNorm = 0.76f; phaseNorm = 0.24f; freqLabel = "105.2 MHz";
                    message = "【福仙残波 · 02:15】第十九日校忆批号已转入内库，空茶盒内衬记录并非系统生成。提示：灯需要稳火慢浸陈皮。";
                    break;
                case 4:
                    freqNorm = 0.48f; phaseNorm = 0.80f; freqLabel = "98.0 MHz";
                    message = "【丹凤门脉冲 · 03:05】外接通道号 0x7A2F 于断连后持续写入三行权限。黎明前茶馆灯火即为接应信号。";
                    break;
                default:
                    freqNorm = 0.62f; phaseNorm = 0.38f; freqLabel = "101.8 MHz";
                    message = "【雁塔暗频 · 00:55】藏本院离线库保留了风起与无风两份异文。提示：素世喜欢清甜淡香的温热白茶。";
                    break;
            }
        }

        public void Open(int day, bool alreadyDecoded, Action<int> onDecoded, Action onClosed,
            bool showFirstTimeIntro = false, Action onIntroDismissed = null)
        {
            currentDay = Mathf.Clamp(day, 1, 4);
            decoded = alreadyDecoded;
            decodedCallback = onDecoded;
            closedCallback = onClosed;
            introDismissedCallback = onIntroDismissed;
            BuildIfNeeded();
            GetTargetsForDay(currentDay, out targetFreqNorm, out targetPhaseNorm, out _, out var msg);
            liveTargetFreq = targetFreqNorm;
            liveTargetPhase = targetPhaseNorm;
            active = true;
            timeSec = 0f;
            lockTimer = decoded ? LockDurationSeconds : 0f;
            openAnimTimer = GuiMotionPreferences.ReducedMotion ? 0.7f : 0f;
            if (sourceLabel != null) sourceLabel.text = SourceDescriptionForDay(currentDay);
            if (freqSlider != null) freqSlider.SetValueWithoutNotify(decoded ? targetFreqNorm : 0.22f);
            if (phaseSlider != null) phaseSlider.SetValueWithoutNotify(decoded ? targetPhaseNorm : 0.78f);
            if (decodedText != null)
                decodedText.text = decoded ? msg : "调节「频率」对齐波形疏密，再微调「相位」重合至 92% 并保持 1.2 秒。";
            if (introCard != null)
            {
                var show = showFirstTimeIntro && !decoded;
                introCard.SetActive(show);
                if (scope != null && scope.transform.parent != null) scope.transform.parent.gameObject.SetActive(!show);
                if (show) introCard.transform.SetAsLastSibling();
            }
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            EnsureSynthAudio();
            if (synthSource != null && !decoded && !IntroVisible) synthSource.Play();
            UpdateSignal(0f);
        }

        public void DismissIntro()
        {
            if (introCard == null || !introCard.activeSelf) return;
            introCard.SetActive(false);
            if (scope != null && scope.transform.parent != null) scope.transform.parent.gameObject.SetActive(true);
            openAnimTimer = GuiMotionPreferences.ReducedMotion ? 0.7f : 0f;
            if (synthSource != null && active && !decoded && !synthSource.isPlaying) synthSource.Play();
            var cb = introDismissedCallback;
            introDismissedCallback = null;
            cb?.Invoke();
        }

        public void Close()
        {
            if (!active) return;
            active = false;
            if (synthSource != null) synthSource.Stop();
            if (introCard != null) introCard.SetActive(false);
            if (root != null) root.SetActive(false);
            var cb = closedCallback;
            closedCallback = null;
            cb?.Invoke();
        }

        public void SetTuning(float freqNorm, float phaseNorm)
        {
            DismissIntro();
            if (freqSlider != null) freqSlider.SetValueWithoutNotify(Mathf.Clamp01(freqNorm));
            if (phaseSlider != null) phaseSlider.SetValueWithoutNotify(Mathf.Clamp01(phaseNorm));
            UpdateSignal(0f);
        }

        public void StepSimulation(float seconds)
        {
            if (!active) return;
            DismissIntro();
            UpdateSignal(Mathf.Max(0f, seconds));
        }

        private void Update()
        {
            if (!active) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (IntroVisible && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                DismissIntro();
                return;
            }
            UpdateSignal(Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f));
        }

        private void UpdateSignal(float dt)
        {
            timeSec += dt;
            var reduced = GuiMotionPreferences.ReducedMotion;
            if (!IntroVisible)
                openAnimTimer = Mathf.Min(0.7f, openAnimTimer + dt);
            var open01 = reduced ? 1f : Mathf.Clamp01(openAnimTimer / 0.7f);
            var cf = freqSlider != null ? freqSlider.value : 0.5f;
            var cp = phaseSlider != null ? phaseSlider.value : 0.5f;

            // Gentle shortwave carrier drift while hunting; decays smoothly toward canonical target as lock engages.
            // Max drift offset (0.014 * 1.45 + 0.040 * 0.95 = 0.0583) guarantees match01 >= 0.9417 >= 0.92 when centered.
            var preLock01 = decoded ? 1f : Mathf.Clamp01(lockTimer / LockDurationSeconds);
            var driftFactor = (active && !decoded && !IntroVisible && !reduced)
                ? (1f - Mathf.SmoothStep(0f, 1f, preLock01))
                : 0f;
            liveTargetFreq = Mathf.Clamp(
                targetFreqNorm + Mathf.Sin(timeSec * 0.55f) * 0.014f * driftFactor,
                0.04f, 0.96f);
            liveTargetPhase = Mathf.Clamp(
                targetPhaseNorm + Mathf.Sin(timeSec * 0.85f) * 0.040f * driftFactor,
                0.04f, 0.96f);

            var df = Mathf.Abs(cf - liveTargetFreq);
            var dp = Mathf.Abs(cp - liveTargetPhase);
            var rawDist = Mathf.Clamp01(df * 1.45f + dp * 0.95f);
            match01 = Mathf.Clamp01(1f - rawDist);

            if (!decoded && !IntroVisible)
            {
                if (match01 >= LockThreshold)
                    lockTimer = Mathf.Min(LockDurationSeconds, lockTimer + dt);
                else
                    lockTimer = Mathf.MoveTowards(lockTimer, 0f, dt * 0.9f);

                if (lockTimer >= LockDurationSeconds)
                {
                    decoded = true;
                    liveTargetFreq = targetFreqNorm;
                    liveTargetPhase = targetPhaseNorm;
                    GetTargetsForDay(currentDay, out _, out _, out _, out var msg);
                    if (decodedText != null) decodedText.text = msg;
                    if (synthSource != null) synthSource.Stop();
                    decodedCallback?.Invoke(currentDay);
                }
            }

            var effectiveLock01 = decoded ? 1f : Mathf.Clamp01(lockTimer / LockDurationSeconds);

            if (synthSource != null && synthSource.isPlaying)
            {
                synthSource.volume = Mathf.Lerp(0.18f, 0.04f, match01);
                synthSource.pitch = Mathf.Lerp(0.72f, 1.35f, match01);
            }

            if (freqValue != null) freqValue.text = string.Format("{0:0.0} MHz", 86.0f + cf * 24.0f);
            if (phaseValue != null) phaseValue.text = string.Format("{0}°", Mathf.RoundToInt(cp * 360f));
            if (matchText != null)
            {
                matchText.text = decoded ? "信号已锁定 · 100%" : string.Format("信号吻合 {0}%", Mathf.RoundToInt(match01 * 100f));
                matchText.color = decoded || match01 >= LockThreshold
                    ? new Color32(255, 214, 102, 255)
                    : new Color32(99, 199, 193, 255);
            }
            if (lockBarFill != null)
            {
                lockBarFill.rectTransform.anchorMax = new Vector2(effectiveLock01, 1f);
                lockBarFill.color = decoded || match01 >= LockThreshold
                    ? Color32.Lerp(new Color32(230, 168, 86, 255), new Color32(255, 232, 132, 255), effectiveLock01)
                    : new Color32(230, 168, 86, 255);
            }
            if (statusText != null)
            {
                statusText.text = decoded ? "暗频已破译 · 证物已写入推理板" : (match01 >= LockThreshold ? "保持锁定…" : "寻频监听中");
                statusText.color = decoded || match01 >= LockThreshold
                    ? new Color32(255, 232, 132, 255)
                    : new Color32(99, 199, 193, 255);
            }
            if (scope != null)
                scope.SetSignalState(liveTargetFreq, liveTargetPhase, cf, cp, match01, effectiveLock01, timeSec, open01);
        }

        private void EnsureSynthAudio()
        {
            if (synthSource != null) return;
            const int sr = 22050;
            const int samples = sr * 2;
            var data = new float[samples];
            var rng = new System.Random(2026);
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)sr;
                var carrier = Mathf.Sin(t * 2f * Mathf.PI * 220f) * 0.25f + Mathf.Sin(t * 2f * Mathf.PI * 440f) * 0.12f;
                var hiss = ((float)rng.NextDouble() * 2f - 1f) * 0.28f;
                data[i] = Mathf.Clamp(carrier + hiss, -0.8f, 0.8f);
            }
            synthClip = AudioClip.Create("RadioStaticCarrier", samples, 1, sr, false);
            synthClip.SetData(data, 0);
            synthSource = gameObject.AddComponent<AudioSource>();
            synthSource.clip = synthClip;
            synthSource.loop = true;
            synthSource.playOnAwake = false;
            synthSource.spatialBlend = 0f;
            synthSource.volume = 0.12f;
        }

        private void BuildIfNeeded()
        {
            if (root != null) return;
            theme = Resources.Load<GameUITheme>(ThemeResource);
            var font = theme != null && theme.font != null
                ? theme.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            root = new GameObject("BackroomRadioModal", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(transform, false);
            var rr = (RectTransform)root.transform;
            rr.anchorMin = new Vector2(0f, 1f); rr.anchorMax = new Vector2(0f, 1f); rr.pivot = new Vector2(0f, 1f);
            rr.anchoredPosition = Vector2.zero; rr.sizeDelta = new Vector2(640f, 360f);
            rr.localScale = Vector3.one * 3f;
            root.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.05f, 0.90f);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            TopLeft((RectTransform)panel.transform, 80f, 35f, 480f, 290f);
            panel.GetComponent<Image>().color = new Color32(20, 18, 24, 255);
            AddBorder(panel.transform, FormalButtonTier.Secondary);

            CreateLabel("Title", panel.transform, font, "长安暗频 · 短波示波器", 13, 14f, 8f, 250f, 18f,
                theme != null ? (Color)theme.gold : new Color32(230, 168, 86, 255));
            statusText = CreateLabel("Status", panel.transform, font, "", 12, 216f, 9f, 174f, 16f,
                new Color32(99, 199, 193, 255));
            statusText.alignment = TextAnchor.MiddleRight;

            closeButton = CreateButton("CloseRadio", panel.transform, font, "返回后室", 398f, 6f, 68f, 22f);
            closeButton.onClick.AddListener(Close);

            // Permanent broadcast source & reward framing strip
            var srcBg = new GameObject("SourceStrip", typeof(RectTransform), typeof(Image));
            srcBg.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)srcBg.transform, 14f, 30f, 452f, 18f);
            srcBg.GetComponent<Image>().color = new Color32(24, 30, 32, 255);
            sourceLabel = CreateLabel("SourceLabel", srcBg.transform, font, "", 12, 8f, 1f, 436f, 16f,
                new Color32(158, 224, 216, 255));

            // Oscilloscope screen
            var scopeBg = new GameObject("ScopeScreen", typeof(RectTransform), typeof(Image));
            scopeBg.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)scopeBg.transform, 14f, 51f, 452f, 102f);
            scopeBg.GetComponent<Image>().color = new Color32(10, 22, 22, 255);
            AddBorder(scopeBg.transform, FormalButtonTier.UtilityChip);

            var scopeGo = new GameObject("DualTraceScope", typeof(RectTransform), typeof(CanvasRenderer), typeof(RadioOscilloscopeGraphic));
            scopeGo.transform.SetParent(scopeBg.transform, false);
            Stretch((RectTransform)scopeGo.transform);
            scope = scopeGo.GetComponent<RadioOscilloscopeGraphic>();

            // Controls row 1: Frequency
            CreateLabel("FreqLabel", panel.transform, font, "频率", 12, 14f, 161f, 34f, 18f, Color.white);
            freqSlider = CreateSlider("FreqSlider", panel.transform, 52f, 163f, 260f, 14f, new Color32(99, 199, 193, 255));
            freqValue = CreateLabel("FreqValue", panel.transform, font, "96.0 MHz", 12, 320f, 161f, 70f, 18f, new Color32(99, 199, 193, 255));
            CreateButton("FreqMinus", panel.transform, font, "-", 398f, 160f, 30f, 18f).onClick.AddListener(() => Nudge(freqSlider, -0.02f));
            CreateButton("FreqPlus", panel.transform, font, "+", 436f, 160f, 30f, 18f).onClick.AddListener(() => Nudge(freqSlider, +0.02f));

            // Controls row 2: Phase
            CreateLabel("PhaseLabel", panel.transform, font, "相位", 12, 14f, 185f, 34f, 18f, Color.white);
            phaseSlider = CreateSlider("PhaseSlider", panel.transform, 52f, 187f, 260f, 14f, new Color32(230, 168, 86, 255));
            phaseValue = CreateLabel("PhaseValue", panel.transform, font, "0°", 12, 320f, 185f, 70f, 18f, new Color32(230, 168, 86, 255));
            CreateButton("PhaseMinus", panel.transform, font, "-", 398f, 184f, 30f, 18f).onClick.AddListener(() => Nudge(phaseSlider, -0.02f));
            CreateButton("PhasePlus", panel.transform, font, "+", 436f, 184f, 30f, 18f).onClick.AddListener(() => Nudge(phaseSlider, +0.02f));

            // Lock gauge
            matchText = CreateLabel("MatchText", panel.transform, font, "信号吻合 0%", 12, 14f, 209f, 140f, 16f, new Color32(99, 199, 193, 255));
            var lockBg = new GameObject("LockBarBg", typeof(RectTransform), typeof(Image));
            lockBg.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)lockBg.transform, 158f, 213f, 308f, 8f);
            lockBg.GetComponent<Image>().color = new Color32(34, 30, 38, 255);
            var lockFill = new GameObject("LockBarFill", typeof(RectTransform), typeof(Image));
            lockFill.transform.SetParent(lockBg.transform, false);
            var lf = (RectTransform)lockFill.transform;
            lf.anchorMin = Vector2.zero; lf.anchorMax = new Vector2(0f, 1f); lf.offsetMin = lf.offsetMax = Vector2.zero;
            lockBarFill = lockFill.GetComponent<Image>();
            lockBarFill.color = new Color32(230, 168, 86, 255);
            lockBarFill.raycastTarget = false;

            // Decoded message box
            var msgBox = new GameObject("DecodedBox", typeof(RectTransform), typeof(Image));
            msgBox.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)msgBox.transform, 14f, 230f, 452f, 48f);
            msgBox.GetComponent<Image>().color = new Color32(28, 24, 30, 255);
            AddBorder(msgBox.transform, FormalButtonTier.UtilityChip);
            decodedText = CreateLabel("DecodedText", msgBox.transform, font, "", 12, 10f, 6f, 432f, 36f,
                theme != null ? (Color)theme.body : new Color32(242, 234, 224, 255));
            decodedText.horizontalOverflow = HorizontalWrapMode.Wrap;
            decodedText.verticalOverflow = VerticalWrapMode.Truncate;

            // First-time guided scenario card explaining world context & tuning goal
            introCard = new GameObject("RadioIntroCard", typeof(RectTransform), typeof(Image));
            introCard.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)introCard.transform, 34f, 46f, 412f, 198f);
            introCard.GetComponent<Image>().color = new Color32(18, 16, 22, 255);
            AddBorder(introCard.transform, FormalButtonTier.PrimaryCta);
            CreateLabel("IntroTitle", introCard.transform, font, "长安暗频 · 单向监听引导", 13, 18f, 14f, 376f, 20f,
                new Color32(230, 168, 86, 255));
            var introBody = CreateLabel("IntroBody", introCard.transform, font,
                "乐奈留下的单向短波机，常辉监控讯道，只能偷听、不可回发。\n\n" +
                "1. 先调「频率」对齐琥珀目标波的疏密；\n" +
                "2. 再微调「相位」重合至 92% 以上并稳住 1.2 秒，即可破译密报写入推理板。",
                12, 18f, 44f, 376f, 98f, new Color32(242, 234, 224, 255));
            introBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            introBody.verticalOverflow = VerticalWrapMode.Truncate;
            introDismissButton = CreateButton("StartRadioButton", introCard.transform, font, "开始调频监听", 136f, 154f, 140f, 28f);
            introDismissButton.onClick.AddListener(DismissIntro);
            introCard.SetActive(false);

            root.SetActive(false);
        }

        private static void Nudge(Slider slider, float delta)
        {
            if (slider == null) return;
            slider.value = Mathf.Clamp01(slider.value + delta);
        }

        private Slider CreateSlider(string name, Transform parent, float x, float y, float w, float h, Color fillCol)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Slider));
            go.transform.SetParent(parent, false);
            TopLeft((RectTransform)go.transform, x, y, w, h);
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var track = new GameObject("Track", typeof(RectTransform), typeof(Image));
            track.transform.SetParent(go.transform, false);
            var tr = (RectTransform)track.transform;
            tr.anchorMin = new Vector2(0f, 0.5f); tr.anchorMax = new Vector2(1f, 0.5f);
            tr.sizeDelta = new Vector2(0f, 4f); tr.anchoredPosition = Vector2.zero;
            track.GetComponent<Image>().color = new Color32(58, 48, 52, 255);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(track.transform, false);
            var fr = (RectTransform)fill.transform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = fillCol;
            var area = new GameObject("HandleArea", typeof(RectTransform));
            area.transform.SetParent(go.transform, false);
            Stretch((RectTransform)area.transform);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(area.transform, false);
            var hr = (RectTransform)handle.transform;
            hr.sizeDelta = new Vector2(8f, h);
            handle.GetComponent<Image>().color = new Color32(242, 234, 224, 255);
            var slider = go.GetComponent<Slider>();
            slider.fillRect = fr; slider.handleRect = hr; slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.5f;
            slider.transition = Selectable.Transition.None;
            return slider;
        }

        private Button CreateButton(string name, Transform parent, Font font, string text, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            TopLeft((RectTransform)go.transform, x, y, w, h);
            go.GetComponent<Image>().color = Color.white;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            var colors = btn.colors;
            colors.normalColor = theme != null ? theme.UtilityIdleColor : new Color32(31, 27, 34, 240);
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme != null ? theme.button : new Color32(58, 48, 52, 255);
            btn.colors = colors;
            AddBorder(go.transform, FormalButtonTier.UtilityChip);
            var lbl = CreateLabel("Label", go.transform, font, text, 12, 0f, 0f, w, h,
                theme != null ? (Color)theme.body : Color.white);
            Stretch(lbl.rectTransform);
            lbl.alignment = TextAnchor.MiddleCenter;
            return btn;
        }

        private void AddBorder(Transform parent, FormalButtonTier tier)
        {
            var go = new GameObject("Border", typeof(RectTransform), typeof(FormalPixelBorder));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            var border = go.GetComponent<FormalPixelBorder>();
            border.theme = theme; border.tier = tier; border.raycastTarget = false;
        }

        private static Text CreateLabel(string name, Transform parent, Font font, string text, int size,
            float x, float y, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            TopLeft((RectTransform)go.transform, x, y, w, h);
            var label = go.GetComponent<Text>();
            label.font = font; label.fontSize = size; label.text = text; label.color = color;
            label.alignment = TextAnchor.MiddleLeft; label.supportRichText = false; label.raycastTarget = false;
            return label;
        }

        private static void TopLeft(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (synthClip != null) { Destroy(synthClip); synthClip = null; }
        }
    }
}
