using System.Collections.Generic;
using NeonTeahouse.UI;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// Spec 3.8 ruling 3's second half: the tier switch is global, but a refusal is per cue. "We
    /// decided not to bake that 7 MB expression" must not cost the player the accent, and it must
    /// not read as a missing feature either - the router hands that one cue to the other side and
    /// writes the decision down, which is what the ledger's 路由可覆盖 column is made of.
    ///
    /// The fake presenters here are separate from the one in CharacterPresenterContractTests on
    /// purpose: those three rows pin the plain ladder and stay untouched (计划 0.2-2), and a tagged
    /// fake has to log the questions it was asked as well as the calls it received, which is a
    /// different shape.
    /// </summary>
    public sealed class Day1RouterTagRoutingTests
    {
        private const string MotionTag = "soyo_idle01";
        private const string ExpressionTag = "soyo_smile01";

        [Test]
        public void ThePlainLadder_IsStillExactlyWhatStage7Built()
        {
            // Nothing about the eight plain members may move because of this task - the Day 1
            // walkthrough drives the character through them and the screenshot gate compares the
            // result against the Stage 10 baseline.
            var ready = new FakeTaggable { Serves = { MotionTag } };
            var outer = new CharacterPresenterRouter(ready, new FakePlain());

            outer.Show();
            outer.PlayIdle();
            outer.PlayGesture(CharacterGesture.Listen);
            outer.SetExpression(CharacterExpression.Concerned);

            Assert.That(
                ready.Calls,
                Is.EqualTo(new[]
                {
                    "Show", "PlayIdle", "PlayGesture:Listen", "SetExpression:Concerned",
                }));
            Assert.That(outer.CueDecisions, Is.Empty,
                "a plain cue is not a routing decision and must not appear in the ledger");

            var down = new FakeTaggable { Ready = false };
            var inner = new CharacterPresenterRouter(down, new FakePlain());
            inner.Show();
            Assert.That(down.Calls, Is.EqualTo(new[] { "Hide" }));
        }

        [Test]
        public void ServingPrimary_ReceivesTheCue_AndTheFallbackIsNeverAsked()
        {
            var primary = new FakeTaggable { Serves = { MotionTag } };
            var fallback = new FakeTaggable { Serves = { MotionTag } };
            var router = new CharacterPresenterRouter(primary, fallback);

            router.PlayTaggedMotion(MotionTag, true);

            Assert.That(primary.Calls, Is.EqualTo(new[] { "motion:" + MotionTag + ":True" }));
            Assert.That(fallback.Calls, Is.Empty);
            Assert.That(fallback.Asked, Is.Empty,
                "the primary answered, so the fallback must not be consulted");
            Assert.That(router.CueDecisions, Is.Empty);
        }

        [Test]
        public void RefusingPrimary_HandsThatOneCueToTheFallback_WithOneLedgerLine()
        {
            var primary = new FakeTaggable { Serves = { MotionTag } };
            var fallback = new FakeTaggable { Serves = { ExpressionTag } };
            var router = new CharacterPresenterRouter(primary, fallback);

            router.PlayTaggedExpression(ExpressionTag);

            Assert.That(primary.Calls, Is.Empty);
            Assert.That(fallback.Calls, Is.EqualTo(new[] { "expression:" + ExpressionTag }));
            Assert.That(router.CueDecisions.Count, Is.EqualTo(1));
            Assert.That(router.CueDecisions[0], Does.StartWith("CharacterPresenterRouter: redirect"));
            Assert.That(router.CueDecisions[0], Does.Contain("expression"));
            Assert.That(router.CueDecisions[0], Does.Contain(ExpressionTag));
            Assert.That(router.CueDecisions[0], Does.Contain("primary cannot serve this tag"));
        }

        [Test]
        public void AnUnreadyPrimary_IsNeverConsultedForATag()
        {
            // A presenter whose GameObject is off is not refusing - it is not on screen. Asking it
            // would let a hidden tier answer for the picture the player is looking at.
            var primary = new FakeTaggable { Ready = false, Serves = { ExpressionTag } };
            var fallback = new FakeTaggable { Serves = { ExpressionTag } };
            var router = new CharacterPresenterRouter(primary, fallback);

            router.PlayTaggedExpression(ExpressionTag);

            Assert.That(primary.Asked, Is.Empty);
            Assert.That(primary.Calls, Is.Empty);
            Assert.That(fallback.Calls, Is.EqualTo(new[] { "expression:" + ExpressionTag }));
            Assert.That(router.CueDecisions.Count, Is.EqualTo(1));
            Assert.That(router.CueDecisions[0],
                Does.StartWith("CharacterPresenterRouter: redirect"));
            Assert.That(router.CueDecisions[0], Does.Contain("primary is not ready"));
        }

        [Test]
        public void NeitherSideServes_PlaysNothingAndRecordsAGap()
        {
            var primary = new FakeTaggable();
            var fallback = new FakeTaggable();
            var router = new CharacterPresenterRouter(primary, fallback);

            router.PlayTaggedMotion("tomori_sing01", false);

            Assert.That(primary.Calls, Is.Empty);
            Assert.That(fallback.Calls, Is.Empty);
            Assert.That(router.CueDecisions.Count, Is.EqualTo(1));
            Assert.That(router.CueDecisions[0], Does.StartWith("CharacterPresenterRouter: gap"));
            Assert.That(
                router.CueDecisions[0],
                Does.Contain("neither side can serve it"),
                "spec 3.8: only two missing backends make a gap - the line has to say so, because " +
                "a gap is what the coverage test turns into a red row");
        }

        [Test]
        public void APrimaryThatDeliversNoTags_DefersToATaggableFallback()
        {
            // StaticCharacterPresenter as a primary would silence every cue asked of the chain, so
            // the router asks the only side that has a tag vocabulary at all. Spec 3.8 words the
            // redirect for a CanServe refusal; the no-interface case has to pick a behaviour and
            // "ask whoever can answer" is the one that cannot lose a cue the assets have.
            var primary = new FakePlain();
            var fallback = new FakeTaggable { Serves = { MotionTag } };
            var router = new CharacterPresenterRouter(primary, fallback);

            Assert.That(router.CanServe(MotionTag), Is.True);
            router.PlayTaggedMotion(MotionTag, false);

            Assert.That(primary.Calls, Is.Empty);
            Assert.That(fallback.Calls, Is.EqualTo(new[] { "motion:" + MotionTag + ":False" }));
            Assert.That(
                router.CueDecisions[0],
                Does.Contain("primary delivers no tags at all"));
        }

        [Test]
        public void CanServe_IsWhatEitherSideCanActuallyServeRightNow()
        {
            var primary = new FakeTaggable { Serves = { MotionTag } };
            var fallback = new FakeTaggable { Serves = { ExpressionTag } };
            var router = new CharacterPresenterRouter(primary, fallback);

            Assert.That(router.CanServe(MotionTag), Is.True);
            Assert.That(router.CanServe(ExpressionTag), Is.True);
            Assert.That(router.CanServe("eri_cry01"), Is.False);
            Assert.That(router.CanServe(null), Is.False);
            Assert.That(router.CanServe(string.Empty), Is.False);

            primary.Ready = false;
            Assert.That(router.CanServe(MotionTag), Is.False,
                "the primary went off screen and the fallback never had that tag");
        }

        [Test]
        public void ANestedChain_ReachesTheInnerPrimaryWhenTheOuterRefuses()
        {
            // Day 1's real shape: Router(frames, Router(cubism, static)). The outer router's
            // fallback is itself taggable, which is why the new members are public rather than an
            // explicit interface implementation - an explicit one would make every nested test cast.
            var cubism = new FakeTaggable { Serves = { ExpressionTag } };
            var staticFallback = new FakePlain();
            var frames = new FakeTaggable { Serves = { MotionTag } };
            var inner = new CharacterPresenterRouter(cubism, staticFallback);
            var outer = new CharacterPresenterRouter(frames, inner);

            outer.PlayTaggedExpression(ExpressionTag);

            Assert.That(cubism.Calls, Is.EqualTo(new[] { "expression:" + ExpressionTag }));
            Assert.That(staticFallback.Calls, Is.Empty);
            Assert.That(outer.CueDecisions.Count, Is.EqualTo(1));
            Assert.That(inner.CueDecisions, Is.Empty,
                "the inner chain answered for its own primary; nothing was refused inside it");
        }

        [Test]
        public void RepeatedRefusals_RecordASingleLinePerCue()
        {
            var primary = new FakeTaggable();
            var fallback = new FakeTaggable();
            var router = new CharacterPresenterRouter(primary, fallback);

            for (var i = 0; i < 5; i++)
            {
                router.PlayTaggedExpression(ExpressionTag);
            }

            router.PlayTaggedMotion(ExpressionTag, false);

            Assert.That(router.CueDecisions.Count, Is.EqualTo(2));
            Assert.That(
                router.CueDecisions[0],
                Is.Not.EqualTo(router.CueDecisions[1]),
                "kind is part of the key: the same tag refused as an expression and as a motion are " +
                "two separate gaps in the ledger");
        }

        private sealed class FakeTaggable :
            ICharacterPresenter,
            ITaggableCharacterPresenter
        {
            public bool Ready = true;
            public List<string> Calls = new List<string>();
            public List<string> Asked = new List<string>();
            public HashSet<string> Serves = new HashSet<string>();

            public bool IsReady => Ready;

            public bool CanServe(string tag)
            {
                Asked.Add(tag);
                return Ready && Serves.Contains(tag);
            }

            public void PlayTaggedMotion(string tag, bool loop)
            {
                Calls.Add("motion:" + tag + ":" + loop);
            }

            public void PlayTaggedExpression(string tag)
            {
                Calls.Add("expression:" + tag);
            }

            public void Show()
            {
                Calls.Add("Show");
            }

            public void Hide()
            {
                Calls.Add("Hide");
            }

            public void PlayIdle()
            {
                Calls.Add("PlayIdle");
            }

            public void PlayGesture(CharacterGesture gesture)
            {
                Calls.Add("PlayGesture:" + gesture);
            }

            public void SetExpression(CharacterExpression expression)
            {
                Calls.Add("SetExpression:" + expression);
            }

            public void SetSpeaking(bool speaking)
            {
                Calls.Add("SetSpeaking:" + speaking);
            }

            public void StopAndReset()
            {
                Calls.Add("StopAndReset");
            }
        }

        private sealed class FakePlain : ICharacterPresenter
        {
            public List<string> Calls = new List<string>();

            public bool IsReady => true;

            public void Show()
            {
                Calls.Add("Show");
            }

            public void Hide()
            {
                Calls.Add("Hide");
            }

            public void PlayIdle()
            {
                Calls.Add("PlayIdle");
            }

            public void PlayGesture(CharacterGesture gesture)
            {
                Calls.Add("PlayGesture:" + gesture);
            }

            public void SetExpression(CharacterExpression expression)
            {
                Calls.Add("SetExpression:" + expression);
            }

            public void SetSpeaking(bool speaking)
            {
                Calls.Add("SetSpeaking:" + speaking);
            }

            public void StopAndReset()
            {
                Calls.Add("StopAndReset");
            }
        }
    }
}
