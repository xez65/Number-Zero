using System;
using System.IO;
using FengChuanXiangFrames;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// The frame backend's answer to "does a tag have frames". Kept off
    /// <see cref="FengFrameCharacterPresenter"/> because the question has two parts - the bake's
    /// unity_index.json must list the group AND the group's directory must still be on disk - and
    /// only the first is FengFrameLibrary's business.
    ///
    /// Expression tags arrive in the model3 spelling (a .exp3.json Name, "soyo_smile01") while the
    /// bake stores its expression groups under the exp_-prefixed directory name
    /// ("exp_soyo_smile01"). FengFrameLibrary accepts both spellings; expression resolution returns
    /// the group's actual slug so callers do not have to reconstruct its directory name.
    /// </summary>
    public interface IFengFrameTagIndex
    {
        bool HasMotion(string tag);

        bool HasExpression(string tag);

        /// <summary>
        /// The bake slug to actually play for an expression tag, or null when the bake has no such
        /// group. Returned separately from HasExpression because the accepted spelling and the
        /// playable key are two different strings, and a presenter that guessed "exp_" + tag would
        /// be a second copy of the rule this index already owns.
        /// </summary>
        string ResolveExpressionSlug(string tag);

        string BuildReport { get; }
    }

    public sealed class FengFrameBakeTagIndex : IFengFrameTagIndex
    {
        private const string ExpressionPrefix = "exp_";

        private readonly FengFrameLibrary library;
        private readonly Func<string, bool> directoryExists;

        public FengFrameBakeTagIndex(FengFrameLibrary library)
            : this(library, Directory.Exists)
        {
        }

        /// <param name="directoryExists">
        /// Injected only so the on-disk half of the rule is testable without moving a 7 MB directory
        /// out from under a running editor (task 14's last row).
        /// </param>
        public FengFrameBakeTagIndex(
            FengFrameLibrary library,
            Func<string, bool> directoryExists)
        {
            this.library = library;
            this.directoryExists = directoryExists ?? new Func<string, bool>(Directory.Exists);
        }

        public static bool TryCreate(
            out FengFrameBakeTagIndex index,
            out string error)
        {
            FengFrameLibrary library;
            if (!FengFrameLibrary.TryLoad(out library, out error))
            {
                index = null;
                return false;
            }

            index = new FengFrameBakeTagIndex(library);
            return true;
        }

        public string BuildReport
        {
            get { return library == null ? "<no bake library>" : library.BuildReport(); }
        }

        public bool HasMotion(string tag)
        {
            return Find(FengFrameKind.Motion, tag) != null;
        }

        public bool HasExpression(string tag)
        {
            return ResolveExpressionSlug(tag) != null;
        }

        public string ResolveExpressionSlug(string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return null;
            }

            var group = Find(FengFrameKind.Expression, tag);
            if (group != null)
            {
                return group.Slug;
            }

            var prefixed = ExpressionPrefix + tag;
            group = Find(FengFrameKind.Expression, prefixed);
            return group == null ? null : group.Slug;
        }

        /// <summary>
        /// A group the index lists but whose directory is gone reads as absent on purpose: the
        /// worktree's index is a 6-group subset file, and a stale listing would otherwise have the
        /// router commit a cue to a presenter that then fades to nothing.
        /// </summary>
        private FengFrameGroup Find(FengFrameKind kind, string key)
        {
            if (library == null || string.IsNullOrEmpty(key))
            {
                return null;
            }

            FengFrameGroup group;
            if (!library.TryGetGroup(kind, key, out group) || group == null)
            {
                return null;
            }

            return directoryExists(group.AbsoluteDir) ? group : null;
        }
    }
}
