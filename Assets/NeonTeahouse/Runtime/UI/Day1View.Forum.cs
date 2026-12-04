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
        private StreetForumContent streetForum;
        private float forumListPosition = 1;
        private static readonly Color ForumMetaColor = new Color32(212, 180, 119, 255);

        private void RefreshStreetForum()
        {
            var top = 10f;
            if (phoneItem >= 0)
            {
                var thread = phoneRecords[phoneItem].Thread;
                ForumText("ForumThreadTitle", thread.title, 30, warmInk, ref top);
                ForumText("ForumThreadMeta", thread.category + " / " + thread.source + "\n" + thread.author + " · 第" + thread.day + "日 " + thread.time, 24, ForumMetaColor, ref top);
                ForumText("ForumThreadBody", thread.body, 24, warmInk, ref top);
                var replies = ForumReplies(thread);
                ForumText("ForumReplyCount", "楼下讨论 · " + replies.Count + " 条", 22, goldInk, ref top);
                for (var i = 0; i < replies.Count; i++)
                {
                    var reply = replies[i];
                    ForumText("ForumReplyMeta:" + reply.Id, (i + 1) + "楼 · " + reply.Author + "\n第" + reply.Day + "日 " + reply.Time, 24, ForumMetaColor, ref top);
                    ForumText((reply.Player ? "ForumPlayerReplyBody:" : "ForumReplyBody:") + reply.Id, reply.Body, 24, warmInk, ref top);
                }
            }
            else
            {
                ForumText("ForumFeedHeader", "第" + backroomSnapshot.Day + "夜 · " + phoneRecords.Count + " 帖", 24, goldInk, ref top);
                if (phoneRecords.Count == 0)
                    ForumText("ForumEmptyState", "今夜暂无帖子。", 26, warmInk, ref top);
                for (var i = 0; i < phoneRecords.Count; i++)
                {
                    var index = i;
                    var thread = phoneRecords[i].Thread;
                    var button = CreateButton("PhoneRecord:" + i, phoneContent, LoadFont(), "", 26);
                    SkinButton(button, "backroom", "secondary");
                    var title = button.GetComponentInChildren<Text>();
                    title.text = thread.title + "\u00A0→";
                    title.supportRichText = false;
                    title.alignment = TextAnchor.UpperLeft;
                    title.color = warmInk;
                    title.resizeTextForBestFit = false;
                    Box(title, 14, 44, 376, 200);
                    var titleHeight = title.preferredHeight;
                    var meta = CreateText("ForumCardMeta:" + thread.id, button.transform, LoadFont(),
                        thread.category + " · 更新第" + ForumLatestDay(thread) + "日 · " + ForumReplies(thread).Count + " 回复",
                        24, TextAnchor.UpperLeft, goldInk, Color.clear);
                    meta.raycastTarget = false; meta.supportRichText = false;
                    Box(meta, 14, 10, 376, 120);
                    var metaHeight = meta.preferredHeight + 4;
                    Box(meta, 14, 10, 376, metaHeight);
                    Box(title, 14, 20 + metaHeight, 376, titleHeight + 4);
                    var height = titleHeight + metaHeight + 36;
                    Box(button, 8, top, 412, height);
                    BindHub(button, () => {
                        phoneScroll.StopMovement();
                        forumListPosition = phoneScroll.verticalNormalizedPosition;
                        phoneItem = index; RefreshPhoneFeed();
                    });
                    phoneRows.Add(button.gameObject); top += height + 12;
                }
            }
            phoneContent.sizeDelta = new Vector2(428, Mathf.Max(phoneScroll.viewport.rect.height, top + 12));
            phoneScroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            phoneScroll.verticalNormalizedPosition = phoneItem < 0 ? forumListPosition : 1;
            ReflowFormalPhoneRows();
            FocusPhoneSurface();
        }

        private sealed class ForumDisplayReply
        {
            public string Id, Author, Body, Time;
            public int Day;
            public bool Player;
        }

        private IEnumerable<PlayerForumReply> OwnForumReplies(string threadId) =>
            (backroomSnapshot?.forumReplies ?? new List<PlayerForumReply>()).Where(x => x != null && x.threadId == threadId && x.day <= backroomSnapshot.Day);

        private int ForumLatestDay(StreetForumThread thread) => Mathf.Max(thread.LatestDay, OwnForumReplies(thread.id).Select(x => x.day).DefaultIfEmpty(thread.day).Max());

        private List<ForumDisplayReply> ForumReplies(StreetForumThread thread)
        {
            var replies = thread.replies.Select(x => new ForumDisplayReply { Id = x.id, Author = x.author, Body = x.body, Day = x.day, Time = x.time }).ToList();
            replies.AddRange(OwnForumReplies(thread.id).Select(x => new ForumDisplayReply {
                Id = x.id, Author = "立希（我）", Body = x.body, Day = x.day, Time = "留言", Player = true
            }));
            // Stable order keeps earlier player replies before the following day's resident updates.
            return replies.OrderBy(x => x.Day).ThenBy(x => x.Player).ToList();
        }

        private void ForumText(string name, string value, int size, Color color, ref float top)
        {
            var text = CreateText(name, phoneContent, LoadFont(), value, size, TextAnchor.UpperLeft, color, Color.clear);
            text.supportRichText = false; text.raycastTarget = false;
            text.lineSpacing = 1.15f;
            Box(text, 14, top, 396, 470);
            var height = text.preferredHeight + 8;
            Box(text, 14, top, 396, height);
            phoneRows.Add(text.gameObject);
            top += height + 16;
        }
    }
}
