using System;

namespace NeonTeahouse.Flow
{
    /// <summary>
    /// The player-facing switches that travel with the save.
    ///
    /// The web prototype keeps two of them, both on by default (main_extended.js:110),
    /// stores them in the same object as the story state (recordFields includes
    /// 'settings' at :222), backfills them when an older save carries no block (:283)
    /// and retires the whole save when one of them is not a boolean (:225). This build
    /// copies those rules and adds <see cref="volume"/>, which has no web counterpart:
    /// the demo never plays a sound. It exists because this build does, and it is
    /// registered as Unity-only in the parity matrix.
    /// </summary>
    [Serializable]
    public sealed class Day1Settings
    {
        /// <summary>
        /// <see cref="UnityEngine.AudioSource.volume"/> is a linear gain over 0..1, so
        /// the stored value stays on that scale rather than a percent the loader would
        /// have to convert.
        /// </summary>
        public const float MinimumVolume = 0f;
        public const float MaximumVolume = 1f;
        public const float DefaultVolume = 1f;

        public bool autosave = true;
        public bool tips = true;
        public float volume = DefaultVolume;
        // Last inside the settings block, which is the level this claim still lives at: the
        // campaign tail on Day1Snapshot means a cut at the root can no longer isolate an older
        // file, so this build replays one by dropping just this member (Day1PresenterModeTests).
        // 0 has to be the default value, so FramePrimary is 0 (spec 3.8: 默认 FramePrimary，与今天等价).
        public PresenterMode presenterMode = PresenterMode.FramePrimary;

        public PresenterMode PresenterMode => presenterMode;

        public bool AutoSave => autosave;

        public bool Tips => tips;

        /// <summary>
        /// The gain to hand to the audio graph. Clamped on the way out as well as on
        /// the way in: a file that got past the loader with a wild value must not be
        /// able to push an AudioSource out of range.
        /// </summary>
        public float VolumeForAudio =>
            Math.Max(MinimumVolume, Math.Min(MaximumVolume, volume));

        /// <summary>
        /// A settings block that can be handed to the flow, the store or the view
        /// without the receiver sharing the stored values.
        /// </summary>
        public Day1Settings Clone()
        {
            return (Day1Settings)MemberwiseClone();
        }

        /// <summary>
        /// Value equality, so the caller can tell a deliberate change from a control
        /// the player touched and left where it was. Compares the clamped gain: two
        /// raw values that drive the same AudioSource are the same setting.
        /// </summary>
        public bool SameAs(Day1Settings other)
        {
            return other != null &&
                autosave == other.autosave &&
                tips == other.tips &&
                VolumeForAudio.Equals(other.VolumeForAudio) &&
                presenterMode == other.presenterMode;
        }

        /// <summary>
        /// Pulls <see cref="volume"/> into the AudioSource range and <see cref="presenterMode"/>
        /// back onto a defined route, and reports whether either had to move. Day1Flow calls this
        /// on the block a command brings and discards the reading, so today the report's only
        /// consumers are the two readings in Day1PresenterModeTests: a clean block answering no
        /// change, and a hand-edited route answering the fold.
        /// </summary>
        public bool Normalise()
        {
            var changed = false;
            var clamped = Math.Max(MinimumVolume, Math.Min(MaximumVolume, volume));
            if (!clamped.Equals(volume))
            {
                volume = clamped;
                changed = true;
            }

            // A hand-edited file can put any number here. The route is stored and compared as an
            // int, so an undefined one is a value no tier name matches: the day would run on
            // whatever the chain builder does with an unrecognised order. Fold it back to the
            // route that order is, and report the fold, the same way the volume is folded.
            if (!Enum.IsDefined(typeof(PresenterMode), presenterMode))
            {
                presenterMode = PresenterMode.FramePrimary;
                changed = true;
            }

            return changed;
        }
    }
}
