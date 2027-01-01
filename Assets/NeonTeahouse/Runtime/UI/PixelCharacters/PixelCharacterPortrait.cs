using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// Native uGUI playback of authored pixel frames. The text owner supplies mouth state;
    /// no independent speaking oscillator or whole-portrait movement is used here.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed partial class PixelCharacterPortrait : MonoBehaviour
    {
        [SerializeField] private string outfit = "soyo-bust-candidate";
        [SerializeField] private string direction = "front";
        [SerializeField] private Rect sourceWindow = new Rect(0, 0, 256, 224);
        private PixelCharacterCatalog catalog;
        private PixelCharacterClip clip;
        private PixelCharacterTextureLease bodyLease, overlayLease;
        private PixelCharacterGraphic body, faceGraphic, eyes, mouth, tears;
        private float elapsed, tearElapsed;
        private double lastTickTime;
        private bool paused, focusLost, tearsWet;
        private bool animationEnabled = true;
        private bool completionHandled;
        private readonly HashSet<string> actionChain = new HashSet<string>(StringComparer.Ordinal);
        public bool AnimationEnabled => animationEnabled;
        private int mouthState;
        private PixelCharacterExpression expression;
        private Vector2 eyeGazeOffset;
        public Vector2 EyeGazeOffset => eyeGazeOffset;

        public void SetEyeGazeOffset(Vector2 pixelOffset)
        {
            var snapped = new Vector2(Mathf.Round(pixelOffset.x), Mathf.Round(pixelOffset.y));
            if (snapped == eyeGazeOffset) return;
            eyeGazeOffset = snapped;
            if (eyes != null)
            {
                var rt = (RectTransform)eyes.transform;
                rt.anchoredPosition = eyeGazeOffset;
            }
        }
        public string Outfit => outfit;
        public string CharacterId => catalog?.characterId;
        public string CurrentAction => clip?.action;
        public bool Ready => clip != null && bodyLease?.Texture != null;
        public bool MouthOpen => !paused && mouthState > 0;
        public bool FocusLost => focusLost;
        public bool TearsWet => tearsWet;
        public string CurrentExpressionTag => expression?.tag;
        public int CurrentFrame { get; private set; } = -1;
        public static int LoadedTextureCount => PixelCharacterTextureLease.LoadedCount;

        public bool Bind(string characterOutfit, string view = "front")
        {
            if (Ready && outfit == characterOutfit && direction == view) return true;
            ReleaseClip();
            catalog = null;
            presentationMetadata.Clear();
            expression = null;
            outfit = characterOutfit;
            direction = view;
            focusLost = false;
            tearsWet = false;
            tearElapsed = 0;
            CloseMouth();
            var text = PixelCharacterTextureLease.LoadAsset<TextAsset>("PixelCharacters/" + outfit + "/catalog");
            if (text == null) return false;
            try { catalog = JsonUtility.FromJson<PixelCharacterCatalog>(text.text); }
            finally { Resources.UnloadAsset(text); }
            EnsureGraphics();
            return Play("Idle");
        }

        public bool CanPlay(string action) => catalog?.Find(direction, catalog.ResolveAction(clip?.motionContext, action)) != null;

        // An untagged line or a listener's idle request must not remove an authored prop.
        // Explicit Play calls, a different outfit, or hiding the actor still reset the pose.
        public bool PlayDefault(string action) => Ready && clip.preserveAcrossDialogue || Play(action);

        public bool Play(string action, bool restart = true) => PlayInternal(action, restart, false);

        private bool PlayInternal(string action, bool restart, bool successor)
        {
            if (!animationEnabled) action = "Idle";
            else if (!successor && catalog != null) action = catalog.ResolveAction(clip?.motionContext, action);
            if (!restart && CurrentAction == action) return Ready;
            var resource = catalog?.Find(direction, action);
            if (string.IsNullOrEmpty(resource)) return false;
            var text = PixelCharacterTextureLease.LoadAsset<TextAsset>(resource);
            if (text == null) return false;
            PixelCharacterClip next;
            try { next = JsonUtility.FromJson<PixelCharacterClip>(text.text); }
            finally { Resources.UnloadAsset(text); }
            if (next == null || next.frames == null || next.frames.Length == 0 || next.width <= 0 || next.height <= 0) return false;
            // Acquire first so replaying an existing texture never unloads it underneath the renderer.
            var nextBody = PixelCharacterTextureLease.Acquire(next.bodyTexture);
            var nextOverlay = PixelCharacterTextureLease.Acquire(next.overlayTexture);
            if (nextBody == null || nextOverlay == null)
            { nextBody?.Dispose(); nextOverlay?.Dispose(); return false; }
            if (!RegionsFit(next, nextBody.Texture, nextOverlay.Texture))
            { nextBody.Dispose(); nextOverlay.Dispose(); return false; }
            ReleaseClip();
            bodyLease = nextBody;
            overlayLease = nextOverlay;
            clip = next;
            elapsed = 0;
            // Loading a new atlas may consume most of this frame. Start after it is ready,
            // rather than charging the whole frame's unscaledDeltaTime to the new action.
            lastTickTime = Time.realtimeSinceStartupAsDouble;
            completionHandled = false;
            if (!successor) actionChain.Clear();
            actionChain.Add(action);
            if (action == "Script_focus_lost") focusLost = true;
            else if (action == "Script_focus_return") focusLost = false;
            if (action == "Script_tears_fall") SetTearsWet(true);
            else if (action == "Script_recover_tears") SetTearsWet(false);
            EnsureGraphics();
            RenderFrame();
            return true;
        }

        public static bool RegionsFit(PixelCharacterClip value, Texture2D bodyTexture, Texture2D overlayTexture)
        {
            if (value == null || bodyTexture == null || overlayTexture == null) return false;
            foreach (var frame in value.frames)
            {
                if (!Inside(frame.body.Value, bodyTexture)) return false;
                foreach (var region in new[] { frame.closed, frame.small, frame.open, frame.focused,
                    frame.defocused, frame.blink, frame.tearStart, frame.tearDown, frame.tearLow })
                    if (HasRegion(region) && !Inside(region.source.Value, overlayTexture)) return false;
                foreach (var face in frame.faces ?? Array.Empty<PixelCharacterFace>())
                    foreach (var region in new[] { face.head, face.closed, face.small, face.open, face.focused, face.defocused, face.blink })
                        if (HasRegion(region) && !Inside(region.source.Value, overlayTexture)) return false;
            }
            return true;
        }

        private static bool Inside(Rect value, Texture2D texture) => value.x >= 0 && value.y >= 0 &&
            value.width > 0 && value.height > 0 && value.xMax <= texture.width && value.yMax <= texture.height;

        // JsonUtility materializes absent inline serializable objects as zero-valued instances.
        private static bool HasRegion(PixelCharacterRegion region) => region != null &&
            (region.source.width != 0 || region.source.height != 0);

        public void SetMouth(int state)
        {
            mouthState = !animationEnabled || paused || !isActiveAndEnabled ? 0 : Mathf.Clamp(state, 0, 2);
            RenderFrame(); // Completion must close in the exact update that reveals the final glyph.
        }

        public void CloseMouth() { mouthState = 0; RenderFrame(); }
        public bool SetExpression(string tag)
        {
            var next = string.IsNullOrEmpty(tag) ? null : catalog?.FindExpression(tag);
            if (!string.IsNullOrEmpty(tag) && next == null) return false;
            expression = next;
            if (next?.focus == "defocused") focusLost = true;
            else if (next?.focus == "focused") focusLost = false;
            RenderFrame();
            return true;
        }
        public void SetFocusLost(bool value) { if (focusLost == value) return; focusLost = value; RenderFrame(); }
        public void SetTearsWet(bool value)
        {
            if (tearsWet == value) return;
            tearsWet = value;
            tearElapsed = 0;
            RenderFrame();
        }
        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value; lastTickTime = Time.realtimeSinceStartupAsDouble;
            if (value) CloseMouth();
        }
        public void SetAnimationEnabled(bool value)
        {
            if (animationEnabled == value) return;
            animationEnabled = value;
            CloseMouth();
            if (catalog != null) Play("Idle");
        }
        public void SetSourceWindow(Rect window)
        {
            if (window.width <= 0 || window.height <= 0) throw new ArgumentOutOfRangeException(nameof(window));
            sourceWindow = window;
            RenderFrame();
        }

        private void Update()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            var delta = (float)Math.Max(0, now - lastTickTime);
            lastTickTime = now;
            if (!Ready || paused || !animationEnabled) return;
            elapsed += delta;
            if (tearsWet) tearElapsed += delta;
            if (!clip.loop && !completionHandled && elapsed >= Mathf.Max(clip.duration, clip.frames[clip.frames.Length - 1].time))
            {
                completionHandled = true;
                var successor = clip.nextAction;
                // A broken or cyclic link holds the last valid pose and is tried only once.
                if (!string.IsNullOrEmpty(successor) && !actionChain.Contains(successor))
                    PlayInternal(successor, true, true);
            }
            RenderFrame();
        }

        private void EnsureGraphics()
        {
            if (body != null) return;
            body = CreateLayer("Body");
            faceGraphic = CreateLayer("Face");
            eyes = CreateLayer("Eyes");
            mouth = CreateLayer("Mouth");
            tears = CreateLayer("Tears");
        }

        private PixelCharacterGraphic CreateLayer(string name)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(PixelCharacterGraphic));
            child.transform.SetParent(transform, false);
            var rect = (RectTransform)child.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = child.GetComponent<PixelCharacterGraphic>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private void RenderFrame()
        {
            if (!Ready || body == null) return;
            CurrentFrame = clip.FrameAt(elapsed);
            var frame = clip.frames[CurrentFrame];
            var size = sourceWindow.size;
            var face = frame.FindFace(expression?.state ?? frame.defaultFaceState);
            body.SetRegion(bodyLease.Texture, frame.body.Value,
                new Rect(-sourceWindow.position, new Vector2(clip.width, clip.height)), size);
            SetOverlay(faceGraphic, face?.head, size);
            // A blink briefly covers either eye state; opening returns to that same state.
            var blink = face?.blink ?? frame.blink;
            var eyeRegion = (frame.authoredBlink || !paused && elapsed % 4.1f >= 3.9f) && HasRegion(blink) ? blink :
                focusLost ? face?.defocused ?? frame.defocused : face?.focused ?? frame.focused;
            SetOverlay(eyes, eyeRegion, size);
            var mouthRegion = paused || mouthState == 0 ? face?.closed ?? frame.closed :
                mouthState == 1 ? face?.small ?? frame.small : face?.open ?? frame.open;
            SetOverlay(mouth, mouthRegion, size);
            // These two authored actions already contain their falling/wiping tear phases.
            // Other actions receive the persistent layer, including Idle after the action.
            var authoredTears = face == null && (clip.action == "Script_tears_fall" || clip.action == "Script_recover_tears");
            var tearRegion = !tearsWet || authoredTears ? null :
                tearElapsed < .35f ? frame.tearStart : tearElapsed < .8f ? frame.tearDown : frame.tearLow;
            if (clip.controlsTearTimeline)
                tearRegion = frame.tearPhase == 1 ? frame.tearStart : frame.tearPhase == 2 ? frame.tearDown :
                    frame.tearPhase == 3 ? frame.tearLow : null;
            SetOverlay(tears, tearRegion, size);
        }

        private void SetOverlay(PixelCharacterGraphic graphic, PixelCharacterRegion region, Vector2 size)
        {
            if (!HasRegion(region)) region = null;
            var destination = region?.destination.Value ?? default;
            destination.position -= sourceWindow.position;
            graphic.SetRegion(region == null ? null : overlayLease.Texture,
                region?.source.Value ?? default, destination, size);
        }

        private void ReleaseClip()
        {
            if (body != null) body.SetRegion(null, default, default, Vector2.one);
            if (faceGraphic != null) faceGraphic.SetRegion(null, default, default, Vector2.one);
            if (eyes != null) eyes.SetRegion(null, default, default, Vector2.one);
            if (mouth != null) mouth.SetRegion(null, default, default, Vector2.one);
            if (tears != null) tears.SetRegion(null, default, default, Vector2.one);
            clip = null;
            CurrentFrame = -1;
            bodyLease?.Dispose(); bodyLease = null;
            overlayLease?.Dispose(); overlayLease = null;
        }

        private void OnDisable() { CloseMouth(); ReleaseClip(); actionChain.Clear(); }
        private void OnEnable() { if (catalog != null) Play("Idle"); }
        private void OnDestroy() { ReleaseClip(); }
    }
}
