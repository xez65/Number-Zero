using System;
using System.Collections.Generic;
using UnityEngine;

namespace FengChuanXiangFrames
{
    public enum FengFramePhase
    {
        Idle = 0,
        Motion = 1,
        ExpressionIn = 2,
        ExpressionHold = 3,
        ExpressionOut = 4
    }

    /// <summary>
    /// Where decoded frames go. Kept as an interface so the playback logic can be
    /// driven head-less by an EditMode self-check with a recording stub, while the
    /// MonoBehaviour shell supplies a real UI presenter.
    /// </summary>
    public interface IFengFramePresenter
    {
        /// <summary>Show a frame on the visible layer.</summary>
        void DrawFrame(FengFrameGroup group, int frame, Texture2D texture);

        /// <summary>
        /// Start a cross fade: the incoming sequence is drawn on the top layer,
        /// whose opacity rises from zero while the previous frame stays visible
        /// underneath.
        /// </summary>
        void BeginCrossFade(Texture2D outgoing, float seconds);

        /// <summary>Advance the running cross fade by one tick.</summary>
        void StepCrossFade(float seconds);

        /// <summary>Drop any pending fade artefacts and show one frame plainly.</summary>
        void ResetPresentation();
    }

    /// <summary>
    /// Pure playback state machine over the baked frame library.
    ///
    /// Motion groups are finite one-shot sequences (the index marks none of them
    /// as looping), so the default end behaviour is to hold the last frame;
    /// looping is opt-in. Expression groups are baked as 15 ramp frames plus one
    /// held frame, so playing one forward and then pinning the last frame already
    /// reproduces the Cubism fade-in; clearing it replays the same frames
    /// backwards, which reproduces the fade-out without any runtime deformation.
    /// Because every baked frame is a complete image, showing an expression
    /// necessarily pauses the motion underneath - that limitation is stated in
    /// the paper and is not hidden here.
    /// </summary>
    public sealed class FengFrameSequencer
    {
        private const float MaxCatchUpSeconds = 0.15f;

        private readonly FengFrameLibrary _library;
        private readonly IFengFramePresenter _presenter;

        private FengFrameGroup _current;
        private int _currentFrame;
        private FengFrameGroup _motionGroup;
        private int _motionFrame;
        private float _accumulator;
        private bool _currentLoops;
        private bool _motionLoops;
        private float _crossFadeSeconds = DefaultCrossFadeSeconds;

        public const float DefaultCrossFadeSeconds = 0.15f;

        public FengFrameSequencer(FengFrameLibrary library, IFengFramePresenter presenter)
        {
            if (library == null)
            {
                throw new ArgumentNullException("library");
            }

            if (presenter == null)
            {
                throw new ArgumentNullException("presenter");
            }

            _library = library;
            _presenter = presenter;
        }

        public FengFramePhase Phase { get; private set; }
        public FengFrameGroup CurrentGroup { get { return _current; } }
        public int CurrentFrame { get { return _currentFrame; } }
        public FengFrameGroup MotionGroup { get { return _motionGroup; } }
        public int MotionFrame { get { return _motionFrame; } }
        public bool IsHolding { get; private set; }
        public float CrossFadeSeconds { get { return _crossFadeSeconds; } }
        public long FrameAdvances { get; private set; }
        public long Ticks { get; private set; }
        public int MotionPlays { get; private set; }
        public int ExpressionPlays { get; private set; }
        public int ExpressionClears { get; private set; }
        public int FailedLookups { get; private set; }

        public double CurrentFrameSeconds
        {
            get
            {
                return _current == null ? 0.0 : 1.0 / _current.Fps;
            }
        }

        /// <summary>
        /// Play a motion group. Returns false when the key is unknown, leaving the
        /// current sequence untouched.
        /// </summary>
        public bool PlayMotion(string keyOrSlug, bool loop = false, float crossFadeSeconds = -1f)
        {
            FengFrameGroup group;
            if (!_library.TryGetGroup(FengFrameKind.Motion, keyOrSlug, out group))
            {
                FailedLookups++;
                Debug.LogWarning("FengFrameSequencer: no motion group named " + keyOrSlug);
                return false;
            }

            _motionGroup = group;
            _motionFrame = 0;
            _motionLoops = loop;
            MotionPlays++;
            SwitchTo(group, 0, FengFramePhase.Motion, loop, crossFadeSeconds);
            return true;
        }

        /// <summary>
        /// Layer an expression on top of the paused motion: play its baked ramp
        /// forward, then pin the final frame.
        /// </summary>
        public bool PlayExpression(string keyOrSlug, float crossFadeSeconds = -1f)
        {
            FengFrameGroup group;
            if (!_library.TryGetGroup(FengFrameKind.Expression, keyOrSlug, out group))
            {
                FailedLookups++;
                Debug.LogWarning("FengFrameSequencer: no expression group named " + keyOrSlug);
                return false;
            }

            ExpressionPlays++;
            SwitchTo(group, 0, FengFramePhase.ExpressionIn, false, crossFadeSeconds);
            return true;
        }

        /// <summary>
        /// Replay the current expression backwards, then hand the screen back to
        /// the motion where it was paused.
        /// </summary>
        public bool ClearExpression(float crossFadeSeconds = -1f)
        {
            if (_current == null || !_current.IsExpression ||
                Phase == FengFramePhase.ExpressionOut)
            {
                return false;
            }

            ExpressionClears++;
            Phase = FengFramePhase.ExpressionOut;

            // The ramp is pinned via IsHolding when the expression settles; Tick
            // returns early while holding, so releasing the hold is what actually
            // lets the fade-out walk backwards and hand the screen back.
            IsHolding = false;
            _accumulator = 0f;
            _currentFrame = Mathf.Clamp(_currentFrame, 0, _current.FrameCount - 1);

            // A negative argument means "keep the configured fade", exactly as in
            // SwitchTo. Coercing it to 0 here would wipe the field permanently and
            // turn every later default-fade switch into a hard cut.
            if (crossFadeSeconds >= 0f)
            {
                SetFade(crossFadeSeconds);
            }

            return true;
        }

        public void Stop()
        {
            Phase = FengFramePhase.Idle;
            IsHolding = true;
            _accumulator = 0f;
        }

        /// <summary>
        /// Advance the sequence. Called from the shell's Update, and directly by
        /// the EditMode self-check so the logic can be verified without play mode.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (_current == null || deltaTime <= 0f)
            {
                return;
            }

            Ticks++;
            _presenter.StepCrossFade(deltaTime);

            if (IsHolding)
            {
                return;
            }

            double frameSeconds = 1.0 / _current.Fps;
            _accumulator += deltaTime;
            if (_accumulator > MaxCatchUpSeconds)
            {
                _accumulator = (float)frameSeconds;
            }

            int steps = 0;
            while (_accumulator >= frameSeconds && steps < 6)
            {
                _accumulator -= (float)frameSeconds;
                steps++;
                AdvanceOne();
            }

            if (_current != null)
            {
                ShowCurrent();
            }
        }

        public string DescribeState()
        {
            return "FENG_FRAME_STATE phase=" + Phase +
                   " group=" + (_current == null ? "<none>" : _current.Name) +
                   " kind=" + (_current == null ? "-" : _current.Kind.ToString()) +
                   " frame=" + _currentFrame +
                   "/" + (_current == null ? 0 : _current.FrameCount) +
                   " holding=" + IsHolding +
                   " motion=" + (_motionGroup == null ? "<none>" : _motionGroup.Name) +
                   "@" + _motionFrame;
        }

        private void SwitchTo(
            FengFrameGroup group,
            int startFrame,
            FengFramePhase phase,
            bool loop,
            float crossFadeSeconds)
        {
            Texture2D outgoing = _current == null
                ? null
                : _library.GetFrame(_current, _currentFrame);

            _current = group;
            _currentFrame = Mathf.Clamp(startFrame, 0, Mathf.Max(0, group.FrameCount - 1));
            Phase = phase;
            _currentLoops = loop;
            _accumulator = 0f;
            IsHolding = false;

            float fade = crossFadeSeconds >= 0f ? crossFadeSeconds : _crossFadeSeconds;
            _crossFadeSeconds = crossFadeSeconds >= 0f ? crossFadeSeconds : _crossFadeSeconds;

            Texture2D incoming = _library.GetFrame(_current, _currentFrame);
            if (outgoing == null || fade <= 0f)
            {
                _presenter.ResetPresentation();
            }
            else
            {
                _presenter.BeginCrossFade(outgoing, fade);
            }

            ShowCurrent();
        }

        private void AdvanceOne()
        {
            FrameAdvances++;

            if (Phase == FengFramePhase.ExpressionIn)
            {
                if (_currentFrame >= _current.FrameCount - 1)
                {
                    Phase = FengFramePhase.ExpressionHold;
                    IsHolding = true;
                    return;
                }

                _currentFrame++;
                return;
            }

            if (Phase == FengFramePhase.ExpressionOut)
            {
                if (_currentFrame <= 0)
                {
                    FengFrameGroup back = _motionGroup;
                    if (back == null)
                    {
                        Phase = FengFramePhase.Idle;
                        IsHolding = true;
                        return;
                    }

                    int backFrame = Mathf.Clamp(_motionFrame, 0, back.FrameCount - 1);
                    SwitchTo(back, backFrame, FengFramePhase.Motion, _motionLoops, -1f);
                    return;
                }

                _currentFrame--;
                return;
            }

            // Motion (and any unexpected phase) walks forward.
            if (_currentFrame >= _current.FrameCount - 1)
            {
                if (_currentLoops)
                {
                    _currentFrame = 0;
                    return;
                }

                if (_current.IsExpression)
                {
                    Phase = FengFramePhase.ExpressionHold;
                }

                IsHolding = true;
                _motionFrame = _currentFrame;
                return;
            }

            _currentFrame++;
            if (_current == _motionGroup)
            {
                _motionFrame = _currentFrame;
            }
        }

        private void ShowCurrent()
        {
            Texture2D texture = _library.GetFrame(_current, _currentFrame);
            if (texture != null)
            {
                _presenter.DrawFrame(_current, _currentFrame, texture);
            }
        }

        private void SetFade(float seconds)
        {
            if (seconds >= 0f)
            {
                _crossFadeSeconds = seconds;
            }
        }
    }
}
