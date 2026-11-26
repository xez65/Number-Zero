using System;
using System.Linq;
using System.Reflection;
using NeonTeahouse.UI;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// Spec 3.8's second ruling is that the tag seam arrives as an OPTIONAL interface, for exactly
    /// one reason: ICharacterPresenter, the 4/3 cue enums and the test fake built on them have to
    /// stay untouched, because this batch's gate is "Day 1's existing cases green". A comment
    /// cannot hold that still - a member added to the interface would let the whole seam silently
    /// become a required surface - so this row holds it: both member-name sets are frozen here, and
    /// the one fake Day 1 already has is asserted to still not implement the new interface.
    /// </summary>
    public sealed class Day1PresenterSurfaceTests
    {
        private static string[] Names(MethodInfo[] members)
        {
            // Interface property accessors surface as methods under the runtime; IsSpecialName
            // filters them out so this row compares declared members only (get_IsReady is not a
            // member a presenter has to write).
            return members
                .Where(member => !member.IsSpecialName)
                .Select(member => member.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
        }

        [Test]
        public void CharacterPresenter_Methods_AreTheSevenThisContractHasAlwaysHad()
        {
            Assert.That(
                Names(typeof(ICharacterPresenter).GetMethods()),
                Is.EqualTo(new[]
                {
                    "Hide",
                    "PlayGesture",
                    "PlayIdle",
                    "SetExpression",
                    "SetSpeaking",
                    "Show",
                    "StopAndReset",
                }),
                "widening this interface is what spec 3.8 rules out; the tag seam lives on " +
                "ITaggableCharacterPresenter instead");
        }

        [Test]
        public void CharacterPresenter_Properties_IsReadyAlone()
        {
            Assert.That(
                typeof(ICharacterPresenter)
                    .GetProperties()
                    .Select(property => property.Name)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray(),
                Is.EqualTo(new[] { "IsReady" }));
        }

        [Test]
        public void TheTwoCueEnums_KeepTheirFourAndThreeNames()
        {
            Assert.That(
                Enum.GetNames(typeof(CharacterGesture)),
                Is.EqualTo(new[] { "Idle", "Listen", "Pressure", "Resolve" }));
            Assert.That(
                Enum.GetNames(typeof(CharacterExpression)),
                Is.EqualTo(new[] { "Neutral", "Concerned", "Relieved" }));
        }

        /// <summary>
        /// The new surface, frozen at the shape spec 3.8 writes down. Two of these three methods
        /// are asked per cue by the router and one is asked to decide the routing, so the exact
        /// parameter list is part of the seam: an added overload here would be a different router.
        /// </summary>
        [Test]
        public void TaggableContract_IsTheThreeTagMethodsAndNothingElse()
        {
            Assert.That(
                Names(typeof(ITaggableCharacterPresenter).GetMethods()),
                Is.EqualTo(new[]
                {
                    "CanServe",
                    "PlayTaggedExpression",
                    "PlayTaggedMotion",
                }));

            var motion = typeof(ITaggableCharacterPresenter).GetMethod("PlayTaggedMotion");
            Assert.That(
                motion.GetParameters().Select(parameter => parameter.Name).ToArray(),
                Is.EqualTo(new[] { "tag", "loop" }),
                "loop is part of the tag grammar: a baked idle loops, a gesture one-shot does not");

            Assert.That(
                typeof(ITaggableCharacterPresenter).GetProperties().Length,
                Is.EqualTo(0),
                "readiness stays on ICharacterPresenter - the router already consults it");
        }

        [Test]
        public void NeitherInterfaceDerivesFromTheOther()
        {
            Assert.That(
                typeof(ITaggableCharacterPresenter)
                    .IsAssignableFrom(typeof(ICharacterPresenter)),
                Is.False);
            Assert.That(
                typeof(ICharacterPresenter)
                    .IsAssignableFrom(typeof(ITaggableCharacterPresenter)),
                Is.False,
                "the tag seam is optional: a presenter may serve the eight plain members only");
        }

        [Test]
        public void StaticPresenter_DeliversNoTags()
        {
            Assert.That(
                typeof(ITaggableCharacterPresenter)
                    .IsAssignableFrom(typeof(StaticCharacterPresenter)),
                Is.False,
                "the static sprite has no tag-addressable asset behind it; the router must be able " +
                "to tell that without asking, which is what makes StaticOnly a real mode");
        }

        /// <summary>
        /// 计划 0.2-2 的那条更正（"两个测试 fake"实测只有 1 个）在这里变成可执行断言：既有的假件
        /// 不带新接口，所以本批不弄红它的三行既有用例。假件是 private 嵌套类，反射是唯一读到它的
        /// 办法，而这正是这条断言要的：任何改动一旦给它补上新接口，这行就红。
        /// </summary>
        [Test]
        public void TheOneExistingFake_StillSatisfiesThePlainContract_WithoutTheNewInterface()
        {
            var fakes = typeof(CharacterPresenterContractTests)
                .GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
                .Where(type => typeof(ICharacterPresenter).IsAssignableFrom(type))
                .ToArray();

            Assert.That(
                fakes.Length,
                Is.EqualTo(1),
                "Stage 12 measured one fake, not two; a second one would mean the seam has already " +
                "spread into the existing tests");
            Assert.That(
                typeof(ITaggableCharacterPresenter).IsAssignableFrom(fakes[0]),
                Is.False,
                fakes[0].Name + " must not implement the optional interface, or the widening was " +
                "not optional after all");
        }
    }
}
