namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private bool cinematicInputBlocked;
        public bool CinematicInputBlocked
        {
            get => cinematicInputBlocked;
            set
            {
                cinematicInputBlocked = value;
                if (value) { readingSession.Stop(); if (stageBlackout != null) stageBlackout.FinishImmediately(true); }
                if (revealDialogue) dialogueReveal.SetPaused(DialoguePaused);
            }
        }
        // A modal temporarily covers a presentation; it must not discard the current cue,
        // movie time, voice position, fallback caption, or explicit user-pause state.
        public bool CinematicSuppressed => VisibleModal != null || ScreenTransitionBlocked || OpeningRitualActive;

        internal bool CanRestoreFocusTarget(UnityEngine.Transform target) => CanInteract(target);
    }
}
