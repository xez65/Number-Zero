using System.Collections.Generic;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.MotionFade;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterModelProfileTests
    {
        private readonly List<Object> owned = new List<Object>();
        private T Create<T>() where T : ScriptableObject
        {
            var value = ScriptableObject.CreateInstance<T>();
            owned.Add(value);
            return value;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var value in owned) Object.DestroyImmediate(value);
            owned.Clear();
        }

        [Test]
        public void QueriesPreserveExactIdentityAndKeepCategoriesSeparate()
        {
            var profile = Create<CharacterModelProfile>();
            var motion = new CharacterMotionBinding { tag = "Idle" };
            var expression = new CharacterExpressionBinding { tag = "Smile" };
            profile.motions = new[] { motion };
            profile.expressions = new[] { expression };
            Assert.That(profile.TryGetMotion("Idle", out var foundMotion), Is.True);
            Assert.That(foundMotion, Is.SameAs(motion));
            Assert.That(profile.TryGetMotion("idle", out _), Is.False);
            Assert.That(profile.TryGetMotion(" Idle", out _), Is.False);
            Assert.That(profile.TryGetMotion("Smile", out _), Is.False);
            Assert.That(profile.TryGetExpression("Idle", out _), Is.False);
            Assert.That(profile.TryGetExpression("Smile", out var foundExpression), Is.True);
            Assert.That(foundExpression, Is.SameAs(expression));
        }

        [Test]
        public void ExpressionPrefixRequiresUnderlyingBindingAndExplicitAliasWins()
        {
            var profile = Create<CharacterModelProfile>();
            var smile = new CharacterExpressionBinding { tag = "Smile" };
            profile.expressions = new[] { smile };
            Assert.That(profile.TryGetExpression("exp_Smile", out var found), Is.True);
            Assert.That(found, Is.SameAs(smile));
            Assert.That(profile.TryGetExpression("exp_smile", out _), Is.False);
            Assert.That(profile.TryGetExpression("exp_missing", out _), Is.False);
            var alias = new CharacterExpressionBinding { tag = "exp_Smile" };
            profile.expressions = new[] { smile, alias };
            Assert.That(profile.TryGetExpression("exp_Smile", out found), Is.True);
            Assert.That(found, Is.SameAs(alias));
        }

        [Test]
        public void DuplicateTagsAreRejectedWithinTheirCategory()
        {
            var profile = Create<CharacterModelProfile>();
            profile.motions = new[] {
                new CharacterMotionBinding { tag = "same" },
                new CharacterMotionBinding { tag = "same" } };
            profile.expressions = new[] { new CharacterExpressionBinding { tag = "same" } };
            Assert.That(profile.TryGetMotion("same", out _), Is.False);
            Assert.That(profile.TryGetExpression("same", out _), Is.True);
            Assert.That(profile.Validate(), Has.Some.Contains("duplicate motion tag"));
            Assert.That(profile.Validate(), Has.None.Contains("duplicate expression tag"));
        }

        [Test]
        public void DefaultIdleRequiresBothClipAndFade()
        {
            var profile = Create<CharacterModelProfile>();
            profile.characterId = "one";
            profile.speaker = "Speaker";
            profile.modelPrefab = new GameObject("Profile test prefab");
            owned.Add(profile.modelPrefab);
            var clip = new AnimationClip();
            owned.Add(clip);
            profile.idleTag = "idle";
            var binding = new CharacterMotionBinding { tag = "idle", clip = clip };
            profile.motions = new[] { binding };
            Assert.That(profile.Validate(), Has.Some.Contains("idle"));
            binding.fade = Create<CubismFadeMotionData>();
            Assert.That(profile.Validate(), Is.Empty);
        }

        [Test]
        public void RegistryRejectsAmbiguousQueriesAndUsesOrdinalIdentity()
        {
            var registry = Create<CharacterModelRegistry>();
            var first = Create<CharacterModelProfile>();
            first.characterId = "one"; first.speaker = "Speaker"; first.customerId = "Customer";
            var second = Create<CharacterModelProfile>();
            second.characterId = "two"; second.speaker = "Other";
            registry.characters = new[] { first, second };
            Assert.That(registry.FindSpeaker("Speaker"), Is.SameAs(first));
            Assert.That(registry.FindSpeaker("speaker"), Is.Null);
            Assert.That(registry.FindCustomer("Customer"), Is.SameAs(first));
            Assert.That(registry.FindCustomer(""), Is.Null);
            Assert.That(registry.FindCustomer(null), Is.Null);
            second.speaker = first.speaker;
            second.customerId = first.customerId;
            Assert.That(registry.FindSpeaker("Speaker"), Is.Null);
            Assert.That(registry.FindCustomer("Customer"), Is.Null);
            Assert.That(registry.Validate(), Has.Some.Contains("duplicate speaker"));
            Assert.That(registry.Validate(), Has.Some.Contains("duplicate customerId"));
            second.characterId = first.characterId;
            Assert.That(registry.Validate(), Has.Some.Contains("duplicate characterId"));
        }
    }
}
