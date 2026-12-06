using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Bottom-pinned vertex-only breathing idle deformation for Front-Hall customer PixelCharacterGraphic layers.
    /// Keeps the character's bottom waist glued strictly to the wooden counter (zero floating gap) and never
    /// mutates RectTransform position/scale so pixel-snapped layout contracts remain untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalPortraitBreathEffect : BaseMeshEffect
    {
        private float breathStretchY;
        private float breathExpandX;
        private float swayOffsetX;

        public float BreathStretchY => GuiMotionPreferences.ReducedMotion ? 0f : breathStretchY;
        public float SwayOffsetX => GuiMotionPreferences.ReducedMotion ? 0f : swayOffsetX;

        public void SetBreathState(float stretchY, float expandX, float swayX)
        {
            if (Mathf.Approximately(breathStretchY, stretchY) &&
                Mathf.Approximately(breathExpandX, expandX) &&
                Mathf.Approximately(swayOffsetX, swayX))
                return;

            breathStretchY = stretchY;
            breathExpandX = expandX;
            swayOffsetX = swayX;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public void ResetBreath()
        {
            SetBreathState(0f, 0f, 0f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GuiMotionPreferences.Changed += OnPreferenceChanged;
        }

        protected override void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            breathStretchY = 0f;
            breathExpandX = 0f;
            swayOffsetX = 0f;
            base.OnDisable();
        }

        private void OnPreferenceChanged()
        {
            if (GuiMotionPreferences.ReducedMotion)
            {
                breathStretchY = 0f;
                breathExpandX = 0f;
                swayOffsetX = 0f;
            }
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || GuiMotionPreferences.ReducedMotion || graphic == null) return;
            if (Mathf.Approximately(breathStretchY, 0f) &&
                Mathf.Approximately(breathExpandX, 0f) &&
                Mathf.Approximately(swayOffsetX, 0f))
                return;

            var rect = graphic.rectTransform.rect;
            if (rect.height < 4f || rect.width < 4f) return;

            var yMin = rect.yMin;
            var invH = 1f / rect.height;
            var centerX = rect.center.x;
            var v = default(UIVertex);

            for (var i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                // Normalized height from 0 at counter waist edge to 1 at crown of head
                var h = Mathf.Clamp01((v.position.y - yMin) * invH);
                // Bottom stays 100% anchored (h == 0 -> delta == 0); chest/shoulders/head breathe smoothly
                var verticalLift = (v.position.y - yMin) * breathStretchY;
                var horizontalBreath = (v.position.x - centerX) * (breathExpandX * Mathf.Sin(h * Mathf.PI));
                var gentleSway = swayOffsetX * (h * h);

                v.position.x += horizontalBreath + gentleSway;
                v.position.y += verticalLift;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
