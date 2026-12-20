using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Applies mobile touch ergonomics without altering desktop layout or pixel artwork:
    /// 1) Scales EventSystem.pixelDragThreshold by screen DPI on mobile so finger taps do not misfire as drags.
    /// 2) Applies subtle negative Graphic.raycastPadding on compact buttons/toggles/sliders so slim chips
    ///    maintain comfortable finger hit targets without changing visual size or stealing neighbor clicks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MobileTouchErgonomics : MonoBehaviour
    {
        private const float MinLogicalTouchWidth = 36f;
        private const float MinLogicalTouchHeight = 28f;
        private const float MaxPaddingExpand = 4f;

        private readonly Dictionary<Graphic, Vector4> originalPaddings = new Dictionary<Graphic, Vector4>();
        private float nextRefreshTime;
        private bool appliedMobileState;
        private int originalDragThreshold = 10;
        private bool capturedOriginalDragThreshold;

        public int AppliedDragThreshold { get; private set; }
        public int ExpandedControlCount { get; private set; }

        public static MobileTouchErgonomics EnsureAttached(GameObject host)
        {
            if (host == null) return null;
            var existing = host.GetComponent<MobileTouchErgonomics>();
            if (existing != null) return existing;
            return host.AddComponent<MobileTouchErgonomics>();
        }

        private void OnEnable()
        {
            RefreshNow();
        }

        private void OnDisable()
        {
            RestoreAll();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            var isMobile = MobileLayoutRuntime.IsMobileLayout;
            if (!isMobile)
            {
                if (appliedMobileState) RestoreAll();
                return;
            }
            if (Time.unscaledTime >= nextRefreshTime)
            {
                RefreshNow();
                nextRefreshTime = Time.unscaledTime + 0.35f;
            }
        }

        public void RefreshNow()
        {
            var isMobile = MobileLayoutRuntime.IsMobileLayout;
            if (!isMobile)
            {
                RestoreAll();
                return;
            }

            appliedMobileState = true;
            var ev = EventSystem.current;
            if (ev != null)
            {
                if (!capturedOriginalDragThreshold)
                {
                    originalDragThreshold = ev.pixelDragThreshold;
                    capturedOriginalDragThreshold = true;
                }
                var threshold = MobileLayoutRuntime.RecommendedPixelDragThreshold();
                ev.pixelDragThreshold = threshold;
                AppliedDragThreshold = threshold;
            }

            var expanded = 0;
            var selectables = GetComponentsInChildren<Selectable>(true);
            for (var i = 0; i < selectables.Length; i++)
            {
                var sel = selectables[i];
                if (sel == null) continue;
                var target = sel.targetGraphic;
                if (target == null || !target.raycastTarget) continue;
                if (sel is InputField) continue;

                var rect = target.rectTransform.rect;
                if (rect.width <= 1f || rect.height <= 1f) continue;

                var extraX = rect.width < MinLogicalTouchWidth
                    ? Mathf.Min(MaxPaddingExpand, (MinLogicalTouchWidth - rect.width) * 0.5f)
                    : 0f;
                var extraY = rect.height < MinLogicalTouchHeight
                    ? Mathf.Min(MaxPaddingExpand, (MinLogicalTouchHeight - rect.height) * 0.5f)
                    : 0f;

                if (extraX <= 0.1f && extraY <= 0.1f) continue;
                if (!originalPaddings.ContainsKey(target))
                    originalPaddings[target] = target.raycastPadding;

                var basePad = originalPaddings[target];
                target.raycastPadding = new Vector4(
                    basePad.x - extraX,
                    basePad.y - extraY,
                    basePad.z - extraX,
                    basePad.w - extraY);
                expanded++;
            }
            ExpandedControlCount = expanded;
        }

        public void RestoreAll()
        {
            if (appliedMobileState)
            {
                foreach (var pair in originalPaddings)
                {
                    if (pair.Key != null)
                        pair.Key.raycastPadding = pair.Value;
                }
                originalPaddings.Clear();
                var ev = EventSystem.current;
                if (ev != null && capturedOriginalDragThreshold)
                {
                    ev.pixelDragThreshold = originalDragThreshold;
                    AppliedDragThreshold = originalDragThreshold;
                }
                appliedMobileState = false;
                ExpandedControlCount = 0;
            }
        }
    }
}
