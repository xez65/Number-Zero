using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.UI
{
    [Serializable] public sealed class ProductionCharacterDirection
    {
        public string nodeId;
        public string takiOutfit;
        public CharacterBehaviorCue behavior;
        // Optional authored pixel performance; the Cubism route keeps its existing cue.
        public string nativeTargetId;
        public string nativeGestureTag;
    }

    [Serializable] public sealed class ProductionCharacterDirections
    {
        public int schemaVersion;
        public string sourceRevision;
        public ProductionCharacterDirection[] nodes = Array.Empty<ProductionCharacterDirection>();
    }

    public sealed partial class CharacterStagePresenter
    {
        private TextAsset loadedDirectionAsset;
        private ProductionCharacterDirections productionDirections;
        private readonly Dictionary<string, ProductionCharacterDirection> productionByNode = new Dictionary<string, ProductionCharacterDirection>(StringComparer.Ordinal);
        private string currentOutfit;

        private ProductionCharacterDirection ProductionDirection(string id)
        {
            if (registry == null || registry.productionDirections == null || string.IsNullOrEmpty(id)) return null;
            if (loadedDirectionAsset != registry.productionDirections)
            {
                loadedDirectionAsset = registry.productionDirections;
                productionDirections = JsonUtility.FromJson<ProductionCharacterDirections>(loadedDirectionAsset.text);
                productionByNode.Clear();
                foreach (var item in productionDirections?.nodes ?? Array.Empty<ProductionCharacterDirection>())
                    productionByNode.Add(item.nodeId, item);
            }
            return productionByNode.TryGetValue(id, out var direction) ? direction : null;
        }

        private CharacterModelProfile SceneCharacter(string id) => registry == null ? null :
            registry.FindCharacter(id, id == "taki" ? currentOutfit : null);

        private CharacterModelProfile SceneProfile(CharacterModelProfile profile) => profile == null ? null : SceneCharacter(profile.characterId);

        private void ApplyPersistentFocus(Slot slot)
        {
            if (slot == null || (slot.Cubism == null && slot.Pixel == null) || !slot.Shown || snapshot == null || !slot.Profile.motionControlsExpression) return;
            if (slot.Pixel != null && ReferenceEquals(slot.PersistentSnapshot, snapshot) && slot.PersistentLineKey == lineKey) return;
            bool? focused = null;
            bool? tearsWet = null;
            string focusCommand = null, tearCommand = null;
            foreach (var id in snapshot.readNarrativeNodes)
            {
                var direction = ProductionDirection(id)?.behavior;
                if (direction?.targetId != slot.Profile.characterId) continue;
                if (direction.tag == "focus_lost" || direction.tag == "focus_return")
                { focused = direction.tag == "focus_return"; focusCommand = id; }
                if (direction.tag == "tears_fall" || direction.tag == "recover_tears")
                { tearsWet = direction.tag == "tears_fall"; tearCommand = id; }
            }
            var current = ProductionDirection(snapshot.narrativeCursor?.nodeId)?.behavior;
            var transition = current?.targetId == slot.Profile.characterId &&
                (current.tag == "focus_lost" || current.tag == "focus_return");
            if (transition) { focused = current.tag == "focus_return"; focusCommand = snapshot.narrativeCursor.nodeId; }
            if (current?.targetId == slot.Profile.characterId)
            {
                if (current.tag == "tears_fall" || current.tag == "recover_tears")
                { tearsWet = current.tag == "tears_fall"; tearCommand = snapshot.narrativeCursor.nodeId; }
            }
            if (slot.Pixel != null)
            {
                // No history directive means no override, not a command to restore a neutral face.
                // The same historical directive must not erase a later explicit expression cue.
                if (focused.HasValue && focusCommand != slot.PixelFocusCommand)
                { slot.Pixel.SetFocusLost(!focused.Value); slot.PixelFocusCommand = focusCommand; }
                if (tearsWet.HasValue && tearCommand != slot.PixelTearCommand)
                { slot.Pixel.SetTearsWet(tearsWet.Value); slot.PixelTearCommand = tearCommand; }
                slot.PersistentSnapshot = snapshot;
                slot.PersistentLineKey = lineKey;
            }
            else slot.Cubism.SetPersistentFocus(focused, transition ? lineKey : null);
        }
    }
}
