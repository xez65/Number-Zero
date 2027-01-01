using System;
using NUnit.Framework;
using NeonTeahouse.UI;

namespace NeonTeahouse.Tests
{
    public sealed class DialogueReadingSessionTests
    {
        private DialogueReadingSession session;
        private long frame;
        [SetUp] public void SetUp() { session = new DialogueReadingSession(); frame = 1; }
        private void Line(string id = "a", bool read = false, string campaign = "campaign", int count = 12, double speed = 22)
            => session.Present(campaign, id, "真实中文对白 " + id, true, read, count, speed);
        private DialogueReadingAction Tick(double seconds = .25, bool complete = true, bool blocked = false, bool more = false, bool reduced = false)
            => session.Tick(seconds, frame++, complete, blocked, more, reduced);
        private DialogueReadingAction UntilAction(bool more = false, bool reduced = false)
        {
            for (var i = 0; i < 200; i++)
            { var action = Tick(more: more, reduced: reduced); if (action != DialogueReadingAction.None) return action; }
            return DialogueReadingAction.None;
        }

        [Test] public void AutoWaitsForFullRevealAndThenAReadingDelay()
        {
            Line(); Assert.That(session.ToggleAutomatic(), Is.True);
            for (var i = 0; i < 30; i++) Assert.That(Tick(complete: false), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(Tick(), Is.EqualTo(DialogueReadingAction.None), "Completion-frame time cannot consume the reading delay.");
            for (var i = 0; i < 6; i++) Assert.That(Tick(), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(Tick(), Is.EqualTo(DialogueReadingAction.AdvanceLine));
            for (var i = 0; i < 30; i++) Assert.That(Tick(), Is.EqualTo(DialogueReadingAction.None), "A rejected/unhandled advance is not retried every frame.");
        }

        [Test] public void AutoCanContinueAcrossLinesButWaitsAgain()
        {
            Line(); session.ToggleAutomatic(); UntilAction();
            Line("b"); Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.Automatic));
            Assert.That(Tick(), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(UntilAction(), Is.EqualTo(DialogueReadingAction.AdvanceLine));
        }

        [Test] public void LongTextScrollsBeforeItCanAdvance()
        {
            Line(count: 40); session.ToggleAutomatic();
            Assert.That(UntilAction(more: true), Is.EqualTo(DialogueReadingAction.ScrollDown));
            Assert.That(Tick(more: true), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(UntilAction(more: true), Is.EqualTo(DialogueReadingAction.ScrollDown));
            Assert.That(UntilAction(), Is.EqualTo(DialogueReadingAction.AdvanceLine));
        }

        [Test] public void ReadSkipRevealsKnownLineThenAdvancesAtMostOnce()
        {
            Line(read: true); Assert.That(session.ToggleReadSkip(), Is.True);
            var f = frame++;
            Assert.That(session.Tick(.1, f, false, false, true, false), Is.EqualTo(DialogueReadingAction.RevealLine));
            Assert.That(session.Tick(.5, f, true, false, true, false), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(Tick(.05), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(Tick(.06), Is.EqualTo(DialogueReadingAction.AdvanceLine));
            Assert.That(UntilAction(), Is.EqualTo(DialogueReadingAction.None));
        }

        [Test] public void NewlyDisplayedUnreadInstantTextStopsSkip()
        {
            Line(read: true); session.ToggleReadSkip(); UntilAction();
            Line("unread", read: false);
            Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.Manual));
            Assert.That(UntilAction(), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(session.ToggleReadSkip(), Is.False);
        }

        [Test] public void SameLineRerenderCannotPromoteItToPreviouslyRead()
        {
            Line(); Line(read: true);
            Assert.That(session.WasReadBeforeVisit, Is.False);
            Assert.That(session.ToggleReadSkip(), Is.False);
        }

        [Test] public void RevokedReadEvidenceStopsSkipAndCannotBeReGrantedDuringTheSameVisit()
        {
            Line(read: true); Assert.That(session.ToggleReadSkip(), Is.True);
            Line(read: false); // The actual movie catalog has removed unproven read evidence.
            Assert.That(session.WasReadBeforeVisit, Is.False);
            Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.Manual));
            Assert.That(UntilAction(), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(session.ToggleReadSkip(), Is.False);
            Line(read: true); // Finishing the current text cannot restore prior-read permission.
            Assert.That(session.WasReadBeforeVisit, Is.False);
            Assert.That(session.ToggleReadSkip(), Is.False);
        }

        [Test] public void RevokingSkipPermissionDoesNotCancelDeliberateAutomaticReading()
        {
            Line(read: true); session.ToggleAutomatic();
            Line(read: false);
            Assert.That(session.WasReadBeforeVisit, Is.False);
            Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.Automatic));
            Assert.That(Tick(complete: false), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(UntilAction(), Is.EqualTo(DialogueReadingAction.AdvanceLine));
        }

        [Test] public void ModalFocusOrMediaBlockStopsRatherThanAccumulatesDelay()
        {
            Line(); session.ToggleAutomatic(); Tick(); Tick();
            Assert.That(Tick(100, blocked: true), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.Manual));
            Assert.That(UntilAction(), Is.EqualTo(DialogueReadingAction.None));
            session.ToggleAutomatic(); Assert.That(Tick(), Is.EqualTo(DialogueReadingAction.None));
        }

        [Test] public void ChoiceOrOtherInteractivePhaseCannotStartAutomation()
        {
            Line(read: true); session.ToggleReadSkip();
            session.Present("campaign", "choice", "选项", false, true, 10, 22);
            Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.Manual));
            Assert.That(session.ToggleAutomatic(), Is.False);
            Assert.That(session.ToggleReadSkip(), Is.False);
        }

        [Test] public void NewCampaignClearsModeEvenWithSameLineId()
        {
            Line(read: true); session.ToggleAutomatic();
            Line(campaign: "new-campaign");
            Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.Manual));
            Assert.That(session.WasReadBeforeVisit, Is.False);
        }

        [Test] public void TextReplacementRestartsReadingInsteadOfUsingPriorDelay()
        {
            Line(); session.ToggleAutomatic(); Tick(); Tick(); Tick();
            session.Present("campaign", "a", "修订后的更长段落", true, false, 80, 22);
            Assert.That(Tick(), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(session.DelaySeconds, Is.InRange(1.35, 3.0));
        }

        [Test] public void ManualClickStopsAutoAndCannotDoubleAdvanceOnItsFrame()
        {
            Line(); session.ToggleAutomatic(); UntilAction(); var automatedFrame = frame - 1;
            Line("b");
            Assert.That(session.AcceptManualInput(automatedFrame), Is.False);
            Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.Manual));
            Assert.That(session.AcceptManualInput(frame), Is.True);
            Assert.That(UntilAction(), Is.EqualTo(DialogueReadingAction.None));
        }

        [Test] public void SlowTextSettingExtendsReadingTimeAndReducedMotionSlowsSkip()
        {
            Line(count: 48, speed: 6); Assert.That(session.DelaySeconds, Is.EqualTo(4.2).Within(0.01));
            Line("b", count: 48, speed: 24); Assert.That(session.DelaySeconds, Is.LessThanOrEqualTo(3.0));
            Line("c", read: true); session.ToggleReadSkip();
            Assert.That(Tick(.15, reduced: true), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(Tick(.15, reduced: true), Is.EqualTo(DialogueReadingAction.AdvanceLine));
        }

        [Test] public void AllowSkipUnreadEnablesFirstRunFastForwardAndHoldCtrlAdvances()
        {
            session.AllowSkipUnread = true;
            Line("u1", read: false);
            Assert.That(session.CanSkip, Is.True);
            Assert.That(session.ToggleReadSkip(), Is.True);
            Assert.That(Tick(.05, complete: false), Is.EqualTo(DialogueReadingAction.RevealLine));
            Assert.That(Tick(.12, complete: true), Is.EqualTo(DialogueReadingAction.AdvanceLine));
            Line("u2", read: false);
            Assert.That(session.Mode, Is.EqualTo(DialogueReadingMode.ReadSkip));
            session.Stop();
            session.HoldFastForward = true;
            Assert.That(Tick(.05, complete: false), Is.EqualTo(DialogueReadingAction.RevealLine));
            Assert.That(Tick(.10, complete: true), Is.EqualTo(DialogueReadingAction.AdvanceLine));
        }

        [Test] public void CountdownProgressAdvancesDuringAutoWait()
        {
            Line(count: 12, speed: 24);
            Assert.That(session.ToggleAutomatic(), Is.True);
            Assert.That(session.CountdownProgress01, Is.EqualTo(0f));
            Assert.That(Tick(.25, complete: true), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(Tick(.25, complete: true), Is.EqualTo(DialogueReadingAction.None));
            Assert.That(session.CountdownProgress01, Is.GreaterThan(0.05f).And.LessThan(1f));
        }

        [Test] public void LongFrameDoesNotConsumeAnEntireParagraphDelay()
        {
            Line(count: 80); session.ToggleAutomatic(); Tick();
            Assert.That(Tick(60), Is.EqualTo(DialogueReadingAction.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => Tick(double.NaN));
        }
    }
}
