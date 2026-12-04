using System.Collections.Generic;
using NeonTeahouse.Flow;
using NeonTeahouse.UI.Production;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [SerializeField] private FormalArchivePage formalJournalPage, formalCabinetPage, formalRecapPage;
        private bool formalJournalPrepared, formalCabinetPrepared, formalRecapPrepared;
        private JournalScrollViewport formalJournalScrolling;
        private Text formalJournalSummaryText;
        public FormalArchivePage FormalJournalPage => formalJournalPage;
        public FormalArchivePage FormalCabinetPage => formalCabinetPage;
        public FormalArchivePage FormalRecapPage => formalRecapPage;
        private bool HasFormalJournal => formalJournalPage != null;
        private bool HasFormalCabinet => formalCabinetPage != null;
        private bool HasFormalRecap => formalRecapPage != null;

        private bool IsFormalArchiveTransform(Transform value) => value != null &&
            (formalJournalPage != null && value.IsChildOf(formalJournalPage.transform) ||
             formalCabinetPage != null && value.IsChildOf(formalCabinetPage.transform) ||
             formalRecapPage != null && value.IsChildOf(formalRecapPage.transform));

        // Explicit prefab installation; never load a Resources page into an older scene implicitly.
        public void RefreshFormalArchivePages()
        {
            if (backroomPanel == null || cabinetPanel == null || storyPanel == null) return;
            if (formalJournalPage == null) formalJournalPage = backroomPanel.GetComponentInChildren<FormalArchivePage>(true);
            if (formalCabinetPage == null) formalCabinetPage = cabinetPanel.GetComponentInChildren<FormalArchivePage>(true);
            if (formalRecapPage == null) formalRecapPage = storyPanel.GetComponentInChildren<FormalArchivePage>(true);
            // Imported pages add ReturnToBackroom and draft labels. Let that owner finish first.
            if (pageArt != null && !pageArtBuilt) return;
            if (formalJournalPage != null)
            {
                if (!formalJournalPrepared)
                {
                    PrepareArchiveRoot(formalJournalPage, backroomPanel, FormalArchivePageKind.Journal);
                    EnsureFormalJournalLabels();
                    formalJournalPage.Adopt("title", backroomPanel.transform.Find("JournalTitle"));
                    formalJournalPage.Adopt("save", saveJournalButton);
                    formalJournalPage.Adopt("cabinet", backroomCabinetButton);
                    formalJournalPage.Adopt("status", journalState); formalJournalPage.Adopt("count", journalCount);
                    formalJournalPage.Adopt("gate", gateButton);
                    formalJournalPage.AdoptNote(backroomPromptText);
                    formalJournalSummaryText = CreateText("JournalDaySummary", formalJournalPage.notesContent, LoadFont(), "", 12,
                        TextAnchor.UpperLeft, formalJournalPage.theme.body, Color.clear);
                    formalJournalSummaryText.raycastTarget = false;
                    formalJournalSummaryText.supportRichText = false;
                    formalJournalPage.AdoptNote(formalJournalSummaryText);
                    var notesScroll = formalJournalPage.notesContent.GetComponentInParent<ScrollRect>();
                    if (notesScroll != null)
                    {
                        notesScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
                        notesScroll.verticalScrollbarSpacing = 6;
                    }
                    formalJournalPage.AdoptNote(gateTitleText); formalJournalPage.AdoptNote(gateDescriptionText);
                    formalJournalPage.AdoptNote(journalArtImage);
                    formalJournalPage.SetContent((RectTransform)journalInput.transform);
                    formalJournalScrolling = formalJournalPage.scroll.GetComponent<JournalScrollViewport>() ?? formalJournalPage.scroll.gameObject.AddComponent<JournalScrollViewport>();
                    formalJournalScrolling.Bind(journalInput, formalJournalPage.scroll, formalJournalPage.theme);
                    formalJournalPrepared = true;
                }
                formalJournalPage.Adopt("back", backroomPanel.transform.Find("ReturnToBackroom"));
                formalJournalPage.Adopt("end", endNightButton);
                if (journalState != null) journalState.text = HasJournalDraftSession ? JournalDraftStatusText : IsWritingJournal ? "草稿" : "本夜手账已保存";
                if (journalCount != null) journalCount.text = (journalInput.text ?? "").Length + " 字";
                SetPageControlVisible(saveJournalButton, HasJournalDraftSession || IsWritingJournal);
                SetPageControlVisible(gateButton, !HasJournalDraftSession && !IsWritingJournal && lastGate != null);
                SetPageControlVisible(gateTitleText, !HasJournalDraftSession && !IsWritingJournal && lastGate != null);
                SetPageControlVisible(gateDescriptionText, !HasJournalDraftSession && !IsWritingJournal && lastGate != null);
                if (gateTitleText != null) gateTitleText.gameObject.SetActive(!HasJournalDraftSession && !IsWritingJournal && lastGate != null);
                if (gateDescriptionText != null) gateDescriptionText.gameObject.SetActive(!HasJournalDraftSession && !IsWritingJournal && lastGate != null);
                formalJournalPage.Find("gate").rect.gameObject.SetActive(!HasJournalDraftSession);
                formalJournalPage.Find("end").rect.gameObject.SetActive(HasJournalDraftSession);
                // Missing draft session is a supported older-scene mode; keep its original gate.
                HideLegacyArchiveChildren(backroomPanel, formalJournalPage);
                RefreshFormalJournalSummary();
                formalJournalScrolling.Refresh();
            }
            if (formalCabinetPage != null && !formalCabinetPrepared)
            {
                PrepareArchiveRoot(formalCabinetPage, cabinetPanel, FormalArchivePageKind.Cabinet);
                formalCabinetPage.Adopt("title", cabinetTitleText); formalCabinetPage.Adopt("summary", cabinetSummaryText);
                formalCabinetPage.Adopt("back", cabinetBackButton);
                formalCabinetPage.SetContent((RectTransform)cabinetCardRoot.transform);
                ConfigureArchiveList((RectTransform)cabinetCardRoot.transform);
                formalCabinetPrepared = true;
                HideLegacyArchiveChildren(cabinetPanel, formalCabinetPage);
            }
            if (formalRecapPage != null && !formalRecapPrepared)
            {
                PrepareArchiveRoot(formalRecapPage, storyPanel, FormalArchivePageKind.Recap);
                formalRecapPage.Adopt("title", storyTitleText); formalRecapPage.Adopt("back", storyBackButton);
                var old = storyRowRoot.GetComponent<ScrollRect>(); if (old != null) old.enabled = false;
                formalRecapPage.SetContent((RectTransform)storyRowRoot.transform);
                ConfigureArchiveList((RectTransform)storyRowRoot.transform);
                formalRecapPrepared = true;
                HideLegacyArchiveChildren(storyPanel, formalRecapPage);
            }
            RefreshFormalToolbarVisibility();
        }

        private void EnsureFormalJournalLabels()
        {
            if (journalState == null) journalState = CreateText("JournalState", backroomPanel.transform, LoadFont(), "", 12, TextAnchor.UpperLeft, Color.white, Color.clear);
            if (journalCount == null) journalCount = CreateText("JournalCount", backroomPanel.transform, LoadFont(), "", 12, TextAnchor.MiddleRight, Color.white, Color.clear);
        }

        private static void PrepareArchiveRoot(FormalArchivePage page, GameObject panel, FormalArchivePageKind kind)
        {
            if (page.kind != kind || !page.Validate(out _)) throw new System.InvalidOperationException("正式档案页面类型或引用不完整：" + panel.name);
            Stretch((RectTransform)panel.transform, 0, 0, 0, 0);
            var image = panel.GetComponent<Image>();
            if (image != null) { image.sprite = null; image.overrideSprite = null; image.type = Image.Type.Simple; image.color = page.theme.ink; }
            var rect = (RectTransform)page.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(640, 360); rect.localScale = Vector3.one * 3;
            page.gameObject.SetActive(true);
        }

        private static void HideLegacyArchiveChildren(GameObject panel, FormalArchivePage page)
        {
            foreach (Transform child in panel.transform) if (child != page.transform) child.gameObject.SetActive(false);
        }

        private static void ConfigureArchiveList(RectTransform content)
        {
            var layout = content.GetComponent<VerticalLayoutGroup>() ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 4); layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private void RefreshFormalJournalSummary()
        {
            if (formalJournalSummaryText == null) return;
            var state = backroomSnapshot;
            var content = lastContent;
            if (state == null || content == null)
            {
                formalJournalSummaryText.gameObject.SetActive(false);
                return;
            }
            var lines = new List<string>();
            if (content.customer != null && !string.IsNullOrEmpty(content.customer.name))
                lines.Add("今夜来客：" + content.customer.name);
            if (state.Observed && !string.IsNullOrEmpty(content.observation?.clue))
                lines.Add("所见：" + content.observation.clue);
            if (state.TodayRecipe != null && !string.IsNullOrEmpty(state.TodayRecipe.Name))
                lines.Add("奉茶：" + state.TodayRecipe.Name + "（" + state.TodayRecipe.Temperature + "℃ · " + state.TodayRecipe.SteepSeconds + " 秒）");
            formalJournalSummaryText.text = string.Join("\n", lines);
            formalJournalSummaryText.gameObject.SetActive(lines.Count > 0);
            formalJournalSummaryText.color = formalJournalPage.theme.neonCyan;
        }

        private bool BuildFormalCabinetCards(IReadOnlyList<RecipeCardViewData> cards)
        {
            RefreshFormalArchivePages();
            if (!formalCabinetPrepared) return false;
            if (cards != null) foreach (var card in cards)
            {
                if (card == null) continue;
                var entry = Instantiate(formalCabinetPage.entryTemplate, cabinetCardRoot.transform, false);
                var sprite = FindFormalCabinetSprite(card);
                entry.Present(card, sprite);
                entry.gameObject.SetActive(true); cabinetCards.Add(entry.gameObject);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)cabinetCardRoot.transform);
            formalCabinetPage.scroll.StopMovement(); formalCabinetPage.scroll.verticalNormalizedPosition = 1;
            return true;
        }

        private Sprite FindFormalCabinetSprite(RecipeCardViewData card)
        {
            if (card != null && card.Kind == Day1RecipeCardKind.Custom)
            {
                var ing = card.IngredientText ?? string.Empty;
                var key = ing.Contains("白茶") && ing.Contains("陈皮") ? "recipe-aged-white"
                    : ing.Contains("白茶") ? "recipe-osmanthus-white"
                    : ing.Contains("龙井") ? "recipe-mint-longjing"
                    : ing.Contains("乌龙") ? "recipe-osmanthus-oolong"
                    : ing.Contains("红茶") ? "recipe-honey-black" : null;
                if (!string.IsNullOrEmpty(key))
                {
                    var cup = Resources.Load<Sprite>("UI/Production/TeaArt/" + key);
                    if (cup != null) return cup;
                }
            }
            return FindCabinetSprite(card?.ImagePath);
        }

        private bool BuildFormalStoryRows(IReadOnlyList<Day1StoryRow> rows)
        {
            RefreshFormalArchivePages();
            if (!formalRecapPrepared) return false;
            if (rows != null) foreach (var row in rows)
            {
                if (row == null) continue;
                var entry = Instantiate(formalRecapPage.entryTemplate, storyRowRoot.transform, false);
                entry.Present(row); entry.gameObject.SetActive(true); storyRows.Add(entry.gameObject);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)storyRowRoot.transform);
            formalRecapPage.scroll.StopMovement(); formalRecapPage.scroll.verticalNormalizedPosition = 1;
            return true;
        }
    }
}
