namespace NeonTeahouse.Flow
{
    public sealed partial class Day1Flow
    {
        private Day1TransitionResult EndNight(string optionalWriting)
        {
            if (snapshot.Phase != Day1Phase.Backroom || snapshot.nightClosure != NightClosureState.Open)
                return Day1TransitionResult.Reject("先读完眼前的片段，再结束夜晚。");
            snapshot.journalText = (optionalWriting ?? string.Empty).Trim();
            snapshot.journalSaved = true; // Legacy record marker; never used as the completion gate.
            snapshot.nightSummary = Day1JournalState.BuildSummary(content, snapshot);
            snapshot.nightClosure = NightClosureState.Closing;
            snapshot.phase = Day1Phase.SliceComplete;
            if (!StartNarrative("after-journal", Day1Phase.SliceComplete))
                snapshot.nightClosure = NightClosureState.Complete;
            return Day1TransitionResult.Accept("收起手边的东西，准备结束这一夜。");
        }
    }
}
