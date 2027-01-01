using System;
using NeonTeahouse.UI.Production;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [SerializeField] private FormalBackroomPage formalBackroomPage, formalPhonePage, formalNightPage;
        private bool formalBackroomBound, formalPhoneBound, formalNightBound;
        private string formalMonologue;
        private bool formalPhoneWasEditing;
        private float formalPhonePositionBeforeEditing = 1;
        private string formalPhoneEditingThread;
        public FormalBackroomPage FormalRoomPage => formalBackroomPage;
        public FormalBackroomPage FormalPhonePage => formalPhonePage;
        public FormalBackroomPage FormalNightPage => formalNightPage;
        internal bool FormalBackroomOwnsNavigation =>
            formalBackroomBound && backroomHubPanel != null && backroomHubPanel.activeInHierarchy ||
            formalNightBound && nightTeahousePanel != null && nightTeahousePanel.activeInHierarchy;
        private bool HasFormalPhone => formalPhoneBound && formalPhonePage != null;
        private bool HasInstalledFormalBackroom => formalBackroomPage != null ||
            Array.Exists(GetComponentsInChildren<FormalBackroomPage>(true), page => page.kind == FormalBackroomPageKind.Room);

        private bool IsFormalBackroomTransform(Transform target) => target != null &&
            (formalBackroomBound && backroomHubPanel != null && target == backroomHubPanel.transform ||
             formalNightBound && nightTeahousePanel != null && target == nightTeahousePanel.transform ||
             formalBackroomPage != null && target.IsChildOf(formalBackroomPage.transform) ||
             formalPhonePage != null && target.IsChildOf(formalPhonePage.transform) ||
             formalNightPage != null && target.IsChildOf(formalNightPage.transform));

        public void RefreshFormalBackroomPages()
        {
            if (backroomHubPanel == null) return;
            // Only explicitly installed scene instances are adopted; Resources alone never migrate a scene.
            if (formalBackroomPage == null || formalPhonePage == null || formalNightPage == null)
                foreach (var page in GetComponentsInChildren<FormalBackroomPage>(true))
                {
                    if (page.kind == FormalBackroomPageKind.Room) formalBackroomPage = page;
                    else if (page.kind == FormalBackroomPageKind.Phone) formalPhonePage = page;
                    else if (page.kind == FormalBackroomPageKind.NightTeahouse) formalNightPage = page;
                }
            if (formalBackroomPage != null && !formalBackroomBound)
            {
                PrepareFormalBackroomRoot(formalBackroomPage, backroomHubPanel);
                foreach (var id in new[] { "heading", "chapter", "monologueSpeaker", "monologue", "journal", "cabinet", "backlog", "settings", "back", "phoneEntry" })
                    formalBackroomPage.Adopt(id, backroomNodes[id]);
                formalBackroomPage.Adopt("next", backroomNextButton);
                formalBackroomPage.Adopt("menu", backroomHubPanel.transform.Find("BackroomMenu"));
                var save = CreateButton("BackroomSave", formalBackroomPage.transform, formalBackroomPage.theme.font, "保存", 12);
                var restart = CreateButton("BackroomRestart", formalBackroomPage.transform, formalBackroomPage.theme.font, "重新开始", 12);
                formalBackroomPage.Adopt("save", save); formalBackroomPage.Adopt("restart", restart);
                BindHub(save, () => ManualSaveRequested?.Invoke());
                BindHub(restart, () => ResetRequested?.Invoke());
                HubText("heading").text = "后室"; HubText("monologueSpeaker").text = "椎名立希";
                SetButtonLabel(HubButton("journal"), "手账"); SetButtonLabel(HubButton("cabinet"), "茶柜");
                SetButtonLabel(HubButton("backlog"), "剧情回顾"); SetButtonLabel(HubButton("back"), "去前堂看看");
                var oldScene = backroomHubPanel.GetComponent<BackroomScenePresenter>();
                if (oldScene != null) oldScene.enabled = false;
                foreach (var id in new[] { "background", "sceneShade", "roomScene", "roomWindow", "roomShelf", "roomDesk", "roomLamp", "roomSteam", "roomCup", "roomCaption", "monologuePanel", "subtitle", "footer", "actorSlot", "phoneRest", "phoneOpenHint" })
                    HideBackroomDecoration(id);
                var roomBgTransform = formalBackroomPage.transform.Find("Background");
                if (roomBgTransform != null)
                {
                    var roomBgImage = roomBgTransform.GetComponent<Image>();
                    var hubSprite = Resources.Load<Sprite>(FormalBackroomAmbientLoop.HubBackgroundResource);
                    if (roomBgImage != null && hubSprite != null) roomBgImage.sprite = hubSprite;
                }
                FormalBackroomAmbientLoop.Attach(formalBackroomPage);
                formalBackroomBound = true;
                EnsureBackroomWorkshopButtons();
            }
            if (formalPhonePage != null && !formalPhoneBound && forumComposer != null)
            {
                EnsurePhoneTransitionRoot();
                PrepareFormalBackroomRoot(formalPhonePage, phoneTransitionRoot);
                foreach (var id in new[] { "phoneStatus", "phoneTitle", "phoneHomeHeading", "phoneMessages", "phoneForum", "phoneNotes", "phoneBack", "phoneHome", "phoneClose" })
                    formalPhonePage.Adopt(id, backroomNodes[id]);
                formalPhonePage.Adopt("phoneFeed", backroomNodes["phoneFeed"], false);
                formalPhonePage.phoneScrollbar.transform.SetParent(backroomNodes["phoneFeed"], false);
                phoneScroll.verticalScrollbar = formalPhonePage.phoneScrollbar;
                phoneScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                formalPhonePage.Adopt("replyBar", forumReplyBar.transform, false);
                formalPhonePage.Adopt("composer", forumComposer.transform, false);
                LayoutFormalComposerControls();
                FormalBackroomPage.PlainImage(phoneScroll.viewport.GetComponent<Image>(), formalPhonePage.theme.panel);
                foreach (var id in new[] { "phoneFrame", "phoneScreen", "phoneRest", "phoneHomePanel", "phoneHomeHint", "phoneOpenHint" })
                    HideBackroomDecoration(id);
                HubText("phoneHomeHeading").text = "翻看今晚的记录";
                formalPhoneBound = true;
                ApplyFormalForumLayout(ForumThreadId != null && phoneOpen);
                ReflowFormalPhoneRows();
            }
            if (formalNightPage != null && !formalNightBound && nightTeahousePanel != null)
            {
                PrepareFormalBackroomRoot(formalNightPage, nightTeahousePanel);
                var oldPlate = nightTeahousePanel.transform.Find("NightTeahouseReading");
                formalNightPage.Adopt("note", oldPlate?.Find("NightTeahouseNote"));
                formalNightPage.Adopt("return", nightTeahouseReturnButton);
                for (var i = 0; i < nightTeahousePanel.transform.childCount; i++)
                {
                    var child = nightTeahousePanel.transform.GetChild(i);
                    if (child != formalNightPage.transform) child.gameObject.SetActive(false);
                }
                var nightBg = formalNightPage.transform.Find("Background")?.GetComponent<Image>();
                if (nightBg != null) nightBg.color = new Color(0.56f, 0.64f, 0.78f, 1f);
                formalNightBound = true;
            }
            RefreshFormalBackroomText();
        }

        private static void PrepareFormalBackroomRoot(FormalBackroomPage page, GameObject owner)
        {
            if (!page.Validate(out var reason)) throw new InvalidOperationException(reason);
            page.transform.SetParent(owner.transform, false);
            var rect = (RectTransform)page.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(640, 360); rect.localScale = Vector3.one * 3;
            page.gameObject.SetActive(true);
            if (page.kind != FormalBackroomPageKind.Phone)
                FormalBackroomPage.PlainImage(owner.GetComponent<Image>(), page.theme.ink);
            page.transform.SetAsFirstSibling();
        }

        private void HideBackroomDecoration(string id)
        {
            if (!backroomNodes.TryGetValue(id, out var node)) return;
            // RefreshPhone may toggle the old root; disabled graphics remain harmless.
            foreach (var graphic in node.GetComponentsInChildren<Graphic>(true)) { graphic.enabled = false; graphic.raycastTarget = false; }
            node.gameObject.SetActive(false);
        }

        private void RefreshFormalBackroomText()
        {
            if (!formalBackroomBound) return;
            var text = HubText("monologue");
            text.fontSize = formalBackroomPage.theme.bodySize;
            if (formalMonologue == text.text) return;
            formalMonologue = text.text;
            formalBackroomPage.RefreshMonologue(text);
            formalBackroomPage.monologueScroll.verticalNormalizedPosition = 1;
        }

        private void LayoutFormalComposerControls()
        {
            var page = formalPhonePage;
            TransferFormalPhoneSlots(page.Find("replyBar").rect, forumReplyBar.transform);
            TransferFormalPhoneSlots(page.Find("composer").rect, forumComposer.transform);
            FormalBackroomPage.PlainImage(forumReplyBar.GetComponent<Image>(), page.theme.ElevatedSurfaceColor);
            FormalBackroomPage.PlainImage(forumComposer.GetComponent<Image>(), page.theme.ElevatedSurfaceColor);
            EnsurePhoneDockDivider(forumReplyBar.transform, page.theme);
            EnsurePhoneDockDivider(forumComposer.transform, page.theme);
            foreach (var id in new[] { "ForumReplyBarStatus", "ForumCompose" })
                AdoptFormalPhoneChild(id, forumReplyBar.transform.Find(id));
            var replyBarStatus = forumReplyBarStatus;
            if (replyBarStatus != null)
            {
                FormalBackroomPage.Inset(replyBarStatus.rectTransform, 8, 2);
                replyBarStatus.color = page.theme.neonCyan;
            }
            foreach (var id in new[] { "ForumComposerHeading", "ForumReplyInput", "ForumReplyCounter", "ForumReplyStatus", "ForumReplyCancel", "ForumReplySend" })
                AdoptFormalPhoneChild(id, forumComposer.transform.Find(id));
            var composerHeading = forumComposer.transform.Find("ForumComposerHeading")?.GetComponent<Text>();
            if (composerHeading != null) composerHeading.color = page.theme.neonCyan;
            forumReplyInput.lineType = InputField.LineType.MultiLineNewline;
        }

        private static void EnsurePhoneDockDivider(Transform dock, GameUITheme theme)
        {
            if (dock == null || theme == null) return;
            var line = dock.Find("FormalDockDivider") as RectTransform;
            if (line == null)
            {
                var node = new GameObject("FormalDockDivider", typeof(RectTransform), typeof(Image));
                node.transform.SetParent(dock, false);
                line = (RectTransform)node.transform;
                line.anchorMin = new Vector2(0f, 1f);
                line.anchorMax = new Vector2(1f, 1f);
                line.pivot = new Vector2(0.5f, 1f);
                line.anchoredPosition = Vector2.zero;
                line.sizeDelta = new Vector2(0f, 1f);
            }
            var img = line.GetComponent<Image>();
            if (img != null)
            {
                var cyan = theme.neonCyan;
                img.sprite = null;
                img.overrideSprite = null;
                img.color = new Color(cyan.r, cyan.g, cyan.b, 0.72f);
                img.raycastTarget = false;
            }
            line.SetAsLastSibling();
        }

        private static void TransferFormalPhoneSlots(RectTransform template, Transform retainedRoot)
        {
            for (var i = template.childCount - 1; i >= 0; i--)
            {
                var child = template.GetChild(i);
                if (child != retainedRoot)
                {
                    child.name += "Slot";
                    child.gameObject.SetActive(false);
                    child.SetParent(retainedRoot, false);
                }
            }
        }

        private void AdoptFormalPhoneChild(string id, Transform child)
        {
            if (child == null) return;
            var slot = formalPhonePage.Find(id) ?? throw new InvalidOperationException("Missing backroom slot " + id);
            var rect = (RectTransform)child;
            rect.anchorMin = slot.rect.anchorMin;
            rect.anchorMax = slot.rect.anchorMax;
            rect.pivot = slot.rect.pivot;
            rect.anchoredPosition = slot.rect.anchoredPosition;
            rect.sizeDelta = slot.rect.sizeDelta;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            formalPhonePage.Style(child.gameObject, slot.fontSize, slot.alignment);
        }

        private bool ApplyFormalForumLayout(bool detail)
        {
            if (!HasFormalPhone || phoneScroll == null) return false;
            var position = Mathf.Clamp01(phoneScroll.verticalNormalizedPosition);
            if (forumEditing && !formalPhoneWasEditing)
            { formalPhonePositionBeforeEditing = position; formalPhoneEditingThread = ForumThreadId; }
            if (!forumEditing && formalPhoneWasEditing && detail && ForumThreadId == formalPhoneEditingThread)
                position = formalPhonePositionBeforeEditing;
            if (!forumEditing) formalPhoneEditingThread = null;
            formalPhoneWasEditing = forumEditing;
            var feed = backroomNodes["phoneFeed"];
            var height = feed.rect.height;
            if (detail)
            {
                var occupied = formalPhonePage.Find(forumEditing ? "composer" : "replyBar").rect;
                var top = feed.InverseTransformPoint(occupied.TransformPoint(new Vector3(occupied.rect.xMin, occupied.rect.yMax))).y;
                height = Mathf.Clamp(feed.rect.yMax - top - 4, 32, height);
            }
            Box(phoneScroll.viewport, 0, 0, feed.rect.width - 10, height);
            Box(formalPhonePage.phoneScrollbar, feed.rect.width - 6, 0, 6, height);
            var handle = formalPhonePage.phoneScrollbar.handleRect;
            // Scrollbar drives the handle anchors. Pixel size/offsets must not add a second track height.
            handle.pivot = new Vector2(.5f, .5f);
            handle.offsetMin = handle.offsetMax = Vector2.zero;
            handle.localScale = Vector3.one;
            phoneContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, feed.rect.width - 10);
            phoneScroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            phoneScroll.verticalNormalizedPosition = position;
            return true;
        }

        private void ReflowFormalPhoneRows()
        {
            if (!HasFormalPhone || phoneContent == null || phoneScroll == null) return;
            var page = formalPhonePage; var width = backroomNodes["phoneFeed"].rect.width - 10;
            var position = phoneScroll.verticalNormalizedPosition; var top = 2f;
            foreach (var row in phoneRows)
            {
                if (row == null) continue;
                var button = row.GetComponent<Button>();
                if (button != null)
                {
                    page.Style(row);
                    var title = button.GetComponentInChildren<Text>(true);
                    var meta = Array.Find(button.GetComponentsInChildren<Text>(true), text => text.name.StartsWith("ForumCardMeta:", StringComparison.Ordinal));
                    var innerWidth = width - 32; var inside = 8f;
                    if (meta != null)
                    {
                        page.StyleText(meta, 12, TextAnchor.UpperLeft);
                        Box(meta, 8, inside, innerWidth, 1000); var h = Mathf.Ceil(meta.preferredHeight);
                        Box(meta, 8, inside, innerWidth, h); inside += h + 6;
                    }
                    page.StyleText(title, 12, TextAnchor.UpperLeft);
                    Box(title, 8, inside, innerWidth, 1000); var titleHeight = Mathf.Ceil(title.preferredHeight);
                    Box(title, 8, inside, innerWidth, titleHeight); var height = inside + titleHeight + 8;
                    Box(button, 8, top, width - 16, height); top += height + 8;
                }
                else
                {
                    var text = row.GetComponent<Text>(); if (text == null) continue;
                    var size = text.name == "ForumThreadTitle" ? 16 : 12;
                    page.StyleText(text, size, TextAnchor.UpperLeft);
                    Box(text, 8, top, width - 16, 1000); var height = Mathf.Ceil(text.preferredHeight);
                    Box(text, 8, top, width - 16, height); top += height + 5;
                }
            }
            phoneContent.sizeDelta = new Vector2(width, Mathf.Max(phoneScroll.viewport.rect.height, top + 4));
            Canvas.ForceUpdateCanvases(); phoneScroll.verticalNormalizedPosition = position;
        }

        private bool BackroomTextInputActive
        {
            get
            {
                if (!string.IsNullOrEmpty(Input.compositionString)) return true;
                var selected = EventSystem.current?.currentSelectedGameObject;
                return selected != null && selected.GetComponentInParent<InputField>() != null;
            }
        }
    }
}
