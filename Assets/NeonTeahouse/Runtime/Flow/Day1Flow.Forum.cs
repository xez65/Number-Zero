using System;
using System.Linq;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    public sealed partial class Day1Flow
    {
        public Day1TransitionResult PostForumReply(StreetForumContent forum, string threadId, string body)
        {
            if (snapshot.phase != Day1Phase.Backroom && snapshot.phase != Day1Phase.SliceComplete)
                return Day1TransitionResult.Reject("请回到后室后再回复。");
            if (forum == null || !forum.VisibleThreads(snapshot.Day).Any(x => x.id == threadId))
                return Day1TransitionResult.Reject("这条帖子当前不可回复。");
            body = body?.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
            if (string.IsNullOrWhiteSpace(body)) return Day1TransitionResult.Reject("先写点内容再发送。");
            if (body.Length > PlayerForumReply.MaximumLength) return Day1TransitionResult.Reject("回复最多300字。");
            var existing = snapshot.forumReplies.Where(x => x.threadId == threadId).ToArray();
            if (existing.Length >= PlayerForumReply.MaximumPerThread || snapshot.forumReplies.Count >= PlayerForumReply.MaximumTotal)
                return Day1TransitionResult.Reject("已达到本存档的回复数量上限。");
            var last = existing.LastOrDefault();
            if (last != null && last.day == snapshot.Day && last.body == body)
                return Day1TransitionResult.Reject("这条回复已发出，请勿重复发送。");
            snapshot.forumReplies.Add(new PlayerForumReply {
                id = Guid.NewGuid().ToString("N"), threadId = threadId, body = body, day = snapshot.Day
            });
            return Day1TransitionResult.Accept("回复已保存。");
        }
    }
}
