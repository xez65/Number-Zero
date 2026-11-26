using System;
using PrimeTween;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>Paired and interruptible alpha transition. Never modifies geometry or owns story progression.</summary>
    [DisallowMultipleComponent]
    public sealed class GuiPanelMotion : MonoBehaviour
    {
        private CanvasGroup group;
        private Tween fade;
        private float restingAlpha;
        private bool initialized, applyingVisibility;
        private int revision;
        private Action hidden;
        public bool IsAnimating => fade.isAlive;
        public float Opacity => group == null ? 1f : group.alpha;
        public bool Managed { get; private set; }
        public bool RequestedVisible { get; private set; }

        public static GuiPanelMotion Attach(GameObject target)
        {
            if (target == null) return null;
            var motion = target.GetComponent<GuiPanelMotion>();
            if (motion == null) motion = target.AddComponent<GuiPanelMotion>();
            motion.Initialize(); return motion;
        }
        private void Initialize()
        {
            if (initialized) return;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            restingAlpha = group.alpha; RequestedVisible = gameObject.activeSelf; initialized = true;
        }
        private void Awake() => Initialize();
        private void OnEnable()
        {
            Initialize(); GuiMotionPreferences.Changed += ApplyPreference;
            if (!Managed && !applyingVisibility) PlayEnter();
        }
        private void OnDisable()
        {
            GuiMotionPreferences.Changed -= ApplyPreference;
            if (!applyingVisibility) { revision++; hidden = null; }
            StopAndRestore();
        }
        public void Manage()
        {
            Initialize();
            if (Managed) return;
            StopAndRestore(); Managed = true; RequestedVisible = gameObject.activeSelf;
        }
        public void SetVisible(bool visible, float duration, Action whenHidden = null)
        {
            Manage();
            if (visible == RequestedVisible && (IsAnimating || gameObject.activeSelf == visible))
            {
                if (!visible && !IsAnimating) whenHidden?.Invoke();
                return;
            }
            revision++;
            if (fade.isAlive) fade.Stop();
            hidden = visible ? null : whenHidden; RequestedVisible = visible;
            if (!Application.isPlaying || !gameObject.activeInHierarchy && !visible || duration <= 0)
            { FinishImmediately(); return; }
            var wasActive = gameObject.activeSelf;
            applyingVisibility = true;
            gameObject.SetActive(true);
            applyingVisibility = false;
            if (!wasActive) group.alpha = 0;
            var target = visible ? restingAlpha : 0;
            var run = revision;
            var seconds = GuiMotionPreferences.ReducedMotion ? Mathf.Min(.06f, duration) : duration;
            fade = Tween.Alpha(group, group.alpha, target, seconds, Ease.InOutSine, useUnscaledTime: true)
                .OnComplete(() => { if (this != null && run == revision) FinishImmediately(); });
        }
        public void FinishImmediately()
        {
            Initialize(); revision++;
            if (fade.isAlive) fade.Stop();
            if (!Managed) { group.alpha = restingAlpha; return; }
            var callback = !RequestedVisible ? hidden : null; hidden = null;
            applyingVisibility = true;
            gameObject.SetActive(RequestedVisible);
            applyingVisibility = false;
            group.alpha = restingAlpha;
            callback?.Invoke();
        }
        public void PlayEnter()
        {
            Initialize();
            if (Managed) return;
            if (fade.isAlive) fade.Stop();
            if (!Application.isPlaying || GuiMotionPreferences.ReducedMotion || restingAlpha <= 0)
            { group.alpha = restingAlpha; return; }
            fade = Tween.Alpha(group, 0f, restingAlpha, .18f, Ease.OutCubic, useUnscaledTime: true);
        }
        public void StopAndRestore()
        {
            if (fade.isAlive) fade.Stop();
            if (group != null) group.alpha = restingAlpha;
        }
        private void ApplyPreference()
        {
            if (GuiMotionPreferences.ReducedMotion) FinishImmediately();
        }
    }
}
