using System;
using System.Linq;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class ReleaseReadinessRegressionTests
    {
        [Test]
        public void SteepingTicksHaveBoundedAllocationAndDoNotCommitTea()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            flow.Dispatch(Day1Command.Observe());
            flow.Dispatch(Day1Command.ReturnToReady());
            flow.Dispatch(Day1Command.OpenConversation());
            Day1Fixtures.AdvanceConversationPreview(flow);
            flow.Dispatch(Day1Command.Choose("preserve_variants"));
            flow.Dispatch(Day1Command.OpenBrewing());
            foreach (var action in new[] { "base", "pour", "lid", "steep" })
                Assert.That(flow.Dispatch(Day1Command.PrepareTea(action, action == "base" ? "white" : null)).Accepted, Is.True);
            var tick = Day1Command.PrepareTea("tick", value: .001f);
            flow.Dispatch(tick);
            var before = flow.Snapshot;
            var revision = flow.PresentationRevision;
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var accepted = true;
            for (var i = 0; i < 512; i++) accepted &= flow.Dispatch(tick).Accepted;
            var bytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            Assert.That(accepted, Is.True);
            Assert.That(bytes, Is.LessThan(32768), "A clock update must not rebuild/validate the entire cup every frame.");
            var after = flow.Snapshot;
            Assert.That(flow.PresentationRevision, Is.EqualTo(revision));
            Assert.That(after.teaPreparation.elapsedSeconds, Is.EqualTo(.513f).Within(.0001f));
            Assert.That(after.Brewed, Is.False);
            Assert.That(after.Memory, Is.EqualTo(before.Memory));
            Assert.That(after.Empathy, Is.EqualTo(before.Empathy));
            Assert.That(after.Obsession, Is.EqualTo(before.Obsession));
            Assert.That(flow.TryGetTeaPreparationProgress(out var elapsed, out var duration), Is.True);
            Assert.That(elapsed, Is.EqualTo(after.teaPreparation.elapsedSeconds));
            Assert.That(duration, Is.EqualTo(after.teaPreparation.animationSeconds));
            after.teaPreparation.elapsedSeconds = 0;
            Assert.That(flow.Snapshot.teaPreparation.elapsedSeconds, Is.EqualTo(elapsed), "External snapshots remain isolated.");
            Assert.That(flow.Dispatch(Day1Command.PrepareTea("stop")).Accepted, Is.True);
            Assert.That(flow.PresentationRevision, Is.GreaterThan(revision));
        }

        [Test]
        public void TranscriptReservesMultilineTitleAndCompleteBodyHeight()
        {
            var canvas = new GameObject("Transcript layout test", typeof(Canvas));
            try
            {
                var view = Day1View.Create(canvas.transform);
                view.OpenStoryRecap(new[] {
                    new Day1StoryRow { Transcript = true, Completed = true,
                        Title = "第一日\n杯沿留着一点甜\n当下：茶馆前堂\n第一场：灯下没有人",
                        Body = string.Join("\n\n", Enumerable.Repeat("椎名立希：（屋外仍在下雨，她将第二只杯子放回柜里。）", 40)) },
                    new Day1StoryRow { Transcript = true, Completed = true, Title = "第二日", Body = "乐奈：明天见。" }
                });
                Canvas.ForceUpdateCanvases();
                var root = view.StoryRowRoot.transform.Find("TranscriptViewport/TranscriptContent");
                var blocks = root.GetComponentsInChildren<Text>();
                Assert.That(blocks.Length, Is.EqualTo(4));
                for (var i = 0; i < blocks.Length; i++)
                {
                    var rect = blocks[i].rectTransform;
                    Assert.That(rect.sizeDelta.y + 1, Is.GreaterThanOrEqualTo(blocks[i].preferredHeight), blocks[i].name);
                    if (i + 1 < blocks.Length)
                        Assert.That(-blocks[i + 1].rectTransform.anchoredPosition.y,
                            Is.GreaterThanOrEqualTo(-rect.anchoredPosition.y + rect.sizeDelta.y), "Reading blocks must not overlap.");
                }
                Assert.That(view.StoryRowRoot.GetComponent<ScrollRect>().content.rect.height,
                    Is.GreaterThan(view.StoryRowRoot.GetComponent<RectTransform>().rect.height));
            }
            finally { UnityEngine.Object.DestroyImmediate(canvas); }
        }
    }
}
