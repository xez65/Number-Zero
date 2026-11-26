using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class CharacterStagePresenter
    {
        private sealed class CoveredPixelSlot
        {
            public string key, characterId, outfit, motion, expression, focusCommand, tearCommand;
            public bool idle;
            public PixelPortraitDisplayState display;
        }
        private CoveredPixelSlot coveredProtagonist, coveredGuest;
        private FourDayNarrativeContent recoveryContent;
        private readonly Dictionary<string, NarrativeNode> recoveryNodes = new Dictionary<string, NarrativeNode>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> recoverySequences = new Dictionary<string, string>(StringComparer.Ordinal);
        private NarrativeBackgroundMap recoveryBackgrounds;
        private bool recoveryBackgroundsLoaded;

        /// <summary>Temporarily cover a scene. Actor resources still release on disable.</summary>
        public void SuspendForOverlay()
        {
            if (!suspended && nativePixelCharacters)
            {
                var key = PixelRecoveryKey();
                coveredProtagonist = CaptureCoveredPixel(protagonist, key);
                coveredGuest = CaptureCoveredPixel(guest, key);
            }
            SuspendCore();
        }

        private void SuspendForView(Day1View target)
        {
            if (target != null && (target.MenuVisible || target.StoryVisible || target.CabinetVisible)) SuspendForOverlay();
            else Suspend();
        }

        private void ClearPixelRecovery()
        {
            coveredProtagonist = coveredGuest = null;
        }

        private CoveredPixelSlot CaptureCoveredPixel(Slot slot, string key)
        {
            // Reactions are short operation feedback, not persistent authored history.
            if (key == null || slot?.Pixel == null || !slot.Shown || slot == reactionSlot) return null;
            var display = slot.Pixel.CaptureDisplayState();
            return display == null ? null : new CoveredPixelSlot { key = key,
                characterId = slot.Profile.characterId, outfit = slot.Pixel.Outfit, display = display,
                idle = slot.IdleAccepted, motion = slot.MotionAccepted, expression = slot.ExpressionAccepted,
                focusCommand = slot.PixelFocusCommand, tearCommand = slot.PixelTearCommand };
        }

        private string PixelRecoveryKey()
        {
            if (snapshot == null || string.IsNullOrEmpty(snapshot.campaignId)) return null;
            return snapshot.campaignId + "\n" + night + "\n" + phase + "\n" + mode + "\n" +
                (lineKey ?? "") + "\n" + (snapshot.narrativeCursor?.sequenceId ?? "") + "\n" +
                (content?.narrative?.revision ?? "") + "\n" + PixelScene();
        }

        private void RecoverPixelPresentation()
        {
            if (!nativePixelCharacters) { ClearPixelRecovery(); return; }
            EnsureRecoveryIndex();
            var scene = PixelScene();
            var sessionScene = snapshot.campaignId + "\n" + night + "\n" + scene;
            var key = PixelRecoveryKey();
            RecoverPixelSlot(protagonist, coveredProtagonist, key, sessionScene, scene);
            RecoverPixelSlot(guest, coveredGuest, key, sessionScene, scene);
            ClearPixelRecovery();
        }

        private void RecoverPixelSlot(Slot slot, CoveredPixelSlot covered, string key, string sessionScene, string scene)
        {
            if (slot?.Pixel == null || !slot.Shown || slot.PixelRecoveryScene == sessionScene) return;
            // A changed campaign/place must clear the old context even when the same actor is reused.
            ResetPlayback(slot);
            slot.Pixel.Play("Idle");
            slot.Pixel.SetFocusLost(false); slot.Pixel.SetTearsWet(false);
            slot.PersistentSnapshot = null; slot.PersistentLineKey = null;
            slot.PixelFocusCommand = slot.PixelTearCommand = null;
            slot.PixelRecoveryScene = sessionScene;
            if (!slot.Pixel.AnimationEnabled) return; // Preserve the established static-mode contract.
            if (covered != null && key != null && covered.key == key && covered.characterId == slot.Profile.characterId &&
                covered.outfit == slot.Pixel.Outfit && slot.Pixel.RestoreDisplayState(covered.display))
            {
                slot.IdleAccepted = covered.idle; slot.MotionAccepted = covered.motion;
                slot.ExpressionAccepted = covered.expression;
                slot.PixelFocusCommand = covered.focusCommand; slot.PixelTearCommand = covered.tearCommand;
                // Focus/tear projections already contributed to the captured display state.
                slot.PersistentSnapshot = snapshot; slot.PersistentLineKey = lineKey;
                return;
            }
            if (TryRestoreNativeTeaFeedback(slot)) return;
            var stable = ProjectReadPixelPose(slot, scene);
            if (!string.IsNullOrEmpty(stable)) slot.Pixel.RestoreStableAction(stable);
        }

        private void EnsureRecoveryIndex()
        {
            if (recoveryContent != content?.narrative)
            {
                recoveryContent = content?.narrative;
                recoveryNodes.Clear(); recoverySequences.Clear();
                foreach (var sequence in recoveryContent?.sequences ?? Array.Empty<NarrativeSequence>())
                    foreach (var node in sequence.nodes ?? Array.Empty<NarrativeNode>())
                    { recoveryNodes[node.id] = node; recoverySequences[node.id] = sequence.id; }
            }
            if (recoveryBackgroundsLoaded) return;
            recoveryBackgroundsLoaded = true;
            var source = Resources.Load<TextAsset>("NarrativeBackgroundMap");
            if (source == null) return;
            try { recoveryBackgrounds = NarrativeBackgroundMap.Parse(source.text); }
            finally { Resources.UnloadAsset(source); }
        }

        private string PixelScene()
        {
            var node = snapshot?.Phase == Day1Phase.Narrative ? NarrativeSequencePlayer.Current(content, snapshot) : null;
            if (node != null) return SceneOf(node, snapshot.narrativeCursor.sequenceId, false);
            return page == Page.Backroom ? "teahouse-backroom-night" : "bg-teahouse-current";
        }

        private string SceneOf(NarrativeNode node, string sequence, bool complete)
        {
            // Background events define actual scene boundaries, including within a paragraph.
            return NarrativeBackgroundSelection.Resolve(recoveryBackgrounds, node, sequence,
                snapshot?.tomoriOutcome, complete ? node.text.Length : 0).BackgroundId;
        }

        private string ProjectReadPixelPose(Slot slot, string scene)
        {
            var history = snapshot.readNarrativeNodes;
            if (!slot.Pixel.SupportsPersistentProps || history == null || recoveryNodes.Count == 0) return null;
            var start = history.Count;
            for (var i = history.Count - 1; i >= 0; i--)
            {
                if (!recoveryNodes.TryGetValue(history[i], out var node)) break;
                var sequence = recoverySequences[node.id];
                // Do not recover a previous day, flashback, former visitor or outfit.
                if (!sequence.StartsWith("day" + night + ".", StringComparison.Ordinal) ||
                    SceneOf(node, sequence, true) != scene || !WasPixelActorPresent(slot, node)) break;
                start = i;
            }
            string stable = null;
            for (var i = start; i < history.Count; i++)
            {
                var node = recoveryNodes[history[i]];
                if (node.id == snapshot.narrativeCursor?.nodeId || node.kind != "line" || !NarrativeSequencePlayer.IsVisible(node, snapshot)) continue;
                var production = ProductionDirection(node.id);
                string motion = null;
                if (production?.nativeTargetId == slot.Profile.characterId && !string.IsNullOrEmpty(production.nativeGestureTag))
                    motion = production.nativeGestureTag;
                else
                {
                    var direction = !string.IsNullOrEmpty(production?.behavior?.tag) ? production.behavior : node.behavior;
                    if (direction?.targetId == slot.Profile.characterId && slot.Profile.TryGetBehavior(direction.tag, out var binding))
                        motion = binding.motionTag;
                }
                if (!string.IsNullOrEmpty(motion)) stable = slot.Pixel.ProjectStableAction(stable, motion);
            }
            return stable;
        }

        private bool WasPixelActorPresent(Slot slot, NarrativeNode node)
        {
            if (slot.Profile.characterId != "taki") return node.guestId == slot.Profile.characterId;
            return (ProductionDirection(node.id)?.takiOutfit ?? "casual") ==
                (string.IsNullOrEmpty(slot.Profile.outfitId) ? "casual" : slot.Profile.outfitId);
        }
    }
}
