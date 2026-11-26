using NeonTeahouse.UI;
using System;
using NUnit.Framework;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class DialogueRevealSessionTests
    {
        [Test]
        public void LastGraphemeAndClosedMouthArriveInTheSameNotification()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "甲乙", 2);
            session.SetVisibleProgress(1, .8);
            Assert.That(session.State.MouthOpen, Is.True);
            DialogueRevealState notified = default;
            session.Changed += state => notified = state;
            session.Advance(.1);
            Assert.That(notified.VisibleGraphemeCount, Is.EqualTo(2));
            Assert.That(notified.IsComplete, Is.True);
            Assert.That(notified.MouthOpen, Is.False);
            Assert.That(session.State.MouthOpen, Is.False);
        }

        [Test]
        public void ClickCompletionRevealsEverythingAndClosesWithoutAnotherTick()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "甲乙丙丁", 10);
            session.SetVisibleProgress(1, .5);
            Assert.That(session.State.MouthOpen, Is.True);
            session.Complete();
            Assert.That(session.State.VisibleUtf16Length, Is.EqualTo(4));
            Assert.That(session.State.IsComplete, Is.True);
            Assert.That(session.State.MouthOpen, Is.False);
            session.Advance(10);
            Assert.That(session.State.MouthOpen, Is.False);
        }

        [Test]
        public void PauseClosesImmediatelyAndFreezesTheOnlyClock()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "甲乙丙丁", 10);
            session.SetVisibleProgress(1, .5);
            var before = session.State.NormalizedProgress;
            session.SetPaused(true);
            Assert.That(session.State.MouthOpen, Is.False);
            session.Advance(60);
            Assert.That(session.State.NormalizedProgress, Is.EqualTo(before));
            session.SetPaused(false);
            Assert.That(session.State.NormalizedProgress, Is.EqualTo(before));
            Assert.That(session.State.MouthOpen, Is.True);
        }

        [Test]
        public void CompletionWhilePausedStillClosesAndFinishes()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "甲乙", 10);
            session.SetPaused(true);
            session.Complete();
            session.SetPaused(false);
            Assert.That(session.State.IsComplete, Is.True);
            Assert.That(session.State.MouthOpen, Is.False);
        }

        [Test]
        public void CancellationRejectsLateProgressAndNeverReopens()
        {
            var session = new DialogueRevealSession();
            var generation = session.Begin("line", "suyo", "甲乙丙丁", 10);
            session.SetVisibleProgress(1, .5);
            session.Cancel();
            var visible = session.State.VisibleUtf16Length;
            session.Advance(5);
            Assert.That(session.SetNormalizedProgress(.9, generation), Is.False);
            Assert.That(session.State.VisibleUtf16Length, Is.EqualTo(visible));
            Assert.That(session.State.WasCancelled, Is.True);
            Assert.That(session.State.MouthOpen, Is.False);
        }

        [Test]
        public void ChangingSpeakerClosesBeforeAnyNewCharacterAppears()
        {
            var session = new DialogueRevealSession();
            var previous = session.Begin("a", "suyo", "甲乙", 10);
            session.SetVisibleProgress(1, .5);
            session.Begin("b", "taki", "丙丁", 10);
            Assert.That(session.State.SpeakerId, Is.EqualTo("taki"));
            Assert.That(session.State.VisibleGraphemeCount, Is.Zero);
            Assert.That(session.State.MouthOpen, Is.False);
            Assert.That(session.SetVisibleProgress(1, .5, previous), Is.False);
            Assert.That(session.State.VisibleGraphemeCount, Is.Zero);
        }

        [Test]
        public void PunctuationPauseDoesNotKeepMovingTheMouth()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "甲，乙", 10);
            session.SetVisibleProgress(1, .5);
            Assert.That(session.State.VisibleGraphemeCount, Is.EqualTo(1));
            Assert.That(session.State.MouthOpen, Is.False);
            session.SetVisibleProgress(2, .5);
            Assert.That(session.State.MouthOpen, Is.True);
        }

        [Test]
        public void ClosingQuoteIsRevealedWithTheFinalSpokenCharacter()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "“甲乙”", 2);
            session.Advance(1);
            Assert.That(session.State.VisibleUtf16Length, Is.EqualTo(4));
            Assert.That(session.State.IsComplete, Is.True);
            Assert.That(session.State.MouthOpen, Is.False);
        }

        [Test]
        public void UnicodeClustersAndExplicitNewlineAreNeverSplitOrLost()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "甲👩🏽‍💻e\u0301\r\n🇨🇳乙", 10);
            Assert.That(session.State.TotalGraphemeCount, Is.EqualTo(6));
            session.SetVisibleProgress(2, 0);
            Assert.That(session.State.VisibleUtf16Length, Is.EqualTo(8));
            session.SetVisibleProgress(3, 0);
            Assert.That(session.State.VisibleUtf16Length, Is.EqualTo(12));
            session.Complete();
            Assert.That(session.State.VisibleUtf16Length, Is.EqualTo(17));
            Assert.That(session.Text, Is.EqualTo("甲👩🏽‍💻e\u0301\r\n🇨🇳乙"));
        }

        [Test]
        public void EmptyLineCompletesWithoutOpening()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "", 10);
            Assert.That(session.State.IsComplete, Is.True);
            Assert.That(session.State.MouthOpen, Is.False);
            Assert.That(session.State.TotalGraphemeCount, Is.Zero);
        }

        [Test]
        public void SpacesAndNewlinesRemainInTheTextWithoutMouthAnimation()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", " \n\r\n ", 10);
            Assert.That(session.State.IsComplete, Is.True);
            Assert.That(session.State.VisibleUtf16Length, Is.EqualTo(5));
            Assert.That(session.State.MouthOpen, Is.False);
        }

        [Test]
        public void NarrationUsesTheSameRevealButNeverSpeaks()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "taki", "（雨停了。）", 10, false);
            session.SetNormalizedProgress(.3);
            Assert.That(session.State.MouthOpen, Is.False);
            Assert.That(session.State.VisibleGraphemeCount, Is.GreaterThan(0));
        }

        [Test]
        public void MouthAndLettersDoNotDependOnFramePartition()
        {
            var a = new DialogueRevealSession();
            var b = new DialogueRevealSession();
            a.Begin("line", "suyo", "甲乙丙丁戊己庚辛壬癸", 3);
            b.Begin("line", "suyo", "甲乙丙丁戊己庚辛壬癸", 3);
            a.Advance(1.5);
            for (var i = 0; i < 100; i++) b.Advance(.015);
            Assert.That(a.State.VisibleGraphemeCount, Is.EqualTo(4));
            Assert.That(b.State.VisibleGraphemeCount, Is.EqualTo(4));
            Assert.That(a.State.NextGraphemeProgress, Is.EqualTo(b.State.NextGraphemeProgress).Within(1e-9));
            Assert.That(a.State.MouthOpen, Is.EqualTo(b.State.MouthOpen));
        }

        [Test]
        public void ExternalTextProgressControlsMouthWithoutAdvancingTime()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "甲乙丙丁", 10);
            session.SetVisibleProgress(1, .5);
            Assert.That(session.State.MouthOpen, Is.True);
            session.SetNormalizedProgress(1);
            Assert.That(session.State.IsComplete, Is.True);
            Assert.That(session.State.MouthOpen, Is.False);
            Assert.That(session.SetVisibleProgress(1, .5), Is.False);
        }

        [Test]
        public void InvalidClockInputCannotCorruptProgress()
        {
            var session = new DialogueRevealSession();
            session.Begin("line", "suyo", "甲乙", 10);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Advance(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Advance(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.SetNormalizedProgress(double.PositiveInfinity));
            Assert.That(session.State.VisibleGraphemeCount, Is.Zero);
        }
    }
}
