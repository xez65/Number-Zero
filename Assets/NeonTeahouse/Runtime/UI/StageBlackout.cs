using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>One interruptible presentation transaction; background and native uGUI actors share darkness.</summary>
    public sealed class StageBlackout : MonoBehaviour
    {
        private readonly Dictionary<CanvasGroup, float> portraits = new Dictionary<CanvasGroup, float>();
        private UnityEngine.UI.Image black;
        private Func<bool> applyAtBlack;
        private Action presentationAtBlack;
        private float elapsed, fromAlpha;
        private int phase;
        public bool IsAnimating => phase != 0;
        public bool AwaitingBlack => phase == 1;
        public float Opacity => black != null ? black.color.a : 0;
        public int AppliedCount { get; private set; }
        public void Configure(UnityEngine.UI.Image backgroundMask)
        {
            if (backgroundMask == null) throw new ArgumentNullException(nameof(backgroundMask));
            if (black == backgroundMask) return;
            FinishImmediately(false);
            black = backgroundMask;
            black.raycastTarget = false;
            SetAlpha(0);
        }
        public void Request(Func<bool> apply)
        {
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            applyAtBlack = apply; presentationAtBlack = null; elapsed = 0; fromAlpha = Opacity; phase = 1;
            if (!Application.isPlaying) FinishImmediately(true);
        }
        public bool DeferPresentation(Action present)
        {
            if (!AwaitingBlack) return false;
            // One latest visual projection, not a queue of business commands.
            presentationAtBlack = present ?? throw new ArgumentNullException(nameof(present));
            return true;
        }
        public void IncludePortrait(RectTransform viewport)
        {
            if (!IsAnimating || viewport == null) return;
            var group = viewport.GetComponent<CanvasGroup>();
            if (group == null) group = viewport.gameObject.AddComponent<CanvasGroup>();
            if (!portraits.ContainsKey(group)) portraits.Add(group, group.alpha);
            group.alpha = portraits[group] * (1 - Opacity);
        }
        public void Tick(float seconds)
        {
            if (!IsAnimating) return;
            elapsed += Mathf.Max(0, seconds);
            var fade = GuiMotionPreferences.ReducedMotion ? .06f : .15f;
            var hold = GuiMotionPreferences.ReducedMotion ? 0 : .1f;
            if (phase == 1)
            {
                SetAlpha(Mathf.Lerp(fromAlpha, 1, Mathf.Clamp01(elapsed / fade)));
                if (elapsed < fade) return;
                var apply = applyAtBlack; applyAtBlack = null;
                var presentation = presentationAtBlack; presentationAtBlack = null;
                phase = 2; elapsed = 0;
                if (apply?.Invoke() == true) { AppliedCount++; presentation?.Invoke(); }
            }
            else if (phase == 2)
            {
                SetAlpha(1);
                if (elapsed < hold) return;
                phase = 3; elapsed = 0;
            }
            else
            {
                SetAlpha(1 - Mathf.Clamp01(elapsed / fade));
                if (elapsed >= fade) FinishImmediately(false);
            }
        }
        public void FinishImmediately(bool applyPending)
        {
            var apply = applyAtBlack; var presentation = presentationAtBlack;
            applyAtBlack = null; presentationAtBlack = null; phase = 0;
            if (applyPending && apply?.Invoke() == true) { AppliedCount++; presentation?.Invoke(); }
            SetAlpha(0);
            foreach (var pair in portraits) if (pair.Key != null) pair.Key.alpha = pair.Value;
            portraits.Clear();
        }
        private void SetAlpha(float alpha)
        {
            if (black != null) { black.color = new Color(0, 0, 0, alpha); black.gameObject.SetActive(alpha > 0); }
            foreach (var pair in portraits) if (pair.Key != null) pair.Key.alpha = pair.Value * (1 - alpha);
        }
        private void OnDisable() => FinishImmediately(false);
    }
}
