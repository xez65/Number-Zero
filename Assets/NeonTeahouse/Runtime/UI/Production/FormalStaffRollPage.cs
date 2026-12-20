using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Full-screen 640x360 (3x integer scaled) ink-lacquer &amp; copper stepped-border Staff Roll
    /// opened from the CampaignComplete summary screen. Supports smooth 60fps auto-scroll,
    /// pause/resume, 2x speed toggle, manual wheel scroll, and ReducedMotion static fallback.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalStaffRollPage : MonoBehaviour
    {
        public const string ResourcePath = "UI/Production/FormalStaffRollPage";
        private const float NormalScrollSpeed = 24f;
        private const float FastScrollSpeed = 58f;

        public GameUITheme theme;
        public Text headingText;
        public Text endingNoteText;
        public Text pauseLabelText;
        public Text speedLabelText;
        public ScrollRect scroll;
        public Button backButton;
        public Button pauseButton;
        public Button speedButton;

        public event Action CloseRequested;

        private bool listenersBound;
        private bool paused;
        private bool fastSpeed;
        private bool reachedEnd;
        private float scrollOffset;

        public bool IsPaused => paused;
        public bool FastSpeed => fastSpeed;
        public bool IsScrolling => gameObject.activeInHierarchy && !paused && !reachedEnd && !GuiMotionPreferences.ReducedMotion;
        public float ScrollOffset => scrollOffset;

        public bool Validate(out string error)
        {
            if (theme == null || theme.font == null)
            {
                error = "演职员表缺少正式主题或字体。";
                return false;
            }
            if (headingText == null || endingNoteText == null || scroll == null || scroll.viewport == null || scroll.content == null ||
                backButton == null || pauseButton == null || speedButton == null)
            {
                error = "演职员表缺少标题、滚屏区或按钮引用。";
                return false;
            }
            error = null;
            return true;
        }

        private void Awake()
        {
            BindListeners();
        }

        private void OnEnable()
        {
            BindListeners();
        }

        private void BindListeners()
        {
            if (listenersBound) return;
            if (backButton != null)
                backButton.onClick.AddListener(() => CloseRequested?.Invoke());
            if (pauseButton != null)
                pauseButton.onClick.AddListener(TogglePause);
            if (speedButton != null)
                speedButton.onClick.AddListener(ToggleFastSpeed);
            listenersBound = true;
        }

        public void Open(string endingChoice, string tomoriOutcome)
        {
            BindListeners();
            paused = false;
            fastSpeed = false;
            reachedEnd = false;
            scrollOffset = 0f;

            if (headingText != null)
            {
                headingText.text = "演职人员表";
                headingText.fontSize = 13;
                headingText.alignment = TextAnchor.MiddleLeft;
                if (theme != null) headingText.color = theme.gold;
            }
            if (endingNoteText != null)
                endingNoteText.text = BuildEndingEpigraph(endingChoice, tomoriOutcome);

            RefreshControlLabels();
            var hintNode = transform.Find("CreditsHint");
            if (hintNode != null)
            {
                var hintText = hintNode.GetComponent<Text>();
                if (hintText != null)
                    hintText.text = MobileLayoutRuntime.IsMobileLayout ? "上下滑动可手动翻阅 · 返回键退出" : "滚轮可手动翻阅 · Esc 返回";
            }
            gameObject.SetActive(true);

            if (scroll != null && scroll.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                scroll.StopMovement();
                scroll.content.anchoredPosition = Vector2.zero;
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        public void Close()
        {
            paused = false;
            reachedEnd = false;
            gameObject.SetActive(false);
        }

        public void TogglePause()
        {
            if (reachedEnd)
            {
                reachedEnd = false;
                paused = false;
                scrollOffset = 0f;
                if (scroll != null && scroll.content != null)
                {
                    scroll.StopMovement();
                    scroll.content.anchoredPosition = Vector2.zero;
                    scroll.verticalNormalizedPosition = 1f;
                }
                RefreshControlLabels();
                return;
            }
            paused = !paused;
            RefreshControlLabels();
        }

        public void ToggleFastSpeed()
        {
            fastSpeed = !fastSpeed;
            RefreshControlLabels();
        }

        public void AdvanceScroll(float deltaSeconds)
        {
            if (!gameObject.activeInHierarchy || scroll == null || scroll.content == null || scroll.viewport == null)
                return;
            if (paused || reachedEnd || GuiMotionPreferences.ReducedMotion)
                return;

            var maxOffset = Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height);
            if (maxOffset <= 1f)
            {
                reachedEnd = true;
                return;
            }

            var currentY = Mathf.Max(0f, scroll.content.anchoredPosition.y);
            var speed = fastSpeed ? FastScrollSpeed : NormalScrollSpeed;
            var nextY = Mathf.Min(maxOffset, currentY + Mathf.Max(0f, deltaSeconds) * speed);
            scrollOffset = nextY;
            scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, nextY);
            if (nextY >= maxOffset - 0.25f)
            {
                reachedEnd = true;
                RefreshControlLabels();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || !gameObject.activeInHierarchy) return;
            var manualScroll = Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f || Input.touchCount > 0;
            if (manualScroll && !paused)
            {
                // Yield auto-scroll cleanly when the player manually wheels or touch-drags through credits.
                scrollOffset = scroll != null && scroll.content != null ? scroll.content.anchoredPosition.y : scrollOffset;
                return;
            }
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            AdvanceScroll(dt);
        }

        private void RefreshControlLabels()
        {
            if (pauseLabelText != null)
                pauseLabelText.text = reachedEnd ? "重播" : (paused ? "继续" : "暂停");
            if (speedLabelText != null)
                speedLabelText.text = fastSpeed ? "加速 ×2" : "常速";
        }

        public static string BuildEndingEpigraph(string endingChoice, string tomoriOutcome)
        {
            string branch;
            switch (endingChoice)
            {
                case "keep-light":
                    branch = "留灯 · 终南雨未歇，炉火尚留温。";
                    break;
                case "old-aroma":
                    branch = "旧香 · 沿着未断的旧路，向长安深处寻去。";
                    break;
                case "quiet-light":
                    branch = "静灯 · 纸账合拢，行囊轻装向山外行去。";
                    break;
                default:
                    branch = "四日之后 · 终南茶舍的灯火依旧长明。";
                    break;
            }

            switch (tomoriOutcome)
            {
                case "partner":
                    return branch + "\n战甲成灰，归途有人并肩。";
                case "sheltered":
                    return branch + "\n后室小灯未灭，证词落纸有声。";
                case "fox":
                    return branch + "\n白布尚在竹篮，未归者仍在账页之间。";
                case "ashes":
                    return branch + "\n陈皮犹余半行，姓名俱已写实入册。";
                default:
                    return branch;
            }
        }
    }
}
