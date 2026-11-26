using System;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class StreetForumContentTests
    {
        private StreetForumContent source;
        [SetUp] public void Load() => source = StreetForumContent.Parse(File.ReadAllText("Assets/NeonTeahouse/Data/street-forum.json"));

        [TestCase(1, 4)] [TestCase(2, 8)] [TestCase(3, 12)] [TestCase(4, 16)]
        public void EachNightExposesOnlyPublishedThreadsAndReplies(int day, int count)
        {
            var visible = source.VisibleThreads(day);
            Assert.That(visible.Length, Is.EqualTo(count));
            Assert.That(visible.All(x => x.day <= day && x.replies.All(r => r.day <= day)), Is.True);
            var futureIds = source.threads.SelectMany(x => x.replies).Where(x => x.day > day).Select(x => x.id);
            var renderedData = string.Join("\n", visible.Select(JsonUtility.ToJson));
            foreach (var id in futureIds) StringAssert.DoesNotContain(id, renderedData);
            Assert.That(visible.Select(x => x.LatestDay), Is.Ordered.Descending);
        }

        [Test]
        public void ResidentStoriesDevelopAcrossDaysWithoutRewritingEarlierTestimony()
        {
            foreach (var id in new[] { "gate-shift", "radio-repair", "letter-wait", "clinic-consent" })
            {
                var thread = source.threads.Single(x => x.id == id);
                var early = source.VisibleThreads(thread.day).Single(x => x.id == id);
                var final = source.VisibleThreads(4).Single(x => x.id == id);
                Assert.That(final.replies.Length, Is.GreaterThan(early.replies.Length), id);
                Assert.That(final.body, Is.EqualTo(early.body));
                foreach (var reply in early.replies)
                    Assert.That(final.replies.Single(x => x.id == reply.id).body, Is.EqualTo(reply.body));
            }
        }

        [Test]
        public void VisibleCopiesCannotChangeAuthoredPostsOrOtherNights()
        {
            var before = JsonUtility.ToJson(source);
            var copy = source.VisibleThreads(1)[0];
            copy.body = "changed"; copy.replies[0].body = "changed";
            Assert.That(JsonUtility.ToJson(source), Is.EqualTo(before));
            Assert.That(source.VisibleThreads(1)[0].body, Is.Not.EqualTo("changed"));
        }

        [Test]
        public void InvalidEditorialChangesFailBeforeBeingShownInThePhone()
        {
            source.threads[1].id = source.threads[0].id;
            Assert.Throws<FormatException>(() => StreetForumContent.Parse(JsonUtility.ToJson(source)));
        }

        [Test]
        public void ReplyCannotBePublishedBeforeItsThreadOrOutsideTheFourDays()
        {
            source.threads.Last().replies[0].day = 1;
            Assert.Throws<FormatException>(() => StreetForumContent.Parse(JsonUtility.ToJson(source)));
            source.threads.Last().replies[0].day = 5;
            Assert.Throws<FormatException>(() => StreetForumContent.Parse(JsonUtility.ToJson(source)));
        }

        [TestCase(0)] [TestCase(5)]
        public void InvalidNightDoesNotSilentlyUnlockTheArchive(int day) => Assert.Throws<ArgumentOutOfRangeException>(() => source.VisibleThreads(day));
    }
}
