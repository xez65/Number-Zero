using NeonTeahouse.Flow;

namespace NeonTeahouse.Save
{
    public interface IDay1SaveStore
    {
        void Save(Day1Snapshot snapshot);
        bool TryLoad(out Day1Snapshot snapshot, out string error);
        BadSaveDisposition QuarantineRejectedSave(out string badCopyPath, out string error);
        void Delete();

        /// <summary>
        /// Whether either slot holds a save right now, read off the disk on demand. The
        /// guard in front of 清除本地存档 needs it exactly where the web calls
        /// menuHasSave() (main_extended.js:333-340), and the D6 bad copy does not count:
        /// those bytes never load as a day.
        /// </summary>
        bool HasSave { get; }
    }
}