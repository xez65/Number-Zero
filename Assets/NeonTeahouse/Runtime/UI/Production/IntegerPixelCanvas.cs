using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>One integer transform for artwork, text and EventSystem hit testing.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Canvas))]
    public sealed class IntegerPixelCanvas : MonoBehaviour
    {
        public RectTransform contentRoot;
        [Tooltip("Optional world/background camera. Leave empty for an entirely uGUI scene.")]
        public Camera worldCamera;
        public UnityEngine.UI.Text smallWindowNotice;
        public Vector2Int logicalSize = new Vector2Int(640, 360);
        [Min(1)] public int unitsPerLogicalPixel = 1;
        public bool fillScreen;
        public int Scale { get; private set; } = 1;
        public Rect ContentPixels { get; private set; }
        public bool MinimumSizeCorrectionAttempted { get; private set; }
        private Canvas canvas;
        private int lastWidth = -1;
        private int lastHeight = -1;
        private int lastUnits = -1;
        private bool lastFillScreen;
        private Vector2Int lastLogicalSize;
        private Camera controlledCamera;
        private Rect originalCameraRect;
        [SerializeField, HideInInspector] private RectTransform letterboxRoot;
        private readonly UnityEngine.UI.Image[] letterboxBars = new UnityEngine.UI.Image[4];
        public RectTransform LetterboxRoot => letterboxRoot;

        private void OnEnable() { canvas = GetComponent<Canvas>(); Refresh(true); }
        private void Update() { Refresh(false); }
        private void OnDisable()
        {
            ReleaseCamera();
            if (letterboxRoot != null) letterboxRoot.gameObject.SetActive(false);
        }
        private void OnDestroy()
        {
            ReleaseCamera();
            if (letterboxRoot == null) return;
            if (Application.isPlaying) Destroy(letterboxRoot.gameObject);
            else DestroyImmediate(letterboxRoot.gameObject);
        }

        public void Refresh(bool force = false)
        {
            if (contentRoot == null || logicalSize.x < 1 || logicalSize.y < 1)
            {
                ReleaseCamera();
                if (letterboxRoot != null) letterboxRoot.gameObject.SetActive(false);
                return;
            }
            var width = Screen.width;
            var height = Screen.height;
            if (width <= 0 || height <= 0) return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // One request for this component's lifetime. DPI or an OS work-area constraint
            // may refuse it; retaining the one-timescale fallback prevents a resize loop.
            if (!MinimumSizeCorrectionAttempted && Screen.fullScreenMode == FullScreenMode.Windowed &&
                (width < 1280 || height < 720))
            {
                MinimumSizeCorrectionAttempted = true;
                Screen.SetResolution(Mathf.Max(width, 1280), Mathf.Max(height, 720), FullScreenMode.Windowed);
            }
#endif
            var units = Mathf.Max(1, unitsPerLogicalPixel);
            if (!force && width == lastWidth && height == lastHeight && units == lastUnits &&
                fillScreen == lastFillScreen && logicalSize == lastLogicalSize && controlledCamera == worldCamera) return;
            lastUnits = units;
            lastFillScreen = fillScreen;
            lastLogicalSize = logicalSize;
            lastWidth = width;
            lastHeight = height;
            if (canvas == null) canvas = GetComponent<Canvas>();
            ContentPixels = CalculateFittedContentPixels(width, height, logicalSize, fillScreen, out var scaleFactor);
            Scale = Mathf.Max(1, Mathf.FloorToInt(scaleFactor));
            // Unity's dynamic Text rasterizes at Canvas.scaleFactor, ignoring intermediate
            // RectTransform scale. Convert legacy coordinates on the root so 12px formal
            // text never gets baked at 8px in a 720p view.
            canvas.scaleFactor = scaleFactor;
            canvas.pixelPerfect = !fillScreen;
            contentRoot.localScale = Vector3.one / units;
            contentRoot.anchorMin = contentRoot.anchorMax = new Vector2(.5f, .5f);
            contentRoot.pivot = new Vector2(.5f, .5f);
            contentRoot.sizeDelta = (Vector2)logicalSize * units;
            // Align to an actual output pixel, also for odd-sized client rectangles.
            var left = ContentPixels.xMin;
            var bottom = ContentPixels.yMin;
            contentRoot.anchoredPosition = new Vector2(
                (left + logicalSize.x * scaleFactor * .5f - width * .5f) / canvas.scaleFactor,
                (bottom + logicalSize.y * scaleFactor * .5f - height * .5f) / canvas.scaleFactor);
            ApplyWorldCamera(width, height);
            UpdateLetterbox(width, height);
            if (smallWindowNotice != null)
                smallWindowNotice.gameObject.SetActive(width < 1280 || height < 720);
        }

        public static Rect CalculateFittedContentPixels(int width, int height, Vector2Int size, bool fillScreen, out float scaleFactor)
        {
            if (!fillScreen)
            {
                var rect = CalculateContentPixels(width, height, size, out var integerScale);
                scaleFactor = integerScale;
                return rect;
            }
            if (width < 1 || height < 1 || size.x < 1 || size.y < 1)
                throw new System.ArgumentOutOfRangeException(nameof(size), "Viewport and logical dimensions must be positive.");
            scaleFactor = Mathf.Max(0.25f, Mathf.Min((float)width / size.x, (float)height / size.y));
            var contentWidth = Mathf.Round(size.x * scaleFactor);
            var contentHeight = Mathf.Round(size.y * scaleFactor);
            return new Rect(Mathf.Floor((width - contentWidth) * .5f), Mathf.Floor((height - contentHeight) * .5f),
                contentWidth, contentHeight);
        }

        public static Rect CalculateContentPixels(int width, int height, Vector2Int size, out int scale)
        {
            if (width < 1 || height < 1 || size.x < 1 || size.y < 1)
                throw new System.ArgumentOutOfRangeException(nameof(size), "Viewport and logical dimensions must be positive.");
            scale = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min((float)width / size.x, (float)height / size.y)));
            var contentWidth = size.x * scale; var contentHeight = size.y * scale;
            return new Rect(Mathf.Floor((width - contentWidth) * .5f), Mathf.Floor((height - contentHeight) * .5f),
                contentWidth, contentHeight);
        }

        private void ApplyWorldCamera(int width, int height)
        {
            if (controlledCamera != worldCamera)
            {
                ReleaseCamera();
                controlledCamera = worldCamera;
                if (controlledCamera != null) originalCameraRect = controlledCamera.rect;
            }
            if (controlledCamera == null) return;
            // Camera.aspect follows this viewport, so the existing background FitCamera now fits
            // the same 16:9 content area as the UI rather than the entire desktop window.
            controlledCamera.rect = new Rect(ContentPixels.x / width, ContentPixels.y / height,
                ContentPixels.width / width, ContentPixels.height / height);
        }

        private void ReleaseCamera()
        {
            if (controlledCamera != null) controlledCamera.rect = originalCameraRect;
            controlledCamera = null;
        }

        private void UpdateLetterbox(int width, int height)
        {
            EnsureLetterbox();
            letterboxRoot.gameObject.SetActive(true);
            letterboxRoot.SetAsLastSibling();
            var left = Mathf.Clamp(ContentPixels.xMin, 0, width);
            var right = Mathf.Clamp(ContentPixels.xMax, 0, width);
            var bottom = Mathf.Clamp(ContentPixels.yMin, 0, height);
            var top = Mathf.Clamp(ContentPixels.yMax, 0, height);
            SetLetterboxBar(0, 0, 0, left, height, width, height);
            SetLetterboxBar(1, right, 0, width - right, height, width, height);
            SetLetterboxBar(2, left, 0, right - left, bottom, width, height);
            SetLetterboxBar(3, left, top, right - left, height - top, width, height);
        }

        private void EnsureLetterbox()
        {
            if (letterboxRoot == null)
            {
                var node = new GameObject("IntegerPixelLetterbox", typeof(RectTransform), typeof(CanvasGroup));
                node.transform.SetParent(transform, false);
                letterboxRoot = (RectTransform)node.transform;
                letterboxRoot.anchorMin = Vector2.zero; letterboxRoot.anchorMax = Vector2.one;
                letterboxRoot.offsetMin = letterboxRoot.offsetMax = Vector2.zero;
            }
            var group = letterboxRoot.GetComponent<CanvasGroup>();
            if (group == null) group = letterboxRoot.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1; group.interactable = false; group.blocksRaycasts = false;
            var names = new[] { "Left", "Right", "Bottom", "Top" };
            for (var i = 0; i < letterboxBars.Length; i++)
            {
                if (letterboxBars[i] == null)
                {
                    var existing = letterboxRoot.Find(names[i]);
                    if (existing != null) letterboxBars[i] = existing.GetComponent<UnityEngine.UI.Image>();
                    if (letterboxBars[i] == null)
                    {
                        var node = new GameObject(names[i], typeof(RectTransform), typeof(UnityEngine.UI.Image));
                        node.transform.SetParent(letterboxRoot, false);
                        letterboxBars[i] = node.GetComponent<UnityEngine.UI.Image>();
                    }
                }
                letterboxBars[i].color = Color.black;
                letterboxBars[i].raycastTarget = false;
            }
        }

        private void SetLetterboxBar(int index, float x, float y, float barWidth, float barHeight, int width, int height)
        {
            var image = letterboxBars[index];
            image.gameObject.SetActive(barWidth > 0 && barHeight > 0);
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(x / width, y / height);
            rect.anchorMax = new Vector2((x + barWidth) / width, (y + barHeight) / height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
