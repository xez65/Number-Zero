using System;
using System.Collections;
using Live2D.Cubism.Core;
using NeonTeahouse.UI;
using UnityEngine;

namespace NeonTeahouse.ReleaseReadiness
{
    public enum PortraitCandidate { Live2D = 0, PixelAtlas = 1 }

    /// <summary>Two actual rendering routes. V1 is never substituted with a frozen screenshot.</summary>
    public sealed class SoyoPixelComparisonPortrait : MonoBehaviour
    {
        public CharacterModelProfile profile;
        public UnityEngine.UI.RawImage liveImage;
        public UnityEngine.UI.Image pixelImage;
        public Sprite neutral;
        public Sprite blink;
        public Sprite talk;
        public Sprite hurtSoft;
        public string dialogueCharacterId = "suyo";
        public GameObject liveStatusPanel;
        public UnityEngine.UI.Text liveStatus;
        [Range(.25f, .8f)] public float visibleBodyFraction = .38f;
        public float topPaddingFraction = .015f;
        public PortraitCandidate Candidate { get; private set; }
        public bool LiveReady { get; private set; }
        public bool LiveFailed { get; private set; }
        public string Diagnostic { get; private set; } = "not initialized";
        public int AcceptedMotionVersion => presenter == null ? 0 : presenter.MotionRequestVersion;
        public string CurrentTag { get; private set; } = "listen";
        public bool Speaking { get; private set; }
        public bool MouthOpen { get; private set; }
        public RenderTexture LiveTexture => texture;
        public CubismCharacterPresenter LivePresenter => presenter;

        private GameObject model;
        private GameObject liveRoot;
        private Camera liveCamera;
        private CubismCharacterPresenter presenter;
        private RenderTexture texture;
        private Vector2 pixelOrigin;
        private string appliedTag;
        private bool hasPixelOrigin;
        private Coroutine initialization;
        private PixelCharacterPortrait nativePixel;
        private string nativeTag;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            CloseMouth();
            LiveFailed = false;
            LiveReady = false;
            Diagnostic = "Initializing production Cubism model.";
            if (!hasPixelOrigin && pixelImage != null)
            { pixelOrigin = pixelImage.rectTransform.anchoredPosition; hasPixelOrigin = true; }
            SelectCandidate(Candidate);
            initialization = StartCoroutine(InitializeLiveSafely());
        }

        public void SelectCandidate(PortraitCandidate candidate)
        {
            Candidate = candidate;
            if (candidate == PortraitCandidate.PixelAtlas) EnsureNativePixel();
            if (liveImage != null) liveImage.gameObject.SetActive(candidate == PortraitCandidate.Live2D && LiveReady);
            if (nativePixel != null) nativePixel.gameObject.SetActive(candidate == PortraitCandidate.PixelAtlas);
            if (pixelImage != null) pixelImage.gameObject.SetActive(candidate == PortraitCandidate.PixelAtlas && nativePixel == null);
            if (liveCamera != null) liveCamera.enabled = candidate == PortraitCandidate.Live2D && LiveReady;
            if (liveStatusPanel != null) liveStatusPanel.SetActive(candidate == PortraitCandidate.Live2D && !LiveReady);
            if (liveStatus != null) liveStatus.text = LiveFailed
                ? "实时角色暂不可用。\n请重新启用样板后重试。" : "正在载入实时角色…";
            RenderPixelPose(false);
        }

        public void ApplyBehavior(string tag, bool speaking)
        {
            CurrentTag = string.IsNullOrWhiteSpace(tag) ? "listen" : tag;
            // Compatibility argument only: it must not start an independent mouth clock.
            appliedTag = null;
            TryApplyLiveBehavior();
            RenderPixelPose(false);
        }

        public void ApplyDialogueState(DialogueRevealState state)
        {
            if (!isActiveAndEnabled) { CloseMouth(); return; }
            var matches = string.Equals(state.SpeakerId, dialogueCharacterId, StringComparison.Ordinal);
            Speaking = matches && state.IsRevealing;
            MouthOpen = matches && state.MouthOpen;
            if (nativePixel != null) nativePixel.SetPaused(state.IsPaused);
            // Complete/cancel/pause/speaker changes close the displayed mouth in this call.
            RenderPixelPose(false);
        }

        public void CloseMouth()
        {
            Speaking = false;
            MouthOpen = false;
            RenderPixelPose(false);
        }

        private IEnumerator InitializeLiveSafely()
        {
            // Component references may be assigned just after AddComponent in a runtime test.
            // Starting on the next frame also means the Coroutine handle is always cancellable.
            yield return null;
            if (!hasPixelOrigin && pixelImage != null)
            { pixelOrigin = pixelImage.rectTransform.anchoredPosition; hasPixelOrigin = true; }
            var routine = InitializeLive();
            while (true)
            {
                var hasNext = false;
                object yielded = null;
                Exception failure = null;
                try
                {
                    hasNext = routine.MoveNext();
                    if (hasNext) yielded = routine.Current;
                }
                catch (Exception error) when (!(error is OutOfMemoryException)) { failure = error; }
                if (failure != null)
                {
                    (routine as IDisposable)?.Dispose();
                    FailLive("Cubism initialization failed: " + failure.Message);
                    initialization = null;
                    yield break;
                }
                if (!hasNext) break;
                yield return yielded;
            }
            (routine as IDisposable)?.Dispose();
            initialization = null;
        }

        private IEnumerator InitializeLive()
        {
            if (profile == null || profile.modelPrefab == null)
            { FailLive("Missing production Soyo profile/model."); yield break; }
            if (liveImage == null || pixelImage == null)
            { FailLive("Missing comparison image references."); yield break; }
            liveRoot = new GameObject("SoyoLiveRenderRoot");
            liveRoot.transform.SetParent(transform, false);
            liveRoot.transform.position = Vector3.zero;
            model = Instantiate(profile.modelPrefab, liveRoot.transform, false);
            // This SDK's URP pass reads the model root's local transform and does not
            // inherit the owner's translation (the formal CharacterStage uses this too).
            model.transform.localPosition = new Vector3(1000, 0, 0);
            model.transform.localScale = Vector3.one;
            foreach (var child in model.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 31;
            presenter = liveRoot.AddComponent<CubismCharacterPresenter>();
            presenter.Bind(profile, model);
            presenter.Show();
            var deadline = Time.realtimeSinceStartup + 5f;
            do { yield return null; } while (!presenter.IsReady && Time.realtimeSinceStartup < deadline);
            if (!presenter.IsReady)
            { FailLive("Production Cubism model did not become ready within 5 seconds."); yield break; }
            // Wait for the actual deformed drawables before measuring the resting pose.
            yield return null;
            yield return null;
            var coreModel = model.GetComponentInChildren<CubismModel>(true);
            if (!TryGetDrawableBounds(coreModel, out var bounds))
            { FailLive("Production Cubism drawables have no measurable native vertices."); yield break; }
            texture = new RenderTexture(256, 224, 24, RenderTextureFormat.ARGB32)
            {
                name = "SoyoLivePixels256x224", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false
            };
            if (!texture.Create()) throw new InvalidOperationException("Could not create the live portrait RenderTexture.");
            var cameraObject = new GameObject("SoyoPixelCamera", typeof(Camera));
            cameraObject.transform.SetParent(liveRoot.transform, false);
            liveCamera = cameraObject.GetComponent<Camera>();
            var visibleHeight = bounds.size.y * visibleBodyFraction;
            liveCamera.transform.position = new Vector3(bounds.center.x,
                bounds.max.y - visibleHeight * .5f + visibleHeight * topPaddingFraction, bounds.center.z - 10);
            liveCamera.orthographic = true;
            liveCamera.orthographicSize = visibleHeight * .5f;
            liveCamera.aspect = 256f / 224f;
            liveCamera.clearFlags = CameraClearFlags.SolidColor;
            liveCamera.backgroundColor = Color.clear;
            liveCamera.cullingMask = 1 << 31;
            liveCamera.allowHDR = false;
            liveCamera.allowMSAA = false;
            liveCamera.nearClipPlane = .1f;
            liveCamera.farClipPlane = 30f;
            liveCamera.targetTexture = texture;
            liveImage.texture = texture;
            LiveReady = true;
            LiveFailed = false;
            Diagnostic = "Production Cubism + 256x224 ARGB32 RenderTexture, point sampling; live SDK motion. " +
                "Camera fitted once from native drawable vertices; bounds=" + bounds;
            presenter.PlayIdle();
            TryApplyLiveBehavior();
            SelectCandidate(Candidate);
        }

        private static bool TryGetDrawableBounds(CubismModel coreModel, out Bounds bounds)
        {
            bounds = new Bounds();
            if (coreModel == null || !coreModel.IsRevived || coreModel.Drawables == null) return false;
            var found = false;
            // Runtime Cubism renders with its own URP command pass. MeshFilter is populated
            // only for editor picking, so ordinary Renderer.bounds can be zero in a Player.
            // Read the actual native geometry once per binding, never on the per-frame path.
            foreach (var drawable in coreModel.Drawables)
            {
                if (drawable == null) continue;
                var vertices = drawable.VertexPositions;
                foreach (var vertex in vertices)
                {
                    var point = drawable.transform.TransformPoint(vertex);
                    if (float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsNaN(point.z) ||
                        float.IsInfinity(point.x) || float.IsInfinity(point.y) || float.IsInfinity(point.z)) continue;
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                }
            }
            return found && bounds.size.y > .0001f && bounds.size.x > .0001f;
        }

        private void FailLive(string message)
        {
            ReleaseLive();
            LiveFailed = true;
            Diagnostic = message;
            SelectCandidate(Candidate);
            Debug.LogWarning(message, this);
        }

        private void TryApplyLiveBehavior()
        {
            if (!LiveReady || appliedTag == CurrentTag) return;
            if (profile.TryGetBehavior(CurrentTag, out var binding))
            {
                presenter.PlayTaggedMotion(binding.motionTag, false);
                if (!string.IsNullOrEmpty(binding.expressionTag)) presenter.PlayTaggedExpression(binding.expressionTag);
            }
            else presenter.PlayIdle();
            appliedTag = CurrentTag;
        }

        private void LateUpdate()
        {
            TryApplyLiveBehavior();
            RenderPixelPose(true);
        }

        private void RenderPixelPose(bool allowBlink)
        {
            if (pixelImage == null || Candidate != PortraitCandidate.PixelAtlas) return;
            if (nativePixel != null)
            {
                if (nativeTag != CurrentTag)
                {
                    var action = profile != null && profile.TryGetBehavior(CurrentTag, out var binding) ? binding.motionTag : "Idle";
                    if (!nativePixel.Play(action)) nativePixel.Play("Idle");
                    nativeTag = CurrentTag;
                }
                nativePixel.SetMouth(MouthOpen ? 2 : 0);
                return;
            }
            var hurt = CurrentTag == "hurt" || CurrentTag == "sad" || CurrentTag == "tense";
            Sprite frame;
            if (MouthOpen && talk != null) frame = talk;
            else if (hurt && hurtSoft != null) frame = hurtSoft;
            else if (allowBlink && Time.unscaledTime % 4.1f < .15f && blink != null) frame = blink;
            else frame = neutral;
            if (pixelImage.sprite != frame) pixelImage.sprite = frame;
            // Mouth animation never translates, scales, resizes or changes this RectTransform.
        }

        private void EnsureNativePixel()
        {
            if (nativePixel != null || pixelImage == null || !Application.isPlaying) return;
            var root = new GameObject("AuthoredPixelPortrait", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
            root.transform.SetParent(pixelImage.transform.parent, false);
            root.transform.SetSiblingIndex(pixelImage.transform.GetSiblingIndex() + 1);
            var target = (RectTransform)root.transform;
            var original = pixelImage.rectTransform;
            target.anchorMin = original.anchorMin; target.anchorMax = original.anchorMax;
            target.pivot = original.pivot; target.anchoredPosition = original.anchoredPosition;
            target.sizeDelta = original.sizeDelta;
            var actor = root.AddComponent<PixelCharacterPortrait>();
            if (!actor.Bind("soyo-casual")) { Destroy(root); return; }
            // Same source body, framed as a face-to-face bust rather than a miniature full figure.
            actor.SetSourceWindow(new Rect(32, 0, 192, 168));
            nativePixel = actor;
            nativeTag = null;
        }

        private void OnDisable()
        {
            CloseMouth();
            if (nativePixel != null) nativePixel.gameObject.SetActive(false);
            if (initialization != null) StopCoroutine(initialization);
            initialization = null;
            ReleaseLive();
            if (pixelImage != null)
            {
                if (hasPixelOrigin) pixelImage.rectTransform.anchoredPosition = pixelOrigin;
                pixelImage.gameObject.SetActive(false);
            }
            if (liveImage != null) liveImage.gameObject.SetActive(false);
            if (liveStatusPanel != null) liveStatusPanel.SetActive(false);
        }

        private void ReleaseLive()
        {
            LiveReady = false;
            appliedTag = null;
            if (liveCamera != null) { liveCamera.enabled = false; liveCamera.targetTexture = null; }
            if (liveImage != null) liveImage.texture = null;
            if (texture != null) { texture.Release(); Destroy(texture); texture = null; }
            if (liveRoot != null)
            {
                liveRoot.SetActive(false);
                // Destroy is deferred. Retire the inactive old instance without reparenting
                // inside OnDisable: Unity can reject SetParent while an ancestor deactivates.
                liveRoot.name = "ReleasedSoyoLiveRenderRoot";
                Destroy(liveRoot);
                liveRoot = null;
            }
            model = null;
            liveCamera = null;
            presenter = null;
        }

        private void OnDestroy() { ReleaseLive(); if (nativePixel != null) Destroy(nativePixel.gameObject); }
    }
}
