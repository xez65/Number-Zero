using System;
using System.Collections.Generic;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Backroom playable workshop 2: "记忆证物" red-yarn deduction pinboard.
    /// Collects daytime observation, conversation, Front Hall hotspot discoveries, and decoded
    /// radio signals. Connecting the night's core conflict pair unlocks Taki's deduced insight
    /// and a secret tea-brewing hint.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BackroomDeductionBoard : MonoBehaviour
    {
        public sealed class ClueCard
        {
            public string Id;
            public string Title;
            public string SourceTag;
            public string Detail;
            public bool Unlocked;
            public RectTransform Rect;
            public FormalPixelBorder Border;
        }

        private const string ThemeResource = "UI/Production/GameUITheme";
        private const float BoardW = 500f;
        private const float BoardH = 194f;
        private const float CardDropDuration = 0.45f;

        private struct EdgePair
        {
            public ClueCard A;
            public ClueCard B;
            public bool Solved;
        }

        private GameObject root;
        private GameObject introCard;
        private Transform boardArea;
        private DeductionWireGraphic wireGraphic;
        private Text resultText, statusText, mysteryQuestionText;
        private Button closeButton, introDismissButton;
        private GameUITheme theme;

        private readonly List<ClueCard> cards = new List<ClueCard>();
        private readonly List<Vector2> cardBasePositions = new List<Vector2>();
        private readonly List<EdgePair> edgePairs = new List<EdgePair>();
        private readonly List<DeductionWireGraphic.WireEdge> edges = new List<DeductionWireGraphic.WireEdge>();
        private readonly List<Vector2> unlockedPinBuffer = new List<Vector2>(8);
        private int currentDay = 1;
        private bool active;
        private bool solved;
        private float cardDropTimer;
        private float animTime;
        private string selectedCardId;
        private string targetPairA, targetPairB, solutionInsight;

        private Action<int> solvedCallback;
        private Action closedCallback;
        private Action introDismissedCallback;

        public bool IsOpen => active;
        public bool IsSolved => solved;
        public bool IntroVisible => introCard != null && introCard.activeSelf;
        public int CardCount => cards.Count;
        public DeductionWireGraphic WireGraphic => wireGraphic;
        public Text MysteryQuestionText => mysteryQuestionText;
        public Text ResultText => resultText;
        public Text StatusText => statusText;
        public Button CloseButton => closeButton;
        public Button IntroDismissButton => introDismissButton;
        public string CorePairA => targetPairA;
        public string CorePairB => targetPairB;

        public static string MysteryQuestionForDay(int day)
        {
            switch (day)
            {
                case 2: return "今夜疑点：失忆的我，为何比驿使更熟悉数年前西市暗渠的旧路况？";
                case 3: return "今夜疑点：高松灯空白的十九天，是病症遗忘还是人为抹除？";
                case 4: return "今夜疑点：丹凤门那一夜，祥子究竟是放行者还是被外部接管？";
                default: return "今夜疑点：初次登门的素世，为何举止里夹着另一个人的习惯？";
            }
        }

        public void Open(int day, Day1Snapshot snapshot, bool alreadySolved, Action<int> onSolved, Action onClosed,
            bool showFirstTimeIntro = false, Action onIntroDismissed = null)
        {
            currentDay = Mathf.Clamp(day, 1, 4);
            solved = alreadySolved;
            solvedCallback = onSolved;
            closedCallback = onClosed;
            introDismissedCallback = onIntroDismissed;
            selectedCardId = null;
            edgePairs.Clear();
            edges.Clear();
            active = true;
            animTime = 0f;
            cardDropTimer = GuiMotionPreferences.ReducedMotion ? CardDropDuration : 0f;
            BuildIfNeeded();
            if (mysteryQuestionText != null) mysteryQuestionText.text = MysteryQuestionForDay(currentDay);
            PopulateCards(currentDay, snapshot);
            if (solved)
            {
                AddEdgeBetween(targetPairA, targetPairB, true);
                if (resultText != null) resultText.text = solutionInsight;
                if (statusText != null) statusText.text = "推论已成立 ★";
            }
            else
            {
                if (resultText != null) resultText.text = "对照顶部「今夜疑点」，依次点选两枚互相矛盾的证物连线；解开后同步记入密茶提示。";
                if (statusText != null) statusText.text = "等待连线";
            }
            if (introCard != null)
            {
                var show = showFirstTimeIntro && !solved;
                introCard.SetActive(show);
                if (boardArea != null) boardArea.gameObject.SetActive(!show);
                if (show) introCard.transform.SetAsLastSibling();
            }
            RefreshWires();
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void DismissIntro()
        {
            if (introCard == null || !introCard.activeSelf) return;
            introCard.SetActive(false);
            if (boardArea != null) boardArea.gameObject.SetActive(true);
            animTime = 0f;
            cardDropTimer = GuiMotionPreferences.ReducedMotion ? CardDropDuration : 0f;
            RefreshWires();
            var cb = introDismissedCallback;
            introDismissedCallback = null;
            cb?.Invoke();
        }

        public void Close()
        {
            if (!active) return;
            active = false;
            if (introCard != null) introCard.SetActive(false);
            if (root != null) root.SetActive(false);
            var cb = closedCallback;
            closedCallback = null;
            cb?.Invoke();
        }

        public bool SelectCard(string cardId)
        {
            DismissIntro();
            var card = cards.Find(c => c.Id == cardId);
            if (card == null || !card.Unlocked) return false;
            if (solved)
            {
                if (resultText != null) resultText.text = card.Title + "：" + card.Detail;
                return true;
            }
            if (string.IsNullOrEmpty(selectedCardId))
            {
                selectedCardId = cardId;
                HighlightSelection();
                if (resultText != null) resultText.text = "已选「" + card.Title + "」— 再点选另一枚与之直接矛盾的证物以连线。";
                RefreshWires();
                return true;
            }
            if (selectedCardId == cardId)
            {
                selectedCardId = null;
                HighlightSelection();
                RefreshWires();
                return true;
            }

            var first = selectedCardId;
            selectedCardId = null;
            var isMatch = (first == targetPairA && cardId == targetPairB) ||
                          (first == targetPairB && cardId == targetPairA);
            AddEdgeBetween(first, cardId, isMatch);
            if (isMatch)
            {
                solved = true;
                if (resultText != null) resultText.text = solutionInsight;
                if (statusText != null) statusText.text = "推论已成立 ★";
                solvedCallback?.Invoke(currentDay);
            }
            else
            {
                var hitOne = first == targetPairA || first == targetPairB ||
                             cardId == targetPairA || cardId == targetPairB;
                if (hitOne)
                {
                    if (resultText != null) resultText.text = "其中一枚已触及今晚核心！保留这个方向，再找另一条与它直接自相矛盾的证物。";
                    if (statusText != null) statusText.text = "命中其一 · 再寻矛盾";
                }
                else
                {
                    if (resultText != null) resultText.text = "这两枚线索偏外围。请对照顶部「今夜疑点」，找出『表面说辞』与『细节破绽』正面冲突的一对。";
                    if (statusText != null) statusText.text = "偏离核心 · 再试一次";
                }
            }
            HighlightSelection();
            RefreshWires();
            return isMatch;
        }

        private void AddEdgeBetween(string idA, string idB, bool isSolved)
        {
            var a = cards.Find(c => c.Id == idA);
            var b = cards.Find(c => c.Id == idB);
            if (a == null || b == null || a.Rect == null || b.Rect == null) return;
            edgePairs.Add(new EdgePair { A = a, B = b, Solved = isSolved });
            edges.Add(new DeductionWireGraphic.WireEdge
            {
                A = CardPinLocal(a.Rect),
                B = CardPinLocal(b.Rect),
                Solved = isSolved,
            });
        }

        private Vector2 CardPinLocal(RectTransform cardRect)
        {
            var center = cardRect.anchoredPosition + new Vector2(cardRect.sizeDelta.x * 0.5f, -6f);
            // Use explicit BoardArea dimensions so wire coordinates are exact even before first layout pass.
            return new Vector2(-BoardW * 0.5f + center.x, BoardH * 0.5f + center.y);
        }

        private void SyncEdgePositionsFromCards()
        {
            edges.Clear();
            for (var i = 0; i < edgePairs.Count; i++)
            {
                var pair = edgePairs[i];
                if (pair.A == null || pair.B == null || pair.A.Rect == null || pair.B.Rect == null) continue;
                edges.Add(new DeductionWireGraphic.WireEdge
                {
                    A = CardPinLocal(pair.A.Rect),
                    B = CardPinLocal(pair.B.Rect),
                    Solved = pair.Solved,
                });
            }
        }

        private void RefreshWires()
        {
            if (wireGraphic == null) return;
            var reduced = GuiMotionPreferences.ReducedMotion;
            CollectPinAndSelectionState(out var hasSelectedPin, out var selectedPin);
            var showPreview = ComputeLivePreview(hasSelectedPin, selectedPin, reduced, out var pA, out var pB);
            wireGraphic.SetEdges(edges, showPreview, pA, pB);
            wireGraphic.SetAnimationState(reduced ? 0f : animTime, unlockedPinBuffer, hasSelectedPin, selectedPin, solved);
        }

        private void PushWireAnimationFrame(bool edgesMoved)
        {
            if (wireGraphic == null) return;
            var reduced = GuiMotionPreferences.ReducedMotion;
            CollectPinAndSelectionState(out var hasSelectedPin, out var selectedPin);
            var showPreview = ComputeLivePreview(hasSelectedPin, selectedPin, reduced, out var pA, out var pB);
            if (edgesMoved)
            {
                SyncEdgePositionsFromCards();
                wireGraphic.SetEdges(edges, showPreview, pA, pB);
            }
            else
            {
                wireGraphic.SetPreview(showPreview, pA, pB);
            }
            wireGraphic.SetAnimationState(reduced ? 0f : animTime, unlockedPinBuffer, hasSelectedPin, selectedPin, solved);
        }

        private void CollectPinAndSelectionState(out bool hasSelectedPin, out Vector2 selectedPin)
        {
            unlockedPinBuffer.Clear();
            hasSelectedPin = false;
            selectedPin = Vector2.zero;
            for (var i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                if (!c.Unlocked || c.Rect == null) continue;
                var pin = CardPinLocal(c.Rect);
                unlockedPinBuffer.Add(pin);
                if (!solved && !string.IsNullOrEmpty(selectedCardId) && c.Id == selectedCardId)
                {
                    hasSelectedPin = true;
                    selectedPin = pin;
                }
            }
        }

        private bool ComputeLivePreview(bool hasSelectedPin, Vector2 selectedPin, bool reduced, out Vector2 pA, out Vector2 pB)
        {
            pA = selectedPin;
            pB = selectedPin;
            if (!hasSelectedPin || solved) return false;

            const float margin = 6f;
            var minX = -BoardW * 0.5f + margin;
            var maxX = BoardW * 0.5f - margin;
            var minY = -BoardH * 0.5f + margin;
            var maxY = BoardH * 0.5f - margin;

            var boardRect = boardArea as RectTransform;
            if (boardRect != null)
            {
                var canvas = boardRect.GetComponentInParent<Canvas>();
                if (canvas != null && canvas.rootCanvas != null) canvas = canvas.rootCanvas;
                Camera cam = null;
                if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    cam = canvas.worldCamera;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, (Vector2)Input.mousePosition, cam, out var boardLocal))
                {
                    var r = boardRect.rect;
                    if (r.width > 1f && r.height > 1f && r.Contains(boardLocal))
                    {
                        var wireLocal = new Vector2(
                            Mathf.Clamp(-BoardW * 0.5f + boardLocal.x, minX, maxX),
                            Mathf.Clamp(BoardH * 0.5f + boardLocal.y, minY, maxY));
                        if (Vector2.Distance(selectedPin, wireLocal) < 5f)
                            return false;
                        pB = wireLocal;
                        return true;
                    }
                }
            }

            // Pointer is outside the board: show a short gentle beckoning dashed stub into open header/gap space.
            var inwardDir = selectedPin.x <= 1f ? 1f : -1f;
            var stubLen = reduced ? 24f : (26f + Mathf.Sin(animTime * 2.5f) * 3.5f);
            var stubDip = reduced ? -1.5f : (-1.5f + Mathf.Sin(animTime * 1.85f) * 2.2f);
            pB = new Vector2(
                Mathf.Clamp(selectedPin.x + inwardDir * stubLen, minX, maxX),
                Mathf.Clamp(selectedPin.y + stubDip, minY, maxY));
            return true;
        }

        private void HighlightSelection()
        {
            for (var i = 0; i < cards.Count; i++)
            {
                if (cards[i].Border != null)
                    cards[i].Border.marked = cards[i].Id == selectedCardId ||
                        (solved && (cards[i].Id == targetPairA || cards[i].Id == targetPairB));
            }
        }

        private void PopulateCards(int day, Day1Snapshot snapshot)
        {
            for (var i = 0; i < cards.Count; i++)
            {
                if (cards[i].Rect != null) Destroy(cards[i].Rect.gameObject);
            }
            cards.Clear();
            cardBasePositions.Clear();

            var hotspotCount = 0;
            if (snapshot != null && snapshot.discoveredHotspotClues != null)
                foreach (var c in snapshot.discoveredHotspotClues)
                    if (c.StartsWith("day" + day + ".", StringComparison.Ordinal)) hotspotCount++;
            var radioDecoded = snapshot != null && snapshot.decodedRadioDays != null && snapshot.decodedRadioDays.Contains(day);

            var defs = DefinitionsForDay(day, hotspotCount > 0, radioDecoded, out targetPairA, out targetPairB, out solutionInsight);
            var font = theme != null && theme.font != null ? theme.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            float[] xs = { 12f, 178f, 344f, 12f, 178f, 344f };
            float[] ys = { 14f, 22f, 14f, 108f, 114f, 108f };

            for (var i = 0; i < defs.Length && i < 6; i++)
            {
                var d = defs[i];
                var go = new GameObject("ClueCard_" + d.id, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(boardArea, false);
                var r = (RectTransform)go.transform;
                TopLeft(r, xs[i], ys[i], 144f, 76f);
                var img = go.GetComponent<Image>();
                img.color = d.unlocked ? new Color32(42, 34, 38, 245) : new Color32(26, 22, 28, 170);
                var btn = go.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.interactable = d.unlocked;

                var borderGo = new GameObject("Border", typeof(RectTransform), typeof(FormalPixelBorder));
                borderGo.transform.SetParent(go.transform, false);
                Stretch((RectTransform)borderGo.transform);
                var border = borderGo.GetComponent<FormalPixelBorder>();
                border.theme = theme;
                border.tier = d.unlocked ? FormalButtonTier.Secondary : FormalButtonTier.UtilityChip;
                border.raycastTarget = false;

                var tag = CreateLabel("Tag", go.transform, font, d.unlocked ? d.source : "未解锁", 12, 8f, 6f, 128f, 14f,
                    d.unlocked ? new Color32(99, 199, 193, 255) : new Color32(140, 130, 126, 200));
                var title = CreateLabel("Title", go.transform, font, d.title, 12, 8f, 22f, 128f, 16f,
                    d.unlocked ? new Color32(230, 168, 86, 255) : new Color32(140, 130, 126, 200));
                var body = CreateLabel("Body", go.transform, font, d.unlocked ? d.detail : "继续观察前堂或破译暗频以解锁。", 12, 8f, 40f, 128f, 30f,
                    d.unlocked ? new Color32(242, 234, 224, 255) : new Color32(126, 118, 116, 180));
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                body.verticalOverflow = VerticalWrapMode.Truncate;

                var cardId = d.id;
                btn.onClick.AddListener(() => SelectCard(cardId));
                cards.Add(new ClueCard { Id = d.id, Title = d.title, SourceTag = d.source, Detail = d.detail, Unlocked = d.unlocked, Rect = r, Border = border });
                cardBasePositions.Add(r.anchoredPosition);
            }
            if (wireGraphic != null) wireGraphic.transform.SetAsLastSibling();
        }

        private struct ClueDef
        {
            public string id, source, title, detail;
            public bool unlocked;
        }

        private static ClueDef[] DefinitionsForDay(int day, bool hasHotspot, bool hasRadio,
            out string coreA, out string coreB, out string insight)
        {
            switch (day)
            {
                case 2:
                    coreA = "d2_map"; coreB = "d2_route";
                    insight = "推论成立：你对西市旧暗渠的熟悉超出新店主身份。密茶线索：乐奈偏爱微甜温饮（80°C 轻浸）。";
                    return new[]
                    {
                        new ClueDef { id="d2_map", source="交谈", title="封闭的维护槽", detail="你脱口指出数年前的积水旧路况。", unlocked=true },
                        new ClueDef { id="d2_route", source="观察", title="西市急件单", detail="如今早铺平通车，你的记忆却停在当夜。", unlocked=true },
                        new ClueDef { id="d2_knot", source="交谈", title="母亲的护身结", detail="缺掉的记忆像他人的事，手却记得温暖。", unlocked=true },
                        new ClueDef { id="d2_spot", source="前堂", title="湿泥与报时脉", detail="暗渠湿泥与塔影单向频同步出现。", unlocked=hasHotspot },
                        new ClueDef { id="d2_radio", source="暗频", title="94.6 MHz 口讯", detail="驿站证实：正门封锁，单向只听不回。", unlocked=hasRadio },
                    };
                case 3:
                    coreA = "d3_box"; coreB = "d3_note";
                    insight = "推论成立：十九日空白并非遗忘，而是清醒时自己留下的警讯。密茶线索：灯偏好稳火陈皮（中温慢浸）。";
                    return new[]
                    {
                        new ClueDef { id="d3_box", source="观察", title="空茶盒刻痕", detail="布下写着『不是医院，立刻离开』。", unlocked=true },
                        new ClueDef { id="d3_note", source="交谈", title="笔顺与顿笔", detail="字迹完全吻合高松灯本人习惯。", unlocked=true },
                        new ClueDef { id="d3_med", source="交谈", title="术后注药记录", detail="流程虽合规，她却遭机构追查。", unlocked=true },
                        new ClueDef { id="d3_spot", source="前堂", title="冷药气息", detail="门灯旁浮着诊室消毒的冷气。", unlocked=hasHotspot },
                        new ClueDef { id="d3_radio", source="暗频", title="105.2 MHz 残波", detail="校忆批号已被内部调换封存。", unlocked=hasRadio },
                    };
                case 4:
                    coreA = "d4_sig"; coreB = "d4_ext";
                    insight = "推论成立：放行签章属祥子，但落闸命令源自外接通道。密茶线索：坦诚与余温胜过苦烈压制。";
                    return new[]
                    {
                        new ClueDef { id="d4_sig", source="观察", title="祥子的签章", detail="丹凤门外层节点确以她名义开启。", unlocked=true },
                        new ClueDef { id="d4_ext", source="交谈", title="外接通道号", detail="前半段密钥由外部强制写入。", unlocked=true },
                        new ClueDef { id="d4_gap", source="交谈", title="未动的数分钟", detail="恢复意识后她先挪开了眼神。", unlocked=true },
                        new ClueDef { id="d4_spot", source="前堂", title="第四只茶盏", detail="台面空位始终留给未归的人。", unlocked=hasHotspot },
                        new ClueDef { id="d4_radio", source="暗频", title="98.0 MHz 脉冲", detail="0x7A2F 证实外部接管晚于放行。", unlocked=hasRadio },
                    };
                default:
                    coreA = "d1_margin"; coreB = "d1_tone";
                    insight = "推论成立：素世的记忆混入了千早爱音的习惯与旧手账残边。密茶线索：清甜淡香的温热白茶（约 78°C）。";
                    return new[]
                    {
                        new ClueDef { id="d1_margin", source="观察", title="手账废边", detail="指腹按得发白，却口称无用废边。", unlocked=true },
                        new ClueDef { id="d1_tone", source="交谈", title="陌生的口吻", detail="『老身戒甜』与『杯子敲醒』交替出现。", unlocked=true },
                        new ClueDef { id="d1_wind", source="观察", title="双份雁塔记忆", detail="风起与无风同时留在她脑海里。", unlocked=true },
                        new ClueDef { id="d1_spot", source="前堂", title="案头旧信物", detail="薄了一层的内衬专为折进怀里。", unlocked=hasHotspot },
                        new ClueDef { id="d1_radio", source="暗频", title="101.8 MHz 密报", detail="藏本院离线库仍封存双份异文。", unlocked=hasRadio },
                    };
            }
        }

        private void BuildIfNeeded()
        {
            if (root != null) return;
            theme = Resources.Load<GameUITheme>(ThemeResource);
            var font = theme != null && theme.font != null ? theme.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            root = new GameObject("BackroomDeductionModal", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(transform, false);
            var rr = (RectTransform)root.transform;
            rr.anchorMin = new Vector2(0f, 1f); rr.anchorMax = new Vector2(0f, 1f); rr.pivot = new Vector2(0f, 1f);
            rr.anchoredPosition = Vector2.zero; rr.sizeDelta = new Vector2(640f, 360f);
            rr.localScale = Vector3.one * 3f;
            root.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.05f, 0.90f);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            TopLeft((RectTransform)panel.transform, 60f, 25f, 520f, 310f);
            panel.GetComponent<Image>().color = new Color32(20, 18, 24, 255);
            AddBorder(panel.transform, FormalButtonTier.Secondary);

            CreateLabel("Title", panel.transform, font, "记忆证物 · 红线推理板", 13, 14f, 8f, 260f, 18f,
                theme != null ? (Color)theme.gold : new Color32(230, 168, 86, 255));
            statusText = CreateLabel("Status", panel.transform, font, "等待连线", 12, 260f, 9f, 170f, 16f,
                new Color32(99, 199, 193, 255));
            statusText.alignment = TextAnchor.MiddleRight;

            closeButton = CreateButton("CloseDeduction", panel.transform, font, "返回后室", 438f, 6f, 68f, 22f);
            closeButton.onClick.AddListener(Close);

            // Dedicated "Tonight's Core Mystery" header strip
            var mysteryBg = new GameObject("MysteryStrip", typeof(RectTransform), typeof(Image));
            mysteryBg.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)mysteryBg.transform, 10f, 32f, 500f, 22f);
            mysteryBg.GetComponent<Image>().color = new Color32(34, 26, 24, 255);
            AddBorder(mysteryBg.transform, FormalButtonTier.UtilityChip);
            mysteryQuestionText = CreateLabel("MysteryQuestion", mysteryBg.transform, font, "", 12, 8f, 2f, 484f, 18f,
                new Color32(255, 222, 132, 255));

            var board = new GameObject("BoardArea", typeof(RectTransform), typeof(Image));
            board.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)board.transform, 10f, 58f, 500f, 194f);
            board.GetComponent<Image>().color = new Color32(26, 20, 22, 255);
            AddBorder(board.transform, FormalButtonTier.UtilityChip);
            boardArea = board.transform;

            var wireGo = new GameObject("RedYarnWires", typeof(RectTransform), typeof(CanvasRenderer), typeof(DeductionWireGraphic));
            wireGo.transform.SetParent(board.transform, false);
            Stretch((RectTransform)wireGo.transform);
            wireGraphic = wireGo.GetComponent<DeductionWireGraphic>();

            var resultBox = new GameObject("ResultBox", typeof(RectTransform), typeof(Image));
            resultBox.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)resultBox.transform, 10f, 256f, 500f, 44f);
            resultBox.GetComponent<Image>().color = new Color32(28, 24, 30, 255);
            AddBorder(resultBox.transform, FormalButtonTier.UtilityChip);
            resultText = CreateLabel("ResultText", resultBox.transform, font, "", 12, 10f, 5f, 480f, 34f,
                theme != null ? (Color)theme.body : new Color32(242, 234, 224, 255));
            resultText.horizontalOverflow = HorizontalWrapMode.Wrap;
            resultText.verticalOverflow = VerticalWrapMode.Truncate;

            // First-time guided scenario card explaining deduction goal & thinking method
            introCard = new GameObject("DeductionIntroCard", typeof(RectTransform), typeof(Image));
            introCard.transform.SetParent(panel.transform, false);
            TopLeft((RectTransform)introCard.transform, 54f, 56f, 412f, 198f);
            introCard.GetComponent<Image>().color = new Color32(18, 16, 22, 255);
            AddBorder(introCard.transform, FormalButtonTier.PrimaryCta);
            CreateLabel("IntroTitle", introCard.transform, font, "记忆证物 · 红线推演引导", 13, 18f, 14f, 376f, 20f,
                new Color32(230, 168, 86, 255));
            var introBody = CreateLabel("IntroBody", introCard.transform, font,
                "常辉档案只留一套『唯一正本』，破绽藏在观察、交谈、前堂器物与深夜暗频里。\n\n" +
                "1. 先读板顶「今夜疑点」；\n" +
                "2. 点选两枚互相矛盾的证物连线，还原真相并解锁密茶线索。",
                12, 18f, 44f, 376f, 98f, new Color32(242, 234, 224, 255));
            introBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            introBody.verticalOverflow = VerticalWrapMode.Truncate;
            introDismissButton = CreateButton("StartDeductionButton", introCard.transform, font, "开始红线推演", 136f, 154f, 140f, 28f);
            introDismissButton.onClick.AddListener(DismissIntro);
            introCard.SetActive(false);

            root.SetActive(false);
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
            if (IntroVisible) return;

            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            var reduced = GuiMotionPreferences.ReducedMotion;
            var cardsMoved = false;

            if (cardDropTimer < CardDropDuration)
            {
                if (reduced)
                {
                    cardDropTimer = CardDropDuration;
                    for (var i = 0; i < cards.Count && i < cardBasePositions.Count; i++)
                    {
                        if (cards[i].Rect != null) cards[i].Rect.anchoredPosition = cardBasePositions[i];
                    }
                    cardsMoved = true;
                }
                else
                {
                    cardDropTimer = Mathf.Min(CardDropDuration, cardDropTimer + dt);
                    for (var i = 0; i < cards.Count && i < cardBasePositions.Count; i++)
                    {
                        if (cards[i].Rect == null) continue;
                        var localT = Mathf.Clamp01((cardDropTimer - i * 0.04f) / 0.25f);
                        var eased = 1f - (1f - localT) * (1f - localT);
                        cards[i].Rect.anchoredPosition = cardBasePositions[i] + new Vector2(0f, (1f - eased) * 8f);
                    }
                    cardsMoved = true;
                }
            }

            if (!reduced)
                animTime += dt;

            PushWireAnimationFrame(cardsMoved && edgePairs.Count > 0);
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
    }
}
