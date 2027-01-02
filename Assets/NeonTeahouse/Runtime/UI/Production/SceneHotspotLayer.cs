using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Interactive Front Hall spatial hotspot overlay with 5 pixel-framed props that never
    /// obstruct the guest portrait face, dialogue panel, or tea workspace. Clicking a prop
    /// pauses Auto-Read, pops a contextual banter bubble, shifts character gaze, and logs
    /// the discovery as a clue for the night's Backroom Deduction Pinboard.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SceneHotspotLayer : MonoBehaviour
    {
        public struct HotspotDef
        {
            public string Id;
            public string Label;
            public float X, Y, W, H;
            public Vector2 Gaze;
        }

        public static readonly HotspotDef[] Hotspots =
        {
            new HotspotDef { Id = "lantern",  Label = "檐下悬灯",     X = 18f,  Y = 42f,  W = 48f, H = 52f, Gaze = new Vector2(-0.9f, 0.7f) },
            new HotspotDef { Id = "hearth",   Label = "炭炉铜壶",     X = 18f,  Y = 174f, W = 54f, H = 58f, Gaze = new Vector2(-0.9f, -0.7f) },
            new HotspotDef { Id = "pagoda",   Label = "窗外雨夜塔影", X = 344f, Y = 44f,  W = 72f, H = 66f, Gaze = new Vector2(0.9f, 0.6f) },
            new HotspotDef { Id = "keepsake", Label = "案头旧信物",   X = 346f, Y = 184f, W = 68f, H = 48f, Gaze = new Vector2(0.85f, -0.6f) },
            new HotspotDef { Id = "teaware",  Label = "茶席器皿",     X = 96f,  Y = 214f, W = 74f, H = 30f, Gaze = new Vector2(-0.45f, -0.85f) },
        };

        private const float ClickRippleDuration = 0.55f;
        private const float PhaseStagger = 1.17f;

        private sealed class HotspotItem
        {
            public HotspotDef Def;
            public Button Button;
            public SceneHotspotReticleGraphic Reticle;
            public Text Label;
            public bool Hovered;
            public float ClickRippleTimer;
        }

        private readonly List<HotspotItem> items = new List<HotspotItem>();
        private GameObject layerRoot;
        private GameObject bubbleRoot;
        private GameObject introTipRoot;
        private Text bubbleTitle, bubbleBody;
        private float bubbleTimer;
        private float introSweepTimer;
        private float introTipTimer;
        private float pulseClock;
        private string hoveredId;
        private GameUITheme theme;
        private CharacterGazeTracker gazeTracker;
        private Action<string, string> clueClickedCallback;
        private Func<int> dayProvider;
        private Func<string, bool> isDiscoveredProvider;
        private Func<bool> canShowProvider;
        private Func<bool> shouldShowIntroProvider;
        private Action introShownCallback;
        private bool built;

        public bool BubbleVisible => bubbleRoot != null && bubbleRoot.activeSelf;
        public bool IntroTipVisible => introTipRoot != null && introTipRoot.activeSelf;
        public string LastBubbleText => bubbleBody != null ? bubbleBody.text : "";
        public int HotspotCount => items.Count;

        public Button GetHotspotButton(string id)
        {
            for (var i = 0; i < items.Count; i++)
                if (items[i].Def.Id == id) return items[i].Button;
            return null;
        }

        public SceneHotspotReticleGraphic GetHotspotReticle(string id)
        {
            for (var i = 0; i < items.Count; i++)
                if (items[i].Def.Id == id) return items[i].Reticle;
            return null;
        }

        public void Attach(FormalServicePage page,
            CharacterGazeTracker tracker,
            Func<int> getDay,
            Func<string, bool> isClueDiscovered,
            Func<bool> canInteractNow,
            Action<string, string> onHotspotClicked,
            Func<bool> shouldShowIntro = null,
            Action onIntroShown = null)
        {
            theme = page != null ? page.theme : null;
            gazeTracker = tracker;
            dayProvider = getDay;
            isDiscoveredProvider = isClueDiscovered;
            canShowProvider = canInteractNow;
            clueClickedCallback = onHotspotClicked;
            shouldShowIntroProvider = shouldShowIntro;
            introShownCallback = onIntroShown;
            BuildIfNeeded(page);
        }

        public void DismissBubble()
        {
            bubbleTimer = 0f;
            if (bubbleRoot != null) bubbleRoot.SetActive(false);
        }

        public void TriggerHotspot(string hotspotId)
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Def.Id == hotspotId)
                {
                    OnHotspotClick(items[i].Def);
                    return;
                }
            }
        }

        private void BuildIfNeeded(FormalServicePage page)
        {
            if (built || page == null) return;
            built = true;
            var font = theme != null && theme.font != null
                ? theme.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            layerRoot = new GameObject("SceneHotspotLayer", typeof(RectTransform));
            layerRoot.transform.SetParent(page.transform, false);
            TopLeft((RectTransform)layerRoot.transform, 0f, 0f, 640f, 360f);

            // Sit directly behind Dialogue/Responses/TeaWorkspace so foreground panels always own raycasts.
            var insertIdx = page.dialoguePanel != null ? page.dialoguePanel.transform.GetSiblingIndex() : layerRoot.transform.GetSiblingIndex();
            layerRoot.transform.SetSiblingIndex(Mathf.Max(0, insertIdx));

            for (var i = 0; i < Hotspots.Length; i++)
            {
                var def = Hotspots[i];
                var go = new GameObject("Hotspot_" + def.Id, typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
                go.transform.SetParent(layerRoot.transform, false);
                TopLeft((RectTransform)go.transform, def.X, def.Y, def.W, def.H);
                var img = go.GetComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0.002f);
                var btn = go.GetComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = img;

                var reticleGo = new GameObject("Reticle", typeof(RectTransform), typeof(CanvasRenderer), typeof(SceneHotspotReticleGraphic));
                reticleGo.transform.SetParent(go.transform, false);
                Stretch((RectTransform)reticleGo.transform);
                var reticle = reticleGo.GetComponent<SceneHotspotReticleGraphic>();

                var lblGo = new GameObject("Tag", typeof(RectTransform), typeof(Image));
                lblGo.transform.SetParent(go.transform, false);
                var lr = (RectTransform)lblGo.transform;
                lr.anchorMin = new Vector2(0.5f, 1f);
                lr.anchorMax = new Vector2(0.5f, 1f);
                lr.pivot = new Vector2(0.5f, 0f);
                lr.anchoredPosition = new Vector2(0f, 2f);
                lr.sizeDelta = new Vector2(Mathf.Max(52f, def.Label.Length * 12f + 10f), 15f);
                var lbg = lblGo.GetComponent<Image>();
                lbg.color = theme != null ? theme.panelTranslucent : new Color32(20, 18, 24, 232);
                lbg.raycastTarget = false;
                var lblText = CreateLabel("Text", lblGo.transform, font, def.Label, 12,
                    theme != null ? (Color)theme.gold : new Color32(230, 168, 86, 255));
                Stretch(lblText.rectTransform);
                lblText.alignment = TextAnchor.MiddleCenter;
                lblGo.SetActive(false);

                var item = new HotspotItem { Def = def, Button = btn, Reticle = reticle, Label = lblText };
                items.Add(item);

                btn.onClick.AddListener(() => OnHotspotClick(def));
                var trigger = go.GetComponent<EventTrigger>();
                AddTrigger(trigger, EventTriggerType.PointerEnter, () =>
                {
                    item.Hovered = true;
                    hoveredId = def.Id;
                    lblGo.SetActive(true);
                    if (gazeTracker != null) gazeTracker.LookAtNormalized(def.Gaze, 1.8f);
                });
                AddTrigger(trigger, EventTriggerType.PointerExit, () =>
                {
                    item.Hovered = false;
                    if (hoveredId == def.Id) hoveredId = null;
                    lblGo.SetActive(false);
                });
            }

            // Contextual banter bubble resting neatly along left lower margin (clear of guest face/eyes)
            bubbleRoot = new GameObject("HotspotBanterBubble", typeof(RectTransform), typeof(Image));
            bubbleRoot.transform.SetParent(layerRoot.transform, false);
            TopLeft((RectTransform)bubbleRoot.transform, 14f, 184f, 258f, 54f);
            var bubbleBg = bubbleRoot.GetComponent<Image>();
            bubbleBg.color = new Color32(20, 18, 24, 248);
            bubbleBg.raycastTarget = true;
            var bubbleBtn = bubbleRoot.AddComponent<Button>();
            bubbleBtn.transition = Selectable.Transition.None;
            bubbleBtn.onClick.AddListener(DismissBubble);

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(FormalPixelBorder));
            borderGo.transform.SetParent(bubbleRoot.transform, false);
            Stretch((RectTransform)borderGo.transform);
            var border = borderGo.GetComponent<FormalPixelBorder>();
            border.theme = theme; border.tier = FormalButtonTier.Secondary; border.raycastTarget = false;

            bubbleTitle = CreateLabel("Title", bubbleRoot.transform, font, "", 12,
                theme != null ? (Color)theme.neonCyan : new Color32(99, 199, 193, 255));
            TopLeft(bubbleTitle.rectTransform, 8f, 5f, 242f, 15f);
            bubbleBody = CreateLabel("Body", bubbleRoot.transform, font, "", 12,
                theme != null ? (Color)theme.body : new Color32(242, 234, 224, 255));
            TopLeft(bubbleBody.rectTransform, 8f, 20f, 242f, 30f);
            bubbleBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            bubbleBody.verticalOverflow = VerticalWrapMode.Truncate;
            bubbleRoot.SetActive(false);

            // First-time non-blocking guidance strip above dialogue panel
            introTipRoot = new GameObject("HotspotIntroTip", typeof(RectTransform), typeof(Image));
            introTipRoot.transform.SetParent(layerRoot.transform, false);
            TopLeft((RectTransform)introTipRoot.transform, 14f, 214f, 404f, 22f);
            var tipBg = introTipRoot.GetComponent<Image>();
            tipBg.color = new Color32(18, 22, 26, 236);
            tipBg.raycastTarget = false;
            var tipBorderGo = new GameObject("Border", typeof(RectTransform), typeof(FormalPixelBorder));
            tipBorderGo.transform.SetParent(introTipRoot.transform, false);
            Stretch((RectTransform)tipBorderGo.transform);
            var tipBorder = tipBorderGo.GetComponent<FormalPixelBorder>();
            tipBorder.theme = theme; tipBorder.tier = FormalButtonTier.UtilityChip; tipBorder.raycastTarget = false;
            var tipText = CreateLabel("TipText", introTipRoot.transform, font,
                "前堂探察：点击带青色微光的器物，记下细节供今夜后室推理。", 12,
                new Color32(158, 224, 216, 255));
            Stretch(tipText.rectTransform);
            tipText.alignment = TextAnchor.MiddleCenter;
            introTipRoot.SetActive(false);
        }

        private void OnHotspotClick(HotspotDef def)
        {
            if (introTipRoot != null && introTipRoot.activeSelf)
            {
                introTipRoot.SetActive(false);
                introTipTimer = 0f;
            }
            var reduced = GuiMotionPreferences.ReducedMotion;
            HotspotItem clickedItem = null;
            var clickedIndex = -1;
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Def.Id == def.Id)
                {
                    clickedItem = items[i];
                    clickedIndex = i;
                    clickedItem.ClickRippleTimer = reduced ? 0f : ClickRippleDuration;
                    break;
                }
            }
            var day = dayProvider != null ? dayProvider() : 1;
            var clueId = "day" + day + "." + def.Id;
            var text = BanterFor(day, def.Id);
            if (bubbleTitle != null) bubbleTitle.text = def.Label + " · 线索已记";
            if (bubbleBody != null) bubbleBody.text = text;
            if (bubbleRoot != null)
            {
                bubbleRoot.SetActive(true);
                bubbleRoot.transform.SetAsLastSibling();
            }
            bubbleTimer = 4.2f;
            if (gazeTracker != null) gazeTracker.LookAtNormalized(def.Gaze, 2.8f);
            clueClickedCallback?.Invoke(clueId, text);

            if (clickedItem != null && clickedItem.Reticle != null)
            {
                var discovered = isDiscoveredProvider != null && isDiscoveredProvider(clueId);
                var pulse = reduced ? 0.65f : 0.5f + 0.5f * Mathf.Sin(pulseClock * 3.0f);
                var ripple01 = reduced ? 0f : Mathf.Clamp01(clickedItem.ClickRippleTimer / ClickRippleDuration);
                clickedItem.Reticle.SetVisual(
                    clickedItem.Hovered,
                    discovered,
                    pulse,
                    reduced ? 0f : pulseClock,
                    ripple01,
                    clickedIndex * PhaseStagger);
            }
        }

        private void Update()
        {
            if (!built || layerRoot == null) return;
            var visible = canShowProvider == null || canShowProvider();
            if (layerRoot.activeSelf != visible)
            {
                layerRoot.SetActive(visible);
                if (!visible)
                {
                    DismissBubble();
                    if (introTipRoot != null) introTipRoot.SetActive(false);
                    for (var i = 0; i < items.Count; i++) items[i].ClickRippleTimer = 0f;
                }
                else if (shouldShowIntroProvider != null && shouldShowIntroProvider())
                {
                    introShownCallback?.Invoke();
                    introSweepTimer = GuiMotionPreferences.ReducedMotion ? 0f : 1.4f;
                    introTipTimer = 5.5f;
                    if (introTipRoot != null)
                    {
                        introTipRoot.SetActive(true);
                        introTipRoot.transform.SetAsLastSibling();
                    }
                }
            }
            if (!visible) return;

            var reduced = GuiMotionPreferences.ReducedMotion;
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            if (!reduced) pulseClock += dt;
            if (introSweepTimer > 0f) introSweepTimer = reduced ? 0f : Mathf.Max(0f, introSweepTimer - dt);
            if (introTipTimer > 0f)
            {
                introTipTimer -= dt;
                if (introTipTimer <= 0f && introTipRoot != null) introTipRoot.SetActive(false);
            }
            var pulse = reduced ? 0.65f : 0.5f + 0.5f * Mathf.Sin(pulseClock * 3.0f);
            var day = dayProvider != null ? dayProvider() : 1;
            var reticleTime = reduced ? 0f : pulseClock;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (reduced)
                {
                    item.ClickRippleTimer = 0f;
                }
                else if (item.ClickRippleTimer > 0f)
                {
                    item.ClickRippleTimer = Mathf.Max(0f, item.ClickRippleTimer - dt);
                }

                var clueId = "day" + day + "." + item.Def.Id;
                var discovered = isDiscoveredProvider != null && isDiscoveredProvider(clueId);
                var sweepBoost = false;
                if (!reduced && introSweepTimer > 0f)
                {
                    var progress = 1f - introSweepTimer / 1.4f;
                    sweepBoost = Mathf.Abs(progress - (i / (float)items.Count)) < 0.18f;
                }
                var clickRipple01 = reduced ? 0f : Mathf.Clamp01(item.ClickRippleTimer / ClickRippleDuration);
                if (item.Reticle != null)
                {
                    item.Reticle.SetVisual(
                        item.Hovered || sweepBoost,
                        discovered,
                        pulse,
                        reticleTime,
                        clickRipple01,
                        i * PhaseStagger);
                }
            }

            if (bubbleTimer > 0f)
            {
                bubbleTimer -= dt;
                if (bubbleTimer <= 0f) DismissBubble();
            }
        }

        public static string BanterFor(int day, string hotspotId)
        {
            switch (day)
            {
                case 2:
                    switch (hotspotId)
                    {
                        case "lantern": return "灯穗上沾了西市暗渠的湿泥，乐奈跑夜路时擦过。";
                        case "hearth": return "壶口水汽发白，夜雨越冷，跑腿的人越需要温饮。";
                        case "pagoda": return "雁塔光带闪了一瞬——那是单向频道的报时脉冲。";
                        case "keepsake": return "油布袋边缘压着一张退驿旧单，墨迹被雨泡开了。";
                        case "teaware": return "杯垫多了一股杂色余线，针脚歪斜却放得很稳。";
                    }
                    break;
                case 3:
                    switch (hotspotId)
                    {
                        case "lantern": return "灯光里浮着一股微苦的药味，像福仙诊室的冷气。";
                        case "hearth": return "银炭烧得很匀，温度太急反而会惊散陈皮的沉香。";
                        case "pagoda": return "高塔外层的光栅在重组，城南的巡检比昨夜更密了。";
                        case "keepsake": return "空茶盒夹层刻着细小笔痕——是灯自己的顿笔习惯。";
                        case "teaware": return "三只白瓷盏排得很整齐，有人曾悄悄核对过容量。";
                    }
                    break;
                case 4:
                    switch (hotspotId)
                    {
                        case "lantern": return "灯油快见底了，却偏偏把丹凤门的夜影照得最清。";
                        case "hearth": return "最后一把炭火烧得安静，壶底只剩低低的咕嘟声。";
                        case "pagoda": return "雨停前的塔顶亮着冷青色微光，像一道未落的闸门。";
                        case "keepsake": return "权限日志旁夹着一枚旧签章，外接通道号就在背面。";
                        case "teaware": return "台面留着第四只茶盏的位置，谁也没开口说替谁备的。";
                    }
                    break;
            }
            switch (hotspotId)
            {
                case "lantern": return "檐下纸灯被风吹得微晃，暖光把门外雨丝切得清亮。";
                case "hearth": return "铜壶底座泛着暗红炭光，水温正落在八十度上下。";
                case "pagoda": return "雨夜雁塔亮着青白轮廓，总觉得有人在塔下等回音。";
                case "keepsake": return "那张裁下来的旧手账边料，指腹摸上去确实薄了一层。";
                case "teaware": return "素白茶盏边缘有道细旧磕痕，像是常被同一只手握着。";
                default: return "灯火安静，窗外雨声不停。";
            }
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action callback)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => callback());
            trigger.triggers.Add(entry);
        }

        private static Text CreateLabel(string name, Transform parent, Font font, string text, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<Text>();
            label.font = font; label.fontSize = size; label.text = text; label.color = color;
            label.supportRichText = false; label.raycastTarget = false;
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
    }
}
