namespace NeonTeahouse.Save
{
    /// <summary>
    /// Stage 4 batch 2 (matrix row D6): what a boot that could not restore a save
    /// did with the bytes it found on disk.
    /// </summary>
    public enum BadSaveDisposition
    {
        /// <summary>
        /// There was no file at all - the first boot. Nothing was lost, so nothing
        /// may be kept and nothing may be announced.
        /// </summary>
        NothingToQuarantine,

        /// <summary>
        /// The rejected bytes now live on in the bad copy and the slot is free.
        /// </summary>
        Preserved,

        /// <summary>
        /// The rename failed, so the rejected bytes are still sitting in the slot.
        /// Anything written there now would destroy them.
        /// </summary>
        PreservationFailed,
    }

    /// <summary>
    /// The two decisions that follow from a <see cref="BadSaveDisposition"/>, kept
    /// apart from <c>Day1Bootstrap</c> so both are checkable without a scene:
    /// whether the new day may write its opening snapshot over the slot, and what
    /// the player is told.
    ///
    /// The web prototype has no equivalent table - loadGame() simply calls
    /// removeStoredSave() (main_extended.js:304 and :308) and the only visible
    /// consequence is the greyed-out 继续游戏 button, which this build cannot mirror
    /// because it has no main menu yet. Hence the notice bar.
    /// </summary>
    public static class Day1BadSavePolicy
    {
        /// <summary>
        /// Shown through the Stage 3 notice bar (Day1View.ShowNotice, 2.2 s).
        /// </summary>
        public const string NoticeText = "本地存档无法读取，已保留副本并开始新的一天。";

        /// <summary>
        /// The opening write is what would overwrite the slot. It may run on a first
        /// boot and after a successful quarantine - never when the copy failed,
        /// because then the save the player was promised is still in the way.
        /// </summary>
        public static bool ShouldWriteOpeningSave(BadSaveDisposition disposition)
        {
            return disposition != BadSaveDisposition.PreservationFailed;
        }

        /// <summary>
        /// Only a save that really was kept gets announced; the notice must never
        /// claim a copy that does not exist.
        /// </summary>
        public static string NoticeFor(BadSaveDisposition disposition)
        {
            return disposition == BadSaveDisposition.Preserved ? NoticeText : null;
        }
    }
}
