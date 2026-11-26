using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;

namespace NeonTeahouse.Save
{
    public static class ForumReplySubmission
    {
        // Sending is an explicit save action, independent of the autosave preference.
        // Publish the candidate to the live session only after persistence succeeds.
        public static Day1TransitionResult Submit(Day1Flow current, Day1Content content, TeaCatalog catalog,
            StreetForumContent forum, IDay1SaveStore store, string threadId, string body, out Day1Flow committed)
        {
            committed = null;
            if (current == null || store == null) return Day1TransitionResult.Reject("暂时无法发送，请稍后重试。");
            var candidate = new Day1Flow(content, catalog, current.Snapshot);
            var result = candidate.PostForumReply(forum, threadId, body);
            if (!result.Accepted) return result;
            try { store.Save(candidate.Snapshot); }
            catch (Exception) { return Day1TransitionResult.Reject("保存失败，原文已保留，请重试。"); }
            committed = candidate;
            return result;
        }
    }
}
