using System;

namespace NeonTeahouse.UI
{
    public enum DialogueReadingMode { Manual, Automatic, ReadSkip }
    public enum DialogueReadingAction { None, RevealLine, ScrollDown, AdvanceLine }

    /// <summary>
    /// A presentation timer, never a second narrative player. The caller carries out at most
    /// one returned action through its existing reveal / scroll / advance entry points.
    /// </summary>
    public sealed class DialogueReadingSession
    {
        public DialogueReadingMode Mode { get; private set; }
        public bool CanRead { get; private set; }
        public bool WasReadBeforeVisit { get; private set; }
        public bool AllowSkipUnread { get; set; }
        public bool CanSkip => CanRead && (AllowSkipUnread || WasReadBeforeVisit);
        public bool HoldFastForward { get; set; }
        public double DelaySeconds { get; private set; }
        public float CountdownProgress01 =>
            Mode == DialogueReadingMode.Automatic && DelaySeconds > 0
                ? (float)Math.Min(1.0, Math.Max(0.0, elapsed / DelaySeconds))
                : 0f;
        public string LineId { get; private set; }
        private string campaign, text;
        private double elapsed;
        private bool completedOnPriorTick, advanceIssued;
        private long lastAutomationFrame = long.MinValue;

        public void Present(string campaignId, string lineId, string body, bool eligible,
            bool previouslyRead, int pageCharacterCount, double charactersPerSecond)
        {
            var newCampaign = !string.Equals(campaign, campaignId, StringComparison.Ordinal);
            var changed = newCampaign || !string.Equals(LineId, lineId, StringComparison.Ordinal) ||
                !string.Equals(text, body, StringComparison.Ordinal);
            campaign = campaignId; LineId = lineId; text = body;
            CanRead = eligible && !string.IsNullOrEmpty(campaignId) && !string.IsNullOrEmpty(lineId);
            if (changed)
            {
                WasReadBeforeVisit = previouslyRead;
                elapsed = 0; completedOnPriorTick = false; advanceIssued = false;
                if (newCampaign || (Mode == DialogueReadingMode.ReadSkip && !AllowSkipUnread && !previouslyRead)) Stop();
            }
            else if (WasReadBeforeVisit && !previouslyRead)
            {
                // Media reconciliation may revoke a previously imported read record.
                // Revocation is immediate; a later rerender cannot promote this visit again.
                WasReadBeforeVisit = false;
                if (Mode == DialogueReadingMode.ReadSkip && !AllowSkipUnread) Stop();
            }
            if (!CanRead) Stop();
            // Scale smoothly with user text speed while keeping auto-read responsive (1.35s-3.0s normal, up to 4.2s on Slow).
            var cps = double.IsNaN(charactersPerSecond) || double.IsInfinity(charactersPerSecond)
                ? 24.0 : Math.Max(6.0, Math.Min(80.0, charactersPerSecond));
            var effectiveRate = Math.Max(8.0, Math.Min(40.0, cps * 1.15));
            var rawDelay = 1.15 + Math.Max(0, pageCharacterCount) / effectiveRate;
            DelaySeconds = Math.Max(1.35, Math.Min(cps <= 14.0 ? 4.2 : 3.0, rawDelay));
        }

        public bool ToggleAutomatic()
        {
            if (Mode == DialogueReadingMode.Automatic) { Stop(); return false; }
            if (!CanRead || advanceIssued) return false;
            Mode = DialogueReadingMode.Automatic; ResetClock(); return true;
        }

        public bool ToggleReadSkip()
        {
            if (Mode == DialogueReadingMode.ReadSkip) { Stop(); return false; }
            if (!CanSkip || advanceIssued) return false;
            Mode = DialogueReadingMode.ReadSkip; ResetClock(); return true;
        }

        public void Stop() { Mode = DialogueReadingMode.Manual; ResetClock(); }
        private void ResetClock() { elapsed = 0; completedOnPriorTick = false; }

        // If the timer just advanced, an EventSystem click arriving later in that same frame
        // must not complete or advance the new line as well. Ordinary manual semantics stay intact.
        public bool AcceptManualInput(long frame)
        {
            Stop();
            return frame != lastAutomationFrame;
        }

        public DialogueReadingAction Tick(double seconds, long frame, bool complete, bool blocked,
            bool moreTextBelow, bool reducedMotion)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (blocked || !CanRead) { Stop(); return DialogueReadingAction.None; }
            if (advanceIssued || frame == lastAutomationFrame)
                return DialogueReadingAction.None;
            if (HoldFastForward)
            {
                if (!complete) return Claim(DialogueReadingAction.RevealLine, frame);
                elapsed += Math.Min(seconds, .25);
                if (elapsed < (reducedMotion ? .18 : .08)) return DialogueReadingAction.None;
                return Claim(DialogueReadingAction.AdvanceLine, frame);
            }
            if (Mode == DialogueReadingMode.Manual)
                return DialogueReadingAction.None;
            if (Mode == DialogueReadingMode.ReadSkip)
            {
                if (!AllowSkipUnread && !WasReadBeforeVisit) { Stop(); return DialogueReadingAction.None; }
                if (!complete) return Claim(DialogueReadingAction.RevealLine, frame);
                elapsed += Math.Min(seconds, .25);
                if (elapsed < (reducedMotion ? .25 : .10)) return DialogueReadingAction.None;
                return Claim(DialogueReadingAction.AdvanceLine, frame);
            }
            if (!complete) { ResetClock(); return DialogueReadingAction.None; }
            // Completion-frame delta belongs to revealing text, not to the after-reading delay.
            if (!completedOnPriorTick) { completedOnPriorTick = true; return DialogueReadingAction.None; }
            elapsed += Math.Min(seconds, .25);
            if (elapsed < DelaySeconds) return DialogueReadingAction.None;
            return Claim(moreTextBelow ? DialogueReadingAction.ScrollDown : DialogueReadingAction.AdvanceLine, frame);
        }

        private DialogueReadingAction Claim(DialogueReadingAction action, long frame)
        {
            lastAutomationFrame = frame; elapsed = 0;
            if (action == DialogueReadingAction.AdvanceLine) advanceIssued = true;
            return action;
        }
    }
}
