using System.Collections.Generic;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class NativePixelCharacterTests
    {
        private readonly List<GameObject> owned = new List<GameObject>();

        private PixelCharacterPortrait Create(string outfit = "taki-casual")
        {
            var go = new GameObject("Native pixel test", typeof(RectTransform));
            owned.Add(go);
            var actor = go.AddComponent<PixelCharacterPortrait>();
            Assert.That(actor.Bind(outfit), Is.True, "Reviewed native assets must be installed before this test.");
            return actor;
        }

        [TearDown]
        public void Release()
        {
            foreach (var go in owned) Object.DestroyImmediate(go);
            owned.Clear();
        }

        [Test]
        public void TwoActorsSharingClip_RemainValidWhenOneIsHidden()
        {
            var before = PixelCharacterPortrait.LoadedTextureCount;
            var first = Create();
            var second = Create();
            Assert.That(PixelCharacterPortrait.LoadedTextureCount, Is.EqualTo(before + 2));
            first.gameObject.SetActive(false);
            Assert.That(second.Ready, Is.True);
            Assert.That(PixelCharacterPortrait.LoadedTextureCount, Is.EqualTo(before + 2));
            second.gameObject.SetActive(false);
            Assert.That(PixelCharacterPortrait.LoadedTextureCount, Is.EqualTo(before));
        }

        [Test]
        public void ChangingActions_DoesNotRetainEveryTexture()
        {
            var before = PixelCharacterPortrait.LoadedTextureCount;
            var actor = Create();
            for (var i = 0; i < 20; i++)
            {
                Assert.That(actor.Play(i % 2 == 0 ? "Script_cup_hold" : "Idle"), Is.True);
                Assert.That(PixelCharacterPortrait.LoadedTextureCount, Is.EqualTo(before + 2));
            }
        }

        [Test]
        public void CompletionClosesMouthInTheSameTextNotification()
        {
            var actor = Create();
            var reveal = new DialogueRevealSession();
            reveal.Changed += state => actor.SetMouth(state.MouthOpen ? 2 : 0);
            reveal.Begin("mouth-test", "taki", "你回来了。", 22);
            reveal.SetVisibleProgress(3, .5);
            Assert.That(actor.MouthOpen, Is.True);
            reveal.Complete();
            Assert.That(actor.MouthOpen, Is.False);
            Assert.That(reveal.State.IsComplete, Is.True);
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator StaticPreferenceStopsBodyAndMouthUntilAnimationIsEnabledAgain()
        {
            var actor = Create("soyo-casual");
            Assert.That(actor.Play("Script_cup_hold"), Is.True);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(actor.CurrentFrame, Is.GreaterThan(0));
            actor.SetAnimationEnabled(false);
            actor.SetMouth(2);
            var frame = actor.CurrentFrame;
            Assert.That(actor.CurrentAction, Is.EqualTo("Idle"));
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(actor.CurrentFrame, Is.EqualTo(frame));
            Assert.That(actor.MouthOpen, Is.False);
            Assert.That(actor.Play("Script_cup_hold"), Is.True);
            Assert.That(actor.CurrentAction, Is.EqualTo("Idle"));
            actor.SetAnimationEnabled(true);
            Assert.That(actor.Play("Script_cup_hold"), Is.True);
            actor.SetMouth(2);
            Assert.That(actor.MouthOpen, Is.True);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(actor.CurrentFrame, Is.GreaterThan(0));
        }

        [Test]
        public void MouthUpdatesDoNotMovePortraitOrChangeBodyFrame()
        {
            var actor = Create();
            var rect = (RectTransform)actor.transform;
            rect.anchoredPosition = new Vector2(43, 17);
            rect.sizeDelta = new Vector2(256, 224);
            var position = rect.anchoredPosition;
            var size = rect.sizeDelta;
            var frame = actor.CurrentFrame;
            actor.SetMouth(2);
            actor.SetMouth(0);
            Assert.That(rect.anchoredPosition, Is.EqualTo(position));
            Assert.That(rect.sizeDelta, Is.EqualTo(size));
            Assert.That(actor.CurrentFrame, Is.EqualTo(frame));
        }

        [Test]
        public void PauseHideAndReenable_CloseMouthAndRestoreAssets()
        {
            var actor = Create();
            actor.SetMouth(2);
            actor.SetPaused(true);
            Assert.That(actor.MouthOpen, Is.False);
            actor.SetPaused(false);
            Assert.That(actor.MouthOpen, Is.False);
            actor.SetMouth(2);
            actor.gameObject.SetActive(false);
            Assert.That(actor.MouthOpen, Is.False);
            Assert.That(actor.Ready, Is.False);
            actor.gameObject.SetActive(true);
            Assert.That(actor.Ready, Is.True);
            Assert.That(actor.MouthOpen, Is.False);
        }

        [Test]
        public void FocusLossSurvivesIdleAndCupUntilExplicitReturn()
        {
            var actor = Create();
            Assert.That(actor.Play("Script_focus_lost"), Is.True);
            Assert.That(actor.FocusLost, Is.True);
            actor.Play("Idle");
            actor.Play("Script_cup_hold");
            Assert.That(actor.FocusLost, Is.True);
            actor.Play("Script_focus_return");
            Assert.That(actor.FocusLost, Is.False);
        }

        [Test]
        public void UnknownActionKeepsCurrentValidPose()
        {
            var actor = Create("anon-casual");
            Assert.That(actor.Play("missing-action"), Is.False);
            Assert.That(actor.Ready, Is.True);
            Assert.That(actor.CurrentAction, Is.EqualTo("Idle"));
        }

        private static PixelCharacterClip ActiveClip(PixelCharacterPortrait actor) =>
            (PixelCharacterClip)typeof(PixelCharacterPortrait).GetField("clip",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(actor);

        private static void FinishAuthoredAction(PixelCharacterPortrait actor, string successor)
        {
            var clip = ActiveClip(actor);
            clip.loop = false; clip.nextAction = successor;
            typeof(PixelCharacterPortrait).GetField("elapsed",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(actor, Mathf.Max(clip.duration, clip.frames[clip.frames.Length - 1].time) + 1);
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator AuthoredSuccessorWaitsForResumeAndKeepsTextOwnedMouth()
        {
            var actor = Create("soyo-casual");
            actor.Play("Script_cup_hold"); FinishAuthoredAction(actor, "Behavior_listen");
            actor.SetPaused(true); yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Script_cup_hold"));
            actor.SetPaused(false); actor.SetMouth(2); yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Behavior_listen"));
            Assert.That(actor.MouthOpen, Is.True);
            actor.CloseMouth(); Assert.That(actor.MouthOpen, Is.False);
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator ExplicitActionAndHideCancelAnOlderSuccessor()
        {
            var actor = Create("soyo-casual");
            actor.Play("Script_cup_hold"); FinishAuthoredAction(actor, "Behavior_listen");
            actor.Play("Behavior_sad"); yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Behavior_sad"));
            FinishAuthoredAction(actor, "Behavior_listen");
            actor.gameObject.SetActive(false); actor.gameObject.SetActive(true); yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Idle"));
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator MissingOrCyclicSuccessorKeepsTheLastValidPose()
        {
            var actor = Create("soyo-casual");
            actor.Play("Script_cup_hold"); FinishAuthoredAction(actor, "missing-action"); yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Script_cup_hold")); Assert.That(actor.Ready, Is.True);
            actor.Play("Idle"); FinishAuthoredAction(actor, "Behavior_listen"); yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Behavior_listen"));
            FinishAuthoredAction(actor, "Idle"); yield return null; yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Behavior_listen"), "Automatic links must not cycle back into an already visited action.");
            Assert.That(actor.Play("Idle"), Is.True, "An explicit request starts a new chain.");
            Assert.That(actor.CurrentAction, Is.EqualTo("Idle"));
        }

        [Test]
        public void OnlyAuthoredPersistentPosesSurviveDefaultDialogueRequests()
        {
            var actor = Create("soyo-casual"); actor.Play("Script_cup_hold");
            ActiveClip(actor).preserveAcrossDialogue = true;
            Assert.That(actor.PlayDefault("Behavior_listen"), Is.True);
            Assert.That(actor.CurrentAction, Is.EqualTo("Script_cup_hold"));
            actor.Play("Idle"); Assert.That(actor.CurrentAction, Is.EqualTo("Idle"));
            Assert.That(actor.PlayDefault("Behavior_listen"), Is.True);
            Assert.That(actor.CurrentAction, Is.EqualTo("Behavior_listen"));
        }

        [Test]
        public void AuthoredContextSelectsCompatibleMotionAndExplicitIdleClearsIt()
        {
            var actor = Create("soyo-casual"); actor.Play("Script_cup_hold");
            ActiveClip(actor).motionContext = "test-cup";
            var catalog = (PixelCharacterCatalog)typeof(PixelCharacterPortrait).GetField("catalog",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(actor);
            catalog.contextActions = new[] {
                new PixelCharacterContextAction { context = "test-cup", action = "context-only-request", target = "Behavior_listen" },
                new PixelCharacterContextAction { context = "test-cup", action = "Idle", target = "Behavior_sad" }
            };
            Assert.That(actor.CanPlay("context-only-request"), Is.True);
            Assert.That(actor.Play("context-only-request"), Is.True);
            Assert.That(actor.CurrentAction, Is.EqualTo("Behavior_listen"));
            ActiveClip(actor).motionContext = "test-cup";
            actor.Play("Idle"); Assert.That(actor.CurrentAction, Is.EqualTo("Idle"));
            Assert.That(actor.CanPlay("context-only-request"), Is.False);
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator OldClipWithoutSuccessorStillHoldsItsFinalFrame()
        {
            var actor = Create("soyo-casual"); actor.Play("Script_cup_hold");
            FinishAuthoredAction(actor, null); yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Script_cup_hold"));
            Assert.That(actor.CurrentFrame, Is.EqualTo(ActiveClip(actor).frames.Length - 1));
        }

        [Test]
        public void EmptyNarrativeHistoryDoesNotEraseExplicitFocusCommand()
        {
            var actor = Create("soyo-casual");
            var stage = StageWithPixelSlot(actor, out var slot, out var profile);
            try
            {
                Assert.That((bool)typeof(PixelCharacterPortrait).GetMethod("SetExpression")
                    .Invoke(actor, new object[] { "script_focus_lost" }), Is.True);
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(CharacterStagePresenter).GetMethod("ApplyPersistentFocus", flags).Invoke(stage, new[] { slot });
                Assert.That(actor.FocusLost, Is.True);
            }
            finally { Object.DestroyImmediate(profile); }
        }

        [Test]
        public void ReactionWithoutExpressionDoesNotBorrowPreviousDialogueSmile()
        {
            var actor = Create("soyo-casual");
            var stage = StageWithPixelSlot(actor, out var slot, out var profile);
            try
            {
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(CharacterStagePresenter).GetField("expressionTag", flags).SetValue(stage, "smile");
                typeof(CharacterStagePresenter).GetMethod("ApplyExpression", flags)
                    .Invoke(stage, new object[] { slot, null, "reaction-test", true });
                Assert.That(actor.CurrentExpressionTag, Is.Not.EqualTo("smile"));
            }
            finally { Object.DestroyImmediate(profile); }
        }

        private CharacterStagePresenter StageWithPixelSlot(PixelCharacterPortrait actor, out object slot, out CharacterModelProfile profile)
        {
            var go = new GameObject("Isolated stage state");
            owned.Add(go);
            var stage = go.AddComponent<CharacterStagePresenter>();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var slotType = typeof(CharacterStagePresenter).GetNestedType("Slot", System.Reflection.BindingFlags.NonPublic);
            slot = System.Activator.CreateInstance(slotType, true);
            profile = ScriptableObject.CreateInstance<CharacterModelProfile>();
            profile.characterId = "suyo"; profile.motionControlsExpression = true;
            slotType.GetField("Profile").SetValue(slot, profile);
            slotType.GetField("Pixel").SetValue(slot, actor);
            slotType.GetField("Shown").SetValue(slot, true);
            typeof(CharacterStagePresenter).GetField("snapshot", flags).SetValue(stage, new NeonTeahouse.Flow.Day1Snapshot());
            return stage;
        }

        [Test]
        public void ExplicitSmileAndSadKeepCurrentBodyActionAndMouthClosure()
        {
            var actor = Create("soyo-casual");
            var setExpression = typeof(PixelCharacterPortrait).GetMethod("SetExpression");
            Assert.That(setExpression, Is.Not.Null, "Existing cues need an expression channel independent of body motion.");
            foreach (var action in new[] { "Idle", "Behavior_listen" })
            {
                Assert.That(actor.Play(action), Is.True);
                var frame = actor.CurrentFrame;
                var body = OverlaySource(actor, "Body");
                Assert.That((bool)setExpression.Invoke(actor, new object[] { "smile" }), Is.True);
                var smile = OverlaySource(actor, "Face");
                Assert.That(smile.width, Is.GreaterThan(0));
                Assert.That((bool)setExpression.Invoke(actor, new object[] { "sad" }), Is.True);
                Assert.That(OverlaySource(actor, "Face"), Is.Not.EqualTo(smile));
                Assert.That(actor.CurrentAction, Is.EqualTo(action));
                Assert.That(actor.CurrentFrame, Is.EqualTo(frame));
                Assert.That(OverlaySource(actor, "Body"), Is.EqualTo(body));
                actor.CloseMouth();
                Assert.That(actor.MouthOpen, Is.False);
            }
        }

        [Test]
        public void TearsRemainOnIdleAndCupAndClearAfterRecovery()
        {
            var actor = Create("soyo-casual");
            Assert.That(actor.Play("Script_tears_fall"), Is.True);
            Assert.That(actor.Play("Idle"), Is.True);
            Assert.That(OverlaySource(actor, "Tears").width, Is.GreaterThan(0), "Idle must retain the visible tear layer.");
            Assert.That(actor.Play("Script_cup_hold"), Is.True);
            Assert.That(OverlaySource(actor, "Tears").width, Is.GreaterThan(0));
            Assert.That(actor.Play("Script_recover_tears"), Is.True);
            actor.Play("Idle");
            Assert.That(OverlaySource(actor, "Tears").width, Is.Zero);
        }

        private static Rect OverlaySource(PixelCharacterPortrait actor, string layer)
        {
            var child = actor.transform.Find(layer);
            if (child == null) return default;
            var source = typeof(PixelCharacterGraphic).GetField("source",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return (Rect)source.GetValue(child.GetComponent<PixelCharacterGraphic>());
        }

        [Test]
        public void DefocusedEyesBlinkAndReturnToDefocusedPixels()
        {
            var actor = Create("soyo-casual");
            var privateFields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var clip = (PixelCharacterClip)typeof(PixelCharacterPortrait).GetField("clip", privateFields).GetValue(actor);
            actor.SetFocusLost(true);
            var eyes = actor.transform.Find("Eyes").GetComponent<PixelCharacterGraphic>();
            var sourceField = typeof(PixelCharacterGraphic).GetField("source", privateFields);
            var elapsed = typeof(PixelCharacterPortrait).GetField("elapsed", privateFields);
            var render = typeof(PixelCharacterPortrait).GetMethod("RenderFrame", privateFields);
            elapsed.SetValue(actor, 3.95f);
            render.Invoke(actor, null);
            Assert.That((Rect)sourceField.GetValue(eyes), Is.EqualTo(clip.frames[actor.CurrentFrame].blink.source.Value));
            elapsed.SetValue(actor, 4.2f);
            render.Invoke(actor, null);
            Assert.That((Rect)sourceField.GetValue(eyes), Is.EqualTo(clip.frames[actor.CurrentFrame].defocused.source.Value));
            Assert.That(actor.FocusLost, Is.True);
        }

        [Test]
        public void ImportedSoyoFramesFitActualTextureDimensions()
        {
            var actor = Create("soyo-casual");
            Assert.That(actor.Play("Behavior_listen"), Is.True);
            Assert.That(actor.Play("Script_cup_hold"), Is.True);
        }

        [Test]
        public void DownscaledSheetIsRejectedInsteadOfRenderingFloatingMouth()
        {
            var body = new Texture2D(32, 16);
            var overlay = new Texture2D(16, 16);
            try
            {
                var clip = new PixelCharacterClip { frames = new[] { new PixelCharacterFrame {
                    body = new PixelCharacterRect { x = 0, y = 0, width = 256, height = 224 } } } };
                Assert.That(PixelCharacterPortrait.RegionsFit(clip, body, overlay), Is.False);
            }
            finally { Object.DestroyImmediate(body); Object.DestroyImmediate(overlay); }
        }

        [Test]
        public void NonLoopingFrameSequenceKeepsEndpointAndLoopReturnsToFirst()
        {
            var clip = new PixelCharacterClip { duration = 2, loop = false,
                frames = new[] { new PixelCharacterFrame { time = 0 }, new PixelCharacterFrame { time = 1 }, new PixelCharacterFrame { time = 2 } } };
            Assert.That(clip.FrameAt(2), Is.EqualTo(2));
            Assert.That(clip.FrameAt(30), Is.EqualTo(2));
            clip.loop = true;
            Assert.That(clip.FrameAt(2), Is.EqualTo(0));
        }
    }
}
