using System;
using System.Collections.Generic;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        public event Action<string, string> ForumReplyRequested;
        private readonly Dictionary<string, string> forumDrafts = new Dictionary<string, string>();
        private GameObject forumReplyBar, forumComposer;
        private InputField forumReplyInput;
        private Button forumReplySend;
        private Text forumReplyCounter, forumReplyStatus, forumReplyBarStatus;
        private string forumDraftThread;
        private bool forumEditing, forumSending, restoringForumReplyFromEscape;
        private string lastForumReplyTypedText = string.Empty;
        private string ForumThreadId => phoneApp == "forum" && phoneItem >= 0 && phoneItem < phoneRecords.Count
            ? phoneRecords[phoneItem].Thread?.id : null;

        private void CreateForumComposer()
        {
            var parent = backroomNodes["phoneFeed"];
            forumReplyBar = CreatePanel("ForumReplyBar", parent, new Color(.08f, .16f, .18f));
            Box(forumReplyBar, 0, 410, 428, 60);
            forumReplyBarStatus = CreateText("ForumReplyBarStatus", forumReplyBar.transform, LoadFont(), "立希", 24, TextAnchor.MiddleLeft, goldInk, Color.clear);
            Box(forumReplyBarStatus, 12, 6, 264, 48);
            var write = CreateButton("ForumCompose", forumReplyBar.transform, LoadFont(), "写回复", 24);
            Box(write, 278, 8, 140, 44);
            BindHub(write, () => {
                forumEditing = true;
                LayoutForumComposer();
                phoneScroll.StopMovement(); phoneScroll.verticalNormalizedPosition = 0;
                forumReplyInput.Select(); forumReplyInput.ActivateInputField();
            });
            forumComposer = CreatePanel("ForumComposer", parent, new Color(.08f, .16f, .18f));
            Box(forumComposer, 0, 222, 428, 248);
            var heading = CreateText("ForumComposerHeading", forumComposer.transform, LoadFont(), "立希 · 写回复", 24, TextAnchor.UpperLeft, goldInk, Color.clear);
            Box(heading, 12, 0, 404, 32);
            forumReplyInput = CreateInputField("ForumReplyInput", forumComposer.transform, LoadFont());
            Box(forumReplyInput, 12, 32, 404, 96);
            forumReplyInput.characterLimit = PlayerForumReply.MaximumLength;
            forumReplyInput.textComponent.fontSize = 24;
            forumReplyInput.textComponent.color = paperInk;
            forumReplyInput.textComponent.supportRichText = false;
            forumReplyInput.placeholder.GetComponent<Text>().text = "写下想说的话……";
            forumReplyInput.placeholder.GetComponent<Text>().supportRichText = false;
            forumReplyCounter = CreateText("ForumReplyCounter", forumComposer.transform, LoadFont(), "", 22, TextAnchor.UpperRight, warmInk, Color.clear);
            Box(forumReplyCounter, 12, 130, 404, 30);
            forumReplyStatus = CreateText("ForumReplyStatus", forumComposer.transform, LoadFont(), "", 22, TextAnchor.UpperLeft, goldInk, Color.clear);
            Box(forumReplyStatus, 12, 162, 404, 30);
            var cancel = CreateButton("ForumReplyCancel", forumComposer.transform, LoadFont(), "收起草稿", 22);
            Box(cancel, 12, 198, 176, 44);
            BindHub(cancel, () => { forumEditing = false; LayoutForumComposer(); });
            forumReplySend = CreateButton("ForumReplySend", forumComposer.transform, LoadFont(), "发送回复", 22);
            Box(forumReplySend, 226, 198, 190, 44);
            BindHub(forumReplySend, SendForumReply);
            forumReplyInput.onValueChanged.AddListener(value => {
                if (restoringForumReplyFromEscape) return;
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKey(KeyCode.Escape))
                {
                    RestoreForumReplyAfterEscape();
                    return;
                }
                lastForumReplyTypedText = value ?? string.Empty;
                if (forumDraftThread != null) forumDrafts[forumDraftThread] = value;
                forumReplyStatus.text = "";
                RefreshForumReplyCounter();
            });
            LayoutForumComposer();
        }

        private void RestoreForumReplyAfterEscape()
        {
            if (forumReplyInput == null) return;
            var expected = forumDraftThread != null && forumDrafts.TryGetValue(forumDraftThread, out var saved)
                ? saved : lastForumReplyTypedText;
            if (forumReplyInput.text == expected) return;
            restoringForumReplyFromEscape = true;
            try
            {
                forumReplyInput.SetTextWithoutNotify(expected ?? string.Empty);
                if (forumDraftThread != null) forumDrafts[forumDraftThread] = expected ?? string.Empty;
                RefreshForumReplyCounter();
            }
            finally { restoringForumReplyFromEscape = false; }
        }

        private void LayoutForumComposer()
        {
            if (forumComposer == null) return;
            var id = ForumThreadId;
            var detail = phoneOpen && id != null;
            if (id != forumDraftThread || !detail)
            {
                forumEditing = false;
                forumDraftThread = id;
                forumDrafts.TryGetValue(id ?? "", out var draft);
                lastForumReplyTypedText = draft ?? "";
                forumReplyInput.SetTextWithoutNotify(lastForumReplyTypedText);
                forumReplyStatus.text = "";
                forumReplyBarStatus.text = "立希";
            }
            forumComposer.SetActive(detail && forumEditing);
            forumReplyBar.SetActive(detail && !forumEditing);
            if (!ApplyFormalForumLayout(detail))
                Box(phoneScroll.viewport, 0, 0, 428, !detail ? 470 : forumEditing ? 214 : 402);
            RefreshForumReplyCounter();
        }

        private void RefreshForumReplyCounter()
        {
            if (forumReplyCounter == null) return;
            var text = forumReplyInput.text ?? "";
            forumReplyCounter.text = text.Length + " / " + PlayerForumReply.MaximumLength + " 字";
            forumReplySend.interactable = !forumSending && !string.IsNullOrWhiteSpace(text) && text.Length <= PlayerForumReply.MaximumLength;
        }

        private void SendForumReply()
        {
            if (forumSending || !forumEditing || ForumThreadId == null || !IsBackroomHubPhase) return;
            if (string.IsNullOrWhiteSpace(forumReplyInput.text)) return;
            forumSending = true; RefreshForumReplyCounter();
            if (ForumReplyRequested == null) CompleteForumReply(false, "暂时无法发送，请稍后重试。");
            else ForumReplyRequested.Invoke(ForumThreadId, forumReplyInput.text);
        }

        public void CompleteForumReply(bool success, string message)
        {
            forumSending = false;
            if (success)
            {
                if (forumDraftThread != null) forumDrafts.Remove(forumDraftThread);
                forumReplyInput.SetTextWithoutNotify("");
                forumEditing = false;
                RefreshPhoneFeed();
                forumReplyBarStatus.text = "回复已保存";
                phoneScroll.verticalNormalizedPosition = 0;
            }
            else forumReplyStatus.text = message;
            RefreshForumReplyCounter();
            NotifyForumMotion(success);
        }

        public void ResetForumDrafts()
        {
            forumDrafts.Clear(); forumEditing = false; forumSending = false; forumDraftThread = null;
            phoneOpen = false; phoneApp = "home"; phoneItem = -1; phoneRecords.Clear(); backroomDay = 0;
            if (forumComposer != null) RefreshPhone();
        }
    }
}
