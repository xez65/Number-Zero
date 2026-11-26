using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>Transient display data only. Never written to the campaign save.</summary>
    public sealed class PixelPortraitDisplayState
    {
        internal string outfit, direction, characterId, action, expression;
        internal float elapsed, tearElapsed;
        internal bool focusLost, tearsWet, completionHandled;
        internal string[] actionChain;
    }

    public sealed partial class PixelCharacterPortrait
    {
        public bool SupportsPersistentProps => catalog?.contextActions != null && catalog.contextActions.Length > 0;
        // Deliberately excludes frames, rectangles and texture names. History reads metadata
        // only, lazily once per encountered action, and never acquire any texture leases.
        [Serializable] private sealed class ClipPresentationMetadata
        {
            public string action, nextAction, motionContext;
            public bool preserveAcrossDialogue, loop;
        }
        private readonly Dictionary<string, ClipPresentationMetadata> presentationMetadata =
            new Dictionary<string, ClipPresentationMetadata>(StringComparer.Ordinal);

        public PixelPortraitDisplayState CaptureDisplayState()
        {
            if (!Ready || !animationEnabled) return null;
            return new PixelPortraitDisplayState {
                outfit = outfit, direction = direction, characterId = CharacterId,
                action = CurrentAction, expression = CurrentExpressionTag,
                elapsed = elapsed, tearElapsed = tearElapsed, focusLost = focusLost, tearsWet = tearsWet,
                completionHandled = completionHandled, actionChain = new List<string>(actionChain).ToArray()
            };
        }

        public bool RestoreDisplayState(PixelPortraitDisplayState state)
        {
            if (state == null || !animationEnabled || state.outfit != outfit || state.direction != direction ||
                state.characterId != CharacterId || !PlayInternal(state.action, true, true)) return false;
            elapsed = Mathf.Max(0, state.elapsed);
            tearElapsed = Mathf.Max(0, state.tearElapsed);
            completionHandled = state.completionHandled;
            actionChain.Clear();
            foreach (var action in state.actionChain ?? Array.Empty<string>()) actionChain.Add(action);
            expression = catalog.FindExpression(state.expression);
            focusLost = state.focusLost; tearsWet = state.tearsWet;
            mouthState = 0;
            // The overlay pause and synchronous atlas load are not animation time.
            lastTickTime = Time.realtimeSinceStartupAsDouble;
            RenderFrame();
            return true;
        }

        /// <summary>Project an already completed authored command without playing it.</summary>
        public string ProjectStableAction(string previousStableAction, string requestedAction)
        {
            if (!animationEnabled || !SupportsPersistentProps || string.IsNullOrEmpty(requestedAction)) return previousStableAction;
            var previous = PresentationMetadata(previousStableAction);
            var action = catalog.ResolveAction(previous?.motionContext, requestedAction);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            while (!string.IsNullOrEmpty(action) && visited.Add(action))
            {
                var data = PresentationMetadata(action);
                if (data == null) return previousStableAction;
                if (data.loop)
                    return data.preserveAcrossDialogue && !string.IsNullOrEmpty(data.motionContext) ? action : null;
                if (string.IsNullOrEmpty(data.nextAction))
                    return data.preserveAcrossDialogue && !string.IsNullOrEmpty(data.motionContext) ? action : null;
                action = data.nextAction;
            }
            return previousStableAction;
        }

        public bool RestoreStableAction(string action)
        {
            var data = PresentationMetadata(action);
            if (!animationEnabled || data == null || !data.preserveAcrossDialogue || string.IsNullOrEmpty(data.motionContext)) return false;
            if (!PlayInternal(action, true, true)) return false;
            // Non-looping stable poses have no successor: display their final pose, not a replay.
            if (!clip.loop) { elapsed = Mathf.Max(clip.duration, clip.frames[clip.frames.Length - 1].time); completionHandled = true; }
            mouthState = 0;
            lastTickTime = Time.realtimeSinceStartupAsDouble;
            RenderFrame();
            return true;
        }

        private ClipPresentationMetadata PresentationMetadata(string action)
        {
            if (string.IsNullOrEmpty(action)) return null;
            if (presentationMetadata.TryGetValue(action, out var cached)) return cached;
            var path = catalog?.Find(direction, action);
            var text = string.IsNullOrEmpty(path) ? null : Resources.Load<TextAsset>(path);
            ClipPresentationMetadata value = null;
            if (text != null)
                try { value = JsonUtility.FromJson<ClipPresentationMetadata>(text.text); }
                finally { Resources.UnloadAsset(text); }
            presentationMetadata[action] = value;
            return value;
        }
    }
}
