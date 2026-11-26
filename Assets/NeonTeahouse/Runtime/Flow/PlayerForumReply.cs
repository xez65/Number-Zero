using System;
using System.Collections.Generic;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    [Serializable] public sealed class PlayerForumReply
    {
        public const int MaximumLength = 300;
        public const int MaximumPerThread = 20;
        public const int MaximumTotal = 200;
        public string id, threadId, body;
        public int day;
        public PlayerForumReply Clone() => (PlayerForumReply)MemberwiseClone();

        public static void Validate(IReadOnlyList<PlayerForumReply> replies, int currentDay)
        {
            if (replies == null) return; // Older saves have no forum block.
            if (replies.Count > MaximumTotal) throw new ContentValidationException("Too many saved forum replies.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var previousDay = 1;
            foreach (var reply in replies)
            {
                if (reply == null || string.IsNullOrWhiteSpace(reply.id) || !ids.Add(reply.id) ||
                    string.IsNullOrWhiteSpace(reply.threadId) || string.IsNullOrWhiteSpace(reply.body) ||
                    reply.body.Length > MaximumLength || reply.day < previousDay || reply.day > currentDay || reply.day > 4)
                    throw new ContentValidationException("Invalid saved forum reply.");
                previousDay = reply.day;
                counts.TryGetValue(reply.threadId, out var count);
                counts[reply.threadId] = count + 1;
                if (count >= MaximumPerThread) throw new ContentValidationException("Too many replies in one forum thread.");
            }
        }
    }
}
