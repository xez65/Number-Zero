using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NeonTeahouse.Content
{
    [Serializable] public sealed class StreetForumReply
    {
        public string id, author, time, body;
        public int day;
    }

    [Serializable] public sealed class StreetForumThread
    {
        public string id, category, source, author, time, title, body;
        public int day;
        public StreetForumReply[] replies = Array.Empty<StreetForumReply>();
        public int LatestDay => replies.Length == 0 ? day : Math.Max(day, replies.Max(x => x.day));
    }

    [Serializable] public sealed class StreetForumContent
    {
        public int version;
        public StreetForumThread[] threads;

        public static StreetForumContent Parse(string json)
        {
            var result = JsonUtility.FromJson<StreetForumContent>(json);
            if (result == null || result.version != 1 || result.threads == null)
                throw new FormatException("Unsupported street forum content.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var thread in result.threads)
            {
                if (thread == null) throw new FormatException("Null forum thread.");
                Validate(thread.id, thread.day, ids, thread.category, thread.source, thread.author, thread.time, thread.title, thread.body);
                if (thread.replies == null) throw new FormatException("Missing forum replies: " + thread.id);
                var previousDay = thread.day;
                foreach (var reply in thread.replies)
                {
                    if (reply == null) throw new FormatException("Null forum reply: " + thread.id);
                    Validate(reply.id, reply.day, ids, reply.author, reply.time, reply.body);
                    if (reply.day < previousDay) throw new FormatException("Forum replies are out of order: " + thread.id);
                    previousDay = reply.day;
                }
            }
            return result;
        }

        // Return detached copies containing only material already published by this night.
        // Callers cannot expose future reply counts or mutate the authored source via a view.
        public StreetForumThread[] VisibleThreads(int day)
        {
            if (day < 1 || day > 4) throw new ArgumentOutOfRangeException(nameof(day));
            return threads.Where(x => x.day <= day).Select(x => new StreetForumThread {
                id = x.id, day = x.day, category = x.category, source = x.source,
                author = x.author, time = x.time, title = x.title, body = x.body,
                replies = x.replies.Where(r => r.day <= day).Select(r => new StreetForumReply {
                    id = r.id, day = r.day, author = r.author, time = r.time, body = r.body
                }).ToArray()
            }).OrderByDescending(x => x.LatestDay).ThenByDescending(x => x.day).ToArray();
        }

        private static void Validate(string id, int day, HashSet<string> ids, params string[] fields)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id) || day < 1 || day > 4 || fields.Any(string.IsNullOrWhiteSpace))
                throw new FormatException("Invalid or duplicate forum record: " + id);
        }
    }
}
