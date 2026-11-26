using System;
using UnityEngine;
using UnityEngine.UI;

namespace FengChuanXiangFrames
{
    /// <summary>
    /// Runtime shell that plays the offline-baked FengChuanXiang sequences through
    /// a pair of UI RawImages, one per cross-fade layer, and reads PNGs from disk
    /// on demand through <see cref="FengFrameLibrary"/>.
    ///
    /// Batch entry points that need to drive it live use
    /// FengChuanXiangFrames.Editor.FengFramePlayCapture.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FengChuanXiangFramePlayer : MonoBehaviour, IFengFramePresenter
    {
        [Header("Wiring")]
        [SerializeField] private Canvas targetCanvas;
        [SerializeField] private RawImage baseLayer;
        [SerializeField] private RawImage topLayer;

        [Header("Playback")]
        [SerializeField] private bool playOnEnable = true;
        [SerializeField] private string initialMotionKey = "soyo_idle01";
        [SerializeField] private bool loopInitialMotion = true;
        [SerializeField, Range(1, 128)] private int cacheCapacity = 12;
        [SerializeField, Range(0f, 2f)] private float crossFadeSeconds =
            FengFrameSequencer.DefaultCrossFadeSeconds;
        [SerializeField] private int presentationSize = 1024;

        private FengFrameLibrary _library;
        private FengFrameSequencer _sequencer;
        private CanvasGroup _baseGroup;
        private CanvasGroup _topGroup;
        private bool _initialized;
        private string _initializationError;

        private float _fadeElapsed;
        private float _fadeTotal;
        private Texture2D _pinnedOutgoing;
        private readonly System.Diagnostics.Stopwatch _tickWatch =
            new System.Diagnostics.Stopwatch();

        public FengFrameLibrary Library { get { return _library; } }
        public FengFrameSequencer Sequencer { get { return _sequencer; } }
        public bool IsInitialized { get { return _initialized; } }
        public string InitializationError { get { return _initializationError; } }

        public long Ticks { get; private set; }
        public double TotalTickMilliseconds { get; private set; }
        public double MaxTickMilliseconds { get; private set; }
        public double AverageTickMilliseconds
        {
            get { return Ticks > 0 ? TotalTickMilliseconds / Ticks : 0.0; }
        }

        public FengFramePhase Phase
        {
            get { return _sequencer == null ? FengFramePhase.Idle : _sequencer.Phase; }
        }

        public string CurrentGroupName
        {
            get { return _sequencer == null || _sequencer.CurrentGroup == null ? null : _sequencer.CurrentGroup.Name; }
        }

        public int CurrentFrame
        {
            get { return _sequencer == null ? -1 : _sequencer.CurrentFrame; }
        }

        public Texture2D CurrentTexture { get; private set; }

        private void OnEnable()
        {
            Initialize();
        }

        private void Update()
        {
            if (_initialized)
            {
                Tick(Time.deltaTime);
            }
        }

        /// <summary>
        /// Point the player at an existing Canvas before it is enabled, so the
        /// host controls layer order and scaling. Falls back to an auto-created
        /// overlay Canvas when this is not called.
        /// </summary>
        public void AssignCanvas(Canvas canvas)
        {
            targetCanvas = canvas;
        }

        /// <summary>
        /// Resize both presentation layers, e.g. to the native 1024 bake canvas.
        /// </summary>
        public void SetPresentationSize(int side)
        {
            presentationSize = Mathf.Max(16, side);
            if (_initialized)
            {
                SizeLayer(baseLayer);
                SizeLayer(topLayer);
            }
        }

        /// <summary>
        /// Load the frame index and build the presentation layers. Safe to call
        /// repeatedly; returns the cached result.
        /// </summary>
        public bool Initialize()
        {
            if (_initialized)
            {
                return true;
            }

            FengFrameLibrary library;
            string error;
            if (!FengFrameLibrary.TryLoad(out library, out error))
            {
                _initializationError = error;
                Debug.LogError("FengChuanXiangFramePlayer: " + error);
                return false;
            }

            _library = library;
            _library.SetCacheCapacity(cacheCapacity);
            EnsureLayers();
            _sequencer = new FengFrameSequencer(_library, this);
            _initialized = true;
            _initializationError = null;

            Debug.Log("FengChuanXiangFramePlayer: " + _library.BuildReport());

            if (playOnEnable && !string.IsNullOrEmpty(initialMotionKey))
            {
                PlayMotion(initialMotionKey, loopInitialMotion, crossFadeSeconds);
            }

            return true;
        }

        public bool PlayMotion(string key, bool loop = false, float fadeSeconds = -1f)
        {
            return EnsureReady() && _sequencer.PlayMotion(key, loop, fadeSeconds);
        }

        public bool PlayExpression(string key, float fadeSeconds = -1f)
        {
            return EnsureReady() && _sequencer.PlayExpression(key, fadeSeconds);
        }

        public bool ClearExpression(float fadeSeconds = -1f)
        {
            return EnsureReady() && _sequencer.ClearExpression(fadeSeconds);
        }

        public void Stop()
        {
            if (_sequencer != null)
            {
                _sequencer.Stop();
            }
        }

        /// <summary>
        /// Drive one playback tick. Update calls this with Time.deltaTime; tests
        /// call it directly with a fixed step.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!_initialized)
            {
                return;
            }

            _tickWatch.Restart();
            _sequencer.Tick(deltaTime);
            _tickWatch.Stop();

            Ticks++;
            TotalTickMilliseconds += _tickWatch.Elapsed.TotalMilliseconds;
            MaxTickMilliseconds = Math.Max(MaxTickMilliseconds, _tickWatch.Elapsed.TotalMilliseconds);
        }

        public void DrawFrame(FengFrameGroup group, int frame, Texture2D texture)
        {
            CurrentTexture = texture;
            if (topLayer != null && !ReferenceEquals(topLayer.texture, texture))
            {
                topLayer.texture = texture;
                topLayer.SetAllDirty();
            }
        }

        public void BeginCrossFade(Texture2D outgoing, float seconds)
        {
            UnpinOutgoing();

            if (baseLayer != null)
            {
                baseLayer.texture = outgoing;
                baseLayer.SetAllDirty();
            }

            if (outgoing != null && _library != null)
            {
                _library.Pin(outgoing);
                _pinnedOutgoing = outgoing;
            }

            if (_baseGroup != null)
            {
                _baseGroup.alpha = 1f;
            }

            _fadeTotal = Mathf.Max(0.0001f, seconds);
            _fadeElapsed = 0f;

            if (_topGroup != null)
            {
                _topGroup.alpha = 0f;
            }
        }

        public void StepCrossFade(float seconds)
        {
            if (_topGroup == null || _fadeTotal <= 0f)
            {
                return;
            }

            if (_topGroup.alpha >= 1f)
            {
                return;
            }

            _fadeElapsed += seconds;
            float t = Mathf.Clamp01(_fadeElapsed / _fadeTotal);
            _topGroup.alpha = t;

            if (t >= 1f && _baseGroup != null)
            {
                _baseGroup.alpha = 0f;
                if (baseLayer != null)
                {
                    baseLayer.texture = null;
                }

                UnpinOutgoing();
            }
        }

        public void ResetPresentation()
        {
            _fadeElapsed = 0f;
            _fadeTotal = 0f;
            UnpinOutgoing();

            if (_baseGroup != null)
            {
                _baseGroup.alpha = 0f;
            }

            if (_topGroup != null)
            {
                _topGroup.alpha = 1f;
            }

            if (baseLayer != null)
            {
                baseLayer.texture = null;
            }
        }

        private void UnpinOutgoing()
        {
            if (_pinnedOutgoing == null)
            {
                return;
            }

            if (_library != null)
            {
                _library.Unpin(_pinnedOutgoing);
            }

            _pinnedOutgoing = null;
        }

        /// <summary>
        /// Single grep-able status line for batch logs.
        /// </summary>
        public string BuildReport()
        {
            return "FENG_FRAME_PLAYER " +
                   (_sequencer == null ? "state=<none>" : _sequencer.DescribeState()) +
                   " ticks=" + Ticks +
                   " avgTickMs=" + AverageTickMilliseconds.ToString("0.000") +
                   " maxTickMs=" + MaxTickMilliseconds.ToString("0.000") +
                   " | " + (_library == null ? "library=<none>" : _library.BuildReport());
        }

        private bool EnsureReady()
        {
            return _initialized || Initialize();
        }

        private void EnsureLayers()
        {
            if (targetCanvas == null)
            {
                targetCanvas = GetComponentInParent<Canvas>();
            }

            if (targetCanvas == null)
            {
                var canvasObject = new GameObject("FengChuanXiangFrameCanvas");
                canvasObject.transform.SetParent(transform, false);
                targetCanvas = canvasObject.AddComponent<Canvas>();
                targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObject.AddComponent<CanvasScaler>().uiScaleMode =
                    CanvasScaler.ScaleMode.ScaleWithScreenSize;
                canvasObject.AddComponent<GraphicRaycaster>();
            }

            if (baseLayer == null)
            {
                baseLayer = CreateLayer("BaseLayer", targetCanvas, out _baseGroup);
            }

            if (topLayer == null)
            {
                topLayer = CreateLayer("TopLayer", targetCanvas, out _topGroup);
            }

            SizeLayer(baseLayer);
            SizeLayer(topLayer);

            if (_baseGroup != null)
            {
                _baseGroup.alpha = 0f;
                _baseGroup.interactable = false;
                _baseGroup.blocksRaycasts = false;
            }

            if (_topGroup != null)
            {
                _topGroup.alpha = 1f;
                _topGroup.interactable = false;
                _topGroup.blocksRaycasts = false;
            }
        }

        private static RawImage CreateLayer(string layerName, Canvas canvas, out CanvasGroup group)
        {
            var layerObject = new GameObject(layerName, typeof(RectTransform), typeof(RawImage));
            layerObject.transform.SetParent(canvas.transform, false);
            var image = layerObject.GetComponent<RawImage>();
            image.raycastTarget = false;
            group = layerObject.AddComponent<CanvasGroup>();
            return image;
        }

        private void SizeLayer(RawImage layer)
        {
            if (layer == null)
            {
                return;
            }

            var rect = layer.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(presentationSize, presentationSize);

            var color = layer.color;
            color.a = 1f;
            layer.color = color;
        }

        /// <summary>
        /// Release the decoded frames with the cache window. Order matters: every
        /// binding that still points at a library-owned texture has to go first,
        /// otherwise ClearCache destroys a texture the UI is still referencing and
        /// a later re-enable would draw a destroyed object.
        /// </summary>
        private void OnDisable()
        {
            ResetPresentation();
            CurrentTexture = null;
            if (topLayer != null)
            {
                topLayer.texture = null;
                topLayer.SetAllDirty();
            }

            if (_library != null)
            {
                _library.ClearCache();
            }

            _sequencer = null;
            _initialized = false;
        }
    }
}
