using System;
using System.Collections.Generic;
using FengChuanXiangFrames;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The frame backend's half of spec 3.8's tag seam. The presenter rows require this worktree's
    /// bake (measured 2026-09-25: 4 motion groups + 2 expression groups, every listed directory
    /// present), so a failed build or missing Day 1 tag fails with a non-empty diagnostic. The two
    /// direct-index rows still Assert.Ignore on a machine without the bake; this gate requires all
    /// eight rows to pass on this machine.
    /// </summary>
    [Ignore("Retired pre-Scheme-B external 849 MiB FengChuanXiang _bake/out frame library excluded from portable repository.")]
    public sealed class Day1FrameTagRouteTests
    {
        private static readonly string[] Day1MotionTags =
        {
            "soyo_idle01", "soyo_thinking01", "soyo_odoodo01", "soyo_bye01",
        };

        [Test]
        public void FramePresenter_ImplementsTheTagSurface()
        {
            Assert.That(
                typeof(ITaggableCharacterPresenter)
                    .IsAssignableFrom(typeof(FengFrameCharacterPresenter)),
                Is.True,
                "the bake is the backend Day 1 actually plays, so it is the one that has to answer " +
                "for a tag");
        }

        [Test]
        public void AnUnbuiltPresenter_ServesNothing_AndRecordsNothing()
        {
            // The order the router relies on: a tier that is not on screen is not refusing, and it
            // must not pretend to have an answer either. TagIndex is deliberately set to a fake that
            // would serve anything, so this row can only pass on the readiness guard.
            var host = new GameObject("Day1FrameTagRouteTests");
            try
            {
                var presenter = host.AddComponent<FengFrameCharacterPresenter>();
                presenter.TagIndex = new FakeTagIndex
                {
                    Motions = new HashSet<string>(Day1MotionTags, StringComparer.Ordinal),
                };

                Assert.That(presenter.IsReady, Is.False);
                Assert.That(presenter.CanServe("soyo_idle01"), Is.False);

                presenter.PlayTaggedMotion("soyo_idle01", true);
                presenter.PlayTaggedExpression("soyo_smile01");

                Assert.That(presenter.TagDecisions, Is.Empty,
                    "an unbuilt presenter is not a gap - the router routes around it without " +
                    "asking, so it must not fill the ledger with lines nobody acted on");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ABuiltPresenter_WhenDeactivated_ServesNothing_AndIgnoresTaggedPlayback()
        {
            var presenter = Build(out var canvas);
            if (presenter == null)
            {
                return;
            }

            try
            {
                Assert.That(presenter.IsReady, Is.True, presenter.BuildReport);
                Assert.That(presenter.CanServe("soyo_idle01"), Is.True);
                presenter.PlayTaggedMotion("soyo_idle01", true);
                Assert.That(presenter.CurrentCue, Is.EqualTo("soyo_idle01"));

                // TryBuild puts the real player under the supplied canvas, not under the host.
                // Its public sequencer counters distinguish no playback from an unchanged cue.
                var player = canvas.GetComponentInChildren<FengChuanXiangFramePlayer>(true);
                Assert.That(player, Is.Not.Null);
                var sequencer = player.Sequencer;
                Assert.That(sequencer, Is.Not.Null);
                var motionPlays = sequencer.MotionPlays;
                var expressionPlays = sequencer.ExpressionPlays;

                presenter.gameObject.SetActive(false);

                Assert.DoesNotThrow(() =>
                    presenter.PlayTaggedMotion("soyo_thinking01", false));
                Assert.DoesNotThrow(() =>
                    presenter.PlayTaggedExpression("soyo_smile01"));
                Assert.DoesNotThrow(() =>
                    presenter.PlayTaggedMotion("missing_motion_tag", false));
                Assert.DoesNotThrow(() =>
                    presenter.PlayTaggedExpression("missing_expression_tag"));
                Assert.That(presenter.IsReady, Is.False);
                Assert.That(presenter.CanServe("soyo_idle01"), Is.False);
                Assert.That(presenter.CurrentCue, Is.EqualTo("soyo_idle01"));
                Assert.That(sequencer.MotionPlays, Is.EqualTo(motionPlays));
                Assert.That(sequencer.ExpressionPlays, Is.EqualTo(expressionPlays));
                Assert.That(presenter.TagDecisions, Is.Empty,
                    "a deactivated presenter is unavailable, not a missing-tag gap");
            }
            finally
            {
                Destroy(presenter, canvas);
            }
        }

        [Test]
        public void TryBuild_WiresTheIndexFromThePlayerItAlreadyOwns()
        {
            var presenter = Build(out var canvas);
            if (presenter == null)
            {
                return;
            }

            try
            {
                Assert.That(presenter.IsReady, Is.True, presenter.BuildReport);
                Assert.That(
                    presenter.TagIndex,
                    Is.InstanceOf<FengFrameBakeTagIndex>(),
                    "the frame player already loaded the index, so the presenter must reuse it " +
                    "rather than read unity_index.json a second time");
            }
            finally
            {
                Destroy(presenter, canvas);
            }
        }

        [Test]
        public void AReadyPresenter_ServesTheFourDayOneMotionTags()
        {
            var presenter = Build(out var canvas);
            if (bakeGuard(presenter))
            {
                return;
            }

            try
            {
                foreach (var tag in Day1MotionTags)
                {
                    Assert.That(
                        presenter.CanServe(tag),
                        Is.True,
                        "measured 2026-09-25 as present in the worktree bake: " + tag);
                }

                presenter.PlayTaggedMotion("soyo_thinking01", false);
                Assert.That(presenter.CurrentCue, Is.EqualTo("soyo_thinking01"));
                Assert.That(presenter.TagDecisions, Is.Empty);

                presenter.PlayTaggedMotion("soyo_idle01", true);
                Assert.That(presenter.CurrentCue, Is.EqualTo("soyo_idle01"));
                Assert.That(presenter.TagDecisions, Is.Empty);
            }
            finally
            {
                Destroy(presenter, canvas);
            }
        }

        [Test]
        public void ATagTheBakeDoesNotHave_IsOneGapLineAndNotAnException()
        {
            var presenter = Build(out var canvas);
            if (bakeGuard(presenter))
            {
                return;
            }

            try
            {
                // eri_smile01 is absent from the shipped index, so it is the honest shape of
                // "a cue table row pointing at frames we chose not to copy".
                Assert.That(presenter.CanServe("eri_smile01"), Is.False);

                presenter.PlayTaggedExpression("eri_smile01");
                presenter.PlayTaggedExpression("eri_smile01");

                Assert.That(presenter.TagDecisions.Count, Is.EqualTo(1));
                Assert.That(presenter.TagDecisions[0], Does.Contain("eri_smile01"));
                Assert.That(presenter.TagDecisions[0], Does.Contain("expression"));
                Assert.That(
                    presenter.CurrentCue,
                    Is.EqualTo("<none>"),
                    "a refused accent may not even rename the cue on screen. The literal is " +
                    "`\"<none>\"` rather than an idle key because this row never plays a motion: " +
                    "currentCue only leaves its initialiser in PlayIdle/PlayGesture " +
                    "(FengFrameCharacterPresenter.cs:193,221), and a refused accent touches neither.");
            }
            finally
            {
                Destroy(presenter, canvas);
            }
        }

        [Test]
        public void TheIndex_AcceptsBothExpressionSpellings_AndKeepsKindsApart()
        {
            if (!FengFrameBakeTagIndex.TryCreate(out var index, out var error))
            {
                Assert.Ignore("no bake index on this machine: " + error);
                return;
            }

            Assert.That(index.HasExpression("soyo_smile01"), Is.True,
                "the tag spelling the cue table writes (model3 .exp3.json Name)");
            Assert.That(index.HasExpression("exp_soyo_smile01"), Is.True,
                "the bake's own directory name, which the extraction leg may copy straight from web");
            Assert.That(index.HasMotion("soyo_idle01"), Is.True);

            FengFrameLibrary library;
            Assert.That(FengFrameLibrary.TryLoad(out library, out error), Is.True, error);
            FengFrameGroup expressionOnly = null;
            FengFrameGroup motionOnly = null;
            foreach (var candidate in library.Groups)
            {
                if (candidate.Kind == FengFrameKind.Expression)
                {
                    FengFrameGroup motion;
                    if (!library.TryGetGroup(FengFrameKind.Motion, candidate.Name, out motion))
                    {
                        expressionOnly = candidate;
                    }
                }
                else if (candidate.Kind == FengFrameKind.Motion)
                {
                    FengFrameGroup expression;
                    if (!library.TryGetGroup(FengFrameKind.Expression, candidate.Name, out expression))
                    {
                        motionOnly = candidate;
                    }
                }

                if (expressionOnly != null && motionOnly != null)
                {
                    break;
                }
            }

            Assert.That(expressionOnly, Is.Not.Null,
                "the loaded index must expose at least one expression-only group");
            Assert.That(motionOnly, Is.Not.Null,
                "the loaded index must expose at least one motion-only group");
            Assert.That(index.HasExpression(expressionOnly.Name), Is.True);
            Assert.That(index.HasMotion(expressionOnly.Name), Is.False,
                "an expression-only name must not answer as a motion");
            Assert.That(index.HasMotion(motionOnly.Name), Is.True);
            Assert.That(index.HasExpression(motionOnly.Name), Is.False,
                "a motion-only name must not answer as an expression");
            Assert.That(index.HasExpression("eri_smile01"), Is.False,
                "eri has no baked group in the loaded index");
            Assert.That(index.HasMotion(null), Is.False);
            Assert.That(index.HasMotion(string.Empty), Is.False);
        }

        [Test]
        public void AGroupListedInTheIndex_ButNotOnDisk_AnswersAsAbsent()
        {
            if (!FengFrameLibrary.TryLoad(out var library, out var error))
            {
                Assert.Ignore("no bake index on this machine: " + error);
                return;
            }

            var offline = new FengFrameBakeTagIndex(
                library,
                path => false);

            Assert.That(offline.HasMotion("soyo_idle01"), Is.False);
            Assert.That(offline.HasExpression("soyo_smile01"), Is.False);

            // The other half of the same rule: with the real Directory.Exists the answer is yes,
            // which is what makes the injected delegate the only moving part in this row.
            var online = new FengFrameBakeTagIndex(library);
            Assert.That(online.HasMotion("soyo_idle01"), Is.True);
        }

        private static FengFrameCharacterPresenter Build(out Canvas canvas)
        {
            var host = new GameObject("Day1FrameTagRouteTests");
            var canvasHost = new GameObject("Day1FrameTagRouteTestsCanvas");
            canvas = canvasHost.AddComponent<Canvas>();
            var presenter = host.AddComponent<FengFrameCharacterPresenter>();
            if (!presenter.TryBuild(canvas))
            {
                var report = presenter.BuildReport;
                if (string.IsNullOrEmpty(report))
                {
                    report = "BuildReport was empty";
                }
                UnityEngine.Object.DestroyImmediate(canvasHost);
                UnityEngine.Object.DestroyImmediate(host);
                Assert.Fail(
                    "the frame bake is unavailable in this EditMode run: " + report);
                return null;
            }

            return presenter;
        }

        private static bool bakeGuard(FengFrameCharacterPresenter presenter)
        {
            if (presenter == null)
            {
                return true;
            }

            if (!presenter.CanServe("soyo_idle01"))
            {
                var report = presenter.BuildReport;
                if (string.IsNullOrEmpty(report))
                {
                    report = "BuildReport was empty";
                }
                UnityEngine.Object.DestroyImmediate(presenter.gameObject);
                Assert.Fail("the bake answered no Day 1 tag: " + report);
                return true;
            }

            return false;
        }

        private static void Destroy(
            FengFrameCharacterPresenter presenter,
            Canvas canvas)
        {
            if (presenter != null)
            {
                UnityEngine.Object.DestroyImmediate(presenter.gameObject);
            }

            if (canvas != null)
            {
                UnityEngine.Object.DestroyImmediate(canvas.gameObject);
            }
        }

        private sealed class FakeTagIndex : IFengFrameTagIndex
        {
            public HashSet<string> Motions = new HashSet<string>();
            public HashSet<string> Expressions = new HashSet<string>();

            public bool HasMotion(string tag)
            {
                return tag != null && Motions.Contains(tag);
            }

            public bool HasExpression(string tag)
            {
                return tag != null && Expressions.Contains(tag);
            }

            public string ResolveExpressionSlug(string tag)
            {
                if (tag == null)
                {
                    return null;
                }

                return Expressions.Contains(tag)
                    ? tag
                    : Expressions.Contains("exp_" + tag) ? "exp_" + tag : null;
            }

            public string BuildReport => "fake index";
        }
    }
}
