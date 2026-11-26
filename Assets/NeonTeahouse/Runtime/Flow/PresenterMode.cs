namespace NeonTeahouse.Flow
{
    /// <summary>
    /// Which character route is primary. spec 3.8's global half of "随时可换".
    ///
    /// FramePrimary is the ladder Day 1 shipped on (frame over Cubism over static) and the
    /// default, so a save that has never seen this field boots exactly as it did before the field
    /// existed. Day1PresenterChain turns a stored value into that nesting and
    /// Day1Bootstrap.RebuildPresenterChain reads it - at boot, on every accepted settings commit
    /// and on 开始新游戏 - so a save edited to 1 boots on the real-time model and a runtime
    /// switch reaches the same path. No control on the settings panel selects a route: the panel
    /// is a byte-for-byte parity surface with the web, which has no notion of a render backend.
    /// CharacterPresenterRouter asks CanServe per cue, and the frame backend already accepts
    /// tagged cues through ITaggableCharacterPresenter. CubismPrimary names the real-time model
    /// route; the model itself is wired - moc3, prefab and four clips - while an arbitrary tag
    /// still has no playback channel on it. StaticOnly names the diagnostic route: one portrait,
    /// no motion, handed back on its own because a router would hide the only presenter it has.
    /// </summary>
    public enum PresenterMode
    {
        FramePrimary = 0,
        CubismPrimary = 1,
        StaticOnly = 2
    }
}
