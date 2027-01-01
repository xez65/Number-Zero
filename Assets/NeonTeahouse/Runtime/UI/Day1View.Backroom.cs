using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [Serializable] private sealed class BackroomLayout { public BackroomNode[] nodes; }
        [Serializable] private sealed class BackroomNode
        {
            public string id, type, asset, text, color, align;
            public float x, y, w, h;
            public int fontSize;
        }
        private sealed class PhoneRecord { public string Title, Body; public StreetForumThread Thread; }
        private GameObject backroomHubPanel, nightTeahousePanel;
        private Button backroomHubJournalButton, backroomNextButton, nightTeahouseReturnButton;
        private Day1Snapshot backroomSnapshot;
        private bool journalEditorOpen, nightTeahouseOpen, phoneOpen, storyOpenedFromBackroom;
        private int backroomDay;
        private string phoneApp = "home";
        private int phoneItem = -1;
        private readonly Dictionary<string, RectTransform> backroomNodes = new Dictionary<string, RectTransform>();
        private readonly List<PhoneRecord> phoneRecords = new List<PhoneRecord>();
        private readonly List<GameObject> phoneRows = new List<GameObject>();
        private ScrollRect phoneScroll;
        private RectTransform phoneContent;
        private Text phoneDetail;

        public bool BackroomHubVisible => PageVisible(backroomHubPanel);
        public GameObject BackroomHubPanel => backroomHubPanel;
        public Button BackroomJournalButton => backroomHubJournalButton;
        public Button BackroomNextButton => backroomNextButton;
        public bool BackroomPhoneOpen => phoneOpen;
        private bool IsBackroomHubPhase => lastPhase == Day1Phase.Backroom || lastPhase == Day1Phase.SliceComplete;

        private void BuildBackroomHub()
        {
            if (pageArt.backroomLayout == null) throw new InvalidOperationException("The backroom layout is not installed.");
            var layout = JsonUtility.FromJson<BackroomLayout>(pageArt.backroomLayout.text);
            backroomHubPanel = CreatePanel("BackroomHubPanel", transform, new Color(.05f, .07f, .1f, 1));
            FullRect(backroomHubPanel);
            foreach (var node in layout.nodes)
            {
                var name = node.id.Substring("backroom.".Length);
                RectTransform rect;
                if (node.type == "Text")
                {
                    var text = CreateText(name, backroomHubPanel.transform, LoadFont(), node.text ?? "", node.fontSize,
                        TextAnchor.UpperLeft, name == "chapter" || name == "phoneStatus" || name == "monologueSpeaker" || name == "phoneHomeHeading" ? goldInk : warmInk, Color.clear);
                    text.raycastTarget = false;
                    text.supportRichText = false;
                    rect = text.rectTransform;
                }
                else if (node.type == "Button")
                {
                    var button = CreateButton(name, backroomHubPanel.transform, LoadFont(), node.text ?? "", 28);
                    rect = button.GetComponent<RectTransform>();
                    SkinButton(button, "backroom", "secondary");
                }
                else
                {
                    var image = CreateArtImage(name, backroomHubPanel.transform);
                    image.preserveAspect = false;
                    image.color = Color.clear;
                    Paint(image, "backroom", node.asset);
                    rect = image.rectTransform;
                }
                Box(rect, node.x, node.y, node.w, node.h);
                backroomNodes.Add(name, rect);
            }
            if (!HasInstalledFormalBackroom)
                backroomHubPanel.AddComponent<BackroomScenePresenter>().Configure(backroomHubPanel.transform, LoadFont());
            HubText("chapter").text = "";
            HubText("phoneStatus").text = "";
            SetButtonLabel(HubButton("phoneMessages"), "对话记录");
            // These labels belong to the imported mockup, not the finished room.
            // Hide their roots so the procedural caption cannot leave a visible duplicate.
            foreach (var name in new[] { "subtitle", "roomCaption", "phoneHomeHint", "phoneOpenHint", "footer" })
            {
                HubText(name).text = "";
                backroomNodes[name].gameObject.SetActive(false);
            }
            backroomNodes["actorSlot"].gameObject.SetActive(false);
            HubText("footer").gameObject.SetActive(false);
            HubText("monologueSpeaker").text = "立希";
            backroomHubJournalButton = HubButton("journal");
            BindHub(backroomHubJournalButton, () => {
                journalEditorOpen = true; nightTeahouseOpen = false;
                RenderJournalDraftControls();
                RefreshBackroomHub(); RefreshModalInteraction(); ApplyStoryFocus();
            });
            BindHub(HubButton("cabinet"), () => CabinetOpenRequested?.Invoke(Day1CabinetEntry.Backroom));
            BindHub(HubButton("backlog"), () => StoryOpenRequested?.Invoke());
            BindHub(HubButton("settings"), OpenSettings);
            BindHub(HubButton("back"), () => { nightTeahouseOpen = true; RefreshBackroomHub(); });
            backroomNextButton = CreateButton("BackroomNextDay", backroomHubPanel.transform, LoadFont(), "结束夜晚", 28);
            Box(backroomNextButton, 1000, 974, 490, 72);
            BindHub(backroomNextButton, RequestNightConclusion);
            var menu = CreateButton("BackroomMenu", backroomHubPanel.transform, LoadFont(), "主菜单", 24);
            Box(menu, 24, 18, 180, 52);
            BindHub(menu, () => MenuOpenRequested?.Invoke());
            var journalReturn = CreateButton("ReturnToBackroom", backroomPanel.transform, LoadFont(), "返回后室", 28);
            Box(journalReturn, 128, 234, 440, 72);
            BindHub(journalReturn, () => { NotifyJournalDraftLeaving(); journalEditorOpen = false; RefreshBackroomHub(); RefreshModalInteraction(); ApplyStoryFocus(); });
            CreateNightTeahouse();
            CreatePhoneReader();
            CreateForumComposer();
            if (pageArt.streetForum != null) streetForum = StreetForumContent.Parse(pageArt.streetForum.text);
            BindHub(HubButton("phoneEntry"), () => { phoneOpen = !phoneOpen; RefreshPhone(); UiAudioRequested?.Invoke("sfx.phone"); });
            BindHub(HubButton("phoneClose"), () => { phoneOpen = false; RefreshPhone(); UiAudioRequested?.Invoke("sfx.phone"); });
            BindHub(HubButton("phoneHome"), () => OpenPhoneApp("home"));
            BindHub(HubButton("phoneBack"), () => {
                if (phoneItem >= 0) { phoneItem = -1; RefreshPhoneFeed(); }
                else OpenPhoneApp("home");
            });
            BindHub(HubButton("phoneMessages"), () => OpenPhoneApp("messages"));
            BindHub(HubButton("phoneForum"), () => OpenPhoneApp("forum"));
            BindHub(HubButton("phoneNotes"), () => OpenPhoneApp("notes"));
            RefreshFormalBackroomPages();
            RefreshPhone();
            backroomHubPanel.SetActive(false);
        }

        private void BindHub(Button button, Action action) => button.onClick.AddListener(() => RunControl(button, action));
        private Text HubText(string name) => backroomNodes[name].GetComponent<Text>();
        private Button HubButton(string name) => backroomNodes[name].GetComponent<Button>();

        private void RefreshBackroomHub()
        {
            if (backroomHubPanel == null || backroomSnapshot == null) return;
            if (!IsBackroomHubPhase)
            {
                if (journalEditorOpen) NotifyJournalDraftLeaving();
                journalEditorOpen = false; nightTeahouseOpen = false;
                SetPageVisible(backroomHubPanel, false, .2f); SetPageVisible(nightTeahousePanel, false, .2f);
                return;
            }
            if (backroomDay != backroomSnapshot.Day)
            {
                backroomDay = backroomSnapshot.Day;
                journalEditorOpen = false; nightTeahouseOpen = false;
                phoneOpen = false; phoneApp = "home"; phoneItem = -1;
                RefreshPhone();
            }
            var wasVisible = BackroomHubVisible;
            var wasFrontVisible = PageVisible(nightTeahousePanel);
            SetPageVisible(backroomPanel, journalEditorOpen, .18f);
            SetPageVisible(backroomHubPanel, !journalEditorOpen && !nightTeahouseOpen, .2f);
            SetPageVisible(nightTeahousePanel, nightTeahouseOpen, .2f);
            var roomTitle = string.IsNullOrEmpty(lastContent.title) || lastContent.title.Contains("第")
                ? "歇业后室" : lastContent.title;
            HubText("chapter").text = "第 " + backroomSnapshot.Day + " 夜 · " + roomTitle;
            HubText("monologue").text = backroomSnapshot.NightClosed
                ? "这一夜已经收束。还可以看看手账、茶柜和手机。"
                : lastContent.backroom.journalPrompt;
            if (!formalBackroomBound) HubText("monologue").fontSize = 26;
            RefreshFormalBackroomText();
            HubText("phoneStatus").text = "第 " + backroomSnapshot.Day + " 夜";
            backroomNextButton.interactable = CanConcludeNight;
            SetButtonLabel(backroomNextButton, NightConclusionLabel);
            RefreshBackroomWorkshopButtons();
            if ((!wasVisible && BackroomHubVisible) || (!wasFrontVisible && nightTeahouseOpen))
            { focusAnchorPhase = null; ApplyStoryFocus(); }
        }

        private void CreateNightTeahouse()
        {
            nightTeahousePanel = CreatePanel("NightTeahousePanel", transform, new Color(.05f, .05f, .07f, 1));
            FullPage(nightTeahousePanel, "operating", "tearoom");
            var plate = CreatePanel("NightTeahouseReading", nightTeahousePanel.transform, Color.white);
            Paint(plate.GetComponent<Image>(), "operating", "panel-dialogue");
            Box(plate, 160, 720, 1600, 280);
            Caption(plate.transform, "NightTeahouseNote", "今夜已收灯。", 48, 40, 1504, 90, 36);
            var back = CreateButton("NightTeahouseReturn", plate.transform, LoadFont(), "返回后室", 28);
            nightTeahouseReturnButton = back;
            Box(back, 1120, 166, 400, 76);
            BindHub(back, () => { nightTeahouseOpen = false; RefreshBackroomHub(); RefreshModalInteraction(); ApplyStoryFocus(); });
            nightTeahousePanel.SetActive(false);
        }

        private void CreatePhoneReader()
        {
            HubText("phoneFeed").enabled = false;
            var viewport = CreatePanel("PhoneRecordViewport", backroomNodes["phoneFeed"], new Color(.078f, .15f, .17f));
            Stretch(viewport.GetComponent<RectTransform>(), 0, 0, 0, 0);
            viewport.AddComponent<RectMask2D>();
            phoneScroll = viewport.AddComponent<ScrollRect>();
            phoneScroll.viewport = viewport.GetComponent<RectTransform>();
            phoneScroll.horizontal = false; phoneScroll.scrollSensitivity = 35;
            phoneScroll.movementType = ScrollRect.MovementType.Clamped;
            phoneContent = new GameObject("PhoneRecordContent", typeof(RectTransform)).GetComponent<RectTransform>();
            phoneContent.SetParent(viewport.transform, false);
            Box(phoneContent, 0, 0, 428, 470);
            phoneScroll.content = phoneContent;
        }

        private void OpenPhoneApp(string app)
        {
            phoneApp = app; phoneItem = -1; phoneRecords.Clear();
            forumListPosition = 1;
            if (app == "forum" && streetForum != null && backroomSnapshot != null)
                foreach (var thread in streetForum.VisibleThreads(backroomSnapshot.Day).OrderByDescending(ForumLatestDay).ThenByDescending(x => x.day))
                    phoneRecords.Add(new PhoneRecord { Title = thread.title, Thread = thread });
            if (app == "notes" && backroomSnapshot != null)
            {
                foreach (var night in backroomSnapshot.CompletedNights)
                    phoneRecords.Add(new PhoneRecord { Title = night.title,
                        Body = JournalNoteForDay(night.Day, night.JournalText, night.nightSummary) });
                if (backroomSnapshot.JournalSaved)
                    phoneRecords.Add(new PhoneRecord { Title = lastContent.title,
                        Body = JournalNoteForDay(backroomSnapshot.Day, backroomSnapshot.JournalText, backroomSnapshot.nightSummary) });
            }
            if (app == "messages" && lastContent.narrative != null && backroomSnapshot != null)
            {
                var read = new HashSet<string>(backroomSnapshot.readNarrativeNodes);
                foreach (var group in lastContent.narrative.sequences.SelectMany(x => x.nodes)
                    .Where(x => x.kind == "line" && !string.IsNullOrEmpty(x.speakerId) && read.Contains(x.id))
                    .GroupBy(x => x.speaker))
                    phoneRecords.Add(new PhoneRecord { Title = group.Key + " · 对话记录", Body = string.Join("\n\n", group.Select(x => x.text)) });
            }
            RefreshPhone();
        }

        private void RefreshPhone()
        {
            EnsurePhoneTransitionRoot();
            if (!phoneOpen)
            {
                SetButtonLabel(HubButton("phoneEntry"), "打开手机");
                ClosePhoneWithTransition();
                FocusPhoneSurface();
                return;
            }
            SetPageVisible(phoneTransitionRoot, true);
            LayoutForumComposer();
            var home = phoneOpen && phoneApp == "home";
            foreach (var name in new[] { "phoneStatus", "phoneTitle", "phoneBack", "phoneHome", "phoneClose" })
                backroomNodes[name].gameObject.SetActive(phoneOpen);
            foreach (var name in new[] { "phoneHomePanel", "phoneHomeHeading", "phoneMessages", "phoneForum", "phoneNotes" })
                backroomNodes[name].gameObject.SetActive(home);
            backroomNodes["phoneRest"].gameObject.SetActive(!phoneOpen);
            backroomNodes["phoneOpenHint"].gameObject.SetActive(false);
            backroomNodes["phoneHomeHint"].gameObject.SetActive(false);
            backroomNodes["phoneFeed"].gameObject.SetActive(phoneOpen && !home);
            SetButtonLabel(HubButton("phoneEntry"), phoneOpen ? "收起手机" : "打开手机");
            HubText("phoneTitle").text = home ? "今夜掌中信" : phoneApp == "messages" ? "对话记录" : phoneApp == "notes" ? "茶舍便笺" : "街巷论坛";
            RefreshBackroomWorkshopButtons();
            if (phoneOpen && !home) RefreshPhoneFeed();
            else FocusPhoneSurface();
        }

        private void FocusPhoneSurface()
        {
            if (!BackroomHubVisible || VisibleModal != null || BackroomTextInputActive || forumEditing) return;
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            if (eventSystem == null) return;
            Selectable target = null;
            if (!phoneOpen)
            {
                target = FirstFocusable(HubButton("phoneEntry"), backroomHubJournalButton);
            }
            else if (phoneApp == "home")
            {
                target = FirstFocusable(HubButton("phoneMessages"), HubButton("phoneForum"), HubButton("phoneNotes"));
            }
            else if (phoneItem < 0)
            {
                foreach (var row in phoneRows)
                {
                    if (row == null) continue;
                    var btn = row.GetComponent<Button>();
                    if (btn != null && btn.gameObject.activeInHierarchy && btn.IsInteractable()) { target = btn; break; }
                }
                if (target == null) target = FirstFocusable(HubButton("phoneBack"), HubButton("phoneHome"), HubButton("phoneClose"));
            }
            else
            {
                var compose = forumReplyBar != null ? forumReplyBar.transform.Find("ForumCompose")?.GetComponent<Button>() : null;
                target = FirstFocusable(compose, HubButton("phoneBack"), HubButton("phoneHome"), HubButton("phoneClose"));
            }
            if (target == null) return;
            if (DeferFocusDuringTransition(target.gameObject)) return;
            eventSystem.SetSelectedGameObject(target.gameObject);
        }

        private void RefreshPhoneFeed()
        {
            LayoutForumComposer();
            AnimatePhoneNavigation();
            foreach (var row in phoneRows)
            {
                if (row == null) continue;
                row.transform.SetParent(null, false);
                row.SetActive(false);
                if (Application.isPlaying) Destroy(row);
                else DestroyImmediate(row);
            }
            phoneRows.Clear();
            if (phoneApp == "forum" && streetForum != null && backroomSnapshot != null)
            {
                RefreshStreetForum();
                return;
            }
            var top = 8f;
            if (phoneItem >= 0)
            {
                var record = phoneRecords[phoneItem];
                phoneDetail = CreateText("PhoneRecordBody", phoneContent, LoadFont(), record.Title + "\n\n" + record.Body,
                    26, TextAnchor.UpperLeft, warmInk, Color.clear);
                phoneDetail.supportRichText = false;
                phoneDetail.raycastTarget = false;
                Box(phoneDetail, 12, top, 400, 470);
                var height = Mathf.Max(470, phoneDetail.preferredHeight + 24);
                Box(phoneDetail, 12, top, 400, height);
                phoneRows.Add(phoneDetail.gameObject); top += height;
            }
            else if (phoneRecords.Count == 0)
            {
                phoneDetail = CreateText("PhoneEmptyState", phoneContent, LoadFont(),
                    phoneApp == "notes" ? "尚未写下便笺。" : "尚无对话记录。",
                    26, TextAnchor.UpperLeft, warmInk, Color.clear);
                phoneDetail.supportRichText = false;
                phoneDetail.raycastTarget = false;
                Box(phoneDetail, 14, top, 396, 180);
                phoneRows.Add(phoneDetail.gameObject);
                top += 180;
            }
            else for (var i = 0; i < phoneRecords.Count; i++)
            {
                var index = i;
                var button = CreateButton("PhoneRecord:" + i, phoneContent, LoadFont(), phoneRecords[i].Title + " →", 26);
                Box(button, 8, top, 412, 120);
                SkinButton(button, "backroom", "secondary");
                BindHub(button, () => { phoneItem = index; RefreshPhoneFeed(); });
                phoneRows.Add(button.gameObject); top += 136;
            }
            phoneContent.sizeDelta = new Vector2(428, Mathf.Max(470, top));
            phoneScroll.verticalNormalizedPosition = 1;
            ReflowFormalPhoneRows();
            FocusPhoneSurface();
        }
    }
}
