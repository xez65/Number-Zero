using System.Reflection;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// Spec 3.8 ruling 3, the global tier: Day1PresenterChain.Build turns a PresenterMode plus the
    /// three available presenters into the primary/fallback nesting CharacterPresenterRouter
    /// expects. FramePrimary must come out exactly as Day1Bootstrap.BuildPresenterChain() used to
    /// hand-code it, because that equality is what lets this batch claim Day 1 plays unchanged.
    ///
    /// The assertions are structural rather than behavioural on purpose. A behaviour probe can tell
    /// "frame dropped" from "frame kept", but it cannot tell router(frame, router(cubism, static))
    /// from router(router(frame, cubism), static), and the collapse rules are exactly about which
    /// tier sits under which. So Shape() reads the router's two private fields - the same seam the
    /// PlayMode ladder test already uses - and every expected chain is written out once, as a
    /// string. The helper asserts the fields still exist, so a rename fails with a sentence rather
    /// than a NullReferenceException.
    /// </summary>
    public sealed class Day1PresenterChainTests
    {
        private FakeTier frame;
        private FakeTier cubism;
        private FakeTier staticSprite;

        [SetUp]
        public void SetUp()
        {
            frame = new FakeTier("frame");
            cubism = new FakeTier("cubism");
            staticSprite = new FakeTier("static");
        }

        [Test]
        public void FramePrimary_WithAllThreeTiers_NestsFrameOverCubismOverStatic()
        {
            var chain = Day1PresenterChain.Build(
                PresenterMode.FramePrimary, frame, cubism, staticSprite);

            Assert.That(chain.Mode, Is.EqualTo(PresenterMode.FramePrimary));
            Assert.That(chain.Primary, Is.SameAs(frame));
            Assert.That(
                Shape(chain.Presenter),
                Is.EqualTo("router(frame, router(cubism, static))"),
                "the bake on top, the real-time model under it, the sprite last: this is the ladder"
                + " the shipped scene builds today, and FramePrimary must keep producing it.");
        }

        [Test]
        public void FramePrimary_WithoutTheBake_CollapsesToTheModelOverTheSprite()
        {
            var chain = Day1PresenterChain.Build(
                PresenterMode.FramePrimary, null, cubism, staticSprite);

            Assert.That(chain.Primary, Is.SameAs(cubism));
            Assert.That(
                Shape(chain.Presenter),
                Is.EqualTo("router(cubism, static)"),
                "a machine with no bake used to get this chain from the early return in "
                + "Day1Bootstrap.BuildPresenterChain; the tier order must not shift because of it.");
        }

        [Test]
        public void FramePrimary_WhenTheBakeDropsOutMidSession_ShowReachesTheModelNotTheSprite()
        {
            var chain = Day1PresenterChain.Build(
                PresenterMode.FramePrimary, frame, cubism, staticSprite);

            // The documented escape hatch: disabling the bake's host object takes the whole frame
            // tier out of the ladder at runtime (Day1VerticalSliceTests' ladder case does this).
            frame.Ready = false;
            chain.Presenter.Show();

            Assert.That(cubism.Visible, Is.True, "the next tier down has to take the screen");
            Assert.That(staticSprite.Visible, Is.False,
                "the sprite is two levels under the bake: reaching it here would mean the "
                + "collapse threw away the real-time model as well");
            Assert.That(frame.Visible, Is.False);
        }

        [Test]
        public void CubismPrimary_PutsTheModelFirstAndKeepsTheBakeAsItsFallback()
        {
            var chain = Day1PresenterChain.Build(
                PresenterMode.CubismPrimary, frame, cubism, staticSprite);

            Assert.That(chain.Mode, Is.EqualTo(PresenterMode.CubismPrimary));
            Assert.That(chain.Primary, Is.SameAs(cubism));
            Assert.That(
                Shape(chain.Presenter),
                Is.EqualTo("router(cubism, router(frame, static))"),
                "the forensic mode asked for by spec 3.8 ruling 5: the real model owns the screen, "
                + "and the bake stays one click of CanServe away rather than vanishing.");
        }

        [Test]
        public void CubismPrimary_WithoutTheBake_NestsTheModelStraightOverTheSprite()
        {
            var chain = Day1PresenterChain.Build(
                PresenterMode.CubismPrimary, null, cubism, staticSprite);

            Assert.That(Shape(chain.Presenter), Is.EqualTo("router(cubism, static)"));
        }

        [Test]
        public void StaticOnly_HandsBackTheStaticSpriteUnwrapped()
        {
            var chain = Day1PresenterChain.Build(
                PresenterMode.StaticOnly, frame, cubism, staticSprite);

            Assert.That(chain.Primary, Is.SameAs(staticSprite));
            Assert.That(chain.Presenter, Is.SameAs(staticSprite));
            Assert.That(chain.Presenter, Is.Not.InstanceOf<CharacterPresenterRouter>(),
                "Router(static, static) would pair the sprite with itself, and the router's Show "
                + "calls primary.Show() then fallback.Hide() on the same object "
                + "(CharacterPresenterRouter.Show): the screen would end up empty.");
        }

        [Test]
        public void AModeWithOnlyOneLiveTier_HandsThatTierBackUnwrapped()
        {
            var onlySprite = Day1PresenterChain.Build(
                PresenterMode.FramePrimary, null, null, staticSprite);
            Assert.That(onlySprite.Mode, Is.EqualTo(PresenterMode.FramePrimary),
                "the mode is what was asked for, not what the machine could deliver; the caller "
                + "reports the gap from Mode plus Primary rather than from a thrown exception.");
            Assert.That(onlySprite.Presenter, Is.SameAs(staticSprite));

            var onlyModel = Day1PresenterChain.Build(
                PresenterMode.CubismPrimary, null, cubism, null);
            Assert.That(onlyModel.Presenter, Is.SameAs(cubism),
                "same rule, other end of the ladder: the static tier is absent, so there is "
                + "nothing left for the model to fall back to, and the surviving tier is handed "
                + "back unwrapped rather than paired with itself in a router.");
        }

        [Test]
        public void NoTierAtAll_ReportsAnEmptyChainAndKeepsTheMode()
        {
            var chain = Day1PresenterChain.Build(
                PresenterMode.FramePrimary, null, null, null);

            Assert.That(chain.Mode, Is.EqualTo(PresenterMode.FramePrimary));
            Assert.That(chain.Primary, Is.Null);
            Assert.That(chain.Presenter, Is.Null);
            Assert.That(chain.BuildReport, Is.Not.Empty,
                "the bootstrap logs this sentence, so an empty chain is at least explained in the "
                + "player-visible log instead of showing up as a scene with nobody in it.");
        }

        /// <summary>
        /// Writes a chain as a nesting string, reading the router's two private fields. Structural
        /// on purpose: the collapse rules are about which tier sits under which, and behaviour alone
        /// cannot separate router(frame, router(cubism, static)) from router(router(frame, cubism),
        /// static).
        /// </summary>
        private static string Shape(ICharacterPresenter presenter)
        {
            if (presenter == null)
            {
                return "<empty>";
            }

            var router = presenter as CharacterPresenterRouter;
            if (router == null)
            {
                return Label(presenter);
            }

            return "router(" + Shape(Field(router, "primary")) + ", " +
                Shape(Field(router, "fallback")) + ")";
        }

        private static string Label(ICharacterPresenter presenter)
        {
            var tier = presenter as FakeTier;
            return tier == null ? presenter.GetType().Name : tier.Name;
        }

        private static ICharacterPresenter Field(
            CharacterPresenterRouter router,
            string fieldName)
        {
            var field = typeof(CharacterPresenterRouter).GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null,
                "CharacterPresenterRouter no longer has a field named " + fieldName +
                ": this suite's structural reading has to be retargeted, not left asserting " +
                "a chain nobody builds.");
            return (ICharacterPresenter)field.GetValue(router);
        }

        /// <summary>
        /// A tier with a name and a readiness switch. Ready by default so the collapse tests read as
        /// "the tier is there but not chosen" rather than "nobody answered".
        /// </summary>
        private sealed class FakeTier : ICharacterPresenter
        {
            public FakeTier(string name)
            {
                Name = name;
            }

            public string Name { get; }

            public bool Ready { get; set; } = true;

            public bool Visible { get; private set; }

            public bool IsReady => Ready;

            public void Show()
            {
                Visible = true;
            }

            public void Hide()
            {
                Visible = false;
            }

            public void PlayIdle()
            {
            }

            public void PlayGesture(CharacterGesture gesture)
            {
            }

            public void SetExpression(CharacterExpression expression)
            {
            }

            public void SetSpeaking(bool speaking)
            {
            }

            public void StopAndReset()
            {
            }
        }
    }
}
