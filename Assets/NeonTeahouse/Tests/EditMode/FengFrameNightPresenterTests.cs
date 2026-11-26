using System;
using System.Reflection;
using FengChuanXiangFrames;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    [Ignore("Retired pre-Scheme-B external 849 MiB FengChuanXiang _bake/out frame library excluded from portable repository.")]
    public sealed class FengFrameNightPresenterTests
    {
        private GameObject host;
        private Canvas canvas;
        private FengFrameCharacterPresenter presenter;
        private FengChuanXiangFramePlayer player;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("FengFrameNightPresenterTests");
            canvas = new GameObject("NightFrameCanvas", typeof(RectTransform), typeof(Canvas))
                .GetComponent<Canvas>();
            presenter = host.AddComponent<FengFrameCharacterPresenter>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(canvas.gameObject);
            UnityEngine.Object.DestroyImmediate(host);
        }

        private void Build()
        {
            Assert.That(presenter.TryBuild(canvas), Is.True, presenter.BuildReport);
            player = canvas.GetComponentInChildren<FengChuanXiangFramePlayer>(true);
            Assert.That(player, Is.Not.Null);
        }

        private void FinishOneShot()
        {
            for (var i = 0; i < 1000 && !player.Sequencer.IsHolding; i++)
                player.Tick(1f / 30f);
            Assert.That(player.Sequencer.IsHolding, Is.True);
            // SendMessage dispatches a Unity lifecycle callback and asserts ShouldRunBehaviour
            // in EditMode. Invoke the managed method directly, just as Tick is driven manually.
            var lateUpdate = typeof(FengFrameCharacterPresenter).GetMethod("LateUpdate",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(lateUpdate, Is.Not.Null);
            lateUpdate.Invoke(presenter, null);
        }

        [TestCase(1, "soyo")]
        [TestCase(2, "anon")]
        [TestCase(3, "tomori")]
        [TestCase(4, "sakiko")]
        public void NightSelectedBeforeBuild_DrivesIdleAndAllGestures(int day, string family)
        {
            presenter.SetNight(day);
            Build();
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(family + "_idle01"));
            presenter.PlayIdle();
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(family + "_idle01"));
            foreach (var gesture in new[] { CharacterGesture.Listen, CharacterGesture.Pressure,
                         CharacterGesture.Resolve })
            {
                presenter.PlayGesture(gesture);
                var suffix = day == 1 && gesture == CharacterGesture.Pressure ? "odoodo01"
                    : day == 1 && gesture == CharacterGesture.Resolve ? "bye01"
                    : day > 1 && gesture == CharacterGesture.Resolve ? "idle01" : "thinking01";
                Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(family + "_" + suffix));
                if (suffix != "idle01") FinishOneShot();
                Assert.That(presenter.CurrentCue, Is.EqualTo(family + "_idle01"));
                // Idle must keep advancing beyond a whole sequence instead of holding its last frame.
                for (var i = 0; i <= player.Sequencer.CurrentGroup.FrameCount + 2; i++)
                    player.Tick(1f / 30f);
                Assert.That(player.Sequencer.IsHolding, Is.False);
            }
            Assert.That(player.Sequencer.FailedLookups, Is.Zero);
        }

        [TestCase(2, "anon")]
        [TestCase(3, "tomori")]
        [TestCase(4, "sakiko")]
        public void LaterExpressions_UseSmileAndThinkingFallback(int day, string family)
        {
            Build();
            presenter.SetNight(day);
            presenter.SetExpression(CharacterExpression.Relieved);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo("exp_" + family + "_smile01"));
            presenter.SetExpression(CharacterExpression.Neutral);
            for (var i = 0; i < 40; i++) player.Tick(1f / 30f);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(family + "_idle01"));
            var expressionPlays = player.Sequencer.ExpressionPlays;
            presenter.SetExpression(CharacterExpression.Concerned);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(family + "_thinking01"));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressionPlays));
            FinishOneShot();
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(family + "_idle01"));
            Assert.That(player.Sequencer.FailedLookups, Is.Zero);
        }

        [TestCase(2, "anon")]
        [TestCase(3, "tomori")]
        [TestCase(4, "sakiko")]
        public void TaggedOneShot_ReturnsToSelectedNightIdle(int day, string family)
        {
            Build();
            presenter.SetNight(day);
            presenter.PlayTaggedMotion(family + "_thinking01", false);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(family + "_thinking01"));
            FinishOneShot();
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo(family + "_idle01"));
            Assert.That(presenter.TagDecisions, Is.Empty);
        }

        [Test]
        public void SwitchingNightMidAccent_ClearsOldAccentAndSameNightDoesNotRestart()
        {
            Build();
            presenter.PlayIdle();
            presenter.SetExpression(CharacterExpression.Relieved);
            presenter.SetNight(3);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo("tomori_idle01"));
            presenter.SetExpression(CharacterExpression.Relieved);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo("exp_tomori_smile01"));
            var plays = player.Sequencer.MotionPlays;
            var expressionPlays = player.Sequencer.ExpressionPlays;
            presenter.SetNight(3);
            Assert.That(player.Sequencer.MotionPlays, Is.EqualTo(plays));
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(expressionPlays));
            presenter.SetNight(1);
            presenter.SetExpression(CharacterExpression.Relieved);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo("exp_soyo_smile01"));
            presenter.SetExpression(CharacterExpression.Concerned);
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo("exp_soyo_odoodo01"));
        }

        [Test]
        public void ReturningToDayOne_PreservesSerializedCueOverrides()
        {
            typeof(FengFrameCharacterPresenter).GetField("idleKey", BindingFlags.Instance |
                BindingFlags.NonPublic).SetValue(presenter, "soyo_thinking01");
            Build();
            presenter.SetNight(4);
            presenter.SetNight(1);
            Assert.That(presenter.CurrentCue, Is.EqualTo("soyo_thinking01"));
        }

        [Test]
        public void HiddenNightSwitch_PreservesPlayerLibraryAndWarmCache()
        {
            Build();
            presenter.PlayIdle();
            var library = player.Library;
            var texture = player.CurrentTexture;
            var misses = library.CacheMisses;
            presenter.Hide();
            presenter.SetNight(2);
            var visibility = player.GetComponentInParent<CanvasGroup>();
            Assert.That(visibility.alpha, Is.Zero);
            Assert.That(player.gameObject.activeInHierarchy, Is.True);
            Assert.That(player.Library, Is.SameAs(library));
            presenter.SetNight(1);
            presenter.Show();
            Assert.That(visibility.alpha, Is.EqualTo(1f));
            Assert.That(player.CurrentTexture, Is.SameAs(texture));
            Assert.That(library.CacheMisses, Is.EqualTo(misses + 1));
        }

        [TestCase("tagged")]
        [TestCase("idle")]
        [TestCase("gesture")]
        public void MotionInterruptingAccent_AllowsSameExpressionToPlayAgain(string route)
        {
            Build();
            presenter.SetNight(2);
            presenter.PlayTaggedExpression("exp_anon_smile01");
            var plays = player.Sequencer.ExpressionPlays;
            if (route == "tagged") presenter.PlayTaggedMotion("anon_thinking01", false);
            else if (route == "idle") presenter.PlayIdle();
            else presenter.PlayGesture(CharacterGesture.Listen);
            presenter.PlayTaggedExpression("exp_anon_smile01");
            Assert.That(player.Sequencer.ExpressionPlays, Is.EqualTo(plays + 1));
            Assert.That(player.Sequencer.CurrentGroup.Slug, Is.EqualTo("exp_anon_smile01"));
        }

        [TestCase(0)]
        [TestCase(5)]
        public void UnsupportedNight_IsRejectedWithoutChangingPlayback(int day)
        {
            Build();
            presenter.SetNight(2);
            Assert.Throws<ArgumentOutOfRangeException>(() => presenter.SetNight(day));
            Assert.That(presenter.CurrentCue, Is.EqualTo("anon_idle01"));
        }
    }
}
