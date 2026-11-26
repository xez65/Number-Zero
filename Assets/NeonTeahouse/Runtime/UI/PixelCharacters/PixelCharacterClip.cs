using System;
using UnityEngine;

namespace NeonTeahouse.UI
{
    // Texture regions and destination rectangles use top-left pixel coordinates.
    // Resources paths keep clips lazy: a catalog never retains the entire cast's textures.
    [Serializable]
    public sealed class PixelCharacterCatalog
    {
        public int version;
        public string character;
        public string characterId;
        public PixelCharacterClipReference[] clips = Array.Empty<PixelCharacterClipReference>();
        public PixelCharacterExpression[] expressions = Array.Empty<PixelCharacterExpression>();
        public PixelCharacterContextAction[] contextActions = Array.Empty<PixelCharacterContextAction>();
        public string ResolveAction(string context, string action)
        {
            if (!string.IsNullOrEmpty(context) && action != "Idle")
                foreach (var entry in contextActions ?? Array.Empty<PixelCharacterContextAction>())
                    if (entry != null && entry.context == context && entry.action == action && !string.IsNullOrEmpty(entry.target))
                        return entry.target;
            return action;
        }
        public PixelCharacterExpression FindExpression(string tag)
        {
            foreach (var expression in expressions ?? Array.Empty<PixelCharacterExpression>())
                if (expression.tag == tag) return expression;
            return null;
        }
        public string Find(string view, string action)
        {
            foreach (var clip in clips)
                if (clip.view == view && clip.action == action) return clip.resource;
            return null;
        }
    }

    [Serializable]
    public sealed class PixelCharacterContextAction
    {
        public string context, action, target;
    }

    [Serializable]
    public sealed class PixelCharacterExpression
    {
        public string tag, state, focus;
    }

    [Serializable]
    public sealed class PixelCharacterClipReference
    {
        public string view, action, resource;
    }

    [Serializable]
    public sealed class PixelCharacterClip
    {
        public int version, width, height;
        public string action, bodyTexture, overlayTexture;
        public string nextAction;
        public string motionContext;
        public bool preserveAcrossDialogue;
        public float duration;
        public bool loop;
        public bool controlsTearTimeline;
        public PixelCharacterFrame[] frames = Array.Empty<PixelCharacterFrame>();

        public int FrameAt(float elapsed)
        {
            if (frames == null || frames.Length == 0) return -1;
            var time = loop && duration > 0 ? Mathf.Repeat(Mathf.Max(0, elapsed), duration) : Mathf.Max(0, elapsed);
            var low = 0;
            var high = frames.Length - 1;
            while (low < high)
            {
                var mid = (low + high + 1) / 2;
                if (frames[mid].time <= time + .00001f) low = mid;
                else high = mid - 1;
            }
            return low;
        }
    }

    [Serializable]
    public sealed class PixelCharacterFrame
    {
        public float time;
        public string defaultFaceState;
        public bool authoredBlink;
        public int tearPhase;
        public PixelCharacterRect body;
        public PixelCharacterRegion closed, small, open, focused, defocused, blink;
        public PixelCharacterRegion tearStart, tearDown, tearLow;
        public PixelCharacterFace[] faces = Array.Empty<PixelCharacterFace>();
        public PixelCharacterFace FindFace(string state)
        {
            if (string.IsNullOrEmpty(state)) return null;
            foreach (var face in faces ?? Array.Empty<PixelCharacterFace>())
                if (face.state == state) return face;
            return null;
        }
    }

    [Serializable]
    public sealed class PixelCharacterFace
    {
        public string state;
        public PixelCharacterRegion head, closed, small, open, focused, defocused, blink;
    }

    [Serializable]
    public sealed class PixelCharacterRegion
    {
        public PixelCharacterRect source;
        public PixelCharacterRect destination;
    }

    [Serializable]
    public struct PixelCharacterRect
    {
        public float x, y, width, height;
        public Rect Value => new Rect(x, y, width, height);
    }
}
