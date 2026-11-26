namespace NeonTeahouse.UI
{
    /// <summary>
    /// Spec 3.8 ruling 2: the cue vocabulary the Day 1 contract carries is three expression values
    /// and four gesture values, while the assets behind the character have 218 expression groups and
    /// 397 motion groups (measured 2026-09-25 over FengChuanXiang.model3.json,
    /// tmp/stage12-multi-day-base-20260925/tag-namespace-crosscheck-stage12-plan.txt). Days 2-4 need
    /// a cue per line of script, so the cue has to be named by the asset, not by an enum.
    ///
    /// This arrives as a SECOND, OPTIONAL interface rather than as members on ICharacterPresenter on
    /// purpose: widening that interface would force CharacterPresenterRouter, the existing test fake
    /// and the Stage 9/10 rows to change, and this batch's gate is that Day 1's cases stay green
    /// untouched. A presenter that does not implement this surface is not broken - it simply cannot
    /// be handed a tag, and CharacterPresenterRouter treats that as a refusal per cue.
    ///
    /// TAG SPELLING (see the third premise at the head of Group C): a motion tag is a model3 Motion
    /// group id ("soyo_idle01"), an expression tag is a .exp3.json Name ("soyo_smile01") and NOT the
    /// bake's exp_-prefixed directory name. Both backends must accept both spellings for an
    /// expression, because the extraction leg copies tags out of the web's file names.
    ///
    /// No method here may throw for an unknown tag. The answer to that tag is CanServe == false and,
    /// if someone plays it anyway, one logged line - a cue table row pointing at a missing asset is a
    /// content gap to be read off the ledger, not an exception that ends the night.
    /// </summary>
    public interface ITaggableCharacterPresenter
    {
        /// <summary>
        /// Whether this presenter has the asset for <paramref name="tag">tag</paramref> right now.
        /// An implementing leaf folds its own readiness in and answers false while it is not ready,
        /// so a caller never has to ask the two questions in the right order; the router still
        /// checks <see cref="ICharacterPresenter.IsReady"/> first, because a presenter that is off
        /// screen must not even be consulted.
        /// </summary>
        bool CanServe(string tag);

        /// <summary>
        /// Plays the motion the tag names. <paramref name="loop">loop</paramref> mirrors the bake's
        /// own distinction - an idle group loops, a gesture group holds its last frame and the
        /// presenter hands the screen back - so it cannot be inferred from the tag.
        /// </summary>
        void PlayTaggedMotion(string tag, bool loop);

        /// <summary>
        /// Puts the expression the tag names on screen. Both routes treat this as an accent that
        /// arrives and leaves (the frame route for the reason stated in
        /// <see cref="FengFrameCharacterPresenter"/>, the Cubism route because the shipped fade
        /// controller holds expressions the same way), so this is not a mode the character stays in.
        /// </summary>
        void PlayTaggedExpression(string tag);
    }
}
