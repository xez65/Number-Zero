using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    public enum FormalGalleryFilter
    {
        All = 0,
        Videos = 1,
        Illustrations = 2,
    }

    /// <summary>
    /// Full-screen 640x360 (3x integer scaled) CG &amp; Cutscene gallery page with spoiler-safe locking
    /// and category tabs. Read-only: never modifies campaign snapshots or unlock flags.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalGalleryPage : MonoBehaviour
    {
        public const string ResourcePath = "UI/Production/FormalGalleryPage";
        public const string CardResourcePath = "UI/Production/FormalGalleryCard";

        private static readonly HashSet<string> LegacyCompatCueIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "film-epilogue-transition",
            "film-epilogue-rescued",
            "film-epilogue-missing",
            "film-04",
            "cg-rescued",
            "cg-missing",
        };

        public GameUITheme theme;
        public Text headingText;
        public Text progressText;
        public Text emptyHintText;
        public Button backButton;
        public Button tabAllButton;
        public Button tabVideosButton;
        public Button tabIllustrationsButton;
        public ScrollRect scroll;
        public RectTransform gridContent;
        public FormalGalleryCard cardTemplate;

        public event Action<CinematicCue> PreviewRequested;
        public event Action CloseRequested;

        private readonly List<FormalGalleryCard> activeCards = new List<FormalGalleryCard>();
        private readonly List<CinematicCue> catalogEntries = new List<CinematicCue>();
        private HashSet<string> unlockedSet = new HashSet<string>(StringComparer.Ordinal);
        private Day1Snapshot snapshotContext;
        private FormalGalleryFilter activeFilter = FormalGalleryFilter.All;
        private bool listenersBound;

        public FormalGalleryFilter ActiveFilter => activeFilter;
        public IReadOnlyList<FormalGalleryCard> DisplayedCards => activeCards;
        public int UnlockedCount { get; private set; }
        public int TotalCount { get; private set; }

        public bool Validate(out string error)
        {
            if (theme == null || theme.font == null)
            {
                error = "画廊鉴赏缺少正式主题或字体。";
                return false;
            }
            if (headingText == null || progressText == null || backButton == null ||
                tabAllButton == null || tabVideosButton == null || tabIllustrationsButton == null ||
                scroll == null || scroll.viewport == null || gridContent == null ||
                cardTemplate == null || !cardTemplate.Validate())
            {
                error = "画廊鉴赏缺少列表、页签或卡片预制体引用。";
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
            if (backButton != null) backButton.onClick.AddListener(() => CloseRequested?.Invoke());
            if (tabAllButton != null) tabAllButton.onClick.AddListener(() => SetFilter(FormalGalleryFilter.All));
            if (tabVideosButton != null) tabVideosButton.onClick.AddListener(() => SetFilter(FormalGalleryFilter.Videos));
            if (tabIllustrationsButton != null) tabIllustrationsButton.onClick.AddListener(() => SetFilter(FormalGalleryFilter.Illustrations));
            listenersBound = true;
        }

        public void Open(CinematicCatalog catalog, ISet<string> unlockedIds, Day1Snapshot snapshot, string backLabel = "返回")
        {
            BindListeners();
            var hintNode = transform.Find("GalleryHint");
            if (hintNode != null)
            {
                var hintText = hintNode.GetComponent<Text>();
                if (hintText != null)
                    hintText.text = MobileLayoutRuntime.IsMobileLayout ? "轻点已解锁条目全屏回看 · 返回键退出" : "点击已解锁条目全屏回看 · Esc 返回";
            }
            snapshotContext = snapshot;
            unlockedSet = unlockedIds != null
                ? new HashSet<string>(unlockedIds, StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);

            catalogEntries.Clear();
            if (catalog != null && catalog.cues != null)
            {
                for (var i = 0; i < catalog.cues.Length; i++)
                {
                    var cue = catalog.cues[i];
                    if (cue == null || string.IsNullOrWhiteSpace(cue.id)) continue;
                    var hasMedia = cue.video != null || cue.illustration != null;
                    if (!hasMedia) continue;
                    // Hide legacy compatibility slots unless the player has actually unlocked them in an older save.
                    if (LegacyCompatCueIds.Contains(cue.id) && !unlockedSet.Contains(cue.id))
                        continue;
                    catalogEntries.Add(cue);
                }
            }

            TotalCount = catalogEntries.Count;
            var unlocked = 0;
            for (var i = 0; i < catalogEntries.Count; i++)
            {
                if (unlockedSet.Contains(catalogEntries[i].id))
                    unlocked++;
            }
            UnlockedCount = unlocked;

            if (headingText != null)
            {
                headingText.text = "画廊鉴赏";
                headingText.fontSize = 13;
                headingText.alignment = TextAnchor.MiddleLeft;
                if (theme != null) headingText.color = theme.gold;
            }
            if (progressText != null)
            {
                progressText.text = "已解锁 " + UnlockedCount + " / " + TotalCount;
                if (theme != null) progressText.color = theme.neonCyan;
            }
            if (backButton != null)
            {
                var label = backButton.GetComponentInChildren<Text>(true);
                if (label != null) label.text = string.IsNullOrWhiteSpace(backLabel) ? "返回" : backLabel;
            }

            activeFilter = FormalGalleryFilter.All;
            gameObject.SetActive(true);
            RebuildGrid();
        }

        public void Close()
        {
            ClearCards();
            gameObject.SetActive(false);
        }

        public void SetFilter(FormalGalleryFilter filter)
        {
            if (activeFilter == filter && activeCards.Count > 0) return;
            activeFilter = filter;
            RebuildGrid();
        }

        private void RebuildGrid()
        {
            ClearCards();
            UpdateTabMarks();

            for (var i = 0; i < catalogEntries.Count; i++)
            {
                var cue = catalogEntries[i];
                var isVideo = cue.video != null;
                if (activeFilter == FormalGalleryFilter.Videos && !isVideo) continue;
                if (activeFilter == FormalGalleryFilter.Illustrations && isVideo) continue;

                var unlocked = unlockedSet.Contains(cue.id);
                var sprite = unlocked
                    ? (snapshotContext != null ? cue.ResolveIllustration(snapshotContext) : cue.illustration)
                    : null;
                var card = Instantiate(cardTemplate, gridContent, false);
                card.Present(cue.id, cue.title, isVideo, unlocked, sprite, theme, OnCardClicked);
                card.gameObject.SetActive(true);
                activeCards.Add(card);
            }

            if (emptyHintText != null)
            {
                emptyHintText.gameObject.SetActive(activeCards.Count == 0);
                emptyHintText.text = "当前分类暂无可浏览条目。";
            }

            if (gridContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(gridContent);
            if (scroll != null)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        private void OnCardClicked(string cueId)
        {
            if (!unlockedSet.Contains(cueId)) return;
            for (var i = 0; i < catalogEntries.Count; i++)
            {
                var cue = catalogEntries[i];
                if (string.Equals(cue.id, cueId, StringComparison.Ordinal))
                {
                    PreviewRequested?.Invoke(cue);
                    return;
                }
            }
        }

        private void UpdateTabMarks()
        {
            MarkTab(tabAllButton, activeFilter == FormalGalleryFilter.All);
            MarkTab(tabVideosButton, activeFilter == FormalGalleryFilter.Videos);
            MarkTab(tabIllustrationsButton, activeFilter == FormalGalleryFilter.Illustrations);
        }

        private void MarkTab(Button btn, bool active)
        {
            if (btn == null) return;
            var border = btn.GetComponentInChildren<FormalPixelBorder>(true);
            if (border != null) border.marked = active;
            var label = btn.GetComponentInChildren<Text>(true);
            if (label != null && theme != null)
                label.color = active ? theme.gold : theme.body;
        }

        private void ClearCards()
        {
            for (var i = 0; i < activeCards.Count; i++)
            {
                var card = activeCards[i];
                if (card != null)
                {
                    if (Application.isPlaying) Destroy(card.gameObject);
                    else DestroyImmediate(card.gameObject);
                }
            }
            activeCards.Clear();
        }
    }
}
