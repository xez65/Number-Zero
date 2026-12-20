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
        private bool lastMobileLayout;
        private Rect lastSafeArea;
        private Vector2Int lastLogicalSize;
        private Camera controlledCamera;
        private Rect originalCameraRect;
        [SerializeField, HideInInspector] private RectTransform letterboxRoot;
        private readonly UnityEngine.UI.Image[] letterboxBars = new UnityEngine.UI.Image[4];
        private readonly UnityEngine.UI.Image[] wingBackdrops = new UnityEngine.UI.Image[4];
        private readonly UnityEngine.UI.Image[] wingSeams = new UnityEngine.UI.Image[4];
        private NarrativeBackgroundPresenter cachedBackgroundPresenter;
        private Day1View cachedDay1View;
        private Sprite cachedDefaultTeahouseSprite;
        private Sprite lastAppliedWingSprite;
        private Color lastAppliedWingTint;
        private int lastWingWidth = -1;
        private int lastWingHeight = -1;
        private Rect lastWingContentPixels;
        private readonly System.Collections.Generic.Dictionary<Sprite, Sprite> blurredWingCache = new System.Collections.Generic.Dictionary<Sprite, Sprite>();
        private readonly System.Collections.Generic.List<Texture2D> ownedWingTextures = new System.Collections.Generic.List<Texture2D>();
        public RectTransform LetterboxRoot => letterboxRoot;

        private static readonly Color MobileInkBase = new Color32(18, 15, 20, 255);
        private static readonly Color MobileSceneWingTint = new Color(0.56f, 0.52f, 0.58f, 1f);
        private static readonly Color MobileOverlayWingTint = new Color(0.24f, 0.22f, 0.26f, 1f);
        private static readonly Color MobileCopperSeam = new Color(0.58f, 0.44f, 0.26f, 0.50f);

        private void OnEnable() { canvas = GetComponent<Canvas>(); Refresh(true); }
        private void Update() { Refresh(false); }
        private void LateUpdate()
        {
            if (lastMobileLayout && letterboxRoot != null && letterboxRoot.gameObject.activeSelf && lastWidth > 0 && lastHeight > 0)
                RefreshMobileAmbientWings(lastWidth, lastHeight, false);
        }
        private void OnDisable()
        {
            ReleaseCamera();
            if (letterboxRoot != null) letterboxRoot.gameObject.SetActive(false);
        }
        private void OnDestroy()
        {
            ReleaseCamera();
            ReleaseBlurredWingCache();
            if (letterboxRoot == null) return;
            if (Application.isPlaying) Destroy(letterboxRoot.gameObject);
            else DestroyImmediate(letterboxRoot.gameObject);
        }

        private void ReleaseBlurredWingCache()
        {
            foreach (var pair in blurredWingCache)
            {
                if (pair.Value != null && pair.Value != pair.Key)
                {
                    if (Application.isPlaying) Destroy(pair.Value);
                    else DestroyImmediate(pair.Value);
                }
            }
            blurredWingCache.Clear();
            for (var i = 0; i < ownedWingTextures.Count; i++)
            {
                var tex = ownedWingTextures[i];
                if (tex != null)
                {
                    if (Application.isPlaying) Destroy(tex);
                    else DestroyImmediate(tex);
                }
            }
            ownedWingTextures.Clear();
        }

        private Sprite GetSoftWingSprite(Sprite source)
        {
            if (source == null || source.texture == null) return null;
            if (blurredWingCache.TryGetValue(source, out var cached) && cached != null)
                return cached;
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return source;

            const int pass1W = 64, pass1H = 36;
            const int pass2W = 24, pass2H = 14;
            var prevActive = RenderTexture.active;
            RenderTexture rt1 = null, rt2 = null;
            try
            {
                rt1 = RenderTexture.GetTemporary(pass1W, pass1H, 0, RenderTextureFormat.ARGB32);
                rt2 = RenderTexture.GetTemporary(pass2W, pass2H, 0, RenderTextureFormat.ARGB32);
                rt1.filterMode = FilterMode.Bilinear;
                rt2.filterMode = FilterMode.Bilinear;
                Graphics.Blit(source.texture, rt1);
                Graphics.Blit(rt1, rt2);

                var softTex = new Texture2D(pass2W, pass2H, TextureFormat.RGBA32, false);
                softTex.name = "MobileAmbientWing_" + source.name;
                softTex.filterMode = FilterMode.Bilinear;
                softTex.wrapMode = TextureWrapMode.Clamp;
                RenderTexture.active = rt2;
                softTex.ReadPixels(new Rect(0, 0, pass2W, pass2H), 0, 0);
                softTex.Apply(false, true);

                var softSprite = Sprite.Create(softTex, new Rect(0, 0, pass2W, pass2H), new Vector2(0.5f, 0.5f), 100f);
                softSprite.name = softTex.name;
                ownedWingTextures.Add(softTex);
                blurredWingCache[source] = softSprite;
                return softSprite;
            }
            catch
            {
                blurredWingCache[source] = source;
                return source;
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (rt1 != null) RenderTexture.ReleaseTemporary(rt1);
                if (rt2 != null) RenderTexture.ReleaseTemporary(rt2);
            }
        }

        public void Refresh(bool force = false)
        {
            if (contentRoot == null || logicalSize.x < 1 || logicalSize.y < 1)
            {
                ReleaseCamera();
                if (letterboxRoot != null) letterboxRoot.gameObject.SetActive(false);
                return;
            }
            MobileLayoutRuntime.GetEffectiveViewportSize(out var width, out var height);
            if (width <= 0 || height <= 0) return;
            var isMobile = MobileLayoutRuntime.IsMobileLayout;
            var safeArea = MobileLayoutRuntime.GetEffectiveSafeArea(width, height);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // One request for this component's lifetime. DPI or an OS work-area constraint
            // may refuse it; retaining the one-timescale fallback prevents a resize loop.
            if (!isMobile && !MinimumSizeCorrectionAttempted && Screen.fullScreenMode == FullScreenMode.Windowed &&
                (width < 1280 || height < 720))
            {
                MinimumSizeCorrectionAttempted = true;
                Screen.SetResolution(Mathf.Max(width, 1280), Mathf.Max(height, 720), FullScreenMode.Windowed);
            }
#endif
            var units = Mathf.Max(1, unitsPerLogicalPixel);
            if (!force && width == lastWidth && height == lastHeight && units == lastUnits &&
                fillScreen == lastFillScreen && isMobile == lastMobileLayout &&
                safeArea == lastSafeArea && logicalSize == lastLogicalSize && controlledCamera == worldCamera) return;
            lastUnits = units;
            lastFillScreen = fillScreen;
            lastMobileLayout = isMobile;
            lastSafeArea = safeArea;
            lastLogicalSize = logicalSize;
            lastWidth = width;
            lastHeight = height;
            if (canvas == null) canvas = GetComponent<Canvas>();
            float scaleFactor;
            if (isMobile)
                ContentPixels = CalculateFittedContentPixelsInSafeArea(width, height, safeArea, logicalSize, out scaleFactor);
            else
                ContentPixels = CalculateFittedContentPixels(width, height, logicalSize, fillScreen, out scaleFactor);
            Scale = Mathf.Max(1, Mathf.FloorToInt(scaleFactor));
            // Unity's dynamic Text rasterizes at Canvas.scaleFactor, ignoring intermediate
            // RectTransform scale. Convert legacy coordinates on the root so 12px formal
            // text never gets baked at 8px in a 720p view.
            canvas.scaleFactor = scaleFactor;
            canvas.pixelPerfect = !fillScreen && !isMobile;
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
            UpdateLetterbox(width, height, isMobile);
            if (smallWindowNotice != null)
                smallWindowNotice.gameObject.SetActive(!isMobile && (width < 1280 || height < 720));
        }

        public static Rect CalculateFittedContentPixelsInSafeArea(int width, int height, Rect safeArea, Vector2Int size, out float scaleFactor)
        {
            if (width < 1 || height < 1 || size.x < 1 || size.y < 1)
                throw new System.ArgumentOutOfRangeException(nameof(size), "Viewport and logical dimensions must be positive.");
            var clamped = MobileLayoutRuntime.ClampSafeArea(safeArea, width, height);
            scaleFactor = Mathf.Max(0.25f, Mathf.Min(clamped.width / size.x, clamped.height / size.y));
            var contentWidth = Mathf.Round(size.x * scaleFactor);
            var contentHeight = Mathf.Round(size.y * scaleFactor);
            // Center symmetrically on the physical display whenever doing so stays cleanly inside safeArea,
            // falling back to clamping against the notch/gesture edge only if needed.
            var idealX = Mathf.Floor((width - contentWidth) * .5f);
            var idealY = Mathf.Floor((height - contentHeight) * .5f);
            var minX = clamped.xMin;
            var maxX = Mathf.Max(minX, clamped.xMax - contentWidth);
            var minY = clamped.yMin;
            var maxY = Mathf.Max(minY, clamped.yMax - contentHeight);
            var x = Mathf.Clamp(idealX, minX, maxX);
            var y = Mathf.Clamp(idealY, minY, maxY);
            return new Rect(x, y, contentWidth, contentHeight);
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

        private void UpdateLetterbox(int width, int height, bool isMobile)
        {
            EnsureLetterbox(isMobile);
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
            if (isMobile)
                RefreshMobileAmbientWings(width, height, true);
        }

        private void EnsureLetterbox(bool isMobile)
        {
            if (letterboxRoot == null)
            {
                var node = new GameObject("IntegerPixelLetterbox", typeof(RectTransform), typeof(CanvasGroup));
                node.layer = gameObject.layer;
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
                        node.layer = gameObject.layer;
                        node.transform.SetParent(letterboxRoot, false);
                        letterboxBars[i] = node.GetComponent<UnityEngine.UI.Image>();
                    }
                }
                letterboxBars[i].color = isMobile ? MobileInkBase : Color.black;
                letterboxBars[i].raycastTarget = false;

                if (isMobile)
                {
                    EnsureMobileWingChildren(i, letterboxBars[i]);
                }
                else
                {
                    ClearMobileWingChildren(i);
                }
            }
        }

        private void EnsureMobileWingChildren(int index, UnityEngine.UI.Image barImage)
        {
            if (barImage == null) return;
            var mask = barImage.GetComponent<UnityEngine.UI.RectMask2D>();
            if (mask == null) barImage.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

            if (wingBackdrops[index] == null)
            {
                var existing = barImage.transform.Find("WingBackdrop");
                if (existing != null) wingBackdrops[index] = existing.GetComponent<UnityEngine.UI.Image>();
                if (wingBackdrops[index] == null)
                {
                    var bgNode = new GameObject("WingBackdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    bgNode.layer = gameObject.layer;
                    bgNode.transform.SetParent(barImage.transform, false);
                    wingBackdrops[index] = bgNode.GetComponent<UnityEngine.UI.Image>();
                }
            }
            wingBackdrops[index].raycastTarget = false;
            wingBackdrops[index].preserveAspect = false;

            if (wingSeams[index] == null)
            {
                var existing = barImage.transform.Find("WingSeam");
                if (existing != null) wingSeams[index] = existing.GetComponent<UnityEngine.UI.Image>();
                if (wingSeams[index] == null)
                {
                    var seamNode = new GameObject("WingSeam", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    seamNode.layer = gameObject.layer;
                    seamNode.transform.SetParent(barImage.transform, false);
                    wingSeams[index] = seamNode.GetComponent<UnityEngine.UI.Image>();
                }
            }
            wingSeams[index].raycastTarget = false;
            wingSeams[index].color = MobileCopperSeam;
        }

        private void ClearMobileWingChildren(int index)
        {
            if (wingBackdrops[index] != null)
            {
                if (Application.isPlaying) Destroy(wingBackdrops[index].gameObject);
                else DestroyImmediate(wingBackdrops[index].gameObject);
                wingBackdrops[index] = null;
            }
            if (wingSeams[index] != null)
            {
                if (Application.isPlaying) Destroy(wingSeams[index].gameObject);
                else DestroyImmediate(wingSeams[index].gameObject);
                wingSeams[index] = null;
            }
            lastAppliedWingSprite = null;
            lastWingWidth = -1;
        }

        private void RefreshMobileAmbientWings(int width, int height, bool force)
        {
            if (width <= 0 || height <= 0) return;
            var sprite = ResolveActiveBackdropSprite(out var isOverlayModal);
            var tint = isOverlayModal ? MobileOverlayWingTint : MobileSceneWingTint;
            if (!force && sprite == lastAppliedWingSprite && tint == lastAppliedWingTint &&
                width == lastWingWidth && height == lastWingHeight && ContentPixels == lastWingContentPixels)
                return;

            lastAppliedWingSprite = sprite;
            lastAppliedWingTint = tint;
            lastWingWidth = width;
            lastWingHeight = height;
            lastWingContentPixels = ContentPixels;

            var wingSprite = GetSoftWingSprite(sprite);
            var screenAspect = (float)width / height;
            var spriteAspect = 16f / 9f;
            if (sprite != null && sprite.rect.height > 1f)
                spriteAspect = sprite.rect.width / sprite.rect.height;

            float coverMinX, coverMaxX, coverMinY, coverMaxY;
            if (screenAspect > spriteAspect)
            {
                var vSpan = screenAspect / spriteAspect;
                coverMinX = 0f; coverMaxX = 1f;
                coverMinY = 0.5f - vSpan * 0.5f;
                coverMaxY = 0.5f + vSpan * 0.5f;
            }
            else
            {
                var hSpan = spriteAspect / screenAspect;
                coverMinX = 0.5f - hSpan * 0.5f;
                coverMaxX = 0.5f + hSpan * 0.5f;
                coverMinY = 0f; coverMaxY = 1f;
            }

            for (var i = 0; i < letterboxBars.Length; i++)
            {
                var bar = letterboxBars[i];
                if (bar == null || !bar.gameObject.activeSelf) continue;
                var barRect = bar.rectTransform;
                var bx0 = barRect.anchorMin.x;
                var bx1 = barRect.anchorMax.x;
                var by0 = barRect.anchorMin.y;
                var by1 = barRect.anchorMax.y;
                var bw = bx1 - bx0;
                var bh = by1 - by0;
                if (bw <= 0.0001f || bh <= 0.0001f) continue;

                var wing = wingBackdrops[i];
                if (wing != null)
                {
                    wing.sprite = wingSprite;
                    wing.enabled = wingSprite != null;
                    wing.color = tint;
                    var wr = wing.rectTransform;
                    wr.anchorMin = new Vector2((coverMinX - bx0) / bw, (coverMinY - by0) / bh);
                    wr.anchorMax = new Vector2((coverMaxX - bx0) / bw, (coverMaxY - by0) / bh);
                    wr.offsetMin = Vector2.zero;
                    wr.offsetMax = Vector2.zero;
                }

                var seam = wingSeams[i];
                if (seam != null)
                {
                    var sr = seam.rectTransform;
                    var contentYMinNorm = Mathf.Clamp01(ContentPixels.yMin / height);
                    var contentYMaxNorm = Mathf.Clamp01(ContentPixels.yMax / height);
                    var localY0 = Mathf.Clamp01((contentYMinNorm - by0) / bh);
                    var localY1 = Mathf.Clamp01((contentYMaxNorm - by0) / bh);
                    if (i == 0) // Left bar -> seam on right edge hugging only ContentPixels height
                    {
                        sr.anchorMin = new Vector2(1f, localY0); sr.anchorMax = new Vector2(1f, localY1);
                        sr.pivot = new Vector2(1f, 0.5f); sr.sizeDelta = new Vector2(1f, 0f); sr.anchoredPosition = Vector2.zero;
                    }
                    else if (i == 1) // Right bar -> seam on left edge hugging only ContentPixels height
                    {
                        sr.anchorMin = new Vector2(0f, localY0); sr.anchorMax = new Vector2(0f, localY1);
                        sr.pivot = new Vector2(0f, 0.5f); sr.sizeDelta = new Vector2(1f, 0f); sr.anchoredPosition = Vector2.zero;
                    }
                    else if (i == 2) // Bottom bar -> seam on top edge touching ContentPixels
                    {
                        sr.anchorMin = new Vector2(0f, 1f); sr.anchorMax = new Vector2(1f, 1f);
                        sr.pivot = new Vector2(0.5f, 1f); sr.sizeDelta = new Vector2(0f, 1f); sr.anchoredPosition = Vector2.zero;
                    }
                    else // Top bar -> seam on bottom edge touching ContentPixels
                    {
                        sr.anchorMin = new Vector2(0f, 0f); sr.anchorMax = new Vector2(1f, 0f);
                        sr.pivot = new Vector2(0.5f, 0f); sr.sizeDelta = new Vector2(0f, 1f); sr.anchoredPosition = Vector2.zero;
                    }
                }
            }
        }

        public void RefreshAmbientWingsNow()
        {
            if (lastMobileLayout && letterboxRoot != null && letterboxRoot.gameObject.activeSelf && lastWidth > 0 && lastHeight > 0)
                RefreshMobileAmbientWings(lastWidth, lastHeight, true);
        }

        private Sprite ResolveActiveBackdropSprite(out bool isOverlayModal)
        {
            isOverlayModal = false;
            if (cachedDay1View == null && contentRoot != null)
                cachedDay1View = contentRoot.GetComponent<Day1View>();

            if (cachedDay1View != null)
            {
                if (cachedDay1View.FormalSettingsPage != null && cachedDay1View.FormalSettingsPage.gameObject.activeInHierarchy)
                    isOverlayModal = true;
                else if (cachedDay1View.GalleryVisible || cachedDay1View.StaffRollVisible || cachedDay1View.CabinetVisible)
                    isOverlayModal = true;
                else if (cachedDay1View.FormalSummaryPage != null && cachedDay1View.FormalSummaryPage.gameObject.activeInHierarchy)
                    isOverlayModal = true;
                else if (cachedDay1View.MenuPanel != null && cachedDay1View.MenuPanel.activeInHierarchy)
                {
                    if (cachedDay1View.FormalMenuPage != null)
                    {
                        var teahouseTr = cachedDay1View.FormalMenuPage.transform.Find("Teahouse");
                        if (teahouseTr != null)
                        {
                            var img = teahouseTr.GetComponent<UnityEngine.UI.Image>();
                            if (img != null && img.sprite != null) return img.sprite;
                        }
                    }
                }
            }

            if (cachedBackgroundPresenter == null)
                cachedBackgroundPresenter = Object.FindAnyObjectByType<NarrativeBackgroundPresenter>(FindObjectsInactive.Include);
            if (cachedBackgroundPresenter != null && cachedBackgroundPresenter.DisplayedSprite != null)
                return cachedBackgroundPresenter.DisplayedSprite;

            if (cachedDefaultTeahouseSprite == null)
                cachedDefaultTeahouseSprite = Resources.Load<Sprite>("NarrativeBackgrounds/bg-teahouse-current");
            return cachedDefaultTeahouseSprite;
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
