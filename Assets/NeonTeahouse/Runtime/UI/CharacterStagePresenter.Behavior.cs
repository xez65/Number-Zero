using NeonTeahouse.Content;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class CharacterStagePresenter
    {
        private string behaviorTargetId;
        private Slot reactionSlot;
        private DayCueEntry reactionCue;
        private float reactionUntil;
        private int reactionSerial;

        private DayCueEntry ResolveBehavior(CharacterBehaviorCue direction, string key)
        {
            if (direction == null || registry == null) return null;
            var profile = SceneCharacter(direction.targetId);
            if (profile == null) return null;
            if (profile.TryGetBehavior(direction.tag, out var binding))
                return new DayCueEntry { lineKey = key, gestureTag = binding.motionTag,
                    expressionTag = binding.expressionTag };
            Warn(profile.characterId, "behavior", direction.tag, "missing behavior mapping; using idle and neutral");
            return new DayCueEntry { lineKey = key, gestureTag = profile.idleTag };
        }

        /// <summary>Call only after an accepted command has rendered its result. Not saved or replayed on load.</summary>
        public bool React(CharacterBehaviorCue direction)
        {
            if (suspended || direction == null || registry == null || !Application.isPlaying) return false;
            var slot = FindVisibleSlot(SceneCharacter(direction.targetId));
            if (slot == null) return false; // Never summon a hidden or absent character to react.
            CancelReaction();
            var key = "reaction:" + ++reactionSerial;
            reactionCue = ResolveBehavior(direction, key);
            if (reactionCue == null) return false;
            reactionSlot = slot;
            reactionUntil = Time.time + 2.5f;
            ResetPlayback(slot);
            TickReaction();
            return true;
        }

        private void TickReaction()
        {
            if (reactionSlot == null) return;
            if (!reactionSlot.Shown || Time.time >= reactionUntil) { CancelReaction(); return; }
            if (!ModelVisible(reactionSlot)) return;
            if (reactionSlot.Cubism != null) reactionSlot.Cubism.LineKey = reactionCue.lineKey;
            ApplyMotion(reactionSlot, reactionCue.gestureTag, reactionCue.lineKey);
            ApplyExpression(reactionSlot, reactionCue.expressionTag, reactionCue.lineKey, true);
        }

        private void CancelReaction()
        {
            if (reactionSlot != null) ResetPlayback(reactionSlot);
            reactionSlot = null;
            reactionCue = null;
        }
    }
}
