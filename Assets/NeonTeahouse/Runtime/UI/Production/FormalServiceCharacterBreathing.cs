using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Drives a natural, silky 60fps breathing idle loop for any customer PixelCharacterPortrait displayed
    /// inside FormalServicePage.characterViewport (Soyo, Tomori, Anon, Rana, Sakiko) via bottom-pinned
    /// vertex-only FormalPortraitBreathEffect components. Freezes cleanly under GuiMotionPreferences.ReducedMotion.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalServiceCharacterBreathing : MonoBehaviour
    {
        private const float BreathPeriodSeconds = 3.35f;
        private const float SwayPeriodSeconds = 6.70f;
        private const float MaxStretchY = 0.017f;   // ~3.8 logical px gentle chest/shoulder rise at 224px bust height
        private const float MaxExpandX = 0.0065f;   // subtle natural chest expansion
        private const float MaxSwayX = 0.60f;       // delicate organic upper-body sway

        private FormalServicePage servicePage;
        private readonly List<FormalPortraitBreathEffect> activeEffects = new List<FormalPortraitBreathEffect>(8);
        private float elapsedTime = 0.4f;
        private int lastChildCount = -1;
        private bool reducedCleared;

        public float ElapsedTime => elapsedTime;
        public float CurrentBreathStretch { get; private set; }
        public float CurrentSwayX { get; private set; }
        public int BoundGraphicCount => activeEffects.Count;
        public bool IsFrozen => GuiMotionPreferences.ReducedMotion;

        public static FormalServiceCharacterBreathing Attach(FormalServicePage page)
        {
            if (page == null) return null;
            var breathing = page.GetComponent<FormalServiceCharacterBreathing>();
            if (breathing == null) breathing = page.gameObject.AddComponent<FormalServiceCharacterBreathing>();
            breathing.servicePage = page;
            breathing.RefreshTargets();
            return breathing;
        }

        private void Awake()
        {
            servicePage = GetComponent<FormalServicePage>();
        }

        private void OnEnable()
        {
            if (servicePage == null) servicePage = GetComponent<FormalServicePage>();
            GuiMotionPreferences.Changed += OnPreferenceChanged;
            lastChildCount = -1;
            reducedCleared = false;
            RefreshTargets();
        }

        private void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            ClearAllEffects();
        }

        private void OnDestroy()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
        }

        private void OnPreferenceChanged()
        {
            if (GuiMotionPreferences.ReducedMotion)
            {
                ClearAllEffects();
                reducedCleared = true;
            }
            else
            {
                reducedCleared = false;
            }
        }

        public void SetSimulationTime(float seconds)
        {
            elapsedTime = Mathf.Max(0f, seconds);
            RefreshTargets();
            ApplyBreath(elapsedTime);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (servicePage == null) servicePage = GetComponent<FormalServicePage>();
            if (servicePage == null || servicePage.characterViewport == null) return;

            var viewport = servicePage.characterViewport;
            if (viewport.childCount != lastChildCount || HasMissingEffect())
                RefreshTargets();

            if (activeEffects.Count == 0)
            {
                CurrentBreathStretch = 0f;
                CurrentSwayX = 0f;
                return;
            }

            if (GuiMotionPreferences.ReducedMotion)
            {
                if (!reducedCleared)
                {
                    ClearAllEffects();
                    reducedCleared = true;
                }
                return;
            }

            reducedCleared = false;
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            elapsedTime += dt;
            if (elapsedTime > 3600f) elapsedTime -= 3600f;
            ApplyBreath(elapsedTime);
        }

        public void RefreshTargets()
        {
            activeEffects.Clear();
            if (servicePage == null) servicePage = GetComponent<FormalServicePage>();
            if (servicePage == null || servicePage.characterViewport == null)
            {
                lastChildCount = -1;
                return;
            }

            var viewport = servicePage.characterViewport;
            lastChildCount = viewport.childCount;
            var graphics = viewport.GetComponentsInChildren<PixelCharacterGraphic>(true);
            for (var i = 0; i < graphics.Length; i++)
            {
                var g = graphics[i];
                if (g == null) continue;
                var effect = g.GetComponent<FormalPortraitBreathEffect>();
                if (effect == null) effect = g.gameObject.AddComponent<FormalPortraitBreathEffect>();
                activeEffects.Add(effect);
            }
        }

        private bool HasMissingEffect()
        {
            for (var i = 0; i < activeEffects.Count; i++)
                if (activeEffects[i] == null) return true;
            return false;
        }

        private void ApplyBreath(float time)
        {
            if (activeEffects.Count == 0 || GuiMotionPreferences.ReducedMotion)
            {
                ClearAllEffects();
                return;
            }

            // Natural human breathing wave: slightly fuller inhale peak, gentle resting exhale trough
            var raw = 0.5f - 0.5f * Mathf.Cos((time / BreathPeriodSeconds) * Mathf.PI * 2f);
            var shaped = Mathf.Pow(raw, 1.25f);
            var stretchY = shaped * MaxStretchY;
            var expandX = shaped * MaxExpandX;
            var swayX = Mathf.Sin((time / SwayPeriodSeconds) * Mathf.PI * 2f) * MaxSwayX;

            CurrentBreathStretch = stretchY;
            CurrentSwayX = swayX;

            for (var i = 0; i < activeEffects.Count; i++)
            {
                var eff = activeEffects[i];
                if (eff != null) eff.SetBreathState(stretchY, expandX, swayX);
            }
        }

        private void ClearAllEffects()
        {
            CurrentBreathStretch = 0f;
            CurrentSwayX = 0f;
            for (var i = 0; i < activeEffects.Count; i++)
            {
                var eff = activeEffects[i];
                if (eff != null) eff.ResetBreath();
            }
        }
    }
}
