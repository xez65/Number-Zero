using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace FengChuanXiangFrames.Editor
{
    /// <summary>
    /// Edit-mode (no play mode) exercise of FengFrameSequencer against the real
    /// baked library, using a recording presenter so the assertions are about
    /// sequencing rather than about UI. Every step is appended to the shared
    /// verification report.
    /// </summary>
    public static class FengFrameLogicSelfCheck
    {
        private const float Step = 1f / 30f;

        /// <summary>
        /// Records every presenter call so the checks can assert that frames and
        /// cross fades actually reach the presentation layer.
        /// </summary>
        private sealed class RecordingPresenter : IFengFramePresenter
        {
            public int DrawCalls;
            public int NullDrawCalls;
            public int CrossFadeStarts;
            public int FadeSteps;
            public int Resets;
            public FengFrameGroup LastGroup;
            public int LastFrame = -1;
            public Texture2D LastTexture;

            public void DrawFrame(FengFrameGroup group, int frame, Texture2D texture)
            {
                DrawCalls++;
                LastGroup = group;
                LastFrame = frame;
                LastTexture = texture;
                if (texture == null)
                {
                    NullDrawCalls++;
                }
            }

            public void BeginCrossFade(Texture2D outgoing, float seconds)
            {
                CrossFadeStarts++;
            }

            public void StepCrossFade(float seconds)
            {
                FadeSteps++;
            }

            public void ResetPresentation()
            {
                Resets++;
            }
        }

        public static void Run(StringBuilder report, ref int passed, ref int failed)
        {
            FengFrameLibrary library;
            string error;
            if (!FengFrameLibrary.TryLoad(out library, out error))
            {
                Check(report, "logic self-check can load the library", false, error,
                    ref passed, ref failed);
                return;
            }

            var presenter = new RecordingPresenter();
            var sequencer = new FengFrameSequencer(library, presenter);

            FengFrameGroup motion = library.FindGroup(FengFrameKind.Motion, "soyo_idle01")
                                    ?? library.Groups[0];
            FengFrameGroup expression = FirstRampExpression(library);

            Check(report, "unknown motion key is rejected",
                !sequencer.PlayMotion("this-group-does-not-exist") &&
                sequencer.FailedLookups == 1,
                "failedLookups=" + sequencer.FailedLookups, ref passed, ref failed);

            sequencer.PlayMotion(motion.Name, true, 0f);
            Check(report, "play motion selects " + motion.Name,
                sequencer.CurrentGroup == motion && sequencer.CurrentFrame == 0 &&
                sequencer.Phase == FengFramePhase.Motion,
                sequencer.DescribeState(), ref passed, ref failed);
            Check(report, "first motion frame reached the presenter",
                presenter.DrawCalls >= 1 && presenter.LastTexture != null,
                "drawCalls=" + presenter.DrawCalls, ref passed, ref failed);

            int frameBefore = sequencer.CurrentFrame;
            for (int i = 0; i < 30; i++)
            {
                sequencer.Tick(Step);
            }

            int advanced = sequencer.CurrentFrame - frameBefore;
            Check(report, "30 ticks at 1/30 s advance one second of frames",
                advanced >= 29 && advanced <= 31,
                "advanced " + frameBefore + " -> " + sequencer.CurrentFrame,
                ref passed, ref failed);
            Check(report, "ticking draws a real texture every step",
                presenter.NullDrawCalls == 0 && presenter.DrawCalls > 30,
                "drawCalls=" + presenter.DrawCalls + " null=" + presenter.NullDrawCalls,
                ref passed, ref failed);
            // A repeat of one exact (group, frame) request has to be served from the
            // window: one extra hit, no extra miss, same instance. A bare
            // "CacheHits > 0" would pass even while the window thrashed.
            library.ClearCache();
            Texture2D loaded = library.GetFrame(motion, 0);
            long hitsBeforeRepeat = library.CacheHits;
            long missesBeforeRepeat = library.CacheMisses;
            Texture2D repeat = library.GetFrame(motion, 0);
            Check(report, "repeating one exact frame request is served from the cache",
                loaded != null && ReferenceEquals(loaded, repeat) &&
                library.CacheHits == hitsBeforeRepeat + 1 &&
                library.CacheMisses == missesBeforeRepeat &&
                library.LoadFailures == 0,
                "hits " + hitsBeforeRepeat + "->" + library.CacheHits +
                " misses " + missesBeforeRepeat + "->" + library.CacheMisses,
                ref passed, ref failed);

            if (expression != null)
            {
                int motionFrameWhenPaused = sequencer.MotionFrame;
                sequencer.PlayExpression(expression.Name, 0.2f);
                Check(report, "play expression switches to " + expression.Name,
                    sequencer.CurrentGroup == expression &&
                    sequencer.Phase == FengFramePhase.ExpressionIn &&
                    sequencer.CurrentFrame == 0,
                    sequencer.DescribeState(), ref passed, ref failed);
                Check(report, "expression entry used a cross fade",
                    presenter.CrossFadeStarts >= 1,
                    "crossFadeStarts=" + presenter.CrossFadeStarts, ref passed, ref failed);

                int rampFrames = Mathf.Max(1, expression.Data.rampFrames + 1);
                for (int i = 0; i < rampFrames + 3; i++)
                {
                    sequencer.Tick(Step);
                }

                Check(report, "expression ramp pins the last held frame",
                    sequencer.Phase == FengFramePhase.ExpressionHold &&
                    sequencer.IsHolding &&
                    sequencer.CurrentFrame == expression.FrameCount - 1,
                    sequencer.DescribeState() + " frameCount=" + expression.FrameCount,
                    ref passed, ref failed);

                int drawnBeforeClear = presenter.DrawCalls;
                sequencer.ClearExpression(0.2f);
                for (int i = 0; i < rampFrames + 6; i++)
                {
                    sequencer.Tick(Step);
                }

                Check(report, "clearing the expression walks back to the motion",
                    sequencer.Phase == FengFramePhase.Motion &&
                    sequencer.CurrentGroup == motion,
                    sequencer.DescribeState(), ref passed, ref failed);
                Check(report, "fade out redrew frames on the way back",
                    presenter.DrawCalls > drawnBeforeClear,
                    "drawCalls=" + presenter.DrawCalls, ref passed, ref failed);
                Check(report, "motion resumes from where it paused",
                    sequencer.MotionFrame > motionFrameWhenPaused,
                    "paused@" + motionFrameWhenPaused + " now@" + sequencer.MotionFrame,
                    ref passed, ref failed);

                // Regression: a default-argument ClearExpression used to coerce its
                // -1 fade to 0 and store that, so every later default-fade switch
                // became a hard cut. The configured fade must survive it.
                sequencer.PlayExpression(expression.Name, 0.35f);
                float configuredFade = sequencer.CrossFadeSeconds;
                for (int i = 0; i < rampFrames + 3; i++)
                {
                    sequencer.Tick(Step);
                }

                sequencer.ClearExpression();
                for (int i = 0; i < rampFrames + 6; i++)
                {
                    sequencer.Tick(Step);
                }

                Check(report, "default-argument clear keeps the configured cross fade",
                    configuredFade > 0.3f &&
                    Mathf.Abs(sequencer.CrossFadeSeconds - configuredFade) < 0.0001f &&
                    sequencer.Phase == FengFramePhase.Motion &&
                    sequencer.CurrentGroup == motion,
                    "configured=" + configuredFade + " now=" + sequencer.CrossFadeSeconds +
                    " " + sequencer.DescribeState(), ref passed, ref failed);
            }
            else
            {
                Check(report, "a ramped expression exists to test", false,
                    "none found", ref passed, ref failed);
            }

            // Finite, non-looping motion must stop on its last frame.
            sequencer.PlayMotion(motion.Name, false, 0f);
            for (int i = 0; i < motion.FrameCount + 5; i++)
            {
                sequencer.Tick(Step);
            }

            Check(report, "non-looping motion holds its final frame",
                sequencer.IsHolding && sequencer.CurrentFrame == motion.FrameCount - 1,
                sequencer.DescribeState(), ref passed, ref failed);

            Check(report, "cache stayed inside its window",
                library.CachedFrameCount <= library.CacheCapacity,
                library.CachedFrameCount + "/" + library.CacheCapacity +
                " evictions=" + library.CacheEvictions, ref passed, ref failed);

            report.AppendLine("logicCounters " + sequencer.DescribeState() +
                              " draws=" + presenter.DrawCalls +
                              " fades=" + presenter.CrossFadeStarts +
                              " ticks=" + sequencer.Ticks);
            Debug.Log("FENG_FRAME_LOGIC " + sequencer.DescribeState() + " draws=" +
                      presenter.DrawCalls);
        }

        private static FengFrameGroup FirstRampExpression(FengFrameLibrary library)
        {
            foreach (FengFrameGroup group in library.Groups)
            {
                if (group.IsExpression && group.Data.rampFrames > 0 && group.FrameCount > 2)
                {
                    return group;
                }
            }

            return null;
        }

        private static void Check(
            StringBuilder report,
            string label,
            bool condition,
            string detail,
            ref int passed,
            ref int failed)
        {
            if (condition)
            {
                passed++;
            }
            else
            {
                failed++;
            }

            report.AppendLine((condition ? "PASS " : "FAIL ") + "logic :: " + label +
                              " :: " + detail);
            if (!condition)
            {
                Debug.LogWarning("FENG_FRAME_VERIFY FAIL logic :: " + label + " :: " + detail);
            }
        }
    }
}
