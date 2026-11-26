using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.ToolTrials
{
    /// <summary>
    /// Isolated, real LoopScrollRect integration. Uses the authored forum records once each;
    /// neither the game's forum view nor its reply/save data is changed by this trial.
    /// </summary>
    public sealed class ForumLoopTrial : MonoBehaviour, LoopScrollPrefabSource, LoopScrollDataSource, LoopScrollSizeHelper
    {
        private sealed class Row
        {
            public string Id, Heading, Meta, Body;
            public StreetForumThread Thread;
        }

        private sealed class Cell
        {
            public RectTransform Rect;
            public LayoutElement Layout;
            public Button Button;
            public Text Heading, Meta, Body;
            public int Index;
            public bool HasBeenBound;
        }

        private static readonly Color Ink = new Color32(233, 222, 195, 255);
        private static readonly Color Gold = new Color32(212, 180, 119, 255);
        private static readonly Color Muted = new Color32(149, 171, 160, 255);
        private readonly Stack<GameObject> pool = new Stack<GameObject>();
        private readonly Dictionary<Transform, Cell> cells = new Dictionary<Transform, Cell>();
        private readonly List<Row> rows = new List<Row>();
        private readonly List<float> rowHeights = new List<float>();
        private readonly TextGenerator measurer = new TextGenerator();
        private RectTransform poolRoot, viewport, contentRoot;
        private LoopVerticalScrollRect scroll;
        private StreetForumContent authored;
        private StreetForumThread[] threads;
        private Font font;
        private Sprite cardSprite;
        private Text heading, statistics;
        private bool ready, refillPending;
        private float measuredWidth = -1;
        private int day;
        private int heldListIndex;
        private float heldListOffset;
        private int lastStatRows = -1, lastStatActive = -1, lastStatCreated = -1, lastStatReuse = -1;

        public event Action<StreetForumThread> ThreadSelected;
        public LoopVerticalScrollRect Scroll => scroll;
        public int CreatedCellCount { get; private set; }
        public int BindCount { get; private set; }
        public int ReuseCount { get; private set; }
        // LoopScrollRect keeps a small offscreen buffer. This is realized active cells, not a claim
        // that every active cell is inside the clipping rectangle.
        public int VisibleCellCount => contentRoot == null ? 0 : contentRoot.childCount;
        public int RealizedCellCount => VisibleCellCount;
        public int TotalCount => rows.Count;
        public int SourceThreadCount => threads == null ? 0 : threads.Length;
        public string SelectedThreadId { get; private set; }
        public bool ShowingReplies { get; private set; }
        public int FirstVisibleIndex => scroll == null || !ready || VisibleCellCount == 0 ? 0 : scroll.GetFirstItem(out _);
        public string[] RealizedIds => contentRoot == null ? Array.Empty<string>() :
            cells.Values.Where(x => x.Rect != null && x.Rect.parent == contentRoot && x.Rect.gameObject.activeSelf && x.Index >= 0 && x.Index < rows.Count)
                .OrderBy(x => x.Index).Select(x => rows[x.Index].Id).ToArray();

        public static ForumLoopTrial Create(RectTransform parent, Font font, StreetForumContent forum,
            Sprite cardSprite = null, int day = 4)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (forum == null) throw new ArgumentNullException(nameof(forum));
            var root = NewRect("ForumLoopTrial", parent);
            Stretch(root, 0, 0, 0, 0);
            var trial = root.gameObject.AddComponent<ForumLoopTrial>();
            trial.Initialize(font, forum, cardSprite, day);
            return trial;
        }

        private void Initialize(Font textFont, StreetForumContent forum, Sprite sprite, int visibleDay)
        {
            font = textFont;
            authored = forum;
            cardSprite = sprite;
            day = Mathf.Clamp(visibleDay, 1, 4);
            heading = Label("ForumTitle", transform, "街巷论坛", 30, Gold);
            Box(heading.rectTransform, 0, 0, 680, 42);
            var topButton = MakeButton("ScrollToStart", transform, "回到顶部", 22, ScrollToStart);
            Box(topButton.GetComponent<RectTransform>(), 0, 54, 190, 48);
            var endButton = MakeButton("ScrollToEnd", transform, "滚至末尾", 22, ScrollToEnd);
            Box(endButton.GetComponent<RectTransform>(), 204, 54, 190, 48);
            var backButton = MakeButton("ReturnToThreads", transform, "帖子列表", 22, ShowList);
            Box(backButton.GetComponent<RectTransform>(), 408, 54, 190, 48);

            poolRoot = NewRect("InactiveCellPool", transform);
            poolRoot.gameObject.SetActive(false);
            var scrollObject = NewRect("ForumLoopScrollRect", transform);
            scrollObject.gameObject.SetActive(false);
            Stretch(scrollObject, 0, 118, 0, 50);
            var scrollImage = scrollObject.gameObject.AddComponent<Image>();
            scrollImage.color = new Color32(17, 23, 31, 220);
            viewport = NewRect("Viewport", scrollObject);
            Stretch(viewport, 0, 0, 0, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hitArea = viewport.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            contentRoot = NewRect("Content", viewport);
            contentRoot.anchorMin = new Vector2(0, 1);
            contentRoot.anchorMax = new Vector2(1, 1);
            contentRoot.pivot = new Vector2(.5f, 1);
            contentRoot.anchoredPosition = Vector2.zero;
            contentRoot.sizeDelta = Vector2.zero;
            var layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.spacing = 12;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = scrollObject.gameObject.AddComponent<LoopVerticalScrollRect>();
            scroll.content = contentRoot;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = LoopScrollRectBase.MovementType.Clamped;
            scroll.scrollSensitivity = 38;
            scroll.inertia = true;
            scroll.prefabSource = this;
            scroll.dataSource = this;
            scroll.sizeHelper = this;
            scroll.onValueChanged.AddListener(_ => UpdateStatistics());
            scrollObject.gameObject.SetActive(true);
            statistics = Label("ForumPoolStatistics", transform, "", 20, Muted);
            statistics.rectTransform.anchorMin = new Vector2(0, 0);
            statistics.rectTransform.anchorMax = new Vector2(1, 0);
            statistics.rectTransform.pivot = new Vector2(.5f, 0);
            statistics.rectTransform.anchoredPosition = Vector2.zero;
            statistics.rectTransform.sizeDelta = new Vector2(0, 40);
            ready = true;
            ShowList();
        }

        private void OnEnable()
        {
            if (ready) refillPending = true;
        }

        private void OnDisable()
        {
            if (ready && !ShowingReplies && VisibleCellCount > 0 && scroll != null)
                heldListIndex = scroll.GetFirstItem(out heldListOffset);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (ready) refillPending = true;
        }

        private void LateUpdate()
        {
            if (!ready) return;
            var width = Mathf.Max(160, viewport.rect.width - 12);
            if (Mathf.Abs(measuredWidth - width) > .5f)
            {
                measuredWidth = width;
                MeasureRows();
                refillPending = true;
            }
            if (refillPending && viewport.rect.height > 0)
            {
                refillPending = false;
                Canvas.ForceUpdateCanvases();
                scroll.totalCount = rows.Count;
                scroll.RefillCells(ShowingReplies ? 0 : Mathf.Clamp(heldListIndex, 0, Mathf.Max(0, rows.Count - 1)),
                    ShowingReplies ? 0 : heldListOffset);
            }
            UpdateStatistics();
        }

        public void SetDay(int visibleDay)
        {
            day = Mathf.Clamp(visibleDay, 1, 4);
            heldListIndex = 0;
            heldListOffset = 0;
            ShowList();
        }

        public void ShowList()
        {
            if (!ready) return;
            ShowingReplies = false;
            threads = authored.VisibleThreads(day);
            rows.Clear();
            foreach (var thread in threads)
                rows.Add(new Row { Id = thread.id, Heading = thread.title,
                    Meta = thread.category + " · " + thread.author + " · " + thread.replies.Length + " 回复", Thread = thread });
            heading.text = "街巷论坛 · 第" + day + "夜";
            MeasureRows();
            refillPending = true;
        }

        public void ShowThread(int index)
        {
            if (threads == null || index < 0 || index >= threads.Length) throw new ArgumentOutOfRangeException(nameof(index));
            SelectedThreadId = threads[index].id;
            ThreadSelected?.Invoke(threads[index]);
        }

        /// <summary>Optional variable-height body/reply view, still using the same real loop implementation.</summary>
        public void ShowReplies(int threadIndex)
        {
            if (threads == null || threadIndex < 0 || threadIndex >= threads.Length) throw new ArgumentOutOfRangeException(nameof(threadIndex));
            if (!ShowingReplies && VisibleCellCount > 0) heldListIndex = scroll.GetFirstItem(out heldListOffset);
            var thread = threads[threadIndex];
            SelectedThreadId = thread.id;
            ShowingReplies = true;
            rows.Clear();
            rows.Add(new Row { Id = thread.id, Heading = thread.title,
                Meta = thread.author + " · 第" + thread.day + "日 " + thread.time, Body = thread.body });
            foreach (var reply in thread.replies)
                rows.Add(new Row { Id = reply.id, Heading = reply.author,
                    Meta = "第" + reply.day + "日 " + reply.time, Body = reply.body });
            heading.text = "主帖与回复 · " + thread.replies.Length + " 条讨论";
            MeasureRows();
            refillPending = true;
        }

        public void ScrollToStart()
        {
            if (!ready || rows.Count == 0 || !scroll.isActiveAndEnabled) return;
            heldListIndex = 0;
            heldListOffset = 0;
            scroll.StopMovement();
            scroll.RefillCells();
            UpdateStatistics();
        }

        public void ScrollToEnd()
        {
            if (!ready || rows.Count == 0 || !scroll.isActiveAndEnabled) return;
            scroll.StopMovement();
            scroll.RefillCellsFromEnd();
            UpdateStatistics();
        }

        private void MeasureRows()
        {
            rowHeights.Clear();
            var width = Mathf.Max(120, (measuredWidth > 0 ? measuredWidth : ((RectTransform)transform).rect.width - 12) - 40);
            foreach (var row in rows)
                rowHeights.Add(16 + Height(row.Heading, 28, width) + 8 + Height(row.Meta, 20, width) +
                    (string.IsNullOrEmpty(row.Body) ? 0 : 14 + Height(row.Body, 24, width)) + 18);
        }

        private float Height(string value, int size, float width)
        {
            var settings = new TextGenerationSettings { font = font, fontSize = size, lineSpacing = 1.2f,
                fontStyle = FontStyle.Normal, color = Color.white, textAnchor = TextAnchor.UpperLeft,
                horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow,
                generationExtents = new Vector2(width, 0), scaleFactor = 1,
                richText = false, resizeTextForBestFit = false, updateBounds = false };
            return Mathf.Ceil(Mathf.Max(size * 1.3f, measurer.GetPreferredHeight(value ?? "", settings)));
        }

        public GameObject GetObject(int index)
        {
            if (pool.Count > 0)
            {
                return pool.Pop();
            }
            var rect = NewRect("ForumCell:" + CreatedCellCount, poolRoot);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = cardSprite;
            image.type = cardSprite != null && cardSprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            image.color = cardSprite == null ? new Color32(34, 43, 48, 255) : Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.10f, 1.02f);
            colors.pressedColor = new Color(.82f, .87f, .82f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            var cell = new Cell { Rect = rect, Button = button, Layout = rect.gameObject.AddComponent<LayoutElement>(),
                Heading = Label("Heading", rect, "", 28, Ink), Meta = Label("Meta", rect, "", 20, Gold),
                Body = Label("Body", rect, "", 24, Ink) };
            cells.Add(rect, cell);
            CreatedCellCount++;
            rect.gameObject.SetActive(false);
            return rect.gameObject;
        }

        public void ReturnObject(Transform trans)
        {
            if (trans == null || !cells.TryGetValue(trans, out var cell)) return;
            cell.Button.onClick.RemoveAllListeners();
            trans.gameObject.SetActive(false);
            trans.SetParent(poolRoot, false);
            pool.Push(trans.gameObject);
        }

        public void ProvideData(Transform trans, int index)
        {
            if (index < 0 || index >= rows.Count) throw new ArgumentOutOfRangeException(nameof(index));
            var cell = cells[trans];
            var row = rows[index];
            if (cell.HasBeenBound) ReuseCount++;
            cell.HasBeenBound = true;
            cell.Index = index;
            BindCount++;
            var width = Mathf.Max(120, measuredWidth - 40);
            var headingHeight = Height(row.Heading, 28, width);
            var metaHeight = Height(row.Meta, 20, width);
            cell.Layout.preferredHeight = rowHeights[index];
            cell.Layout.minHeight = rowHeights[index];
            cell.Heading.text = row.Heading;
            cell.Meta.text = row.Meta;
            cell.Body.text = row.Body ?? "";
            Box(cell.Heading.rectTransform, 20, 16, width, headingHeight);
            Box(cell.Meta.rectTransform, 20, 24 + headingHeight, width, metaHeight);
            Box(cell.Body.rectTransform, 20, 38 + headingHeight + metaHeight, width,
                string.IsNullOrEmpty(row.Body) ? 0 : Height(row.Body, 24, width));
            cell.Body.gameObject.SetActive(!string.IsNullOrEmpty(row.Body));
            cell.Button.onClick.RemoveAllListeners();
            cell.Button.interactable = row.Thread != null;
            if (row.Thread != null)
                cell.Button.onClick.AddListener(() => { SelectedThreadId = row.Thread.id; ThreadSelected?.Invoke(row.Thread); });
        }

        public float GetItemsSize(int itemStart, int itemEnd)
        {
            float sum = 0;
            for (var i = Mathf.Max(0, itemStart); i < Mathf.Min(rowHeights.Count, itemEnd); i++) sum += rowHeights[i];
            return sum;
        }

        private void UpdateStatistics()
        {
            if (statistics == null) return;
            var active = RealizedCellCount;
            if (lastStatRows == rows.Count && lastStatActive == active && lastStatCreated == CreatedCellCount && lastStatReuse == ReuseCount) return;
            lastStatRows = rows.Count;
            lastStatActive = active;
            lastStatCreated = CreatedCellCount;
            lastStatReuse = ReuseCount;
            statistics.text = rows.Count + " 项 · 实例 " + active + " · 已创建 " + CreatedCellCount + " · 复用 " + ReuseCount + " 次";
        }

        private Button MakeButton(string name, Transform parent, string label, int size, Action action)
        {
            var rect = NewRect(name, parent);
            rect.gameObject.AddComponent<Image>().color = new Color32(46, 59, 60, 255);
            var button = rect.gameObject.AddComponent<Button>();
            var text = Label("Label", rect, label, size, Ink);
            text.alignment = TextAnchor.MiddleCenter;
            Stretch(text.rectTransform, 4, 4, 4, 4);
            button.onClick.AddListener(() => action());
            return button;
        }

        private Text Label(string name, Transform parent, string value, int size, Color color)
        {
            var rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.text = value;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.resizeTextForBestFit = false;
            text.lineSpacing = 1.2f;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Box(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
