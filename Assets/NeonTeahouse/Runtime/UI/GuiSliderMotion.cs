using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    [RequireComponent(typeof(Slider)), DisallowMultipleComponent]
    public sealed class GuiSliderMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        private Slider slider;
        private Outline outline;
        private bool held, selected;
        public static GuiSliderMotion Attach(Slider target)
        {
            if (target == null) return null;
            var motion = target.GetComponent<GuiSliderMotion>();
            if (motion == null) motion = target.gameObject.AddComponent<GuiSliderMotion>();
            motion.Initialize(); return motion;
        }
        private void Initialize()
        {
            if (slider == null) slider = GetComponent<Slider>();
            if (outline == null && slider.handleRect != null)
            {
                outline = slider.handleRect.GetComponent<Outline>();
                if (outline == null) outline = slider.handleRect.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color32(212, 180, 119, 230);
                outline.effectDistance = new Vector2(2, -2);
                outline.enabled = false;
            }
        }
        private void Awake() => Initialize();
        private void Update() { if (outline != null) outline.enabled = slider.IsInteractable() && (held || selected); }
        public void OnPointerDown(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) held = true; }
        public void OnPointerUp(PointerEventData data) { held = false; }
        public void OnSelect(BaseEventData data) { selected = true; }
        public void OnDeselect(BaseEventData data) { selected = false; }
        private void OnDisable() { held = selected = false; if (outline != null) outline.enabled = false; }
    }
}
