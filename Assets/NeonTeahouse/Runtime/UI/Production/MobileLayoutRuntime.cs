using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Central runtime platform &amp; safe-area resolver for mobile (Android/iOS) adaptation.
    /// Keeps desktop behavior 100% unchanged while allowing deterministic multi-resolution
    /// and notch/gesture-bar safe-area simulation in EditMode and PlayMode tests.
    /// </summary>
    public static class MobileLayoutRuntime
    {
        private static bool? mobileOverride;
        private static Vector2Int? viewportOverride;
        private static Rect? safeAreaOverride;
        private static float? dpiOverride;

        public static bool IsMobileLayout => mobileOverride.HasValue ? mobileOverride.Value : Application.isMobilePlatform;

        public static bool HasTestSimulation => mobileOverride.HasValue || viewportOverride.HasValue || safeAreaOverride.HasValue || dpiOverride.HasValue;

        public static void SetTestSimulation(bool isMobile, int width, int height, Rect safeArea, float dpi = 420f)
        {
            mobileOverride = isMobile;
            viewportOverride = new Vector2Int(Mathf.Max(1, width), Mathf.Max(1, height));
            safeAreaOverride = ClampSafeArea(safeArea, width, height);
            dpiOverride = Mathf.Max(96f, dpi);
        }

        public static void ClearTestSimulation()
        {
            mobileOverride = null;
            viewportOverride = null;
            safeAreaOverride = null;
            dpiOverride = null;
        }

        public static void GetEffectiveViewportSize(out int width, out int height)
        {
            if (viewportOverride.HasValue)
            {
                width = viewportOverride.Value.x;
                height = viewportOverride.Value.y;
                return;
            }
            width = Screen.width;
            height = Screen.height;
        }

        public static Rect GetEffectiveSafeArea(int width, int height)
        {
            if (width <= 0 || height <= 0) return new Rect(0f, 0f, 1f, 1f);
            if (safeAreaOverride.HasValue)
                return ClampSafeArea(safeAreaOverride.Value, width, height);
            if (!IsMobileLayout)
                return new Rect(0f, 0f, width, height);
            var area = Screen.safeArea;
            if (area.width < 1f || area.height < 1f)
                return new Rect(0f, 0f, width, height);
            return ClampSafeArea(area, width, height);
        }

        public static float GetEffectiveDpi()
        {
            if (dpiOverride.HasValue) return dpiOverride.Value;
            return Screen.dpi > 10f ? Screen.dpi : 320f;
        }

        public static int RecommendedPixelDragThreshold()
        {
            if (!IsMobileLayout) return 10;
            var dpi = GetEffectiveDpi();
            return Mathf.Clamp(Mathf.RoundToInt(dpi * 0.08f), 18, 48);
        }

        public static Rect ClampSafeArea(Rect raw, int width, int height)
        {
            var xMin = Mathf.Clamp(raw.xMin, 0f, Mathf.Max(0f, width - 1f));
            var yMin = Mathf.Clamp(raw.yMin, 0f, Mathf.Max(0f, height - 1f));
            var xMax = Mathf.Clamp(raw.xMax, xMin + 1f, width);
            var yMax = Mathf.Clamp(raw.yMax, yMin + 1f, height);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
