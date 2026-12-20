using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public readonly struct NarrativeBackgroundTransitionRequest
    {
        public readonly string NodeId, FromBackgroundId, ToBackgroundId, TransitionKind;
        public readonly Func<bool> ApplyAtBlack;
        public NarrativeBackgroundTransitionRequest(string nodeId, string from, string to, string kind, Func<bool> apply)
        { NodeId = nodeId; FromBackgroundId = from; ToBackgroundId = to; TransitionKind = kind; ApplyAtBlack = apply; }
    }

    /// <summary>Displays the current node projection; never advances story or writes saves.</summary>
    public sealed class NarrativeBackgroundPresenter : MonoBehaviour
    {
        private readonly Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> crops = new Dictionary<string, Sprite>();
        private readonly HashSet<string> missing = new HashSet<string>();
        private SpriteRenderer target, entryOverlay;
        private Sprite original;
        private Vector3 originalScale;
        private MaterialPropertyBlock properties, overlayProperties, originalProperties;
        private Material originalMaterial;
        private Day1View revealView;
        private NarrativeBackgroundProjection projection;
        private NarrativeNode activeNode;
        private NarrativeBackgroundFrame requestedFrame;
        private string requestedNodeId;
        private bool hasRequestedFrame;
        private long displayRevision;
        public string CurrentBackgroundId { get; private set; }
        public string CurrentNodeId => projection?.NodeId;
        public Sprite DisplayedSprite => target != null ? target.sprite : null;
        public Material DisplayMaterial => target != null ? target.sharedMaterial : null;
        public SpriteRenderer EntryOverlay => entryOverlay;
        public NarrativeBackgroundFrame CurrentFrame { get; private set; }
        // A single stage-wide mask may consume this. This class adds no background-only fade clock.
        public event Action<NarrativeBackgroundTransitionRequest> TransitionRequested;
        public event Action<string> BackgroundCommitted;

        public static string ResolveId(string context, string sequenceId) => NarrativeBackgroundSelection.ResolveContext(context, sequenceId);

        public void Configure(SpriteRenderer renderer)
        {
            if (renderer == null) throw new ArgumentNullException(nameof(renderer));
            if (target == renderer) return;
            if (target != null) throw new InvalidOperationException("Background presenter is already configured.");
            properties = new MaterialPropertyBlock(); overlayProperties = new MaterialPropertyBlock();
            originalProperties = new MaterialPropertyBlock();
            target = renderer; original = renderer.sprite; originalScale = renderer.transform.localScale;
            renderer.GetPropertyBlock(originalProperties); originalMaterial = renderer.sharedMaterial;
            var material = Resources.Load<Material>("NarrativeBackgroundMaterial");
            if (material != null) renderer.sharedMaterial = material;
            else Debug.LogError("Missing narrative background material: NarrativeBackgroundMaterial", this);
            NarrativeBackgroundMap map = null;
            var data = Resources.Load<TextAsset>("NarrativeBackgroundMap");
            try { if (data != null) map = NarrativeBackgroundMap.Parse(data.text); }
            catch (Exception e) { Debug.LogError("Narrative background map rejected: " + e.Message, this); }
            projection = new NarrativeBackgroundProjection(map);
            CurrentBackgroundId = null;
        }

        public void BindDialogueView(Day1View view)
        {
            if (revealView == view) return;
            if (revealView != null) revealView.DialogueRevealChanged -= OnDialogueReveal;
            revealView = view;
            if (projection != null) projection.ResetProgress();
            if (revealView != null) revealView.DialogueRevealChanged += OnDialogueReveal;
        }

        public void Refresh(Day1Content content, Day1Snapshot state)
        {
            if (target == null || content == null || state == null || projection == null) return;
            activeNode = state.Phase == Day1Phase.Narrative ? NarrativeSequencePlayer.Current(content, state) : null;
            projection.Begin(activeNode, state.narrativeCursor?.sequenceId, state.tomoriOutcome);
            if (activeNode == null)
            {
                var id = state.Phase == Day1Phase.CampaignComplete ? "bg-teahouse-dawn-shared" :
                    state.Phase == Day1Phase.Backroom || state.Phase == Day1Phase.SliceComplete ? "teahouse-backroom-night" : "bg-teahouse-current";
                Display(new NarrativeBackgroundFrame(id), false); return;
            }
            var frame = projection.Current;
            if (CurrentBackgroundId != null && frame.BackgroundId != CurrentBackgroundId)
                frame = new NarrativeBackgroundFrame(frame.BackgroundId, frame.EntryPermitted, frame.Crop, "location-blackout");
            Display(frame, true);
            if (revealView == null) return;
            if (!revealView.DialogueRevealEnabled)
            {
                projection.Complete();
                Display(projection.Current, false);
            }
            else OnDialogueReveal(revealView.DialogueRevealState);
        }

        private void OnDialogueReveal(DialogueRevealState state)
        {
            if (activeNode == null || revealView == null || state.WasCancelled || state.LineId != activeNode.id) return;
            var text = revealView.DialogueText != null ? revealView.DialogueText.text : null;
            var visible = NarrativeBackgroundSelection.VisibleSourceLength(activeNode.text, text, state.VisibleUtf16Length);
            if (projection.Reveal(state.LineId, state.Generation, visible)) Display(projection.Current, true);
        }

        private Sprite Load(string id)
        {
            if (loaded.TryGetValue(id, out var sprite) && sprite != null) return sprite;
            sprite = Resources.Load<Sprite>("NarrativeBackgrounds/" + id);
            if (sprite != null) loaded[id] = sprite;
            else if (missing.Add(id)) Debug.LogError("Missing narrative background: " + id, this);
            return sprite;
        }

        private void Display(NarrativeBackgroundFrame frame, bool announceTransition)
        {
            if (target == null) return;
            if (hasRequestedFrame && requestedNodeId == CurrentNodeId &&
                requestedFrame.BackgroundId == frame.BackgroundId && requestedFrame.EntryPermitted == frame.EntryPermitted &&
                requestedFrame.Crop == frame.Crop && target.sprite != null) return;
            requestedFrame = frame; requestedNodeId = CurrentNodeId; hasRequestedFrame = true;
            var revision = ++displayRevision;
            var changed = CurrentBackgroundId != frame.BackgroundId || CurrentFrame.Crop != frame.Crop;
            if (changed && announceTransition && frame.TransitionKind != "direct" && TransitionRequested != null)
            {
                TransitionRequested.Invoke(new NarrativeBackgroundTransitionRequest(CurrentNodeId,
                    CurrentBackgroundId, frame.BackgroundId, frame.TransitionKind, () =>
                    {
                        if (this == null || target == null || revision != displayRevision) return false;
                        Commit(frame); return true;
                    }));
                return;
            }
            Commit(frame);
        }

        private void Commit(NarrativeBackgroundFrame frame)
        {
            var sprite = Load(frame.BackgroundId);
            if (sprite == null) sprite = Load("bg-teahouse-current");
            if (sprite == null) return; // Never use the original temple sprite as a story fallback.
            if (frame.HasCrop)
            {
                var key = frame.BackgroundId + ":" + frame.Crop;
                if (!crops.TryGetValue(key, out var cropped) || cropped == null)
                {
                    cropped = Sprite.Create(sprite.texture, frame.Crop, new Vector2(.5f, .5f), sprite.pixelsPerUnit,
                        0, SpriteMeshType.FullRect);
                    cropped.name = "NarrativeCrop-" + frame.BackgroundId; crops[key] = cropped;
                }
                sprite = cropped;
            }
            target.sprite = sprite;
            target.GetPropertyBlock(properties);
            properties.SetTexture("_BaseMap", sprite.texture); properties.SetTexture("_MainTex", sprite.texture);
            properties.SetFloat("_ReducedMotion", GuiMotionPreferences.ReducedMotion ? 1f : 0f);
            target.SetPropertyBlock(properties);
            CurrentBackgroundId = frame.BackgroundId; CurrentFrame = frame;
            RefreshOverlay(frame.EntryPermitted && !frame.HasCrop);
            FitCamera();
            BackgroundCommitted?.Invoke(CurrentBackgroundId);
        }

        private void RefreshOverlay(bool enabled)
        {
            if (!enabled) { if (entryOverlay != null) entryOverlay.enabled = false; return; }
            if (entryOverlay == null)
            {
                var sprite = Load("Events/danfeng-entry-permitted");
                if (sprite == null) return;
                var child = new GameObject("DanfengEntryPermission"); child.layer = target.gameObject.layer;
                child.transform.SetParent(target.transform, false);
                entryOverlay = child.AddComponent<SpriteRenderer>(); entryOverlay.sprite = sprite;
            }
            entryOverlay.enabled = target.enabled;
            entryOverlay.sharedMaterial = target.sharedMaterial;
            entryOverlay.sortingLayerID = target.sortingLayerID; entryOverlay.sortingOrder = target.sortingOrder + 1;
            var ppu = target.sprite.pixelsPerUnit;
            entryOverlay.transform.localPosition = new Vector3((440 + 3.5f - 320) / ppu, (180 - 145 - 6.5f) / ppu, -.001f);
            entryOverlay.transform.localScale = Vector3.one * (entryOverlay.sprite.pixelsPerUnit / ppu);
            overlayProperties.SetTexture("_MainTex", entryOverlay.sprite.texture);
            overlayProperties.SetTexture("_BaseMap", entryOverlay.sprite.texture);
            overlayProperties.SetFloat("_ReducedMotion", GuiMotionPreferences.ReducedMotion ? 1f : 0f);
            entryOverlay.SetPropertyBlock(overlayProperties);
        }

        private void LateUpdate()
        {
            FitCamera();
            var reduced = GuiMotionPreferences.ReducedMotion ? 1f : 0f;
            if (target != null && properties != null)
            {
                target.GetPropertyBlock(properties);
                properties.SetFloat("_ReducedMotion", reduced);
                target.SetPropertyBlock(properties);
            }
            if (entryOverlay != null)
            {
                entryOverlay.enabled = target != null && target.enabled && CurrentFrame.EntryPermitted && !CurrentFrame.HasCrop;
                if (entryOverlay.enabled && overlayProperties != null)
                {
                    overlayProperties.SetFloat("_ReducedMotion", reduced);
                    entryOverlay.SetPropertyBlock(overlayProperties);
                }
            }
        }
        private void FitCamera()
        {
            var camera = Camera.main;
            if (target == null || target.sprite == null || camera == null || !camera.orthographic) return;
            var size = target.sprite.bounds.size;
            if (size.x <= 0 || size.y <= 0) return;
            var scale = Mathf.Max(2 * camera.orthographicSize * camera.aspect / size.x, 2 * camera.orthographicSize / size.y);
            target.transform.localScale = new Vector3(scale, scale, 1);
        }

        private void OnDestroy()
        {
            displayRevision++;
            if (revealView != null) revealView.DialogueRevealChanged -= OnDialogueReveal;
            if (target != null)
            {
                target.sprite = original; target.transform.localScale = originalScale;
                target.SetPropertyBlock(originalProperties); target.sharedMaterial = originalMaterial;
            }
            if (entryOverlay != null) Release(entryOverlay.gameObject);
            foreach (var sprite in crops.Values) if (sprite != null) Release(sprite);
            crops.Clear();
        }
        private static void Release(UnityEngine.Object owned)
        { if (Application.isPlaying) Destroy(owned); else DestroyImmediate(owned); }
    }
}
