using System.Collections;
using System.Reflection;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class SoyoBustContinuityTests
    {
        private GameObject owner;
        private PixelCharacterPortrait actor;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [SetUp] public void SetUp()
        {
            owner = new GameObject("Soyo authored bust", typeof(RectTransform));
            actor = owner.AddComponent<PixelCharacterPortrait>();
            Assert.That(actor.Bind("soyo-bust-candidate"), Is.True);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(owner);

        [TestCase("HoldCup", "Behavior_listen", "Behavior_listen_HoldCup")]
        [TestCase("HoldCup", "Behavior_think", "Behavior_think_HoldCup")]
        [TestCase("HoldCup", "Behavior_farewell", "Behavior_farewell_HoldCup")]
        [TestCase("TableCupIdle", "Behavior_listen", "Behavior_listen_TableCup")]
        [TestCase("TableCupIdle", "Behavior_think", "Behavior_think_TableCup")]
        [TestCase("TableCupIdle", "Behavior_farewell", "Behavior_farewell_TableCup")]
        public void DialogueMotionUsesTheAuthoredCupVariant(string start, string request, string expected)
        {
            Assert.That(actor.Play(start), Is.True);
            Assert.That(actor.PlayDefault("Idle"), Is.True);
            Assert.That(actor.CurrentAction, Is.EqualTo(start));
            Assert.That(actor.Play(request), Is.True);
            Assert.That(actor.CurrentAction, Is.EqualTo(expected));
            actor.SetMouth(2); actor.CloseMouth(); Assert.That(actor.MouthOpen, Is.False);
        }

        [UnityTest] public IEnumerator RealAuthoredActionsContinueAndHideClearsTheCup()
        {
            var starts = new[] { "PickCup", "Script_cup_hold", "Script_inhale_aroma", "Script_cup_tremble", "PutCup", "Behavior_farewell_HoldCup" };
            foreach (var start in starts)
            {
                actor.Play("Idle"); Assert.That(actor.Play(start), Is.True);
                var clip = (PixelCharacterClip)typeof(PixelCharacterPortrait).GetField("clip", Private).GetValue(actor);
                var expected = clip.nextAction;
                Assert.That(expected, Is.Not.Null.And.Not.Empty, start);
                typeof(PixelCharacterPortrait).GetField("elapsed", Private).SetValue(actor, clip.duration + 1);
                yield return null;
                Assert.That(actor.CurrentAction, Is.EqualTo(expected), start);
                actor.PlayDefault("Idle"); Assert.That(actor.CurrentAction, Is.EqualTo(expected), start);
                actor.gameObject.SetActive(false); actor.gameObject.SetActive(true);
                Assert.That(actor.CurrentAction, Is.EqualTo("Idle")); Assert.That(actor.MouthOpen, Is.False);
            }
        }

        [Test] public void CupOcclusionHidesEverySpeakingMouthOverlay()
        {
            actor.Play("Script_cup_hold");
            var clip = (PixelCharacterClip)typeof(PixelCharacterPortrait).GetField("clip", Private).GetValue(actor);
            var count = 0;
            foreach (var frame in clip.frames)
            {
                if (frame.open != null && frame.open.source.width > 0) continue;
                count++;
                foreach (var tag in new[] { "neutral", "sad", "warm" })
                {
                    actor.SetExpression(tag);
                    typeof(PixelCharacterPortrait).GetField("elapsed", Private).SetValue(actor, frame.time);
                    actor.SetMouth(2);
                    var mouth = actor.transform.Find("Mouth").GetComponent<PixelCharacterGraphic>();
                    using (var vertices = new UnityEngine.UI.VertexHelper())
                    {
                        typeof(PixelCharacterGraphic).GetMethod("OnPopulateMesh", Private, null,
                            new[] { typeof(UnityEngine.UI.VertexHelper) }, null).Invoke(mouth, new object[] { vertices });
                        Assert.That(vertices.currentVertCount, Is.Zero, tag + " at " + frame.time);
                    }
                }
            }
            Assert.That(count, Is.GreaterThan(0), "The authored drinking sequence must actually cover the mouth.");
            actor.CloseMouth(); Assert.That(actor.MouthOpen, Is.False);
        }
    }
}
